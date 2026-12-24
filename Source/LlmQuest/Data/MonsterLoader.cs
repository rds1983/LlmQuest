using System.Text.Json;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class MonsterLoader
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
	};

	public static Monster Parse(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		Monster? monster;
		try
		{
			monster = JsonSerializer.Deserialize<Monster>(json, JsonOptions);
		}
		catch (JsonException ex)
		{
			throw new InvalidDataException($"Invalid monster JSON: {ex.Message}", ex);
		}

		if (monster is null)
		{
			throw new InvalidDataException("Monster JSON is empty.");
		}

		Validate(monster);
		return monster;
	}

	public static Monster LoadFile(string path)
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
			throw new InvalidDataException($"Monster file '{path}' is invalid: {ex.Message}", ex);
		}
	}

	public static IReadOnlyList<Monster> LoadDirectory(string directory)
	{
		if (string.IsNullOrWhiteSpace(directory))
		{
			throw new ArgumentException("Directory must not be empty.", nameof(directory));
		}

		if (!Directory.Exists(directory))
		{
			throw new DirectoryNotFoundException($"Monsters directory not found: '{directory}'.");
		}

		var monsters = new List<Monster>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
		{
			var monster = LoadFile(path);
			if (!ids.Add(monster.Id))
			{
				throw new InvalidDataException($"Monster file '{path}' has duplicate id '{monster.Id}'.");
			}

			monsters.Add(monster);
		}

		return monsters;
	}

	private static void Validate(Monster monster)
	{
		var missingFields = new List<string>();
		if (string.IsNullOrWhiteSpace(monster.Id))
		{
			missingFields.Add("id");
		}

		if (string.IsNullOrWhiteSpace(monster.Name))
		{
			missingFields.Add("name");
		}

		if (string.IsNullOrWhiteSpace(monster.Description))
		{
			missingFields.Add("description");
		}

		if (missingFields.Count > 0)
		{
			throw new InvalidDataException($"Monster is missing required field(s): {string.Join(", ", missingFields)}.");
		}

		if (monster.MaxHealth < 1)
		{
			throw new InvalidDataException($"Monster '{monster.Id}' maxHealth must be at least 1.");
		}

		if (monster.Attack < 1)
		{
			throw new InvalidDataException($"Monster '{monster.Id}' attack must be at least 1.");
		}

		if (monster.Defense < 0)
		{
			throw new InvalidDataException($"Monster '{monster.Id}' defense must be non-negative.");
		}

		if (monster.Speed < 1)
		{
			throw new InvalidDataException($"Monster '{monster.Id}' speed must be at least 1.");
		}

		if (monster.RewardXp < 0)
		{
			throw new InvalidDataException($"Monster '{monster.Id}' rewardXp must be non-negative.");
		}

		if (monster.RewardCoins < 0)
		{
			throw new InvalidDataException($"Monster '{monster.Id}' rewardCoins must be non-negative.");
		}

		if (monster.VictoryFlag is not null && string.IsNullOrWhiteSpace(monster.VictoryFlag))
		{
			throw new InvalidDataException($"Monster '{monster.Id}' victoryFlag must not be empty.");
		}
	}
}
