using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

namespace AgentTools.Services;

internal static class CodexOfficialWebViewShell
{
    internal const string OfficialExtensionVersion = "26.5527.31454";
    internal const string AssetHostName = "codex-assets.local";
    internal const string ShellHostName = "codex-shell.local";

    // The import names and exports in the adapter match the bundled webview version.
    private const string RouterModule = "chunk-LFPYN7LY-opOFrGLI.js";
    private const string ReactModule = "jsx-runtime-CiQ1k8xo.js";
    private const string RouterAdapterModule = "codex-visual-studio-router.js";

    private static readonly Regex RelativeAssetRegex = new(
        "\\b(src|href)=([\"'])\\./([^\"']+)\\2",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private const string WebView2TransportAdapter = @"
<script>
(function () {
  'use strict';
  if (!window.chrome || !window.chrome.webview) {
    return;
  }
  window.chrome.webview.addEventListener('message', function (event) {
    switch (event.data?.type) {
      case 'navigate-to-route':
      case 'navigate-back':
      case 'navigate-forward':
      case 'focus-composer':
        window.dispatchEvent(new CustomEvent('codex-vs-router-message', { detail: event.data }));
        return;
    }
    window.dispatchEvent(new MessageEvent('message', {
      data: event.data,
      origin: window.location.origin,
      source: window
    }));
  });
})();
</script>";

    private const string DisplayScaleAdapter = @"
<style>:root { zoom: var(--codex-vs-display-zoom, normal); }</style>
<script>
(function () {
  'use strict';
  var displayScale;
  var browserZoom;
  var resolution;

  function update() {
    var pixelRatio = window.devicePixelRatio;
    if (!resolution || !resolution.matches) {
      if (resolution) resolution.removeEventListener('change', update);
      resolution = window.matchMedia('(resolution: ' + pixelRatio + 'dppx)');
      resolution.addEventListener('change', update);
    }

    // Chromium can update its monitor scale asynchronously after WPF moves.
    var correction = displayScale * browserZoom / pixelRatio;
    var style = document.documentElement.style;
    if (Math.abs(correction - 1) < 0.01) {
      style.removeProperty('--codex-vs-display-zoom');
    } else {
      style.setProperty('--codex-vs-display-zoom', correction);
    }
  }

  window.addEventListener('message', function (event) {
    var data = event.data;
    if (data && data.type === 'display-scale-changed' && data.displayScale > 0 && data.browserZoom > 0) {
      displayScale = data.displayScale;
      browserZoom = data.browserZoom;
      update();
    }
  });
})();
</script>";

    private const string ThemeAdapter = @"
<script>
(function () {
  'use strict';
  function apply(theme) {
    if (!theme || typeof theme !== 'object') return;
    var root = document.documentElement;
    var colors = theme.colors || {};
    Object.keys(colors).forEach(function (name) {
      if (/^--[A-Za-z0-9_.-]+$/.test(name) && typeof colors[name] === 'string') {
        root.style.setProperty(name, colors[name]);
      }
    });
    var variant = theme.variant === 'light' ? 'light' : 'dark';
    root.style.colorScheme = variant;
    root.classList.toggle('light', variant === 'light');
    root.classList.toggle('dark', variant === 'dark');
    if (document.body) {
      document.body.classList.toggle('light', variant === 'light');
      document.body.classList.toggle('dark', variant === 'dark');
    }
  }
  window.addEventListener('message', function (event) {
    var data = event.data;
    if (data && data.type === 'theme-updated') {
      apply(data.theme || data);
    }
  });
})();
</script>";

    private const string DockedViewportStyle = @"
<style id=""codex-vs-docked-viewport-style"">
.app-shell-main-content-viewport,
.app-shell-main-content-frame {
  min-width: 0;
  max-width: 100%;
}
.app-shell-main-content-viewport {
  overflow-x: clip !important;
}
</style>";

    private const string ComposerHeightStyle = @"
<style id=""codex-vs-composer-height-style"">
[data-codex-composer][style*=""min-height: 2.75rem""] {
  min-height: 5.5rem !important;
}
</style>";

    public static string Build(
        string resourceRoot,
        string webviewId,
        string locale,
        CodexVisualStudioTheme theme,
        string? initialRoute = null,
        bool diagnosticLoggingEnabled = false)
    {
        var indexPath = Path.Combine(resourceRoot, "webview", "index.html");
        var shimPath = Path.Combine(resourceRoot, "codex-acquire-vscode-api-shim.js");
        var historyGuardPath = Path.Combine(resourceRoot, "codex-visual-studio-history-guard.js");
        var diagnosticsPath = Path.Combine(resourceRoot, "codex-visual-studio-diagnostics.js");
        var localizationPath = Path.Combine(resourceRoot, "codex-visual-studio-localization.js");
        var outputTokensPath = Path.Combine(resourceRoot, "codex-visual-studio-output-tokens.js");
        var attachmentDropPath = Path.Combine(resourceRoot, "codex-visual-studio-attachment-drop.js");
        var missingPath = Array.Find(new[]
        {
            indexPath, shimPath, historyGuardPath, diagnosticsPath, localizationPath,
            outputTokensPath, attachmentDropPath, Path.Combine(resourceRoot, RouterAdapterModule),
            Path.Combine(resourceRoot, "webview", "assets", RouterModule),
            Path.Combine(resourceRoot, "webview", "assets", ReactModule)
        }, path => !File.Exists(path));
        if (missingPath is not null)
        {
            throw new FileNotFoundException("The bundled Codex webview is incomplete.", missingPath);
        }

        var html = File.ReadAllText(indexPath)
            .Replace("<!-- PROD_BASE_TAG_HERE -->", string.Empty)
            .Replace("<!-- PROD_CSP_TAG_HERE -->", string.Empty);
        html = Regex.Replace(html, "<base\\b[^>]*>", string.Empty, RegexOptions.IgnoreCase);
        html = RelativeAssetRegex.Replace(
            html,
            match => string.Format(
                "{0}={1}https://{2}/webview/{3}{1}",
                match.Groups[1].Value,
                match.Groups[2].Value,
                AssetHostName,
                match.Groups[3].Value));
        html = AppendWebviewIdToModuleEntrypoint(html, webviewId);
        html = Regex.Replace(
            html,
            "<html\\s+lang=([\"'])[^\"']*\\1",
            "<html lang=\"" + WebUtility.HtmlEncode(NormalizeLocale(locale)) + "\"",
            RegexOptions.IgnoreCase);

        var startupRoute = NormalizeRoute(initialRoute);
        var routeSuffix = startupRoute.IndexOfAny(new[] { '?', '#' });
        var startupPath = routeSuffix < 0 ? startupRoute : startupRoute.Substring(0, routeSuffix);
        var meta = "<meta name=\"codex-version\" content=\"" + OfficialExtensionVersion + "\">\n"
            + "<meta name=\"codex-session-id\" content=\"vs-" + WebUtility.HtmlEncode(webviewId) + "\">\n"
            + "<meta name=\"codex-build-flavor\" content=\"prod\">\n"
            + "<meta name=\"codex-view-kind\" content=\"sidebar\">\n"
            + "<meta name=\"codex-diagnostic-logging-enabled\" content=\""
            + (diagnosticLoggingEnabled ? "true" : "false")
            + "\">\n"
            + "<meta name=\"initial-route\" content=\"" + WebUtility.HtmlEncode(startupPath) + "\">\n"
            + "<meta name=\"codex-vs-startup-route\" content=\"" + WebUtility.HtmlEncode(startupRoute) + "\">";
        html = Regex.Replace(
            html,
            "(<meta\\s+name=([\"'])viewport\\2[^>]*>)",
            match => match.Value + "\n" + meta,
            RegexOptions.IgnoreCase);

        var shim = AdaptShimForWebView2(File.ReadAllText(shimPath));
        var historyGuard = File.ReadAllText(historyGuardPath);
        var diagnostics = File.ReadAllText(diagnosticsPath);
        var localization = File.ReadAllText(localizationPath);
        var outputTokens = File.ReadAllText(outputTokensPath);
        var attachmentDrop = File.ReadAllText(attachmentDropPath);
        var assetOrigin = "https://" + AssetHostName + "/";
        var assetDirectory = assetOrigin + "webview/assets/";
        var routerUrl = assetDirectory + RouterModule;
        var importMap = "<script type=\"importmap\">{\"imports\":{"
            + "\"" + routerUrl + "\":\"" + assetOrigin + RouterAdapterModule + "\","
            + "\"codex-bundled-router\":\"" + routerUrl + "\","
            + "\"codex-bundled-react\":\"" + assetDirectory + ReactModule + "\"}}</script>\n";
        var injection = importMap + "<style>" + theme.ToCss() + "</style>\n"
            + DockedViewportStyle + "\n"
            + ComposerHeightStyle + "\n"
            + ThemeAdapter + "\n"
            + WebView2TransportAdapter + "\n"
            + DisplayScaleAdapter + "\n"
            + "<script>" + shim + "</script>\n"
            + "<script>" + historyGuard + "</script>\n"
            + "<script>" + diagnostics + "</script>\n"
            + "<script>" + localization + "</script>\n"
            + "<script>" + outputTokens + "</script>\n";
        injection += "<script>" + attachmentDrop + "</script>\n";
        html = Regex.Replace(
            html,
            "(<script\\b(?=[^>]*\\btype=([\"'])module\\2)[^>]*>)",
            match => injection + match.Value,
            RegexOptions.IgnoreCase);
        return html;
    }

    internal static string AdaptShimForWebView2(string shim)
    {
        const string parentTransport = "window.parent.postMessage({ channel: CHANNEL, webviewId: webviewId, message: message }, '*');";
        const string nativeTransport = "window.chrome.webview.postMessage({ channel: CHANNEL, webviewId: webviewId, message: message });";
        if (shim.IndexOf(parentTransport, StringComparison.Ordinal) < 0)
        {
            throw new InvalidDataException("The bundled Codex VS Code API shim has an unexpected transport shape.");
        }

        return shim.Replace(parentTransport, nativeTransport);
    }

    private static string AppendWebviewIdToModuleEntrypoint(string html, string webviewId)
    {
        return Regex.Replace(
            html,
            "(<script\\b(?=[^>]*\\btype=([\"'])module\\2)(?=[^>]*\\bsrc=)[^>]*\\bsrc=([\"']))([^\"']+)(\\3)",
            match =>
            {
                var src = match.Groups[4].Value;
                var separator = src.IndexOf('?') >= 0 ? "&" : "?";
                return match.Groups[1].Value
                    + src
                    + separator
                    + "webviewId="
                    + Uri.EscapeDataString(webviewId)
                    + match.Groups[5].Value;
            },
            RegexOptions.IgnoreCase,
            TimeSpan.FromSeconds(1));
    }

    private static string NormalizeLocale(string locale)
    {
        return string.IsNullOrWhiteSpace(locale) ? "en-US" : locale.Trim();
    }

    private static string NormalizeRoute(string? route)
    {
        if (string.IsNullOrWhiteSpace(route))
        {
            return "/";
        }

        return route![0] == '/' ? route : "/" + route;
    }
}
