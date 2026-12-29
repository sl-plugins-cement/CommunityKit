using System.Collections.Generic;
using System.Reflection;
using CustomPlayerEffects;
using Interactables.Interobjects;
using InventorySystem.Items.Usables;
using InventorySystem.Items.Usables.Scp330;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using PlayerStatsSystem;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

using AntiScp207 = CustomPlayerEffects.AntiScp207;

namespace CommunityKit.Features;

/// <summary>
/// SCP-207 without health loss, and SCP-207, SCP-207? and SCP-1853 without their conflicts. The game resolves a
/// conflict inside the call that enables the second effect: CokeBase.CheckConflicts and Scp1853.CheckConflicts
/// force Poisoned, or arm an explosion and disable the new cola. Both steps raise UpdatingEffect in that frame.
/// </summary>
internal sealed class ScpDrinks : IFeature
{
    private readonly Config _config;
    private readonly Dictionary<ReferenceHub, (int Frame, StatusEffectBase Effect)> _enabling = new();

    public ScpDrinks(Config config) => _config = config;

    public void Start()
    {
        if (_config.ColaNoDamage) PlayerEvents.Hurting += OnHurting;
        if (!_config.ScpItemsCompatible) return;
        PlayerEvents.UpdatingEffect += OnUpdatingEffect;
        PlayerEvents.Left += OnLeft;
    }

    public void Stop()
    {
        PlayerEvents.Hurting -= OnHurting;
        PlayerEvents.UpdatingEffect -= OnUpdatingEffect;
        PlayerEvents.Left -= OnLeft;
        _enabling.Clear();
    }

    private void OnLeft(PlayerLeftEventArgs ev) => _enabling.Remove(ev.Player.ReferenceHub);

    private static void OnHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.DamageHandler is UniversalDamageHandler handler && handler.TranslationId == DeathTranslations.Scp207.Id)
            ev.IsAllowed = false;
    }

    private void OnUpdatingEffect(PlayerEffectUpdatingEventArgs ev)
    {
        ReferenceHub hub = ev.Player.ReferenceHub;
        StatusEffectBase effect = ev.Effect;
        bool conflicting = _enabling.TryGetValue(hub, out (int Frame, StatusEffectBase Effect) enabling) && enabling.Frame == Time.frameCount;

        if (effect is Poisoned)
        {
            if (conflicting && !effect.IsEnabled && ev.Intensity > 0) ev.IsAllowed = false;
        }
        else if (effect is CokeBase or Scp1853)
        {
            if (!effect.IsEnabled && ev.Intensity > 0)
            {
                if (!HasPartner(hub, effect)) return;
                _enabling[hub] = (Time.frameCount, effect);
                RestoreDeathSave(hub);
            }
            else if (conflicting && ev.Intensity == 0 && effect == enabling.Effect && effect is CokeBase)
            {
                ev.IsAllowed = false;
                foreach (StatusEffectBase other in hub.playerEffectsController.AllEffects)
                    if (other is CokeBase && other.IsEnabled) SetPrivate(other, "_goingToExplode", false);
            }
        }
    }

    private static bool HasPartner(ReferenceHub hub, StatusEffectBase effect)
    {
        foreach (StatusEffectBase other in hub.playerEffectsController.AllEffects)
            if (other != effect && other.IsEnabled && other is (CokeBase or Scp1853)) return true;
        return false;
    }

    // SCP-207? switches its death save off once a conflict was found, after the event returns.
    private static void RestoreDeathSave(ReferenceHub hub)
    {
        if (!hub.playerEffectsController.TryGetEffect(out AntiScp207 anti)) return;
        MEC.Timing.CallDelayed(0, () =>
        {
            if (anti != null && anti.IsEnabled) SetPrivate(anti, "_isDamageModifierEnabled", true);
        });
    }

    private static void SetPrivate(StatusEffectBase effect, string name, bool value)
    {
        for (System.Type? type = effect.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo? field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field == null) continue;
            field.SetValue(effect, value);
            return;
        }

        Logger.Error($"[CommunityKit] {effect.GetType().Name}.{name} is missing in this game version; combined colas may misbehave.");
    }
}

