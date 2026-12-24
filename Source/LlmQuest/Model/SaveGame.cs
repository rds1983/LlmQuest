namespace LlmQuest.Model;

public sealed class SaveGame
{
	public const int CurrentVersion = 2;

	public int Version { get; init; }

	public DateTimeOffset SavedAt { get; init; }

	public Character? Character { get; init; }

	public int? Health { get; init; }

	public int? Mana { get; init; }

	public int? Experience { get; init; }

	public int? Coins { get; init; }

	public int? UnspentPoints { get; init; }

	public string LocationId { get; init; } = string.Empty;

	public float HeroX { get; init; }

	public float HeroY { get; init; }

	public List<string> Inventory { get; init; } = new();

	public List<string> KnownSpells { get; init; } = new();

	public List<string> Flags { get; init; } = new();

	public string? CompletedQuestId { get; init; }

	public GameMode Mode { get; init; }

	public string Narration { get; init; } = string.Empty;

	public Verb? SelectedVerb { get; init; }

	public string? SelectedItemId { get; init; }
}
