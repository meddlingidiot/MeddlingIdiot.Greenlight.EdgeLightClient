using Greenlight.EdgeLightClient;

namespace Greenlight.EdgeLightClient.UnitTests;

/// <summary>
/// Where the strip and the light go, for each of the four edges. At two pixels, a strip one
/// pixel off the edge is a strip that is not there.
/// </summary>
public class EdgeLayoutTests
{
    private static readonly PixelBox Screen = new(0, 0, 1920, 1080);

    [Theory]
    [InlineData(ScreenEdge.Top, 0, 0, 1920, 2)]
    [InlineData(ScreenEdge.Bottom, 0, 1078, 1920, 2)]
    [InlineData(ScreenEdge.Left, 0, 0, 2, 1080)]
    [InlineData(ScreenEdge.Right, 1918, 0, 2, 1080)]
    public void TheStripHugsItsEdge(ScreenEdge edge, int x, int y, int w, int h)
    {
        Assert.Equal(new PixelBox(x, y, w, h), EdgeLayout.Strip(Screen, edge, 2));
    }

    [Fact]
    public void AThicknessOfNothingIsStillOnePixel()
    {
        Assert.Equal(1, EdgeLayout.Strip(Screen, ScreenEdge.Top, 0).Height);
    }

    [Theory]
    [InlineData(ScreenEdge.Top, 924, 2)]
    [InlineData(ScreenEdge.Bottom, 924, 1006)]
    [InlineData(ScreenEdge.Left, 2, 504)]
    [InlineData(ScreenEdge.Right, 1846, 504)]
    public void TheLightSitsJustInsideTheStripHalfwayAlong(ScreenEdge edge, int x, int y)
    {
        var box = EdgeLayout.Beacon(Screen, edge, 2, 72, 0.5);

        Assert.Equal(new PixelBox(x, y, 72, 72), box);
    }

    [Fact]
    public void TheEntryPointRunsFromOneEndOfTheEdgeToTheOther()
    {
        Assert.Equal(0, EdgeLayout.Beacon(Screen, ScreenEdge.Top, 2, 72, 0).X);
        Assert.Equal(1920 - 72, EdgeLayout.Beacon(Screen, ScreenEdge.Top, 2, 72, 1).X);
        Assert.Equal(0, EdgeLayout.Beacon(Screen, ScreenEdge.Left, 2, 72, 0).Y);
        Assert.Equal(1080 - 72, EdgeLayout.Beacon(Screen, ScreenEdge.Left, 2, 72, 1).Y);
    }

    [Fact]
    public void AnEntryPointOffTheEndIsKeptOnScreen()
    {
        Assert.Equal(1920 - 72, EdgeLayout.Beacon(Screen, ScreenEdge.Top, 2, 72, 7).X);
        Assert.Equal(0, EdgeLayout.Beacon(Screen, ScreenEdge.Top, 2, 72, -3).X);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(500)]
    public void ClaudeSessionsShareTheFirstThirdAndLeaveTheRestToTheBuild(int sessions)
    {
        var pieces = EdgeLayout.Claude(1920, sessions).ToList();
        var build = EdgeLayout.BesideClaude(1920);

        Assert.Equal(sessions, pieces.Count);
        Assert.Equal(0, pieces[0].Start);
        Assert.Equal(640, build.Start, 6);
        Assert.Equal(1920, build.Start + build.Length, 6);

        // All the same size, with a gap after each, the last one included.
        Assert.All(pieces, p => Assert.Equal(pieces[0].Length, p.Length, 6));
        Assert.True(pieces[0].Length > 0);
        var ends = pieces.Select(p => p.Start + p.Length);
        Assert.All(ends.Zip(pieces.Skip(1).Append(build)), p => Assert.True(p.First < p.Second.Start));
    }

    [Fact]
    public void OneMonitorUnlessAskedForAllAndThePrimaryComesFirst()
    {
        // As Windows can hand them over: the primary anywhere in the list, others left of zero.
        var left = new Monitor(new PixelBox(-2560, 0, 2560, 1440), 1.5, IsPrimary: false);
        var primary = new Monitor(Screen, 1, IsPrimary: true);

        Assert.Equal([primary], Monitors.Choose([left, primary], all: false));
        Assert.Equal([primary, left], Monitors.Choose([left, primary], all: true));
        Assert.Empty(Monitors.Choose([], all: true));
    }

    [Fact]
    public void AStripStaysOnItsOwnMonitor()
    {
        var left = new PixelBox(-2560, 200, 2560, 1440);

        Assert.Equal(new PixelBox(-2560, 200, 2560, 2), EdgeLayout.Strip(left, ScreenEdge.Top, 2));
        Assert.Equal(new PixelBox(-2, 200, 2, 1440), EdgeLayout.Strip(left, ScreenEdge.Right, 2));
    }

    [Fact]
    public void ALightBiggerThanTheScreenStartsAtTheStart()
    {
        Assert.Equal(0, EdgeLayout.Beacon(Screen, ScreenEdge.Top, 2, 4000, 0.5).X);
    }
}
