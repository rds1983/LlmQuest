using System.Text.Json;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class ArchetypeLoader
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
	};

	public static Archetype Parse(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		Archetype? archetype;
		try
		{
			archetype = JsonSerializer.Deserialize<Archetype>(json, JsonOptions);
		}
		catch (JsonException ex)
		{
			throw new InvalidDataException($"Invalid archetype JSON: {ex.Message}", ex);
		}

		if (archetype is null)
		{
			throw new InvalidDataException("Archetype JSON is empty.");
		}

		Validate(archetype);
		return archetype;
	}

	public static Archetype LoadFile(string path)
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
			throw new InvalidDataException($"Archetype file '{path}' is invalid: {ex.Message}", ex);
		}
	}

	public static IReadOnlyList<Archetype> LoadDirectory(string directory)
	{
		if (string.IsNullOrWhiteSpace(directory))
		{
			throw new ArgumentException("Directory must not be empty.", nameof(directory));
		}

		if (!Directory.Exists(directory))
		{
			throw new DirectoryNotFoundException($"Archetypes directory not found: '{directory}'.");
		}

		var archetypes = new List<Archetype>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
		{
			var archetype = LoadFile(path);
			if (!ids.Add(archetype.Id))
			{
				throw new InvalidDataException($"Archetype file '{path}' has duplicate id '{archetype.Id}'.");
			}

			archetypes.Add(archetype);
		}

		return archetypes;
	}

	private static void Validate(Archetype archetype)
	{
		var missingFields = new List<string>();
		if (string.IsNullOrWhiteSpace(archetype.Id))
		{
			missingFields.Add("id");
		}

		if (string.IsNullOrWhiteSpace(archetype.Name))
		{
			missingFields.Add("name");
		}

		if (string.IsNullOrWhiteSpace(archetype.Description))
		{
			missingFields.Add("description");
		}

		if (missingFields.Count > 0)
		{
			throw new InvalidDataException($"Archetype is missing required field(s): {string.Join(", ", missingFields)}.");
		}

		if (archetype.Attributes is null)
		{
			throw new InvalidDataException($"Archetype '{archetype.Id}' has invalid 'attributes' (expected an object).");
		}

		CharacterValidator.ValidateStat(archetype.Attributes.Strength, $"Archetype '{archetype.Id}' Strength");
		CharacterValidator.ValidateStat(archetype.Attributes.Agility, $"Archetype '{archetype.Id}' Agility");
		CharacterValidator.ValidateStat(archetype.Attributes.Intelligence, $"Archetype '{archetype.Id}' Intelligence");
		CharacterValidator.ValidateStat(archetype.Attributes.Vitality, $"Archetype '{archetype.Id}' Vitality");
		CharacterValidator.ValidateStat(archetype.Attributes.Charisma, $"Archetype '{archetype.Id}' Charisma");

		if (archetype.Skills is null)
		{
			throw new InvalidDataException($"Archetype '{archetype.Id}' has invalid 'skills' (expected an object).");
		}

		CharacterValidator.ValidateStat(archetype.Skills.Combat, $"Archetype '{archetype.Id}' Combat");
		CharacterValidator.ValidateStat(archetype.Skills.Magic, $"Archetype '{archetype.Id}' Magic");
		CharacterValidator.ValidateStat(archetype.Skills.Stealth, $"Archetype '{archetype.Id}' Stealth");
		CharacterValidator.ValidateStat(archetype.Skills.Lockpicking, $"Archetype '{archetype.Id}' Lockpicking");

		if (archetype.Spells is null)
		{
			throw new InvalidDataException($"Archetype '{archetype.Id}' has invalid 'spells' (expected an array).");
		}

		var spellIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (var i = 0; i < archetype.Spells.Count; i++)
		{
			var spellId = archetype.Spells[i];
			if (string.IsNullOrWhiteSpace(spellId))
			{
				throw new InvalidDataException($"Archetype '{archetype.Id}' spell entry {i} is empty.");
			}

			if (!spellIds.Add(spellId))
			{
				throw new InvalidDataException($"Archetype '{archetype.Id}' contains duplicate spell '{spellId}'.");
			}
		}
	}
}
