(function () {
    'use strict';

    const webview = window.chrome?.webview;
    const bridge = window.electronBridge;
    const unsupportedImageTypes = new Set([
        'image/svg+xml', 'image/heic', 'image/heic-sequence', 'image/heif', 'image/heif-sequence',
        'image/bmp', 'image/tiff', 'image/avif', 'image/vnd.microsoft.icon', 'image/x-icon',
        'image/jp2', 'image/x-jp2'
    ]);
    const getPathForFile = bridge.getPathForFile;
    bridge.getPathForFile = function (file) {
        const path = getPathForFile.call(bridge, file);
        // Chromium provides the actual path to the host, through the file object.
        return path === file?.name ? null : path;
    };

    function findComposer(target) {
        return target instanceof Element ? target.closest('[data-codex-composer]') : null;
    }

    function isComposerImage(file) {
        const type = file.type.toLowerCase();
        return !unsupportedImageTypes.has(type)
            && (type.startsWith('image/') || /\.(png|jpe?g|gif|webp)$/i.test(file.name));
    }

    document.addEventListener('dragover', function (event) {
        if (!findComposer(event.target) || !event.dataTransfer?.types.includes('Files')) return;
        event.preventDefault();
        event.dataTransfer.dropEffect = 'copy';
    });

    document.addEventListener('drop', function (event) {
        const transfer = event.dataTransfer;
        if (!findComposer(event.target) || !transfer || !webview?.postMessageWithAdditionalObjects) return;

        const items = Array.from(transfer.items).filter(item => item.kind === 'file');
        const files = transfer.files.length
            ? Array.from(transfer.files)
            : items.map(item => item.getAsFile());
        const localPaths = files.filter(function (file, index) {
            if (!file || bridge.getPathForFile(file)) return false;
            const isDirectory = items[index]?.webkitGetAsEntry?.()?.isDirectory === true;
            return isDirectory || file.size === 0 || !isComposerImage(file);
        });
        if (localPaths.length === 0) return;

        // Keep the native composer's drop handler active for any images in the same drop.
        event.preventDefault();
        webview.postMessageWithAdditionalObjects({
            channel: 'codex-webview-ipc',
            message: { type: 'drop-files' }
        }, localPaths);
    }, true);

    window.addEventListener('message', function (event) {
        const data = event.data;
        if (data?.type !== 'drop-bitmap') return;

        const target = document.elementFromPoint(data.x * window.innerWidth, data.y * window.innerHeight);
        const composer = findComposer(target);
        if (!composer) return;

        const png = Uint8Array.from(atob(data.png), character => character.charCodeAt(0));
        const transfer = new DataTransfer();
        transfer.items.add(new File([png], 'screenshot.png', { type: 'image/png' }));
        composer.focus();
        composer.dispatchEvent(new ClipboardEvent('paste', { bubbles: true, cancelable: true, clipboardData: transfer }));
    });
})();
