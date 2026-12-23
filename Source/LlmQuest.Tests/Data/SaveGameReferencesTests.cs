using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SaveGameReferencesTests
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

	private static Character MakeCharacter(string archetypeId = "warrior")
	{
		return new Character
		{
			Name = "Adventurer",
			ArchetypeId = archetypeId,
			Attributes = new CharacterAttributes
			{
				Strength = 10,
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

	private static SaveGame MakeSave()
	{
		return new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string> { "brass-key" },
			Flags = new List<string>(),
			Mode = GameMode.Playing,
			Narration = "Hello.",
		};
	}

	[Fact]
	public void ValidateReferences_ValidSave_DoesNotThrow()
	{
		SaveGameValidator.ValidateReferences(MakeSave(), MakeCatalog(), MakeItems(), MakeQuests());
	}

	[Fact]
	public void ValidateReferences_ValidSelectedItemAndVictorySave_DoesNotThrow()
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
			Narration = "Done.",
			SelectedItemId = "brass-key",
		};

		SaveGameValidator.ValidateReferences(save, MakeCatalog(), MakeItems(), MakeQuests());
	}

	[Fact]
	public void ValidateReferences_UnknownLocation_ThrowsInvalidDataException()
	{
		var save = MakeSave();
		var invalid = new SaveGame
		{
			Version = save.Version,
			SavedAt = save.SavedAt,
			Character = MakeCharacter(),
			LocationId = "missing-location",
			HeroX = save.HeroX,
			HeroY = save.HeroY,
			Inventory = save.Inventory,
			Flags = save.Flags,
			Mode = save.Mode,
			Narration = save.Narration,
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveGameValidator.ValidateReferences(invalid, MakeCatalog(), MakeItems(), MakeQuests()));

		Assert.Contains("missing-location", ex.Message);
	}

	[Fact]
	public void ValidateReferences_UnknownInventoryItem_ThrowsInvalidDataException()
	{
		var save = MakeSave();
		var invalid = new SaveGame
		{
			Version = save.Version,
			SavedAt = save.SavedAt,
			Character = MakeCharacter(),
			LocationId = save.LocationId,
			HeroX = save.HeroX,
			HeroY = save.HeroY,
			Inventory = new List<string> { "missing-item" },
			Flags = save.Flags,
			Mode = save.Mode,
			Narration = save.Narration,
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveGameValidator.ValidateReferences(invalid, MakeCatalog(), MakeItems(), MakeQuests()));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void ValidateReferences_UnknownQuest_ThrowsInvalidDataException()
	{
		var save = MakeSave();
		var invalid = new SaveGame
		{
			Version = save.Version,
			SavedAt = save.SavedAt,
			Character = MakeCharacter(),
			LocationId = save.LocationId,
			HeroX = save.HeroX,
			HeroY = save.HeroY,
			Inventory = save.Inventory,
			Flags = save.Flags,
			CompletedQuestId = "missing-quest",
			Mode = GameMode.Victory,
			Narration = save.Narration,
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveGameValidator.ValidateReferences(invalid, MakeCatalog(), MakeItems(), MakeQuests()));

		Assert.Contains("missing-quest", ex.Message);
	}

	[Fact]
	public void ValidateReferences_StructurallyInvalidSave_ThrowsBeforeReferenceChecks()
	{
		var save = MakeSave();
		var invalid = new SaveGame
		{
			Version = save.Version,
			SavedAt = save.SavedAt,
			Character = MakeCharacter(),
			LocationId = save.LocationId,
			HeroX = save.HeroX,
			HeroY = save.HeroY,
			Inventory = new List<string> { "missing-item" },
			Flags = save.Flags,
			Mode = GameMode.Playing,
			Narration = save.Narration,
			SelectedItemId = "not-in-inventory",
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveGameValidator.ValidateReferences(invalid, MakeCatalog(), MakeItems(), MakeQuests()));

		Assert.Contains("not in the inventory", ex.Message);
	}

	[Fact]
	public void ValidateReferences_ValidArchetype_DoesNotThrow()
	{
		SaveGameValidator.ValidateReferences(
			MakeSave(),
			MakeCatalog(),
			MakeItems(),
			MakeQuests(),
			new[] { MakeArchetype("warrior") });
	}

	[Fact]
	public void ValidateReferences_UnknownArchetype_ThrowsInvalidDataException()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter("missing-archetype"),
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string>(),
			Flags = new List<string>(),
			Mode = GameMode.Playing,
			Narration = "Hello.",
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			SaveGameValidator.ValidateReferences(
				save,
				MakeCatalog(),
				MakeItems(),
				MakeQuests(),
				new[] { MakeArchetype("warrior") }));

		Assert.Contains("missing-archetype", ex.Message);
	}

	private static Archetype MakeArchetype(string id = "warrior")
	{
		return new Archetype
		{
			Id = id,
			Name = id,
			Description = "Archetype.",
			Attributes = new CharacterAttributes
			{
				Strength = 10,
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
}
