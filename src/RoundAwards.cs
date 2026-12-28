using System;
using System.Collections.Generic;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp106Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;

namespace CommunityKit;

/// <summary>
/// Turns native round events into award opportunities and leaves the amounts to the plugin. Every event happens
/// only during a live round, for a real player acting on an enemy, never on themselves. Call from the game thread.
/// </summary>
internal sealed class RoundAwards
{
    private readonly HashSet<Generator> _unlocked = new();
    private readonly HashSet<Generator> _activated = new();
    // Players in the pocket dimension, by player ID, with the user ID of the SCP-106 that sent them there.
    private readonly Dictionary<int, string> _pocketCaptures = new();
    private readonly HashSet<int> _escapedLives = new();
    private bool _started;

    /// <param name="zombiesAreScps">Whether SCP-049-2 counts as an SCP for kills and damage settlement.</param>
    public RoundAwards(bool zombiesAreScps) => ZombiesAreScps = zombiesAreScps;

    public bool ZombiesAreScps { get; }

    /// <summary>A real player killed an enemy: killer, victim and the victim's role at death.</summary>
    public event Action<Player, Player, RoleTypeId>? EnemyKilled;

    /// <summary>A real player escaped, at most once per life: the player and the role they escaped from.</summary>
    public event Action<Player, RoleTypeId>? Escaped;

    /// <summary>A real player unlocked a generator; true when it is that generator's first unlock this round.</summary>
    public event Action<Player, Generator, bool>? GeneratorUnlocked;

    /// <summary>A real player switched a generator on; true when it is that generator's first activation this round.</summary>
    public event Action<Player, Generator, bool>? GeneratorActivated;

    /// <summary>
    /// A real player died in the pocket dimension, a death the game attributes to nobody: the user ID of the
    /// SCP-106 that sent them there (it may have disconnected or changed role since) and the victim.
    /// </summary>
    public event Action<string, Player>? PocketDimensionKilled;

    /// <summary>
    /// A real player damaged an enemy SCP: attacker, SCP and the health it lost, above 0. Only health damage
    /// counts: Hume Shield, other shields and overkill do not. Raised for every hit, whether or not the SCP dies.
    /// </summary>
    public event Action<Player, Player, double>? ScpHurt;

    public bool IsScp(RoleTypeId role) => role.GetTeam() == Team.SCPs && (ZombiesAreScps || role != RoleTypeId.Scp0492);

    public void Start()
    {
        if (_started) return;
        PlayerEvents.Hurt += OnHurt;
        PlayerEvents.Death += OnDeath;
        PlayerEvents.ChangedRole += OnChangedRole;
        PlayerEvents.Left += OnLeft;
        PlayerEvents.Escaped += OnEscaped;
        PlayerEvents.UnlockedGenerator += OnUnlockedGenerator;
        PlayerEvents.ActivatedGenerator += OnActivatedGenerator;
        PlayerEvents.LeftPocketDimension += OnLeftPocketDimension;
        Scp106Events.TeleportedPlayer += OnTeleportedPlayer;
        ServerEvents.RoundStarted += Reset;
        ServerEvents.RoundRestarted += Reset;
        ServerEvents.WaitingForPlayers += Reset;
        _started = true;
    }

    public void Stop()
    {
        if (!_started) return;
        PlayerEvents.Hurt -= OnHurt;
        PlayerEvents.Death -= OnDeath;
        PlayerEvents.ChangedRole -= OnChangedRole;
        PlayerEvents.Left -= OnLeft;
        PlayerEvents.Escaped -= OnEscaped;
        PlayerEvents.UnlockedGenerator -= OnUnlockedGenerator;
        PlayerEvents.ActivatedGenerator -= OnActivatedGenerator;
        PlayerEvents.LeftPocketDimension -= OnLeftPocketDimension;
        Scp106Events.TeleportedPlayer -= OnTeleportedPlayer;
        ServerEvents.RoundStarted -= Reset;
        ServerEvents.RoundRestarted -= Reset;
        ServerEvents.WaitingForPlayers -= Reset;
        _started = false;
        Reset();
    }

