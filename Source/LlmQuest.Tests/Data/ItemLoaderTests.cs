using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class ItemLoaderTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestItemTests-{Guid.NewGuid():N}");

    public ItemLoaderTests()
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
    public void Parse_ValidJson_ReturnsItem()
    {
        var item = ItemLoader.Parse(
            """{"id":"brass-key","name":"Brass Key","description":"A small key.","icon":"Images/Items/brass-key.png"}""");

        Assert.Equal("brass-key", item.Id);
        Assert.Equal("Brass Key", item.Name);
        Assert.Equal("A small key.", item.Description);
        Assert.Equal("Images/Items/brass-key.png", item.Icon);
    }

    [Fact]
    public void Parse_OptionalFieldsMayBeOmitted()
    {
        var item = ItemLoader.Parse("""{"id":"rope","name":"Rope"}""");

        Assert.Equal("rope", item.Id);
        Assert.Equal(string.Empty, item.Description);
        Assert.Equal(string.Empty, item.Icon);
    }

    [Fact]
    public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
    {
        var item = ItemLoader.Parse(
            """
            {
              // item data
              "ID": "rope",
              "Name": "Rope",
            }
            """);

        Assert.Equal("rope", item.Id);
        Assert.Equal("Rope", item.Name);
    }

    [Theory]
    [InlineData("""{"name":"Rope"}""", "id")]
    [InlineData("""{"id":"rope"}""", "name")]
    public void Parse_MissingRequiredField_ThrowsInvalidDataException(string json, string field)
    {
        var ex = Assert.Throws<InvalidDataException>(() => ItemLoader.Parse(json));

        Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_MalformedJson_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => ItemLoader.Parse("{"));
    }

    [Fact]
    public void Parse_NullJson_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => ItemLoader.Parse("null"));
    }

    [Fact]
    public void LoadFile_ReadsItemFromDisk()
    {
        var path = Path.Combine(_tempDirectory, "rope.json");
        File.WriteAllText(path, """{"id":"rope","name":"Rope"}""");

        var item = ItemLoader.LoadFile(path);

        Assert.Equal("rope", item.Id);
        Assert.Equal("Rope", item.Name);
    }

    [Fact]
    public void LoadFile_InvalidFile_IncludesPathInMessage()
    {
        var path = Path.Combine(_tempDirectory, "broken.json");
        File.WriteAllText(path, "{}");

        var ex = Assert.Throws<InvalidDataException>(() => ItemLoader.LoadFile(path));

        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void LoadDirectory_LoadsJsonFilesInPathOrder_AndIgnoresOtherFiles()
    {
        File.WriteAllText(Path.Combine(_tempDirectory, "notes.txt"), "ignore me");
        File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"second","name":"Second"}""");
        File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"first","name":"First"}""");

        var items = ItemLoader.LoadDirectory(_tempDirectory);

        Assert.Equal(new[] { "first", "second" }, items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void LoadDirectory_DuplicateIds_ThrowsInvalidDataException()
    {
        File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"dup","name":"One"}""");
        File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"dup","name":"Two"}""");

        var ex = Assert.Throws<InvalidDataException>(() => ItemLoader.LoadDirectory(_tempDirectory));

        Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            ItemLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
    }
}
