namespace Greenlight.EdgeLightClient;

/// <summary>A rectangle in physical screen pixels.</summary>
public readonly record struct PixelBox(int X, int Y, int Width, int Height)
{
    public bool IsEmpty => Width <= 0 || Height <= 0;
}

/// <summary>Part of the strip's length, measured from its start: the left, or the top.</summary>
public readonly record struct Stretch(double Start, double Length);

/// <summary>
/// Where the strip and the hazard light go, worked out from the screen, the edge and the
/// numbers in the file. Arithmetic only, so it can be tested without a monitor.
/// </summary>
public static class EdgeLayout
{
    /// <summary>The strip: the full length of <paramref name="edge"/>, <paramref name="thickness"/> pixels deep.</summary>
    public static PixelBox Strip(PixelBox screen, ScreenEdge edge, int thickness)
    {
        var t = Math.Clamp(thickness, 1, Math.Max(1, Math.Min(screen.Width, screen.Height)));

        return edge switch
        {
            ScreenEdge.Top => new PixelBox(screen.X, screen.Y, screen.Width, t),
            ScreenEdge.Bottom => new PixelBox(screen.X, screen.Y + screen.Height - t, screen.Width, t),
            ScreenEdge.Left => new PixelBox(screen.X, screen.Y, t, screen.Height),
            _ => new PixelBox(screen.X + screen.Width - t, screen.Y, t, screen.Height),
        };
    }

    /// <summary>
    /// The hazard light's square: just inside the strip, <paramref name="entry"/> of the way
    /// along the edge, and kept entirely on screen whatever the number.
    /// </summary>
    /// <remarks>
    /// Just inside the strip rather than over it, so the light comes out from under the strip
    /// — the strip is the edge as far as the eye is concerned, and the light should appear to
    /// emerge from it, not through it.
    /// </remarks>
    public static PixelBox Beacon(PixelBox screen, ScreenEdge edge, int thickness, int size, double entry)
    {
        var strip = Strip(screen, edge, thickness);
        var along = Math.Clamp(entry, 0, 1);

        return edge switch
        {
            ScreenEdge.Top => new PixelBox(Along(screen.X, screen.Width, size, along), strip.Y + strip.Height, size, size),
            ScreenEdge.Bottom => new PixelBox(Along(screen.X, screen.Width, size, along), strip.Y - size, size, size),
            ScreenEdge.Left => new PixelBox(strip.X + strip.Width, Along(screen.Y, screen.Height, size, along), size, size),
            _ => new PixelBox(strip.X - size, Along(screen.Y, screen.Height, size, along), size, size),
        };
    }

    /// <summary>How much of the strip is Claude's, when there is anything to say about it.</summary>
    private const double ClaudeShare = 1.0 / 3;

    /// <summary>The dark between one session and the next, so that they can be counted.</summary>
    private const double ClaudeGap = 6;

    /// <summary>The build's part of a strip that Claude has the first third of.</summary>
    public static Stretch BesideClaude(double length) => new(length * ClaudeShare, length * (1 - ClaudeShare));

    /// <summary>
    /// The first third, shared out evenly. Each session is followed by a gap, the last one too:
    /// a white one would otherwise run straight into the build's color.
    /// </summary>
    public static IEnumerable<Stretch> Claude(double length, int sessions)
    {
        var each = length * ClaudeShare / Math.Max(1, sessions);

        // With a great many of them the gaps shrink too, rather than leave nothing but gaps.
        var gap = Math.Min(ClaudeGap, each / 4);

        for (var i = 0; i < sessions; i++) yield return new Stretch(i * each, each - gap);
    }

    private static int Along(int start, int length, int size, double entry) =>
        start + (int)Math.Round(Math.Max(0, length - size) * entry);
}
