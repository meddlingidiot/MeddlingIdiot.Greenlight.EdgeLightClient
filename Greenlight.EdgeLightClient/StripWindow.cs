using System.Runtime.Versioning;

namespace Greenlight.EdgeLightClient;

/// <summary>
/// The strip on one monitor: a line a few pixels deep along one edge, and the hazard light that
/// comes out of it when a pipeline breaks. <see cref="EdgeLights"/> tells it when to draw.
/// </summary>
/// <remarks>
/// Two windows rather than one band deep enough for both. The strip is one to five pixels; a
/// window deep enough to hold the light as well would be a hundred-pixel transparent band
/// along the edge of every screen, and while nothing could click it, it is a hundred pixels
/// of "why is there a window here" in every debugging tool on the machine. The light gets its
/// own square, shown only while it is out.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class StripWindow : FurnitureWindow
{
    private readonly EdgeConfig _config;
    private readonly EdgeScene _scene;
    private readonly StripCanvas _canvas;

    private BeaconWindow? _beacon;
    private Monitor _monitor;

    public StripWindow(EdgeConfig config, EdgeScene scene, Monitor monitor) : base("Greenlight edge light")
    {
        _config = config;
        _scene = scene;
        _monitor = monitor;

        _canvas = new StripCanvas(scene, config);
        Content = _canvas;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        LayOut(_monitor);
    }

    protected override void OnClosed(EventArgs e)
    {
        _beacon?.Close();
        _beacon = null;
        base.OnClosed(e);
    }

    /// <summary>Put the strip along its edge of a monitor, and the light's square where it enters.</summary>
    public void LayOut(Monitor monitor)
    {
        _monitor = monitor;
        Cover(EdgeLayout.Strip(monitor.Bounds, _config.Edge, _config.Thickness));
        _beacon?.LayOut(monitor);
    }

    public void Redraw()
    {
        _canvas.InvalidateVisual();
        _beacon?.Redraw();
    }

    public void StayOnTop()
    {
        KeepOnTop();
        _beacon?.KeepOnTop();
    }

    /// <summary>The light's window exists only while the light is out, or on its way in or out.</summary>
    public void ShowOrHideBeacon()
    {
        if (_scene.IsBeaconOut && _beacon is null)
        {
            _beacon = new BeaconWindow(_config, _scene);
            _beacon.LayOut(_monitor);
            _beacon.Show();
        }
        else if (!_scene.IsBeaconOut && _beacon is not null)
        {
            _beacon.Close();
            _beacon = null;
        }
    }
}
