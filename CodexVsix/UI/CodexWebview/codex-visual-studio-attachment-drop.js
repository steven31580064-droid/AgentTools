(function () {
    'use strict';

    const maximumFileBytes = 50 * 1024 * 1024;

    function isComposer(target) {
        return target instanceof Element
            && !!target.closest('[contenteditable="true"], textarea');
    }

    function readFile(file) {
        return new Promise(function (resolve, reject) {
            const reader = new FileReader();
            reader.onload = function () {
                const result = String(reader.result || '');
                const separator = result.indexOf(',');
                if (separator < 0) {
                    reject(new Error('The dropped file could not be read.'));
                    return;
                }
                resolve({
                    name: file.name,
                    data: result.slice(separator + 1)
                });
            };
            reader.onerror = function () {
                reject(reader.error || new Error('The dropped file could not be read.'));
            };
            reader.readAsDataURL(file);
        });
    }

    document.addEventListener('dragover', function (event) {
        if (!isComposer(event.target) || !event.dataTransfer?.types.includes('Files')) return;
        event.preventDefault();
        event.dataTransfer.dropEffect = 'copy';
    });

    document.addEventListener('drop', async function (event) {
        if (!isComposer(event.target) || !event.dataTransfer?.files.length) return;
        event.preventDefault();
        event.stopPropagation();

        const files = Array.from(event.dataTransfer.files);
        const readable = files.filter(function (file) {
            return file.size > 0 && file.size <= maximumFileBytes;
        });
        if (readable.length === 0) return;

        try {
            const attachments = await Promise.all(readable.map(readFile));
            window.acquireVsCodeApi().postMessage({
                type: 'drop-files',
                files: attachments
            });
        } catch (error) {
            console.error('Could not attach dropped files:', error);
        }
    }, true);
})();
