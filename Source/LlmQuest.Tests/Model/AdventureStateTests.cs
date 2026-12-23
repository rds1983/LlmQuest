using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class AdventureStateTests
{
    private static Item MakeItem(string id = "brass-key", string name = "Brass Key")
    {
        return new Item { Id = id, Name = name };
    }

    [Fact]
    public void InitialState_HasNoSelectionInventoryFlagsOrQuest()
    {
        var state = new AdventureState();

        Assert.Null(state.SelectedVerb);
        Assert.Null(state.SelectedItem);
        Assert.Empty(state.Inventory);
        Assert.Equal(string.Empty, state.NarrationText);
        Assert.False(state.IsQuestCompleted);
        Assert.Null(state.CompletedQuestId);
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
    public void AddItem_AddsOnceAndRaisesChanged()
    {
        var state = new AdventureState();
        var item = MakeItem();
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        var added = state.AddItem(item);
        var addedAgain = state.AddItem(MakeItem());

        Assert.True(added);
        Assert.False(addedAgain);
        Assert.Single(state.Inventory);
        Assert.Same(item, state.Inventory[0]);
        Assert.True(state.HasItem("brass-key"));
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void HasItem_IsCaseInsensitive()
    {
        var state = new AdventureState();
        state.AddItem(MakeItem("brass-key", "Brass Key"));

        Assert.True(state.HasItem("BRASS-KEY"));
        Assert.False(state.HasItem("rope"));
    }

    [Fact]
    public void RemoveItem_RemovesAndClearsSelectedItem()
    {
        var state = new AdventureState();
        var item = MakeItem();
        state.AddItem(item);
        state.SelectItem(item);
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        var removed = state.RemoveItem("brass-key");

        Assert.True(removed);
        Assert.Empty(state.Inventory);
        Assert.Null(state.SelectedItem);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void RemoveItem_MissingItem_ReturnsFalse()
    {
        var state = new AdventureState();

        Assert.False(state.RemoveItem("missing"));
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

    [Fact]
    public void SetFlag_SetsAndClearsFlag()
    {
        var state = new AdventureState();
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        Assert.False(state.HasFlag("well.taken"));
        Assert.True(state.SetFlag("well.taken"));
        Assert.True(state.HasFlag("well.taken"));
        Assert.Equal(1, changedCount);

        Assert.False(state.SetFlag("well.taken"));
        Assert.Equal(1, changedCount);

        Assert.True(state.SetFlag("well.taken", false));
        Assert.False(state.HasFlag("well.taken"));
        Assert.Equal(2, changedCount);
    }

    [Fact]
    public void CompleteQuest_SetsCompletedQuestIdOnce()
    {
        var state = new AdventureState();
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        var completed = state.CompleteQuest("village-key");
        var completedAgain = state.CompleteQuest("other-quest");

        Assert.True(completed);
        Assert.False(completedAgain);
        Assert.Equal("village-key", state.CompletedQuestId);
        Assert.True(state.IsQuestCompleted);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void Reset_ClearsAllState()
    {
        var state = new AdventureState();
        var item = MakeItem();
        state.Say("Village Square.");
        state.AddItem(item);
        state.SelectItem(item);
        state.SetFlag("well.taken");
        state.CompleteQuest("village-key");
        var changedCount = 0;
        state.Changed += (_, _) => changedCount++;

        state.Reset();

        Assert.Empty(state.Inventory);
        Assert.Null(state.SelectedItem);
        Assert.Null(state.SelectedVerb);
        Assert.Equal(string.Empty, state.NarrationText);
        Assert.False(state.HasFlag("well.taken"));
        Assert.False(state.IsQuestCompleted);
        Assert.Null(state.CompletedQuestId);
        Assert.Equal(1, changedCount);

        Assert.True(state.AddItem(item));
        Assert.True(state.SetFlag("well.taken"));
    }
}
