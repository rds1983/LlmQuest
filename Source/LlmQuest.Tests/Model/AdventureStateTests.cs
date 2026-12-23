using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class AdventureStateTests
{
    [Fact]
    public void InitialState_HasNoSelectedVerbOrNarration()
    {
        var state = new AdventureState();

        Assert.Null(state.SelectedVerb);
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
}
