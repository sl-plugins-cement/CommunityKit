using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CustomPlayerEffects;
using HsmAdapter;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using PlayerRoles;
using RemoteAdmin.Interfaces;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace CommunityKit.Features;

/// <summary>Redraws every panel once a second; HsmAdapter sends only the rows whose text changed.</summary>
internal sealed class Hud : IFeature
{
    private const float LeftX = -192, EffectsY = 420, TeamY = 240, SpectatorsY = 920, RespawnY = 880;
    private const string Muted = "#B8C4CE";

    private readonly HudConfig _config;
    private readonly HintScope _hints;
    private readonly LaneWarnings _warnings = new("CommunityKit");
    private readonly string _rightTail = HudGeometry.EndLineAt(HudGeometry.RightmostVisible);
    private CoroutineHandle _loop;

    public Hud(HudConfig config, HintScope hints)
    {
        _config = config;
        _hints = hints;
    }

    public void Start() => _loop = Timing.RunCoroutine(Loop());

    public void Stop()
    {
        Timing.KillCoroutines(_loop);
        _hints.Clear();
    }

    private static string T(string zh, string en) => CommunityKitPlugin.T(zh, en);

    private IEnumerator<float> Loop()
    {
        while (true)
        {
            yield return Timing.WaitForSeconds(1);
            if (!HsmAdapter.Hints.IsReady) continue;
            try
            {
                List<ScpStatus> scps = _config.Teammates ? ScpRoster.Collect() : new List<ScpStatus>();
                string? respawn = _config.RespawnTimer ? RespawnLine() : null;
                foreach (Player player in Players.Real.ToArray()) Draw(player, scps, respawn);
            }
            catch (Exception ex)
            {
                Logger.Error($"[CommunityKit] HUD refresh failed: {ex}");
            }
        }
    }

    private void Draw(Player player, List<ScpStatus> scps, string? respawn)
    {
        bool playing = player.IsAlive && Round.IsRoundInProgress;
        if (_config.Effects) Panel(player, "effects", playing ? EffectLines(player) : null, LeftX, EffectsY, HsmHorizontalAlignment.Left);
        if (_config.Teammates)
        {
            List<string>? lines = !playing ? null : player.IsSCP ? ScpLines(player, scps) : HumanLines(player);
            Panel(player, "team", lines, 0, TeamY, HsmHorizontalAlignment.Right);
        }

        if (_config.SpectatorCount)
        {
            int watching = playing ? Players.CountVisibleSpectators(player) : 0;
            Line(player, "watching", watching > 0 ? $"<color={Muted}>{T("观战", "Watching")} {watching}</color>{_rightTail}" : null, 0, SpectatorsY, HsmHorizontalAlignment.Right);
        }

        if (_config.RespawnTimer)
            Line(player, "respawn", player.Role == RoleTypeId.Spectator ? respawn : null, 0, RespawnY, HsmHorizontalAlignment.Center);
    }

    private void Panel(Player player, string key, List<string>? lines, float x, float y, HsmHorizontalAlignment alignment)
    {
        int count = lines?.Count ?? 0;
        int shown = Math.Min(count, _config.MaxRows);
        string tail = alignment == HsmHorizontalAlignment.Right ? _rightTail : string.Empty;
        for (int row = 0; row <= _config.MaxRows; row++)
        {
            string? text = row < shown ? lines![row] + tail
                : row == shown && count > shown ? $"<color={Muted}>+{count - shown}</color>{tail}" : null;
            Line(player, key + row, text, x, y + row * (_config.FontSize + 6), alignment);
        }
    }

    private void Line(Player player, string key, string? text, float x, float y, HsmHorizontalAlignment alignment)
    {
        if (text == null) _hints.Remove(player, key);
        else if (!_hints.ShowHsm(player, key, new HsmHintLayout(text, x, y, _config.FontSize, VerticalAnchor.Top, alignment,
            forceUpdate: false, forceMembershipUpdate: false))) _warnings.Report(key, ScreenTextResult.Unavailable);
    }

    private static List<string> EffectLines(Player player)
    {
        var lines = new List<string>();
        foreach (StatusEffectBase effect in player.ActiveEffects)
        {
            if (effect.Classification == StatusEffectBase.EffectClassification.Technical) continue;
            string color = effect.Classification switch
            {
                StatusEffectBase.EffectClassification.Positive => "#7CE38B",
                StatusEffectBase.EffectClassification.Negative => "#FF8A80",
                _ => "#FFD479",
            };
            // SCP-1853 uses intensity as its danger level, not as doses.
            string dose = effect.Intensity > 1 && effect is CokeBase ? $" x{effect.Intensity}" : string.Empty;
            string time = effect.Duration > 0 ? $" {Mathf.CeilToInt(effect.TimeLeft)}{T("秒", "s")}" : string.Empty;
            lines.Add($"<color={color}>{EffectNames.Of(effect)}{dose}{time}</color>");
        }

        return lines;
    }

