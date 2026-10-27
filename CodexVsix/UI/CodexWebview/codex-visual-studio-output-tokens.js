// Show rough estimates of visible text beside each turn's fork action.
// These counts are not the model's reported token usage.
(function () {
    'use strict';

    const outputSelector = '[class~="group/output"]';
    const forkIconPath = 'M15.8 11.535';
    const cjkCharacters = /[\u3400-\u9fff\u3040-\u30ff\uac00-\ud7af]/g;
    const states = new WeakMap();
    let updateScheduled = false;

    function readCommandAndOutput(output) {
        const scroller = output.firstElementChild;
        if (!scroller) return { command: '', output: '' };

        const commandNode = output.parentElement?.querySelector('[class~="group/command"]');
        const commandText = commandNode ? commandNode.textContent || '' : '';
        return {
            command: commandText.replace(/^\$\s*/, '').trim(),
            output: (scroller.textContent || '').trim()
        };
    }

    function estimateTokens(text) {
        // Approximate CJK characters as one token and other characters as four per token.
        const value = String(text || '');
        const cjkCount = (value.match(cjkCharacters) || []).length;
        return Math.ceil(cjkCount + (value.length - cjkCount) / 4);
    }

    function isEmptyOutput(text) {
        return /^(?:no output|无输出|沒有輸出|ไม่มีเอาต์พุต|sem saída)$/i.test(String(text || '').trim());
    }

    function findShellBody(output) {
        return output.closest('[data-testid="exec-shell-body"]');
    }

    function isCommandComplete(output) {
        const body = findShellBody(output);
        if (!body) return false;

        // The running footer is empty; completed and stopped footers contain a status.
        const footer = body.querySelector('[class*="pb-1"]');
        return !!footer && (footer.textContent || '').trim().length > 0;
    }

    function findReportedDuration(output) {
        let node = findShellBody(output);
        for (let depth = 0; node && depth < 8; depth += 1, node = node.parentElement) {
            const candidates = node.querySelectorAll('[class*="text-token-conversation-summary"]');
            for (const candidate of candidates) {
                const text = (candidate.textContent || '').trim();
                const match = text.match(/(?:for|用时)\s+(\d+(?:\.\d+)?\s*(?:ms|s|m))/i);
                if (match) return match[1].replace(/\s+/g, '');
            }
        }
        return null;
    }

    function formatElapsed(milliseconds) {
        const value = Math.max(0, Number(milliseconds) || 0);
        if (value < 1000) return Math.round(value) + 'ms';
        if (value < 60000) return (value / 1000).toFixed(1) + 's';
        return (value / 60000).toFixed(1) + 'm';
    }

    function durationInMilliseconds(value) {
        const match = /^(\d+(?:\.\d+)?)(ms|s|m)$/.exec(value || '');
        if (!match) return null;
        const multiplier = match[2] === 'm' ? 60000 : match[2] === 's' ? 1000 : 1;
        return Number(match[1]) * multiplier;
    }

    function findForkControl(turn) {
        // The bundled WebView may localize the label, so also recognize its fork icon.
        for (const button of turn.querySelectorAll('button[aria-label]')) {
            const label = button.getAttribute('aria-label');
            const knownLabel = label === 'Fork from this point'
                || label === '\u4ece\u6b64\u5904\u5f00\u59cb\u5206\u53c9';
            if (!knownLabel && !button.querySelector('svg path[d^="' + forkIconPath + '"]')) continue;

            const toolbar = button.closest('div[class*="mt-1.5"][class*="gap-0.5"]');
            if (!toolbar) continue;
            const control = Array.from(toolbar.children).find(child => child.contains(button));
            if (control) return control;
        }
        return null;
    }

    function updateOutputs() {
        updateScheduled = false;
        const turns = new Map();
        // Collapsed commands have no output node; these details cover expanded commands only.
        for (const output of document.querySelectorAll(outputSelector)) {
            // Remove metadata left inside a shell result by an earlier injected script.
            output.querySelectorAll('.codex-vs-output-tokens').forEach(summary => summary.remove());
            if (!output.querySelector('button[class*="group-hover/output"]')) continue;
            const turn = output.closest('[data-turn-key]');
            if (!turn) continue;
            let totals = turns.get(turn);
            if (!totals) {
                totals = { input: 0, output: 0, duration: 0, durationKnown: true, complete: true };
                turns.set(turn, totals);
            }
            const complete = isCommandComplete(output);
            let state = states.get(output);
            if (!state) {
                state = { startedAt: complete ? null : performance.now() };
                states.set(output, state);
            }
            if (!complete) {
                totals.complete = false;
                continue;
            }
            const values = readCommandAndOutput(output);
            totals.input += estimateTokens(values.command);
            totals.output += isEmptyOutput(values.output) ? 0 : estimateTokens(values.output);
            const reportedDuration = durationInMilliseconds(findReportedDuration(output));
            if (reportedDuration !== null) state.durationMs = reportedDuration;
            else if (state.durationMs === undefined && state.startedAt !== null) {
                state.durationMs = performance.now() - state.startedAt;
            }
            if (state.durationMs === undefined) totals.durationKnown = false;
            else totals.duration += state.durationMs;
        }

        const activeSummaries = new Set();
        for (const turn of document.querySelectorAll('[data-turn-key]')) {
            const forkControl = findForkControl(turn);
            if (!forkControl) continue;
            let summary = forkControl.nextElementSibling;
            // Exclude our previous badge so repeated scans do not inflate the estimate.
            const existingText = summary?.classList.contains('codex-vs-output-tokens')
                ? summary.innerText || '' : '';
            const visibleText = (turn.innerText || '').replace(existingText, '');
            const visibleTokens = estimateTokens(visibleText);
            const totals = turns.get(turn);
            if (!summary?.classList.contains('codex-vs-output-tokens')) {
                summary = document.createElement('span');
                summary.className = 'codex-vs-output-tokens';
                forkControl.after(summary);
            }
            const duration = totals?.complete && totals.durationKnown
                ? formatElapsed(totals.duration) : null;
            const chinese = (document.documentElement.lang || '').toLowerCase().startsWith('zh');
            const text = (chinese ? '\u53ef\u89c1\u6587\u672c\u2248' : 'Visible text \u2248')
                + visibleTokens.toLocaleString() + ' tokens'
                + (duration ? ' \u00b7 ' + duration : '');
            const details = (chinese
                ? '\u5f53\u524d\u56de\u5408\u53ef\u89c1\u6587\u672c\u7684\u7c97\u7565\u4f30\u7b97\uff1b\u4e0d\u662f\u6a21\u578b\u5b9e\u9645 token \u7528\u91cf'
                : 'Rough estimate of visible text in this turn; not model token usage')
                + (totals?.complete
                    ? '\n' + (chinese ? '\u5df2\u5c55\u5f00\u547d\u4ee4\uff1a\u8f93\u5165\u2248' : 'Expanded commands: input \u2248')
                        + totals.input.toLocaleString()
                        + (chinese ? ' \u00b7 \u8f93\u51fa\u2248' : ' \u00b7 output \u2248')
                        + totals.output.toLocaleString() + ' tokens'
                    : '');
            if (summary.textContent !== text) summary.textContent = text;
            summary.title = details;
            activeSummaries.add(summary);
        }
        for (const summary of document.querySelectorAll('.codex-vs-output-tokens')) {
            if (!activeSummaries.has(summary)) summary.remove();
        }
    }

    function scheduleUpdate() {
        if (updateScheduled) return;
        updateScheduled = true;
        requestAnimationFrame(updateOutputs);
    }

    function onMutation(records) {
        for (const record of records) {
            const target = record.target.nodeType === 1 ? record.target : record.target.parentElement;
            if (target && target.closest(outputSelector)) {
                scheduleUpdate();
                return;
            }
            for (const node of record.addedNodes) {
                if (node.nodeType === 1 && (node.matches(outputSelector) || node.querySelector(outputSelector))) {
                    scheduleUpdate();
                    return;
                }
            }
        }
    }

    const style = document.createElement('style');
    style.textContent = [
        'html, body, #root { max-width: 100%; overflow-x: hidden !important; }',
        '[class~="group/output"] {',
        '  box-sizing: border-box; width: 100%; max-width: 100%; min-width: 0;',
        '  overflow-x: hidden !important;',
        '}',
        '[class~="group/output"] > div:first-child {',
        '  box-sizing: border-box; width: 100%; max-width: 100%; min-width: 0;',
        '  overflow-x: hidden !important; overflow-wrap: anywhere;',
        '  word-break: break-word; white-space: pre-wrap !important;',
        '}',
        '.codex-vs-output-tokens {',
        '  display: inline-block; min-width: 0; max-width: calc(100vw - 120px);',
        '  flex: 0 1 auto; margin-left: 4px; overflow: hidden;',
        '  color: var(--color-token-text-tertiary, var(--vscode-descriptionForeground));',
        '  font: 11px var(--vscode-font-family, sans-serif);',
        '  line-height: 20px; text-overflow: ellipsis; white-space: nowrap;',
        '}'
    ].join('\n');
    (document.head || document.documentElement).appendChild(style);

    // Observe output changes; periodic scans also catch turns rendered without an output node.
    new MutationObserver(onMutation).observe(document.documentElement, {
        childList: true,
        characterData: true,
        subtree: true
    });
    window.setInterval(scheduleUpdate, 500);
    scheduleUpdate();
})();
