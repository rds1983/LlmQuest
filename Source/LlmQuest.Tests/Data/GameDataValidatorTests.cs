using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class GameDataValidatorTests
{
    private static Item MakeItem(string id = "brass-key", string name = "Brass Key")
    {
        return new Item { Id = id, Name = name };
    }

    private static Hotspot MakeHotspot(string id = "well", string? itemId = null, params string[] itemResponseIds)
    {
        return new Hotspot
        {
            Id = id,
            Name = id,
            X = 0,
            Y = 0,
            Width = 10,
            Height = 10,
            DefaultResponse = "Nothing.",
            ItemId = itemId,
            ItemResponses = itemResponseIds.ToDictionary(itemResponseId => itemResponseId, _ => "Response."),
        };
    }

    private static Location MakeLocation(params Hotspot[] hotspots)
    {
        return new Location
        {
            Id = "village",
            Name = "Village",
            Background = "Images/village.png",
            Hotspots = hotspots.ToList(),
        };
    }

    private static Quest MakeQuest(string requiredItemId = "brass-key", string targetHotspotId = "well")
    {
        return new Quest
        {
            Id = "village-key",
            Name = "The Cottage Key",
            TargetHotspotId = targetHotspotId,
            RequiredItemId = requiredItemId,
            VictoryText = "Done.",
        };
    }

    [Fact]
    public void Validate_ValidData_DoesNotThrow()
    {
        var locations = new[] { MakeLocation(MakeHotspot("well", "brass-key", "brass-key")) };
        var items = new[] { MakeItem() };
        var quests = new[] { MakeQuest() };

        GameDataValidator.Validate(locations, items, quests);
    }

    [Fact]
    public void Validate_HotspotUnknownItemId_ThrowsInvalidDataException()
    {
        var locations = new[] { MakeLocation(MakeHotspot("well", itemId: "missing-item")) };

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(locations, new[] { MakeItem() }, Array.Empty<Quest>()));

        Assert.Contains("well", ex.Message);
        Assert.Contains("missing-item", ex.Message);
    }

    [Fact]
    public void Validate_HotspotUnknownItemResponseKey_ThrowsInvalidDataException()
    {
        var locations = new[] { MakeLocation(MakeHotspot("well", itemResponseIds: "missing-item")) };

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(locations, new[] { MakeItem() }, Array.Empty<Quest>()));

        Assert.Contains("well", ex.Message);
        Assert.Contains("missing-item", ex.Message);
    }

    [Fact]
    public void Validate_QuestUnknownItem_ThrowsInvalidDataException()
    {
        var locations = new[] { MakeLocation(MakeHotspot("well")) };
        var quests = new[] { MakeQuest(requiredItemId: "missing-item") };

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(locations, new[] { MakeItem() }, quests));

        Assert.Contains("village-key", ex.Message);
        Assert.Contains("missing-item", ex.Message);
    }

    [Fact]
    public void Validate_QuestUnknownHotspot_ThrowsInvalidDataException()
    {
        var locations = new[] { MakeLocation(MakeHotspot("well")) };
        var quests = new[] { MakeQuest(targetHotspotId: "missing-hotspot") };

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(locations, new[] { MakeItem() }, quests));

        Assert.Contains("village-key", ex.Message);
        Assert.Contains("missing-hotspot", ex.Message);
    }

    [Fact]
    public void Validate_QuestTargetsHotspotInAnyLocation()
    {
        var first = MakeLocation(MakeHotspot("well"));
        var second = MakeLocation(MakeHotspot("cottage"));
        var quests = new[] { MakeQuest(targetHotspotId: "cottage") };

        GameDataValidator.Validate(new[] { first, second }, new[] { MakeItem() }, quests);
    }
}