    private static List<string> ScpLines(Player viewer, List<ScpStatus> scps)
    {
        var lines = new List<string>();
        foreach (ScpStatus scp in scps)
        {
            if (scp.Player == viewer) continue;
            string zone = CommunityKitPlugin.English ? ZoneName(scp.Zone) : ScpRoster.ZoneName(scp.Zone);
            string vitals = scp.IsComputer ? $"{T("电力", "Power")} {scp.Aux}/{scp.MaxAux}"
                : $"{scp.Health}/{scp.MaxHealth}" + (scp.HumeShield > 0 ? $" <color=#A78BFA>+{scp.HumeShield}</color>" : string.Empty);
            lines.Add($"<color=#FF5A5A>{ScpRoster.RoleName(scp.Role)}</color> {vitals} <color={Muted}>{zone}</color>");
        }

        return lines;
    }

    private static List<string> HumanLines(Player viewer)
    {
        var lines = new List<string>();
        foreach (Player mate in Player.ReadyList)
        {
            if (mate == viewer || mate.IsHost || !mate.IsHuman || mate.Faction != viewer.Faction || mate.Team == Team.OtherAlive) continue;
            string color = "#" + ColorUtility.ToHtmlStringRGB(mate.RoleBase.RoleColor);
            lines.Add($"<color={color}>{TextSafety.Plain(mate.Nickname, 12)}</color> {Mathf.CeilToInt(mate.Health)}");
        }

        return lines;
    }

    private static string? RespawnLine()
    {
        RespawnEstimate next = RespawnClock.Next();
        return next.State switch
        {
            RespawnState.Counting => T("下一波重生 ", "Next wave ") + TimeSpan.FromSeconds(Math.Ceiling(next.Seconds)).ToString(@"m\:ss"),
            RespawnState.Spawning => T("增援正在抵达", "Reinforcements arriving"),
            RespawnState.HeldByDeadmanSwitch or RespawnState.Frozen => T("重生已暂停", "Respawns paused"),
            RespawnState.None => T("没有剩余增援", "No reinforcements left"),
            _ => null,
        };
    }

    private static string ZoneName(FacilityZone zone) => zone switch
    {
        FacilityZone.LightContainment => "Light",
        FacilityZone.HeavyContainment => "Heavy",
        FacilityZone.Entrance => "Entrance",
        FacilityZone.Surface => "Surface",
        _ => "Unknown",
    };
}

internal static class EffectNames
{
    private static readonly Dictionary<string, string> Chinese = new()
    {
        ["AntiScp207"] = "SCP-207?", ["Asphyxiated"] = "窒息", ["Bleeding"] = "流血", ["Blindness"] = "失明",
        ["Blurred"] = "视线模糊", ["BodyshotReduction"] = "身体减伤", ["Burned"] = "烧伤", ["CardiacArrest"] = "心脏骤停",
        ["Concussed"] = "脑震荡", ["Corroding"] = "腐蚀", ["DamageReduction"] = "伤害减免", ["Deafened"] = "耳聋",
        ["Decontaminating"] = "净化", ["Disabled"] = "行动受阻", ["Ensnared"] = "束缚", ["Exhausted"] = "疲惫",
        ["Flashed"] = "闪光", ["Ghostly"] = "幽灵", ["Hemorrhage"] = "大出血", ["Hypothermia"] = "失温",
        ["Invigorated"] = "精力充沛", ["Invisible"] = "隐身", ["MovementBoost"] = "移速提升", ["Poisoned"] = "中毒",
        ["RainbowTaste"] = "彩虹糖", ["Scp1344"] = "SCP-1344", ["Scp1853"] = "SCP-1853", ["Scp207"] = "SCP-207",
        ["SeveredHands"] = "断手", ["SilentWalk"] = "静步", ["Sinkhole"] = "深陷", ["Slowness"] = "减速",
        ["SpawnProtected"] = "出生保护", ["Stained"] = "沾污", ["Traumatized"] = "精神创伤", ["Vitality"] = "活力",
    };

    public static string Of(StatusEffectBase effect)
    {
        string type = effect.GetType().Name;
        if (!CommunityKitPlugin.English && Chinese.TryGetValue(type, out string name)) return name;
        return effect is ICustomDisplayName custom ? TextSafety.Plain(custom.DisplayName, 24) : Regex.Replace(type, "(?<=[a-z])(?=[A-Z])", " ");
    }
}
