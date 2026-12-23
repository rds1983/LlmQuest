using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class AdventureStateTests
{
    private static Item MakeItem(string id = "brass-key", string name = "Brass Key")
    {
        return new Item { Id = id, Name = name };
    }

    [Fact]
    public void InitialState_HasNoSelectedVerbOrNarration()
    {
        var state = new AdventureState();

        Assert.Null(state.SelectedVerb);
        Assert.Null(state.SelectedItem);
        Assert.Empty(state.Inventory);
        Assert.Equal(string.Empty, state.NarrationText);
    }

    [Fact]
    public void SelectVerb_SetsSelection_AndRaisesChanged()
    {
        var state = new AdventureState();
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.SelectVerb(Verb.Look);

        Assert.Equal(Verb.Look, state.SelectedVerb);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void SelectVerb_ReplacesPreviousSelection()
    {
        var state = new AdventureState();
        state.SelectVerb(Verb.Walk);

        state.SelectVerb(Verb.Take);

        Assert.Equal(Verb.Take, state.SelectedVerb);
    }

    [Fact]
    public void SelectVerb_SameVerbAgain_DoesNotRaiseChanged()
    {
        var state = new AdventureState();
        state.SelectVerb(Verb.Talk);
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.SelectVerb(Verb.Talk);

        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void SelectVerb_ClearsSelectedItem()
    {
        var state = new AdventureState();
        state.SelectItem(MakeItem());
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.SelectVerb(Verb.Look);

        Assert.Null(state.SelectedItem);
        Assert.Equal(Verb.Look, state.SelectedVerb);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void Say_SetsNarrationText_AndRaisesChanged()
    {
        var state = new AdventureState();
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.Say("Village Square.");

        Assert.Equal("Village Square.", state.NarrationText);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void Say_SameTextAgain_DoesNotRaiseChanged()
    {
        var state = new AdventureState();
        state.Say("Prompt");
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.Say("Prompt");

        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void Verbs_AreInExpectedOrder()
    {
        Assert.Equal(
            new[] { Verb.Walk, Verb.Look, Verb.Take, Verb.Use, Verb.Talk },
            Enum.GetValues<Verb>());
    }

    [Fact]
    public void TryTakeItem_AddsItemMarksHotspotTakenAndRaisesChanged()
    {
        var state = new AdventureState();
        var item = MakeItem();
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        var taken = state.TryTakeItem("well", item);

        Assert.True(taken);
        Assert.True(state.IsHotspotTaken("well"));
        Assert.Single(state.Inventory);
        Assert.Same(item, state.Inventory[0]);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void TryTakeItem_SameHotspotTwice_ReturnsFalseAndDoesNotChange()
    {
        var state = new AdventureState();
        var item = MakeItem();
        state.TryTakeItem("well", item);
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        var takenAgain = state.TryTakeItem("well", item);

        Assert.False(takenAgain);
        Assert.Single(state.Inventory);
        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void TryTakeItem_SameItemFromDifferentHotspot_DoesNotDuplicateInventory()
    {
        var state = new AdventureState();

        Assert.True(state.TryTakeItem("well", MakeItem()));
        Assert.True(state.TryTakeItem("signpost", MakeItem()));

        Assert.Single(state.Inventory);
        Assert.True(state.IsHotspotTaken("well"));
        Assert.True(state.IsHotspotTaken("signpost"));
    }

    [Fact]
    public void SelectItem_SelectsItemClearsVerbAndRaisesChanged()
    {
        var state = new AdventureState();
        state.SelectVerb(Verb.Look);
        var item = MakeItem();
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.SelectItem(item);

        Assert.Same(item, state.SelectedItem);
        Assert.Null(state.SelectedVerb);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void SelectItem_SameItemAgain_DeselectsItem()
    {
        var state = new AdventureState();
        var item = MakeItem();
        state.SelectItem(item);
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.SelectItem(item);

        Assert.Null(state.SelectedItem);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void SelectItem_DifferentItem_ReplacesSelection()
    {
        var state = new AdventureState();
        state.SelectItem(MakeItem("key", "Key"));
        var other = MakeItem("rope", "Rope");

        state.SelectItem(other);

        Assert.Same(other, state.SelectedItem);
        Assert.Null(state.SelectedVerb);
    }
}
