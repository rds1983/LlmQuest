using System.Text.Json;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class LocationLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static Location Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        Location? location;
        try
        {
            location = JsonSerializer.Deserialize<Location>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid location JSON: {ex.Message}", ex);
        }

        if (location is null)
        {
            throw new InvalidDataException("Location JSON is empty.");
        }

        Validate(location);
        return location;
    }

    public static Location LoadFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path must not be empty.", nameof(path));
        }

        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (InvalidDataException ex)
        {
            throw new InvalidDataException($"Location file '{path}' is invalid: {ex.Message}", ex);
        }
    }

    public static IReadOnlyList<Location> LoadDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException("Directory must not be empty.", nameof(directory));
        }

        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Locations directory not found: '{directory}'.");
        }

        var locations = new List<Location>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            var location = LoadFile(path);
            if (!ids.Add(location.Id))
            {
                throw new InvalidDataException($"Location file '{path}' has duplicate id '{location.Id}'.");
            }

            locations.Add(location);
        }

        return locations;
    }

    private static void Validate(Location location)
    {
        var missingFields = new List<string>();
        if (string.IsNullOrWhiteSpace(location.Id))
        {
            missingFields.Add("id");
        }

        if (string.IsNullOrWhiteSpace(location.Name))
        {
            missingFields.Add("name");
        }

        if (string.IsNullOrWhiteSpace(location.Background))
        {
            missingFields.Add("background");
        }

        if (missingFields.Count > 0)
        {
            throw new InvalidDataException($"Location is missing required field(s): {string.Join(", ", missingFields)}.");
        }
    }
}