/// <summary>
/// SCP-500: a full heal, and a choice of effects it leaves alone. The game activates the pill before UsedItem,
/// without an event: it adds a regeneration and then clears healable effects in the same call.
/// </summary>
internal sealed class Scp500 : IFeature
{
    private sealed class Use
    {
        public int Life;
        public int Regenerations;
        public int ActivatedFrame = -1;
    }

    private readonly Config _config;
    private readonly Dictionary<ReferenceHub, Use> _uses = new();

    public Scp500(Config config) => _config = config;

    public void Start()
    {
        PlayerEvents.UsingItem += OnUsing;
        PlayerEvents.UsedItem += OnUsed;
        PlayerEvents.Left += OnLeft;
        PlayerEvents.UpdatingEffect += OnUpdatingEffect;
    }

    public void Stop()
    {
        PlayerEvents.UsingItem -= OnUsing;
        PlayerEvents.UsedItem -= OnUsed;
        PlayerEvents.Left -= OnLeft;
        PlayerEvents.UpdatingEffect -= OnUpdatingEffect;
        _uses.Clear();
    }

    private static int Regenerations(ReferenceHub hub) => UsableItemsController.GetHandler(hub).ActiveRegenerations.Count;

    private void OnUsing(PlayerUsingItemEventArgs ev)
    {
        ReferenceHub hub = ev.Player.ReferenceHub;
        if (ev.IsAllowed && ev.UsableItem.Type == ItemType.SCP500)
            _uses[hub] = new Use { Life = ev.Player.LifeId, Regenerations = Regenerations(hub) };
        else
            _uses.Remove(hub);
    }

    private void OnLeft(PlayerLeftEventArgs ev) => _uses.Remove(ev.Player.ReferenceHub);

    private void OnUsed(PlayerUsedItemEventArgs ev)
    {
        if (ev.UsableItem.Type != ItemType.SCP500) return;
        _uses.Remove(ev.Player.ReferenceHub);
        if (_config.Scp500FullHeal && ev.Player.Health < ev.Player.MaxHealth) ev.Player.Heal(ev.Player.MaxHealth - ev.Player.Health);
    }

    private void OnUpdatingEffect(PlayerEffectUpdatingEventArgs ev)
    {
        ReferenceHub hub = ev.Player.ReferenceHub;
        // Bleeding.IsHealable changes the bleeding itself, and SCP-500 never clears it.
        if (ev.Intensity != 0 || ev.Effect is Bleeding || !_uses.TryGetValue(hub, out Use use) || use.Life != ev.Player.LifeId
            || ev.Effect is not IHealableEffect healable || !healable.IsHealable(ItemType.SCP500)) return;

        int regenerations = Regenerations(hub);
        if (use.ActivatedFrame < 0 && regenerations > use.Regenerations) use.ActivatedFrame = Time.frameCount;
        use.Regenerations = System.Math.Min(use.Regenerations, regenerations);
        if (use.ActivatedFrame != Time.frameCount) return;

        bool scpEffect = ev.Effect is CokeBase or Scp1853;
        if (scpEffect ? _config.Scp500KeepsScpEffects : _config.Scp500KeepsNegativeEffects) ev.IsAllowed = false;
    }
}

internal sealed class Candy : IFeature
{
    private readonly CandyConfig _config;
    private readonly System.Random _random = new();
    private int? _nativeLimit;

    public Candy(CandyConfig config) => _config = config;

    public void Start()
    {
        if (_config.PinkEnabled) PlayerEvents.InteractingScp330 += OnInteracting;
        if (!_config.LimitEnabled) return;
        _nativeLimit = Scp330Interobject.MaxAmountPerLife;
        Scp330Interobject.MaxAmountPerLife = _config.MaxPerLife;
    }

    public void Stop()
    {
        PlayerEvents.InteractingScp330 -= OnInteracting;
        if (_nativeLimit is int limit) Scp330Interobject.MaxAmountPerLife = limit;
        _nativeLimit = null;
    }

    private void OnInteracting(PlayerInteractingScp330EventArgs ev)
    {
        if (!ev.IsAllowed || ev.CandyType == CandyKindID.None) return;
        if (_random.NextDouble() * 100 < _config.PinkChancePercent) ev.CandyType = CandyKindID.Pink;
        else if (ev.CandyType == CandyKindID.Pink) ev.CandyType = Scp330Candies.GetRandom(CandyKindID.Pink);
    }
}
