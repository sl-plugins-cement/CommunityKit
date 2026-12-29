using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using UnityEngine;

namespace CommunityKit.Features;

/// <summary>Keeps one magazine of reserve ammo for the held gun and stops players dropping it for others.</summary>
internal sealed class InfiniteAmmo : IFeature
{
    private CoroutineHandle _loop;

    public void Start()
    {
        PlayerEvents.ChangedItem += OnChangedItem;
        PlayerEvents.ReloadingWeapon += OnReloading;
        PlayerEvents.DroppingAmmo += OnDroppingAmmo;
        _loop = Timing.RunCoroutine(Loop());
    }

    public void Stop()
    {
        PlayerEvents.ChangedItem -= OnChangedItem;
        PlayerEvents.ReloadingWeapon -= OnReloading;
        PlayerEvents.DroppingAmmo -= OnDroppingAmmo;
        Timing.KillCoroutines(_loop);
    }

    private static void OnChangedItem(PlayerChangedItemEventArgs ev) => Refill(ev.Player, ev.NewItem);
    private static void OnReloading(PlayerReloadingWeaponEventArgs ev) => Refill(ev.Player, ev.FirearmItem);
    private static void OnDroppingAmmo(PlayerDroppingAmmoEventArgs ev) => ev.IsAllowed = false;

    // The client refuses to reload with an empty reserve, so it has to be full again before the next reload.
    private static IEnumerator<float> Loop()
    {
        while (true)
        {
            yield return Timing.WaitForSeconds(1);
            foreach (Player player in Player.ReadyList.ToArray())
                if (player.IsAlive) Refill(player, player.CurrentItem);
        }
    }

    private static void Refill(Player player, Item? item)
    {
        // SCP-127 and the Particle Disruptor do not use reserve ammo.
        if (item is not FirearmItem gun || gun.Type is ItemType.GunSCP127 or ItemType.ParticleDisruptor) return;
        ushort wanted = (ushort)Mathf.Clamp(gun.MaxAmmo, 1, ushort.MaxValue);
        if (gun.AmmoType != ItemType.None && player.GetAmmo(gun.AmmoType) < wanted) player.SetAmmo(gun.AmmoType, wanted);
    }
}

internal sealed class InfiniteStamina : IFeature
{
    private CoroutineHandle _loop;

    public void Start() => _loop = Timing.RunCoroutine(Loop());
    public void Stop() => Timing.KillCoroutines(_loop);

    private static IEnumerator<float> Loop()
    {
        while (true)
        {
            // Sprinting costs 5% a second, so the bar never visibly drops.
            yield return Timing.WaitForSeconds(0.25f);
            foreach (Player player in Player.ReadyList)
                if (player.IsHuman && player.StaminaRemaining < 1) player.StaminaRemaining = 1;
        }
    }
}

internal sealed class ScpRegen : IFeature
{
    private const float StillDistance = 0.1f;

    private readonly RegenConfig _config;
    private readonly Dictionary<int, (int Life, Vector3 Position, int Still)> _states = new();
    private CoroutineHandle _loop;

    public ScpRegen(RegenConfig config) => _config = config;

    public void Start()
    {
        PlayerEvents.Left += OnLeft;
        _loop = Timing.RunCoroutine(Loop());
    }

    public void Stop()
    {
        PlayerEvents.Left -= OnLeft;
        Timing.KillCoroutines(_loop);
        _states.Clear();
    }

    private void OnLeft(PlayerLeftEventArgs ev) => _states.Remove(ev.Player.PlayerId);

    private IEnumerator<float> Loop()
    {
        while (true)
        {
            yield return Timing.WaitForSeconds(1);
            if (!Round.IsRoundInProgress) continue;
            foreach (Player player in Player.ReadyList.ToArray())
                if (player.IsSCP && player.Role != RoleTypeId.Scp079) Tick(player);
        }
    }

    private void Tick(Player player)
    {
        Vector3 position = player.Position;
        bool known = _states.TryGetValue(player.PlayerId, out (int Life, Vector3 Position, int Still) state);
        bool still = known && state.Life == player.LifeId && (position - state.Position).sqrMagnitude < StillDistance * StillDistance;
        int seconds = still ? state.Still + 1 : 0;
        _states[player.PlayerId] = (player.LifeId, position, seconds);

        float cap = player.MaxHealth * _config.MaxHealthPercent / 100;
        if (still && seconds >= _config.StillSeconds && player.Health < cap)
            player.Heal(Math.Min(_config.HealthPerSecond, cap - player.Health));
    }
}
