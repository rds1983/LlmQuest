using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class QuestLoaderTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestQuestTests-{Guid.NewGuid():N}");

	public QuestLoaderTests()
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

	[Fact]
	public void Parse_ValidJson_ReturnsQuest()
	{
		var quest = QuestLoader.Parse(
			"""{"id":"village-key","name":"The Cottage Key","description":"Open the cottage.","victoryText":"The door swings open!"}""");

		Assert.Equal("village-key", quest.Id);
		Assert.Equal("The Cottage Key", quest.Name);
		Assert.Equal("Open the cottage.", quest.Description);
		Assert.Equal("The door swings open!", quest.VictoryText);
	}

	[Fact]
	public void Parse_OptionalDescriptionMayBeOmitted()
	{
		var quest = QuestLoader.Parse("""{"id":"q","name":"Quest","victoryText":"Done."}""");

		Assert.Equal(string.Empty, quest.Description);
	}

	[Fact]
	public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
	{
		var quest = QuestLoader.Parse(
			"""
			{
			  // quest data
			  "ID": "q",
			  "Name": "Quest",
			  "VictoryText": "Done.",
			}
			""");

		Assert.Equal("q", quest.Id);
		Assert.Equal("Quest", quest.Name);
	}

	[Theory]
	[InlineData("""{"name":"Q","victoryText":"v"}""", "id")]
	[InlineData("""{"id":"q","victoryText":"v"}""", "name")]
	[InlineData("""{"id":"q","name":"Q"}""", "victoryText")]
	public void Parse_MissingRequiredField_ThrowsInvalidDataException(string json, string field)
	{
		var ex = Assert.Throws<InvalidDataException>(() => QuestLoader.Parse(json));

		Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_MalformedJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => QuestLoader.Parse("{"));
	}

	[Fact]
	public void Parse_NullJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => QuestLoader.Parse("null"));
	}

	[Fact]
	public void LoadFile_ReadsQuestFromDisk()
	{
		var path = Path.Combine(_tempDirectory, "q.json");
		File.WriteAllText(path, """{"id":"q","name":"Q","victoryText":"v"}""");

		var quest = QuestLoader.LoadFile(path);

		Assert.Equal("q", quest.Id);
	}

	[Fact]
	public void LoadFile_InvalidFile_IncludesPathInMessage()
	{
		var path = Path.Combine(_tempDirectory, "broken.json");
		File.WriteAllText(path, "{}");

		var ex = Assert.Throws<InvalidDataException>(() => QuestLoader.LoadFile(path));

		Assert.Contains(path, ex.Message);
	}

	[Fact]
	public void LoadDirectory_LoadsJsonFilesInPathOrder_AndIgnoresOtherFiles()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "notes.txt"), "ignore me");
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"second","name":"Second","victoryText":"v"}""");
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"first","name":"First","victoryText":"v"}""");

		var quests = QuestLoader.LoadDirectory(_tempDirectory);

		Assert.Equal(new[] { "first", "second" }, quests.Select(quest => quest.Id).ToArray());
	}

	[Fact]
	public void LoadDirectory_DuplicateIds_ThrowsInvalidDataException()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"dup","name":"One","victoryText":"v"}""");
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"dup","name":"Two","victoryText":"v"}""");

		var ex = Assert.Throws<InvalidDataException>(() => QuestLoader.LoadDirectory(_tempDirectory));

		Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_WithoutObjectives_LeavesObjectivesEmpty()
	{
		var quest = QuestLoader.Parse("""{"id":"q","name":"Quest","victoryText":"Done."}""");

		Assert.Empty(quest.Objectives);
	}

	[Fact]
	public void Parse_Objectives_ReadsObjectiveTextAndConditions()
	{
		var quest = QuestLoader.Parse(
			"""
			{"id":"q","name":"Quest","victoryText":"Done.","objectives":[
			  {"id":"find-key","text":"Find the key.","conditions":[{"type":"hasItem","itemId":"brass-key"}]},
			  {"id":"unlock","text":"Unlock the door.","conditions":[{"type":"flag","flagId":"unlocked","value":true}]}
			]}
			""");

		Assert.Equal(2, quest.Objectives.Count);
		var findKey = quest.Objectives[0];
		Assert.Equal("find-key", findKey.Id);
		Assert.Equal("Find the key.", findKey.Text);
		var itemCondition = Assert.Single(findKey.Conditions);
		Assert.Equal(ConditionKind.HasItem, itemCondition.Type);
		Assert.Equal("brass-key", itemCondition.ItemId);

		var unlock = quest.Objectives[1];
		Assert.Equal("unlock", unlock.Id);
		Assert.Equal("Unlock the door.", unlock.Text);
		var flagCondition = Assert.Single(unlock.Conditions);
		Assert.Equal(ConditionKind.Flag, flagCondition.Type);
		Assert.Equal("unlocked", flagCondition.FlagId);
		Assert.True(flagCondition.Value);
	}

	[Fact]
	public void Parse_NullObjectives_ThrowsInvalidDataException()
	{
		var ex = Assert.Throws<InvalidDataException>(() =>
			QuestLoader.Parse("""{"id":"q","name":"Quest","victoryText":"v","objectives":null}"""));

		Assert.Contains("objectives", ex.Message);
	}

	[Fact]
	public void Parse_DuplicateObjectiveIds_ThrowsInvalidDataException()
	{
		var ex = Assert.Throws<InvalidDataException>(() => QuestLoader.Parse(
			"""
			{"id":"q","name":"Quest","victoryText":"v","objectives":[
			  {"id":"same","text":"One.","conditions":[{"type":"flag","flagId":"a"}]},
			  {"id":"SAME","text":"Two.","conditions":[{"type":"flag","flagId":"b"}]}
			]}
			"""));

		Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData("""{"text":"Text.","conditions":[{"type":"flag","flagId":"a"}]}""", "id")]
	[InlineData("""{"id":"o","conditions":[{"type":"flag","flagId":"a"}]}""", "text")]
	[InlineData("""{"id":"o","text":"Text.","conditions":[]}""", "condition")]
	public void Parse_ObjectiveMissingRequiredField_ThrowsInvalidDataException(string objectiveJson, string expected)
	{
		var json = $$"""{"id":"q","name":"Quest","victoryText":"v","objectives":[{{objectiveJson}}]}""";

		var ex = Assert.Throws<InvalidDataException>(() => QuestLoader.Parse(json));

		Assert.Contains(expected, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_ObjectiveUnsupportedCondition_ThrowsInvalidDataException()
	{
		var json = """
			{"id":"q","name":"Quest","victoryText":"v","objectives":[
			  {"id":"o","text":"Look.","conditions":[{"type":"verb","verb":"look"}]}
			]}
			""";

		var ex = Assert.Throws<InvalidDataException>(() => QuestLoader.Parse(json));

		Assert.Contains("hasItem", ex.Message);
	}

	[Fact]
	public void Parse_ObjectiveConditionMissingRequiredField_ThrowsInvalidDataException()
	{
		var json = """
			{"id":"q","name":"Quest","victoryText":"v","objectives":[
			  {"id":"o","text":"Key.","conditions":[{"type":"hasItem"}]}
			]}
			""";

		Assert.Throws<InvalidDataException>(() => QuestLoader.Parse(json));
	}

	[Fact]
	public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
	{
		Assert.Throws<DirectoryNotFoundException>(() =>
			QuestLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
	}
}
