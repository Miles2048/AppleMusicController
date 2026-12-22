# Apple Music Controller

English · [简体中文](README_CN.md)

Control Apple Music on Windows 11 with two global keyboard shortcuts. Map them to your controller’s back buttons to pause, skip tracks, or adjust music volume without leaving your game. The utility runs in the system tray and needs no game plugins.

## Controls

| Button | Tap and release | Hold for 0.5 seconds | Default | Alternate |
| --- | --- | --- | --- | --- |
| First | Play or pause | Raise Apple Music volume | F13 | Ctrl + Alt + F7 |
| Second | Next track | Lower Apple Music volume | F14 | Ctrl + Alt + F8 |

Holding a key changes the volume by 2 percentage points at a time, repeating about every 150 ms until you release it or reach 0% or 100%. Releasing after a hold never triggers a tap. The app ignores repeated presses of the same key within 200 ms and skips overlapping playback requests.

## Get started

1. Install Apple Music for Windows and the .NET 8 Desktop Runtime. If you cloned this repository, [build the app](#build-and-verify) first.
2. Play a song in Apple Music to establish a media session. Run `publish\AppleMusicController.exe`.
3. Click the Apple Music Controller icon in the Windows notification area. The interface is in Chinese. Choose **自定义快捷键…** (Custom shortcuts).
4. Click the button on the first row and press your preferred key or combination. Repeat for the second row, then select **保存** (Save). Esc cancels a recording. Global shortcuts are suspended while editing. Canceling the dialog restores your previous bindings.
5. In your controller software, such as Flydigi Space Station, map each back button to the corresponding keyboard shortcut. Keep the key pressed for as long as you hold the button. Disable turbo and timed macros so the app can distinguish taps from holds.

You can use letters, digits, arrow keys, most function keys, and combinations with Ctrl, Alt, or Shift. Avoid F12, system volume keys, and keys you use for typing or gameplay. If registration fails, try another combination. Selecting a preset from **快捷键方案** (Shortcut layout) replaces your custom bindings.

## Audio and troubleshooting

- Playback uses Windows Global System Media Transport Controls (GSMTC). Volume changes use NAudio.Wasapi’s `SimpleAudioVolume` for Apple Music sessions in the Windows volume mixer. The app’s own volume slider may show a different value.
- Only `AppleMusic` and `AMPLibraryAgent` processes in the Apple Music package qualify for volume changes. System volume, device mute, and other apps are left untouched.
- If no session is available, play a song manually and select **检查 Apple Music 连接** (Check connection) in the tray. If the volume is already at 100%, test volume down first.
- Some games capture keyboard input exclusively. Test your shortcuts outside the game first. The controller utility does not read game data, detect vehicle entry, or require Apple credentials or a network service.

## Preferences and startup

Shortcuts are stored in `%LOCALAPPDATA%\AppleMusicController\keys.txt`. Exiting the app releases the hotkeys.

Starting at sign-in is optional and off by default. Toggle **登录时启动** (Start at sign-in) in the tray menu. This uses the current user’s Windows Run registry key. Disable it and exit the app before moving or removing the program.

## Build and verify

Install the .NET 8 SDK. Exit any running copy before publishing. From the repository root, run these commands in PowerShell.

```powershell
dotnet publish -c Release -o publish
dotnet .\publish\AppleMusicController.dll --self-test
dotnet .\publish\AppleMusicController.dll --diagnose
```

The self-test briefly registers Ctrl + F21 and Shift + F22, simulates taps and holds, and checks application filtering and volume limits. Diagnostics report playback controls and session volume without changing playback or volume. A volume of `-1` means no matching audio session was found.

Keep the entire `publish` folder together when distributing the app.

## License

[MIT License](LICENSE) © 2026 Miles2048
