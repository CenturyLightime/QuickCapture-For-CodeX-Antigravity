# QuickCapture For Codex / Antigravity

QuickCapture 是一款专为 **Windows** 打造的快速截图工具，支持 **官方 Codex**、**桑多涅 Codex** 与 **Antigravity**。悬停即可智能吸附窗口，拖拽支持跨屏自由框选；确认截图后，图片会自动填入当前输入框或写入剪贴板（视客户端版本而定）。

> 📦 **[前往 Releases 下载最新版本](https://github.com/CenturyLightime/QuickCapture-For-CodeX-Antigravity/releases/latest)**

## 选择你的版本

| 客户端 | 适用范围 | 截图入口 | 图片填入方式 |
| :--- | :--- | :--- | :--- |
| **官方 Codex** | Microsoft Store 安装的 Windows 桌面版 | 托盘菜单或全局快捷键 | 确认后写入剪贴板，在输入框按 `Ctrl+V` 粘贴 |
| **Antigravity** | Windows `2.37.0` 官方原版或[对应简体中文补丁版](https://github.com/antigravity-cn-community/Antigravity-Chinese-Localization/releases/tag/v2.37.0) | 输入框下方「＋」与模型选择器之间 | 确认后交给当前输入框的图片附件入口 |
| **桑多涅 Codex** | 已内置匹配截图桥接的 Windows 分享版 | 输入框旁的截图按钮 | 确认后自动添加到当前输入框 |

## 安装与使用

### 官方 Codex

1. 下载 [Codex-Quick-Capture-Windows.zip](https://github.com/CenturyLightime/QuickCapture-For-CodeX-Antigravity/releases/latest/download/Codex-Quick-Capture-Windows.zip) 并完整解压。
2. 运行目录中的 `QuickCapture.exe`（**请将解压后的两个 `.exe` 文件保留在同一目录下，勿单独移动**）。

**使用方式：**
- `Ctrl+Alt+S`：最小化 Codex 后开始截图。
- `Ctrl+Alt+Shift+S`：保留 Codex 窗口并开始截图。
- 也可通过 Windows 右下角托盘菜单选择上述两种模式。截图确认后，切回 Codex 输入框按 `Ctrl+V` 粘贴即可；退出托盘程序会自动释放快捷键。

---

### Antigravity

下载 [QuickCapture-Antigravity-Windows.zip](https://github.com/CenturyLightime/QuickCapture-For-CodeX-Antigravity/releases/latest/download/QuickCapture-Antigravity-Windows.zip)。安装脚本会自动识别支持的原版或汉化版，并在修改前备份对应的应用文件。

1. 确保系统环境可运行 `node.exe`，保存当前工作并**完全退出** Antigravity。
2. 完整解压 ZIP，在解压目录下打开 PowerShell，执行安装脚本：

   ```powershell
   .\Install.ps1
   ```

3. 重新打开 Antigravity，在输入框下方「＋」与模型选择器之间找到 **Quick capture**（或「快速截图」）按钮即可使用。

**常用维护命令：**
- **指定安装路径**：如果 Antigravity 安装在自定义目录，可通过 `-AppDir` 指定路径：
  ```powershell
  .\Install.ps1 -AppDir 'D:\path\to\Antigravity'
  ```
- **卸载还原**：先退出 Antigravity，再运行 `.\Install.ps1 -Uninstall` 即可恢复备份的原始文件。自定义安装目录需同时传入相同的 `-AppDir`。
- **版本兼容**：如客户端后续更新到其他版本，请留意 Releases 中的兼容说明。

---

### 桑多涅 Codex

兼容的 Windows 分享版通常已内置截图按钮。如遇截图组件缺失、需要检查或修复，请下载 [QuickCapture-Sandrone-Codex-Windows.zip](https://github.com/CenturyLightime/QuickCapture-For-CodeX-Antigravity/releases/latest/download/QuickCapture-Sandrone-Codex-Windows.zip)。

1. 完全退出桑多涅 Codex，完整解压 ZIP。
2. 在解压目录下打开 PowerShell，将下方路径替换为包含 `engine` 目录和 `integrity.json` 的安装根目录后运行：

   ```powershell
   .\Install.ps1 -ThemeDir 'D:\path\to\Windows-Portable'
   ```

## 截图操作

- **触发与保留窗口**：点击截图按钮默认最小化当前窗口；在 Antigravity 或桑多涅 Codex 中，按住 `Alt` 再点击按钮可**保留当前应用窗口不最小化**。
- **选择区域**：鼠标悬停可自动吸附目标窗口，按住左键拖拽可跨屏自由框选。
- **确认或取消**：点击确认按钮或按 `Enter` 完成截图；按 `Esc` 或点击**鼠标右键**取消捕捉。图片填入后不会自动发出，方便你补充文字后再手动发送。

## 许可证

截图引擎源自 SandroneCodex local project，原版权声明及 MIT 许可见 [LICENSE](https://github.com/CenturyLightime/QuickCapture-For-CodeX-Antigravity/blob/main/LICENSE)。
