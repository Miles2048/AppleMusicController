using System.Runtime.InteropServices;

namespace AppleMusicController;

internal sealed class Hotkeys : NativeWindow, IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    private const uint NoRepeat = 0x4000;
    private const int First = 101;
    private readonly long[] last = { -1000, -1000 };
    internal event Action<Command>? Pressed;
    internal bool Active { get; private set; }
    internal bool Alternate { get; private set; }
    internal static string Key(bool alt, int index) =>
        alt ? (index == 0 ? "Ctrl + Alt + F7" : "Ctrl + Alt + F8") : (index == 0 ? "F13" : "F14");

    internal Hotkeys() => CreateHandle(new CreateParams { Parent = new IntPtr(-3) });

    internal string? Bind(bool alternate)
    {
        if (Active && Alternate == alternate) return null;
        uint mods = NoRepeat | (alternate ? 3u : 0u);
        uint key = (uint)(alternate ? Keys.F7 : Keys.F13);
        int start = First + (alternate ? 2 : 0);
        // Keep both old bindings until both new ones have succeeded.
        for (int i = 0; i < 2; i++)
        {
            if (RegisterHotKey(Handle, start + i, mods, key + (uint)i)) continue;
            int error = Marshal.GetLastWin32Error();
            if (i == 1) UnregisterHotKey(Handle, start);
            return $"{Key(alternate, i)} 注册失败（{error}），可能被其他应用占用。";
        }
        Unbind();
        Alternate = alternate;
        Active = true;
        return null;
    }

    private void Unbind()
    {
        if (!Active) return;
        int start = First + (Alternate ? 2 : 0);
        UnregisterHotKey(Handle, start);
        UnregisterHotKey(Handle, start + 1);
        Active = false;
    }

    protected override void WndProc(ref Message msg)
    {
        if (msg.Msg == 0x0312) Dispatch(msg.WParam.ToInt32(), Environment.TickCount64);
        base.WndProc(ref msg);
    }

    internal void Dispatch(int id, long now)
    {
        if (Active)
        {
            int i = id - First - (Alternate ? 2 : 0);

            if ((uint)i < 2 && now - last[i] >= 200)
            {
                last[i] = now;
                Pressed?.Invoke((Command)i);
            }
        }
    }

    public void Dispose() { Unbind(); if (Handle != IntPtr.Zero) DestroyHandle(); }
}
