using System;
using System.Collections.Generic;
using System.Linq;
using CommandSystem;
using HsmAdapter;
using InventorySystem.Items;
using InventorySystem.Items.Usables.Scp330;
using LabApi.Events.Arguments.ObjectiveEvents;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using Logger = LabApi.Features.Console.Logger;

namespace CommunityKit.Features;

/// <summary>
/// Surrender: a Class-D or Scientist and the side they surrendered to cannot hurt or cuff each other for the rest
/// of that life, and escaping joins that side. Civilian protection: enemy humans cannot hurt an unarmed Class-D or
/// Scientist until that civilian hurts one of them. Neither rule enables friendly fire or changes SCP damage.
/// </summary>
internal sealed class Civilians : IFeature
{
    private readonly Config _config;
    private readonly HintScope _hints;
    // Lives, not players, so a grenade thrown before a role change is still judged by its thrower's life.
    private readonly HashSet<int> _surrendered = new();
    private readonly HashSet<int> _aggressors = new();
    private readonly Dictionary<ReferenceHub, (string Before, string Tag)> _tags = new();

    public Civilians(Config config, HintScope hints)
    {
        _config = config;
        _hints = hints;
    }

    public void Start()
    {
        PlayerEvents.Hurting += OnHurting;
        PlayerEvents.Hurt += OnHurt;
        PlayerEvents.Cuffing += OnCuffing;
        PlayerEvents.Escaping += OnEscaping;
        ObjectiveEvents.EscapingCompleting += OnEscapeObjective;
        PlayerEvents.ChangedRole += OnChangedRole;
        PlayerEvents.Left += OnLeft;
        ServerEvents.RoundEndingConditionsCheck += OnRoundEndCheck;
        ServerEvents.WaitingForPlayers += Reset;
        ServerEvents.RoundRestarted += Reset;
    }

    public void Stop()
    {
        PlayerEvents.Hurting -= OnHurting;
        PlayerEvents.Hurt -= OnHurt;
        PlayerEvents.Cuffing -= OnCuffing;
        PlayerEvents.Escaping -= OnEscaping;
        ObjectiveEvents.EscapingCompleting -= OnEscapeObjective;
        PlayerEvents.ChangedRole -= OnChangedRole;
        PlayerEvents.Left -= OnLeft;
        ServerEvents.RoundEndingConditionsCheck -= OnRoundEndCheck;
        ServerEvents.WaitingForPlayers -= Reset;
        ServerEvents.RoundRestarted -= Reset;
        Reset();
    }

    public bool TrySurrender(Player player, out string reply)
    {
        float window = _config.Surrender.WindowMinutes;
        if (!_config.Surrender.Enabled) { reply = T("投降功能没有开启。", "Surrender is turned off."); return false; }
        if (!Round.IsRoundInProgress) { reply = T("请在回合进行中使用。", "Use this during a round."); return false; }
        if (!IsCivilian(player.Role)) { reply = T("只有D级人员和科学家可以投降。", "Only Class-D and Scientists can surrender."); return false; }
        if (_surrendered.Contains(player.LifeId)) { reply = T("你已经投降了。", "You have already surrendered."); return false; }
        if (window > 0 && Round.Duration.TotalMinutes >= window) { reply = T($"只能在回合开始后的前 {window} 分钟内投降。", $"You can only surrender in the first {window} minutes."); return false; }
        if (_aggressors.Contains(player.LifeId)) { reply = T("你已攻击过对方阵营，本次生命内无法投降。", "You have attacked the other side in this life."); return false; }

        _surrendered.Add(player.LifeId);
        string before = player.CustomInfo ?? string.Empty;
        string tag = T("已投降", "Surrendered");
        if (before.Length > 0) tag += "\n" + before;
        player.CustomInfo = tag;
        player.InfoArea |= PlayerInfoArea.CustomInfo;
        _tags[player.ReferenceHub] = (before, tag);

        string side = player.Role == RoleTypeId.ClassD ? T("基金会", "the Foundation") : T("混沌分裂者", "the Chaos Insurgency");
        string[] lines =
        {
            T("投降成功。", "You surrendered."),
            T($"你和{side}不能互相伤害。", "Neither side can hurt the other."),
            T($"撤离后将加入{side}。", $"Escape to join {side}."),
        };
        reply = string.Join(CommunityKitPlugin.English ? " " : string.Empty, lines);
        Notice(player, 8, lines);
        return true;
    }

