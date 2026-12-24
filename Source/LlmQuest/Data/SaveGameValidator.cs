using LlmQuest.Model;

namespace LlmQuest.Data;

public static class SaveGameValidator
{
	public static void Validate(SaveGame? save)
	{
		if (save is null)
		{
			throw new InvalidDataException("Save data is null.");
		}

		if (save.Version != SaveGame.CurrentVersion)
		{
			throw new InvalidDataException(
				$"Unsupported save version {save.Version}; expected {SaveGame.CurrentVersion}.");
		}

		if (save.SavedAt == default)
		{
			throw new InvalidDataException("Save is missing required field 'savedAt'.");
		}

		if (save.Character is null)
		{
			throw new InvalidDataException("Save is missing required field 'character'.");
		}

		var character = save.Character;
		CharacterValidator.Validate(character);

		if (save.Health is int health && (health < 0 || health > CharacterResources.MaxHealth(character.Attributes)))
		{
			throw new InvalidDataException(
				$"Save 'health' must be between 0 and {CharacterResources.MaxHealth(character.Attributes)}.");
		}

		if (save.Mana is int mana && (mana < 0 || mana > CharacterResources.MaxMana(character.Attributes)))
		{
			throw new InvalidDataException(
				$"Save 'mana' must be between 0 and {CharacterResources.MaxMana(character.Attributes)}.");
		}

		if (save.Experience is int experience && experience < 0)
		{
			throw new InvalidDataException("Save 'experience' must be non-negative.");
		}

		if (save.Coins is int coins && coins < 0)
		{
			throw new InvalidDataException("Save 'coins' must be non-negative.");
		}

		if (save.UnspentPoints is int unspentPoints && unspentPoints < 0)
		{
			throw new InvalidDataException("Save 'unspentPoints' must be non-negative.");
		}

		if (string.IsNullOrWhiteSpace(save.LocationId))
		{
			throw new InvalidDataException("Save is missing required field 'locationId'.");
		}

		if (!float.IsFinite(save.HeroX) || !float.IsFinite(save.HeroY))
		{
			throw new InvalidDataException("Save hero position must be finite.");
		}

		if (save.HeroX < 0 || save.HeroY < 0)
		{
			throw new InvalidDataException("Save hero position must be non-negative.");
		}

		if (save.Inventory is null)
		{
			throw new InvalidDataException("Save has invalid 'inventory' (expected an array).");
		}

		ValidateNameList(save.Inventory, "inventory");

		if (save.KnownSpells is null)
		{
			throw new InvalidDataException("Save has invalid 'knownSpells' (expected an array).");
		}

		ValidateNameList(save.KnownSpells, "knownSpells");

		if (save.Flags is null)
		{
			throw new InvalidDataException("Save has invalid 'flags' (expected an array).");
		}

		ValidateNameList(save.Flags, "flags");

		if (save.CompletedQuestId is not null && string.IsNullOrWhiteSpace(save.CompletedQuestId))
		{
			throw new InvalidDataException("Save has an empty 'completedQuestId'.");
		}

		if (save.Narration is null)
		{
			throw new InvalidDataException("Save has invalid 'narration' (expected a string).");
		}

		if (!Enum.IsDefined(typeof(GameMode), save.Mode) || save.Mode == GameMode.Title)
		{
			throw new InvalidDataException("Save 'mode' must be 'playing' or 'victory'.");
		}

		if (save.Mode == GameMode.Victory && save.CompletedQuestId is null)
		{
			throw new InvalidDataException("Victory saves must include 'completedQuestId'.");
		}

		if (save.Mode == GameMode.Playing && save.CompletedQuestId is not null)
		{
			throw new InvalidDataException("Playing saves must not include 'completedQuestId'.");
		}

		if (save.SelectedVerb is Verb verb && !Enum.IsDefined(typeof(Verb), verb))
		{
			throw new InvalidDataException($"Save has an unknown selected verb '{verb}'.");
		}

		if (save.SelectedItemId is not null)
		{
			if (string.IsNullOrWhiteSpace(save.SelectedItemId))
			{
				throw new InvalidDataException("Save has an empty 'selectedItemId'.");
			}

			if (!save.Inventory.Any(id => string.Equals(id, save.SelectedItemId, StringComparison.OrdinalIgnoreCase)))
			{
				throw new InvalidDataException(
					$"Save selected item '{save.SelectedItemId}' is not in the inventory.");
			}
		}

		if (save.SelectedVerb is not null && save.SelectedItemId is not null)
		{
			throw new InvalidDataException("Save cannot select both a verb and an item.");
		}
	}

	public static void ValidateReferences(
		SaveGame save,
		LocationCatalog catalog,
		IReadOnlyDictionary<string, Item> items,
		IReadOnlyDictionary<string, Quest> quests,
		IReadOnlyCollection<Archetype>? archetypes = null,
		IReadOnlyDictionary<string, Spell>? spells = null)
	{
		ArgumentNullException.ThrowIfNull(save);
		ArgumentNullException.ThrowIfNull(catalog);
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(quests);

		Validate(save);

		if (archetypes is not null)
		{
			var archetypeId = save.Character!.ArchetypeId;
			if (!archetypes.Any(archetype => string.Equals(archetype.Id, archetypeId, StringComparison.OrdinalIgnoreCase)))
			{
				throw new InvalidDataException($"Save references unknown archetype '{archetypeId}'.");
			}
		}

		if (spells is not null)
		{
			foreach (var spellId in save.KnownSpells)
			{
				if (!spells.ContainsKey(spellId))
				{
					throw new InvalidDataException($"Save references unknown spell '{spellId}'.");
				}
			}
		}

		if (!catalog.TryGet(save.LocationId, out _))
		{
			throw new InvalidDataException($"Save references unknown location '{save.LocationId}'.");
		}

		foreach (var itemId in save.Inventory)
		{
			if (!items.ContainsKey(itemId))
			{
				throw new InvalidDataException($"Save references unknown item '{itemId}'.");
			}
		}

		if (save.SelectedItemId is not null && !items.ContainsKey(save.SelectedItemId))
		{
			throw new InvalidDataException($"Save references unknown item '{save.SelectedItemId}'.");
		}

		if (save.CompletedQuestId is not null && !quests.ContainsKey(save.CompletedQuestId))
		{
			throw new InvalidDataException($"Save references unknown quest '{save.CompletedQuestId}'.");
		}
	}

	private static void ValidateNameList(IReadOnlyList<string> values, string field)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (var i = 0; i < values.Count; i++)
		{
			var value = values[i];
			if (string.IsNullOrWhiteSpace(value))
			{
				throw new InvalidDataException($"Save {field} entry {i} is empty.");
			}

			if (!seen.Add(value))
			{
				throw new InvalidDataException($"Save {field} contains duplicate entry '{value}'.");
			}
		}
	}
}
