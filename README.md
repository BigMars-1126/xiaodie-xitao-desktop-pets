<div align="center">

# 小蝶和汐桃

**一对会互相回应的 Windows 2.5D 桌宠**

[下载 Windows x64 运行包](https://github.com/BigMars-1126/xiaodie-xitao-desktop-pets/releases/latest/download/Xiaodie-Xitao-Desktop-Pets-win-x64.zip)　·　[全部版本与校验值](https://github.com/BigMars-1126/xiaodie-xitao-desktop-pets/releases)　·　[使用说明](docs/QUICKSTART.txt)

![小蝶给读书中的汐桃递茶，汐桃也会回应。两人交换分工后，汐桃给小蝶加油。](docs/demo.gif)

</div>

小蝶是粉发、戴双发夹的女孩，汐桃是端着饭碗的蓝鲸女仆。她们能单独住在桌面上，也能并排聊天、传星星、掷骰子。装有兼容客户端时，小蝶会显示 ChatGPT 的工作状态，汐桃会显示 DeepSeek Harness 的工作状态。

## 第一次运行

1. 下载上方的 **Windows x64 运行包**，在资源管理器中选「全部解压」。GitHub 自动生成的 Source code 压缩包只含源码。
2. 双击 **`Start-Pets.exe`**。两只桌宠会在屏幕右下角出现。只想开一只时，直接运行 `pets\Xiaodie.exe` 或 `pets\Xitao.exe`。
3. 把她们拖到同一高度并排站好，右键空闲角色，进入「和小蝶互动」或「和汐桃互动」，选 **「随机来一个」**。

建议使用 Windows 10/11 x64、.NET Framework 4.8 和支持 OpenGL 帧缓冲的显卡驱动。桌宠的基础动作和双人互动无需登录，无需 API 密钥，也无需自行安装开发工具。当前发行包未签名，可对照同一版本的 `SHA256SUMS.txt` 校验。

## 她们会做什么

| 场景 | 可见的动作 |
| --- | --- |
| 两人都闲 | 打招呼、分享点心、一起蹦蹦、看书、吹泡泡、传星星、转圈、打盹、哼歌、比手气 |
| 只有一人忙 | 另一只会加油、陪读、送茶、送花或点亮星座。忙的一方用表情和气泡回应，工作计时继续 |
| 两人都忙 | 各自显示自己的任务状态和用时。执行或回答时使用电脑，查资料时拿书。进入思考、处理、重试或等待阶段时保留工作道具 |

两组事件分别随机抽取，每组抽完后重新打乱。哼歌只显示音符，全程静音。气泡使用预置台词。演示动图用模拟任务触发程序中的真实动作。

拖动换位置，滚轮缩放，点头顶、脸、发饰或裙子触发动作，双击转圈。右键可调整置顶、锁定、节能和托盘选项。两边都勾选「靠近时自动互动」时才会自动发起。两只都设为 260 px 时，建议相隔约 140 到 240 px。

## 可选的启动联动

先把解压目录放到固定位置。右键小蝶勾选「跟随 ChatGPT 启动和退出」，右键汐桃勾选「跟随 DeepSeek 启动和退出」。两边分别设置，新电脑默认关闭。启用后，程序会在当前用户的启动文件夹创建带 `--follow` 的快捷方式。后台监听只负责跟随相应客户端。客户端最小化或留在托盘时，角色仍会显示。

升级、移动或移除前，先取消这两个选项并退出桌宠。更新后再重新勾选。只需手动启动时可一直保持关闭。

## 本地状态与隐私

- **小蝶**通过 Windows SQLite 只读查询 `%USERPROFILE%\.codex` 下的 `state_5.sqlite` 和 `thread_history_1.sqlite`。查询会话标识、来源、任务状态、步骤类型和时间，不查询标题、正文或工具参数。右键「显示 ChatGPT 工作状态」可以关闭读取。
- **汐桃**使用 DeepSeek Harness 自带的 Node 运行时，在内存中解析 `%USERPROFILE%\.dsh\sessions` 或 `DSH_HOME\sessions` 下的近期会话事件。窗口接收状态、任务数和时间。程序不会把会话上传或另存。跟随启动和工作状态读取是两项不同的功能。
- 两只桌宠通过当前 Windows 会话的共享内存同步站位、互动时机、角色分工和随机结果。设置保存在 `%LOCALAPPDATA%\XiaodiePet` 与 `%LOCALAPPDATA%\XitaoPet`。发行包没有携带个人配置、登录凭据或聊天记录。
- 状态依赖本机客户端进程与本地记录格式。只使用网页版、其他 API 客户端或不同版本的数据格式时，可能显示未启动、在线或未同步。角色仍能独立运行。

## 从源码构建

安装 Visual Studio 2022 Build Tools 的 .NET 桌面生成工具和 .NET Framework 4.8 开发工具，在仓库根目录运行 PowerShell。

```powershell
.\build.ps1
.\tools\Test-DesktopPets.ps1 -Xitao .\src\Xitao -Xiaodie .\src\Xiaodie
```

运行包与校验值位于 `dist\`。测试需要可用的 OpenGL 环境，使用隔离的随机通道和模拟工作状态。运行测试不会注册启动项。单独构建任一角色可使用各自源码目录里的 `build.ps1`。两只桌宠应使用同一个发行版本。

## 许可

代码采用 [MIT](LICENSE) 许可。图标、角色与动作素材的使用说明见 [ARTWORK.md](ARTWORK.md)。这是独立的非官方项目，与相关客户端厂商没有隶属关系。
