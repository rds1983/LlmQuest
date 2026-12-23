using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SaveCodecTests
{
	private static readonly DateTimeOffset FixedTime = new(2026, 12, 23, 18, 0, 0, TimeSpan.Zero);

	private static SaveGame MakeSave()
	{
		return new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			LocationId = "village-square",
			HeroX = 812.5f,
			HeroY = 610.25f,
			Inventory = new List<string> { "brass-key" },
			Flags = new List<string> { "well-taken", "cottage-unlocked" },
			CompletedQuestId = null,
			Mode = GameMode.Playing,
			Narration = "The old well.",
			SelectedVerb = Verb.Look,
			SelectedItemId = null,
		};
	}

	[Fact]
	public void SerializeThenDeserialize_RoundTripsAllFields()
	{
		var save = MakeSave();

		var json = SaveCodec.Serialize(save);
		var loaded = SaveCodec.Deserialize(json);

		Assert.Equal(SaveGame.CurrentVersion, loaded.Version);
		Assert.Equal(FixedTime, loaded.SavedAt);
		Assert.Equal("village-square", loaded.LocationId);
		Assert.Equal(812.5f, loaded.HeroX);
		Assert.Equal(610.25f, loaded.HeroY);
		Assert.Equal(new[] { "brass-key" }, loaded.Inventory);
		Assert.Equal(new[] { "well-taken", "cottage-unlocked" }, loaded.Flags);
		Assert.Null(loaded.CompletedQuestId);
		Assert.Equal(GameMode.Playing, loaded.Mode);
		Assert.Equal("The old well.", loaded.Narration);
		Assert.Equal(Verb.Look, loaded.SelectedVerb);
		Assert.Null(loaded.SelectedItemId);
	}

	[Fact]
	public void SerializeThenDeserialize_VictorySaveWithSelectedItem_RoundTrips()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			LocationId = "cottage-interior",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = new List<string> { "brass-key" },
			Flags = new List<string> { "well-taken" },
			CompletedQuestId = "village-key",
			Mode = GameMode.Victory,
			Narration = "The lock turns.",
			SelectedVerb = null,
			SelectedItemId = "brass-key",
		};

		var loaded = SaveCodec.Deserialize(SaveCodec.Serialize(save));

		Assert.Equal(GameMode.Victory, loaded.Mode);
		Assert.Equal("village-key", loaded.CompletedQuestId);
		Assert.Null(loaded.SelectedVerb);
		Assert.Equal("brass-key", loaded.SelectedItemId);
	}

	[Fact]
	public void Serialize_WritesCamelCaseVersionedJson()
	{
		var json = SaveCodec.Serialize(MakeSave());

		Assert.Contains("\"version\": 1", json);
		Assert.Contains("\"savedAt\"", json);
		Assert.Contains("\"locationId\": \"village-square\"", json);
		Assert.Contains("\"mode\": \"playing\"", json);
		Assert.Contains("\"selectedVerb\": \"look\"", json);
	}

	[Fact]
	public void Serialize_InvalidSave_ThrowsInvalidDataException()
	{
		var save = new SaveGame
		{
			Version = 2,
			SavedAt = FixedTime,
			LocationId = "village-square",
			Mode = GameMode.Playing,
		};

		Assert.Throws<InvalidDataException>(() => SaveCodec.Serialize(save));
	}

	[Fact]
	public void Validate_NullSave_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => SaveGameValidator.Validate(null));
	}

	[Fact]
	public void Validate_MissingSavedAt_ThrowsInvalidDataException()
	{
		var save = MakeSave();
		var invalid = new SaveGame
		{
			Version = save.Version,
			LocationId = save.LocationId,
			HeroX = save.HeroX,
			HeroY = save.HeroY,
			Inventory = save.Inventory,
			Flags = save.Flags,
			Mode = save.Mode,
			Narration = save.Narration,
		};

		var ex = Assert.Throws<InvalidDataException>(() => SaveGameValidator.Validate(invalid));

		Assert.Contains("savedAt", ex.Message);
	}

	[Theory]
	[InlineData(float.NaN)]
	[InlineData(float.PositiveInfinity)]
	[InlineData(float.NegativeInfinity)]
	public void Validate_NonFiniteHeroPosition_ThrowsInvalidDataException(float value)
	{
		var save = MakeSave();
		var invalid = new SaveGame
		{
			Version = save.Version,
			SavedAt = save.SavedAt,
			LocationId = save.LocationId,
			HeroX = value,
			HeroY = save.HeroY,
			Inventory = save.Inventory,
			Flags = save.Flags,
			Mode = save.Mode,
			Narration = save.Narration,
		};

		var ex = Assert.Throws<InvalidDataException>(() => SaveGameValidator.Validate(invalid));

		Assert.Contains("finite", ex.Message);
	}

	[Fact]
	public void Deserialize_MalformedJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => SaveCodec.Deserialize("{"));
	}

	[Fact]
	public void Deserialize_NullJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => SaveCodec.Deserialize("null"));
	}

	[Theory]
	[InlineData("""{"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""", "version")]
	[InlineData("""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""", "version")]
	[InlineData("""{"version":1,"locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""", "savedAt")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""", "locationId")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":""}""", "mode")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"title"}""", "mode")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"victory"}""", "completedQuestId")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"completedQuestId":"village-key","narration":"","mode":"playing"}""", "completedQuestId")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":["brass-key","BRASS-KEY"],"flags":[],"narration":"","mode":"playing"}""", "duplicate")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":["f","F"],"narration":"","mode":"playing"}""", "duplicate")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[""],"flags":[],"narration":"","mode":"playing"}""", "inventory")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":null,"flags":[],"narration":"","mode":"playing"}""", "inventory")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":null,"mode":"playing"}""", "narration")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":-1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""", "non-negative")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""", "locationId")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":["brass-key"],"flags":[],"narration":"","mode":"playing","selectedItemId":"missing-item"}""", "missing-item")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":["brass-key"],"flags":[],"narration":"","mode":"playing","selectedVerb":"look","selectedItemId":"brass-key"}""", "both")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","selectedVerb":"dance"}""", "Invalid save JSON")]
	[InlineData("""{"version":1,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"frozen"}""", "Invalid save JSON")]
	public void Deserialize_InvalidSaveData_ThrowsInvalidDataException(string json, string expectedFragment)
	{
		var ex = Assert.Throws<InvalidDataException>(() => SaveCodec.Deserialize(json));

		Assert.Contains(expectedFragment, ex.Message, StringComparison.OrdinalIgnoreCase);
	}
}
