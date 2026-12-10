# Agent_Tools

Agent_Tools 让你在 Visual Studio 2022 和 Visual Studio 2026 中使用本机 Codex。你可以直接在 IDE 内讨论代码、审查选中内容、请求实现修改，并为会话添加项目文件、目录和截图。

## 功能

- **在 IDE 内聊天。** 支持普通模式和计划模式，可查看实时回复、工具操作、审批和交互式问题。
- **移动窗口时继续会话。** 聊天面板支持停靠、浮动和重新停靠。切换后打开原来的会话，聊天界面按目标屏幕的显示缩放调整。
- **拖入截图和项目资料。** 截图可以直接拖入输入框或从剪贴板粘贴，作为图片附件。文件和文件夹以原始本地路径加入上下文。
- **从代码进入会话。** 在编辑器中右键添加选区、请求代码审查或实现，也可从解决方案资源管理器添加文件。输入 `@` 可搜索解决方案文件。
- **管理长会话。** 从历史记录继续会话，按需加载较早消息，或压缩上下文。输出支持 Markdown、代码差异和 Mermaid 图表。
- **独立设置。** 在单独标签页中配置模型、推理强度、工作目录、审批、沙箱和 MCP。支持简体中文，并适配 Visual Studio 的浅色和深色主题。

## 安装要求

- 64 位 Visual Studio 2022 或 Visual Studio 2026，包含核心编辑器组件。
- .NET Framework 4.7.2 或更高版本。
- 本机已安装 Codex CLI，并已通过 `codex login` 登录或配置自己的模型提供方。

安装扩展后，通过 `视图 → Codex` 打开聊天面板。如果 Visual Studio 找不到 Codex CLI，可以在扩展设置中指定可执行文件路径。

项目作者为 **OlEven**。Agent_Tools 由社区独立维护，使用当前 Windows 用户的本地 Codex 环境。 [使用说明](https://github.com/steven31580064-droid/AgentTools#readme) · [版本日志](https://github.com/steven31580064-droid/AgentTools/blob/main/CHANGELOG.md)
