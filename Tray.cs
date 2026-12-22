using Microsoft.Win32;

namespace AppleMusicController;

internal sealed class Tray : ApplicationContext
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "AppleMusicController";
    private static readonly string Exe = $"\"{Application.ExecutablePath}\"";
    private static readonly string Preference = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName, "keys.txt");
    private readonly Hotkeys keys = new();
    private readonly ContextMenuStrip menu = new();
    private readonly NotifyIcon icon = new();
    private readonly ToolStripMenuItem standard = new("F13 / F14");
    private readonly ToolStripMenuItem alternate = new("Ctrl + Alt + F7 / F8");
    private readonly ToolStripMenuItem login = new("登录时启动");
    private readonly ToolStripMenuItem toggle = new();
    private readonly ToolStripMenuItem next = new();
    private readonly ToolStripMenuItem status = new("检查 Apple Music 连接");
    private bool busy, closed;

    internal Tray()
    {
        icon.Icon = SystemIcons.Application;
        icon.Text = "Apple Music Controller";
        icon.ContextMenuStrip = menu;
        icon.Visible = true;
        icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) menu.Show(Cursor.Position); };
        standard.Click += (_, _) => Bind(false, true);
        alternate.Click += (_, _) => Bind(true, true);
        toggle.Click += (_, _) => Send(Command.Toggle);
        next.Click += (_, _) => Send(Command.Next);
        status.Click += (_, _) => Send(null);
        keys.Pressed += cmd => Send(cmd);
        var layouts = new ToolStripMenuItem("快捷键方案");
        layouts.DropDownItems.AddRange(new ToolStripItem[] { standard, alternate });
        menu.Items.AddRange(new ToolStripItem[] { toggle, next, status, new ToolStripSeparator(), layouts, login });
        menu.Items.Add("退出", null, (_, _) => ExitThread());
        login.Click += (_, _) => Safe(() =>
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (login.Checked) key.DeleteValue(AppName, false);
            else key.SetValue(AppName, Exe);
            login.Checked = Equals(key.GetValue(AppName), Exe);
        });
        bool alt = false;
        Safe(() => alt = File.Exists(Preference) && File.ReadAllText(Preference).Trim() == "alternate");
        Safe(() => login.Checked = Equals(Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue(AppName), Exe));
        Bind(alt, false);
    }

    private void Safe(Action action)
    {
        try { action(); } catch (Exception e) { Notice(e.Message); }
    }

    private void Bind(bool alt, bool save)
    {
        string? problem = keys.Bind(alt);
        if (problem != null) Notice(problem);
        standard.Checked = keys.Active && !keys.Alternate;
        alternate.Checked = keys.Active && keys.Alternate;
        toggle.Text = "播放 / 暂停    " + (keys.Active ? Hotkeys.Key(keys.Alternate, 0) : "快捷键未启用");
        next.Text = "下一首    " + (keys.Active ? Hotkeys.Key(keys.Alternate, 1) : "快捷键未启用");
        icon.Text = "Apple Music Controller · " + (keys.Active ? (keys.Alternate ? alternate.Text : standard.Text) : "按键冲突");
        if (save && problem == null) Safe(() =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Preference)!);
            File.WriteAllText(Preference, alt ? "alternate" : "default");
        });
    }

    private void Notice(string message)
    {
        if (!closed) icon.ShowBalloonTip(2500, "Apple Music Controller", message, ToolTipIcon.Info);
    }

    private async void Send(Command? cmd)
    {
        if (closed || busy) return;
        busy = true;
        try
        {
            var result = await Player.Run(cmd).WaitAsync(TimeSpan.FromSeconds(5));
            if (closed) return;
            status.Text = "检查连接 · " + result;
            if (cmd == null || !result.StartsWith("已切换")) Notice(result);
        }
        catch (Exception ex) { Notice(ex.Message); }
        finally { busy = false; }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !closed)
        {
            closed = true;
            keys.Dispose();
            icon.Visible = false;
            icon.Dispose();
            menu.Dispose();
        }
        base.Dispose(disposing);
    }
}
