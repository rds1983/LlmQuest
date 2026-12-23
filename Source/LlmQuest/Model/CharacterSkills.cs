namespace LlmQuest.Model;

public sealed class CharacterSkills
{
	public int Combat { get; init; }

	public int Magic { get; init; }

	public int Stealth { get; init; }

	public int Lockpicking { get; init; }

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
}
