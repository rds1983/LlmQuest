using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class LocationTests
{
    private static Hotspot MakeHotspot(string id, int x, int y, int width, int height)
    {
        return new Hotspot
        {
            Id = id,
            Name = id,
            X = x,
            Y = y,
            Width = width,
            Height = height,
        };
    }

    [Fact]
    public void FindHotspotAt_InsideBounds_ReturnsHotspot()
    {
        var well = MakeHotspot("well", 100, 200, 50, 40);
        var location = new Location { Hotspots = new List<Hotspot> { well } };

        Assert.Same(well, location.FindHotspotAt(120, 220));
    }

    [Fact]
    public void FindHotspotAt_OutsideAllHotspots_ReturnsNull()
    {
        var location = new Location
        {
            Hotspots = new List<Hotspot> { MakeHotspot("well", 100, 200, 50, 40) },
        };

        Assert.Null(location.FindHotspotAt(10, 10));
        Assert.Null(location.FindHotspotAt(150, 200));
    }

    [Fact]
    public void FindHotspotAt_OverlappingHotspots_ReturnsFirstInList()
    {
        var first = MakeHotspot("first", 0, 0, 100, 100);
        var second = MakeHotspot("second", 50, 50, 100, 100);
        var location = new Location { Hotspots = new List<Hotspot> { first, second } };

        Assert.Same(first, location.FindHotspotAt(75, 75));
    }

    [Fact]
    public void FindHotspotAt_NoHotspots_ReturnsNull()
    {
        var location = new Location();

        Assert.Null(location.FindHotspotAt(0, 0));
    }

    [Fact]
    public void GetStartPosition_UsesExplicitStartValues()
    {
        var location = new Location { StartX = 123, StartY = 456 };

        var position = location.GetStartPosition(1600, 900);

        Assert.Equal(123f, position.X, 3);
        Assert.Equal(456f, position.Y, 3);
    }

    [Fact]
    public void GetStartPosition_DefaultsToCenterAndBottomOffset()
    {
        var location = new Location();

        var position = location.GetStartPosition(1600, 900);

        Assert.Equal(800f, position.X, 3);
        Assert.Equal(660f, position.Y, 3);
    }
}
