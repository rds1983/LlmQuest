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

        if (location.StartX.HasValue != location.StartY.HasValue)
        {
            throw new InvalidDataException("Location must specify both 'startX' and 'startY', or neither.");
        }

        if (location.StartX is < 0 || location.StartY is < 0)
        {
            throw new InvalidDataException("Location 'startX'/'startY' must be non-negative.");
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

            ValidateInteractions(hotspot);
        }
    }

    private static void ValidateInteractions(Hotspot hotspot)
    {
        if (hotspot.Interactions is null)
        {
            throw new InvalidDataException($"Hotspot '{hotspot.Id}' has invalid 'interactions' (expected an array).");
        }

        for (var ruleIndex = 0; ruleIndex < hotspot.Interactions.Count; ruleIndex++)
        {
            var rule = hotspot.Interactions[ruleIndex];
            if (rule is null)
            {
                throw new InvalidDataException($"Hotspot '{hotspot.Id}' has a null interaction rule at index {ruleIndex}.");
            }

            if (rule.Conditions is null || rule.Conditions.Count == 0)
            {
                throw new InvalidDataException($"Hotspot '{hotspot.Id}' rule {ruleIndex} must have at least one condition.");
            }

            if (rule.Effects is null || rule.Effects.Count == 0)
            {
                throw new InvalidDataException($"Hotspot '{hotspot.Id}' rule {ruleIndex} must have at least one effect.");
            }

            foreach (var condition in rule.Conditions)
            {
                ValidateCondition(hotspot.Id, ruleIndex, condition);
            }

            foreach (var effect in rule.Effects)
            {
                ValidateEffect(hotspot.Id, ruleIndex, effect);
            }
        }
    }

    private static void ValidateCondition(string hotspotId, int ruleIndex, RuleCondition? condition)
    {
        if (condition is null)
        {
            throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} contains a null condition.");
        }

        switch (condition.Type)
        {
            case ConditionKind.Verb:
                if (condition.Verb is null)
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a 'verb' condition without a verb.");
                }
                break;

            case ConditionKind.SelectedItem:
            case ConditionKind.HasItem:
                if (string.IsNullOrWhiteSpace(condition.ItemId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a '{condition.Type.Value.ToString().ToLowerInvariant()}' condition without itemId.");
                }
                break;

            case ConditionKind.Flag:
                if (string.IsNullOrWhiteSpace(condition.FlagId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a 'flag' condition without flagId.");
                }
                break;

            case null:
                throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a condition without a type.");

            default:
                throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has unknown condition type '{condition.Type}'.");
        }
    }

    private static void ValidateEffect(string hotspotId, int ruleIndex, RuleEffect? effect)
    {
        if (effect is null)
        {
            throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} contains a null effect.");
        }

        switch (effect.Type)
        {
            case EffectKind.Say:
                if (string.IsNullOrWhiteSpace(effect.Text))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a 'say' effect without text.");
                }
                break;

            case EffectKind.GiveItem:
            case EffectKind.TakeItem:
                if (string.IsNullOrWhiteSpace(effect.ItemId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a '{effect.Type.Value.ToString().ToLowerInvariant()}' effect without itemId.");
                }
                break;

            case EffectKind.SetFlag:
            case EffectKind.ClearFlag:
                if (string.IsNullOrWhiteSpace(effect.FlagId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a '{effect.Type.Value.ToString().ToLowerInvariant()}' effect without flagId.");
                }
                break;

            case EffectKind.CompleteQuest:
                if (string.IsNullOrWhiteSpace(effect.QuestId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a 'completeQuest' effect without questId.");
                }
                break;

            case EffectKind.GoToLocation:
                if (string.IsNullOrWhiteSpace(effect.LocationId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a 'goToLocation' effect without locationId.");
                }
                break;

            case EffectKind.PlaySound:
                if (string.IsNullOrWhiteSpace(effect.SoundId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has a 'playSound' effect without soundId.");
                }
                break;

            case null:
                throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has an effect without a type.");

            default:
                throw new InvalidDataException($"Hotspot '{hotspotId}' rule {ruleIndex} has unknown effect type '{effect.Type}'.");
        }
    }
}
