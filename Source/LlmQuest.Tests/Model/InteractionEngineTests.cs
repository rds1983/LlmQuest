using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class InteractionEngineTests
{
	private static Dictionary<string, Item> MakeItems()
	{
		return new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase)
		{
			["brass-key"] = new Item { Id = "brass-key", Name = "Brass Key" },
			["rope"] = new Item { Id = "rope", Name = "Rope" },
		};
	}

	private static InteractionEngine MakeEngine(
		Action<string>? playSound = null,
		Action<string>? goToLocation = null,
		Action<string>? startDialogue = null,
		Action<string>? startCombat = null,
		Action<string>? learnSpell = null,
		Action<string>? openShop = null)
	{
		return new InteractionEngine(MakeItems(), playSound, goToLocation, startDialogue, startCombat, learnSpell, openShop);
	}

	private static RuleCondition VerbCondition(Verb verb) => new() { Type = ConditionKind.Verb, Verb = verb };

	private static RuleCondition SelectedItemCondition(string itemId) =>
		new() { Type = ConditionKind.SelectedItem, ItemId = itemId };

	private static RuleCondition HasItemCondition(string itemId) =>
		new() { Type = ConditionKind.HasItem, ItemId = itemId };

	private static RuleCondition FlagCondition(string flagId, bool? value = null) =>
		new() { Type = ConditionKind.Flag, FlagId = flagId, Value = value };

	private static RuleEffect SayEffect(string text) => new() { Type = EffectKind.Say, Text = text };

	private static RuleEffect GiveItemEffect(string itemId) =>
		new() { Type = EffectKind.GiveItem, ItemId = itemId };

	private static RuleEffect TakeItemEffect(string itemId) =>
		new() { Type = EffectKind.TakeItem, ItemId = itemId };

	private static RuleEffect SetFlagEffect(string flagId) =>
		new() { Type = EffectKind.SetFlag, FlagId = flagId };

	private static RuleEffect ClearFlagEffect(string flagId) =>
		new() { Type = EffectKind.ClearFlag, FlagId = flagId };

	private static RuleEffect CompleteQuestEffect(string questId) =>
		new() { Type = EffectKind.CompleteQuest, QuestId = questId };

	private static RuleEffect GoToLocationEffect(string locationId) =>
		new() { Type = EffectKind.GoToLocation, LocationId = locationId };

	private static RuleEffect PlaySoundEffect(string soundId) =>
		new() { Type = EffectKind.PlaySound, SoundId = soundId };

	private static RuleEffect StartDialogueEffect(string dialogueId) =>
		new() { Type = EffectKind.StartDialogue, DialogueId = dialogueId };

	private static RuleEffect StartCombatEffect(string monsterId) =>
		new() { Type = EffectKind.StartCombat, MonsterId = monsterId };

	private static RuleEffect LearnSpellEffect(string spellId) =>
		new() { Type = EffectKind.LearnSpell, SpellId = spellId };

	private static RuleEffect OpenShopEffect(string shopId) =>
		new() { Type = EffectKind.OpenShop, ShopId = shopId };

	private static InteractionRule Rule(IEnumerable<RuleCondition> conditions, IEnumerable<RuleEffect> effects)
	{
		return new InteractionRule
		{
			Conditions = conditions.ToList(),
			Effects = effects.ToList(),
		};
	}

	[Fact]
	public void Matches_VerbCondition_MatchesOnlySelectedVerb()
	{
		var state = new AdventureState();
		var condition = VerbCondition(Verb.Look);

		Assert.True(InteractionEngine.Matches(condition, state, Verb.Look, null));
		Assert.False(InteractionEngine.Matches(condition, state, Verb.Walk, null));
		Assert.False(InteractionEngine.Matches(condition, state, null, null));
	}

	[Fact]
	public void Matches_SelectedItemCondition_MatchesCaseInsensitively()
	{
		var state = new AdventureState();
		var condition = SelectedItemCondition("brass-key");
		var item = new Item { Id = "BRASS-KEY", Name = "Brass Key" };

		Assert.True(InteractionEngine.Matches(condition, state, null, item));
		Assert.False(InteractionEngine.Matches(condition, state, null, null));
		Assert.False(InteractionEngine.Matches(condition, state, null, new Item { Id = "rope", Name = "Rope" }));
	}

	[Fact]
	public void Matches_HasItemCondition_DependsOnInventory()
	{
		var state = new AdventureState();
		var condition = HasItemCondition("brass-key");

		Assert.False(InteractionEngine.Matches(condition, state, null, null));

		state.AddItem(new Item { Id = "brass-key", Name = "Brass Key" });

		Assert.True(InteractionEngine.Matches(condition, state, null, null));
	}

	[Fact]
	public void Matches_FlagCondition_DefaultsToSet()
	{
		var state = new AdventureState();

		Assert.False(InteractionEngine.Matches(FlagCondition("door-open"), state, null, null));
		Assert.True(InteractionEngine.Matches(FlagCondition("door-open", false), state, null, null));

		state.SetFlag("door-open");

		Assert.True(InteractionEngine.Matches(FlagCondition("door-open"), state, null, null));
		Assert.False(InteractionEngine.Matches(FlagCondition("door-open", false), state, null, null));
	}

	[Fact]
	public void Matches_Rule_RequiresAllConditions()
	{
		var state = new AdventureState();
		var rule = Rule(new[] { VerbCondition(Verb.Look), FlagCondition("ready") }, new[] { SayEffect("Seen.") });

		Assert.False(InteractionEngine.Matches(rule, state, Verb.Look, null));

		state.SetFlag("ready");

		Assert.True(InteractionEngine.Matches(rule, state, Verb.Look, null));
		Assert.False(InteractionEngine.Matches(rule, state, Verb.Walk, null));
	}

	[Fact]
	public void TryExecute_FirstMatchingRuleWins()
	{
		var state = new AdventureState();
		var rules = new[]
		{
			Rule(new[] { VerbCondition(Verb.Look) }, new[] { SayEffect("First") }),
			Rule(new[] { VerbCondition(Verb.Look) }, new[] { SayEffect("Second") }),
		};

		var executed = MakeEngine().TryExecute(rules, state, Verb.Look, null);

		Assert.True(executed);
		Assert.Equal("First", state.NarrationText);
	}

	[Fact]
	public void TryExecute_NoMatchingRule_ReturnsFalseAndKeepsState()
	{
		var state = new AdventureState();
		state.Say("Original");
		var rules = new[] { Rule(new[] { VerbCondition(Verb.Look) }, new[] { SayEffect("Looked.") }) };

		var executed = MakeEngine().TryExecute(rules, state, Verb.Walk, null);

		Assert.False(executed);
		Assert.Equal("Original", state.NarrationText);
	}

	[Fact]
	public void TryExecute_AppliesEffectsInOrder()
	{
		var state = new AdventureState();
		var rule = Rule(
			new[] { VerbCondition(Verb.Look) },
			new[]
			{
				SayEffect("You see a key."),
				GiveItemEffect("brass-key"),
				SetFlagEffect("key-seen"),
			});
		var rules = new[] { rule };

		var executed = MakeEngine().TryExecute(rules, state, Verb.Look, null);

		Assert.True(executed);
		Assert.Equal("You see a key.", state.NarrationText);
		Assert.True(state.HasItem("brass-key"));
		Assert.Single(state.Inventory);
		Assert.True(state.HasFlag("key-seen"));
	}

	[Fact]
	public void TryExecute_TakeItem_RemovesItemAndClearsSelection()
	{
		var state = new AdventureState();
		var item = MakeItems()["brass-key"];
		state.AddItem(item);
		state.SelectItem(item);
		var rules = new[]
		{
			Rule(new[] { VerbCondition(Verb.Use) }, new[] { TakeItemEffect("brass-key") }),
		};

		Assert.True(MakeEngine().TryExecute(rules, state, Verb.Use, null));
		Assert.Empty(state.Inventory);
		Assert.Null(state.SelectedItem);
	}

	[Fact]
	public void TryExecute_ClearFlagEffect_RemovesFlag()
	{
		var state = new AdventureState();
		state.SetFlag("door-open");
		var rules = new[] { Rule(new[] { VerbCondition(Verb.Use) }, new[] { ClearFlagEffect("door-open") }) };

		Assert.True(MakeEngine().TryExecute(rules, state, Verb.Use, null));
		Assert.False(state.HasFlag("door-open"));
	}

	[Fact]
	public void TryExecute_CompleteQuestEffect_SetsCompletedQuestId()
	{
		var state = new AdventureState();
		var rules = new[]
		{
			Rule(new[] { SelectedItemCondition("brass-key") }, new[] { CompleteQuestEffect("village-key") }),
		};

		Assert.True(MakeEngine().TryExecute(rules, state, null, MakeItems()["brass-key"]));
		Assert.Equal("village-key", state.CompletedQuestId);
		Assert.True(state.IsQuestCompleted);
	}

	[Fact]
	public void TryExecute_GoToLocationAndPlaySound_InvokeHooks()
	{
		var state = new AdventureState();
		string? reachedLocation = null;
		string? playedSound = null;
		var engine = MakeEngine(soundId => playedSound = soundId, locationId => reachedLocation = locationId);
		var rules = new[]
		{
			Rule(
				new[] { VerbCondition(Verb.Walk) },
				new[] { GoToLocationEffect("market"), PlaySoundEffect("door-creak") }),
		};

		Assert.True(engine.TryExecute(rules, state, Verb.Walk, null));
		Assert.Equal("market", reachedLocation);
		Assert.Equal("door-creak", playedSound);
	}

	[Fact]
	public void TryExecute_StartDialogueEffect_InvokesHook()
	{
		var state = new AdventureState();
		string? startedDialogue = null;
		var engine = MakeEngine(startDialogue: id => startedDialogue = id);
		var rules = new[]
		{
			Rule(new[] { VerbCondition(Verb.Talk) }, new[] { StartDialogueEffect("hearth-spirit") }),
		};

		Assert.True(engine.TryExecute(rules, state, Verb.Talk, null));
		Assert.Equal("hearth-spirit", startedDialogue);
	}

	[Fact]
	public void TryExecute_StartCombatEffect_InvokesHook()
	{
		var state = new AdventureState();
		string? startedMonster = null;
		var engine = MakeEngine(startCombat: id => startedMonster = id);
		var rules = new[]
		{
			Rule(new[] { VerbCondition(Verb.Talk) }, new[] { StartCombatEffect("moss-golem") }),
		};

		Assert.True(engine.TryExecute(rules, state, Verb.Talk, null));
		Assert.Equal("moss-golem", startedMonster);
	}

	[Fact]
	public void TryExecute_LearnSpellEffect_InvokesHook()
	{
		var state = new AdventureState();
		string? learnedSpell = null;
		var engine = MakeEngine(learnSpell: id => learnedSpell = id);
		var rules = new[]
		{
			Rule(new[] { VerbCondition(Verb.Use) }, new[] { LearnSpellEffect("glow") }),
		};

		Assert.True(engine.TryExecute(rules, state, Verb.Use, null));
		Assert.Equal("glow", learnedSpell);
	}

	[Fact]
	public void TryExecute_OpenShopEffect_InvokesHook()
	{
		var state = new AdventureState();
		string? openedShop = null;
		var engine = MakeEngine(openShop: id => openedShop = id);
		var rules = new[]
		{
			Rule(new[] { VerbCondition(Verb.Talk) }, new[] { OpenShopEffect("village-market") }),
		};

		Assert.True(engine.TryExecute(rules, state, Verb.Talk, null));
		Assert.Equal("village-market", openedShop);
	}

	[Fact]
	public void TryExecute_WithoutHooks_IgnoresLocationSoundDialogueCombatSpellAndShopEffects()
	{
		var state = new AdventureState();
		var rules = new[]
		{
			Rule(
				new[] { VerbCondition(Verb.Walk) },
				new[] { GoToLocationEffect("market"), PlaySoundEffect("door-creak"), StartDialogueEffect("hearth-spirit"), StartCombatEffect("moss-golem"), LearnSpellEffect("glow"), OpenShopEffect("village-market") }),
		};

		Assert.True(MakeEngine().TryExecute(rules, state, Verb.Walk, null));
	}

	[Fact]
	public void TryExecute_GiveItemUnknownItem_ThrowsInvalidOperationException()
	{
		var state = new AdventureState();
		var rules = new[]
		{
			Rule(new[] { VerbCondition(Verb.Take) }, new[] { GiveItemEffect("missing-item") }),
		};

		Assert.Throws<InvalidOperationException>(() => MakeEngine().TryExecute(rules, state, Verb.Take, null));
	}

	[Fact]
	public void GetFallbackNarration_WithSelectedItem_NamesItemAndHotspot()
	{
		var item = new Item { Id = "brass-key", Name = "Brass Key" };

		Assert.Equal(
			"The Brass Key doesn't work on the Signpost.",
			InteractionEngine.GetFallbackNarration(item, "Signpost"));
		Assert.Equal("Nothing happens.", InteractionEngine.GetFallbackNarration(null, "Signpost"));
	}
}
