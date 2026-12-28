using System;

namespace CommunityKit;

/// <summary>The arithmetic of the native WaveTimer, kept free of game types so it can be checked offline.</summary>
internal static class RespawnMath
{
    /// <summary>WaveTimer.CountdownPauseThresholdSeconds: a paused timer keeps counting down until this much is left.</summary>
    public const double PauseThreshold = 30;

    /// <summary>
    /// Seconds until a wave becomes ready. WaveTimer.Update keeps counting through a temporary pause while more
    /// than 30 seconds are left, then holds at 30 until the pause ends.
    /// </summary>
    public static double SecondsUntilReady(double timeLeft, double pauseLeft)
    {
        double left = Math.Max(0, timeLeft);
        double pause = Math.Max(0, pauseLeft);
        return left <= PauseThreshold ? left + pause : Math.Max(left, pause + PauseThreshold);
    }
}
