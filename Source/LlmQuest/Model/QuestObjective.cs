namespace LlmQuest.Model;

public sealed class QuestObjective
{
	public string Id { get; init; } = string.Empty;

	public string Text { get; init; } = string.Empty;

	public List<RuleCondition> Conditions { get; init; } = new();
}
