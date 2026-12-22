using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace AppleMusicController;

internal enum Command { Toggle, Next }

internal static class Player
{
    private const string AppId = "AppleInc.AppleMusicWin_nzyj5cx40ttqa!App";
    internal static bool Matches(string? id) =>
        string.Equals(id, AppId, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(id, "AppleMusic.exe", StringComparison.OrdinalIgnoreCase);

    // Query on demand so restarting Music never leaves us holding a stale session.
    internal static async Task<string> Run(Command? command)
    {
        var manager = await Manager.RequestAsync();
        var sessions = manager.GetSessions();
        var music = sessions.Where(s => Matches(s.SourceAppUserModelId))
            .OrderByDescending(s => s.GetPlaybackInfo()?.PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            .FirstOrDefault();
        if (music == null)
            return $"未发现 Apple Music 会话（系统共 {sessions.Count} 个）。请先在 Apple Music 播放一首歌。";

        var info = music.GetPlaybackInfo();
        var controls = info?.Controls;
        if (command == null)
            return $"Apple Music · {info?.PlaybackStatus} · 播放/暂停 {controls?.IsPlayPauseToggleEnabled} · 下一首 {controls?.IsNextEnabled}";

        bool ok = command == Command.Next
            ? await music.TrySkipNextAsync()
            : await Toggle(music, info);
        return ok ? (command == Command.Next ? "已切换下一首" : "已切换播放状态")
                  : "Apple Music 未接受请求，请检查播放队列。";
    }

    private static async Task<bool> Toggle(Session session,
        GlobalSystemMediaTransportControlsSessionPlaybackInfo? info)
    {
        if (info?.Controls?.IsPlayPauseToggleEnabled == true)
            return await session.TryTogglePlayPauseAsync();
        return info?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing
            ? await session.TryPauseAsync() : await session.TryPlayAsync();
    }
}
