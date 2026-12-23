namespace LlmQuest.Model;

public sealed class DialogueChoice
{
    public string Text { get; init; } = string.Empty;

    public string? Next { get; init; }

    public List<RuleCondition> Conditions { get; init; } = new();

    public List<RuleEffect> Effects { get; init; } = new();
}
