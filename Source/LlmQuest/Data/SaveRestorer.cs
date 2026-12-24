using LlmQuest.Model;

namespace LlmQuest.Data;

public static class SaveRestorer
{
	public static void RestoreState(
		SaveGame save,
		AdventureState state,
		LocationCatalog catalog,
		IReadOnlyDictionary<string, Item> items,
		IReadOnlyDictionary<string, Quest> quests,
		IReadOnlyCollection<Archetype>? archetypes = null,
		IReadOnlyDictionary<string, Spell>? spells = null)
	{
		ArgumentNullException.ThrowIfNull(save);
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(catalog);
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(quests);

		SaveGameValidator.ValidateReferences(
			save,
			catalog,
			items,
			quests,
			archetypes,
			spells);
		ApplyState(save, state, items, spells);
	}

	public static void ApplyState(
		SaveGame save,
		AdventureState state,
		IReadOnlyDictionary<string, Item> items,
		IReadOnlyDictionary<string, Spell>? spells = null)
	{
		ArgumentNullException.ThrowIfNull(save);
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(items);
		SaveGameValidator.Validate(save);

		state.Reset();

		if (save.Character is null)
		{
			throw new InvalidDataException("Save is missing required field 'character'.");
		}

		state.SetCharacter(save.Character);
		state.SetResources(save.Health ?? state.MaxHealth, save.Mana ?? state.MaxMana);
		state.AddExperience(save.Experience ?? 0);
		state.AddCoins(save.Coins ?? 0);
		if (save.UnspentPoints is int unspentPoints)
		{
			state.SetUnspentPoints(unspentPoints);
		}

		foreach (var itemId in save.Inventory)
		{
			if (!items.TryGetValue(itemId, out var item))
			{
				throw new InvalidDataException($"Save references unknown item '{itemId}'.");
			}

			state.AddItem(item);
		}

		foreach (var spellId in save.KnownSpells)
		{
			if (spells is null || !spells.TryGetValue(spellId, out var spell))
			{
				throw new InvalidDataException($"Save references unknown spell '{spellId}'.");
			}

			state.LearnSpell(spell);
		}

		foreach (var flagId in save.Flags)
		{
			state.SetFlag(flagId);
		}

		if (save.CompletedQuestId is not null)
		{
			state.CompleteQuest(save.CompletedQuestId);
		}

		state.Say(save.Narration);

		if (save.SelectedItemId is not null)
		{
			if (!items.TryGetValue(save.SelectedItemId, out var selectedItem))
			{
				throw new InvalidDataException($"Save references unknown item '{save.SelectedItemId}'.");
			}

			state.SelectItem(selectedItem);
		}
		else if (save.SelectedVerb is Verb verb)
		{
			state.SelectVerb(verb);
		}
	}
}
