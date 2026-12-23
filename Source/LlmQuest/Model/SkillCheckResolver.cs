namespace LlmQuest.Model;

public sealed record SkillCheckOutcome(
	bool Success,
	int Roll,
	int Bonus,
	int Modifier,
	int Total,
	int Difficulty,
	int Margin);

public sealed class SkillCheckResolver
{
	private const int DiceSides = 100;

	private readonly Func<int, int> _roll;

	public SkillCheckResolver(Func<int, int>? roll = null)
	{
		_roll = roll ?? DefaultRoll;
	}

	public SkillCheckOutcome Resolve(int bonus, int difficulty, int modifier = 0)
	{
		var roll = _roll(DiceSides);
		if (roll < 1 || roll > DiceSides)
		{
			throw new InvalidOperationException($"Dice roll must be between 1 and {DiceSides}, got {roll}.");
		}

		var total = roll + bonus + modifier;
		var margin = total - difficulty;
		return new SkillCheckOutcome(
			Success: margin >= 0,
			Roll: roll,
			Bonus: bonus,
			Modifier: modifier,
			Total: total,
			Difficulty: difficulty,
			Margin: margin);
	}

	public SkillCheckOutcome Resolve(Character character, AttributeKind attribute, int difficulty, int modifier = 0)
	{
		ArgumentNullException.ThrowIfNull(character);
		return Resolve(character.Attributes.Get(attribute), difficulty, modifier);
	}

	public SkillCheckOutcome Resolve(Character character, SkillKind skill, int difficulty, int modifier = 0)
	{
		ArgumentNullException.ThrowIfNull(character);
		return Resolve(character.Skills.Get(skill), difficulty, modifier);
	}

	private static int DefaultRoll(int sides)
	{
		return Random.Shared.Next(1, sides + 1);
	}
}
