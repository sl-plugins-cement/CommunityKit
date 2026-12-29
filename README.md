# CommunityKit

English | [简体中文](README.zh-CN.md)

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

## Recommended open-source plugins

Common open-source plugins for community servers, all with a LabAPI version. Each is maintained by its own author; check its
repository for the license and supported game versions, and try it on a test server before installing.

**Basics**

- MvpSystem (round MVP and music box): https://github.com/MedveMarci/MvpSystem
- SecretLabNAudio (audio library, needed for MVP music): https://github.com/Axwabo/SecretLabNAudio
- PlayerBadge (player badges, simple): https://github.com/kldhsh123/PlayerBadge
- CustomBadges (custom and rainbow badges; use this or PlayerBadge): https://github.com/jikekei/CustomBadges
- RespawnTimer (respawn countdown): https://github.com/MedveMarci/RespawnTimer
- KeycardInventoryBypass (open doors with a keycard in the inventory): https://github.com/jikekei/KeycardInventoryBypass
- UltimateAFK (AFK detection and replacement): https://github.com/NotBrendan/UltimateAFK-LabAPI
- ModeratorTools (staff tools): https://github.com/Axwabo/ModeratorTools

**Optional**

- XpSystem (levels and XP): https://github.com/MedveMarci/XpSystem
- LobbyScpSelector (pre-round lobby and SCP selection): https://github.com/jikekei/LobbyScpSelector
- WarmupScpSelector (warmup space station and SCP selection; use this or LobbyScpSelector; build from source): https://github.com/SL-114514NM/scpsl-custom-room-plugin
- ScpSwap (swap SCP roles): https://github.com/NotBrendan/ScpSwap-LabAPI
- SpectatorList (spectator list): https://github.com/NotBrendan/SpectatorList-LabAPI
- Infinite_Ammo (infinite reserve ammo): https://github.com/jikekei/Infinite_Ammo
- ScpProximityChat (SCP proximity voice chat): https://github.com/Axwabo/ScpProximityChat
- CxChat (text chat): https://github.com/mahuateng497/SCP_SL_Lab_Chat_Plugin
- AdminAudit (admin action audit): https://github.com/jikekei/AdminAudit
- AutoEvent (minigames): https://github.com/MedveMarci/AutoEvent

**Dependencies**

- HintServiceMeow (hint framework, needed by HsmAdapter and CxChat on 14.x): https://github.com/MeowServer/HintServiceMeow

## License

[MIT](LICENSE)
