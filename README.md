# QuickCapture For CodeX/Antigravity快速截图

为 Codex 与 Antigravity 打造的快速截图插件。告别从截图 → 保存/复制 → 切回窗口 → 粘贴的繁琐流程，点击输入框旁按钮即可框选屏幕，并自动将截图填入当前 Agent 的消息发送栏。

| 客户端 | 使用方式 | 适用范围 |
| --- | --- | --- |
| 官方Codex | 托盘工具，截图后按 `Ctrl+V` 添加图片 | Microsoft Store安装的Windows桌面版 |
| Antigravity | 输入栏有截图按钮，确认后交给原有粘贴附件入口 | Windows 2.37.0官方原版或指定简体中文补丁 |
| 桑多涅Codex | 输入栏原有截图按钮，确认后加入附件 | 已带截图桥接和匹配文件校验值的Windows分享版 |

从本项目的Releases下载所需的ZIP，完整解压后查看其中的README。官方Codex版运行 `QuickCapture.exe`，按 `Ctrl+Alt+S` 截图，按 `Ctrl+Alt+Shift+S` 可保留窗口。两个带输入栏按钮的版本可按住 `Alt` 点击来保留窗口。框选后按 `Enter` 确认，按 `Esc` 或右键取消。

仓库包含截图引擎及适配源码。可执行文件随Releases分发。Antigravity补丁由安装脚本在用户本机生成，安装前校验版本和原始文件哈希。

截图引擎源自SandroneCodex local project，原版权声明及MIT许可见 [LICENSE](LICENSE)。本项目为第三方适配。
