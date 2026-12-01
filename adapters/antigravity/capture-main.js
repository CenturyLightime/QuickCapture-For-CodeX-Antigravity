    // The same native selection program used by the installed Sandrone theme.
    let screenshotRunning = false;
    electron_1.ipcMain.handle('local-composer:quick-screenshot', async (event, keepVisible) => {
        if (process.platform !== 'win32' || screenshotRunning ||
            !(0, utils_1.isLocalHubTopFrame)(event) || !event.sender.isFocused()) {
            return null;
        }
        const frame = event.senderFrame;
        const { execFile } = require('node:child_process');
        const helper = require('node:path').join(process.resourcesPath, 'quick-screenshot', 'Codex.Screenshot.exe');
        const args = ['--owner-pid', String(process.pid)];
        if (keepVisible === true) args.push('--keep-visible');
        screenshotRunning = true;
        try {
            const image = await new Promise((resolve, reject) => {
                execFile(helper, args, { windowsHide: true, timeout: 120000, maxBuffer: 48 * 1024 * 1024 },
                    (error, stdout) => {
                        if (error) reject(new Error('截图窗口未能完成，请重试'));
                        else resolve(stdout.trim());
                    });
            });
            if (event.sender.isDestroyed() || event.sender.mainFrame !== frame) return null;
            return image || null;
        } finally {
            screenshotRunning = false;
        }
    });
