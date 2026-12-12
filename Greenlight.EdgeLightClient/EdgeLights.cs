using System.Diagnostics;
using System.Runtime.Versioning;
using Avalonia.Threading;

namespace Greenlight.EdgeLightClient;

/// <summary>
/// A strip on the primary monitor, or on every monitor, and the one scene and frame loop behind
/// them all.
/// </summary>
/// <remarks>
/// One scene rather than one each, so that a pulse, a flash and a turn of the hazard light happen
/// on every screen at the same moment. Side by side, two that had drifted apart would look broken.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class EdgeLights
{
    private readonly EdgeConfig _config;
    private readonly List<StripWindow> _strips = [];
    private readonly DispatcherTimer _frames;
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private IReadOnlyList<Monitor> _monitors = [];
    private TimeSpan _lastFrame;
    private TimeSpan _lastHousekeeping;
    private EdgeFrame _drawn;

    public EdgeLights(EdgeConfig config, EdgeScene scene)
    {
        _config = config;
        Scene = scene;

        // 60fps. Most frames draw nothing new — see OnFrame — but a pulse or a sweeping beacon
        // that stuttered would be worse than none.
        _frames = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        _frames.Tick += OnFrame;
    }

    public EdgeScene Scene { get; }

    public void Show()
    {
        LayOut();
        _lastFrame = _clock.Elapsed;
        _frames.Start();
    }

    public void Close()
    {
        _frames.Stop();
        foreach (var strip in _strips) strip.Close();
        _strips.Clear();
    }

    /// <summary>
    /// Take up a setting changed from the tray while the strips are out. All of them can be
    /// absorbed where they stand: the canvases read the colors each frame, the scene reads the
    /// rest, and the geometry is simply worked out again.
    /// </summary>
    public void ApplyConfig()
    {
        Scene.ShowWhenOff = _config.ShowWhenOff;
        Scene.PulseAmount = _config.PulseAmount;
        Scene.BeaconEnabled = _config.Beacon.Enabled;
        Scene.ShowClaude = _config.ShowClaude;
        LayOut();

        // The frame loop skips repaints when the scene has not changed, and a new color is
        // not a change the scene knows about.
        foreach (var strip in _strips) strip.Redraw();
    }

    private IReadOnlyList<Monitor> Wanted() => Monitors.Choose(Monitors.Attached(), _config.AllMonitors);

    /// <summary>One strip for each monitor that should have one. Re-run when monitors come, go or change.</summary>
    private void LayOut()
    {
        _monitors = Wanted();

        while (_strips.Count > _monitors.Count)
        {
            _strips[^1].Close();
            _strips.RemoveAt(_strips.Count - 1);
        }

        for (var i = 0; i < _monitors.Count; i++)
        {
            if (i < _strips.Count)
            {
                _strips[i].LayOut(_monitors[i]);
                continue;
            }

            var strip = new StripWindow(_config, Scene, _monitors[i]);
            _strips.Add(strip);
            strip.Show();
        }
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        var elapsed = now - _lastFrame;
        _lastFrame = now;

        // Once a second: re-claim the top of the z-order, and notice if a monitor has been
        // plugged in, unplugged, moved or resized. Cheap, and much less code than listening for
        // every way Windows has of mentioning any of it.
        if (now - _lastHousekeeping >= TimeSpan.FromSeconds(1))
        {
            _lastHousekeeping = now;
            foreach (var strip in _strips) strip.StayOnTop();

            if (!Wanted().SequenceEqual(_monitors)) LayOut();
        }

        Scene.Advance(elapsed);
        foreach (var strip in _strips) strip.ShowOrHideBeacon();

        // Only redraw when something would look different. With no build running and the
        // pipeline not broken, that is never — and a window repainting sixty times a second to
        // draw the same two-pixel line is a laptop fan for nothing.
        var frame = Scene.Frame();
        if (frame == _drawn) return;

        _drawn = frame;
        foreach (var strip in _strips) strip.Redraw();
    }
}
