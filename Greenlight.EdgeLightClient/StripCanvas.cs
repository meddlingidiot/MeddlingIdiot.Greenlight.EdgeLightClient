using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Greenlight.EdgeLightClient;

/// <summary>
/// Draws the strip: the build in one color, at one alpha, and a piece for each Claude Code
/// session in the first third when there is anything to say about them.
/// </summary>
public sealed class StripCanvas : Control
{
    /// <summary>How strongly an idle session shows: there to be counted, not to be looked at.</summary>
    private const double IdleAlpha = 0.35;

    private readonly EdgeScene _scene;
    private readonly EdgeConfig _config;

    public StripCanvas(EdgeScene scene, EdgeConfig config)
    {
        _scene = scene;
        _config = config;

        // Belt and braces with the Win32 click-through: nothing in this window should ever be
        // a thing the mouse can land on.
        IsHitTestVisible = false;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var frame = _scene.Frame();
        var length = IsUpright ? Bounds.Height : Bounds.Width;

        Fill(context, _config.ColourFor(frame.Shown), frame.StripAlpha,
            frame.Claude is null ? new Stretch(0, length) : EdgeLayout.BesideClaude(length));

        if (frame.Claude is null) return;

        foreach (var (light, stretch) in frame.Claude.Zip(EdgeLayout.Claude(length, frame.Claude.Count)))
            Fill(context, light is ClaudeLight.Busy or ClaudeLight.NeedsYou ? _config.ClaudeOrange : _config.ClaudeWhite,
                light switch
                {
                    ClaudeLight.Idle => IdleAlpha,
                    ClaudeLight.NeedsYou when !frame.IsFlashLit => 0,
                    _ => 1,
                },
                stretch);
    }

    private bool IsUpright => _config.Edge is ScreenEdge.Left or ScreenEdge.Right;

    private void Fill(DrawingContext context, string hex, double strength, Stretch stretch)
    {
        var colour = Palette.Parse(hex);

        // The colour's own alpha, the config's opacity and the scene's fade all stack. A colour
        // written as "#804BFF86" is somebody asking for a quieter green, and they should get it.
        var alpha = strength * _config.Opacity * (colour.A / 255.0);
        if (alpha < 0.003) return;

        context.FillRectangle(
            new SolidColorBrush(Palette.Opaque(colour), alpha),
            IsUpright
                ? new Rect(0, stretch.Start, Bounds.Width, stretch.Length)
                : new Rect(stretch.Start, 0, stretch.Length, Bounds.Height));
    }
}

/// <summary>Colour arithmetic the two canvases share.</summary>
internal static class Palette
{
    private static readonly Color Fallback = Color.FromRgb(0x6A, 0x70, 0x79);

    /// <summary>A hex from the file, or grey when it is not one.</summary>
    public static Color Parse(string hex) => Color.TryParse(hex, out var parsed) ? parsed : Fallback;

    public static Color Opaque(Color colour) => Color.FromRgb(colour.R, colour.G, colour.B);

    public static Color Mix(Color a, Color b, double t)
    {
        var k = Math.Clamp(t, 0, 1);
        return Color.FromArgb(
            (byte)(a.A + (b.A - a.A) * k),
            (byte)(a.R + (b.R - a.R) * k),
            (byte)(a.G + (b.G - a.G) * k),
            (byte)(a.B + (b.B - a.B) * k));
    }

    /// <summary>Take a colour towards white, for the lit filament behind the glass.</summary>
    public static Color Lighten(Color colour, double towards) => Mix(colour, Colors.White, towards);

    /// <summary>Take a colour towards black, for the unlit side of the glass.</summary>
    public static Color Darken(Color colour, double towards) => Mix(colour, Colors.Black, towards);
}
