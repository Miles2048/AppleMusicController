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
        standard.Click += (_, _) => Bind(Layout.Default, true);
        alternate.Click += (_, _) => Bind(Layout.Alternate, true);
        toggle.Click += (_, _) => Send(Command.Toggle);
        next.Click += (_, _) => Send(Command.Next);
        status.Click += (_, _) => Send(null);
        keys.Pressed += cmd => Send(cmd);
        keys.Adjust += AdjustVolume;
        menu.Items.Add("自定义快捷键…", null, (_, _) => EditKeys());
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
        var selected = Layout.Default;
        Safe(() => selected = File.Exists(Preference) ? Layout.Decode(File.ReadAllText(Preference)) : Layout.Default);
        Safe(() => login.Checked = Equals(Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue(AppName), Exe));
        Bind(selected, false);

    }

    private void Safe(Action action)
    {
        try { action(); } catch (Exception e) { Notice(e.Message); }
    }

    private bool adjusting;
    private long lastWarning = -10000;

    private async void AdjustVolume(int direction)
    {
        if (closed || adjusting) return;
        adjusting = true;
        try
        {
            int level = await Task.Run(() => MusicVolume.ReadOrStep(direction));
            if (closed) return;
            if (level < 0) Warn("未找到 Apple Music 音量会话，请先播放歌曲。");
            else icon.Text = $"Apple Music · 应用音量 {level}%";
        }
        catch (Exception ex) { Warn(ex.Message); }
        finally { adjusting = false; }
    }

    private void Warn(string message)
    {
        long now = Environment.TickCount64;
        if (now - lastWarning < 10000) return;
        lastWarning = now;
        Notice(message);
    }

    private void EditKeys()
    {
        if (editor != null) { editor.Activate(); return; }
        var original = keys.Current;
        keys.Suspend();
        using var dialog = new KeyEditor(original, value => Bind(value, true));
        editor = dialog;
        menu.Enabled = false;
        try { dialog.ShowDialog(); }
        finally
        {
            editor = null;
            menu.Enabled = true;
            if (!closed && !keys.Active)
            {
                Bind(original, false);

            }
        }
    }

    private KeyEditor? editor;

    private string? Bind(Layout layout, bool save)
    {
        var original = keys.Current;
        bool wasActive = keys.Active;
        string? problem = keys.Bind(layout);
        if (save && problem == null)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Preference)!);
                File.WriteAllText(Preference + ".tmp", layout.Encode());
                File.Move(Preference + ".tmp", Preference, true);
            }
            catch (Exception ex)
            {
                keys.Suspend();
                if (wasActive) keys.Bind(original);
                problem = ex.Message;
            }
        }
        standard.Checked = keys.Active && keys.Current == Layout.Default;
        alternate.Checked = keys.Active && keys.Current == Layout.Alternate;
        toggle.Text = "播放 / 暂停（长按音量 +）    " + (keys.Active ? Layout.Label(keys.Current.First) : "未注册");
        next.Text = "下一首（长按音量 −）    " + (keys.Active ? Layout.Label(keys.Current.Second) : "未注册");
        icon.Text = keys.Active ? "Apple Music Controller" : "Apple Music Controller · 按键冲突";
        if (problem != null && editor == null) Notice(problem);
        return problem;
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
