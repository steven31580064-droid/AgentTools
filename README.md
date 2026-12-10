# Agent_Tools

Agent_Tools 是适用于 64 位 Visual Studio 2022 和 Visual Studio 2026 的 Codex 扩展。它通过本机的 `codex app-server` 将聊天、代码审查和代码修改接入 Visual Studio。当前版本为 **1.0.0**，项目作者为 **OlEven**。这是独立维护的社区项目。 [版本日志](CHANGELOG.md)

## 功能

| 功能 | 使用方式 |
| --- | --- |
| 聊天与历史会话 | 在 IDE 内使用普通模式或计划模式，查看实时输出、工具操作和审批请求，并从历史记录打开已有会话。计划模式中的补充提问可在单独窗口回答。 |
| 停靠与浮动 | 将 Codex 面板停靠在 Visual Studio 内，或移动到独立窗口。WebView 重建时恢复当前会话，跨屏时按目标屏幕缩放调整文字和布局。 |
| 截图、文件和文件夹 | 将截图拖入输入框，或粘贴剪贴板中的截图。拖入本地文件和文件夹可把原始路径加入聊天上下文。也可通过输入框的文件选择入口添加文件。 |
| 项目上下文 | 在输入框使用 `@文件名` 查找解决方案中的文件。在编辑器中选择代码并通过右键菜单添加到会话、审查或请求实现，也可从解决方案资源管理器右键添加文件。 |
| 长会话 | 按需加载较早消息，支持手动压缩上下文。启用自动压缩后，已完成的轮次达到 85% 上下文使用率时可触发压缩。 |
| 输出和设置 | 支持 Markdown、代码差异和 Mermaid。设置在独立标签页打开，可配置 Codex 路径、工作目录、模型、推理强度、回复详略、审批、沙箱和 MCP。界面适配 Visual Studio 主题，支持简体中文。 |

现代界面使用 WebView2。加载失败时可切换到经典界面，并从经典界面重新尝试启动现代界面。

## 使用前准备

- Visual Studio 2022 或 Visual Studio 2026，64 位，包含 Visual Studio 核心编辑器组件。
- .NET Framework 4.7.2 或更高版本。
- 在本机安装 Codex CLI。扩展使用当前 Windows 用户的 Codex 登录会话或本地提供方配置。

## 安装和使用

1. 在终端运行 `codex --version`，确认本机可以调用 Codex CLI。
2. 运行 `codex login` 登录，或在 `~/.codex/config.toml` 中配置自己的模型提供方。
3. 安装 Agent_Tools 的 VSIX 文件，然后启动 Visual Studio。 [GitHub 发布页](https://github.com/steven31580064-droid/CodexVsix/releases)
4. 通过 `视图 → Codex` 打开聊天面板。可在设置中指定 Codex 可执行文件路径，也可配置 Visual Studio 命令 `View.VisualCodexStudio` 的快捷键。
5. 新建聊天，或从历史记录继续已有会话。需要让 Codex 查看截图、文件或目录时，将它拖入输入框。

## 本地数据

- 扩展设置保存在 `%LOCALAPPDATA%\AgentTools\settings.json`。Codex 登录和模型提供方配置由当前 Windows 用户的 Codex 环境管理。
- 可选诊断日志默认关闭，启用后保存在 `%LOCALAPPDATA%\AgentTools\logs`。
- 启用 IDE 上下文时，会话可使用当前文档、编辑器选区和已打开的文档。图片附件会由本机 Codex 运行时读取，应保留到该轮请求开始。

## 从源码构建

使用 Visual Studio 的 Developer PowerShell 运行以下命令。发布用 VSIX 由 Visual Studio 的 MSBuild 生成。

```powershell
dotnet restore CodexVs2026Extension.sln --locked-mode
dotnet test CodexVs2026Extension.sln -c Release --no-restore
MSBuild AgentTools\AgentTools.csproj /t:Build /m /p:Configuration=Release /p:BuildVsixPackage=true
.\scripts\Test-VsixPackage.ps1 -VsixPath .\AgentTools\AgentTools.vsix -ExpectedVersion 1.0.0
```

## 许可证

扩展源码采用 MIT 许可证。随包分发的组件和来源见第三方声明。 [MIT 许可证](LICENSE) · [第三方声明](THIRD-PARTY-NOTICES.md)
