using System;
using System.Collections.Generic;
using HsmAdapter;
using LabApi.Features;
using LabApi.Loader.Features.Plugins;

namespace CommunityKit.Features;

/// <summary>One optional feature. Stop must also be safe after a failed Start.</summary>
internal interface IFeature
{
    void Start();
    void Stop();
}

public sealed class CommunityKitPlugin : Plugin<Config>
{
    private readonly List<IFeature> _features = new();
    private HintScope? _hints;

    public override string Name => "CommunityKit";
    public override string Description => "Optional features for community servers.";
    public override string Author => "sl-plugins-cement";
    public override Version Version => new(1, 0, 0);
    public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);

    internal static Civilians? Civilians { get; private set; }
    internal static bool English { get; private set; }

    /// <summary>Picks the text for the configured language.</summary>
    internal static string T(string zh, string en) => English ? en : zh;

    public override void Enable()
    {
        Config config = Config!;
        config.Validate();
        English = config.Language == "en";
        _hints = HsmAdapter.Hints.Acquire(Name);

        if (config.InfiniteAmmo) _features.Add(new InfiniteAmmo());
        if (config.InfiniteStamina) _features.Add(new InfiniteStamina());
        if (config.ColaNoDamage || config.ScpItemsCompatible) _features.Add(new ScpDrinks(config));
        if (config.Scp500FullHeal || config.Scp500KeepsScpEffects || config.Scp500KeepsNegativeEffects) _features.Add(new Scp500(config));
        if (config.Candy.PinkEnabled || config.Candy.LimitEnabled) _features.Add(new Candy(config.Candy));
        if (config.ScpRegen.Enabled) _features.Add(new ScpRegen(config.ScpRegen));
        if (config.GuardEscape.Enabled) _features.Add(new GuardEscape(config.GuardEscape));
        if (config.Surrender.Enabled || config.CivilianProtection.Enabled)
        {
            Civilians = new Civilians(config, _hints);
            _features.Add(Civilians);
        }
        HudConfig hud = config.Hud;
        if (hud.Effects || hud.Teammates || hud.SpectatorCount || hud.RespawnTimer) _features.Add(new Hud(hud, _hints));

        try
        {
            foreach (IFeature feature in _features) feature.Start();
        }
        catch
        {
            Disable();
            throw;
        }
    }

    public override void Disable()
    {
        foreach (IFeature feature in _features) feature.Stop();
        _features.Clear();
        Civilians = null;
        _hints?.Dispose();
        _hints = null;
    }
}
