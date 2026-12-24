using System.Text.Json;
using Json.Schema;

namespace LlmQuest.Tests.Data;

public class SchemaValidationTests
{
	private static readonly string TestDataDirectory = Path.Combine(AppContext.BaseDirectory, "TestData");

	[Fact]
	public void ShippedLocations_ConformToLocationSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Locations", schemas.Location);
	}

	[Fact]
	public void ShippedHotspots_ConformToHotspotSchema()
	{
		var schemas = BuildSchemas();
		var locationsDirectory = Path.Combine(TestDataDirectory, "GameJson", "Locations");
		var files = Directory.EnumerateFiles(locationsDirectory, "*.json").OrderBy(file => file).ToList();
		Assert.NotEmpty(files);

		foreach (var file in files)
		{
			using var document = JsonDocument.Parse(File.ReadAllText(file));
			if (!document.RootElement.TryGetProperty("hotspots", out var hotspots))
			{
				continue;
			}

			foreach (var hotspot in hotspots.EnumerateArray())
			{
				AssertValid(schemas.Hotspot, hotspot, $"{Path.GetFileName(file)} hotspot");
			}
		}
	}

	[Fact]
	public void ShippedItems_ConformToItemSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Items", schemas.Item);
	}

	[Fact]
	public void ShippedQuests_ConformToQuestSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Quests", schemas.Quest);
	}

	[Fact]
	public void ShippedDialogues_ConformToDialogueSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Dialogues", schemas.Dialogue);
	}

	[Fact]
	public void ShippedArchetypes_ConformToArchetypeSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Archetypes", schemas.Archetype);
	}

	[Fact]
	public void ShippedMonsters_ConformToMonsterSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Monsters", schemas.Monster);
	}

	[Fact]
	public void ShippedSpells_ConformToSpellSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Spells", schemas.Spell);
	}

	[Fact]
	public void ShippedShops_ConformToShopSchema()
	{
		var schemas = BuildSchemas();
		AssertDirectoryValid("Shops", schemas.Shop);
	}

	[Fact]
	public void ShopSchema_AcceptsValidShopAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Shop,
			"""{"id":"market","name":"Market","description":"Wares.","stock":[{"itemId":"healing-herb","buyPrice":8,"sellPrice":3}]}""",
			"valid shop");
		AssertInvalid(schemas.Shop, """{"id":"m","name":"M","description":"D","stock":[]}""");
		AssertInvalid(schemas.Shop, """{"id":"m","name":"M","description":"D"}""");
		AssertInvalid(schemas.Shop, """{"id":"m","name":"M","description":"D","stock":[{"itemId":"a","buyPrice":0,"sellPrice":0}]}""");
		AssertInvalid(schemas.Shop, """{"id":"m","name":"M","description":"D","stock":[{"itemId":"a","buyPrice":2,"sellPrice":-1}]}""");
		AssertInvalid(schemas.Shop, """{"id":"m","name":"M","description":"D","stock":[{"itemId":"a","buyPrice":2}]}""");
		AssertInvalid(schemas.Shop, """{"id":"m","name":"M","description":"D","stock":[{"itemId":"a","buyPrice":2,"sellPrice":1,"extra":true}]}""");
		AssertInvalid(schemas.Shop, """{"id":"m","name":"M","description":"D","stock":[],"extra":true}""");
	}

	[Fact]
	public void SpellSchema_AcceptsValidSpellsAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Spell,
			"""{"id":"spark","name":"Spark","description":"Zap.","manaCost":10,"combatEffect":"damage","combatPower":1}""",
			"combat spell");
		AssertValid(
			schemas.Spell,
			"""{"id":"glow","name":"Glow","description":"Light.","manaCost":5,"explorationEffects":[{"type":"say","text":"Glow."}]}""",
			"exploration spell");
		AssertInvalid(schemas.Spell, """{"id":"s","name":"S","description":"D"}""");
		AssertInvalid(schemas.Spell, """{"id":"s","name":"S","description":"D","manaCost":0}""");
		AssertInvalid(schemas.Spell, """{"id":"s","name":"S","description":"D","manaCost":1,"combatEffect":"dance","combatPower":1}""");
		AssertInvalid(schemas.Spell, """{"id":"s","name":"S","description":"D","manaCost":1,"combatPower":0}""");
		AssertInvalid(schemas.Spell, """{"id":"s","name":"S","description":"D","manaCost":1,"extra":true}""");
		AssertInvalid(schemas.Spell, """{"id":"s","name":"S","description":"D","manaCost":1,"explorationEffects":[{"type":"dance"}]}""");
	}

	[Fact]
	public void ArchetypeSchema_AcceptsAndValidatesSpells()
	{
		var schemas = BuildSchemas();
		var baseStats = """
			"attributes":{"strength":10,"agility":10,"intelligence":10,"vitality":10,"charisma":10},
			"skills":{"combat":10,"magic":10,"stealth":10,"lockpicking":10}
			""";

		AssertValid(
			schemas.Archetype,
			$$"""{"id":"a","name":"A","description":"D",{{baseStats}},"spells":["spark","mend"]}""",
			"archetype with spells");
		AssertInvalid(schemas.Archetype, $$"""{"id":"a","name":"A","description":"D",{{baseStats}},"spells":["spark","spark"]}""");
		AssertInvalid(schemas.Archetype, $$"""{"id":"a","name":"A","description":"D",{{baseStats}},"spells":[1]}""");
	}

	[Fact]
	public void MonsterSchema_AcceptsValidMonsterAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Monster,
			"""{"id":"m","name":"Monster","description":"Dangerous.","maxHealth":20,"attack":6,"defense":1,"speed":5,"rewardXp":10,"rewardCoins":3}""",
			"valid monster");
		AssertValid(
			schemas.Monster,
			"""{"id":"m","name":"Monster","description":"Dangerous.","maxHealth":20,"attack":6,"defense":1,"speed":5,"rewardXp":10,"rewardCoins":3,"victoryFlag":"m-defeated"}""",
			"monster with victoryFlag");
		AssertInvalid(
			schemas.Monster,
			"""{"id":"m","name":"Monster","description":"Dangerous.","maxHealth":20,"attack":6,"defense":1,"speed":5,"rewardXp":10,"rewardCoins":3,"victoryFlag":""}""");
		AssertInvalid(
			schemas.Monster,
			"""{"id":"m","name":"Monster","description":"Dangerous.","maxHealth":0,"attack":6,"defense":1,"speed":5,"rewardXp":10,"rewardCoins":3}""");
		AssertInvalid(
			schemas.Monster,
			"""{"id":"m","name":"Monster","description":"Dangerous.","maxHealth":20,"attack":6,"defense":-1,"speed":5,"rewardXp":10,"rewardCoins":3}""");
		AssertInvalid(
			schemas.Monster,
			"""{"id":"m","name":"Monster","description":"Dangerous.","maxHealth":20,"attack":6,"defense":1,"speed":5,"rewardXp":10}""");
		AssertInvalid(
			schemas.Monster,
			"""{"id":"m","name":"Monster","description":"Dangerous.","maxHealth":20,"attack":6,"defense":1,"speed":5,"rewardXp":10,"rewardCoins":3,"extra":true}""");
	}

	[Fact]
	public void ArchetypeSchema_AcceptsValidArchetypeAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Archetype,
			"""{"id":"a","name":"A","description":"D","attributes":{"strength":10,"agility":10,"intelligence":10,"vitality":10,"charisma":10},"skills":{"combat":10,"magic":10,"stealth":10,"lockpicking":10}}""",
			"valid archetype");
		AssertInvalid(
			schemas.Archetype,
			"""{"id":"a","name":"A","description":"D","attributes":{"strength":10,"agility":10,"intelligence":10,"vitality":10,"charisma":10}}""");
		AssertInvalid(
			schemas.Archetype,
			"""{"id":"a","name":"A","description":"D","attributes":{"strength":0,"agility":10,"intelligence":10,"vitality":10,"charisma":10},"skills":{"combat":10,"magic":10,"stealth":10,"lockpicking":10}}""");
		AssertInvalid(
			schemas.Archetype,
			"""{"id":"a","name":"A","description":"D","attributes":{"strength":10,"agility":10,"intelligence":10,"vitality":10,"charisma":10},"skills":{"combat":10,"magic":10,"stealth":10,"lockpicking":10},"extra":true}""");
	}

	[Fact]
	public void LocationSchema_RejectsMissingRequiredFieldsAndUnknownProperties()
	{
		var schemas = BuildSchemas();

		AssertInvalid(schemas.Location, """{"id":"a","name":"A"}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","extra":true}""");
		AssertInvalid(schemas.Location, """{"id":"a","background":"b.png"}""");
	}

	[Fact]
	public void LocationSchema_AcceptsValidStartPositionAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Location,
			"""{"id":"a","name":"A","background":"b.png","startX":0,"startY":900}""",
			"location with start position");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","startX":-1}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","startY":1.5}""");
	}

	[Fact]
	public void LocationSchema_AcceptsMusicAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Location,
			"""{"id":"a","name":"A","background":"b.png","music":"Music/village-square.wav"}""",
			"location with music");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","music":""}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","music":123}""");
	}

	[Fact]
	public void LocationSchema_RejectsInvalidHotspot()
	{
		var schemas = BuildSchemas();

		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","hotspots":[{"id":"h","name":"H"}]}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","hotspots":"not-an-array"}""");
	}

	[Fact]
	public void LocationSchema_AcceptsValidEncountersAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Location,
			"""{"id":"a","name":"A","background":"b.png","encounters":[{"trigger":"enter","chance":50,"monsters":[{"monsterId":"forest-wolf","weight":2},{"monsterId":"cave-rat","weight":1}]},{"trigger":"walk","chance":0,"monsters":[{"monsterId":"cave-rat","weight":1}]}]}""",
			"location with encounters");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","encounters":[{"chance":50,"monsters":[{"monsterId":"wolf","weight":1}]}]}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","encounters":[{"trigger":"sleep","chance":50,"monsters":[{"monsterId":"wolf","weight":1}]}]}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","encounters":[{"trigger":"enter","chance":101,"monsters":[{"monsterId":"wolf","weight":1}]}]}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","encounters":[{"trigger":"enter","chance":50,"monsters":[]}]}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","encounters":[{"trigger":"enter","chance":50,"monsters":[{"monsterId":"wolf","weight":0}]}]}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","encounters":[{"trigger":"enter","chance":50,"monsters":[{"monsterId":"wolf","weight":1,"extra":true}]}]}""");
		AssertInvalid(schemas.Location, """{"id":"a","name":"A","background":"b.png","encounters":[{"trigger":"enter","chance":50,"monsters":[{"monsterId":"wolf","weight":1}],"extra":true}]}""");
	}

	[Fact]
	public void HotspotSchema_AcceptsValidRulesAndRejectsBadValues()
	{
		var schemas = BuildSchemas();

		AssertValid(schemas.Hotspot, """{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10}""", "valid hotspot");
		AssertValid(
			schemas.Hotspot,
			"""
			{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10,"interactions":[
			  {"conditions":[{"type":"verb","verb":"look"}],"effects":[{"type":"say","text":"Hello."}]},
			  {"conditions":[{"type":"selectedItem","itemId":"brass-key"},{"type":"flag","flagId":"open","value":false}],
			   "effects":[{"type":"giveItem","itemId":"brass-key"},{"type":"completeQuest","questId":"village-key"}]}
			]}
			""",
			"valid hotspot with interactions");

		AssertInvalid(schemas.Hotspot, """{"id":"h","name":"H","x":0,"y":0,"width":0,"height":10}""");
		AssertInvalid(schemas.Hotspot, """{"id":"h","name":"H","x":-1,"y":0,"width":10,"height":10}""");
		AssertInvalid(schemas.Hotspot, """{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10,"defaultResponse":"Nothing."}""");
		AssertInvalid(
			schemas.Hotspot,
			"""{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10,"interactions":[{"conditions":[{"type":"verb","verb":"dance"}],"effects":[{"type":"say","text":"Hi."}]}]}""");
		AssertInvalid(
			schemas.Hotspot,
			"""{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10,"interactions":[{"conditions":[{"type":"dance"}],"effects":[{"type":"say","text":"Hi."}]}]}""");
		AssertInvalid(
			schemas.Hotspot,
			"""{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10,"interactions":[{"conditions":[{"type":"verb","verb":"look"}],"effects":[{"type":"dance"}]}]}""");
		AssertInvalid(
			schemas.Hotspot,
			"""{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10,"interactions":[{"conditions":[],"effects":[{"type":"say","text":"Hi."}]}]}""");
		AssertInvalid(
			schemas.Hotspot,
			"""{"id":"h","name":"H","x":0,"y":0,"width":10,"height":10,"interactions":[{"conditions":[{"type":"verb","verb":"look"}],"effects":[]}]}""");
	}

	[Fact]
	public void ItemSchema_RejectsMissingNameAndUnknownProperties()
	{
		var schemas = BuildSchemas();

		AssertValid(schemas.Item, """{"id":"herb","name":"Herb","combatHeal":15}""", "item with combatHeal");
		AssertInvalid(schemas.Item, """{"id":"key"}""");
		AssertInvalid(schemas.Item, """{"id":"key","name":"Key","extra":1}""");
		AssertInvalid(schemas.Item, """{"id":"key","name":"Key","description":""}""");
		AssertInvalid(schemas.Item, """{"id":"herb","name":"Herb","combatHeal":0}""");
	}

	[Fact]
	public void QuestSchema_RejectsMissingVictoryTextAndUnknownProperties()
	{
		var schemas = BuildSchemas();

		AssertValid(schemas.Quest, """{"id":"q","name":"Q","victoryText":"Done."}""", "valid quest");
		AssertInvalid(schemas.Quest, """{"id":"q","name":"Q"}""");
		AssertInvalid(schemas.Quest, """{"id":"q","name":"Q","victoryText":"Done.","requiredItemId":"brass-key"}""");
	}

	[Fact]
	public void QuestSchema_AcceptsObjectivesAndRejectsInvalidValues()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Quest,
			"""
			{"id":"q","name":"Q","victoryText":"Done.","objectives":[
			  {"id":"a","text":"Find key","conditions":[{"type":"hasItem","itemId":"brass-key"}]}
			]}
			""",
			"quest with objectives");
		AssertInvalid(
			schemas.Quest,
			"""{"id":"q","name":"Q","victoryText":"Done.","objectives":[{"id":"a","text":"Find key","conditions":[]}]}""");
		AssertInvalid(
			schemas.Quest,
			"""{"id":"q","name":"Q","victoryText":"Done.","objectives":[{"id":"a","text":"Find key"}]}""");
		AssertInvalid(
			schemas.Quest,
			"""{"id":"q","name":"Q","victoryText":"Done.","objectives":[{"id":"a","text":"Find key","conditions":[{"type":"dance"}]}]}""");
		AssertInvalid(
			schemas.Quest,
			"""{"id":"q","name":"Q","victoryText":"Done.","objectives":[{"id":"a","text":"Find key","conditions":[{"type":"flag","flagId":"f"}],"extra":1}]}""");
	}

	[Fact]
	public void DialogueSchema_AcceptsValidDialogueAndRejectsInvalid()
	{
		var schemas = BuildSchemas();

		AssertValid(
			schemas.Dialogue,
			"""
			{"id":"d","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi",
			  "effects":[{"type":"setFlag","flagId":"f"}],
			  "choices":[
				{"text":"Bye","next":null},
				{"text":"More","conditions":[{"type":"hasItem","itemId":"brass-key"}],
				 "effects":[{"type":"giveItem","itemId":"brass-key"}],"next":"a"}
			  ]}]}
			""",
			"valid dialogue");

		AssertInvalid(schemas.Dialogue, """{"id":"d","start":"a","nodes":[]}""");
		AssertInvalid(schemas.Dialogue, """{"id":"d","start":"a"}""");
		AssertInvalid(schemas.Dialogue, """{"id":"d","start":"a","nodes":[{"id":"a","speaker":"S"}]}""");
		AssertInvalid(schemas.Dialogue, """{"id":"d","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{}]}]}""");
		AssertInvalid(schemas.Dialogue, """{"id":"d","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","extra":1}]}""");
		AssertInvalid(schemas.Dialogue, """{"id":"d","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye","conditions":[{"type":"dance"}]}]}]}""");
	}

	private static Schemas BuildSchemas()
	{
		var schemasDirectory = Path.Combine(TestDataDirectory, "Schemas");
		var registry = new SchemaRegistry();
		var options = new BuildOptions { SchemaRegistry = registry };

		var rule = JsonSchema.FromFile(Path.Combine(schemasDirectory, "rule.schema.json"), options);
		registry.Register(rule);
		var hotspot = JsonSchema.FromFile(Path.Combine(schemasDirectory, "hotspot.schema.json"), options);
		registry.Register(hotspot);
		var location = JsonSchema.FromFile(Path.Combine(schemasDirectory, "location.schema.json"), options);
		registry.Register(location);
		var item = JsonSchema.FromFile(Path.Combine(schemasDirectory, "item.schema.json"), options);
		registry.Register(item);
		var quest = JsonSchema.FromFile(Path.Combine(schemasDirectory, "quest.schema.json"), options);
		registry.Register(quest);
		var dialogue = JsonSchema.FromFile(Path.Combine(schemasDirectory, "dialogue.schema.json"), options);
		registry.Register(dialogue);
		var archetype = JsonSchema.FromFile(Path.Combine(schemasDirectory, "archetype.schema.json"), options);
		registry.Register(archetype);
		var monster = JsonSchema.FromFile(Path.Combine(schemasDirectory, "monster.schema.json"), options);
		registry.Register(monster);
		var spell = JsonSchema.FromFile(Path.Combine(schemasDirectory, "spell.schema.json"), options);
		registry.Register(spell);
		var shop = JsonSchema.FromFile(Path.Combine(schemasDirectory, "shop.schema.json"), options);
		registry.Register(shop);

		return new Schemas(location, hotspot, item, quest, dialogue, archetype, monster, spell, shop);
	}

	private static void AssertDirectoryValid(string category, JsonSchema schema)
	{
		var directory = Path.Combine(TestDataDirectory, "GameJson", category);
		var files = Directory.EnumerateFiles(directory, "*.json").OrderBy(file => file).ToList();
		Assert.NotEmpty(files);

		foreach (var file in files)
		{
			using var document = JsonDocument.Parse(File.ReadAllText(file));
			AssertValid(schema, document.RootElement, Path.GetFileName(file));
		}
	}

	private static void AssertValid(JsonSchema schema, string json, string label)
	{
		using var document = JsonDocument.Parse(json);
		AssertValid(schema, document.RootElement, label);
	}

	private static void AssertValid(JsonSchema schema, JsonElement instance, string label)
	{
		var result = schema.Evaluate(instance, new EvaluationOptions { OutputFormat = OutputFormat.List });
		Assert.True(result.IsValid, $"{label} failed schema validation: {result}");
	}

	private static void AssertInvalid(JsonSchema schema, string json)
	{
		using var document = JsonDocument.Parse(json);
		var result = schema.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
		Assert.False(result.IsValid, $"Expected schema validation to fail for: {json}");
	}

	private sealed record Schemas(JsonSchema Location, JsonSchema Hotspot, JsonSchema Item, JsonSchema Quest, JsonSchema Dialogue, JsonSchema Archetype, JsonSchema Monster, JsonSchema Spell, JsonSchema Shop);
}
