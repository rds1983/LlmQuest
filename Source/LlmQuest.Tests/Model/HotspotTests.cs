using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class HotspotTests
{
    private static Hotspot CreateHotspot()
    {
        return new Hotspot
        {
            Id = "well",
            Name = "Old Well",
            X = 100,
            Y = 200,
            Width = 50,
            Height = 40,
        };
    }

    [Theory]
    [InlineData(100, 200, true)]
    [InlineData(149, 239, true)]
    [InlineData(99, 200, false)]
    [InlineData(100, 199, false)]
    [InlineData(150, 200, false)]
    [InlineData(100, 240, false)]
    public void Contains_UsesInclusiveTopLeftAndExclusiveBottomRight(int x, int y, bool expected)
    {
        Assert.Equal(expected, CreateHotspot().Contains(x, y));
    }
}
