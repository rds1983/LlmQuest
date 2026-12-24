namespace LlmQuest.Model;

public static class CombatRules
{
	public const int SpellManaCost = 10;

	public const int AttackDieSides = 4;

	public const int SpellDieSides = 6;

	public const int MonsterDieSides = 4;

	public const int FleeDifficultyBase = 30;

	public static int PlayerAttackDamage(Character character, Monster monster, int roll)
	{
		ArgumentNullException.ThrowIfNull(character);
		ArgumentNullException.ThrowIfNull(monster);

		var bonus = character.Attributes.Strength / 2 + character.Skills.Combat;
		return Math.Max(1, bonus + roll - monster.Defense);
	}

	public static int SpellDamage(Character character, Monster monster, int spellPower, int roll)
	{
		ArgumentNullException.ThrowIfNull(character);
		ArgumentNullException.ThrowIfNull(monster);

		var bonus = spellPower + character.Attributes.Intelligence / 2 + character.Skills.Magic;
		return Math.Max(1, bonus + roll - monster.Defense);
	}

	public static int PlayerDefense(Character character)
	{
		ArgumentNullException.ThrowIfNull(character);
		return character.Attributes.Agility / 3;
	}

	public static int MonsterDamage(Monster monster, Character character, int roll)
	{
		ArgumentNullException.ThrowIfNull(monster);
		ArgumentNullException.ThrowIfNull(character);

		return Math.Max(1, monster.Attack + roll - PlayerDefense(character));
	}

	public static int FleeDifficulty(Monster monster)
	{
		ArgumentNullException.ThrowIfNull(monster);
		return FleeDifficultyBase + monster.Speed;
	}
}
