const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const vm = require('node:vm');

const [input, output] = process.argv.slice(2);
const original = fs.readFileSync(input);
const sourceOffset = 8 + original.readUInt32LE(4);
const index = JSON.parse(original.subarray(16, 16 + original.readUInt32LE(12)));
function digest(bytes) {
    return crypto.createHash('sha256').update(bytes).digest('hex');
}
const supportedArchives = new Map([
    ['7781b2aa00300902a2a3e2e5f6722eedc32216c290f426b47b767c7ce8c08e5f', 'stock'],
    ['2155ea67fd94a98bd6344e70b9984318b0c1358195135ff386543fcb8d6f0f20', 'zh-CN'],
]);
const edition = supportedArchives.get(digest(original));
if (!edition) throw new Error('Unsupported Antigravity 2.37.0 archive.');
function fileBytes(entry) {
    const start = sourceOffset + Number(entry.offset);
    return original.subarray(start, start + entry.size);
}
const files = index.files.dist.files;
if (JSON.parse(fileBytes(index.files['package.json'])).version !== '2.37.0') {
    throw new Error('This patch expects Antigravity 2.37.0.');
}
const preload = fileBytes(files['preload.js']).toString('utf8');
if (preload.includes('data-local-quick-screenshot')) {
    throw new Error('Expected an archive without QuickCapture.');
}
const handlers = fileBytes(files['ipcHandlers.js']).toString('utf8');
const insertionPoint = 'function registerIpcHandlers(storageManager, deps = {}) {\n';
const normalizedHandlers = handlers.replace(/\r\n/g, '\n');
if (normalizedHandlers.split(insertionPoint).length !== 2 || !handlers.includes('utils_1.isLocalHubTopFrame')) {
    throw new Error('Expected a single local IPC registration entry point.');
}
let capturePreload = fs.readFileSync(path.join(__dirname, 'capture-preload.js'), 'utf8');
if (edition === 'stock') {
    capturePreload = capturePreload
        .replaceAll('截图：最小化后框选；Alt＋点击保留窗口；悬停吸附窗口，拖动自由框选',
            'Quick capture: minimize before selecting; Alt-click to keep the window visible; hover to snap or drag to select')
        .replaceAll('快速截图', 'Quick capture')
        .replaceAll('截图未添加，请重试', 'Screenshot could not be attached. Try again.')
        .replaceAll('截图-', 'Screenshot-');
}
const edits = new Map([
    ['dist/preload.js', preload + capturePreload],
    ['dist/ipcHandlers.js', normalizedHandlers.replace(insertionPoint,
        insertionPoint + fs.readFileSync(path.join(__dirname, 'capture-main.js'), 'utf8') + '\n')],
]);
const payload = [];
let offset = 0;
function repack(tree, prefix = '') {
    for (const [name, entry] of Object.entries(tree.files)) {
        const relative = prefix + name;
        if (entry.files) {
            repack(entry, relative + '/');
        } else if (entry.offset !== undefined && !entry.unpacked) {
            let bytes = fileBytes(entry);
            if (edits.has(relative)) {
                const source = edits.get(relative);
                new vm.Script(source, { filename: relative });
                bytes = Buffer.from(source);
                const { blockSize } = entry.integrity;
                const blocks = [];
                for (let start = 0; start < bytes.length; start += blockSize) {
                    blocks.push(digest(bytes.subarray(start, start + blockSize)));
                }
                entry.integrity = { algorithm: 'SHA256', hash: digest(bytes), blockSize, blocks };
            }
            entry.offset = String(offset);
            entry.size = bytes.length;
            payload.push(bytes);
            offset += bytes.length;
        }
    }
}
repack(index);
const json = Buffer.from(JSON.stringify(index));
const padded = Math.ceil(json.length / 4) * 4;
const header = Buffer.alloc(16 + padded);
header.writeUInt32LE(4, 0);
header.writeUInt32LE(padded + 8, 4);
header.writeUInt32LE(padded + 4, 8);
header.writeUInt32LE(json.length, 12);
json.copy(header, 16);
const result = Buffer.concat([header, ...payload]);
fs.writeFileSync(output, result, { flag: 'wx' });
console.log(JSON.stringify({ previous: digest(original), patched: digest(result), bytes: result.length }));
