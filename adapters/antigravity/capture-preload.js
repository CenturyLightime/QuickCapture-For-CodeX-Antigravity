
// Quick screenshot button for the local conversation composer.
if (process.platform === 'win32' && window === window.top) {
    const quickScreenshotSelector = '[data-local-quick-screenshot]';
    const editorSelector = 'textarea:not([readonly]), [contenteditable="true"]:not([role="searchbox"])';
    const controlSelector = 'button, [role="button"], [role="combobox"]';
    const label = (element) => [
        'aria-label', 'title', 'data-tooltip', 'data-state', 'data-testid',
    ].map((name) => element.getAttribute(name) || '').join(' ') + ' ' + (element.textContent || '').trim();
    const addControl = /(?:add.{0,12}(?:context|attachment|file)|attach(?:ment| files)?|添加(?:上下文|附件|文件)|上传(?:文件|附件))/i;
    const modelControl = /(?:model(?:s| selector)?|模型)/i;
    const modelName = /(?:gemini|claude|gpt|argon|carbon|hydrogen|neon|flash|thinking|sonnet|opus|haiku)/i;
    function isAdd(button) {
        return addControl.test(label(button)) || /^[+＋]$/.test(button.textContent.trim()) ||
            Boolean(button.querySelector('svg.lucide-plus, [data-icon="plus"]')) ||
            /^(?:M\s*12\s+5\s*v\s*14|M\s*5\s+12\s*h\s*14)$/i.test(button.querySelector('svg path')?.getAttribute('d') || '');
    }
    function findToolbar(editor) {
        for (let area = editor.parentElement, depth = 0; area && depth < 7; area = area.parentElement, depth++) {
            const controls = [...area.querySelectorAll(controlSelector)].filter((item) =>
                !item.matches(quickScreenshotSelector) && item.getClientRects().length);
            if (controls.length > 24) break;
            const add = controls.find(isAdd);
            if (!add) continue;
            const a = add.getBoundingClientRect();
            const candidates = controls.slice(controls.indexOf(add) + 1).filter((control) => {
                const r = control.getBoundingClientRect();
                return Math.abs(r.top + r.height / 2 - a.top - a.height / 2) < 14 &&
                    r.left >= a.right - 2 && r.left - a.right < 50;
            });
            const model = candidates.find((item) => modelControl.test(label(item)) || modelName.test(label(item)))
                ?? candidates.find((item) => item.hasAttribute('aria-haspopup') && item.textContent.trim());
            if (model) return { area, add, model };
        }
        return null;
    }
    function installQuickScreenshot() {
        for (const editor of document.querySelectorAll(editorSelector)) {
            if (!editor.getClientRects().length) continue;
            const toolbar = findToolbar(editor);
            if (!toolbar || toolbar.area.querySelector(quickScreenshotSelector)) continue;
            const { add, area, model } = toolbar;
            let anchor = model;
            while (anchor.parentElement !== area && !anchor.parentElement.contains(add)) {
                anchor = anchor.parentElement;
            }
            const button = document.createElement('button');
            button.type = 'button';
            button.dataset.localQuickScreenshot = '';
            const screenshotHint = '截图：最小化后框选；Alt＋点击保留窗口；悬停吸附窗口，拖动自由框选';
            button.title = screenshotHint;
            button.setAttribute('aria-label', '快速截图');
            button.className = add.className;
            Object.assign(button.style, {
                display: 'inline-flex', alignItems: 'center', justifyContent: 'center',
                flex: '0 0 auto', width: '28px', height: '28px', color: 'inherit', cursor: 'pointer',
            });
            const icon = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
            for (const [key, value] of Object.entries({
                viewBox: '0 0 24 24', width: '16', height: '16', fill: 'none',
                stroke: 'currentColor', 'stroke-width': '1.6', 'stroke-linecap': 'round', 'aria-hidden': 'true',
            })) icon.setAttribute(key, value);
            const path = document.createElementNS(icon.namespaceURI, 'path');
            path.setAttribute('d', 'M9 4H4v5m11-5h5v5M4 15v5h5m11-5v5h-5M9 12h6m-3-3v6');
            icon.append(path);
            button.append(icon);
            button.addEventListener('click', async (event) => {
                if (!event.isTrusted || button.disabled) return;
                event.preventDefault();
                const updateBusy = (busy) => {
                    for (const control of document.querySelectorAll(quickScreenshotSelector)) {
                        control.disabled = busy;
                        if (busy) control.setAttribute('aria-busy', 'true');
                        else control.removeAttribute('aria-busy');
                    }
                };
                updateBusy(true);
                button.title = screenshotHint;
                const route = location.href;
                try {
                    const raw = await electron_1.ipcRenderer.invoke('local-composer:quick-screenshot', event.altKey);
                    if (!raw || route !== location.href || !editor.isConnected || !button.isConnected) return;
                    const bytes = Uint8Array.from(atob(raw), (character) => character.charCodeAt(0));
                    const data = new DataTransfer();
                    data.items.add(new File([bytes], '截图-' + Date.now() + '.png', { type: 'image/png' }));
                    editor.focus();
                    editor.dispatchEvent(new ClipboardEvent('paste', {
                        clipboardData: data, bubbles: true, cancelable: true, composed: true,
                    }));
                } catch {
                    button.title = '截图未添加，请重试';
                } finally {
                    updateBusy(false);
                }
            });
            anchor.before(button);
        }
    }
    window.addEventListener('DOMContentLoaded', () => {
        let pending = false;
        const schedule = () => {
            if (pending) return;
            pending = true;
            requestAnimationFrame(() => {
                pending = false;
                installQuickScreenshot();
            });
        };
        new MutationObserver(schedule).observe(document.documentElement, {
            childList: true, subtree: true, attributes: true,
            attributeFilter: ['aria-label', 'title', 'placeholder', 'data-testid'],
        });
        schedule();
    }, { once: true });
}
