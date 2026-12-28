using System;
using System.Collections.Generic;
using System.Globalization;
using HsmAdapter;
using Logger = LabApi.Features.Console.Logger;

namespace CommunityKit;

/// <summary>
/// A configurable panel position on the 1920x1080 reference canvas. Public so LabAPI's YAML config can
/// serialize it; each plugin compiles its own copy.
/// </summary>
public sealed class PanelPosition
{
    public PanelPosition() { }

    public PanelPosition(float x, float y)
    {
        X = x;
        Y = y;
    }

    public float X { get; set; }

    public float Y { get; set; }
}

/// <summary>Placement facts for HSM hints, measured in real 14.x clients on the 1920x1080 reference canvas.</summary>
internal static class HudGeometry
{
    public const float Width = 1920;
    public const float Height = 1080;

    /// <summary>Right edge of the client's hint box. Native right alignment ends a line here and ignores X.</summary>
    public const float HintRightEdge = 1560;

    /// <summary>The furthest right a right-aligned line stays on screen at both 16:9 and 16:10.</summary>
    public const float RightmostVisible = 1800;

    /// <summary>The rectangle of a panel whose X is its centre and Y its top edge.</summary>
    public static ScreenRect Centered(PanelPosition position, float width, float height) =>
        new(position.X - width / 2, position.Y, width, height);

    /// <summary>Throws when a centred panel of this size would leave the screen.</summary>
    public static void CheckCentered(PanelPosition? position, float width, float height, string name)
    {
        if (position == null || position.X - width / 2 < 0 || position.X + width / 2 > Width || position.Y < 0
            || position.Y + height > Height)
        {
            throw new ArgumentOutOfRangeException(name, $"The panel must fit on the 1920x1080 screen ({width}x{height}).");
        }
    }

    /// <summary>
    /// Appended to every line of a right-aligned HSM hint, ends the visible text at <paramref name="rightEdge"/>
    /// (up to <see cref="RightmostVisible"/>) instead of the hint box edge. A transparent glyph is the line's real
    /// last glyph, stepped back from or past the text with a signed space; TMP would trim a trailing space alone.
    /// The line still ends at the box edge, so it does not wrap.
    /// </summary>
    public static string EndLineAt(float rightEdge)
    {
        float offset = HintRightEdge - rightEdge;
        return Math.Abs(offset) < 0.5f
            ? string.Empty
            : "<space=" + offset.ToString("0", CultureInfo.InvariantCulture) + "><color=#00000000>.</color>";
    }
}

/// <summary>Logs each hint lane that HsmAdapter refused to show, once per lane, so a bad position is visible without log spam.</summary>
internal sealed class LaneWarnings
{
    private readonly string _owner;
    private readonly HashSet<string> _warned = new(StringComparer.Ordinal);

    public LaneWarnings(string owner) => _owner = owner;

    public void Report(string lane, ScreenTextResult result)
    {
        if (result != ScreenTextResult.Shown && result != ScreenTextResult.Unavailable && _warned.Add(lane))
            Logger.Warn($"[{_owner}] HUD lane {lane} was not shown: {result}");
    }
}
