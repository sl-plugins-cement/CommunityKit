using System;

namespace CommunityKit;

/// <summary>Even colour ramps for bars and meters, as rich-text hex colours.</summary>
internal static class ColorRamp
{
    /// <summary>The colour at <paramref name="position"/> (0 to 1) along evenly spaced RGB stops.</summary>
    public static string At(double position, params (int R, int G, int B)[] stops)
    {
        if (stops == null || stops.Length == 0) throw new ArgumentException("Supply at least one stop.", nameof(stops));
        if (stops.Length == 1) return Hex(stops[0].R, stops[0].G, stops[0].B);
        double t = Math.Max(0, Math.Min(1, double.IsNaN(position) ? 0 : position)) * (stops.Length - 1);
        int i = Math.Min((int)t, stops.Length - 2);
        double f = t - i;
        (int R, int G, int B) a = stops[i], b = stops[i + 1];
        int Mix(int x, int y) => (int)Math.Round(x + (y - x) * f);
        return Hex(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
    }

    /// <summary>The colour of cell <paramref name="cell"/> in a bar of <paramref name="cells"/> cells, first to last stop.</summary>
    public static string Cell(int cell, int cells, params (int R, int G, int B)[] stops) =>
        At(cells <= 1 ? 0 : cell / (double)(cells - 1), stops);

    private static string Hex(int r, int g, int b) => $"#{r:X2}{g:X2}{b:X2}";
}
