namespace LlmQuest.Model;

public sealed class Quest
{
	public string Id { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;

	public string VictoryText { get; init; } = string.Empty;

	public List<QuestObjective> Objectives { get; init; } = new();
}
