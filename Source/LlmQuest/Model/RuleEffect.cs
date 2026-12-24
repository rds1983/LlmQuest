namespace LlmQuest.Model;

public sealed class RuleEffect
{
	public EffectKind? Type { get; init; }

	public string? Text { get; init; }

	public string? ItemId { get; init; }

	public string? FlagId { get; init; }

	public string? QuestId { get; init; }

	public string? LocationId { get; init; }

	public string? SoundId { get; init; }

	public string? DialogueId { get; init; }

	public string? MonsterId { get; init; }

	public string? SpellId { get; init; }

	public string? ShopId { get; init; }
}
