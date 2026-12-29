using System;
using System.ComponentModel;
using PlayerRoles;
using Logger = LabApi.Features.Console.Logger;

namespace CommunityKit.Features;

/// <summary>Every feature is off until the server owner turns it on.</summary>
public sealed class Config
{
    [Description("Language of on-screen text and command replies: zh or en. / 游戏内文字语言：zh 或 en")]
    public string Language { get; set; } = "zh";

    [Description("Reserve ammo never runs out. Magazines still need reloading. / 无限子弹（仍需换弹）")]
    public bool InfiniteAmmo { get; set; }

    [Description("Humans never run out of stamina. / 无限体力")]
    public bool InfiniteStamina { get; set; }

    [Description("SCP-207 no longer drains health. / 可乐不掉血")]
    public bool ColaNoDamage { get; set; }

    [Description("SCP-207, SCP-207? and SCP-1853 work together: no poison, no explosion. / 可乐、反可乐、洗手液相互兼容，不中毒、不爆炸")]
    public bool ScpItemsCompatible { get; set; }

    [Description("SCP-500 restores all health at once. / SCP-500 一次性回满血")]
    public bool Scp500FullHeal { get; set; }

    [Description("SCP-500 leaves SCP-207, SCP-207? and SCP-1853 active. / SCP-500 不消除可乐、反可乐和洗手液效果")]
    public bool Scp500KeepsScpEffects { get; set; }

    [Description("SCP-500 leaves negative effects such as poison and burns active. / SCP-500 不消除中毒、烧伤等负面效果")]
    public bool Scp500KeepsNegativeEffects { get; set; }

    [Description("SCP-330 candy. / SCP-330 糖果")]
    public CandyConfig Candy { get; set; } = new();

    [Description("SCPs that stand still regenerate health. / SCP 静止回血")]
    public RegenConfig ScpRegen { get; set; } = new();

    [Description("On-screen panels. Needs HintServiceMeow. / 屏幕显示，需要 HintServiceMeow")]
    public HudConfig Hud { get; set; } = new();

    [Description("Player console command .tx for Class-D and Scientists. / D 级人员和科学家的 .tx 投降指令")]
    public SurrenderConfig Surrender { get; set; } = new();

    [Description("Unarmed Class-D and Scientists cannot be hurt by enemy humans. / 保护未武装的 D 级人员和科学家")]
    public ProtectionConfig CivilianProtection { get; set; } = new();

    [Description("Facility Guards can escape. / 保安下班（保安可撤离）")]
    public GuardConfig GuardEscape { get; set; } = new();

    internal void Validate()
    {
        if (Language is not ("zh" or "en")) { Logger.Error($"[CommunityKit] language must be zh or en, not '{Language}'; using zh."); Language = "zh"; }
        Candy.PinkChancePercent = InRange("candy.pink_chance_percent", Candy.PinkChancePercent, 0, 100);
        Candy.MaxPerLife = InRange("candy.max_per_life", Candy.MaxPerLife, 1, 1000);
        ScpRegen.HealthPerSecond = InRange("scp_regen.health_per_second", ScpRegen.HealthPerSecond, 0, 10000);
        ScpRegen.StillSeconds = InRange("scp_regen.still_seconds", ScpRegen.StillSeconds, 0, 600);
        ScpRegen.MaxHealthPercent = InRange("scp_regen.max_health_percent", ScpRegen.MaxHealthPercent, 1, 100);
        Hud.MaxRows = InRange("hud.max_rows", Hud.MaxRows, 1, 12);
        Hud.FontSize = InRange("hud.font_size", Hud.FontSize, 10, 30);
        Surrender.WindowMinutes = InRange("surrender.window_minutes", Surrender.WindowMinutes, 0, 1000);
        CivilianProtection.Minutes = InRange("civilian_protection.minutes", CivilianProtection.Minutes, 1, 1000);
    }

    private static T InRange<T>(string name, T value, T min, T max) where T : IComparable<T>
    {
        // NaN compares below every number, so it becomes the minimum.
        T usable = value.CompareTo(min) < 0 ? min : value.CompareTo(max) > 0 ? max : value;
        if (!usable.Equals(value)) Logger.Error($"[CommunityKit] {name} must be between {min} and {max}; using {usable}.");
        return usable;
    }
}

public sealed class CandyConfig
{
    [Description("Replace the bowl's pink candy chance. / 自定义粉糖概率")]
    public bool PinkEnabled { get; set; }

    [Description("Chance in percent that a candy from the bowl is pink. / 粉糖概率（百分比）")]
    public float PinkChancePercent { get; set; } = 10;

    [Description("Replace how many candies a player may take per life. / 自定义每条命可拿糖果数")]
    public bool LimitEnabled { get; set; }

    [Description("Candies per life before the next one severs the hands. / 每条命可安全拿取的数量")]
    public int MaxPerLife { get; set; } = 6;
}

public sealed class RegenConfig
{
    public bool Enabled { get; set; }

    public float HealthPerSecond { get; set; } = 3;

    [Description("Seconds of standing still before healing starts. / 静止多少秒后开始回血")]
    public int StillSeconds { get; set; } = 5;

    [Description("Healing stops at this share of maximum health. / 回血上限（最大生命值百分比）")]
    public float MaxHealthPercent { get; set; } = 70;
}

public sealed class HudConfig
{
    [Description("Your active effects and their time left. / 自身效果与剩余时长")]
    public bool Effects { get; set; }

    [Description("Living teammates with health; SCPs also see zone, Hume Shield and SCP-079's power. / 队友显示")]
    public bool Teammates { get; set; }

    [Description("How many players are watching you. / 观战人数")]
    public bool SpectatorCount { get; set; }

    [Description("Next respawn wave, for spectators. / 观战者的重生倒计时")]
    public bool RespawnTimer { get; set; }

    public int MaxRows { get; set; } = 8;

    public int FontSize { get; set; } = 18;
}

public sealed class SurrenderConfig
{
    public bool Enabled { get; set; }

    [Description("Minutes after round start in which .tx works; 0 for the whole round. / 开局多少分钟内可投降，0 为整局")]
    public float WindowMinutes { get; set; } = 5;
}

public sealed class ProtectionConfig
{
    public bool Enabled { get; set; }

    [Description("Protection ends this many minutes into the round, so that a round can always finish. / 开局多少分钟后保护结束")]
    public float Minutes { get; set; } = 15;
}

public sealed class GuardConfig
{
    public bool Enabled { get; set; }

    public RoleTypeId EscapeRole { get; set; } = RoleTypeId.NtfSpecialist;

    [Description("Used when the guard is cuffed and the server allows cuffed players to change team. / 被捆绑保安撤离后的角色")]
    public RoleTypeId CuffedEscapeRole { get; set; } = RoleTypeId.ChaosConscript;
}
