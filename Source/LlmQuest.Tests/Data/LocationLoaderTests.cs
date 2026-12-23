using LlmQuest.Data;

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

    [Fact]
    public void Parse_ValidJson_ReturnsLocation()
    {
        var location = LocationLoader.Parse(
            """{"id":"village-square","name":"Village Square","background":"Images/village-square.png"}""");

        Assert.Equal("village-square", location.Id);
        Assert.Equal("Village Square", location.Name);
        Assert.Equal("Images/village-square.png", location.Background);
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
