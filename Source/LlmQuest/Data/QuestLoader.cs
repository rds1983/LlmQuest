using System.Text.Json;
using System.Text.Json.Serialization;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class QuestLoader
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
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

		if (string.IsNullOrWhiteSpace(quest.VictoryText))
		{
			missingFields.Add("victoryText");
		}

		if (missingFields.Count > 0)
		{
			throw new InvalidDataException($"Quest is missing required field(s): {string.Join(", ", missingFields)}.");
		}

		if (quest.Objectives is null)
		{
			throw new InvalidDataException($"Quest '{quest.Id}' has invalid 'objectives' (expected an array).");
		}

		var objectiveIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (var index = 0; index < quest.Objectives.Count; index++)
		{
			var objective = quest.Objectives[index];
			if (objective is null)
			{
				throw new InvalidDataException($"Quest '{quest.Id}' contains a null objective at index {index}.");
			}

			var objectiveMissingFields = new List<string>();
			if (string.IsNullOrWhiteSpace(objective.Id))
			{
				objectiveMissingFields.Add("id");
			}

			if (string.IsNullOrWhiteSpace(objective.Text))
			{
				objectiveMissingFields.Add("text");
			}

			if (objectiveMissingFields.Count > 0)
			{
				throw new InvalidDataException(
					$"Quest '{quest.Id}' objective {index} is missing required field(s): {string.Join(", ", objectiveMissingFields)}.");
			}

			if (!objectiveIds.Add(objective.Id))
			{
				throw new InvalidDataException($"Quest '{quest.Id}' has duplicate objective id '{objective.Id}'.");
			}

			if (objective.Conditions is null || objective.Conditions.Count == 0)
			{
				throw new InvalidDataException(
					$"Quest '{quest.Id}' objective '{objective.Id}' must have at least one condition.");
			}

			foreach (var condition in objective.Conditions)
			{
				RuleValidator.ValidateCondition(condition, $"Quest '{quest.Id}' objective '{objective.Id}'");
				if (condition is null || condition.Type is not (ConditionKind.HasItem or ConditionKind.Flag))
				{
					throw new InvalidDataException(
						$"Quest '{quest.Id}' objective '{objective.Id}' only supports 'hasItem' and 'flag' conditions.");
				}
			}
		}
	}
}
