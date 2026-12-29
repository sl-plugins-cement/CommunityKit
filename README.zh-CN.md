# CommunityKit

[English](README.md) | 简体中文

CommunityKit 包含两部分：

- [可直接安装的插件](#插件)：社区服常用功能合集，所有功能默认关闭，按需开启；
- [共享源码](#共享源码)：供插件开发者使用。

## 插件

适用于 SCP:SL 14.2 与 LabAPI 1.1，不使用 Harmony 补丁。

### 安装

1. 安装 [HintServiceMeow](https://github.com/MeowServer/HintServiceMeow/releases) 5.5 及其依赖 `0Harmony.dll`。
2. 从 [Releases](https://github.com/sl-plugins-cement/CommunityKit/releases) 下载压缩包，将 `CommunityKit.dll` 和 `HsmAdapter.dll` 放入 `LabAPI/plugins/<端口>/`（或 `global`）。`HsmAdapter.dll` 只能保留一份。
3. 启动一次服务器，然后编辑 `LabAPI/configs/<端口>/CommunityKit/config.yml` 并重启。

### 功能

| 配置项 | 效果 |
| --- | --- |
| `infinite_ammo` | 无限子弹：备弹不会耗尽，仍需换弹 |
| `infinite_stamina` | 人类无限体力 |
| `cola_no_damage` | 可乐（SCP-207）不掉血 |
| `scp_items_compatible` | 可乐、反可乐、洗手液（SCP-1853）相互兼容，不中毒、不爆炸 |
| `scp500_full_heal` | SCP-500 一次性回满血 |
| `scp500_keeps_scp_effects` | SCP-500 不消除可乐、反可乐和洗手液效果 |
| `scp500_keeps_negative_effects` | SCP-500 不消除中毒、烧伤等负面效果 |
| `candy` | 粉糖概率、每条命可拿的糖果数量 |
| `scp_regen` | SCP 静止回血 |
| `hud` | 屏幕显示：自身效果与剩余时长、队友血量、观战人数、重生倒计时 |
| `surrender` | 投降：D 级人员和科学家在玩家控制台输入 `.tx` 后，与对方阵营不能互相伤害或捆绑，撤离后加入对方阵营 |
| `civilian_protection` | 保护未武装的 D 级人员和科学家，敌对人类无法伤害他们，直到他们主动攻击 |
| `guard_escape` | 保安下班：保安可以撤离并变更角色 |

游戏内文字默认为中文，设置 `language: en` 可切换为英文。

### 限制

- 万圣节糖果内置于游戏的万圣节版本，插件无法在其他时间开启。活动期间，粉糖概率和糖果数量设置同样有效。
- 如果其他插件已提供相同功能（例如 RespawnTimer 或糖果插件），请只开启其中一个。
- 出生保护请使用游戏自带的服务器设置 `spawn_protect_enabled`。

### 编译

将 [HsmAdapter](https://github.com/sl-plugins-cement/HsmAdapter) 克隆到本仓库旁边，然后运行：

```powershell
dotnet build plugin/CommunityKit.csproj -c Release
```

如果专用服务器不在默认的 Steam 目录，请传入 `-p:SCP_SL_MANAGED=<路径>`。

## 共享源码

社区服插件的共享源码，涵盖成长奖励、回合信息和 HUD 定位。有了它，等级、称号、状态 HUD 这类服务器专属插件不必在每个服务器上重写一遍。插件会把这些源码直接编译进自己的程序集，因此无需附带额外的 DLL，两个插件之间也不会出现版本冲突。文字、颜色、奖励数值、存储方式和布局仍由各插件自行决定。

适用于 SCP:SL 14.x 与 LabAPI 1.1，通过 [HsmAdapter](https://github.com/sl-plugins-cement/HsmAdapter) 显示内容。

### 使用方法

在项目自身的属性之后导入 props 文件。游戏、LabAPI 和 HsmAdapter 的引用由导入方项目提供，其中 `ScpRoster` 需要 `Pooling`。

```xml
<Import Project="$(CommunityKitProps)" Condition="'$(CommunityKitProps)' != '' And Exists('$(CommunityKitProps)')" />
```

将本仓库克隆到插件旁边，并把 `CommunityKitProps` 设为 `CommunityKit.props` 的完整路径，可以写在项目文件里，也可以通过 `-p:CommunityKitProps=<路径>/CommunityKit.props` 传入。发布包含这些文件的源码时，请一并保留本项目的 `LICENSE`。除 `PanelPosition` 需要由 LabAPI 的 YAML 配置序列化外，其余类型均为 `internal`。

### 内容

| 类型 | 功能 |
| --- | --- |
| `Players` | `IsReal`（排除主机、假人和 NPC）、`Real`，以及 `CountVisibleSpectators`（不计入监管模式的管理员和用 `setspectatable` 隐藏的玩家） |
| `TextSafety.Plain` | 让玩家文本可以安全用于提示和广播：标记字符替换为外观相近的全角字符，去除控制字符，截断时不会拆开代理对或组合字符（由多个部分组成的 emoji 仍可能从中间断开） |
| `RespawnClock` | 指定阵营或任意阵营的下一波重生，遵循原生 `WaveManager`/`WaveTimer` 规则：回合状态、正在到达的波次、Deadman Switch 暂停、管理员冻结、重生令牌耗尽、30 秒暂停线和到场动画 |
| `RoundAwards` | 由原生事件产生的奖励时机：击杀敌人、逃脱（每条命一次）、发电机解锁与启动（均标明是否为该发电机本回合首次）、口袋空间内的死亡（归功于将其送入的 SCP-106），以及每次命中对敌方 SCP 造成的生命值伤害。仅限进行中的回合、真实玩家和敌对目标。奖励数值以及 SCP-049-2 是否算作 SCP 由插件决定 |
| `DoNotTrackStore<T>` | 为任意进度存储加上“请勿追踪”（Do Not Track）支持：记录仅在本次会话内保留，进服时删除已存数据，玩家断线后的变更会被丢弃 |
| `HudGeometry`、`PanelPosition` | 可配置的面板位置、屏幕范围检查，以及 `EndLineAt`（让右对齐的 HSM 文本在 x 400 到 1800 之间的任意位置结束） |
| `LaneWarnings` | HsmAdapter 拒绝显示某个 HUD 栏位时，每个栏位只记录一行日志 |
| `ColorRamp` | 用于进度条和仪表的均匀渐变色 |
| `ScpRoster` | SCP 阵营全员的生命值、最大生命值、休谟护盾和所在区域（SCP-079 为当前摄像头所在区域和辅助电力，无生命数据），顺序固定，SCP-049-2 排在最后；附中文区域名 |

HsmAdapter 只发送文字有变化的行，因此插件可以用定时器重绘所有栏位。

右对齐的提示会在提示框右边缘 x 1560 处结束，并忽略 X。`EndLineAt` 会在带正负值的 `<space>` 后追加一个透明字符，作为该行真正的最后一个字符。这样，可见文字可以在边缘左侧结束，也可以超出边缘最多 240 px，在 16:9 和 16:10 下都不会超出屏幕。该行本身仍在提示框边缘结束，所以不会换行。观战者屏幕上的原生选项复选框大约从 x 1635 开始，因此观战者会看到的文字应在其左侧结束。

### 检查

```powershell
dotnet run --project tests/KitChecks.csproj -c Release
```

检查内容包括文本清理、波次计时计算、“请勿追踪”记录和渐变色。依赖游戏的部分由各个使用方插件在客户端中实测。

## 推荐开源插件

社区服常用的开源插件，均有 LabAPI 版本。各插件由其作者维护，许可证与支持的游戏版本以各仓库为准；安装前请先在测试服验证。

**基础**

- MvpSystem（MVP 结算与音乐盒）：https://github.com/MedveMarci/MvpSystem
- SecretLabNAudio（音频库，播放 MVP 音乐需要）：https://github.com/Axwabo/SecretLabNAudio
- PlayerBadge（玩家称号，简单版）：https://github.com/kldhsh123/PlayerBadge
- CustomBadges（自定义称号、彩虹称号，与 PlayerBadge 二选一）：https://github.com/jikekei/CustomBadges
- RespawnTimer（重生倒计时）：https://github.com/MedveMarci/RespawnTimer
- KeycardInventoryBypass（背包钥匙卡直接开门）：https://github.com/jikekei/KeycardInventoryBypass
- UltimateAFK（挂机检测与替换）：https://github.com/NotBrendan/UltimateAFK-LabAPI
- ModeratorTools（管理员工具）：https://github.com/Axwabo/ModeratorTools

**可选**

- XpSystem（等级经验）：https://github.com/MedveMarci/XpSystem
- LobbyScpSelector（开局大厅与 SCP 自选）：https://github.com/jikekei/LobbyScpSelector
- WarmupScpSelector（候场空间站与 SCP 自选，与 LobbyScpSelector 二选一，需自行编译）：https://github.com/SL-114514NM/scpsl-custom-room-plugin
- ScpSwap（SCP 角色交换）：https://github.com/NotBrendan/ScpSwap-LabAPI
- SpectatorList（观战者列表）：https://github.com/NotBrendan/SpectatorList-LabAPI
- Infinite_Ammo（无限备弹）：https://github.com/jikekei/Infinite_Ammo
- ScpProximityChat（SCP 近距离语音）：https://github.com/Axwabo/ScpProximityChat
- CxChat（文字聊天）：https://github.com/mahuateng497/SCP_SL_Lab_Chat_Plugin
- AdminAudit（管理员操作审计）：https://github.com/jikekei/AdminAudit
- AutoEvent（小游戏活动）：https://github.com/MedveMarci/AutoEvent

**前置依赖**

- HintServiceMeow（提示框架，HsmAdapter 和 CxChat 在 14.x 上需要）：https://github.com/MeowServer/HintServiceMeow

## 许可证

[MIT](LICENSE)
