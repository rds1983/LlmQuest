using LlmQuest.Model;

namespace LlmQuest.Data;

public static class GameDataValidator
{
	public static void Validate(
		IReadOnlyList<Location> locations,
		IReadOnlyCollection<Item> items,
		IReadOnlyList<Quest> quests,
		IReadOnlyList<Dialogue>? dialogues = null,
		AudioCatalog? audio = null,
		IReadOnlyCollection<Monster>? monsters = null,
		IReadOnlyCollection<Spell>? spells = null,
		IReadOnlyCollection<Archetype>? archetypes = null,
		IReadOnlyCollection<Shop>? shops = null)
	{
		ArgumentNullException.ThrowIfNull(locations);
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(quests);
		dialogues ??= Array.Empty<Dialogue>();

		var itemIds = new HashSet<string>(items.Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
		var questIds = new HashSet<string>(quests.Select(quest => quest.Id), StringComparer.OrdinalIgnoreCase);
		var locationIds = new HashSet<string>(locations.Select(location => location.Id), StringComparer.OrdinalIgnoreCase);
		var dialogueIds = new HashSet<string>(dialogues.Select(dialogue => dialogue.Id), StringComparer.OrdinalIgnoreCase);
		IReadOnlySet<string>? spellIds = spells is null
			? null
			: new HashSet<string>(spells.Select(spell => spell.Id), StringComparer.OrdinalIgnoreCase);
		IReadOnlySet<string>? shopIds = shops is null
			? null
			: new HashSet<string>(shops.Select(shop => shop.Id), StringComparer.OrdinalIgnoreCase);

		foreach (var quest in quests)
		{
			foreach (var objective in quest.Objectives)
			{
				foreach (var condition in objective.Conditions)
				{
					if ((condition.Type is ConditionKind.SelectedItem or ConditionKind.HasItem)
						&& !itemIds.Contains(condition.ItemId ?? string.Empty))
					{
						throw new InvalidDataException(
							$"Quest '{quest.Id}' objective '{objective.Id}' condition references unknown item '{condition.ItemId}'.");
					}
				}
			}
		}

		if (archetypes is not null && spellIds is not null)
		{
			foreach (var archetype in archetypes)
			{
				if (archetype.Spells is null)
				{
					continue;
				}

				foreach (var spellId in archetype.Spells)
				{
					if (!spellIds.Contains(spellId))
					{
						throw new InvalidDataException(
							$"Archetype '{archetype.Id}' references unknown spell '{spellId}'.");
					}
				}
			}
		}

		if (shops is not null)
		{
			foreach (var shop in shops)
			{
				if (shop.Stock is null)
				{
					continue;
				}

				foreach (var entry in shop.Stock)
				{
					if (entry is not null && !itemIds.Contains(entry.ItemId ?? string.Empty))
					{
						throw new InvalidDataException(
							$"Shop '{shop.Id}' stock references unknown item '{entry.ItemId}'.");
					}
				}
			}
		}

		foreach (var location in locations)
		{
			if (audio is not null && !string.IsNullOrWhiteSpace(location.Music) && !audio.HasMusic(location.Music))
			{
				throw new InvalidDataException(
					$"Location '{location.Id}' references unknown music '{location.Music}'.");
			}

			if (monsters is not null && location.Encounters is not null)
			{
				foreach (var encounter in location.Encounters)
				{
					if (encounter?.Monsters is null)
					{
						continue;
					}

					foreach (var entry in encounter.Monsters)
					{
						if (entry is not null
							&& !monsters.Any(monster => string.Equals(monster.Id, entry.MonsterId, StringComparison.OrdinalIgnoreCase)))
						{
							throw new InvalidDataException(
								$"Location '{location.Id}' encounter references unknown monster '{entry.MonsterId}'.");
						}
					}
				}
			}

			foreach (var hotspot in location.Hotspots)
			{
				var context = $"Hotspot '{hotspot.Id}'";
				foreach (var rule in hotspot.Interactions)
				{
					ValidateRuleReferences(rule, context, itemIds, questIds, locationIds, dialogueIds, audio, monsters, spellIds, shopIds);
				}
			}
		}

		foreach (var dialogue in dialogues)
		{
			foreach (var node in dialogue.Nodes)
			{
				var nodeContext = $"Dialogue '{dialogue.Id}' node '{node.Id}'";

				foreach (var effect in node.Effects)
				{
					ValidateEffectReferences(effect, nodeContext, itemIds, questIds, locationIds, dialogueIds, audio, monsters, spellIds, shopIds);
				}

				foreach (var choice in node.Choices)
				{
					ValidateRuleReferences(
						choice.Conditions,
						choice.Effects,
						$"{nodeContext} choice",
						itemIds,
						questIds,
						locationIds,
						dialogueIds,
						audio,
						monsters,
						spellIds,
						shopIds);
				}
			}
		}

		if (spells is not null)
		{
			foreach (var spell in spells)
			{
				if (spell.ExplorationEffects is null)
				{
					continue;
				}

				for (var i = 0; i < spell.ExplorationEffects.Count; i++)
				{
					ValidateEffectReferences(
						spell.ExplorationEffects[i],
						$"Spell '{spell.Id}' exploration effect {i}",
						itemIds,
						questIds,
						locationIds,
						dialogueIds,
						audio,
						monsters,
						spellIds,
						shopIds);
				}
			}
		}
	}

	private static void ValidateRuleReferences(
		InteractionRule rule,
		string context,
		IReadOnlySet<string> itemIds,
		IReadOnlySet<string> questIds,
		IReadOnlySet<string> locationIds,
		IReadOnlySet<string> dialogueIds,
		AudioCatalog? audio,
		IReadOnlyCollection<Monster>? monsters,
		IReadOnlySet<string>? spellIds,
		IReadOnlySet<string>? shopIds)
	{
		ValidateRuleReferences(
			rule.Conditions,
			rule.Effects,
			context,
			itemIds,
			questIds,
			locationIds,
			dialogueIds,
			audio,
			monsters,
			spellIds,
			shopIds);
	}

	private static void ValidateRuleReferences(
		IEnumerable<RuleCondition> conditions,
		IEnumerable<RuleEffect> effects,
		string context,
		IReadOnlySet<string> itemIds,
		IReadOnlySet<string> questIds,
		IReadOnlySet<string> locationIds,
		IReadOnlySet<string> dialogueIds,
		AudioCatalog? audio,
		IReadOnlyCollection<Monster>? monsters,
		IReadOnlySet<string>? spellIds,
		IReadOnlySet<string>? shopIds)
	{
		foreach (var condition in conditions)
		{
			if ((condition.Type is ConditionKind.SelectedItem or ConditionKind.HasItem)
				&& !itemIds.Contains(condition.ItemId ?? string.Empty))
			{
				throw new InvalidDataException(
					$"{context} condition references unknown item '{condition.ItemId}'.");
			}
		}

		foreach (var effect in effects)
		{
			ValidateEffectReferences(effect, context, itemIds, questIds, locationIds, dialogueIds, audio, monsters, spellIds, shopIds);
		}
	}

	private static void ValidateEffectReferences(
		RuleEffect effect,
		string context,
		IReadOnlySet<string> itemIds,
		IReadOnlySet<string> questIds,
		IReadOnlySet<string> locationIds,
		IReadOnlySet<string> dialogueIds,
		AudioCatalog? audio,
		IReadOnlyCollection<Monster>? monsters,
		IReadOnlySet<string>? spellIds,
		IReadOnlySet<string>? shopIds)
	{
		switch (effect.Type)
		{
			case EffectKind.GiveItem:
			case EffectKind.TakeItem:
				if (!itemIds.Contains(effect.ItemId ?? string.Empty))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown item '{effect.ItemId}'.");
				}
				break;

			case EffectKind.CompleteQuest:
				if (!questIds.Contains(effect.QuestId ?? string.Empty))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown quest '{effect.QuestId}'.");
				}
				break;

			case EffectKind.GoToLocation:
				if (!locationIds.Contains(effect.LocationId ?? string.Empty))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown location '{effect.LocationId}'.");
				}
				break;

			case EffectKind.StartDialogue:
				if (!dialogueIds.Contains(effect.DialogueId ?? string.Empty))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown dialogue '{effect.DialogueId}'.");
				}
				break;

			case EffectKind.StartCombat:
				if (monsters is not null
					&& !monsters.Any(monster => string.Equals(monster.Id, effect.MonsterId, StringComparison.OrdinalIgnoreCase)))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown monster '{effect.MonsterId}'.");
				}
				break;

			case EffectKind.LearnSpell:
				if (spellIds is not null && !spellIds.Contains(effect.SpellId ?? string.Empty))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown spell '{effect.SpellId}'.");
				}
				break;

			case EffectKind.OpenShop:
				if (shopIds is not null && !shopIds.Contains(effect.ShopId ?? string.Empty))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown shop '{effect.ShopId}'.");
				}
				break;

			case EffectKind.PlaySound:
				if (audio is not null && !audio.HasSound(effect.SoundId))
				{
					throw new InvalidDataException(
						$"{context} effect references unknown sound '{effect.SoundId}'.");
				}
				break;
		}
	}
}
