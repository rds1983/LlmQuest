using LlmQuest.Data;

namespace LlmQuest.Tests.Data;

public class ArchetypeLoaderTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestArchetypeTests-{Guid.NewGuid():N}");

	public ArchetypeLoaderTests()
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

	private static string ArchetypeJson(string attributes = """{"strength":14,"agility":10,"intelligence":8,"vitality":14,"charisma":9}""", string skills = """{"combat":12,"magic":2,"stealth":3,"lockpicking":3}""", string? spells = null)
	{
		var spellsProperty = spells is null ? string.Empty : $",{Environment.NewLine}  \"spells\": {spells}";
		return $$"""
		{
		  "id": "warrior",
		  "name": "Warrior",
		  "description": "A sturdy fighter.",
		  "attributes": {{attributes}},
		  "skills": {{skills}}{{spellsProperty}}
		}
		""";
	}

	[Fact]
	public void Parse_ValidJson_ReturnsArchetype()
	{
		var archetype = ArchetypeLoader.Parse(ArchetypeJson());

		Assert.Equal("warrior", archetype.Id);
		Assert.Equal("Warrior", archetype.Name);
		Assert.Equal("A sturdy fighter.", archetype.Description);
		Assert.Equal(14, archetype.Attributes.Strength);
		Assert.Equal(10, archetype.Attributes.Agility);
		Assert.Equal(8, archetype.Attributes.Intelligence);
		Assert.Equal(14, archetype.Attributes.Vitality);
		Assert.Equal(9, archetype.Attributes.Charisma);
		Assert.Equal(12, archetype.Skills.Combat);
		Assert.Equal(2, archetype.Skills.Magic);
		Assert.Equal(3, archetype.Skills.Stealth);
		Assert.Equal(3, archetype.Skills.Lockpicking);
		Assert.Empty(archetype.Spells);
	}

	[Fact]
	public void Parse_WithSpells_ReadsSpellIds()
	{
		var archetype = ArchetypeLoader.Parse(ArchetypeJson(spells: """["spark", "mend"]"""));

		Assert.Equal(new[] { "spark", "mend" }, archetype.Spells);
	}

	[Theory]
	[InlineData("null", "spells")]
	[InlineData("""["spark", ""]""", "empty")]
	[InlineData("""["spark", "SPARK"]""", "duplicate")]
	public void Parse_InvalidSpells_ThrowsInvalidDataException(string spells, string expected)
	{
		var ex = Assert.Throws<InvalidDataException>(() =>
			ArchetypeLoader.Parse(ArchetypeJson(spells: spells)));

		Assert.Contains(expected, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
	{
		var archetype = ArchetypeLoader.Parse(
			"""
			{
			  // archetype data
			  "ID": "rogue",
			  "Name": "Rogue",
			  "Description": "Nimble.",
			  "Attributes": { "Strength": 9, "Agility": 15, "Intelligence": 11, "Vitality": 10, "Charisma": 12 },
			  "Skills": { "Combat": 7, "Magic": 3, "Stealth": 13, "Lockpicking": 13 },
			}
			""");

		Assert.Equal("rogue", archetype.Id);
		Assert.Equal("Rogue", archetype.Name);
	}

	[Theory]
	[InlineData("""{"name":"Warrior","description":"Fighter.","attributes":{},"skills":{}}""", "id")]
	[InlineData("""{"id":"warrior","description":"Fighter.","attributes":{},"skills":{}}""", "name")]
	[InlineData("""{"id":"warrior","name":"Warrior","attributes":{},"skills":{}}""", "description")]
	public void Parse_MissingRequiredField_ThrowsInvalidDataException(string json, string field)
	{
		var ex = Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse(json));

		Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_NullAttributes_ThrowsInvalidDataException()
	{
		var json = """
			{
			  "id":"warrior","name":"Warrior","description":"Fighter.",
			  "attributes":null,
			  "skills":{"combat":12,"magic":2,"stealth":3,"lockpicking":3}
			}
			""";

		var ex = Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse(json));

		Assert.Contains("attributes", ex.Message);
	}

	[Fact]
	public void Parse_NullSkills_ThrowsInvalidDataException()
	{
		var json = """
			{
			  "id":"warrior","name":"Warrior","description":"Fighter.",
			  "attributes":{"strength":14,"agility":10,"intelligence":8,"vitality":14,"charisma":9},
			  "skills":null
			}
			""";

		var ex = Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse(json));

		Assert.Contains("skills", ex.Message);
	}

	[Fact]
	public void Parse_StatOutOfRange_ThrowsInvalidDataException()
	{
		var lowJson = ArchetypeJson(attributes: """{"strength":0,"agility":10,"intelligence":8,"vitality":14,"charisma":9}""");
		var highJson = ArchetypeJson(skills: """{"combat":12,"magic":21,"stealth":3,"lockpicking":3}""");

		var lowError = Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse(lowJson));
		var highError = Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse(highJson));

		Assert.Contains("Strength", lowError.Message);
		Assert.Contains("between", lowError.Message);
		Assert.Contains("Magic", highError.Message);
		Assert.Contains("between", highError.Message);
	}

	[Fact]
	public void Parse_MissingStat_ThrowsInvalidDataException()
	{
		var json = ArchetypeJson(attributes: """{"strength":14,"agility":10,"intelligence":8,"vitality":14}""");

		var ex = Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse(json));

		Assert.Contains("Charisma", ex.Message);
	}

	[Fact]
	public void Parse_MalformedJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse("{"));
	}

	[Fact]
	public void Parse_NullJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => ArchetypeLoader.Parse("null"));
	}

	[Fact]
	public void LoadDirectory_LoadsInPathOrderAndRejectsDuplicates()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), ArchetypeJson().Replace("\"warrior\"", "\"second\""));
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), ArchetypeJson().Replace("\"warrior\"", "\"first\""));

		var archetypes = ArchetypeLoader.LoadDirectory(_tempDirectory);

		Assert.Equal(new[] { "first", "second" }, archetypes.Select(archetype => archetype.Id).ToArray());

		File.WriteAllText(Path.Combine(_tempDirectory, "c.json"), ArchetypeJson().Replace("\"warrior\"", "\"FIRST\""));

		Assert.Throws<InvalidDataException>(() => ArchetypeLoader.LoadDirectory(_tempDirectory));
	}

	[Fact]
	public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
	{
		Assert.Throws<DirectoryNotFoundException>(() =>
			ArchetypeLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
	}

	[Fact]
	public void ShippedArchetypes_LoadWithExpectedIds()
	{
		var directory = Path.Combine(AppContext.BaseDirectory, "TestData", "GameJson", "Archetypes");

		var archetypes = ArchetypeLoader.LoadDirectory(directory);

		Assert.Contains(archetypes, archetype => archetype.Id == "warrior");
		Assert.Contains(archetypes, archetype => archetype.Id == "mage");
		Assert.Contains(archetypes, archetype => archetype.Id == "rogue");
		Assert.All(archetypes, archetype => Assert.NotEmpty(archetype.Description));
	}
}
