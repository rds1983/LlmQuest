using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class DialogueRunnerTests
{
    private static Dictionary<string, Item> MakeItems()
    {
        return new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase)
        {
            ["brass-key"] = new Item { Id = "brass-key", Name = "Brass Key" },
        };
    }

    private static DialogueRunner CreateRunner(Dialogue dialogue, AdventureState state)
    {
        return new DialogueRunner(dialogue, state, new InteractionEngine(MakeItems()));
    }

    private static RuleCondition FlagCondition(string flagId) =>
        new() { Type = ConditionKind.Flag, FlagId = flagId };

    private static RuleCondition HasItemCondition(string itemId) =>
        new() { Type = ConditionKind.HasItem, ItemId = itemId };

    private static RuleEffect SetFlagEffect(string flagId) =>
        new() { Type = EffectKind.SetFlag, FlagId = flagId };

    private static RuleEffect GiveItemEffect(string itemId) =>
        new() { Type = EffectKind.GiveItem, ItemId = itemId };

    private static RuleEffect CompleteQuestEffect(string questId) =>
        new() { Type = EffectKind.CompleteQuest, QuestId = questId };

    [Fact]
    public void Constructor_StartsAtStartNodeAndAppliesNodeEffects()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hello.",
                    Effects = new List<RuleEffect> { SetFlagEffect("met") },
                    Choices = new List<DialogueChoice> { new() { Text = "Bye" } },
                },
            },
        };
        var state = new AdventureState();

        var runner = CreateRunner(dialogue, state);

        Assert.Equal("a", runner.CurrentNode?.Id);
        Assert.False(runner.IsFinished);
        Assert.True(state.HasFlag("met"));
    }

    [Fact]
    public void Advance_LinearNodes_MovesThroughPagesAndFinishes()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new() { Id = "a", Speaker = "S", Text = "One.", Next = "b" },
                new() { Id = "b", Speaker = "S", Text = "Two.", Next = null },
            },
        };
        var state = new AdventureState();
        var runner = CreateRunner(dialogue, state);

        Assert.True(runner.Advance());
        Assert.Equal("b", runner.CurrentNode?.Id);

        Assert.True(runner.Advance());
        Assert.True(runner.IsFinished);
        Assert.Null(runner.CurrentNode);
        Assert.False(runner.Advance());
    }

    [Fact]
    public void Advance_OnNodeWithChoices_ReturnsFalse()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hi.",
                    Choices = new List<DialogueChoice> { new() { Text = "Bye" } },
                },
            },
        };
        var runner = CreateRunner(dialogue, new AdventureState());

        Assert.False(runner.Advance());
        Assert.Equal("a", runner.CurrentNode?.Id);
    }

    [Fact]
    public void GetAvailableChoices_FiltersByConditions()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hi.",
                    Choices = new List<DialogueChoice>
                    {
                        new() { Text = "Always" },
                        new() { Text = "Flag", Conditions = new List<RuleCondition> { FlagCondition("met") } },
                        new() { Text = "Key", Conditions = new List<RuleCondition> { HasItemCondition("brass-key") } },
                    },
                },
            },
        };
        var state = new AdventureState();
        var runner = CreateRunner(dialogue, state);

        Assert.Equal(new[] { "Always" }, runner.GetAvailableChoices().Select(choice => choice.Text).ToArray());

        state.SetFlag("met");
        Assert.Equal(new[] { "Always", "Flag" }, runner.GetAvailableChoices().Select(choice => choice.Text).ToArray());

        state.AddItem(MakeItems()["brass-key"]);
        Assert.Equal(new[] { "Always", "Flag", "Key" }, runner.GetAvailableChoices().Select(choice => choice.Text).ToArray());
    }

    [Fact]
    public void Choose_AppliesEffectsAndNavigates()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hi.",
                    Choices = new List<DialogueChoice>
                    {
                        new()
                        {
                            Text = "Done",
                            Next = "thanks",
                            Effects = new List<RuleEffect>
                            {
                                SetFlagEffect("done"),
                                GiveItemEffect("brass-key"),
                                CompleteQuestEffect("village-key"),
                            },
                        },
                    },
                },
                new() { Id = "thanks", Speaker = "S", Text = "Thanks.", Next = null },
            },
        };
        var state = new AdventureState();
        var runner = CreateRunner(dialogue, state);

        var chosen = runner.Choose(runner.CurrentNode!.Choices[0]);

        Assert.True(chosen);
        Assert.Equal("thanks", runner.CurrentNode?.Id);
        Assert.True(state.HasFlag("done"));
        Assert.True(state.HasItem("brass-key"));
        Assert.Equal("village-key", state.CompletedQuestId);

        Assert.True(runner.Advance());
        Assert.True(runner.IsFinished);
    }

    [Fact]
    public void Choose_WithNullNext_FinishesDialogue()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hi.",
                    Choices = new List<DialogueChoice> { new() { Text = "Bye", Next = null } },
                },
            },
        };
        var runner = CreateRunner(dialogue, new AdventureState());

        Assert.True(runner.Choose(runner.CurrentNode!.Choices[0]));
        Assert.True(runner.IsFinished);
    }

    [Fact]
    public void Choose_UnavailableOrForeignChoice_ReturnsFalse()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hi.",
                    Choices = new List<DialogueChoice>
                    {
                        new() { Text = "Locked", Conditions = new List<RuleCondition> { FlagCondition("open") } },
                    },
                },
            },
        };
        var state = new AdventureState();
        var runner = CreateRunner(dialogue, state);

        var lockedChoice = runner.CurrentNode!.Choices[0];
        var foreignChoice = new DialogueChoice { Text = "Foreign" };

        Assert.False(runner.Choose(lockedChoice));
        Assert.False(runner.Choose(foreignChoice));
        Assert.Equal("a", runner.CurrentNode?.Id);

        state.SetFlag("open");
        Assert.True(runner.Choose(lockedChoice));
    }

    [Fact]
    public void Choose_EnteringNodeAppliesNodeEffects()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hi.",
                    Choices = new List<DialogueChoice> { new() { Text = "Advice", Next = "advice" } },
                },
                new()
                {
                    Id = "advice",
                    Speaker = "S",
                    Text = "Listen.",
                    Next = "a",
                    Effects = new List<RuleEffect> { SetFlagEffect("heard-advice") },
                },
            },
        };
        var state = new AdventureState();
        var runner = CreateRunner(dialogue, state);

        Assert.True(runner.Choose(runner.CurrentNode!.Choices[0]));

        Assert.Equal("advice", runner.CurrentNode?.Id);
        Assert.True(state.HasFlag("heard-advice"));
    }

    [Fact]
    public void Leave_FinishesDialogue()
    {
        var dialogue = new Dialogue
        {
            Id = "d",
            Start = "a",
            Nodes = new List<DialogueNode>
            {
                new()
                {
                    Id = "a",
                    Speaker = "S",
                    Text = "Hi.",
                    Choices = new List<DialogueChoice> { new() { Text = "Bye" } },
                },
            },
        };
        var runner = CreateRunner(dialogue, new AdventureState());

        runner.Leave();

        Assert.True(runner.IsFinished);
        Assert.Empty(runner.GetAvailableChoices());
        Assert.False(runner.Choose(new DialogueChoice { Text = "Bye" }));
    }

    [Fact]
    public void Constructor_UnknownStartNode_ThrowsInvalidOperationException()
    {
        var dialogue = new Dialogue { Id = "d", Start = "missing", Nodes = new List<DialogueNode>() };

        Assert.Throws<InvalidOperationException>(() => CreateRunner(dialogue, new AdventureState()));
    }
}
