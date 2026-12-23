using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class QuestTests
{
    private static Quest MakeQuest()
    {
        return new Quest
        {
            Id = "village-key",
            Name = "The Cottage Key",
            Description = "Find the key to the cottage and open its door.",
            TargetHotspotId = "cottage",
            RequiredItemId = "brass-key",
            VictoryText = "The door swings open!",
        };
    }

    [Fact]
    public void Matches_RequiredItemAndTargetHotspot_IsCaseInsensitive()
    {
        var quest = MakeQuest();

        Assert.True(quest.Matches("brass-key", "cottage"));
        Assert.True(quest.Matches("BRASS-KEY", "COTTAGE"));
    }

    [Theory]
    [InlineData("rope", "cottage")]
    [InlineData("brass-key", "well")]
    [InlineData("", "")]
    public void Matches_OtherItemOrHotspot_ReturnsFalse(string itemId, string hotspotId)
    {
        Assert.False(MakeQuest().Matches(itemId, hotspotId));
    }
}
