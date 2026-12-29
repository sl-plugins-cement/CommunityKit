# CommunityKit

English | [简体中文](README.zh-CN.md)

CommunityKit is two things:

- an [installable plugin](#the-plugin) with popular community-server features, each off until you turn it on;
- [shared source](#shared-source) for plugin developers.

## The plugin

For SCP:SL 14.2 and LabAPI 1.1. No Harmony patches.

### Install

1. Install [HintServiceMeow](https://github.com/MeowServer/HintServiceMeow/releases) 5.5 and its `0Harmony.dll` dependency.
2. Download the zip from [Releases](https://github.com/sl-plugins-cement/CommunityKit/releases) and copy `CommunityKit.dll` and
   `HsmAdapter.dll` into `LabAPI/plugins/<port>/` (or `global`). Keep only one `HsmAdapter.dll`.
3. Start the server once, then edit `LabAPI/configs/<port>/CommunityKit/config.yml` and restart.

### Features

| Setting | Effect |
| --- | --- |
| `infinite_ammo` | Reserve ammo never runs out; magazines still need reloading |
| `infinite_stamina` | Humans never run out of stamina |
| `cola_no_damage` | SCP-207 no longer drains health |
| `scp_items_compatible` | SCP-207, SCP-207? and SCP-1853 work together: no poison, no explosion |
| `scp500_full_heal` | SCP-500 restores all health at once |
| `scp500_keeps_scp_effects` | SCP-500 leaves SCP-207, SCP-207? and SCP-1853 active |
| `scp500_keeps_negative_effects` | SCP-500 leaves effects such as poison and burns active |
| `candy` | Pink candy chance, and how many candies a player may take per life |
| `scp_regen` | SCPs that stand still regenerate health |
| `hud` | Active effects with time left, teammates with health, spectator count, respawn countdown |
| `surrender` | Class-D and Scientists type `.tx` in the player console: they and the other side can no longer hurt or cuff each other, and escaping joins that side |
| `civilian_protection` | Enemy humans cannot hurt unarmed Class-D and Scientists until they attack |
| `guard_escape` | Facility Guards can escape and change role |

On-screen text and replies are Chinese by default; set `language: en` for English.

### Limits

- Halloween candies are built into the game's Halloween version. A plugin cannot turn them on for the rest of the year.
  During the event, the pink chance and candy limit apply to them too.
- Turn a feature off here if another plugin already does the same, such as RespawnTimer or a candy plugin.
- For protection right after spawning, use the game's own `spawn_protect_enabled` server setting.

### Build

Clone [HsmAdapter](https://github.com/sl-plugins-cement/HsmAdapter) beside this repository, then:

```powershell
dotnet build plugin/CommunityKit.csproj -c Release
```

Pass `-p:SCP_SL_MANAGED=<path>` if the dedicated server is not in the default Steam folder.

## Shared source

Shared source for community-server plugins: the progression, round readouts and HUD placement that
server-specific bundles (levels, titles, a status HUD) otherwise rebuild for each server. A plugin
compiles these sources into its own assembly, so a server bundle ships no extra DLL and two plugins can
never load clashing versions. Each plugin keeps its own text, colours, award amounts, storage and layout.

The kit targets SCP:SL 14.x and LabAPI 1.1 and draws through [HsmAdapter](https://github.com/sl-plugins-cement/HsmAdapter).

### Use

Import the props file after the project's own properties. The importing project supplies the game,
LabAPI and HsmAdapter references, including `Pooling` for `ScpRoster`.

```xml
<Import Project="$(CommunityKitProps)" Condition="'$(CommunityKitProps)' != '' And Exists('$(CommunityKitProps)')" />
```

Clone this repository beside your plugin and set `CommunityKitProps` to the full path of `CommunityKit.props`,
in the project or with `-p:CommunityKitProps=<path>/CommunityKit.props`. Keep the kit's `LICENSE` with any source
release that includes these files. Types are `internal` except `PanelPosition`, which LabAPI's YAML config serializes.

### Contents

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

### Checks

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
