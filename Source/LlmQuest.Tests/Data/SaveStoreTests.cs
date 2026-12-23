using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SaveStoreTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestSaveTests-{Guid.NewGuid():N}");

	public SaveStoreTests()
	{
		Directory.CreateDirectory(_tempDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_tempDirectory))
		{
			Directory.Delete(_tempDirectory, recursive: true);
		}
	}

	private static SaveGame MakeSave(DateTimeOffset savedAt, string locationId = "village-square", string narration = "Hello.")
	{
		return new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = savedAt,
			Character = new Character
			{
				Name = "Adventurer",
				ArchetypeId = "warrior",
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
			},
			LocationId = locationId,
			HeroX = 100.5f,
			HeroY = 200.25f,
			Inventory = new List<string> { "brass-key" },
			Flags = new List<string> { "well-taken" },
			Mode = GameMode.Playing,
			Narration = narration,
		};
	}

	[Theory]
	[InlineData("  My   Save  ", "My Save")]
	[InlineData("\tSave\nName ", "Save Name")]
	[InlineData("", "")]
	[InlineData("   ", "")]
	[InlineData(null, "")]
	public void NormalizeName_CollapsesWhitespace(string? name, string expected)
	{
		Assert.Equal(expected, SaveStore.NormalizeName(name));
	}

	[Theory]
	[InlineData("Save 1")]
	[InlineData("My Save")]
	[InlineData("a.b")]
	public void TryValidateName_ValidNames_ReturnsTrue(string name)
	{
		Assert.True(SaveStore.TryValidateName(name, out var error));
		Assert.Null(error);
	}

	[Fact]
	public void TryValidateName_MaxLength_IsAccepted()
	{
		var name = new string('a', SaveStore.MaxNameLength);

		Assert.True(SaveStore.TryValidateName(name, out var error));
		Assert.Null(error);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData(".")]
	[InlineData("..")]
	[InlineData("Save.")]
	[InlineData("a/b")]
	[InlineData("a\\b")]
	[InlineData("a:b")]
	[InlineData("a*b")]
	[InlineData("a?b")]
	[InlineData("a<b")]
	[InlineData("a>b")]
	[InlineData("a|b")]
	[InlineData("a\"b")]
	[InlineData("a\u0001b")]
	public void TryValidateName_InvalidNames_ReturnsFalse(string name)
	{
		Assert.False(SaveStore.TryValidateName(name, out var error));
		Assert.NotNull(error);
	}

	[Fact]
	public void TryValidateName_TooLong_ReturnsFalse()
	{
		var name = new string('a', SaveStore.MaxNameLength + 1);

		Assert.False(SaveStore.TryValidateName(name, out var error));
		Assert.Contains(SaveStore.MaxNameLength.ToString(), error);
	}

	[Fact]
	public void SaveThenLoad_RoundTripsAndLeavesNoTempFile()
	{
		var directory = Path.Combine(_tempDirectory, "nested", "saves");
		var store = new SaveStore(directory);
		var save = MakeSave(new DateTimeOffset(2026, 12, 23, 18, 0, 0, TimeSpan.Zero));

		store.Save("My Save", save);

		Assert.True(store.Exists("My Save"));
		Assert.True(File.Exists(Path.Combine(directory, "My Save.json")));
		Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
		Assert.True(store.TryLoad("My Save", out var loaded, out var error));
		Assert.Null(error);
		Assert.NotNull(loaded);
		Assert.Equal("Adventurer", loaded!.Character?.Name);
		Assert.Equal("village-square", loaded.LocationId);
		Assert.Equal(100.5f, loaded.HeroX);
		Assert.Equal(new[] { "brass-key" }, loaded.Inventory);
		Assert.Equal(new[] { "well-taken" }, loaded.Flags);
		Assert.Equal("Hello.", loaded.Narration);

		var direct = store.Load("My Save");
		Assert.Equal("village-square", direct.LocationId);
	}

	[Fact]
	public void Save_NormalizesWhitespaceInFileName()
	{
		var store = new SaveStore(_tempDirectory);

		store.Save("  My   Save  ", MakeSave(DateTimeOffset.UtcNow));

		Assert.True(File.Exists(Path.Combine(_tempDirectory, "My Save.json")));
		Assert.True(store.Exists("My Save"));
	}

	[Fact]
	public void Save_OverwritesExistingSave()
	{
		var store = new SaveStore(_tempDirectory);
		var first = MakeSave(new DateTimeOffset(2026, 12, 23, 18, 0, 0, TimeSpan.Zero), narration: "First");
		var second = MakeSave(new DateTimeOffset(2026, 12, 23, 19, 0, 0, TimeSpan.Zero), narration: "Second");

		store.Save("Slot", first);
		store.Save("Slot", second);

		Assert.Equal("Second", store.Load("Slot").Narration);
	}

	[Fact]
	public void Save_InvalidName_ThrowsArgumentException()
	{
		var store = new SaveStore(_tempDirectory);

		Assert.Throws<ArgumentException>(() => store.Save("bad/name", MakeSave(DateTimeOffset.UtcNow)));
	}

	[Fact]
	public void Save_InvalidSave_ThrowsInvalidDataExceptionAndWritesNothing()
	{
		var directory = Path.Combine(_tempDirectory, "invalid");
		var store = new SaveStore(directory);
		var save = new SaveGame
		{
			Version = 0,
			SavedAt = DateTimeOffset.UtcNow,
			LocationId = "village-square",
			Mode = GameMode.Playing,
		};

		Assert.Throws<InvalidDataException>(() => store.Save("Slot", save));
		Assert.False(Directory.Exists(directory));
	}

	[Fact]
	public void TryLoad_MissingSave_ReturnsFalseWithError()
	{
		var store = new SaveStore(_tempDirectory);

		Assert.False(store.TryLoad("missing", out var save, out var error));
		Assert.Null(save);
		Assert.Contains("missing", error);
		Assert.Throws<InvalidDataException>(() => store.Load("missing"));
	}

	[Fact]
	public void TryLoad_CorruptSave_ReturnsFalseWithError()
	{
		var store = new SaveStore(_tempDirectory);
		File.WriteAllText(Path.Combine(_tempDirectory, "broken.json"), "{");

		Assert.False(store.TryLoad("broken", out var save, out var error));
		Assert.Null(save);
		Assert.Contains("Invalid save JSON", error);
	}

	[Fact]
	public void ListSlots_SortsReadableSavesByNewestAndMarksCorruptSlotsUnreadable()
	{
		var store = new SaveStore(_tempDirectory);
		var older = new DateTimeOffset(2026, 12, 23, 18, 0, 0, TimeSpan.Zero);
		var newer = new DateTimeOffset(2026, 12, 23, 19, 0, 0, TimeSpan.Zero);
		store.Save("Older", MakeSave(older));
		store.Save("Newest", MakeSave(newer));
		File.WriteAllText(Path.Combine(_tempDirectory, "Broken.json"), "not json");

		var slots = store.ListSlots();

		Assert.Equal(new[] { "Newest", "Older", "Broken" }, slots.Select(slot => slot.Name).ToArray());
		Assert.True(slots[0].IsReadable);
		Assert.Equal(newer, slots[0].SavedAt);
		Assert.Equal(newer, slots[0].Data!.SavedAt);
		Assert.True(slots[1].IsReadable);
		Assert.False(slots[2].IsReadable);
		Assert.Null(slots[2].Data);
		Assert.Null(slots[2].SavedAt);
		Assert.NotNull(slots[2].Error);
		Assert.Equal("Newest", store.GetLatestReadable()!.Name);
	}

	[Fact]
	public void ListSlots_EmptyOrMissingDirectory_ReturnsEmpty()
	{
		var missingStore = new SaveStore(Path.Combine(_tempDirectory, "not-created"));
		Assert.Empty(missingStore.ListSlots());
		Assert.Null(missingStore.GetLatestReadable());

		Assert.Empty(new SaveStore(_tempDirectory).ListSlots());
		Assert.Null(new SaveStore(_tempDirectory).GetLatestReadable());
	}

	[Fact]
	public void Delete_RemovesExistingSaveAndReturnsWhetherDeleted()
	{
		var store = new SaveStore(_tempDirectory);
		store.Save("Slot", MakeSave(DateTimeOffset.UtcNow));

		Assert.True(store.Delete("Slot"));
		Assert.False(store.Exists("Slot"));
		Assert.False(store.Delete("Slot"));
		Assert.False(store.Delete("bad/name"));
	}

	[Fact]
	public void NextAvailableName_ReturnsFirstUnusedNumberedName()
	{
		var store = new SaveStore(_tempDirectory);

		Assert.Equal("Save 1", store.NextAvailableName());

		store.Save("Save 1", MakeSave(DateTimeOffset.UtcNow));
		Assert.Equal("Save 2", store.NextAvailableName());

		store.Save("save 2", MakeSave(DateTimeOffset.UtcNow));
		Assert.Equal("Save 3", store.NextAvailableName());
	}

	[Fact]
	public void Exists_InvalidName_ReturnsFalse()
	{
		var store = new SaveStore(_tempDirectory);

		Assert.False(store.Exists("bad/name"));
		Assert.False(store.Exists(""));
	}
}
