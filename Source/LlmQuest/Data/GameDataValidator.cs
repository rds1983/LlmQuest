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
        var hotspotIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var location in locations)
        {
            foreach (var hotspot in location.Hotspots)
            {
                hotspotIds.Add(hotspot.Id);

                if (hotspot.ItemId is not null && !itemIds.Contains(hotspot.ItemId))
                {
                    throw new InvalidDataException($"Hotspot '{hotspot.Id}' references unknown item '{hotspot.ItemId}'.");
                }

                foreach (var itemId in hotspot.ItemResponses.Keys)
                {
                    if (!itemIds.Contains(itemId))
                    {
                        throw new InvalidDataException($"Hotspot '{hotspot.Id}' has an item response for unknown item '{itemId}'.");
                    }
                }
            }
        }

        foreach (var quest in quests)
        {
            if (!itemIds.Contains(quest.RequiredItemId))
            {
                throw new InvalidDataException($"Quest '{quest.Id}' references unknown item '{quest.RequiredItemId}'.");
            }

            if (!hotspotIds.Contains(quest.TargetHotspotId))
            {
                throw new InvalidDataException($"Quest '{quest.Id}' references unknown hotspot '{quest.TargetHotspotId}'.");
            }
        }
    }
}
