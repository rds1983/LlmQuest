using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SaveCodecTests
{
	private static readonly DateTimeOffset FixedTime = new(2026, 12, 23, 18, 0, 0, TimeSpan.Zero);

	private const string ValidCharacterJson =
		"\"character\":{\"name\":\"Adventurer\",\"archetypeId\":\"warrior\"," +
		"\"attributes\":{\"strength\":10,\"agility\":10,\"intelligence\":10,\"vitality\":10,\"charisma\":10}," +
		"\"skills\":{\"combat\":10,\"magic\":10,\"stealth\":10,\"lockpicking\":10}}";

	private static Character MakeCharacter()
	{
		return new Character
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
		};
	}

	private static SaveGame MakeSave()
	{
		return new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
			Health = 37,
			Mana = 21,
			Experience = 120,
			Coins = 45,
			UnspentPoints = 3,
			LocationId = "village-square",
			HeroX = 812.5f,
			HeroY = 610.25f,
			Inventory = new List<string> { "brass-key" },
			KnownSpells = new List<string> { "spark", "mend" },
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
		Assert.NotNull(loaded.Character);
		Assert.Equal("Adventurer", loaded.Character!.Name);
		Assert.Equal("warrior", loaded.Character.ArchetypeId);
		Assert.Equal(10, loaded.Character.Attributes.Strength);
		Assert.Equal(10, loaded.Character.Attributes.Agility);
		Assert.Equal(10, loaded.Character.Attributes.Intelligence);
		Assert.Equal(10, loaded.Character.Attributes.Vitality);
		Assert.Equal(10, loaded.Character.Attributes.Charisma);
		Assert.Equal(10, loaded.Character.Skills.Combat);
		Assert.Equal(10, loaded.Character.Skills.Magic);
		Assert.Equal(10, loaded.Character.Skills.Stealth);
		Assert.Equal(10, loaded.Character.Skills.Lockpicking);
		Assert.Equal(37, loaded.Health);
		Assert.Equal(21, loaded.Mana);
		Assert.Equal(120, loaded.Experience);
		Assert.Equal(45, loaded.Coins);
		Assert.Equal(3, loaded.UnspentPoints);
		Assert.Equal("village-square", loaded.LocationId);
		Assert.Equal(812.5f, loaded.HeroX);
		Assert.Equal(610.25f, loaded.HeroY);
		Assert.Equal(new[] { "brass-key" }, loaded.Inventory);
		Assert.Equal(new[] { "spark", "mend" }, loaded.KnownSpells);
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
			Character = MakeCharacter(),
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
		Assert.Equal("Adventurer", loaded.Character?.Name);
	}

	[Fact]
	public void Serialize_WritesCamelCaseVersionedJson()
	{
		var json = SaveCodec.Serialize(MakeSave());

		Assert.Contains("\"version\": 2", json);
		Assert.Contains("\"savedAt\"", json);
		Assert.Contains("\"character\": {", json);
		Assert.Contains("\"archetypeId\": \"warrior\"", json);
		Assert.Contains("\"strength\": 10", json);
		Assert.Contains("\"health\": 37", json);
		Assert.Contains("\"mana\": 21", json);
		Assert.Contains("\"experience\": 120", json);
		Assert.Contains("\"coins\": 45", json);
		Assert.Contains("\"unspentPoints\": 3", json);
		Assert.Contains("\"knownSpells\": [", json);
		Assert.Contains("\"spark\"", json);
		Assert.Contains("\"locationId\": \"village-square\"", json);
		Assert.Contains("\"mode\": \"playing\"", json);
		Assert.Contains("\"selectedVerb\": \"look\"", json);
	}

	[Fact]
	public void Serialize_InvalidSave_ThrowsInvalidDataException()
	{
		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion + 1,
			SavedAt = FixedTime,
			Character = MakeCharacter(),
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
			Character = save.Character,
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
			Character = save.Character,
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

	public static IEnumerable<object[]> InvalidSaveJsonCases()
	{
		yield return new object[]
		{
			$$"""{"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"version",
		};
		yield return new object[]
		{
			$$"""{"version":3,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"version",
		};
		yield return new object[]
		{
			$$"""{"version":2,"locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"savedAt",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"locationId",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"",{{ValidCharacterJson}}}""",
			"mode",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"title",{{ValidCharacterJson}}}""",
			"mode",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"victory",{{ValidCharacterJson}}}""",
			"completedQuestId",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"completedQuestId":"village-key","narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"completedQuestId",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":["brass-key","BRASS-KEY"],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"duplicate",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":["f","F"],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"duplicate",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[""],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"inventory",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":null,"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"inventory",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":null,"mode":"playing",{{ValidCharacterJson}}}""",
			"narration",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":-1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"non-negative",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"locationId",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":["brass-key"],"flags":[],"narration":"","mode":"playing","selectedItemId":"missing-item",{{ValidCharacterJson}}}""",
			"missing-item",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":["brass-key"],"flags":[],"narration":"","mode":"playing","selectedVerb":"look","selectedItemId":"brass-key",{{ValidCharacterJson}}}""",
			"both",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","selectedVerb":"dance",{{ValidCharacterJson}}}""",
			"Invalid save JSON",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"frozen",{{ValidCharacterJson}}}""",
			"Invalid save JSON",
		};
		yield return new object[]
		{
			"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""",
			"character",
		};
		yield return new object[]
		{
			"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","character":{"name":"Adventurer","archetypeId":"warrior","attributes":{"strength":0,"agility":10,"intelligence":10,"vitality":10,"charisma":10},"skills":{"combat":10,"magic":10,"stealth":10,"lockpicking":10}},"locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""",
			"Strength",
		};
		yield return new object[]
		{
			"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","character":{"name":"","archetypeId":"warrior","attributes":{"strength":10,"agility":10,"intelligence":10,"vitality":10,"charisma":10},"skills":{"combat":10,"magic":10,"stealth":10,"lockpicking":10}},"locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""",
			"name",
		};
		yield return new object[]
		{
			"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","character":{"name":"Adventurer","archetypeId":" ","attributes":{"strength":10,"agility":10,"intelligence":10,"vitality":10,"charisma":10},"skills":{"combat":10,"magic":10,"stealth":10,"lockpicking":10}},"locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing"}""",
			"archetypeId",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","health":-1,{{ValidCharacterJson}}}""",
			"health",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","health":51,{{ValidCharacterJson}}}""",
			"health",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","mana":-1,{{ValidCharacterJson}}}""",
			"mana",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","mana":31,{{ValidCharacterJson}}}""",
			"mana",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","experience":-1,{{ValidCharacterJson}}}""",
			"experience",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","coins":-1,{{ValidCharacterJson}}}""",
			"coins",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"knownSpells":null,"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"knownSpells",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"knownSpells":["spark",""],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"knownSpells",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"knownSpells":["spark","SPARK"],"flags":[],"narration":"","mode":"playing",{{ValidCharacterJson}}}""",
			"knownSpells",
		};
		yield return new object[]
		{
			$$"""{"version":2,"savedAt":"2026-12-23T18:00:00Z","locationId":"village-square","heroX":1,"heroY":2,"inventory":[],"flags":[],"narration":"","mode":"playing","unspentPoints":-1,{{ValidCharacterJson}}}""",
			"unspentPoints",
		};
	}

	[Theory]
	[MemberData(nameof(InvalidSaveJsonCases))]
	public void Deserialize_InvalidSaveData_ThrowsInvalidDataException(string json, string expectedFragment)
	{
		var ex = Assert.Throws<InvalidDataException>(() => SaveCodec.Deserialize(json));

		Assert.Contains(expectedFragment, ex.Message, StringComparison.OrdinalIgnoreCase);
	}
}
