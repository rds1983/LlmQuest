using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class EncounterResolverTests
{
	private static Location MakeLocation(params LocationEncounter[] encounters)
	{
		return new Location
		{
			Id = "forest",
			Name = "Forest",
			Background = "Images/forest.png",
			Encounters = encounters.ToList(),
		};
	}

	private static LocationEncounter Encounter(EncounterTrigger trigger, int chance, params (string MonsterId, int Weight)[] entries)
	{
		return new LocationEncounter
		{
			Trigger = trigger,
			Chance = chance,
			Monsters = entries
				.Select(entry => new EncounterEntry { MonsterId = entry.MonsterId, Weight = entry.Weight })
				.ToList(),
		};
	}

	private static Func<int, int, int> Rolls(List<(int Min, int Max)> calls, params int[] values)
	{
		var queue = new Queue<int>(values);
		return (min, max) =>
		{
			calls.Add((min, max));
			if (queue.Count == 0)
			{
				throw new InvalidOperationException("No roll queued.");
			}

			return queue.Dequeue();
		};
	}

	[Fact]
	public void TryTrigger_NoEncountersOrOtherTrigger_ReturnsNullWithoutRolls()
	{
		var calls = new List<(int Min, int Max)>();
		var next = Rolls(calls);

		Assert.Null(EncounterResolver.TryTrigger(MakeLocation(), EncounterTrigger.Enter, next));
		Assert.Null(EncounterResolver.TryTrigger(
			MakeLocation(Encounter(EncounterTrigger.Enter, 100, ("wolf", 1))),
			EncounterTrigger.Walk,
			next));
		Assert.Empty(calls);
	}

	[Fact]
	public void TryTrigger_ChanceZero_ReturnsNullWithoutRolls()
	{
		var calls = new List<(int Min, int Max)>();
		var location = MakeLocation(Encounter(EncounterTrigger.Enter, 0, ("wolf", 1)));

		Assert.Null(EncounterResolver.TryTrigger(location, EncounterTrigger.Enter, Rolls(calls)));
		Assert.Empty(calls);
	}

	[Fact]
	public void TryTrigger_ChanceFailure_ReturnsNullWithoutWeightRoll()
	{
		var calls = new List<(int Min, int Max)>();
		var location = MakeLocation(Encounter(EncounterTrigger.Enter, 50, ("wolf", 2), ("rat", 1)));

		Assert.Null(EncounterResolver.TryTrigger(location, EncounterTrigger.Enter, Rolls(calls, 50)));
		Assert.Equal(new[] { (0, 100) }, calls);
	}

	[Theory]
	[InlineData(0, "wolf")]
	[InlineData(1, "wolf")]
	[InlineData(2, "rat")]
	public void TryTrigger_ChanceSuccess_SelectsWeightedMonster(int pick, string expected)
	{
		var calls = new List<(int Min, int Max)>();
		var location = MakeLocation(Encounter(EncounterTrigger.Enter, 50, ("wolf", 2), ("rat", 1)));

		var result = EncounterResolver.TryTrigger(location, EncounterTrigger.Enter, Rolls(calls, 49, pick));

		Assert.Equal(expected, result);
		Assert.Equal(new[] { (0, 100), (0, 3) }, calls);
	}

	[Fact]
	public void TryTrigger_Chance100_SkipsChanceRoll()
	{
		var calls = new List<(int Min, int Max)>();
		var location = MakeLocation(Encounter(EncounterTrigger.Enter, 100, ("rat", 1)));

		var result = EncounterResolver.TryTrigger(location, EncounterTrigger.Enter, Rolls(calls, 0));

		Assert.Equal("rat", result);
		Assert.Equal(new[] { (0, 1) }, calls);
	}

	[Fact]
	public void TryTrigger_MultipleGroups_FirstFailureFallsThroughToNext()
	{
		var calls = new List<(int Min, int Max)>();
		var location = MakeLocation(
			Encounter(EncounterTrigger.Walk, 20, ("rat", 1)),
			Encounter(EncounterTrigger.Walk, 100, ("wolf", 1)));

		var result = EncounterResolver.TryTrigger(location, EncounterTrigger.Walk, Rolls(calls, 50, 0));

		Assert.Equal("wolf", result);
		Assert.Equal(new[] { (0, 100), (0, 1) }, calls);
	}

	[Fact]
	public void TryTrigger_MultipleGroups_StopsAtFirstSuccess()
	{
		var calls = new List<(int Min, int Max)>();
		var location = MakeLocation(
			Encounter(EncounterTrigger.Walk, 100, ("rat", 1)),
			Encounter(EncounterTrigger.Walk, 100, ("wolf", 1)));

		var result = EncounterResolver.TryTrigger(location, EncounterTrigger.Walk, Rolls(calls, 0));

		Assert.Equal("rat", result);
		Assert.Equal(new[] { (0, 1) }, calls);
	}

	[Fact]
	public void TryTrigger_OutOfRangeRolls_ThrowInvalidOperationException()
	{
		var chanceLocation = MakeLocation(Encounter(EncounterTrigger.Enter, 50, ("wolf", 1)));
		Assert.Throws<InvalidOperationException>(() =>
			EncounterResolver.TryTrigger(chanceLocation, EncounterTrigger.Enter, Rolls(new(), 100)));

		var weightLocation = MakeLocation(Encounter(EncounterTrigger.Enter, 100, ("wolf", 2), ("rat", 1)));
		Assert.Throws<InvalidOperationException>(() =>
			EncounterResolver.TryTrigger(weightLocation, EncounterTrigger.Enter, Rolls(new(), 3)));
	}

	[Theory]
	[InlineData(0, "a")]
	[InlineData(1, "a")]
	[InlineData(2, "b")]
	[InlineData(4, "b")]
	[InlineData(5, "c")]
	public void PickMonster_UsesWeightedCumulativeRanges(int pick, string expected)
	{
		var calls = new List<(int Min, int Max)>();
		var entries = new[]
		{
			new EncounterEntry { MonsterId = "a", Weight = 2 },
			new EncounterEntry { MonsterId = "b", Weight = 3 },
			new EncounterEntry { MonsterId = "c", Weight = 1 },
		};

		var result = EncounterResolver.PickMonster(entries, Rolls(calls, pick));

		Assert.Equal(expected, result);
		Assert.Equal(new[] { (0, 6) }, calls);
	}

	[Fact]
	public void PickMonster_EmptyOrAllNullEntries_ReturnsNull()
	{
		var calls = new List<(int Min, int Max)>();
		var next = Rolls(calls);

		Assert.Null(EncounterResolver.PickMonster(Array.Empty<EncounterEntry>(), next));
		Assert.Null(EncounterResolver.PickMonster(new EncounterEntry[] { null! }, next));
		Assert.Empty(calls);
	}

	[Fact]
	public void PickMonster_NonPositiveWeight_ThrowsInvalidOperationException()
	{
		var entries = new[] { new EncounterEntry { MonsterId = "a", Weight = 0 } };

		Assert.Throws<InvalidOperationException>(() =>
			EncounterResolver.PickMonster(entries, Rolls(new())));
	}

	[Fact]
	public void ResolverAndCombat_RewardContinuity()
	{
		var location = MakeLocation(Encounter(EncounterTrigger.Enter, 100, ("forest-wolf", 1)));
		var monster = new Monster
		{
			Id = "forest-wolf",
			Name = "Forest Wolf",
			Description = "A lean grey wolf.",
			MaxHealth = 1,
			Attack = 1,
			Defense = 0,
			Speed = 1,
			RewardXp = 15,
			RewardCoins = 4,
		};
		var state = new AdventureState();
		state.SetCharacter(Character.Create("Hero", new Archetype
		{
			Id = "warrior",
			Name = "Warrior",
			Attributes = new CharacterAttributes
			{
				Strength = 20,
				Agility = 20,
				Intelligence = 20,
				Vitality = 20,
				Charisma = 20,
			},
			Skills = new CharacterSkills { Combat = 20, Magic = 20, Stealth = 20, Lockpicking = 20 },
		}));

		var monsterId = EncounterResolver.TryTrigger(location, EncounterTrigger.Enter, (_, _) => 0);
		Assert.Equal(monster.Id, monsterId);

		var encounter = new CombatEncounter(monster, state, _ => 1);
		Assert.True(encounter.Attack());
		Assert.Equal(CombatOutcome.Victory, encounter.Outcome);
		Assert.Equal(15, state.Experience);
		Assert.Equal(4, state.Coins);
	}
}
