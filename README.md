# CommunityKit

Shared source for community-server plugins: the progression, round readouts and HUD placement that
server-specific bundles (levels, titles, a status HUD) otherwise rebuild for each server. A plugin
compiles these sources into its own assembly, so a server bundle ships no extra DLL and two plugins can
never load clashing versions. Each plugin keeps its own text, colours, award amounts, storage and layout.

The kit targets SCP:SL 14.x and LabAPI 1.1 and draws through [HsmAdapter](https://github.com/sl-plugins-cement/HsmAdapter).

## Use

Import the props file after the project's own properties. The importing project supplies the game,
LabAPI and HsmAdapter references, including `Pooling` for `ScpRoster`.

```xml
<Import Project="$(CommunityKitProps)" Condition="'$(CommunityKitProps)' != '' And Exists('$(CommunityKitProps)')" />
```

Clone this repository beside your plugin and set `CommunityKitProps` to the full path of `CommunityKit.props`,
in the project or with `-p:CommunityKitProps=<path>/CommunityKit.props`. Keep the kit's `LICENSE` with any source
release that includes these files. Types are `internal` except `PanelPosition`, which LabAPI's YAML config serializes.

## Contents

| Type | Provides |
| --- | --- |
| `Players` | `IsReal` (not the host, a dummy or an NPC), `Real`, and `CountVisibleSpectators`, which leaves out Overwatch staff and players hidden with `setspectatable` |
| `TextSafety.Plain` | Player text safe for hints and broadcasts: markup characters become full-width look-alikes, control characters go, and the cut never splits a surrogate pair or combining mark (joined emoji can still be cut between parts) |
| `RespawnClock` | The next wave for a faction or any faction, following the native `WaveManager`/`WaveTimer` rules: round state, a wave already arriving, the Deadman Switch hold, admin freezes, exhausted tokens, the 30-second pause hold and the arrival animation |
| `RoundAwards` | Award opportunities from native events: enemy kills, escapes (once per life), generator unlocks and activations (each with whether it is that generator's first this round), deaths in the pocket dimension credited to the SCP-106 that sent the victim there, and every hit's health damage to an enemy SCP. Live rounds, real players and enemies only. The plugin chooses amounts and whether SCP-049-2 counts as an SCP |
| `DoNotTrackStore<T>` | Do Not Track in front of any progress store: session-only records, stored data deleted on join, and changes dropped after a Do Not Track player disconnects |
| `HudGeometry`, `PanelPosition` | Configurable panel positions, on-screen checks, and `EndLineAt`, which ends right-aligned HSM text anywhere from x 400 to 1800 |
| `LaneWarnings` | One log line per HUD lane that HsmAdapter refused to show |
| `ColorRamp` | Even colour ramps for bars and meters |
| `ScpRoster` | Everyone on the SCP team with health, maximum health, Hume Shield and zone (SCP-079: its camera's zone and auxiliary power, no vitals), in a stable order with SCP-049-2 last; Chinese zone names |

HsmAdapter already sends only rows whose text changed, so plugins can redraw every lane on a timer.

Right-aligned hints end at the hint box edge, x 1560, and ignore X. `EndLineAt` appends a transparent
glyph after a signed `<space>`; it becomes the line's last glyph, so the visible text ends left of the
edge or up to 240 px past it, which stays on screen at 16:9 and 16:10. The line still ends at the box, so it
does not wrap. On a spectator's screen the native option checkboxes start near x 1635, so text that
spectators see should end left of that.

## Checks

```powershell
dotnet run --project tests/KitChecks.csproj -c Release
```

checks text cleaning, the wave-timer arithmetic, Do Not Track bookkeeping and colour ramps. The parts
that need the game are exercised by each consumer's client walkthroughs.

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

## License

[MIT](LICENSE)
