using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class ProgressionRulesTests
{
	[Theory]
	[InlineData(1, 0)]
	[InlineData(2, 50)]
	[InlineData(3, 150)]
	[InlineData(4, 300)]
	[InlineData(5, 500)]
	[InlineData(6, 750)]
	public void ExperienceForLevel_ReturnsCumulativeThresholds(int level, int expected)
	{
		Assert.Equal(expected, ProgressionRules.ExperienceForLevel(level));
	}

	[Theory]
	[InlineData(0, 1)]
	[InlineData(49, 1)]
	[InlineData(50, 2)]
	[InlineData(149, 2)]
	[InlineData(150, 3)]
	[InlineData(299, 3)]
	[InlineData(300, 4)]
	[InlineData(499, 4)]
	[InlineData(500, 5)]
	[InlineData(749, 5)]
	[InlineData(750, 6)]
	public void LevelForExperience_ReturnsLevelAtThresholdBoundaries(int experience, int expected)
	{
		Assert.Equal(expected, ProgressionRules.LevelForExperience(experience));
	}

	[Theory]
	[InlineData(0, 0, 50)]
	[InlineData(50, 0, 100)]
	[InlineData(60, 10, 90)]
	[InlineData(149, 99, 1)]
	[InlineData(150, 0, 150)]
	[InlineData(500, 0, 250)]
	public void ExperienceIntoAndToNextLevel_ReturnsProgressWithinCurrentLevel(int experience, int expectedInto, int expectedToNext)
	{
		Assert.Equal(expectedInto, ProgressionRules.ExperienceIntoLevel(experience));
		Assert.Equal(expectedToNext, ProgressionRules.ExperienceToNextLevel(experience));
	}

	[Fact]
	public void NegativeExperienceOrInvalidLevel_ThrowsArgumentOutOfRangeException()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionRules.ExperienceForLevel(0));
		Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionRules.ExperienceForLevel(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionRules.LevelForExperience(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionRules.ExperienceIntoLevel(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionRules.ExperienceToNextLevel(-1));
	}

	[Fact]
	public void CharacterAttributes_Set_UpdatesValueAndValidatesRange()
	{
		var attributes = new CharacterAttributes();

		attributes.Set(AttributeKind.Strength, 15);
		attributes.Set(AttributeKind.Agility, 14);
		attributes.Set(AttributeKind.Intelligence, 13);
		attributes.Set(AttributeKind.Vitality, 12);
		attributes.Set(AttributeKind.Charisma, 11);

		Assert.Equal(15, attributes.Get(AttributeKind.Strength));
		Assert.Equal(14, attributes.Get(AttributeKind.Agility));
		Assert.Equal(13, attributes.Get(AttributeKind.Intelligence));
		Assert.Equal(12, attributes.Get(AttributeKind.Vitality));
		Assert.Equal(11, attributes.Get(AttributeKind.Charisma));
		Assert.Throws<ArgumentOutOfRangeException>(() => attributes.Set(AttributeKind.Strength, 0));
		Assert.Throws<ArgumentOutOfRangeException>(() => attributes.Set(AttributeKind.Strength, 21));
		Assert.Throws<ArgumentOutOfRangeException>(() => attributes.Get((AttributeKind)99));
		Assert.Throws<ArgumentOutOfRangeException>(() => attributes.Set((AttributeKind)99, 10));
	}

	[Fact]
	public void CharacterSkills_Set_UpdatesValueAndValidatesRange()
	{
		var skills = new CharacterSkills();

		skills.Set(SkillKind.Combat, 15);
		skills.Set(SkillKind.Magic, 15);
		skills.Set(SkillKind.Stealth, 15);
		skills.Set(SkillKind.Lockpicking, 15);

		Assert.Equal(15, skills.Get(SkillKind.Combat));
		Assert.Equal(15, skills.Get(SkillKind.Magic));
		Assert.Equal(15, skills.Get(SkillKind.Stealth));
		Assert.Equal(15, skills.Get(SkillKind.Lockpicking));
		Assert.Throws<ArgumentOutOfRangeException>(() => skills.Set(SkillKind.Combat, 0));
		Assert.Throws<ArgumentOutOfRangeException>(() => skills.Set(SkillKind.Combat, 21));
		Assert.Throws<ArgumentOutOfRangeException>(() => skills.Get((SkillKind)99));
		Assert.Throws<ArgumentOutOfRangeException>(() => skills.Set((SkillKind)99, 10));
	}
}
