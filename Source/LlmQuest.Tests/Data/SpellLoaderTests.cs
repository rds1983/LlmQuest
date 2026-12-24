using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SpellLoaderTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestSpellTests-{Guid.NewGuid():N}");

	public SpellLoaderTests()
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

	private const string ValidDamageJson =
		"""{"id":"spark","name":"Spark","description":"Zaps a foe.","manaCost":10,"combatEffect":"damage","combatPower":1}""";

	[Fact]
	public void Parse_ValidCombatSpell_ReturnsSpell()
	{
		var spell = SpellLoader.Parse(ValidDamageJson);

		Assert.Equal("spark", spell.Id);
		Assert.Equal("Spark", spell.Name);
		Assert.Equal("Zaps a foe.", spell.Description);
		Assert.Equal(10, spell.ManaCost);
		Assert.Equal(SpellCombatEffect.Damage, spell.CombatEffect);
		Assert.Equal(1, spell.CombatPower);
		Assert.Empty(spell.ExplorationEffects);
	}

	[Fact]
	public void Parse_ExplorationSpell_ReadsEffects()
	{
		var spell = SpellLoader.Parse(
			"""{"id":"glow","name":"Glow","description":"Light.","manaCost":5,"explorationEffects":[{"type":"say","text":"Glow."},{"type":"setFlag","flagId":"lit"}]}""");

		Assert.Null(spell.CombatEffect);
		Assert.Equal(0, spell.CombatPower);
		Assert.Equal(2, spell.ExplorationEffects.Count);
		Assert.Equal(EffectKind.Say, spell.ExplorationEffects[0].Type);
		Assert.Equal("Glow.", spell.ExplorationEffects[0].Text);
		Assert.Equal(EffectKind.SetFlag, spell.ExplorationEffects[1].Type);
		Assert.Equal("lit", spell.ExplorationEffects[1].FlagId);
	}

	[Fact]
	public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
	{
		var spell = SpellLoader.Parse(
			"""
			{
			  // spell data
			  "ID": "mend",
			  "Name": "Mend",
			  "Description": "Heals.",
			  "ManaCost": 10,
			  "CombatEffect": "heal",
			  "CombatPower": 12,
			}
			""");

		Assert.Equal("mend", spell.Id);
		Assert.Equal(SpellCombatEffect.Heal, spell.CombatEffect);
	}

	[Theory]
	[InlineData("""{"name":"S","description":"D","manaCost":1,"combatEffect":"damage","combatPower":1}""", "id")]
	[InlineData("""{"id":"s","description":"D","manaCost":1,"combatEffect":"damage","combatPower":1}""", "name")]
	[InlineData("""{"id":"s","name":"S","manaCost":1,"combatEffect":"damage","combatPower":1}""", "description")]
	public void Parse_MissingRequiredField_ThrowsInvalidDataException(string json, string field)
	{
		var ex = Assert.Throws<InvalidDataException>(() => SpellLoader.Parse(json));

		Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":0,"combatEffect":"damage","combatPower":1}""", "manaCost")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"combatEffect":"damage","combatPower":0}""", "combatPower")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"combatEffect":"damage"}""", "combatPower")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"combatPower":1}""", "combatPower")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1}""", "combatEffect")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"explorationEffects":null}""", "explorationEffects")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"explorationEffects":[null]}""", "null effect")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"explorationEffects":[{"type":"say"}]}""", "text")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"explorationEffects":[{"type":"dance"}]}""", "JSON")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"explorationEffects":[{"type":"startDialogue","dialogueId":"d"}]}""", "startDialogue")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"explorationEffects":[{"type":"startCombat","monsterId":"m"}]}""", "startCombat")]
	[InlineData("""{"id":"s","name":"S","description":"D","manaCost":1,"combatEffect":"dance","combatPower":1}""", "JSON")]
	public void Parse_InvalidSpell_ThrowsInvalidDataException(string json, string expected)
	{
		var ex = Assert.Throws<InvalidDataException>(() => SpellLoader.Parse(json));

		Assert.Contains(expected, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_MalformedOrEmptyJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => SpellLoader.Parse("{"));
		Assert.Throws<InvalidDataException>(() => SpellLoader.Parse("null"));
	}

	[Fact]
	public void LoadDirectory_LoadsInOrderAndRejectsDuplicates()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), ValidDamageJson.Replace("\"spark\"", "\"second\""));
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), ValidDamageJson.Replace("\"spark\"", "\"first\""));

		var spells = SpellLoader.LoadDirectory(_tempDirectory);

		Assert.Equal(new[] { "first", "second" }, spells.Select(spell => spell.Id).ToArray());

		File.WriteAllText(Path.Combine(_tempDirectory, "c.json"), ValidDamageJson.Replace("\"spark\"", "\"FIRST\""));

		Assert.Throws<InvalidDataException>(() => SpellLoader.LoadDirectory(_tempDirectory));
	}

	[Fact]
	public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
	{
		Assert.Throws<DirectoryNotFoundException>(() =>
			SpellLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
	}

	[Fact]
	public void ShippedSpells_LoadWithExpectedData()
	{
		var directory = Path.Combine(AppContext.BaseDirectory, "TestData", "GameJson", "Spells");

		var spells = SpellLoader.LoadDirectory(directory);

		Assert.Contains(spells, spell => spell.Id == "spark" && spell.CombatEffect == SpellCombatEffect.Damage);
		Assert.Contains(spells, spell => spell.Id == "mend" && spell.CombatEffect == SpellCombatEffect.Heal);
		Assert.Contains(spells, spell => spell.Id == "ward" && spell.CombatEffect == SpellCombatEffect.Defend);
		Assert.Contains(spells, spell => spell.Id == "firebolt" && spell.CombatEffect == SpellCombatEffect.Damage);
		Assert.Contains(spells, spell => spell.Id == "glow" && spell.ExplorationEffects.Count > 0);
	}

	[Fact]
	public void ShippedGlowExplorationEffects_ApplyThroughInteractionEngine()
	{
		var directory = Path.Combine(AppContext.BaseDirectory, "TestData", "GameJson", "Spells");
		var glow = SpellLoader.LoadDirectory(directory).Single(spell => spell.Id == "glow");
		var state = new AdventureState();
		state.SetCharacter(Character.Create("Aria", new Archetype
		{
			Id = "mage",
			Name = "Mage",
			Attributes = new CharacterAttributes
			{
				Strength = 1,
				Agility = 1,
				Intelligence = 1,
				Vitality = 1,
				Charisma = 1,
			},
			Skills = new CharacterSkills { Combat = 1, Magic = 1, Stealth = 1, Lockpicking = 1 },
		}));
		var engine = new InteractionEngine(new Dictionary<string, Item>());

		engine.Apply(glow.ExplorationEffects, state);

		Assert.True(state.HasFlag("spell.glow.cast"));
		Assert.Equal(
			"A soft golden light gathers around your hand, pushing back the shadows.",
			state.NarrationText);
	}
}
