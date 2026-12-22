using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AppleMusicController;

internal readonly record struct Layout(Keys First, Keys Second)
{
    internal static readonly Layout Default = new(Keys.F13, Keys.F14);
    internal static readonly Layout Alternate = new(Keys.Control | Keys.Alt | Keys.F7, Keys.Control | Keys.Alt | Keys.F8);
    internal Keys this[int i] => i == 0 ? First : Second;
    internal static string Label(Keys key) => new KeysConverter().ConvertToInvariantString(key) ?? key.ToString();
    internal static bool Valid(Keys key)
    {
        if ((key & ~(Keys.KeyCode | Keys.Control | Keys.Alt | Keys.Shift)) != 0) return false;
        var k = key & Keys.KeyCode;
        if (k == Keys.F12) return false; // Reserved by Windows for the debugger.
        return k is >= Keys.F1 and <= Keys.F24 or >= Keys.A and <= Keys.Z
            or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.Divide
            or Keys.Insert or Keys.Delete or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
            or Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Space or Keys.Scroll
            or >= Keys.OemSemicolon and <= Keys.Oemtilde or >= Keys.OemOpenBrackets and <= Keys.OemQuotes
            or Keys.OemBackslash;
    }
    internal string Encode() => $"{(int)First},{(int)Second}";
    internal static Layout Decode(string text)
    {
        if (text.Trim() == "alternate") return Alternate;
        var pair = text.Trim().Split(',');
        if (pair.Length == 2 && int.TryParse(pair[0], out int a) && int.TryParse(pair[1], out int b)
            && a != b && Valid((Keys)a) && Valid((Keys)b)) return new((Keys)a, (Keys)b);
        return Default;
    }
}

internal enum Gesture { None, Tap, Volume }
internal sealed class Press
{
    internal bool Down { get; private set; }
    private bool held;
    private long start, next, last = -1000;

    internal void Begin(long now)
    {
        if (Down || now - last < 200) return;
        Down = true;
        held = false;
        start = last = now;
        next = now + 500;
    }

    internal Gesture Tick(long now, bool down)
    {
        if (!Down) return Gesture.None;
        Down = down;
        if (!down) return held ? Gesture.None : now - start >= 500 ? Gesture.Volume : Gesture.Tap;
        if (now < next) return Gesture.None;
        held = true;
        next = now + 150;
        return Gesture.Volume;
    }
}

internal sealed class Hotkeys : NativeWindow, IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 20 };
    private readonly Dictionary<Keys,int> ids = new();
    private Press[] presses = { new(), new() };
    private int serial;
    internal Layout Current { get; private set; } = Layout.Default;
    internal event Action<Command>? Pressed;
    internal event Action<int>? Adjust;
    internal bool Active => ids.Count == 2;

    internal Hotkeys()
    {
        CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
        timer.Tick += (_, _) => Poll();
    }

    internal string? Bind(Layout layout)
    {
        if (layout.First == layout.Second || !Layout.Valid(layout.First) || !Layout.Valid(layout.Second))
            return "请选择两个不同的有效按键。";
        var added = new Dictionary<Keys,int>();
        foreach (var key in new[] { layout.First, layout.Second })
        {
            if (ids.ContainsKey(key)) continue;
            uint mods = 0x4000u | (key.HasFlag(Keys.Alt) ? 1u : 0u)
                | (key.HasFlag(Keys.Control) ? 2u : 0u) | (key.HasFlag(Keys.Shift) ? 4u : 0u);
            int id = 100 + (++serial % 40000);
            if (!RegisterHotKey(Handle, id, mods, (uint)(key & Keys.KeyCode)))
            {
                int error = Marshal.GetLastWin32Error();
                foreach (int registered in added.Values) UnregisterHotKey(Handle, registered);
                return $"{Layout.Label(key)} 注册失败（{error}），请检查快捷键占用。";
            }
            added.Add(key, id);
        }
        foreach (var old in ids.Keys.Where(k => k != layout.First && k != layout.Second).ToArray())
        {
            UnregisterHotKey(Handle, ids[old]);
            ids.Remove(old);
        }
        foreach (var pair in added) ids.Add(pair.Key, pair.Value);
        Current = layout;
        Reset();
        return null;
    }

    private void Reset()
    {
        timer.Stop();
        presses = new Press[] { new(), new() };
    }

    internal void Suspend()
    {
        Reset();
        foreach (int id in ids.Values) UnregisterHotKey(Handle, id);
        ids.Clear();
    }

    protected override void WndProc(ref Message msg)
    {
        if (msg.Msg == 0x0312 && Active)
        {
            int i = msg.WParam.ToInt32() == ids[Current.First] ? 0 : 1;
            if (msg.WParam.ToInt32() == ids[Current[i]])
            {
                presses[i].Begin(Environment.TickCount64);
                timer.Start();
            }
        }
        base.WndProc(ref msg);
    }

    private void Poll()
    {
        for (int i = 0; i < 2; i++)
        {
            if (!presses[i].Down) continue;
            bool down = GetAsyncKeyState((int)(Current[i] & Keys.KeyCode)) < 0;
            switch (presses[i].Tick(Environment.TickCount64, down))
            {
                case Gesture.Tap: Pressed?.Invoke((Command)i); break;
                case Gesture.Volume: Adjust?.Invoke(i == 0 ? 1 : -1); break;
            }
        }
        if (!presses.Any(p => p.Down)) timer.Stop();
    }

    public void Dispose()
    {
        if (Handle == IntPtr.Zero) return;
        Suspend();
        timer.Dispose();
        DestroyHandle();
    }
}
