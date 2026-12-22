# Apple Music Controller

[English](README.md) · 简体中文

Windows 11 托盘程序，用手柄背键或键盘在游戏中控制 Windows 版 Apple Music。无需游戏插件。

## 两个按键

| 动作 | 短按后松开 | 按住至少 0.5 秒 | 默认 | 备用 |
| --- | --- | --- | --- | --- |
| 第一键 | 播放 / 暂停 | 调高 Apple Music 应用音量 | F13 | Ctrl + Alt + F7 |
| 第二键 | 下一首 | 调低 Apple Music 应用音量 | F14 | Ctrl + Alt + F8 |

长按开始时调 2 个百分点，此后每约 150 毫秒调 2 个百分点，范围 0–100%。松开不再触发短按。短按在松手时执行。同键有 200 毫秒防抖，重叠的媒体请求会被忽略。

## 自定义快捷键

1. 安装 .NET 8 桌面运行时和 Windows 版 Apple Music。先在 Apple Music 播放一首歌，建立会话。
2. 运行 `publish\AppleMusicController.exe`。在 Windows 通知区域点击 Apple Music Controller 图标，选「自定义快捷键…」。
3. 点击第一行右侧按钮，按下所需按键。第二行同样操作，最后点「保存」。Esc 取消一次录入。编辑期间快捷键暂停，取消窗口会恢复原配置。
4. 飞智空间站里把两个背键分别映射到相同的键盘按键。使用按下持续、松开释放的普通映射，关闭连发和定时宏。只发送瞬时点击的映射无法区分长短按。
5. 支持常见字母、数字、方向键、功能键和 Ctrl、Alt、Shift 组合。避开系统保留键（含 F12）、系统音量键、游戏操作和打字常用键。若无法注册，换一组。切换托盘预设会替换自定义按键。

## 音量和媒体控制

- 播放和切歌使用 Windows GSMTC。音量通过 NAudio.Wasapi 的 SimpleAudioVolume 调节 Windows 音量混合器里的 Apple Music 应用会话，可能与播放器内部滑杆不同。
- 只允许 Apple Music 应用包内的 AppleMusic 和 AMPLibraryAgent 进程。不会调节系统主音量、其他应用、设备静音或其他媒体播放器。没有音频会话时会提示，先手动播放一次。若刚好已在 100%，先试调低。
- 程序不读取游戏内容，不检测上下车，不需要 Apple ID 或网络服务。部分独占输入的游戏可能拦截快捷键。
- 默认不新建自启项。可在托盘菜单切换「登录时启动」。移动或删除程序前请先取消自启并退出。自启使用当前用户的 Windows Run 注册表项。
- 设置保存在 `%LOCALAPPDATA%\AppleMusicController\keys.txt`。退出程序即释放热键。

## 构建与验证

使用 .NET 8 SDK，在项目目录运行。重新发布前退出托盘程序。

```powershell
dotnet publish -c Release -o publish
dotnet .\publish\AppleMusicController.dll --self-test
dotnet .\publish\AppleMusicController.dll --diagnose
```

自测短暂注册 Ctrl+F21 和 Shift+F22，模拟长短按并验证应用过滤和音量范围。诊断只读显示音量（-1 表示未找到会话）与可用媒体控制。分发时请保留整个 publish 目录。

## 开源协议

[MIT License](LICENSE) © 2026 Miles2048
