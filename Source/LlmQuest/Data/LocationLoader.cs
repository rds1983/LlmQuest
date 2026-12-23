using System.Text.Json;
using System.Text.Json.Serialization;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class LocationLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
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

        if (location.Hotspots is null)
        {
            throw new InvalidDataException("Location 'hotspots' must be an array.");
        }

        ValidateHotspots(location.Hotspots);
    }

    private static void ValidateHotspots(List<Hotspot> hotspots)
    {
        var hotspotIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var hotspot in hotspots)
        {
            if (hotspot is null)
            {
                throw new InvalidDataException("Location contains a null hotspot.");
            }

            var missingFields = new List<string>();
            if (string.IsNullOrWhiteSpace(hotspot.Id))
            {
                missingFields.Add("id");
            }

            if (string.IsNullOrWhiteSpace(hotspot.Name))
            {
                missingFields.Add("name");
            }

            if (string.IsNullOrWhiteSpace(hotspot.DefaultResponse))
            {
                missingFields.Add("defaultResponse");
            }

            if (missingFields.Count > 0)
            {
                var label = string.IsNullOrWhiteSpace(hotspot.Id) ? "a hotspot" : $"hotspot '{hotspot.Id}'";
                throw new InvalidDataException($"Hotspot definition is missing required field(s): {string.Join(", ", missingFields)} ({label}).");
            }

            if (!hotspotIds.Add(hotspot.Id))
            {
                throw new InvalidDataException($"Location has duplicate hotspot id '{hotspot.Id}'.");
            }

            if (hotspot.X < 0 || hotspot.Y < 0 || hotspot.Width <= 0 || hotspot.Height <= 0)
            {
                throw new InvalidDataException($"Hotspot '{hotspot.Id}' must have x,y >= 0 and width,height > 0.");
            }

            if (hotspot.Responses is null)
            {
                throw new InvalidDataException($"Hotspot '{hotspot.Id}' has invalid 'responses' (expected an object).");
            }

            foreach (var pair in hotspot.Responses)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    throw new InvalidDataException($"Hotspot '{hotspot.Id}' has an empty response for verb '{pair.Key.ToString().ToLowerInvariant()}'.");
                }
            }

            if (hotspot.ItemId is not null && string.IsNullOrWhiteSpace(hotspot.ItemId))
            {
                throw new InvalidDataException($"Hotspot '{hotspot.Id}' has an empty 'itemId'.");
            }

            if (hotspot.ItemResponses is null)
            {
                throw new InvalidDataException($"Hotspot '{hotspot.Id}' has invalid 'itemResponses' (expected an object).");
            }

            foreach (var pair in hotspot.ItemResponses)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || string.IsNullOrWhiteSpace(pair.Value))
                {
                    throw new InvalidDataException($"Hotspot '{hotspot.Id}' has an empty item response entry.");
                }
            }
        }
    }
}
