using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AgentTools.Services;
using Xunit;

namespace AgentTools.Tests;

public sealed class CodexOfficialWebViewShellTests
{
    [Fact]
    public void OfficialShellUsesWebView2TransportThemeLocaleAndFrozenAssets()
    {
        var resourceRoot = ResolveResourceRoot();
        Assert.True(File.Exists(Path.Combine(resourceRoot, "webview", "index.html")));
        Assert.True(File.Exists(Path.Combine(resourceRoot, "codex-acquire-vscode-api-shim.js")));
        Assert.True(File.Exists(Path.Combine(resourceRoot, "codex-visual-studio-history-guard.js")));
        Assert.True(File.Exists(Path.Combine(resourceRoot, "codex-visual-studio-diagnostics.js")));
        Assert.True(File.Exists(Path.Combine(resourceRoot, "codex-visual-studio-output-tokens.js")));
        Assert.True(File.Exists(Path.Combine(resourceRoot, "codex-visual-studio-attachment-drop.js")));
        var theme = CodexVisualStudioTheme.Create(
            "test-dark",
            "dark",
            new Dictionary<string, string>
            {
                ["--vscode-foreground"] = "#f4f4f5",
                ["--vscode-sideBar-background"] = "#202020"
            });

        var html = CodexOfficialWebViewShell.Build(
            resourceRoot,
            "test-webview",
            "pt-BR",
            theme,
            "/settings",
            diagnosticLoggingEnabled: true);

        Assert.Contains("https://" + CodexOfficialWebViewShell.AssetHostName + "/webview/assets/", html);
        Assert.Contains("window.chrome.webview.postMessage", html);
        Assert.DoesNotContain("window.parent.postMessage({ channel: CHANNEL", html);
        Assert.Contains("name=\"codex-version\"", html);
        Assert.Contains("name=\"initial-route\" content=\"/settings\"", html);
        Assert.Contains("name=\"codex-diagnostic-logging-enabled\" content=\"true\"", html);
        Assert.Contains("<html lang=\"pt-BR\"", html);
        Assert.Contains("webviewId=test-webview", html);
        Assert.Contains("--vscode-sideBar-background:#202020", html);
        Assert.Contains("history-load-older", html);
        Assert.Contains("history-auto-compact-set", html);
        Assert.Contains("content-visibility: auto", html);
        Assert.Contains("codex-vs-history-window", html);
        Assert.DoesNotContain("codex-vs-back-to-chat", html);
        Assert.DoesNotContain("Voltar ao chat", html);
        Assert.Contains("codex-vs-recent-history", html);
        Assert.Contains("recent-history-request", html);
        Assert.Contains("Hist\\u00f3rico de tarefas", html);
        Assert.Contains("console-error:", html);
        Assert.Contains("diagnostic-settings-request", html);
        Assert.Contains("codex-vs-diagnostics-setting", html);
        Assert.Contains("codex-vs-output-tokens", html);
        Assert.Contains("type: 'drop-files'", html);
        Assert.Contains("postMessageWithAdditionalObjects", html);
        Assert.Contains("webkitGetAsEntry", html);
        Assert.Contains("turn.querySelectorAll(outputSelector)", html);
        Assert.Contains("forkControl.after(badge)", html);
        Assert.DoesNotContain("document.querySelectorAll(outputSelector)", html);
        Assert.Contains("totals.input.toLocaleString()", html);
        Assert.Contains("totals.output.toLocaleString()", html);
        Assert.DoesNotContain("window.setInterval(scheduleUpdate, 500)", html);
        Assert.Contains("visibleTokens.toLocaleString()", html);
        Assert.Contains("formatElapsed(totals.duration)", html);
        Assert.Contains("overflow-x: hidden", html);
        Assert.Contains("codex-vs-docked-viewport-style", html);
        Assert.Contains(".app-shell-main-content-viewport", html);
        Assert.Contains("overflow-x: clip !important", html);
        Assert.Contains("codex-vs-composer-height-style", html);
        Assert.Contains("[data-codex-composer][style*=\"min-height: 2.75rem\"]", html);
        Assert.Contains("min-height: 5.5rem !important", html);
        Assert.Contains("white-space: pre-wrap", html);
        Assert.Contains("normalized === '/settings/general-settings'", html);
        Assert.Contains("!diagnosticLoggingEnabled", html);
        Assert.DoesNotContain("PROD_BASE_TAG_HERE", html);
        Assert.DoesNotContain("PROD_CSP_TAG_HERE", html);
    }

