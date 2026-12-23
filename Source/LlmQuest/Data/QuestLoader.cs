using System.Text.Json;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class QuestLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static Quest Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        Quest? quest;
        try
        {
            quest = JsonSerializer.Deserialize<Quest>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid quest JSON: {ex.Message}", ex);
        }

        if (quest is null)
        {
            throw new InvalidDataException("Quest JSON is empty.");
        }

        Validate(quest);
        return quest;
    }

    public static Quest LoadFile(string path)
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
            throw new InvalidDataException($"Quest file '{path}' is invalid: {ex.Message}", ex);
        }
    }

    public static IReadOnlyList<Quest> LoadDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException("Directory must not be empty.", nameof(directory));
        }

        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Quests directory not found: '{directory}'.");
        }

        var quests = new List<Quest>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            var quest = LoadFile(path);
            if (!ids.Add(quest.Id))
            {
                throw new InvalidDataException($"Quest file '{path}' has duplicate id '{quest.Id}'.");
            }

            quests.Add(quest);
        }

        return quests;
    }

    private static void Validate(Quest quest)
    {
        var missingFields = new List<string>();
        if (string.IsNullOrWhiteSpace(quest.Id))
        {
            missingFields.Add("id");
        }

        if (string.IsNullOrWhiteSpace(quest.Name))
        {
            missingFields.Add("name");
        }

        if (string.IsNullOrWhiteSpace(quest.TargetHotspotId))
        {
            missingFields.Add("targetHotspotId");
        }

        if (string.IsNullOrWhiteSpace(quest.RequiredItemId))
        {
            missingFields.Add("requiredItemId");
        }

        if (string.IsNullOrWhiteSpace(quest.VictoryText))
        {
            missingFields.Add("victoryText");
        }

        if (missingFields.Count > 0)
        {
            throw new InvalidDataException($"Quest is missing required field(s): {string.Join(", ", missingFields)}.");
        }
    }
}
