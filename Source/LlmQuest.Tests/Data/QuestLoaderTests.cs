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
            """{"id":"village-key","name":"The Cottage Key","description":"Open the cottage.","targetHotspotId":"cottage","requiredItemId":"brass-key","victoryText":"The door swings open!"}""");

        Assert.Equal("village-key", quest.Id);
        Assert.Equal("The Cottage Key", quest.Name);
        Assert.Equal("Open the cottage.", quest.Description);
        Assert.Equal("cottage", quest.TargetHotspotId);
        Assert.Equal("brass-key", quest.RequiredItemId);
        Assert.Equal("The door swings open!", quest.VictoryText);
    }

    [Fact]
    public void Parse_OptionalDescriptionMayBeOmitted()
    {
        var quest = QuestLoader.Parse(
            """{"id":"q","name":"Quest","targetHotspotId":"well","requiredItemId":"brass-key","victoryText":"Done."}""");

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
              "TargetHotspotId": "cottage",
              "RequiredItemId": "brass-key",
              "VictoryText": "Done.",
            }
            """);

        Assert.Equal("q", quest.Id);
        Assert.Equal("Quest", quest.Name);
    }

    [Theory]
    [InlineData("""{"name":"Q","targetHotspotId":"h","requiredItemId":"i","victoryText":"v"}""", "id")]
    [InlineData("""{"id":"q","targetHotspotId":"h","requiredItemId":"i","victoryText":"v"}""", "name")]
    [InlineData("""{"id":"q","name":"Q","requiredItemId":"i","victoryText":"v"}""", "targetHotspotId")]
    [InlineData("""{"id":"q","name":"Q","targetHotspotId":"h","victoryText":"v"}""", "requiredItemId")]
    [InlineData("""{"id":"q","name":"Q","targetHotspotId":"h","requiredItemId":"i"}""", "victoryText")]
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
        File.WriteAllText(path, """{"id":"q","name":"Q","targetHotspotId":"h","requiredItemId":"i","victoryText":"v"}""");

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
        File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"second","name":"Second","targetHotspotId":"h","requiredItemId":"i","victoryText":"v"}""");
        File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"first","name":"First","targetHotspotId":"h","requiredItemId":"i","victoryText":"v"}""");

        var quests = QuestLoader.LoadDirectory(_tempDirectory);

        Assert.Equal(new[] { "first", "second" }, quests.Select(quest => quest.Id).ToArray());
    }

    [Fact]
    public void LoadDirectory_DuplicateIds_ThrowsInvalidDataException()
    {
        File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"dup","name":"One","targetHotspotId":"h","requiredItemId":"i","victoryText":"v"}""");
        File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"dup","name":"Two","targetHotspotId":"h","requiredItemId":"i","victoryText":"v"}""");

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
