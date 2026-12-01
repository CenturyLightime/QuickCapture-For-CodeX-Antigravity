# QuickCapture for Sandrone Codex

适用于已带截图桥接的桑多涅Codex Windows分享版。兼容版本原本就有截图按钮。这个包可以校验适配文件，或补齐丢失的文件。

退出桑多涅Codex，完整解压ZIP，在解压目录打开PowerShell：

```powershell
.\Install.ps1 -ThemeDir 'D:\path\to\Windows-Portable'
```

`ThemeDir`应是包含 `engine` 目录和 `integrity.json` 的安装根目录。安装脚本会核对主题清单，保留现有的本地修改。重启主题后可在输入栏使用截图按钮。
