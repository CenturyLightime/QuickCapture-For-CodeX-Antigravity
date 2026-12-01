# QuickCapture for Antigravity

适用于Windows Antigravity 2.37.0官方原版，也支持[对应的简体中文补丁](https://github.com/antigravity-cn-community/Antigravity-Chinese-Localization/releases/tag/v2.37.0)。同一个安装包会自动识别版本。请确认 `node.exe` 可用，然后保存工作并完全退出Antigravity。

把ZIP完整解压，在解压目录打开PowerShell并运行：

```powershell
.\Install.ps1
```

如果应用装在其他位置，使用 `.\Install.ps1 -AppDir 'D:\path\to\antigravity'`。重启应用后，截图按钮位于「＋」和模型选择器之间。普通点击最小化，按住Alt点击保留窗口。确认选区后，图片交给当前输入框。

如需恢复，退出应用后运行 `.\Install.ps1 -Uninstall`。脚本会恢复安装前对应的原版或汉化版文件，并保留备份。应用更新后应等待对应版本的补丁。
