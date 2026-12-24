using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class CombatRulesTests
{
	private static Character MakeMage()
	{
		return Character.Create("Aria", new Archetype
		{
			Id = "mage",
			Name = "Mage",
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
		});
	}

	private static Monster MakeMonster(int attack = 8, int defense = 2, int speed = 5)
	{
		return new Monster
		{
			Id = "beast",
			Name = "Test Beast",
			Description = "A test monster.",
			MaxHealth = 20,
			Attack = attack,
			Defense = defense,
			Speed = speed,
			RewardXp = 25,
			RewardCoins = 7,
		};
	}

	[Fact]
	public void PlayerAttackDamage_AddsStrengthHalfCombatAndRollMinusDefense()
	{
		var character = MakeMage();
		var monster = MakeMonster();

		Assert.Equal(7, CombatRules.PlayerAttackDamage(character, monster, 3));
		Assert.Equal(1, CombatRules.PlayerAttackDamage(character, MakeMonster(defense: 30), 1));
	}

	[Fact]
	public void SpellDamage_AddsPowerIntelligenceHalfMagicAndRollMinusDefense()
	{
		var character = MakeMage();
		var monster = MakeMonster();

		Assert.Equal(24, CombatRules.SpellDamage(character, monster, 1, 4));
		Assert.Equal(28, CombatRules.SpellDamage(character, monster, 5, 4));
		Assert.Equal(1, CombatRules.SpellDamage(character, MakeMonster(defense: 30), 1, 1));
	}

	[Fact]
	public void PlayerDefense_IsThirdOfAgility()
	{
		var mage = MakeMage();
		Assert.Equal(3, CombatRules.PlayerDefense(mage));

		var rogue = Character.Create("Rex", new Archetype
		{
			Id = "rogue",
			Name = "Rogue",
			Attributes = new CharacterAttributes { Agility = 15 },
		});
		Assert.Equal(5, CombatRules.PlayerDefense(rogue));

		var weak = Character.Create("Wisp", new Archetype
		{
			Id = "wisp",
			Name = "Wisp",
			Attributes = new CharacterAttributes { Agility = 2 },
		});
		Assert.Equal(0, CombatRules.PlayerDefense(weak));
	}

	[Fact]
	public void MonsterDamage_SubtractsPlayerDefenseAndNeverDropsBelowOne()
	{
		var character = MakeMage();

		Assert.Equal(9, CombatRules.MonsterDamage(MakeMonster(), character, 4));
		Assert.Equal(1, CombatRules.MonsterDamage(MakeMonster(attack: 1), character, 1));
	}

	[Fact]
	public void FleeDifficulty_IsBasePlusMonsterSpeed()
	{
		Assert.Equal(35, CombatRules.FleeDifficulty(MakeMonster(speed: 5)));
		Assert.Equal(31, CombatRules.FleeDifficulty(MakeMonster(speed: 1)));
	}

	[Fact]
	public void Methods_ValidateNullArguments()
	{
		var character = MakeMage();
		var monster = MakeMonster();

		Assert.Throws<ArgumentNullException>(() => CombatRules.PlayerAttackDamage(null!, monster, 1));
		Assert.Throws<ArgumentNullException>(() => CombatRules.PlayerAttackDamage(character, null!, 1));
		Assert.Throws<ArgumentNullException>(() => CombatRules.SpellDamage(null!, monster, 1, 1));
		Assert.Throws<ArgumentNullException>(() => CombatRules.SpellDamage(character, null!, 1, 1));
		Assert.Throws<ArgumentNullException>(() => CombatRules.PlayerDefense(null!));
		Assert.Throws<ArgumentNullException>(() => CombatRules.MonsterDamage(null!, character, 1));
		Assert.Throws<ArgumentNullException>(() => CombatRules.MonsterDamage(monster, null!, 1));
		Assert.Throws<ArgumentNullException>(() => CombatRules.FleeDifficulty(null!));
	}
}
