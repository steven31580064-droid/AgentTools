// Keep the official composer and account menu readable when its i18n layer is unavailable.
(function () {
    'use strict';

    const composerTranslations = new Map([
        ['What should Codex keep working toward?', 'Codex 应继续朝哪个目标努力？'],
        ['Ask Codex to do anything in the cloud', '在云端向 Codex 下达任意指令'],
        ['Ask Codex anything. @ to use plugins or mention files', '可向 Codex 询问任何事。输入 @ 使用插件或提及文件'],
        ['Ask Codex anything', '向 Codex 提问'],
        ['Create a new local task that references this cloud task', '创建引用此云端任务的新的本地任务'],
        ['Create a new cloud task that includes your current code and will reference this task', '创建包含当前代码并将引用此任务的新的云端任务'],
        ['Follow-up to this cloud task', '此云端任务的后续操作'],
        ['Follow-up in a new cloud task', '在新的云端任务中进行后续操作'],
        ['Ask for follow up changes or @ to tag an agent', '要求提供后续变更或 @ 提及智能体'],
        ['Ask for follow-up changes', '要求后续变更']
    ]);
    const translations = new Map([
        ...composerTranslations,
        ['Personal account', '个人帐户'],
        ['Default account', '默认帐户'],
        ['Upgrade for higher limits', '升级以获享更高限额'],
        ['Logged in with API key', '已通过 API 密钥登录'],
        ['Logged in with Amazon Bedrock', '已使用 Amazon Bedrock 登录'],
        ['Logged in with Copilot', '已通过 Copilot 登录'],
        ['Use OpenAI account', '使用 OpenAI 帐户'],
        ['Use Copilot account', '使用 Copilot 帐户'],
        ['Sign in with ChatGPT', '通过 ChatGPT 登录'],
        ['Settings', '设置'],
        ['Codex settings', 'Codex 设置'],
        ['Workspace settings', '工作空间设置'],
        ['Keyboard shortcuts', '键盘快捷方式'],
        ['Log out', '退出登录'],
        ['Invite a friend', '邀请好友'],
        ['Invite a coworker', '邀请同事'],
        ['Log out?', '退出登录？'],
        ['You’ll need to sign in again to keep using Codex', '你需要重新登录才能继续使用 Codex'],
        ['Open config.toml', '打开 config.toml']
    ]);
    const originalText = new WeakMap();
    const originalAttributes = new WeakMap();
    const attributes = ['placeholder', 'aria-placeholder', 'aria-label', 'title'];

    const style = document.createElement('style');
    style.textContent = Array.from(composerTranslations, function (entry) {
        return 'html[lang|="zh"] .ProseMirror .placeholder[data-placeholder='
            + JSON.stringify(entry[0]) + ']::after { content: '
            + JSON.stringify(entry[1]) + ' !important; }';
    }).join('\n');
    document.head.appendChild(style);

    function isChinese() {
        return (document.documentElement.lang || '').toLowerCase().startsWith('zh');
    }

    function translate(value) {
        const trimmed = value.trim();
        const replacement = translations.get(trimmed);
        return replacement ? value.replace(trimmed, replacement) : null;
    }

    function processText(node, chinese) {
        const previous = originalText.get(node);
        if (!chinese) {
            if (previous && node.nodeValue === previous.translated) node.nodeValue = previous.original;
            originalText.delete(node);
            return;
        }

        const parent = node.parentElement;
        if (!parent || !parent.closest('[role="menu"], [role="menuitem"], [role="dialog"], [role="tooltip"]')) return;
        const value = node.nodeValue || '';
        const translated = translate(value);
        if (translated && translated !== value) {
            originalText.set(node, { original: value, translated: translated });
            node.nodeValue = translated;
        }
    }

    function processElement(element, chinese) {
        let previous = originalAttributes.get(element);
        for (const name of attributes) {
            const value = element.getAttribute(name);
            if (value === null) continue;
            if (!chinese) {
                const saved = previous && previous[name];
                if (saved && value === saved.translated) element.setAttribute(name, saved.original);
                if (saved) delete previous[name];
                continue;
            }

            const translated = translate(value);
            if (!translated || translated === value) continue;
            if (!previous) {
                previous = {};
                originalAttributes.set(element, previous);
            }
            previous[name] = { original: value, translated: translated };
            element.setAttribute(name, translated);
        }
    }

    function scan(root) {
        if (!root) return;
        const chinese = isChinese();
        const visit = function (node) {
            if (node.nodeType === Node.ELEMENT_NODE) processElement(node, chinese);
            else if (node.nodeType === Node.TEXT_NODE) processText(node, chinese);
        };
        visit(root);
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT);
        while (walker.nextNode()) visit(walker.currentNode);
    }

    const observer = new MutationObserver(function (changes) {
        for (const change of changes) {
            if (change.type === 'childList') {
                for (const node of change.addedNodes) scan(node);
            } else {
                scan(change.target);
            }
        }
    });
    observer.observe(document.documentElement, {
        subtree: true,
        childList: true,
        characterData: true,
        attributes: true,
        attributeFilter: attributes
    });
    scan(document.documentElement);
    window.addEventListener('message', function (event) {
        if (event.data && event.data.type === 'locale-updated') {
            queueMicrotask(function () { scan(document.documentElement); });
        }
    });
})();
