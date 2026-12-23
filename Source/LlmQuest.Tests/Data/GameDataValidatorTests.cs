using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class GameDataValidatorTests
{
    private static Item MakeItem(string id = "brass-key", string name = "Brass Key")
    {
        return new Item { Id = id, Name = name };
    }

    private static RuleCondition VerbCondition(Verb verb) => new() { Type = ConditionKind.Verb, Verb = verb };

    private static RuleCondition SelectedItemCondition(string itemId) =>
        new() { Type = ConditionKind.SelectedItem, ItemId = itemId };

    private static RuleCondition HasItemCondition(string itemId) =>
        new() { Type = ConditionKind.HasItem, ItemId = itemId };

    private static RuleEffect SayEffect(string text) => new() { Type = EffectKind.Say, Text = text };

    private static RuleEffect GiveItemEffect(string itemId) =>
        new() { Type = EffectKind.GiveItem, ItemId = itemId };

    private static RuleEffect TakeItemEffect(string itemId) =>
        new() { Type = EffectKind.TakeItem, ItemId = itemId };

    private static RuleEffect CompleteQuestEffect(string questId) =>
        new() { Type = EffectKind.CompleteQuest, QuestId = questId };

    private static RuleEffect GoToLocationEffect(string locationId) =>
        new() { Type = EffectKind.GoToLocation, LocationId = locationId };

    private static InteractionRule MakeRule(IEnumerable<RuleCondition> conditions, IEnumerable<RuleEffect> effects)
    {
        return new InteractionRule
        {
            Conditions = conditions.ToList(),
            Effects = effects.ToList(),
        };
    }

    private static Hotspot MakeHotspot(string id = "well", params InteractionRule[] rules)
    {
        return new Hotspot
        {
            Id = id,
            Name = id,
            X = 0,
            Y = 0,
            Width = 10,
            Height = 10,
            Interactions = rules.ToList(),
        };
    }

    private static Location MakeLocation(string id = "village", params Hotspot[] hotspots)
    {
        return new Location
        {
            Id = id,
            Name = id,
            Background = "Images/village.png",
            Hotspots = hotspots.ToList(),
        };
    }

    private static Quest MakeQuest(string id = "village-key")
    {
        return new Quest
        {
            Id = id,
            Name = "The Cottage Key",
            VictoryText = "Done.",
        };
    }

    [Fact]
    public void Validate_ValidData_DoesNotThrow()
    {
        var location = MakeLocation(
            "village",
            MakeHotspot(
                "well",
                MakeRule(
                    new RuleCondition[] { SelectedItemCondition("brass-key"), HasItemCondition("brass-key") },
                    new RuleEffect[]
                    {
                        SayEffect("Done."),
                        GiveItemEffect("brass-key"),
                        TakeItemEffect("brass-key"),
                        CompleteQuestEffect("village-key"),
                    })));
        var secondLocation = MakeLocation(
            "cellar",
            MakeHotspot(
                "door",
                MakeRule(new RuleCondition[] { VerbCondition(Verb.Walk) }, new RuleEffect[] { GoToLocationEffect("village") })));

        GameDataValidator.Validate(
            new[] { location, secondLocation },
            new[] { MakeItem() },
            new[] { MakeQuest() });
    }

    [Fact]
    public void Validate_ConditionUnknownItem_ThrowsInvalidDataException()
    {
        var location = MakeLocation(
            "village",
            MakeHotspot(
                "well",
                MakeRule(new RuleCondition[] { SelectedItemCondition("missing-item") }, new RuleEffect[] { SayEffect("Hi.") })));

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

        Assert.Contains("well", ex.Message);
        Assert.Contains("missing-item", ex.Message);
    }

    [Fact]
    public void Validate_HasItemConditionUnknownItem_ThrowsInvalidDataException()
    {
        var location = MakeLocation(
            "village",
            MakeHotspot(
                "well",
                MakeRule(new RuleCondition[] { HasItemCondition("missing-item") }, new RuleEffect[] { SayEffect("Hi.") })));

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

        Assert.Contains("missing-item", ex.Message);
    }

    [Theory]
    [InlineData(EffectKind.GiveItem)]
    [InlineData(EffectKind.TakeItem)]
    public void Validate_ItemEffectUnknownItem_ThrowsInvalidDataException(EffectKind effectKind)
    {
        var effect = new RuleEffect { Type = effectKind, ItemId = "missing-item" };
        var location = MakeLocation(
            "village",
            MakeHotspot(
                "well",
                MakeRule(new RuleCondition[] { VerbCondition(Verb.Take) }, new RuleEffect[] { effect })));

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

        Assert.Contains("missing-item", ex.Message);
    }

    [Fact]
    public void Validate_CompleteQuestUnknownQuest_ThrowsInvalidDataException()
    {
        var location = MakeLocation(
            "village",
            MakeHotspot(
                "well",
                MakeRule(
                    new RuleCondition[] { VerbCondition(Verb.Use) },
                    new RuleEffect[] { CompleteQuestEffect("missing-quest") })));

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

        Assert.Contains("missing-quest", ex.Message);
    }

    [Fact]
    public void Validate_GoToLocationUnknownLocation_ThrowsInvalidDataException()
    {
        var location = MakeLocation(
            "village",
            MakeHotspot(
                "well",
                MakeRule(
                    new RuleCondition[] { VerbCondition(Verb.Walk) },
                    new RuleEffect[] { GoToLocationEffect("missing-location") })));

        var ex = Assert.Throws<InvalidDataException>(() =>
            GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

        Assert.Contains("missing-location", ex.Message);
    }
}
