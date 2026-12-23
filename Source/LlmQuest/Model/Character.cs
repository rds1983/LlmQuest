namespace LlmQuest.Model;

public sealed class Character
{
	public string Name { get; init; } = string.Empty;

	public string ArchetypeId { get; init; } = string.Empty;

	public CharacterAttributes Attributes { get; init; } = new();

	public CharacterSkills Skills { get; init; } = new();

	public static Character Create(string name, Archetype archetype)
	{
		ArgumentNullException.ThrowIfNull(archetype);

		return new Character
		{
			Name = name?.Trim() ?? string.Empty,
			ArchetypeId = archetype.Id,
			Attributes = new CharacterAttributes
			{
				Strength = archetype.Attributes.Strength,
				Agility = archetype.Attributes.Agility,
				Intelligence = archetype.Attributes.Intelligence,
				Vitality = archetype.Attributes.Vitality,
				Charisma = archetype.Attributes.Charisma,
			},
			Skills = new CharacterSkills
			{
				Combat = archetype.Skills.Combat,
				Magic = archetype.Skills.Magic,
				Stealth = archetype.Skills.Stealth,
				Lockpicking = archetype.Skills.Lockpicking,
			},
		};
	}
}
