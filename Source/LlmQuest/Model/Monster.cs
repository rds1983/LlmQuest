namespace LlmQuest.Model;

public sealed class Monster
{
	public string Id { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;

	public int MaxHealth { get; init; }

	public int Attack { get; init; }

	public int Defense { get; init; }

	public int Speed { get; init; }

	public int RewardXp { get; init; }

	public int RewardCoins { get; init; }

	public string? VictoryFlag { get; init; }
}
