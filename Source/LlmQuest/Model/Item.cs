namespace LlmQuest.Model;

public sealed class Item
{
	public string Id { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;

	public string Icon { get; init; } = string.Empty;

	public int CombatHeal { get; init; }
}
