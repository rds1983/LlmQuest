namespace LlmQuest.Model;

public sealed record QuestObjectiveStatus(QuestObjective Objective, bool IsCompleted);

public sealed record QuestStatus(Quest Quest, bool IsCompleted, IReadOnlyList<QuestObjectiveStatus> Objectives);

public static class QuestLog
{
	public static IReadOnlyList<QuestStatus> Build(IEnumerable<Quest> quests, AdventureState state)
	{
		ArgumentNullException.ThrowIfNull(quests);
		ArgumentNullException.ThrowIfNull(state);

		var result = new List<QuestStatus>();
		foreach (var quest in quests)
		{
			var questCompleted = string.Equals(state.CompletedQuestId, quest.Id, StringComparison.OrdinalIgnoreCase);
			var objectives = new List<QuestObjectiveStatus>();
			foreach (var objective in quest.Objectives)
			{
				var completed = questCompleted || MatchesAll(objective.Conditions, state);
				objectives.Add(new QuestObjectiveStatus(objective, completed));
			}

			result.Add(new QuestStatus(quest, questCompleted, objectives));
		}

		return result;
	}

	private static bool MatchesAll(IReadOnlyList<RuleCondition> conditions, AdventureState state)
	{
		if (conditions.Count == 0)
		{
			return false;
		}

		foreach (var condition in conditions)
		{
			if (!InteractionEngine.Matches(condition, state, verb: null, selectedItem: null))
			{
				return false;
			}
		}

		return true;
	}
}
