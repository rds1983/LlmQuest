using LlmQuest.Model;

namespace LlmQuest.Data;

public static class GameDataValidator
{
    public static void Validate(
        IReadOnlyList<Location> locations,
        IReadOnlyCollection<Item> items,
        IReadOnlyList<Quest> quests)
    {
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(quests);

        var itemIds = new HashSet<string>(items.Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
        var questIds = new HashSet<string>(quests.Select(quest => quest.Id), StringComparer.OrdinalIgnoreCase);
        var locationIds = new HashSet<string>(locations.Select(location => location.Id), StringComparer.OrdinalIgnoreCase);

        foreach (var location in locations)
        {
            foreach (var hotspot in location.Hotspots)
            {
                ValidateHotspotReferences(hotspot, itemIds, questIds, locationIds);
            }
        }
    }

    private static void ValidateHotspotReferences(
        Hotspot hotspot,
        IReadOnlySet<string> itemIds,
        IReadOnlySet<string> questIds,
        IReadOnlySet<string> locationIds)
    {
        foreach (var rule in hotspot.Interactions)
        {
            foreach (var condition in rule.Conditions)
            {
                if ((condition.Type is ConditionKind.SelectedItem or ConditionKind.HasItem)
                    && !itemIds.Contains(condition.ItemId ?? string.Empty))
                {
                    throw new InvalidDataException(
                        $"Hotspot '{hotspot.Id}' condition references unknown item '{condition.ItemId}'.");
                }
            }

            foreach (var effect in rule.Effects)
            {
                switch (effect.Type)
                {
                    case EffectKind.GiveItem:
                    case EffectKind.TakeItem:
                        if (!itemIds.Contains(effect.ItemId ?? string.Empty))
                        {
                            throw new InvalidDataException(
                                $"Hotspot '{hotspot.Id}' effect references unknown item '{effect.ItemId}'.");
                        }
                        break;

                    case EffectKind.CompleteQuest:
                        if (!questIds.Contains(effect.QuestId ?? string.Empty))
                        {
                            throw new InvalidDataException(
                                $"Hotspot '{hotspot.Id}' effect references unknown quest '{effect.QuestId}'.");
                        }
                        break;

                    case EffectKind.GoToLocation:
                        if (!locationIds.Contains(effect.LocationId ?? string.Empty))
                        {
                            throw new InvalidDataException(
                                $"Hotspot '{hotspot.Id}' effect references unknown location '{effect.LocationId}'.");
                        }
                        break;
                }
            }
        }
    }
}
