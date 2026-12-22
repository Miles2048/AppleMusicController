using NAudio.CoreAudioApi;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AppleMusicController;

internal static class MusicVolume
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetPackageFamilyName(IntPtr process, ref uint length, StringBuilder family);

    internal static bool IsMusic(string name, string family) =>
        (name.Equals("AppleMusic", StringComparison.OrdinalIgnoreCase) || name.Equals("AMPLibraryAgent", StringComparison.OrdinalIgnoreCase)) &&
        family.Equals("AppleInc.AppleMusicWin_nzyj5cx40ttqa", StringComparison.OrdinalIgnoreCase);

    private static bool Verified(uint pid)
    {
        if (pid == 0 || pid > int.MaxValue) return false;
        try
        {
            using var process = Process.GetProcessById((int)pid);
            if (process.ProcessName is not ("AppleMusic" or "AMPLibraryAgent")) return false;
            uint length = 256;
            var family = new StringBuilder((int)length);
            return GetPackageFamilyName(process.Handle, ref length, family) == 0 &&
                   IsMusic(process.ProcessName, family.ToString());
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    internal static float Step(float volume, int direction) =>
        Math.Clamp(volume + Math.Sign(direction) * 0.02f, 0, 1);

    // Direction zero is strictly read-only. Never touch an endpoint volume or system sounds.
    internal static int ReadOrStep(int direction)
    {
        using var devices = new MMDeviceEnumerator();
        int result = -1;
        foreach (var device in devices.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        using (device)
        {
            try
            {
                var sessions = device.AudioSessionManager.Sessions;
                for (int i = 0; i < sessions.Count; i++)
                {
                    using var session = sessions[i];
                    if (!Verified(session.GetProcessID)) continue;
                    var volume = session.SimpleAudioVolume;
                    if (volume == null) continue;
                    var before = volume.Volume;
                    if (direction != 0) volume.Volume = Step(before, direction);
                    result = (int)Math.Round(volume.Volume * 100);
                }
            }
            catch (COMException) { /* A disconnected output must never trigger a master volume fallback. */ }
        }
        return result;
    }
}
