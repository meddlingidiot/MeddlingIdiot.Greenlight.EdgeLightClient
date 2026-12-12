using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Greenlight.EdgeLightClient;

/// <summary>One monitor: where it is in physical pixels, and how much Windows scales things on it.</summary>
public readonly record struct Monitor(PixelBox Bounds, double Scaling, bool IsPrimary);

/// <summary>The monitors attached right now, and which of them get a strip.</summary>
public static class Monitors
{
    /// <summary>The primary one, or all of them with the primary first.</summary>
    /// <remarks>
    /// Just the primary unless asked: a strip is a fixed thing along a fixed edge, and the
    /// primary is the one edge everybody has.
    /// </remarks>
    public static IReadOnlyList<Monitor> Choose(IReadOnlyList<Monitor> attached, bool all)
    {
        var ordered = attached.Where(m => !m.Bounds.IsEmpty).OrderByDescending(m => m.IsPrimary).ToList();
        return all ? ordered : [.. ordered.Take(1)];
    }

    [SupportedOSPlatform("windows")]
    public static IReadOnlyList<Monitor> Attached()
    {
        var found = new List<Monitor>();

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (handle, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfoW(handle, ref info)) return true;

            var scaling = GetDpiForMonitor(handle, 0, out var dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1;
            var r = info.Monitor;
            found.Add(new Monitor(
                new PixelBox(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top), scaling, (info.Flags & 1) != 0));
            return true;
        }, IntPtr.Zero);

        return found;
    }

    private delegate bool MonitorFound(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public int Flags;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorFound found, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
}
