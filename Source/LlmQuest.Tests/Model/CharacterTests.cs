using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class CharacterTests
{
	private static Archetype MakeArchetype()
	{
		return new Archetype
		{
			Id = "warrior",
			Name = "Warrior",
			Description = "A sturdy fighter.",
			Attributes = new CharacterAttributes
			{
				Strength = 14,
				Agility = 10,
				Intelligence = 8,
				Vitality = 14,
				Charisma = 9,
			},
			Skills = new CharacterSkills
			{
				Combat = 12,
				Magic = 2,
				Stealth = 3,
				Lockpicking = 3,
			},
		};
	}

	[Fact]
	public void Create_TrimsNameAndCopiesArchetypeIdAndStats()
	{
		var archetype = MakeArchetype();

		var character = Character.Create("  Ada  ", archetype);

		Assert.Equal("Ada", character.Name);
		Assert.Equal("warrior", character.ArchetypeId);
		Assert.NotSame(archetype.Attributes, character.Attributes);
		Assert.Equal(14, character.Attributes.Strength);
		Assert.Equal(10, character.Attributes.Agility);
		Assert.Equal(8, character.Attributes.Intelligence);
		Assert.Equal(14, character.Attributes.Vitality);
		Assert.Equal(9, character.Attributes.Charisma);
		Assert.NotSame(archetype.Skills, character.Skills);
		Assert.Equal(12, character.Skills.Combat);
		Assert.Equal(2, character.Skills.Magic);
		Assert.Equal(3, character.Skills.Stealth);
		Assert.Equal(3, character.Skills.Lockpicking);
	}

	[Fact]
	public void Create_NullName_BecomesEmpty()
	{
		var character = Character.Create(null!, MakeArchetype());

		Assert.Equal(string.Empty, character.Name);
	}

	[Fact]
	public void Create_NullArchetype_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => Character.Create("Ada", null!));
	}

	[Fact]
	public void CharacterResources_DeriveMaxHealthAndManaFromAttributes()
	{
		var attributes = new CharacterAttributes { Vitality = 12, Intelligence = 7 };

		Assert.Equal(60, CharacterResources.MaxHealth(attributes));
		Assert.Equal(21, CharacterResources.MaxMana(attributes));
		Assert.Throws<ArgumentNullException>(() => CharacterResources.MaxHealth(null!));
		Assert.Throws<ArgumentNullException>(() => CharacterResources.MaxMana(null!));
	}

	[Fact]
	public void CharacterAttributesAndSkills_GetMapsKinds()
	{
		var attributes = new CharacterAttributes
		{
			Strength = 1,
			Agility = 2,
			Intelligence = 3,
			Vitality = 4,
			Charisma = 5,
		};
		Assert.Equal(1, attributes.Get(AttributeKind.Strength));
		Assert.Equal(2, attributes.Get(AttributeKind.Agility));
		Assert.Equal(3, attributes.Get(AttributeKind.Intelligence));
		Assert.Equal(4, attributes.Get(AttributeKind.Vitality));
		Assert.Equal(5, attributes.Get(AttributeKind.Charisma));
		Assert.Throws<ArgumentOutOfRangeException>(() => attributes.Get((AttributeKind)99));

		var skills = new CharacterSkills
		{
			Combat = 6,
			Magic = 7,
			Stealth = 8,
			Lockpicking = 9,
		};
		Assert.Equal(6, skills.Get(SkillKind.Combat));
		Assert.Equal(7, skills.Get(SkillKind.Magic));
		Assert.Equal(8, skills.Get(SkillKind.Stealth));
		Assert.Equal(9, skills.Get(SkillKind.Lockpicking));
		Assert.Throws<ArgumentOutOfRangeException>(() => skills.Get((SkillKind)99));
	}
}
