using LlmQuest.Data;

namespace LlmQuest.Tests.Data;

public class MonsterLoaderTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestMonsterTests-{Guid.NewGuid():N}");

	public MonsterLoaderTests()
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

	private const string ValidMonsterJson =
		"""{"id":"golem","name":"Golem","description":"A stone guardian.","maxHealth":26,"attack":8,"defense":2,"speed":6,"rewardXp":30,"rewardCoins":12}""";

	[Fact]
	public void Parse_ValidJson_ReturnsMonster()
	{
		var monster = MonsterLoader.Parse(ValidMonsterJson);

		Assert.Equal("golem", monster.Id);
		Assert.Equal("Golem", monster.Name);
		Assert.Equal("A stone guardian.", monster.Description);
		Assert.Equal(26, monster.MaxHealth);
		Assert.Equal(8, monster.Attack);
		Assert.Equal(2, monster.Defense);
		Assert.Equal(6, monster.Speed);
		Assert.Equal(30, monster.RewardXp);
		Assert.Equal(12, monster.RewardCoins);
		Assert.Null(monster.VictoryFlag);
	}

	[Fact]
	public void Parse_VictoryFlag_ParsesAndRejectsEmpty()
	{
		var monster = MonsterLoader.Parse(
			"""{"id":"golem","name":"Golem","description":"Stone.","maxHealth":10,"attack":2,"defense":0,"speed":1,"rewardXp":0,"rewardCoins":0,"victoryFlag":"golem-down"}""");
		Assert.Equal("golem-down", monster.VictoryFlag);

		var ex = Assert.Throws<InvalidDataException>(() => MonsterLoader.Parse(
			"""{"id":"golem","name":"Golem","description":"Stone.","maxHealth":10,"attack":2,"defense":0,"speed":1,"rewardXp":0,"rewardCoins":0,"victoryFlag":"   "}"""));
		Assert.Contains("victoryFlag", ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
	{
		var monster = MonsterLoader.Parse(
			"""
			{
			  // monster data
			  "ID": "wolf",
			  "Name": "Wolf",
			  "Description": "Hungry.",
			  "MaxHealth": 20,
			  "Attack": 6,
			  "Defense": 1,
			  "Speed": 8,
			  "RewardXp": 15,
			  "RewardCoins": 4,
			}
			""");

		Assert.Equal("wolf", monster.Id);
		Assert.Equal("Wolf", monster.Name);
	}

	[Theory]
	[InlineData("""{"name":"Golem","description":"Stone.","maxHealth":10,"attack":2,"defense":0,"speed":1,"rewardXp":0,"rewardCoins":0}""", "id")]
	[InlineData("""{"id":"g","description":"Stone.","maxHealth":10,"attack":2,"defense":0,"speed":1,"rewardXp":0,"rewardCoins":0}""", "name")]
	[InlineData("""{"id":"g","name":"Golem","maxHealth":10,"attack":2,"defense":0,"speed":1,"rewardXp":0,"rewardCoins":0}""", "description")]
	public void Parse_MissingRequiredField_ThrowsInvalidDataException(string json, string field)
	{
		var ex = Assert.Throws<InvalidDataException>(() => MonsterLoader.Parse(json));

		Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData("maxHealth", 0, "maxHealth")]
	[InlineData("attack", 0, "attack")]
	[InlineData("defense", -1, "defense")]
	[InlineData("speed", 0, "speed")]
	[InlineData("rewardXp", -1, "rewardXp")]
	[InlineData("rewardCoins", -1, "rewardCoins")]
	public void Parse_StatOutOfRange_ThrowsInvalidDataException(string field, int value, string expected)
	{
		var json = field switch
		{
			"maxHealth" => ValidMonsterJson.Replace("\"maxHealth\":26", $"\"maxHealth\":{value}"),
			"attack" => ValidMonsterJson.Replace("\"attack\":8", $"\"attack\":{value}"),
			"defense" => ValidMonsterJson.Replace("\"defense\":2", $"\"defense\":{value}"),
			"speed" => ValidMonsterJson.Replace("\"speed\":6", $"\"speed\":{value}"),
			"rewardXp" => ValidMonsterJson.Replace("\"rewardXp\":30", $"\"rewardXp\":{value}"),
			"rewardCoins" => ValidMonsterJson.Replace("\"rewardCoins\":12", $"\"rewardCoins\":{value}"),
			_ => throw new ArgumentOutOfRangeException(nameof(field)),
		};

		var ex = Assert.Throws<InvalidDataException>(() => MonsterLoader.Parse(json));

		Assert.Contains(expected, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_MalformedJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => MonsterLoader.Parse("{"));
	}

	[Fact]
	public void Parse_NullJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => MonsterLoader.Parse("null"));
	}

	[Fact]
	public void LoadDirectory_LoadsInPathOrderAndRejectsDuplicates()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), ValidMonsterJson.Replace("\"golem\"", "\"second\""));
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), ValidMonsterJson.Replace("\"golem\"", "\"first\""));

		var monsters = MonsterLoader.LoadDirectory(_tempDirectory);

		Assert.Equal(new[] { "first", "second" }, monsters.Select(monster => monster.Id).ToArray());

		File.WriteAllText(Path.Combine(_tempDirectory, "c.json"), ValidMonsterJson.Replace("\"golem\"", "\"FIRST\""));

		Assert.Throws<InvalidDataException>(() => MonsterLoader.LoadDirectory(_tempDirectory));
	}

	[Fact]
	public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
	{
		Assert.Throws<DirectoryNotFoundException>(() =>
			MonsterLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
	}

	[Fact]
	public void ShippedMonsters_LoadWithExpectedData()
	{
		var directory = Path.Combine(AppContext.BaseDirectory, "TestData", "GameJson", "Monsters");

		var monsters = MonsterLoader.LoadDirectory(directory);

		Assert.Contains(monsters, monster => monster.Id == "moss-golem");
		Assert.Contains(monsters, monster => monster.Id == "cave-rat");
		Assert.Contains(monsters, monster => monster.Id == "forest-wolf");
		Assert.Equal("moss-golem-defeated", monsters.Single(monster => monster.Id == "moss-golem").VictoryFlag);
		Assert.All(monsters, monster => Assert.True(monster.MaxHealth > 0 && monster.Attack > 0 && monster.Speed > 0));
	}
}
