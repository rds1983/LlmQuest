using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class QuestLogTests
{
	private static Item MakeKey()
	{
		return new Item { Id = "brass-key", Name = "Brass Key" };
	}

	private static RuleCondition HasItemCondition(string itemId) =>
		new() { Type = ConditionKind.HasItem, ItemId = itemId };

	private static RuleCondition FlagCondition(string flagId) =>
		new() { Type = ConditionKind.Flag, FlagId = flagId };

	private static QuestObjective MakeObjective(string id, params RuleCondition[] conditions)
	{
		return new QuestObjective
		{
			Id = id,
			Text = id,
			Conditions = conditions.ToList(),
		};
	}

	private static Quest MakeQuest(string id, params QuestObjective[] objectives)
	{
		return new Quest
		{
			Id = id,
			Name = id,
			Description = "Description.",
			VictoryText = "Victory.",
			Objectives = objectives.ToList(),
		};
	}

	[Fact]
	public void Build_NullArguments_ThrowArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => QuestLog.Build(null!, new AdventureState()));
		Assert.Throws<ArgumentNullException>(() => QuestLog.Build(Array.Empty<Quest>(), null!));
	}

	[Fact]
	public void Build_EmptyQuests_ReturnsEmpty()
	{
		Assert.Empty(QuestLog.Build(Array.Empty<Quest>(), new AdventureState()));
	}

	[Fact]
	public void Build_ActiveObjectivesFollowHasItemAndFlagConditions()
	{
		var quest = MakeQuest(
			"village-key",
			MakeObjective("find-key", HasItemCondition("brass-key")),
			MakeObjective("unlock", FlagCondition("cottage-unlocked")));
		var state = new AdventureState();

		var initial = Assert.Single(QuestLog.Build(new[] { quest }, state));
		Assert.False(initial.IsCompleted);
		Assert.Equal(new[] { false, false }, initial.Objectives.Select(objective => objective.IsCompleted).ToArray());

		state.AddItem(MakeKey());
		var withKey = Assert.Single(QuestLog.Build(new[] { quest }, state));
		Assert.False(withKey.IsCompleted);
		Assert.Equal(new[] { true, false }, withKey.Objectives.Select(objective => objective.IsCompleted).ToArray());

		state.SetFlag("cottage-unlocked");
		var unlocked = Assert.Single(QuestLog.Build(new[] { quest }, state));
		Assert.False(unlocked.IsCompleted);
		Assert.Equal(new[] { true, true }, unlocked.Objectives.Select(objective => objective.IsCompleted).ToArray());
	}

	[Fact]
	public void Build_ObjectiveRequiresAllConditions()
	{
		var objective = MakeObjective("both", HasItemCondition("brass-key"), FlagCondition("ready"));
		var quest = MakeQuest("q", objective);
		var state = new AdventureState();
		state.AddItem(MakeKey());

		var status = Assert.Single(QuestLog.Build(new[] { quest }, state));
		Assert.False(Assert.Single(status.Objectives).IsCompleted);

		state.SetFlag("ready");
		status = Assert.Single(QuestLog.Build(new[] { quest }, state));
		Assert.True(Assert.Single(status.Objectives).IsCompleted);
	}

	[Fact]
	public void Build_CompletedQuestMarksQuestAndAllObjectivesCompleted()
	{
		var quest = MakeQuest(
			"village-key",
			MakeObjective("find-key", HasItemCondition("brass-key")),
			MakeObjective("unlock", FlagCondition("cottage-unlocked")));
		var state = new AdventureState();
		state.CompleteQuest("village-key");

		var status = Assert.Single(QuestLog.Build(new[] { quest }, state));

		Assert.True(status.IsCompleted);
		Assert.All(status.Objectives, objective => Assert.True(objective.IsCompleted));
	}

	[Fact]
	public void Build_CompletedDifferentQuest_DoesNotCompleteThisQuest()
	{
		var quest = MakeQuest("q1", MakeObjective("objective", FlagCondition("flag")));
		var other = MakeQuest("q2");
		var state = new AdventureState();
		state.CompleteQuest("q2");

		var statuses = QuestLog.Build(new[] { quest, other }, state);

		Assert.False(statuses[0].IsCompleted);
		Assert.False(Assert.Single(statuses[0].Objectives).IsCompleted);
		Assert.True(statuses[1].IsCompleted);
	}

	[Fact]
	public void Build_QuestWithoutObjectives_HasEmptyObjectives()
	{
		var status = Assert.Single(QuestLog.Build(new[] { MakeQuest("q") }, new AdventureState()));

		Assert.Empty(status.Objectives);
		Assert.False(status.IsCompleted);
	}

	[Fact]
	public void Build_PreservesQuestOrder()
	{
		var first = MakeQuest("first");
		var second = MakeQuest("second");
		var state = new AdventureState();
		state.CompleteQuest("second");

		var statuses = QuestLog.Build(new[] { first, second }, state);

		Assert.Equal(new[] { "first", "second" }, statuses.Select(status => status.Quest.Id).ToArray());
		Assert.Equal(new[] { false, true }, statuses.Select(status => status.IsCompleted).ToArray());
	}
}
