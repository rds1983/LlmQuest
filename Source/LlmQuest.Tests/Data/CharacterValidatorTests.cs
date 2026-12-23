using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class CharacterValidatorTests
{
	private static Character MakeCharacter(
		string name = "Adventurer",
		string archetypeId = "warrior",
		int strength = 10,
		int agility = 10,
		int intelligence = 10,
		int vitality = 10,
		int charisma = 10,
		int combat = 10,
		int magic = 10,
		int stealth = 10,
		int lockpicking = 10)
	{
		return new Character
		{
			Name = name,
			ArchetypeId = archetypeId,
			Attributes = new CharacterAttributes
			{
				Strength = strength,
				Agility = agility,
				Intelligence = intelligence,
				Vitality = vitality,
				Charisma = charisma,
			},
			Skills = new CharacterSkills
			{
				Combat = combat,
				Magic = magic,
				Stealth = stealth,
				Lockpicking = lockpicking,
			},
		};
	}

	[Fact]
	public void Validate_ValidCharacter_DoesNotThrow()
	{
		CharacterValidator.Validate(MakeCharacter());
	}

	[Fact]
	public void Validate_NullCharacter_ThrowsInvalidDataException()
	{
		var ex = Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(null));

		Assert.Contains("Character", ex.Message);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Validate_MissingName_ThrowsInvalidDataException(string name)
	{
		var ex = Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(MakeCharacter(name: name)));

		Assert.Contains("name", ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Validate_NameTooLong_ThrowsInvalidDataException()
	{
		var name = new string('a', CharacterValidator.MaxNameLength + 1);

		var ex = Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(MakeCharacter(name: name)));

		Assert.Contains(CharacterValidator.MaxNameLength.ToString(), ex.Message);
	}

	[Fact]
	public void Validate_NameAtMaxLength_DoesNotThrow()
	{
		var name = new string('a', CharacterValidator.MaxNameLength);

		CharacterValidator.Validate(MakeCharacter(name: name));
	}

	[Fact]
	public void Validate_MissingArchetypeId_ThrowsInvalidDataException()
	{
		var ex = Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(MakeCharacter(archetypeId: " ")));

		Assert.Contains("archetypeId", ex.Message);
	}

	[Fact]
	public void Validate_NullAttributesOrSkills_ThrowsInvalidDataException()
	{
		var character = MakeCharacter();
		var noAttributes = new Character
		{
			Name = character.Name,
			ArchetypeId = character.ArchetypeId,
			Attributes = null!,
			Skills = character.Skills,
		};
		var noSkills = new Character
		{
			Name = character.Name,
			ArchetypeId = character.ArchetypeId,
			Attributes = character.Attributes,
			Skills = null!,
		};

		Assert.Contains("attributes", Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(noAttributes)).Message);
		Assert.Contains("skills", Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(noSkills)).Message);
	}

	[Fact]
	public void Validate_StatOutOfRange_ThrowsInvalidDataException()
	{
		var low = Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(MakeCharacter(strength: CharacterValidator.MinStat - 1)));
		var high = Assert.Throws<InvalidDataException>(() => CharacterValidator.Validate(MakeCharacter(lockpicking: CharacterValidator.MaxStat + 1)));

		Assert.Contains("Strength", low.Message);
		Assert.Contains("Lockpicking", high.Message);
	}

	[Theory]
	[InlineData(CharacterValidator.MinStat, true)]
	[InlineData(CharacterValidator.MaxStat, true)]
	[InlineData(CharacterValidator.MinStat - 1, false)]
	[InlineData(CharacterValidator.MaxStat + 1, false)]
	public void ValidateStat_EnforcesRange(int value, bool valid)
	{
		if (valid)
		{
			CharacterValidator.ValidateStat(value, "Stat");
		}
		else
		{
			Assert.Throws<InvalidDataException>(() => CharacterValidator.ValidateStat(value, "Stat"));
		}
	}
}
