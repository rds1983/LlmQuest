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
            DefaultResponse = "Nothing happens.",
            Responses = new Dictionary<Verb, string>
            {
                [Verb.Look] = "A deep stone well.",
                [Verb.Use] = "You draw cold water.",
            },
            ItemId = "brass-key",
            ItemResponses = new Dictionary<string, string>
            {
                ["brass-key"] = "The key fits the lock.",
            },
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

    [Fact]
    public void GetResponse_ConfiguredVerb_ReturnsSpecificResponse()
    {
        var hotspot = CreateHotspot();

        Assert.Equal("A deep stone well.", hotspot.GetResponse(Verb.Look));
        Assert.Equal("You draw cold water.", hotspot.GetResponse(Verb.Use));
    }

    [Fact]
    public void GetResponse_UnconfiguredVerb_ReturnsDefaultResponse()
    {
        var hotspot = CreateHotspot();

        Assert.Equal("Nothing happens.", hotspot.GetResponse(Verb.Walk));
        Assert.Equal("Nothing happens.", hotspot.GetResponse(Verb.Talk));
    }

    [Fact]
    public void GetItemResponse_ConfiguredItem_ReturnsSpecificResponse()
    {
        var hotspot = CreateHotspot();
        var item = new Item { Id = "brass-key", Name = "Brass Key" };

        Assert.Equal("The key fits the lock.", hotspot.GetItemResponse(item));
    }

    [Fact]
    public void GetItemResponse_UnconfiguredItem_ReturnsFallbackNarration()
    {
        var hotspot = CreateHotspot();
        var item = new Item { Id = "rope", Name = "Rope" };

        Assert.Equal("The Rope doesn't work on the Old Well.", hotspot.GetItemResponse(item));
    }
}
