using LlmQuest.Data;
using LlmQuest.Model;
using Microsoft.Xna.Framework;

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
        Assert.Empty(location.Hotspots);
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
    public void Parse_WithHotspots_ReadsBoundsResponsesAndFallback()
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
                  "x": 100,
                  "y": 200,
                  "width": 300,
                  "height": 250,
                  "defaultResponse": "Nothing happens.",
                  "responses": {
                    "look": "A deep stone well.",
                    "use": "You draw cold water."
                  }
                }
              ]
            }
            """);

        var hotspot = Assert.Single(location.Hotspots);
        Assert.Equal("well", hotspot.Id);
        Assert.Equal("Old Well", hotspot.Name);
        Assert.Equal(new Rectangle(100, 200, 300, 250), new Rectangle(hotspot.X, hotspot.Y, hotspot.Width, hotspot.Height));
        Assert.True(hotspot.Contains(150, 250));
        Assert.Equal("A deep stone well.", hotspot.GetResponse(Verb.Look));
        Assert.Equal("You draw cold water.", hotspot.GetResponse(Verb.Use));
        Assert.Equal("Nothing happens.", hotspot.GetResponse(Verb.Talk));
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
    public void Parse_HotspotMissingDefaultResponse_ThrowsInvalidDataException()
    {
        var json = """
        {
          "id": "a",
          "name": "A",
          "background": "a.png",
          "hotspots": [
            { "id": "well", "name": "Well", "x": 0, "y": 0, "width": 10, "height": 10 }
          ]
        }
        """;

        var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));

        Assert.Contains("defaultResponse", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_HotspotWithNonPositiveBounds_ThrowsInvalidDataException()
    {
        var json = """
        {
          "id": "a",
          "name": "A",
          "background": "a.png",
          "hotspots": [
            { "id": "well", "name": "Well", "x": 0, "y": 0, "width": 0, "height": 10, "defaultResponse": "Nothing." }
          ]
        }
        """;

        Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));
    }

    [Fact]
    public void Parse_HotspotWithDuplicateIds_ThrowsInvalidDataException()
    {
        var json = """
        {
          "id": "a",
          "name": "A",
          "background": "a.png",
          "hotspots": [
            { "id": "dup", "name": "One", "x": 0, "y": 0, "width": 10, "height": 10, "defaultResponse": "Nothing." },
            { "id": "dup", "name": "Two", "x": 20, "y": 0, "width": 10, "height": 10, "defaultResponse": "Nothing." }
          ]
        }
        """;

        var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));

        Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_HotspotWithUnknownVerbResponse_ThrowsInvalidDataException()
    {
        var json = """
        {
          "id": "a",
          "name": "A",
          "background": "a.png",
          "hotspots": [
            {
              "id": "well",
              "name": "Well",
              "x": 0,
              "y": 0,
              "width": 10,
              "height": 10,
              "defaultResponse": "Nothing.",
              "responses": { "dance": "You dance." }
            }
          ]
        }
        """;

        Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));
    }

    [Fact]
    public void Parse_HotspotWithEmptyResponse_ThrowsInvalidDataException()
    {
        var json = """
        {
          "id": "a",
          "name": "A",
          "background": "a.png",
          "hotspots": [
            {
              "id": "well",
              "name": "Well",
              "x": 0,
              "y": 0,
              "width": 10,
              "height": 10,
              "defaultResponse": "Nothing.",
              "responses": { "look": "  " }
            }
          ]
        }
        """;

        Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));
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

    [Fact]
    public void Parse_WithItemHotspot_ReadsItemIdAndItemResponses()
    {
        var location = LocationLoader.Parse(
            """
            {
              "id": "square",
              "name": "Square",
              "background": "Images/square.png",
              "hotspots": [
                {
                  "id": "cottage",
                  "name": "Cottage",
                  "x": 0,
                  "y": 0,
                  "width": 100,
                  "height": 100,
                  "defaultResponse": "Nothing.",
                  "itemId": "brass-key",
                  "itemResponses": {
                    "brass-key": "The key fits the lock."
                  }
                }
              ]
            }
            """);

        var hotspot = Assert.Single(location.Hotspots);
        Assert.Equal("brass-key", hotspot.ItemId);
        Assert.Equal("The key fits the lock.", hotspot.GetItemResponse(new Item { Id = "brass-key", Name = "Brass Key" }));
        Assert.Equal("The Rope doesn't work on the Cottage.", hotspot.GetItemResponse(new Item { Id = "rope", Name = "Rope" }));
    }

    [Fact]
    public void Parse_HotspotWithEmptyItemId_ThrowsInvalidDataException()
    {
        var json = """
        {
          "id": "a",
          "name": "A",
          "background": "a.png",
          "hotspots": [
            { "id": "well", "name": "Well", "x": 0, "y": 0, "width": 10, "height": 10, "defaultResponse": "Nothing.", "itemId": " " }
          ]
        }
        """;

        var ex = Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));

        Assert.Contains("itemId", ex.Message);
    }

    [Fact]
    public void Parse_HotspotWithEmptyItemResponse_ThrowsInvalidDataException()
    {
        var json = """
        {
          "id": "a",
          "name": "A",
          "background": "a.png",
          "hotspots": [
            {
              "id": "well",
              "name": "Well",
              "x": 0,
              "y": 0,
              "width": 10,
              "height": 10,
              "defaultResponse": "Nothing.",
              "itemResponses": { "brass-key": " " }
            }
          ]
        }
        """;

        Assert.Throws<InvalidDataException>(() => LocationLoader.Parse(json));
    }
}
