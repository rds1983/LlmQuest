using LlmQuest.Data;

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
    public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            QuestLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
    }
}
