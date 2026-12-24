namespace LlmQuest.Model;

public static class EncounterResolver
{
	public static string? TryTrigger(Location location, EncounterTrigger trigger, Func<int, int, int> nextInt)
	{
		ArgumentNullException.ThrowIfNull(location);
		ArgumentNullException.ThrowIfNull(nextInt);

		if (location.Encounters is null)
		{
			return null;
		}

		foreach (var encounter in location.Encounters)
		{
			if (encounter is null || encounter.Trigger != trigger || encounter.Chance <= 0)
			{
				continue;
			}

			if (encounter.Chance < 100)
			{
				var roll = nextInt(0, 100);
				if (roll < 0 || roll >= 100)
				{
					throw new InvalidOperationException($"Roll must be between 0 and 99, got {roll}.");
				}

				if (roll >= encounter.Chance)
				{
					continue;
				}
			}

			return PickMonster(encounter.Monsters, nextInt);
		}

		return null;
	}

	public static string? PickMonster(IEnumerable<EncounterEntry> entries, Func<int, int, int> nextInt)
	{
		ArgumentNullException.ThrowIfNull(entries);
		ArgumentNullException.ThrowIfNull(nextInt);

		var validEntries = new List<EncounterEntry>();
		var totalWeight = 0;
		foreach (var entry in entries)
		{
			if (entry is null)
			{
				continue;
			}

			if (entry.Weight <= 0)
			{
				throw new InvalidOperationException($"Encounter entry '{entry.MonsterId}' has non-positive weight {entry.Weight}.");
			}

			validEntries.Add(entry);
			totalWeight += entry.Weight;
		}

		if (totalWeight == 0)
		{
			return null;
		}

		var pick = nextInt(0, totalWeight);
		if (pick < 0 || pick >= totalWeight)
		{
			throw new InvalidOperationException($"Roll must be between 0 and {totalWeight - 1}, got {pick}.");
		}

		var cumulative = 0;
		foreach (var entry in validEntries)
		{
			cumulative += entry.Weight;
			if (pick < cumulative)
			{
				return entry.MonsterId;
			}
		}

		return null;
	}
}
