using System;
using LabApi.Features.Wrappers;
using PlayerRoles;
using Respawning;
using Respawning.Waves;
using Respawning.Waves.Generic;

namespace CommunityKit;

internal enum RespawnState
{
    /// <summary>No round is running, so no timer moves.</summary>
    NotInRound,
    /// <summary>A wave has been selected and is arriving now.</summary>
    Spawning,
    /// <summary>The Deadman Switch sequence holds every wave until the warhead detonates.</summary>
    HeldByDeadmanSwitch,
    /// <summary>Every wave that could still come is frozen by an admin, so there is no arrival time.</summary>
    Frozen,
    /// <summary>No enabled wave with respawn tokens is left.</summary>
    None,
    /// <summary><see cref="RespawnEstimate.Seconds"/> holds the estimate.</summary>
    Counting,
}

internal readonly struct RespawnEstimate
{
    public RespawnEstimate(RespawnState state, double seconds = 0)
    {
        State = state;
        Seconds = seconds;
    }

    public RespawnState State { get; }

    /// <summary>Seconds until the wave arrives; meaningful only while <see cref="State"/> is Counting.</summary>
    public double Seconds { get; }
}

/// <summary>
/// Estimates the next respawn from the rules of the native WaveManager.Update and WaveTimer. It does not promise
/// a place in the wave: limited waves can fill before every spectator is picked.
/// </summary>
internal static class RespawnClock
{
    /// <summary>
    /// The soonest wave for <paramref name="faction"/>, or for any faction when null. With
    /// <paramref name="untilArrival"/> the estimate includes the wave's arrival animation, which plays before
    /// anyone spawns; without it, the estimate ends when the wave is triggered.
    /// </summary>
    public static RespawnEstimate Next(Faction? faction = null, bool untilArrival = true)
    {
        if (!Round.IsRoundInProgress)
        {
            return new RespawnEstimate(RespawnState.NotInRound);
        }

        if (WaveManager.State != WaveQueueState.Idle)
        {
            return new RespawnEstimate(RespawnState.Spawning);
        }

        // WaveTimer.IsPaused holds every wave from here until the warhead detonates.
        if (DeadmanSwitch.IsSequenceActive && !AlphaWarheadController.Detonated)
        {
            return new RespawnEstimate(RespawnState.HeldByDeadmanSwitch);
        }

        double best = double.PositiveInfinity;
        bool frozen = false;
        foreach (SpawnableWaveBase candidate in WaveManager.Waves)
        {
            if (candidate is not TimeBasedWave wave
                || (faction != null && wave.TargetFaction != faction)
                || !wave.Configuration.IsEnabled
                || wave is ILimitedWave { RespawnTokens: <= 0 })
            {
                continue;
            }

            if (wave.Timer.IsForcefullyPaused)
            {
                frozen = true;
                continue;
            }

            double seconds = RespawnMath.SecondsUntilReady(wave.Timer.TimeLeft, wave.Timer.PauseTimeLeft);
            if (untilArrival && wave is IAnimatedWave animated)
            {
                seconds += animated.AnimationDuration;
            }

            best = Math.Min(best, seconds);
        }

        if (!double.IsInfinity(best))
        {
            return new RespawnEstimate(RespawnState.Counting, best);
        }

        return new RespawnEstimate(frozen ? RespawnState.Frozen : RespawnState.None);
    }
}