    [Fact]
    public void OfficialShellStartsTheRouterOnTheRestoredConversation()
    {
        var html = CodexOfficialWebViewShell.Build(
            ResolveResourceRoot(),
            "reattached-webview",
            "en-US",
            CodexVisualStudioTheme.Create("test", "dark", new Dictionary<string, string>()),
            "/local/test-conversation?turn=$1&view=details#last");

        Assert.Contains("name=\"initial-route\" content=\"/local/test-conversation\"", html);
        Assert.Contains("name=\"codex-vs-startup-route\" content=\"/local/test-conversation?turn=$1&amp;view=details#last\"", html);
        Assert.Contains("https://codex-assets.local/codex-visual-studio-router.js", html);
        Assert.Contains("new CustomEvent('codex-vs-router-message', { detail: event.data })", html);
        Assert.InRange(html.IndexOf("type=\"importmap\"", StringComparison.Ordinal),
            0, html.IndexOf("type=\"module\"", StringComparison.Ordinal) - 1);
    }

    [Fact]
    public void DiagnosticLoggingIsOffByDefaultInTheGeneratedShell()
    {
        var resourceRoot = ResolveResourceRoot();
        var html = CodexOfficialWebViewShell.Build(
            resourceRoot,
            "diagnostics-default",
            "en-US",
            CodexVisualStudioTheme.Create("test", "dark", new Dictionary<string, string>()));

        Assert.Contains("name=\"codex-diagnostic-logging-enabled\" content=\"false\"", html);
    }

    [Fact]
    public void ChineseLocaleIsPassedToOfficialWebViewAndHostControls()
    {
        var html = CodexOfficialWebViewShell.Build(
            ResolveResourceRoot(),
            "chinese-webview",
            "zh-CN",
            CodexVisualStudioTheme.Create("test", "dark", new Dictionary<string, string>()));

        Assert.Contains("<html lang=\"zh-CN\"", html);
        Assert.Contains("historyTitle: '任务历史'", html);
        Assert.Contains("compact: '压缩上下文'", html);
        Assert.Contains("label: '启用诊断日志'", html);
        Assert.Contains("document.documentElement.lang = data.locale", html);
        Assert.Contains("data.type === 'locale-updated'", html);
        Assert.Contains("['Ask Codex anything. @ to use plugins or mention files', '可向 Codex 询问任何事。输入 @ 使用插件或提及文件']", html);
        Assert.Contains("['Log out', '退出登录']", html);

        var localeAsset = Directory.GetFiles(
            Path.Combine(ResolveResourceRoot(), "webview", "assets"),
            "zh-CN-*.js").Single();
        var translations = File.ReadAllText(localeAsset);
        Assert.Contains("\"composer.permissionsDropdown.fullAccess.shortLabel\":`完全访问`", translations);
        Assert.Contains("\"composer.mode.local\":`本地模式`", translations);
    }

    [Fact]
    public void ShimAdaptationRejectsAnUnknownTransportShape()
    {
        Assert.Throws<InvalidDataException>(() =>
            CodexOfficialWebViewShell.AdaptShimForWebView2("window.parent.postMessage('different');"));
    }

    private static string ResolveResourceRoot()
    {
        var outputRoot = Path.Combine(AppContext.BaseDirectory, "UI", "CodexWebview");
        if (File.Exists(Path.Combine(outputRoot, "webview", "index.html")))
        {
            return outputRoot;
        }

        return Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "AgentTools",
            "UI",
            "CodexWebview"));
    }
}