    private static string T(string zh, string en) => CommunityKitPlugin.T(zh, en);
    private static bool IsCivilian(RoleTypeId role) => role is RoleTypeId.ClassD or RoleTypeId.Scientist;
    private static bool IsHumanSide(RoleTypeId role) => role.GetFaction() is Faction.FoundationStaff or Faction.FoundationEnemy;
    private bool HasSurrendered(Player player) => IsCivilian(player.Role) && _surrendered.Contains(player.LifeId);

    // HsmAdapter budgets 1.35 x the font size per character in a 900-wide region: 37 characters a row in English, 30 in Chinese.
    private void Notice(Player player, float seconds, params string[] lines)
    {
        NoticeResult result = _hints.ShowNotice(player, "civilians", NoticeRegion.Bottom,
            lines.Select(line => new TextRow(CommunityKitPlugin.English ? 18 : 22, new TextSpan(line, "#FFD479"))), 30 * lines.Length, duration: seconds);
        if (result == NoticeResult.DoesNotFit) Logger.Warn("[CommunityKit] A notice did not fit: " + string.Join(" / ", lines));
    }

    private void OnHurting(PlayerHurtingEventArgs ev)
    {
        if (!ev.IsAllowed || !Round.IsRoundInProgress || ev.DamageHandler is not AttackerDamageHandler handler) return;
        Player victim = ev.Player;
        RoleTypeId attackerRole = handler.Attacker.Role;
        int attackerLife = handler.Attacker.LifeIdentifier;
        if (attackerLife == victim.LifeId || !IsHumanSide(attackerRole) || !IsHumanSide(victim.Role)
            || !HitboxIdentity.IsEnemy(attackerRole, victim.Role)) return;

        bool attackerSurrendered = IsCivilian(attackerRole) && _surrendered.Contains(attackerLife);
        bool victimSurrendered = HasSurrendered(victim);
        string? reason = null;
        if (attackerSurrendered != victimSurrendered)
            reason = attackerSurrendered ? T("你已投降，不能伤害对方", "You surrendered and cannot hurt them") : T("对方已投降", "They have surrendered");
        else if (IsProtected(victim))
            reason = T("对方没有武器，受到保护", "They are unarmed and protected");
        if (reason == null) return;

        ev.IsAllowed = false;
        if (ev.Attacker != null) Notice(ev.Attacker, 2, reason);
    }

    private void OnHurt(PlayerHurtEventArgs ev)
    {
        if (!Round.IsRoundInProgress || ev.DamageHandler is not AttackerDamageHandler handler) return;
        RoleTypeId role = handler.Attacker.Role;
        // The victim may already be a spectator here, so an SCP is the only case to leave out.
        if (IsCivilian(role) && handler.Attacker.LifeIdentifier != ev.Player.LifeId && IsHumanSide(ev.Player.Role)
            && HitboxIdentity.IsEnemy(role, ev.Player.Role)) _aggressors.Add(handler.Attacker.LifeIdentifier);
    }

    private bool IsProtected(Player player) =>
        _config.CivilianProtection.Enabled && IsCivilian(player.Role) && !_aggressors.Contains(player.LifeId)
        && Round.Duration.TotalMinutes < _config.CivilianProtection.Minutes && !player.Items.Any(IsWeapon);

    private static bool IsWeapon(Item item) =>
        item.Category is ItemCategory.Firearm or ItemCategory.SpecialWeapon
        || item.Type is ItemType.GrenadeHE or ItemType.SCP018 or ItemType.SCP1509
        || item.Base is Scp330Bag bag && bag.Candies.Contains(CandyKindID.Pink);

    private void OnCuffing(PlayerCuffingEventArgs ev)
    {
        if (!ev.IsAllowed || HasSurrendered(ev.Player) == HasSurrendered(ev.Target)) return;
        ev.IsAllowed = false;
        Notice(ev.Player, 2, T("投降者与对方不能互相捆绑", "Surrender rules out cuffing"));
    }

