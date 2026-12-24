namespace LlmQuest.Model;

public sealed class CharacterSkills
{
	public int Combat { get; set; }

	public int Magic { get; set; }

	public int Stealth { get; set; }

	public int Lockpicking { get; set; }

	public int Get(SkillKind kind)
	{
		return kind switch
		{
			SkillKind.Combat => Combat,
			SkillKind.Magic => Magic,
			SkillKind.Stealth => Stealth,
			SkillKind.Lockpicking => Lockpicking,
			_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown skill kind."),
		};
	}

	public void Set(SkillKind kind, int value)
	{
		if (value < ProgressionRules.MinStat || value > ProgressionRules.MaxStat)
		{
			throw new ArgumentOutOfRangeException(
				nameof(value),
				$"Skill values must be between {ProgressionRules.MinStat} and {ProgressionRules.MaxStat}.");
		}

		switch (kind)
		{
			case SkillKind.Combat:
				Combat = value;
				break;
			case SkillKind.Magic:
				Magic = value;
				break;
			case SkillKind.Stealth:
				Stealth = value;
				break;
			case SkillKind.Lockpicking:
				Lockpicking = value;
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown skill kind.");
		}
	}
}
