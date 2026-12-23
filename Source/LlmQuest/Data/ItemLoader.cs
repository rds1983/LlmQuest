using System.Text.Json;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class ItemLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static Item Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        Item? item;
        try
        {
            item = JsonSerializer.Deserialize<Item>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid item JSON: {ex.Message}", ex);
        }

        if (item is null)
        {
            throw new InvalidDataException("Item JSON is empty.");
        }

        Validate(item);
        return item;
    }

    public static Item LoadFile(string path)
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
            throw new InvalidDataException($"Item file '{path}' is invalid: {ex.Message}", ex);
        }
    }

    public static IReadOnlyList<Item> LoadDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException("Directory must not be empty.", nameof(directory));
        }

        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Items directory not found: '{directory}'.");
        }

        var items = new List<Item>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            var item = LoadFile(path);
            if (!ids.Add(item.Id))
            {
                throw new InvalidDataException($"Item file '{path}' has duplicate id '{item.Id}'.");
            }

            items.Add(item);
        }

        return items;
    }

    private static void Validate(Item item)
    {
        var missingFields = new List<string>();
        if (string.IsNullOrWhiteSpace(item.Id))
        {
            missingFields.Add("id");
        }

        if (string.IsNullOrWhiteSpace(item.Name))
        {
            missingFields.Add("name");
        }

        if (missingFields.Count > 0)
        {
            throw new InvalidDataException($"Item is missing required field(s): {string.Join(", ", missingFields)}.");
        }
    }
}
