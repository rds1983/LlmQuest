namespace LlmQuest.Model;

public sealed class CharacterAttributes
{
	public int Strength { get; set; }

	public int Agility { get; set; }

	public int Intelligence { get; set; }

	public int Vitality { get; set; }

	public int Charisma { get; set; }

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

	public void Set(AttributeKind kind, int value)
	{
		if (value < ProgressionRules.MinStat || value > ProgressionRules.MaxStat)
		{
			throw new ArgumentOutOfRangeException(
				nameof(value),
				$"Attribute values must be between {ProgressionRules.MinStat} and {ProgressionRules.MaxStat}.");
		}

		switch (kind)
		{
			case AttributeKind.Strength:
				Strength = value;
				break;
			case AttributeKind.Agility:
				Agility = value;
				break;
			case AttributeKind.Intelligence:
				Intelligence = value;
				break;
			case AttributeKind.Vitality:
				Vitality = value;
				break;
			case AttributeKind.Charisma:
				Charisma = value;
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown attribute kind.");
		}
	}
}
