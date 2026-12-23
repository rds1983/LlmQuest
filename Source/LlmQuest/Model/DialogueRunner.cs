namespace LlmQuest.Model;

public sealed class DialogueRunner
{
    private readonly Dialogue _dialogue;
    private readonly AdventureState _state;
    private readonly InteractionEngine _effects;

    public DialogueRunner(Dialogue dialogue, AdventureState state, InteractionEngine effects)
    {
        ArgumentNullException.ThrowIfNull(dialogue);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(effects);

        _dialogue = dialogue;
        _state = state;
        _effects = effects;
        EnterNode(dialogue.Start);
    }

    public DialogueNode? CurrentNode { get; private set; }

    public bool IsFinished => CurrentNode is null;

    public IReadOnlyList<DialogueChoice> GetAvailableChoices()
    {
        if (CurrentNode is null)
        {
            return Array.Empty<DialogueChoice>();
        }

        return CurrentNode.Choices.Where(choice => MatchesConditions(choice.Conditions)).ToList();
    }

    public bool Choose(DialogueChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        if (CurrentNode is null
            || !CurrentNode.Choices.Contains(choice)
            || !MatchesConditions(choice.Conditions))
        {
            return false;
        }

        _effects.Apply(choice.Effects, _state);
        Navigate(choice.Next);
        return true;
    }

    public bool Advance()
    {
        if (CurrentNode is null || CurrentNode.Choices.Count > 0)
        {
            return false;
        }

        Navigate(CurrentNode.Next);
        return true;
    }

    public void Leave()
    {
        CurrentNode = null;
    }

    private void Navigate(string? nextNodeId)
    {
        if (string.IsNullOrWhiteSpace(nextNodeId))
        {
            CurrentNode = null;
            return;
        }

        EnterNode(nextNodeId);
    }

    private void EnterNode(string nodeId)
    {
        var node = _dialogue.FindNode(nodeId)
            ?? throw new InvalidOperationException($"Dialogue '{_dialogue.Id}' has no node '{nodeId}'.");
        CurrentNode = node;
        _effects.Apply(node.Effects, _state);
    }

    private bool MatchesConditions(List<RuleCondition> conditions)
    {
        foreach (var condition in conditions)
        {
            if (!InteractionEngine.Matches(condition, _state, verb: null, selectedItem: null))
            {
                return false;
            }
        }

        return true;
    }
}
