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
		IReadOnlyCollection<Monster>? monsters = null)
	{
		ArgumentNullException.ThrowIfNull(locations);
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(quests);
		dialogues ??= Array.Empty<Dialogue>();

		var itemIds = new HashSet<string>(items.Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
		var questIds = new HashSet<string>(quests.Select(quest => quest.Id), StringComparer.OrdinalIgnoreCase);
		var locationIds = new HashSet<string>(locations.Select(location => location.Id), StringComparer.OrdinalIgnoreCase);
		var dialogueIds = new HashSet<string>(dialogues.Select(dialogue => dialogue.Id), StringComparer.OrdinalIgnoreCase);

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
					ValidateRuleReferences(rule, context, itemIds, questIds, locationIds, dialogueIds, audio, monsters);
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
					ValidateEffectReferences(effect, nodeContext, itemIds, questIds, locationIds, dialogueIds, audio, monsters);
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
						monsters);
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
		IReadOnlyCollection<Monster>? monsters)
	{
		ValidateRuleReferences(rule.Conditions, rule.Effects, context, itemIds, questIds, locationIds, dialogueIds, audio, monsters);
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
		IReadOnlyCollection<Monster>? monsters)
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
			ValidateEffectReferences(effect, context, itemIds, questIds, locationIds, dialogueIds, audio, monsters);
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
		IReadOnlyCollection<Monster>? monsters)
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
