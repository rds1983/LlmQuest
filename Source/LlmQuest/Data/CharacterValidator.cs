using LlmQuest.Model;

namespace LlmQuest.Data;

public static class CharacterValidator
{
	public const int MinStat = 1;

	public const int MaxStat = 20;

	public const int MaxNameLength = 30;

	public static void Validate(Character? character)
	{
		if (character is null)
		{
			throw new InvalidDataException("Character data is missing.");
		}

		var name = character.Name?.Trim() ?? string.Empty;
		if (name.Length == 0)
		{
			throw new InvalidDataException("Character name is required.");
		}

		if (name.Length > MaxNameLength)
		{
			throw new InvalidDataException($"Character name must be at most {MaxNameLength} characters.");
		}

		if (string.IsNullOrWhiteSpace(character.ArchetypeId))
		{
			throw new InvalidDataException("Character is missing required field 'archetypeId'.");
		}

		if (character.Attributes is null)
		{
			throw new InvalidDataException("Character has invalid 'attributes' (expected an object).");
		}

		ValidateStat(character.Attributes.Strength, "Character Strength");
		ValidateStat(character.Attributes.Agility, "Character Agility");
		ValidateStat(character.Attributes.Intelligence, "Character Intelligence");
		ValidateStat(character.Attributes.Vitality, "Character Vitality");
		ValidateStat(character.Attributes.Charisma, "Character Charisma");

		if (character.Skills is null)
		{
			throw new InvalidDataException("Character has invalid 'skills' (expected an object).");
		}

		ValidateStat(character.Skills.Combat, "Character Combat");
		ValidateStat(character.Skills.Magic, "Character Magic");
		ValidateStat(character.Skills.Stealth, "Character Stealth");
		ValidateStat(character.Skills.Lockpicking, "Character Lockpicking");
	}

	public static void ValidateStat(int value, string context)
	{
		if (value < MinStat || value > MaxStat)
		{
			throw new InvalidDataException($"{context} must be between {MinStat} and {MaxStat}.");
		}
	}
}
