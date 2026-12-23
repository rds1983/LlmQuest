using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class SkillCheckResolverTests
{
	private static Character MakeCharacter()
	{
		return new Character
		{
			Name = "Aria",
			ArchetypeId = "mage",
			Attributes = new CharacterAttributes
			{
				Strength = 7,
				Agility = 9,
				Intelligence = 15,
				Vitality = 9,
				Charisma = 11,
			},
			Skills = new CharacterSkills
			{
				Combat = 3,
				Magic = 14,
				Stealth = 3,
				Lockpicking = 5,
			},
		};
	}

	[Fact]
	public void Resolve_ExactDifficultySucceedsWithZeroMargin()
	{
		var resolver = new SkillCheckResolver(_ => 1);

		var outcome = resolver.Resolve(bonus: 5, difficulty: 6, modifier: 0);

		Assert.True(outcome.Success);
		Assert.Equal(1, outcome.Roll);
		Assert.Equal(5, outcome.Bonus);
		Assert.Equal(0, outcome.Modifier);
		Assert.Equal(6, outcome.Total);
		Assert.Equal(6, outcome.Difficulty);
		Assert.Equal(0, outcome.Margin);
	}

	[Fact]
	public void Resolve_BelowDifficultyFailsWithNegativeMargin()
	{
		var resolver = new SkillCheckResolver(_ => 1);

		var outcome = resolver.Resolve(bonus: 5, difficulty: 7, modifier: 0);

		Assert.False(outcome.Success);
		Assert.Equal(6, outcome.Total);
		Assert.Equal(-1, outcome.Margin);
	}

	[Fact]
	public void Resolve_AppliesModifiersToTotalAndMargin()
	{
		var resolver = new SkillCheckResolver(_ => 50);

		var success = resolver.Resolve(bonus: 10, difficulty: 62, modifier: 2);
		var failure = resolver.Resolve(bonus: 10, difficulty: 62, modifier: 1);
		var penalty = resolver.Resolve(bonus: 10, difficulty: 55, modifier: -6);

		Assert.True(success.Success);
		Assert.Equal(62, success.Total);
		Assert.Equal(0, success.Margin);
		Assert.False(failure.Success);
		Assert.Equal(61, failure.Total);
		Assert.Equal(-1, failure.Margin);
		Assert.False(penalty.Success);
		Assert.Equal(54, penalty.Total);
		Assert.Equal(-1, penalty.Margin);
	}

	[Fact]
	public void Resolve_AttributeAndSkillOverloadsUseCharacterValues()
	{
		var character = MakeCharacter();
		var resolver = new SkillCheckResolver(_ => 10);

		var attributeOutcome = resolver.Resolve(character, AttributeKind.Intelligence, difficulty: 24);
		var skillOutcome = resolver.Resolve(character, SkillKind.Magic, difficulty: 24);
		var failedSkill = resolver.Resolve(character, SkillKind.Magic, difficulty: 25);

		Assert.True(attributeOutcome.Success);
		Assert.Equal(15, attributeOutcome.Bonus);
		Assert.Equal(25, attributeOutcome.Total);
		Assert.Equal(1, attributeOutcome.Margin);

		Assert.True(skillOutcome.Success);
		Assert.Equal(14, skillOutcome.Bonus);
		Assert.Equal(24, skillOutcome.Total);
		Assert.Equal(0, skillOutcome.Margin);

		Assert.False(failedSkill.Success);
		Assert.Equal(-1, failedSkill.Margin);
	}

	[Fact]
	public void Resolve_UsesInjectedRollsInOrder()
	{
		var rolls = new Queue<int>(new[] { 10, 90 });
		var resolver = new SkillCheckResolver(_ => rolls.Dequeue());

		var first = resolver.Resolve(bonus: 5, difficulty: 20);
		var second = resolver.Resolve(bonus: 5, difficulty: 20);

		Assert.Equal(10, first.Roll);
		Assert.Equal(15, first.Total);
		Assert.False(first.Success);
		Assert.Equal(90, second.Roll);
		Assert.Equal(95, second.Total);
		Assert.True(second.Success);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(101)]
	public void Resolve_OutOfRangeRoll_ThrowsInvalidOperationException(int roll)
	{
		var resolver = new SkillCheckResolver(_ => roll);

		Assert.Throws<InvalidOperationException>(() => resolver.Resolve(bonus: 5, difficulty: 50));
	}

	[Fact]
	public void Resolve_DefaultRoll_StaysWithinD100Range()
	{
		var resolver = new SkillCheckResolver();

		for (var i = 0; i < 100; i++)
		{
			var outcome = resolver.Resolve(bonus: 10, difficulty: 60);
			Assert.InRange(outcome.Roll, 1, 100);
			Assert.Equal(outcome.Roll + 10, outcome.Total);
			Assert.Equal(outcome.Total - 60, outcome.Margin);
		}
	}

	[Fact]
	public void Resolve_NullCharacterOverload_ThrowsArgumentNullException()
	{
		var resolver = new SkillCheckResolver(_ => 50);

		Assert.Throws<ArgumentNullException>(() => resolver.Resolve(null!, AttributeKind.Strength, 10));
		Assert.Throws<ArgumentNullException>(() => resolver.Resolve(null!, SkillKind.Combat, 10));
	}
}
