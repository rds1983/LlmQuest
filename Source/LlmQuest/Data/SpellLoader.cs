using System.Text.Json;
using System.Text.Json.Serialization;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class SpellLoader
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
	};

	public static Spell Parse(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		Spell? spell;
		try
		{
			spell = JsonSerializer.Deserialize<Spell>(json, JsonOptions);
		}
		catch (JsonException ex)
		{
			throw new InvalidDataException($"Invalid spell JSON: {ex.Message}", ex);
		}

		if (spell is null)
		{
			throw new InvalidDataException("Spell JSON is empty.");
		}

		Validate(spell);
		return spell;
	}

	public static Spell LoadFile(string path)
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
			throw new InvalidDataException($"Spell file '{path}' is invalid: {ex.Message}", ex);
		}
	}

	public static IReadOnlyList<Spell> LoadDirectory(string directory)
	{
		if (string.IsNullOrWhiteSpace(directory))
		{
			throw new ArgumentException("Directory must not be empty.", nameof(directory));
		}

		if (!Directory.Exists(directory))
		{
			throw new DirectoryNotFoundException($"Spells directory not found: '{directory}'.");
		}

		var spells = new List<Spell>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
		{
			var spell = LoadFile(path);
			if (!ids.Add(spell.Id))
			{
				throw new InvalidDataException($"Spell file '{path}' has duplicate id '{spell.Id}'.");
			}

			spells.Add(spell);
		}

		return spells;
	}

	private static void Validate(Spell spell)
	{
		var missingFields = new List<string>();
		if (string.IsNullOrWhiteSpace(spell.Id))
		{
			missingFields.Add("id");
		}

		if (string.IsNullOrWhiteSpace(spell.Name))
		{
			missingFields.Add("name");
		}

		if (string.IsNullOrWhiteSpace(spell.Description))
		{
			missingFields.Add("description");
		}

		if (missingFields.Count > 0)
		{
			throw new InvalidDataException($"Spell is missing required field(s): {string.Join(", ", missingFields)}.");
		}

		if (spell.ManaCost < 1)
		{
			throw new InvalidDataException($"Spell '{spell.Id}' manaCost must be at least 1.");
		}

		if (spell.CombatEffect is not null && spell.CombatPower < 1)
		{
			throw new InvalidDataException($"Spell '{spell.Id}' combatPower must be at least 1 when combatEffect is set.");
		}

		if (spell.CombatEffect is null && spell.CombatPower != 0)
		{
			throw new InvalidDataException($"Spell '{spell.Id}' combatPower requires a combatEffect.");
		}

		if (spell.ExplorationEffects is null)
		{
			throw new InvalidDataException($"Spell '{spell.Id}' has invalid 'explorationEffects' (expected an array).");
		}

		if (spell.CombatEffect is null && spell.ExplorationEffects.Count == 0)
		{
			throw new InvalidDataException($"Spell '{spell.Id}' must define a combatEffect or at least one exploration effect.");
		}

		for (var i = 0; i < spell.ExplorationEffects.Count; i++)
		{
			RuleValidator.ValidateEffect(
				spell.ExplorationEffects[i],
				$"Spell '{spell.Id}' exploration effect {i}",
				allowStartDialogue: false,
				allowStartCombat: false);
		}
	}
}
