namespace LlmQuest.Model;

public sealed class DialogueNode
{
    public string Id { get; init; } = string.Empty;

    public string Speaker { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public string? Next { get; init; }

    public List<DialogueChoice> Choices { get; init; } = new();

    public List<RuleEffect> Effects { get; init; } = new();
}