    private static RoleTypeId EscapeRole(RoleTypeId role) => role == RoleTypeId.ClassD ? RoleTypeId.NtfPrivate : RoleTypeId.ChaosConscript;

    private void OnEscaping(PlayerEscapingEventArgs ev)
    {
        // The game also raises this for players in the zone who cannot escape yet.
        if (!ev.IsAllowed || ev.EscapeScenario == Escape.EscapeScenarioType.None || !HasSurrendered(ev.Player)) return;
        ev.NewRole = EscapeRole(ev.OldRole);
        // The native banners name the original side.
        ev.EscapeScenario = Escape.EscapeScenarioType.Custom;
    }

    private void OnEscapeObjective(EscapingObjectiveEventArgs ev)
    {
        if (ev.IsAllowed && _tags.ContainsKey(ev.Player.ReferenceHub) && IsCivilian(ev.OldRole) && ev.NewRole == EscapeRole(ev.OldRole))
            ev.Faction = ev.NewRole.GetFaction();
    }

    // Two surrendered sides that cannot fight would otherwise keep the round open forever.
    private void OnRoundEndCheck(RoundEndingConditionsCheckEventArgs ev)
    {
        if (ev.CanEnd || _tags.Count == 0 || !Round.IsRoundInProgress) return;
        Faction? side = null;
        foreach (Player player in Player.ReadyList)
        {
            if (!player.IsAlive || player.Team == Team.OtherAlive) continue;
            Faction faction = HasSurrendered(player) ? EscapeRole(player.Role).GetFaction() : player.Faction;
            if (side != null && side != faction) return;
            side = faction;
        }

        if (side != null) ev.CanEnd = true;
    }

    private void OnChangedRole(PlayerChangedRoleEventArgs ev) => ClearTag(ev.Player);
    private void OnLeft(PlayerLeftEventArgs ev) => _tags.Remove(ev.Player.ReferenceHub);

    private void ClearTag(Player player)
    {
        if (!_tags.TryGetValue(player.ReferenceHub, out (string Before, string Tag) entry)) return;
        _tags.Remove(player.ReferenceHub);
        // Another plugin may have replaced the text since.
        if (player.CustomInfo == entry.Tag) player.CustomInfo = entry.Before;
    }

    private void Reset()
    {
        foreach (ReferenceHub hub in _tags.Keys.ToArray())
            if (hub != null && Player.Get(hub) is Player player) ClearTag(player);
        _tags.Clear();
        _surrendered.Clear();
        _aggressors.Clear();
    }
}

[CommandHandler(typeof(ClientCommandHandler))]
public sealed class SurrenderCommand : ICommand
{
    public string Command => "tx";
    public string[] Aliases => new[] { "surrender" };
    public string Description => "D级人员和科学家投降 / Surrender as Class-D or a Scientist";

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        if (CommunityKitPlugin.Civilians is not Civilians civilians) { response = CommunityKitPlugin.T("投降功能没有开启。", "Surrender is turned off."); return false; }
        if (Player.Get(sender) is not Player player) { response = CommunityKitPlugin.T("只能在游戏内使用。", "Use this in game."); return false; }
        return civilians.TrySurrender(player, out response);
    }
}

/// <summary>Facility Guards who reach the escape zone change role; the game itself gives them no escape.</summary>
internal sealed class GuardEscape : IFeature
{
    private readonly GuardConfig _config;

    public GuardEscape(GuardConfig config) => _config = config;

    public void Start() => PlayerEvents.Escaping += OnEscaping;
    public void Stop() => PlayerEvents.Escaping -= OnEscaping;

    private void OnEscaping(PlayerEscapingEventArgs ev)
    {
        if (!ev.IsAllowed || ev.OldRole != RoleTypeId.FacilityGuard) return;
        bool cuffed = ev.Player.IsDisarmed;
        if (cuffed && !GameCore.ConfigFile.ServerConfig.GetBool("cuffed_escapee_change_team", true)) return;
        ev.NewRole = cuffed ? _config.CuffedEscapeRole : _config.EscapeRole;
        ev.EscapeScenario = Escape.EscapeScenarioType.Custom;
    }
}
