using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class CombatEncounterTests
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

	private static AdventureState MakeState(bool withHerb = false, bool withSpells = true)
	{
		var state = new AdventureState();
		state.SetCharacter(MakeMage());
		if (withHerb)
		{
			state.AddItem(new Item { Id = "healing-herb", Name = "Healing Herb", CombatHeal = 15 });
		}

		if (withSpells)
		{
			state.LearnSpell(MakeSpell("spark", SpellCombatEffect.Damage, 1, 10));
			state.LearnSpell(MakeSpell("mend", SpellCombatEffect.Heal, 12, 10));
			state.LearnSpell(MakeSpell("ward", SpellCombatEffect.Defend, 6, 8));
		}

		return state;
	}

	private static Spell MakeSpell(
		string id,
		SpellCombatEffect? effect,
		int power,
		int manaCost,
		params RuleEffect[] explorationEffects)
	{
		return new Spell
		{
			Id = id,
			Name = char.ToUpperInvariant(id[0]) + id[1..],
			Description = "A test spell.",
			ManaCost = manaCost,
			CombatEffect = effect,
			CombatPower = power,
			ExplorationEffects = explorationEffects.ToList(),
		};
	}

	private static Monster MakeMonster(
		int maxHealth = 20,
		int attack = 8,
		int defense = 2,
		int speed = 5,
		int rewardXp = 25,
		int rewardCoins = 7,
		string? victoryFlag = null)
	{
		return new Monster
		{
			Id = "beast",
			Name = "Test Beast",
			Description = "A test monster.",
			MaxHealth = maxHealth,
			Attack = attack,
			Defense = defense,
			Speed = speed,
			RewardXp = rewardXp,
			RewardCoins = rewardCoins,
			VictoryFlag = victoryFlag,
		};
	}

	private static Func<int, int> Rolls(params int[] values)
	{
		var queue = new Queue<int>(values);
		return _ =>
		{
			if (queue.Count == 0)
			{
				throw new InvalidOperationException("No roll queued.");
			}

			return queue.Dequeue();
		};
	}

	[Fact]
	public void Constructor_InitializesEncounterState()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls());

		Assert.Equal("Test Beast", encounter.Monster.Name);
		Assert.Equal(20, encounter.MonsterHealth);
		Assert.Equal(20, encounter.MonsterMaxHealth);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
		Assert.False(encounter.IsFinished);
		Assert.Equal(45, encounter.PlayerHealth);
		Assert.Equal(45, encounter.PlayerMaxHealth);
		Assert.Equal(45, encounter.PlayerMana);
		Assert.Equal(45, encounter.PlayerMaxMana);
		Assert.Equal("Aria", encounter.PlayerName);
		Assert.Equal(3, encounter.KnownSpells.Count);
		Assert.True(encounter.CanCastAnySpell);
		Assert.True(encounter.CanCastSpell(encounter.KnownSpells[0]));
		Assert.Equal(0, encounter.PlayerGuard);
		Assert.False(encounter.CanUseItem);
		Assert.Equal(new[] { "Test Beast appears!" }, encounter.Log);
	}

	[Fact]
	public void Constructor_NullMonsterOrState_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new CombatEncounter(null!, MakeState()));
		Assert.Throws<ArgumentNullException>(() => new CombatEncounter(MakeMonster(), null!));
	}

	[Fact]
	public void Constructor_WithoutCharacter_ThrowsInvalidOperationException()
	{
		Assert.Throws<InvalidOperationException>(() => new CombatEncounter(MakeMonster(), new AdventureState()));
	}

	[Fact]
	public void Attack_DealsDamageAndMonsterRetaliates()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls(4, 4));

		Assert.True(encounter.Attack());

		Assert.Equal(12, encounter.MonsterHealth);
		Assert.Equal(36, state.Health);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
		Assert.Contains(encounter.Log, line => line == "You strike Test Beast for 8 damage.");
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 9 damage.");
	}

	[Fact]
	public void Attack_KillingBlow_YieldsVictoryAndRewardsWithoutMonsterTurn()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(maxHealth: 8), state, Rolls(4));

		Assert.True(encounter.Attack());

		Assert.Equal(0, encounter.MonsterHealth);
		Assert.Equal(CombatOutcome.Victory, encounter.Outcome);
		Assert.True(encounter.IsFinished);
		Assert.Equal(45, state.Health);
		Assert.Equal(25, state.Experience);
		Assert.Equal(7, state.Coins);
		Assert.Contains(encounter.Log, line => line == "Test Beast is defeated!");
		Assert.Contains(encounter.Log, line => line == "You gain 25 XP and 7 coins.");
		Assert.False(encounter.Attack());
		Assert.False(encounter.CastSpell("spark"));
		Assert.False(encounter.UseItem());
		Assert.False(encounter.TryFlee());
	}

	[Fact]
	public void Victory_SetsMonsterVictoryFlag()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(
			MakeMonster(maxHealth: 8, victoryFlag: "beast-defeated"),
			state,
			Rolls(4));

		Assert.True(encounter.Attack());

		Assert.Equal(CombatOutcome.Victory, encounter.Outcome);
		Assert.True(state.HasFlag("beast-defeated"));
	}

	[Fact]
	public void Victory_CrossingXpThreshold_LogsLevelUp()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(
			MakeMonster(maxHealth: 8, rewardXp: 50, rewardCoins: 0),
			state,
			Rolls(4));

		Assert.True(encounter.Attack());

		Assert.Equal(CombatOutcome.Victory, encounter.Outcome);
		Assert.Equal(2, state.Level);
		Assert.Equal(2, state.UnspentPoints);
		Assert.Contains(encounter.Log, line => line == "You gain 50 XP and 0 coins.");
		Assert.Contains(encounter.Log, line => line == "You reached level 2! Unspent points: 2.");
	}

	[Fact]
	public void CastSpell_SpendsManaDealsDamageAndMonsterRetaliates()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(maxHealth: 30), state, Rolls(6, 4));

		Assert.True(encounter.CastSpell("spark"));

		Assert.Equal(35, state.Mana);
		Assert.Equal(4, encounter.MonsterHealth);
		Assert.Equal(36, state.Health);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
		Assert.Contains(encounter.Log, line => line == "Your Spark spell strikes Test Beast for 26 damage.");
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 9 damage.");
	}

	[Fact]
	public void CastSpell_KillingBlow_YieldsVictory()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(maxHealth: 20), state, Rolls(6));

		Assert.True(encounter.CastSpell("spark"));

		Assert.Equal(0, encounter.MonsterHealth);
		Assert.Equal(CombatOutcome.Victory, encounter.Outcome);
		Assert.Equal(35, state.Mana);
		Assert.Equal(45, state.Health);
		Assert.Equal(25, state.Experience);
		Assert.Equal(7, state.Coins);
	}

	[Fact]
	public void CastSpell_InsufficientMana_ReturnsFalseWithoutTurn()
	{
		var state = MakeState();
		state.SetResources(45, 5);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls());
		var logCount = encounter.Log.Count;
		var spark = state.Spells.First(spell => spell.Id == "spark");

		Assert.False(encounter.CanCastAnySpell);
		Assert.False(encounter.CanCastSpell(spark));
		Assert.False(encounter.CastSpell("spark"));
		Assert.Equal(5, state.Mana);
		Assert.Equal(20, encounter.MonsterHealth);
		Assert.Equal(logCount, encounter.Log.Count);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
	}

	[Fact]
	public void CastSpell_HealSpell_RestoresHealthAndMonsterRetaliates()
	{
		var state = MakeState();
		state.SetResources(20, 45);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls(1));

		Assert.True(encounter.CastSpell("mend"));

		Assert.Equal(35, state.Mana);
		Assert.Equal(26, state.Health);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
		Assert.Contains(encounter.Log, line => line == "Your Mend spell restores 12 health.");
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 6 damage.");
	}

	[Fact]
	public void CastSpell_HealSpell_ClampsAndReportsActualHealing()
	{
		var state = MakeState();
		state.SetResources(40, 45);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls(1));

		Assert.True(encounter.CastSpell("mend"));

		Assert.Equal(35, state.Mana);
		Assert.Equal(39, state.Health);
		Assert.Contains(encounter.Log, line => line == "Your Mend spell restores 5 health.");
	}

	[Fact]
	public void CastSpell_DefendSpell_AbsorbsPartOfMonsterDamage()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls(4));

		Assert.True(encounter.CastSpell("ward"));

		Assert.Equal(37, state.Mana);
		Assert.Equal(42, state.Health);
		Assert.Equal(0, encounter.PlayerGuard);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
		Assert.Contains(encounter.Log, line => line == "Your Ward spell raises a protective ward.");
		Assert.Contains(encounter.Log, line => line == "Your ward absorbs 6 damage.");
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 3 damage.");
	}

	[Fact]
	public void CastSpell_DefendSpell_AbsorbsFullBlow()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(attack: 2), state, Rolls(1));

		Assert.True(encounter.CastSpell("ward"));

		Assert.Equal(45, state.Health);
		Assert.Equal(0, encounter.PlayerGuard);
		Assert.Contains(encounter.Log, line => line == "Your ward absorbs 1 damage.");
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 0 damage.");
	}

	[Fact]
	public void CastSpell_UnlearnedOrExplorationOnly_ReturnsFalseWithoutManaSpent()
	{
		var state = MakeState(withSpells: false);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls());
		var glitter = MakeSpell(
			"glitter",
			effect: null,
			power: 0,
			manaCost: 5,
			new RuleEffect { Type = EffectKind.SetFlag, FlagId = "glitter" });
		state.LearnSpell(glitter);

		Assert.False(encounter.CanCastAnySpell);
		Assert.False(encounter.CastSpell("spark"));
		Assert.False(encounter.CastSpell(MakeSpell("spark", SpellCombatEffect.Damage, 1, 10)));
		Assert.False(encounter.CastSpell("glitter"));
		Assert.False(encounter.CastSpell(string.Empty));
		Assert.Equal(45, state.Mana);
		Assert.Equal(20, encounter.MonsterHealth);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
	}

	[Fact]
	public void UseItem_HealsConsumesItemAndMonsterRetaliates()
	{
		var state = MakeState(withHerb: true);
		state.SetResources(20, 45);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls(1));

		Assert.True(encounter.CanUseItem);
		Assert.True(encounter.UseItem());

		Assert.False(state.HasItem("healing-herb"));
		Assert.Equal(29, state.Health);
		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
		Assert.Contains(encounter.Log, line => line == "You use Healing Herb and recover 15 health.");
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 6 damage.");
	}

	[Fact]
	public void UseItem_FullHealth_ReturnsFalseWithoutConsumingItem()
	{
		var state = MakeState(withHerb: true);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls());

		Assert.False(encounter.CanUseItem);
		Assert.False(encounter.UseItem());
		Assert.True(state.HasItem("healing-herb"));
		Assert.Equal(45, state.Health);
	}

	[Fact]
	public void UseItem_MissingItem_ReturnsFalse()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls());

		Assert.False(encounter.UseItem());
		Assert.False(encounter.UseItem("missing-item"));
	}

	[Fact]
	public void UseItem_ClampsHealingToMaximumHealth()
	{
		var state = MakeState(withHerb: true);
		state.SetResources(40, 45);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls(1));

		Assert.True(encounter.UseItem());

		Assert.Equal(39, state.Health);
		Assert.False(state.HasItem("healing-herb"));
		Assert.Contains(encounter.Log, line => line == "You use Healing Herb and recover 5 health.");
	}

	[Fact]
	public void TryFlee_Success_EndsCombatWithFledAndNoRewards()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(speed: 5), state, Rolls(30));

		Assert.True(encounter.TryFlee());

		Assert.Equal(CombatOutcome.Fled, encounter.Outcome);
		Assert.True(encounter.IsFinished);
		Assert.Equal(45, state.Health);
		Assert.Equal(0, state.Experience);
		Assert.Equal(0, state.Coins);
		Assert.Contains(encounter.Log, line => line == "You escape from Test Beast!");
		Assert.False(encounter.TryFlee());
	}

	[Fact]
	public void TryFlee_Failure_AllowsMonsterTurn()
	{
		var state = MakeState();
		var encounter = new CombatEncounter(MakeMonster(speed: 5), state, Rolls(1, 4));

		Assert.True(encounter.TryFlee());

		Assert.Equal(CombatOutcome.Ongoing, encounter.Outcome);
		Assert.Equal(36, state.Health);
		Assert.Contains(encounter.Log, line => line == "You fail to get away!");
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 9 damage.");
	}

	[Fact]
	public void Attack_PlayerDefeated_EndsCombatWithoutRewards()
	{
		var state = MakeState();
		state.SetResources(5, 45);
		var encounter = new CombatEncounter(MakeMonster(), state, Rolls(1, 4));

		Assert.True(encounter.Attack());

		Assert.Equal(0, state.Health);
		Assert.Equal(CombatOutcome.Defeat, encounter.Outcome);
		Assert.True(encounter.IsFinished);
		Assert.Equal(0, state.Experience);
		Assert.Equal(0, state.Coins);
		Assert.Contains(encounter.Log, line => line == "Test Beast hits you for 5 damage.");
		Assert.Contains(encounter.Log, line => line == "You have been defeated.");
		Assert.False(encounter.Attack());
	}

	[Fact]
	public void Roll_OutOfRange_ThrowsInvalidOperationException()
	{
		var encounter = new CombatEncounter(MakeMonster(), MakeState(), Rolls(5));

		Assert.Throws<InvalidOperationException>(() => encounter.Attack());
	}
}
