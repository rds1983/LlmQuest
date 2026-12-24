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

		if (location.Music is not null && string.IsNullOrWhiteSpace(location.Music))
		{
			throw new InvalidDataException("Location 'music' must not be empty.");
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

		if (location.Encounters is null)
		{
			throw new InvalidDataException("Location 'encounters' must be an array.");
		}

		ValidateHotspots(location.Hotspots);
		ValidateEncounters(location.Encounters);
	}

	private static void ValidateEncounters(List<LocationEncounter> encounters)
	{
		for (var encounterIndex = 0; encounterIndex < encounters.Count; encounterIndex++)
		{
			var encounter = encounters[encounterIndex];
			if (encounter is null)
			{
				throw new InvalidDataException($"Location contains a null encounter at index {encounterIndex}.");
			}

			var context = $"Location encounter {encounterIndex}";
			if (encounter.Trigger is null)
			{
				throw new InvalidDataException($"{context} is missing required field 'trigger'.");
			}

			if (encounter.Chance < 0 || encounter.Chance > 100)
			{
				throw new InvalidDataException($"{context} 'chance' must be between 0 and 100.");
			}

			if (encounter.Monsters is null)
			{
				throw new InvalidDataException($"{context} has invalid 'monsters' (expected an array).");
			}

			if (encounter.Monsters.Count == 0)
			{
				throw new InvalidDataException($"{context} 'monsters' must contain at least one entry.");
			}

			for (var monsterIndex = 0; monsterIndex < encounter.Monsters.Count; monsterIndex++)
			{
				var entry = encounter.Monsters[monsterIndex];
				if (entry is null)
				{
					throw new InvalidDataException($"{context} contains a null monster entry at index {monsterIndex}.");
				}

				if (string.IsNullOrWhiteSpace(entry.MonsterId))
				{
					throw new InvalidDataException($"{context} monster entry {monsterIndex} is missing required field 'monsterId'.");
				}

				if (entry.Weight < 1)
				{
					throw new InvalidDataException($"{context} monster entry '{entry.MonsterId}' 'weight' must be at least 1.");
				}
			}
		}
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
			RuleValidator.ValidateRule(
				hotspot.Interactions[ruleIndex],
				$"Hotspot '{hotspot.Id}' rule {ruleIndex}");
		}
	}
}
