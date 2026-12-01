using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class QuickCapture : Form
{
    private const int HotkeyMessage = 0x0312;
    private const uint ControlAlt = 0x0003;
    private const uint Shift = 0x0004;
    private const uint NoRepeat = 0x4000;
    private const string OfficialPackage = "OpenAI.Codex_2p2nqsd0c76g0";
    private readonly NotifyIcon tray;
    private bool busy;

    private delegate bool EnumerateWindow(IntPtr window, IntPtr state);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumerateWindow enumerate, IntPtr state);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetPackageFamilyName(IntPtr process, ref uint length, StringBuilder name);

    private QuickCapture()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("框选截图（Ctrl+Alt+S）", null, (sender, args) => StartCapture(false));
        menu.Items.Add("保留 Codex 窗口（Ctrl+Alt+Shift+S）", null, (sender, args) => StartCapture(true));
        menu.Items.Add(new ToolStripSeparator());
        var exit = menu.Items.Add("退出", null, (sender, args) => Application.ExitThread());
        menu.Opening += (sender, args) => exit.Enabled = !busy;
        tray = new NotifyIcon {
            Icon = SystemIcons.Application, Text = "Codex 快速截图",
            ContextMenuStrip = menu, Visible = true
        };
        tray.MouseDoubleClick += (sender, args) => { if (args.Button == MouseButtons.Left) StartCapture(false); };
        bool normal = RegisterHotKey(Handle, 1, ControlAlt | NoRepeat, (uint)Keys.S);
        bool retained = RegisterHotKey(Handle, 2, ControlAlt | Shift | NoRepeat, (uint)Keys.S);
        if (!normal || !retained) Notify("部分截图快捷键被占用，请使用托盘菜单。", ToolTipIcon.Warning);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == HotkeyMessage)
        {
            StartCapture(message.WParam.ToInt32() == 2);
            return;
        }
        base.WndProc(ref message);
    }

    private static uint OfficialWindowPid(IntPtr window)
    {
        if (!IsWindowVisible(window) || IsIconic(window) || GetWindowTextLength(window) == 0) return 0;
        uint pid;
        GetWindowThreadProcessId(window, out pid);
        var process = OpenProcess(0x1000, false, pid);
        if (process == IntPtr.Zero) return 0;
        try
        {
            uint length = 128;
            var family = new StringBuilder((int)length);
            return GetPackageFamilyName(process, ref length, family) == 0 &&
                String.Equals(family.ToString(), OfficialPackage, StringComparison.OrdinalIgnoreCase) ? pid : 0;
        }
        finally { CloseHandle(process); }
    }

    private static uint FindOfficialCodex()
    {
        uint owner = OfficialWindowPid(GetForegroundWindow());
        if (owner != 0) return owner;
        EnumWindows((window, state) => {
            owner = OfficialWindowPid(window);
            return owner == 0;
        }, IntPtr.Zero);
        return owner;
    }

    private static byte[] RunCapture(uint owner, bool keepVisible)
    {
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Codex.Screenshot.exe");
        string arguments = owner == 0 ? "" : "--owner-pid " + owner + (keepVisible ? " --keep-visible" : "");
        using (var process = Process.Start(new ProcessStartInfo(path, arguments) {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        }))
        {
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(110000))
            {
                try { process.Kill(); } catch (InvalidOperationException) {}
                throw new TimeoutException("截图工具等待超时。");
            }
            if (process.ExitCode != 0) throw new InvalidOperationException(errors.GetAwaiter().GetResult().Trim());
            string encoded = output.GetAwaiter().GetResult().Trim();
            return encoded.Length == 0 ? null : Convert.FromBase64String(encoded);
        }
    }

    private async void StartCapture(bool keepVisible)
    {
        if (busy) return;
        busy = true;
        try
        {
            uint owner = FindOfficialCodex();
            byte[] bytes = await Task.Run(() => RunCapture(owner, keepVisible));
            if (bytes == null) return;
            using (var png = new MemoryStream(bytes))
            using (var source = Image.FromStream(png))
            using (var bitmap = new Bitmap(source))
                Clipboard.SetDataObject(ClipboardImage(bitmap, png), true, 10, 100);
            Notify("PNG 已复制。在 Codex 输入框按 Ctrl+V 添加。", ToolTipIcon.Info);
        }
        catch (Exception error)
        {
            Notify("截图未完成：" + error.Message, ToolTipIcon.Error);
        }
        finally { busy = false; }
    }

    private static DataObject ClipboardImage(Bitmap bitmap, MemoryStream png)
    {
        png.Position = 0;
        var data = new DataObject();
        data.SetImage(bitmap);
        data.SetData("PNG", false, png);
        return data;
    }

    private void Notify(string text, ToolTipIcon icon)
    {
        tray.ShowBalloonTip(3500, "Codex 快速截图", text, icon);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnregisterHotKey(Handle, 1);
            UnregisterHotKey(Handle, 2);
            tray.Visible = false;
            tray.ContextMenuStrip.Dispose();
            tray.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--self-test")
        {
            using (var bitmap = new Bitmap(2, 3))
            using (var png = new MemoryStream())
            {
                bitmap.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                var data = ClipboardImage(bitmap, png);
                return data.GetDataPresent(DataFormats.Bitmap) && data.GetDataPresent("PNG", false) &&
                    png.ReadByte() == 0x89 ? 0 : 2;
            }
        }
        if (args.Length == 1 && args[0] == "--find-codex")
            return FindOfficialCodex() == 0 ? 3 : 0;
        bool first;
        using (var single = new Mutex(true, @"Local\CodexQuickCapture", out first))
        {
            if (!first) return 0;
            Application.EnableVisualStyles();
            using (var quickCapture = new QuickCapture())
                Application.Run();
        }
        return 0;
    }
}
