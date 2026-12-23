namespace LlmQuest.Model;

public sealed class CharacterAttributes
{
	public int Strength { get; init; }

	public int Agility { get; init; }

	public int Intelligence { get; init; }

	public int Vitality { get; init; }

	public int Charisma { get; init; }

	public int Get(AttributeKind kind)
	{
		return kind switch
		{
			AttributeKind.Strength => Strength,
			AttributeKind.Agility => Agility,
			AttributeKind.Intelligence => Intelligence,
			AttributeKind.Vitality => Vitality,
			AttributeKind.Charisma => Charisma,
			_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown attribute kind."),
		};
	}
}
