using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SaveRestorerTests
{
	private static readonly DateTimeOffset FixedTime = new(2026, 12, 23, 18, 0, 0, TimeSpan.Zero);

	private static LocationCatalog MakeCatalog()
	{
		return new LocationCatalog(new[]
		{
			new Location
			{
				Id = "village-square",
				Name = "Village Square",
				Background = "Images/village-square.png",
			},
		});
	}

	private static Dictionary<string, Item> MakeItems()
	{
		return new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase)
		{
			["brass-key"] = new Item { Id = "brass-key", Name = "Brass Key" },
			["lantern"] = new Item { Id = "lantern", Name = "Lantern" },
		};
	}

	private static Dictionary<string, Quest> MakeQuests()
	{
		return new Dictionary<string, Quest>(StringComparer.OrdinalIgnoreCase)
		{
			["village-key"] = new Quest
			{
				Id = "village-key",
				Name = "The Cottage Key",
				VictoryText = "Done.",
			},
		};
	}

	private static Dictionary<string, Spell> MakeSpells()
	{
		return new Dictionary<string, Spell>(StringComparer.OrdinalIgnoreCase)
		{
			["spark"] = new Spell
			{
				Id = "spark",
				Name = "Spark",
				Description = "Zap.",
				ManaCost = 10,
				CombatEffect = SpellCombatEffect.Damage,
				CombatPower = 1,
			},
			["mend"] = new Spell
			{
				Id = "mend",
				Name = "Mend",
				Description = "Heal.",
				ManaCost = 10,
				CombatEffect = SpellCombatEffect.Heal,
				CombatPower = 12,
			},
		};
	}

	private static Character MakeCharacter(int strength = 10)
	{
		return new Character
		{
			Name = "Adventurer",
			ArchetypeId = "warrior",
			Attributes = new CharacterAttributes
			{
				Strength = strength,
				Agility = 10,
				Intelligence = 10,
				Vitality = 10,
				Charisma = 10,
			},
			Skills = new CharacterSkills
			{
				Combat = 10,
				Magic = 10,
				Stealth = 10,
				Lockpicking = 10,
			},
		};
	}

	private static SaveGame MakeSave(IEnumerable<string>? knownSpells = null, int? unspentPoints = null, int strength = 10)
	{
		return new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(strength),
			Health = 25,
			Mana = 12,
			Experience = 120,
			Coins = 45,
			UnspentPoints = unspentPoints,
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string>(),
			KnownSpells = knownSpells?.ToList() ?? new List<string>(),
			Flags = new List<string>(),
			Mode = GameMode.Playing,
			Narration = "Restored.",
			SelectedVerb = Verb.Talk,
		};
	}

	[Fact]
	public void RestoreState_ReplacesInventoryFlagsNarrationAndSelection()
	{
		var items = MakeItems();
		var state = new AdventureState();
		state.AddItem(items["lantern"]);
		state.SetFlag("old-flag");
		state.Say("Old narration.");
		state.CompleteQuest("old-quest");
		state.SelectItem(items["lantern"]);
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			Health = 25,
			Mana = 12,
			Experience = 120,
			Coins = 45,
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string> { "lantern", "brass-key" },
			Flags = new List<string> { "z-flag", "a-flag" },
			Mode = GameMode.Playing,
			Narration = "Restored.",
			SelectedVerb = null,
			SelectedItemId = "brass-key",
		};

		SaveRestorer.RestoreState(save, state, MakeCatalog(), items, MakeQuests());

		Assert.Equal(new[] { "lantern", "brass-key" }, state.Inventory.Select(item => item.Id).ToArray());
		Assert.True(state.HasItem("brass-key"));
		Assert.True(state.HasFlag("z-flag"));
		Assert.True(state.HasFlag("a-flag"));
		Assert.False(state.HasFlag("old-flag"));
		Assert.False(state.IsQuestCompleted);
		Assert.Equal("Restored.", state.NarrationText);
		Assert.NotNull(state.Character);
		Assert.Equal("Adventurer", state.Character!.Name);
		Assert.Equal("warrior", state.Character.ArchetypeId);
		Assert.Equal(10, state.Character.Attributes.Strength);
		Assert.Equal(25, state.Health);
		Assert.Equal(12, state.Mana);
		Assert.Equal(120, state.Experience);
		Assert.Equal(45, state.Coins);
		Assert.Equal("brass-key", state.SelectedItem?.Id);
		Assert.Null(state.SelectedVerb);
	}

	[Fact]
	public void RestoreState_RestoresSelectedVerb()
	{
		var save = MakeSave();
		var state = new AdventureState();
		state.SelectItem(MakeItems()["lantern"]);

		SaveRestorer.RestoreState(save, state, MakeCatalog(), MakeItems(), MakeQuests());

		Assert.Equal(Verb.Talk, state.SelectedVerb);
		Assert.Null(state.SelectedItem);
		Assert.Empty(state.Inventory);
		Assert.Equal("Restored.", state.NarrationText);
	}

	[Fact]
	public void RestoreState_RestoresCompletedQuest()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string> { "brass-key" },
			Flags = new List<string>(),
			CompletedQuestId = "village-key",
			Mode = GameMode.Victory,
			Narration = "Victory.",
		};
		var state = new AdventureState();

		SaveRestorer.RestoreState(save, state, MakeCatalog(), MakeItems(), MakeQuests());

		Assert.True(state.IsQuestCompleted);
		Assert.Equal("village-key", state.CompletedQuestId);
		Assert.True(state.HasItem("brass-key"));
		Assert.Null(state.SelectedVerb);
		Assert.Null(state.SelectedItem);
	}

	[Fact]
	public void RestoreState_UnknownLocation_ThrowsWithoutChangingState()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			LocationId = "missing-location",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string> { "brass-key" },
			Flags = new List<string> { "flag" },
			Mode = GameMode.Playing,
			Narration = "Restored.",
		};
		var state = new AdventureState();
		state.Say("Original.");

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveRestorer.RestoreState(save, state, MakeCatalog(), MakeItems(), MakeQuests()));

		Assert.Contains("missing-location", ex.Message);
		Assert.Equal("Original.", state.NarrationText);
		Assert.Empty(state.Inventory);
		Assert.False(state.HasFlag("flag"));
	}

	[Fact]
	public void RestoreState_UnknownItem_ThrowsInvalidDataException()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string> { "missing-item" },
			Flags = new List<string>(),
			Mode = GameMode.Playing,
			Narration = "Restored.",
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveRestorer.RestoreState(save, new AdventureState(), MakeCatalog(), MakeItems(), MakeQuests()));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void RestoreState_UnknownQuest_ThrowsInvalidDataException()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string>(),
			Flags = new List<string>(),
			CompletedQuestId = "missing-quest",
			Mode = GameMode.Victory,
			Narration = "Restored.",
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveRestorer.RestoreState(save, new AdventureState(), MakeCatalog(), MakeItems(), MakeQuests()));

		Assert.Contains("missing-quest", ex.Message);
	}

	[Fact]
	public void ApplyState_UnknownItem_ThrowsInvalidDataException()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string> { "missing-item" },
			Flags = new List<string>(),
			Mode = GameMode.Playing,
			Narration = "Restored.",
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveRestorer.ApplyState(save, new AdventureState(), MakeItems()));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void RestoreState_MissingHealthAndMana_RestoresFullResources()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string>(),
			Flags = new List<string>(),
			Mode = GameMode.Playing,
			Narration = "Restored.",
		};
		var state = new AdventureState();

		SaveRestorer.RestoreState(save, state, MakeCatalog(), MakeItems(), MakeQuests());

		Assert.Equal(50, state.MaxHealth);
		Assert.Equal(30, state.MaxMana);
		Assert.Equal(state.MaxHealth, state.Health);
		Assert.Equal(state.MaxMana, state.Mana);
		Assert.Equal(0, state.Experience);
		Assert.Equal(0, state.Coins);
	}

	[Fact]
	public void RestoreState_RestoresKnownSpells()
	{
		var save = MakeSave(new[] { "spark", "mend" });
		var state = new AdventureState();

		SaveRestorer.RestoreState(
			save,
			state,
			MakeCatalog(),
			MakeItems(),
			MakeQuests(),
			spells: MakeSpells());

		Assert.Equal(2, state.Spells.Count);
		Assert.True(state.HasSpell("spark"));
		Assert.True(state.HasSpell("MEND"));
	}

	[Fact]
	public void RestoreState_UnknownKnownSpell_ThrowsInvalidDataException()
	{
		var save = MakeSave(new[] { "missing-spell" });

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveRestorer.RestoreState(
				save,
				new AdventureState(),
				MakeCatalog(),
				MakeItems(),
				MakeQuests(),
				spells: MakeSpells()));

		Assert.Contains("missing-spell", ex.Message);
	}

	[Fact]
	public void ApplyState_KnownSpellsWithoutCatalog_ThrowsInvalidDataException()
	{
		var save = MakeSave(new[] { "spark" });

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveRestorer.ApplyState(save, new AdventureState(), MakeItems()));

		Assert.Contains("spark", ex.Message);
	}

	[Fact]
	public void RestoreState_RestoresUnspentPointsAndImprovedStats()
	{
		var save = MakeSave(unspentPoints: 1, strength: 12);
		var state = new AdventureState();

		SaveRestorer.RestoreState(
			save,
			state,
			MakeCatalog(),
			MakeItems(),
			MakeQuests(),
			spells: MakeSpells());

		Assert.Equal(120, state.Experience);
		Assert.Equal(2, state.Level);
		Assert.Equal(1, state.UnspentPoints);
		Assert.Equal(12, state.Character!.Attributes.Strength);
		Assert.Equal(25, state.Health);
		Assert.Equal(12, state.Mana);
	}

	[Fact]
	public void RestoreState_MissingUnspentPoints_UsesPointsEarnedFromExperience()
	{
		var save = MakeSave();
		var state = new AdventureState();

		SaveRestorer.RestoreState(
			save,
			state,
			MakeCatalog(),
			MakeItems(),
			MakeQuests(),
			spells: MakeSpells());

		Assert.Null(save.UnspentPoints);
		Assert.Equal(2, state.Level);
		Assert.Equal(2, state.UnspentPoints);
	}
}
