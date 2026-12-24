using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class LocationLoaderTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestTests-{Guid.NewGuid():N}");

	public LocationLoaderTests()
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

	private static string LocationWithRule(string conditions, string effects)
	{
		return $$"""
		{
		  "id": "square",
		  "name": "Square",
		  "background": "Images/square.png",
		  "hotspots": [
			{
			  "id": "h",
			  "name": "H",
			  "x": 0,
			  "y": 0,
			  "width": 10,
			  "height": 10,
			  "interactions": [
				{ "conditions": {{conditions}}, "effects": {{effects}} }
			  ]
			}
		  ]
		}
		""";
	}

	private static string LocationWithEncounters(string encountersJson)
	{
		return $$"""
		{
		  "id": "forest",
		  "name": "Forest",
		  "background": "Images/forest.png",
		  "encounters": {{encountersJson}}
		}
		""";
	}

	[Fact]
	public void Parse_ValidJson_ReturnsLocation()
	{
		var location = LocationLoader.Parse(
			"""{"id":"village-square","name":"Village Square","background":"Images/village-square.png"}""");

		Assert.Equal("village-square", location.Id);
		Assert.Equal("Village Square", location.Name);
		Assert.Equal("Images/village-square.png", location.Background);
		Assert.Empty(location.Hotspots);
	}

	[Fact]
	public void Parse_WithoutMusic_LeavesMusicNull()
	{
		var location = LocationLoader.Parse(
			"""{"id":"village-square","name":"Village Square","background":"Images/village-square.png"}""");

		Assert.Null(location.Music);
	}

	[Fact]
	public void Parse_WithMusic_ReadsMusicPath()
	{
		var location = LocationLoader.Parse(
			"""{"id":"village-square","name":"Village Square","background":"Images/village-square.png","music":"Music/village-square.wav"}""");

		Assert.Equal("Music/village-square.wav", location.Music);
	}

	[Fact]
	public void Parse_EmptyMusic_ThrowsInvalidDataException()
	{
		var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(
			"""{"id":"village-square","name":"Village Square","background":"Images/village-square.png","music":"   "}"""));

		Assert.Contains("music", ex.Message);
	}

	[Fact]
	public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
	{
		var location = LocationLoader.Parse(
			"""
			{
			  // location data
			  "Id": "square",
			  "NAME": "Village Square",
			  "Background": "Images/square.png",
			}
			""");

		Assert.Equal("square", location.Id);
		Assert.Equal("Village Square", location.Name);
		Assert.Equal("Images/square.png", location.Background);
	}

	[Fact]
	public void Parse_WithInteractionRules_ReadsConditionsAndEffects()
	{
		var location = LocationLoader.Parse(
			"""
			{
			  "id": "square",
			  "name": "Square",
			  "background": "Images/square.png",
			  "hotspots": [
				{
				  "id": "well",
				  "name": "Old Well",
				  "x": 10,
				  "y": 20,
				  "width": 100,
				  "height": 80,
				  "interactions": [
					{
					  "conditions": [ { "type": "verb", "verb": "look" } ],
					  "effects": [ { "type": "say", "text": "A deep well." } ]
					},
					{
					  "conditions": [
						{ "type": "selectedItem", "itemId": "brass-key" },
						{ "type": "flag", "flagId": "door-open", "value": false }
					  ],
					  "effects": [
						{ "type": "giveItem", "itemId": "brass-key" },
						{ "type": "setFlag", "flagId": "door-open" },
						{ "type": "completeQuest", "questId": "village-key" },
						{ "type": "playSound", "soundId": "click" },
						{ "type": "goToLocation", "locationId": "cellar" }
					  ]
					}
				  ]
				}
			  ]
			}
			""");

		var hotspot = Assert.Single(location.Hotspots);
		Assert.Equal("well", hotspot.Id);
		Assert.Equal("Old Well", hotspot.Name);
		Assert.Equal(10, hotspot.X);
		Assert.Equal(20, hotspot.Y);
		Assert.Equal(100, hotspot.Width);
		Assert.Equal(80, hotspot.Height);
		Assert.Equal(2, hotspot.Interactions.Count);

		var lookRule = hotspot.Interactions[0];
		var lookCondition = Assert.Single(lookRule.Conditions);
		Assert.Equal(ConditionKind.Verb, lookCondition.Type);
		Assert.Equal(Verb.Look, lookCondition.Verb);
		var lookEffect = Assert.Single(lookRule.Effects);
		Assert.Equal(EffectKind.Say, lookEffect.Type);
		Assert.Equal("A deep well.", lookEffect.Text);

		var itemRule = hotspot.Interactions[1];
		Assert.Equal(2, itemRule.Conditions.Count);
		Assert.Equal(ConditionKind.SelectedItem, itemRule.Conditions[0].Type);
		Assert.Equal("brass-key", itemRule.Conditions[0].ItemId);
		Assert.Equal(ConditionKind.Flag, itemRule.Conditions[1].Type);
		Assert.Equal("door-open", itemRule.Conditions[1].FlagId);
		Assert.False(itemRule.Conditions[1].Value);
		Assert.Equal(
			new EffectKind?[]
			{
				EffectKind.GiveItem,
				EffectKind.SetFlag,
				EffectKind.CompleteQuest,
				EffectKind.PlaySound,
				EffectKind.GoToLocation,
			},
			itemRule.Effects.Select(effect => effect.Type).ToArray());
		Assert.Equal("brass-key", itemRule.Effects[0].ItemId);
		Assert.Equal("door-open", itemRule.Effects[1].FlagId);
		Assert.Equal("village-key", itemRule.Effects[2].QuestId);
		Assert.Equal("click", itemRule.Effects[3].SoundId);
		Assert.Equal("cellar", itemRule.Effects[4].LocationId);
	}

	[Theory]
	[InlineData("""{"name":"A","background":"b.png"}""", "id")]
	[InlineData("""{"id":"a","background":"b.png"}""", "name")]
	[InlineData("""{"id":"a","name":"A"}""", "background")]
	public void Parse_MissingRequiredField_ThrowsInvalidDataException(string json, string field)
	{
		var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));

		Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_WithStartPosition_ReadsValues()
	{
		var location = LocationLoader.Parse(
			"""{"id":"a","name":"A","background":"b.png","startX":123,"startY":456}""");

		Assert.Equal(123, location.StartX);
		Assert.Equal(456, location.StartY);
	}

	[Fact]
	public void Parse_WithOnlyOneStartCoordinate_ThrowsInvalidDataException()
	{
		var ex = Assert.Throws<InvalidDataException>(() =>
			LocationLoader.Parse("""{"id":"a","name":"A","background":"b.png","startX":123}"""));

		Assert.Contains("start", ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_WithNegativeStartPosition_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() =>
			LocationLoader.Parse("""{"id":"a","name":"A","background":"b.png","startX":-1,"startY":10}"""));
	}

	[Fact]
	public void Parse_HotspotMissingName_ThrowsInvalidDataException()
	{
		var json = """
		{
		  "id": "a", "name": "A", "background": "a.png",
		  "hotspots": [ { "id": "well", "x": 0, "y": 0, "width": 10, "height": 10 } ]
		}
		""";

		var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));

		Assert.Contains("name", ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_HotspotWithNonPositiveBounds_ThrowsInvalidDataException()
	{
		var json = """
		{
		  "id": "a", "name": "A", "background": "a.png",
		  "hotspots": [ { "id": "well", "name": "Well", "x": 0, "y": 0, "width": 0, "height": 10 } ]
		}
		""";

		Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));
	}

	[Fact]
	public void Parse_HotspotWithDuplicateIds_ThrowsInvalidDataException()
	{
		var json = """
		{
		  "id": "a", "name": "A", "background": "a.png",
		  "hotspots": [
			{ "id": "dup", "name": "One", "x": 0, "y": 0, "width": 10, "height": 10 },
			{ "id": "dup", "name": "Two", "x": 20, "y": 0, "width": 10, "height": 10 }
		  ]
		}
		""";

		var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));

		Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData("""[]""", """[{"type":"say","text":"Hi"}]""")]
	[InlineData("""[{"type":"verb","verb":"look"}]""", """[]""")]
	public void Parse_RuleWithoutConditionsOrEffects_ThrowsInvalidDataException(string conditions, string effects)
	{
		Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(LocationWithRule(conditions, effects)));
	}

	[Theory]
	[InlineData("""[{"type":"verb"}]""")]
	[InlineData("""[{"type":"selectedItem"}]""")]
	[InlineData("""[{"type":"hasItem"}]""")]
	[InlineData("""[{"type":"flag"}]""")]
	[InlineData("""[{}]""")]
	public void Parse_ConditionMissingRequiredField_ThrowsInvalidDataException(string conditions)
	{
		Assert.Throws<InvalidDataException>(() =>
			LocationLoader.Parse(LocationWithRule(conditions, """[{"type":"say","text":"Hi"}]""")));
	}

	[Theory]
	[InlineData("""[{"type":"say"}]""")]
	[InlineData("""[{"type":"giveItem"}]""")]
	[InlineData("""[{"type":"takeItem"}]""")]
	[InlineData("""[{"type":"setFlag"}]""")]
	[InlineData("""[{"type":"clearFlag"}]""")]
	[InlineData("""[{"type":"completeQuest"}]""")]
	[InlineData("""[{"type":"goToLocation"}]""")]
	[InlineData("""[{"type":"playSound"}]""")]
	[InlineData("""[{"type":"learnSpell"}]""")]
	[InlineData("""[{"type":"openShop"}]""")]
	[InlineData("""[{}]""")]
	public void Parse_EffectMissingRequiredField_ThrowsInvalidDataException(string effects)
	{
		Assert.Throws<InvalidDataException>(() =>
			LocationLoader.Parse(LocationWithRule("""[{"type":"verb","verb":"look"}]""", effects)));
	}

	[Theory]
	[InlineData("""[{"type":"verb","verb":"dance"}]""")]
	[InlineData("""[{"type":"dance"}]""")]
	public void Parse_UnknownCondition_ThrowsInvalidDataException(string conditions)
	{
		Assert.Throws<InvalidDataException>(() =>
			LocationLoader.Parse(LocationWithRule(conditions, """[{"type":"say","text":"Hi"}]""")));
	}

	[Fact]
	public void Parse_UnknownEffectType_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() =>
			LocationLoader.Parse(LocationWithRule(
				"""[{"type":"verb","verb":"look"}]""",
				"""[{"type":"dance","text":"Hi"}]""")));
	}

	[Fact]
	public void Parse_MalformedJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => LocationLoader.Parse("{"));
	}

	[Fact]
	public void Parse_NullJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => LocationLoader.Parse("null"));
	}

	[Fact]
	public void Parse_WithEncounters_ReadsTables()
	{
		var location = LocationLoader.Parse(LocationWithEncounters(
			"""[{"trigger":"enter","chance":50,"monsters":[{"monsterId":"forest-wolf","weight":2},{"monsterId":"cave-rat","weight":1}]},{"trigger":"walk","chance":25,"monsters":[{"monsterId":"cave-rat","weight":1}]}]"""));

		Assert.Equal(2, location.Encounters.Count);
		Assert.Equal(EncounterTrigger.Enter, location.Encounters[0].Trigger);
		Assert.Equal(50, location.Encounters[0].Chance);
		Assert.Equal(2, location.Encounters[0].Monsters.Count);
		Assert.Equal("forest-wolf", location.Encounters[0].Monsters[0].MonsterId);
		Assert.Equal(2, location.Encounters[0].Monsters[0].Weight);
		Assert.Equal(EncounterTrigger.Walk, location.Encounters[1].Trigger);
		Assert.Equal(25, location.Encounters[1].Chance);
		Assert.Equal("cave-rat", location.Encounters[1].Monsters[0].MonsterId);
	}

	[Theory]
	[InlineData("null", "encounters")]
	[InlineData("[null]", "null encounter")]
	[InlineData("""[{"chance":50,"monsters":[{"monsterId":"wolf","weight":1}]}]""", "trigger")]
	[InlineData("""[{"trigger":"sleep","chance":50,"monsters":[{"monsterId":"wolf","weight":1}]}]""", "JSON")]
	[InlineData("""[{"trigger":"enter","chance":-1,"monsters":[{"monsterId":"wolf","weight":1}]}]""", "chance")]
	[InlineData("""[{"trigger":"enter","chance":101,"monsters":[{"monsterId":"wolf","weight":1}]}]""", "chance")]
	[InlineData("""[{"trigger":"enter","chance":50,"monsters":[]}]""", "at least one")]
	[InlineData("""[{"trigger":"enter","chance":50}]""", "monsters")]
	[InlineData("""[{"trigger":"enter","chance":50,"monsters":[null]}]""", "null monster entry")]
	[InlineData("""[{"trigger":"enter","chance":50,"monsters":[{"weight":1}]}]""", "monsterId")]
	[InlineData("""[{"trigger":"enter","chance":50,"monsters":[{"monsterId":"wolf","weight":0}]}]""", "weight")]
	public void Parse_InvalidEncounters_ThrowsInvalidDataException(string encountersJson, string expected)
	{
		var ex = Assert.Throws<InvalidDataException>(() =>
			LocationLoader.Parse(LocationWithEncounters(encountersJson)));

		Assert.Contains(expected, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void LoadFile_ReadsLocationFromDisk()
	{
		var path = Path.Combine(_tempDirectory, "village.json");
		File.WriteAllText(path, """{"id":"village","name":"Village","background":"Images/village.png"}""");

		var location = LocationLoader.LoadFile(path);

		Assert.Equal("village", location.Id);
	}

	[Fact]
	public void LoadFile_InvalidFile_IncludesPathInMessage()
	{
		var path = Path.Combine(_tempDirectory, "broken.json");
		File.WriteAllText(path, "{}");

		var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.LoadFile(path));

		Assert.Contains(path, ex.Message);
	}

	[Fact]
	public void LoadDirectory_LoadsJsonFilesInPathOrder_AndIgnoresOtherFiles()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "notes.txt"), "ignore me");
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"second","name":"Second","background":"b.png"}""");
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"first","name":"First","background":"a.png"}""");

		var locations = LocationLoader.LoadDirectory(_tempDirectory);

		Assert.Equal(new[] { "first", "second" }, locations.Select(location => location.Id).ToArray());
	}

	[Fact]
	public void LoadDirectory_DuplicateIds_ThrowsInvalidDataException()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"dup","name":"One","background":"a.png"}""");
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"dup","name":"Two","background":"b.png"}""");

		Assert.Throws<InvalidDataException>(() => LocationLoader.LoadDirectory(_tempDirectory));
	}

	[Fact]
	public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
	{
		Assert.Throws<DirectoryNotFoundException>(() =>
			LocationLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
	}
}
