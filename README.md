# Apple Music Controller

在 Windows 11 上用手柄背键控制 Apple Music。程序通过 Windows 全局热键接收键盘输入，使用 GSMTC 向 Apple Music 的媒体会话发送指令。没有找到 Apple Music 时不会改为控制其他播放器。

## 开始使用

1. 安装 .NET 8 桌面运行时和 Windows 版 Apple Music。启动 Apple Music，选好播放队列，先播放一首歌。
2. 启动 `publish\AppleMusicController.exe`。程序留在通知区域，不显示主窗口。点击托盘图标可以检查连接、直接切歌、选择快捷键或退出。
3. 在手柄配件软件里将两个背键设为键盘按键，使用单击模式，关闭连发、宏循环及额外的手柄按键输出。要跨游戏使用，请保存为通用配置。
4. 用背键测试。若键盘快捷键生效但背键无效，请确认配件能输出键盘按键。有的配件只能复制原有手柄按钮。

| 功能 | 默认 | 备用 |
| --- | --- | --- |
| 播放或暂停 | F13 | Ctrl + Alt + F7 |
| 下一首 | F14 | Ctrl + Alt + F8 |

如果配件没有 F13/F14，先在托盘的「快捷键方案」选择备用，再修改背键映射。备用组合可能与其他软件或游戏快捷键冲突。按键被占用时会提示，切换失败会保留已注册的方案。程序使用系统防连发，同一按键另有 200 毫秒防抖。两次媒体请求重叠时会忽略后一次。

## 运行与隐私

- 无需游戏插件、管理员权限、Apple ID 凭据或网络服务。不会自动打开 Apple Music、改变音量或检测车辆状态。游戏电台需要自行关闭。
- 默认不新建自启项。可在托盘菜单切换「登录时启动」。移动或删除程序前请先取消自启并退出。自启使用当前用户的 Windows Run 注册表项。
- 快捷键方案保存在 `%LOCALAPPDATA%\AppleMusicController\keys.txt`。退出后释放热键。
- 如果没有媒体会话，请在 Apple Music 手动开始播放，然后检查连接。应用未发布媒体会话、队列不可跳过、游戏独占键盘输入等情况可能影响控制。

## 构建与验证

Windows 11 x64 和 .NET 8 SDK，在仓库目录执行。重新发布及自测前请退出托盘程序，避免文件锁定或热键被占用。

```powershell
dotnet publish -c Release -o publish
dotnet .\publish\AppleMusicController.dll --self-test
dotnet .\publish\AppleMusicController.dll --diagnose
```

自测会短暂注册两套快捷键，模拟事件验证过滤、冲突和防抖。诊断只读显示 Apple Music 播放状态与可用控制，不会切歌。发布时请保留整个 publish 目录。
