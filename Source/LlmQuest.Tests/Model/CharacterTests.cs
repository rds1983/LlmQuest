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
}
