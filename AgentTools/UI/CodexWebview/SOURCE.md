# Codex webview bundle

This directory contains the frozen official Codex webview bundle used by
AgentTools. Its upstream components and licenses are documented in
`THIRD-PARTY-NOTICES.md` at the repository root.

The synchronized host target identifies the upstream UI as
`OpenAI.chatgpt` `26.5527.31454`. The Visual Studio host injects its own
WebView2 transport, IDE theme variables, locale, and app-server bridge at
runtime; the bundled UI assets are otherwise kept unchanged.

`codex-visual-studio-history-guard.js` is maintained by AgentTools. It adds
bounded history controls and browser-native lazy rendering for the bundled UI.

`codex-visual-studio-diagnostics.js` is also host-owned. It contributes the
opt-in diagnostics switch to the official settings surface while preserving
the frozen upstream bundle. Detailed browser logging remains disabled until
that setting is explicitly enabled.

Run `scripts/Sync-CodexWebview.ps1 -SourceRoot <resources-directory>` to
refresh this frozen copy. The source directory must contain `webview/index.html`
and `codex-acquire-vscode-api-shim.js`.