    private void Reset()
    {
        _unlocked.Clear();
        _activated.Clear();
        _pocketCaptures.Clear();
        _escapedLives.Clear();
    }

    private void OnChangedRole(PlayerChangedRoleEventArgs ev)
    {
        // A death changes the role before the Death event, which still needs to know who captured the victim.
        if (ev.ChangeReason != RoleChangeReason.Died) _pocketCaptures.Remove(ev.Player.PlayerId);
        // Escaping changes the role before Escaped; the new life may escape again later.
        _escapedLives.Remove(ev.Player.PlayerId);
    }

    private void OnLeft(PlayerLeftEventArgs ev)
    {
        _pocketCaptures.Remove(ev.Player.PlayerId);
        _escapedLives.Remove(ev.Player.PlayerId);
    }

    private void OnUnlockedGenerator(PlayerUnlockedGeneratorEventArgs ev)
    {
        if (Round.IsRoundInProgress && Players.IsReal(ev.Player))
            GeneratorUnlocked?.Invoke(ev.Player, ev.Generator, _unlocked.Add(ev.Generator));
    }

    private void OnActivatedGenerator(PlayerActivatedGeneratorEventArgs ev)
    {
        if (Round.IsRoundInProgress && Players.IsReal(ev.Player))
            GeneratorActivated?.Invoke(ev.Player, ev.Generator, _activated.Add(ev.Generator));
    }

    private void OnTeleportedPlayer(Scp106TeleportedPlayerEvent ev)
    {
        if (Players.IsReal(ev.Player) && Players.IsReal(ev.Target)) _pocketCaptures[ev.Target.PlayerId] = ev.Player.UserId;
    }

    private void OnLeftPocketDimension(PlayerLeftPocketDimensionEventArgs ev) => _pocketCaptures.Remove(ev.Player.PlayerId);

    private void OnEscaped(PlayerEscapedEventArgs ev)
    {
        if (Round.IsRoundInProgress && Players.IsReal(ev.Player) && _escapedLives.Add(ev.Player.PlayerId))
            Escaped?.Invoke(ev.Player, ev.OldRole);
    }

    private void OnHurt(PlayerHurtEventArgs ev)
    {
        Player? attacker = ev.Attacker;
        if (!Round.IsRoundInProgress || !Players.IsReal(attacker) || attacker == ev.Player || !Players.IsReal(ev.Player)
            || !IsScp(ev.Player.Role) || ev.DamageHandler is not AttackerDamageHandler handler
            || !HitboxIdentity.IsEnemy(handler.Attacker.Role, ev.Player.Role))
        {
            return;
        }

        // Health is read after the hit and is negative on an overkill, so health + dealt is what was left before it.
        double dealt = Math.Min(handler.DealtHealthDamage, ev.Player.Health + handler.DealtHealthDamage);
        if (double.IsNaN(dealt) || double.IsInfinity(dealt) || dealt <= 0) return;
        ScpHurt?.Invoke(attacker!, ev.Player, dealt);
    }

    private void OnDeath(PlayerDeathEventArgs ev)
    {
        bool captured = _pocketCaptures.TryGetValue(ev.Player.PlayerId, out string? capturer);
        _pocketCaptures.Remove(ev.Player.PlayerId);
        if (!Round.IsRoundInProgress) return;
        if (captured && Players.IsReal(ev.Player) && ev.DamageHandler is UniversalDamageHandler universal
            && universal.TranslationId == DeathTranslations.PocketDecay.Id)
        {
            PocketDimensionKilled?.Invoke(capturer!, ev.Player);
        }
        Player? killer = ev.Attacker;
        if (Players.IsReal(killer) && killer != ev.Player && Players.IsReal(ev.Player)
            && ev.DamageHandler is AttackerDamageHandler handler && HitboxIdentity.IsEnemy(handler.Attacker.Role, ev.OldRole))
        {
            EnemyKilled?.Invoke(killer!, ev.Player, ev.OldRole);
        }
    }
}
