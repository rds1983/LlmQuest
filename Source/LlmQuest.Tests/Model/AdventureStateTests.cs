using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class AdventureStateTests
{
	private static Item MakeItem(string id = "brass-key", string name = "Brass Key")
	{
		return new Item { Id = id, Name = name };
	}

	[Fact]
	public void InitialState_HasNoSelectionInventoryFlagsOrQuest()
	{
		var state = new AdventureState();

		Assert.Null(state.SelectedVerb);
		Assert.Null(state.SelectedItem);
		Assert.Empty(state.Inventory);
		Assert.Equal(string.Empty, state.NarrationText);
		Assert.False(state.IsQuestCompleted);
		Assert.Null(state.CompletedQuestId);
		Assert.Null(state.Character);
		Assert.Equal(0, state.Health);
		Assert.Equal(0, state.Mana);
		Assert.Equal(0, state.Experience);
		Assert.Equal(0, state.Coins);
		Assert.Equal(0, state.MaxHealth);
		Assert.Equal(0, state.MaxMana);
	}

	[Fact]
	public void SetCharacter_SetsCharacterAndRaisesChanged()
	{
		var state = new AdventureState();
		var character = Character.Create("Ada", new Archetype { Id = "warrior", Name = "Warrior" });
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.SetCharacter(character);

		Assert.Same(character, state.Character);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void SetCharacter_Null_ThrowsArgumentNullException()
	{
		var state = new AdventureState();

		Assert.Throws<ArgumentNullException>(() => state.SetCharacter(null!));
	}

	private static Character MakeResourceCharacter()
	{
		return Character.Create("Aria", new Archetype
		{
			Id = "mage",
			Name = "Mage",
			Attributes = new CharacterAttributes
			{
				Strength = 7,
				Agility = 9,
				Intelligence = 10,
				Vitality = 10,
				Charisma = 11,
			},
			Skills = new CharacterSkills
			{
				Combat = 3,
				Magic = 14,
				Stealth = 3,
				Lockpicking = 5,
			},
		});
	}

	[Fact]
	public void SetCharacter_InitializesHealthAndManaToDerivedMaximums()
	{
		var state = new AdventureState();

		state.SetCharacter(MakeResourceCharacter());

		Assert.Equal(50, state.MaxHealth);
		Assert.Equal(30, state.MaxMana);
		Assert.Equal(50, state.Health);
		Assert.Equal(30, state.Mana);
	}

	[Fact]
	public void ResourceOperations_ClampAndRaiseChanged()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		Assert.True(state.ApplyDamage(10));
		Assert.Equal(40, state.Health);
		Assert.Equal(1, changedCount);

		Assert.True(state.ApplyDamage(100));
		Assert.Equal(0, state.Health);
		Assert.Equal(2, changedCount);

		Assert.False(state.ApplyDamage(5));
		Assert.Equal(0, state.Health);
		Assert.Equal(2, changedCount);

		Assert.True(state.Heal(20));
		Assert.Equal(20, state.Health);
		Assert.Equal(3, changedCount);

		Assert.True(state.Heal(100));
		Assert.Equal(50, state.Health);
		Assert.Equal(4, changedCount);

		Assert.False(state.Heal(1));
		Assert.Equal(4, changedCount);

		Assert.False(state.SpendMana(31));
		Assert.Equal(30, state.Mana);
		Assert.Equal(4, changedCount);

		Assert.True(state.SpendMana(10));
		Assert.Equal(20, state.Mana);
		Assert.Equal(5, changedCount);

		Assert.True(state.SpendMana(20));
		Assert.Equal(0, state.Mana);
		Assert.Equal(6, changedCount);

		Assert.True(state.SpendMana(0));
		Assert.Equal(6, changedCount);

		Assert.True(state.RestoreMana(15));
		Assert.Equal(15, state.Mana);
		Assert.Equal(7, changedCount);

		Assert.True(state.RestoreMana(100));
		Assert.Equal(30, state.Mana);
		Assert.Equal(8, changedCount);

		Assert.False(state.RestoreMana(1));
		Assert.Equal(8, changedCount);

		state.SetResources(10, 5);
		Assert.Equal(10, state.Health);
		Assert.Equal(5, state.Mana);
		Assert.Equal(9, changedCount);

		state.SetResources(999, 999);
		Assert.Equal(50, state.Health);
		Assert.Equal(30, state.Mana);
		Assert.Equal(10, changedCount);

		state.SetResources(50, 30);
		Assert.Equal(10, changedCount);
	}

	[Fact]
	public void ResourceOperations_NegativeAmounts_ThrowArgumentOutOfRangeException()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());

		Assert.Throws<ArgumentOutOfRangeException>(() => state.ApplyDamage(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => state.Heal(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => state.SpendMana(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => state.RestoreMana(-1));
	}

	[Fact]
	public void ResourceOperations_WithoutCharacter_ThrowInvalidOperationException()
	{
		var state = new AdventureState();

		Assert.Throws<InvalidOperationException>(() => state.ApplyDamage(1));
		Assert.Throws<InvalidOperationException>(() => state.Heal(1));
		Assert.Throws<InvalidOperationException>(() => state.SpendMana(1));
		Assert.Throws<InvalidOperationException>(() => state.RestoreMana(1));
		Assert.Throws<InvalidOperationException>(() => state.SetResources(1, 1));
	}

	[Fact]
	public void ExperienceAndCoins_AddSpendAndClampWithChangedEvents()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		Assert.True(state.AddExperience(25));
		Assert.Equal(25, state.Experience);
		Assert.Equal(1, changedCount);

		Assert.False(state.AddExperience(0));
		Assert.Equal(1, changedCount);

		Assert.True(state.AddCoins(12));
		Assert.Equal(12, state.Coins);
		Assert.Equal(2, changedCount);

		Assert.False(state.AddCoins(0));
		Assert.Equal(2, changedCount);

		Assert.False(state.SpendCoins(13));
		Assert.Equal(12, state.Coins);
		Assert.Equal(2, changedCount);

		Assert.True(state.SpendCoins(7));
		Assert.Equal(5, state.Coins);
		Assert.Equal(3, changedCount);

		Assert.True(state.SpendCoins(0));
		Assert.Equal(3, changedCount);
	}

	[Fact]
	public void ExperienceAndCoins_NegativeAmountsOrMissingCharacter_Throw()
	{
		var state = new AdventureState();

		Assert.Throws<InvalidOperationException>(() => state.AddExperience(1));
		Assert.Throws<InvalidOperationException>(() => state.AddCoins(1));
		Assert.Throws<InvalidOperationException>(() => state.SpendCoins(1));

		state.SetCharacter(MakeResourceCharacter());

		Assert.Throws<ArgumentOutOfRangeException>(() => state.AddExperience(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => state.AddCoins(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => state.SpendCoins(-1));
	}

	[Fact]
	public void LearnSpell_TracksKnownSpellsAndRaisesChanged()
	{
		var state = new AdventureState();
		Assert.Empty(state.Spells);
		Assert.False(state.HasSpell("spark"));
		Assert.Throws<InvalidOperationException>(() => state.LearnSpell(MakeSpell("spark")));

		state.SetCharacter(MakeResourceCharacter());
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		Assert.True(state.LearnSpell(MakeSpell("spark")));
		Assert.True(state.HasSpell("SPARK"));
		Assert.Single(state.Spells);
		Assert.Equal(1, changedCount);
		Assert.False(state.LearnSpell(MakeSpell("spark")));
		Assert.Equal(1, changedCount);
		Assert.False(state.HasSpell(string.Empty));
		Assert.Throws<ArgumentNullException>(() => state.LearnSpell(null!));
	}

	[Fact]
	public void Reset_ClearsKnownSpells()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());
		state.LearnSpell(MakeSpell("spark"));

		state.Reset();

		Assert.Empty(state.Spells);
		Assert.False(state.HasSpell("spark"));
	}

	[Fact]
	public void Progression_LevelsFromExperienceAndGrantsPoints()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());

		Assert.Equal(1, state.Level);
		Assert.Equal(0, state.ExperienceIntoLevel);
		Assert.Equal(50, state.ExperienceToNextLevel);
		Assert.Equal(0, state.UnspentPoints);

		Assert.True(state.AddExperience(49));
		Assert.Equal(1, state.Level);
		Assert.Equal(0, state.UnspentPoints);

		Assert.True(state.AddExperience(1));
		Assert.Equal(2, state.Level);
		Assert.Equal(0, state.ExperienceIntoLevel);
		Assert.Equal(100, state.ExperienceToNextLevel);
		Assert.Equal(2, state.UnspentPoints);

		Assert.True(state.AddExperience(450));
		Assert.Equal(5, state.Level);
		Assert.Equal(0, state.ExperienceIntoLevel);
		Assert.Equal(250, state.ExperienceToNextLevel);
		Assert.Equal(8, state.UnspentPoints);
	}

	[Fact]
	public void SpendAttributePoint_IncreasesStatsResourcesAndConsumesPoint()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());
		state.AddExperience(50);
		state.SetResources(30, 20);
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		Assert.True(state.SpendAttributePoint(AttributeKind.Vitality));

		Assert.Equal(11, state.Character!.Attributes.Vitality);
		Assert.Equal(55, state.MaxHealth);
		Assert.Equal(35, state.Health);
		Assert.Equal(1, state.UnspentPoints);
		Assert.Equal(1, changedCount);

		Assert.True(state.SpendAttributePoint(AttributeKind.Intelligence));

		Assert.Equal(11, state.Character.Attributes.Intelligence);
		Assert.Equal(33, state.MaxMana);
		Assert.Equal(23, state.Mana);
		Assert.Equal(0, state.UnspentPoints);
		Assert.Equal(2, changedCount);

		Assert.False(state.SpendAttributePoint(AttributeKind.Strength));
		Assert.Equal(7, state.Character.Attributes.Strength);
		Assert.Equal(0, state.UnspentPoints);
	}

	[Fact]
	public void SpendAttributePoint_AtMaxStat_ReturnsFalseWithoutConsumingPoint()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());
		state.Character!.Attributes.Set(AttributeKind.Strength, ProgressionRules.MaxStat);
		state.AddExperience(50);

		Assert.False(state.SpendAttributePoint(AttributeKind.Strength));
		Assert.Equal(ProgressionRules.MaxStat, state.Character.Attributes.Strength);
		Assert.Equal(2, state.UnspentPoints);
	}

	[Fact]
	public void SpendSkillPoint_IncreasesSkillAndConsumesPointWithClamp()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());
		state.AddExperience(50);
		state.Character!.Skills.Set(SkillKind.Combat, ProgressionRules.MaxStat - 1);

		Assert.True(state.SpendSkillPoint(SkillKind.Combat));
		Assert.Equal(ProgressionRules.MaxStat, state.Character.Skills.Combat);
		Assert.Equal(1, state.UnspentPoints);

		Assert.False(state.SpendSkillPoint(SkillKind.Combat));
		Assert.Equal(1, state.UnspentPoints);

		Assert.True(state.SpendSkillPoint(SkillKind.Lockpicking));
		Assert.Equal(6, state.Character.Skills.Lockpicking);
		Assert.Equal(0, state.UnspentPoints);
	}

	[Fact]
	public void SpendPoints_WithoutCharacterOrPoints_ReturnsFalseOrThrows()
	{
		var state = new AdventureState();
		Assert.Throws<InvalidOperationException>(() => state.SpendAttributePoint(AttributeKind.Strength));
		Assert.Throws<InvalidOperationException>(() => state.SpendSkillPoint(SkillKind.Combat));

		state.SetCharacter(MakeResourceCharacter());
		Assert.False(state.SpendAttributePoint(AttributeKind.Strength));
		Assert.False(state.SpendSkillPoint(SkillKind.Combat));
	}

	[Fact]
	public void SetUnspentPoints_ValidatesClampsAndRaisesChanged()
	{
		var state = new AdventureState();
		Assert.Throws<ArgumentOutOfRangeException>(() => state.SetUnspentPoints(-1));

		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;
		state.SetUnspentPoints(3);
		Assert.Equal(3, state.UnspentPoints);
		Assert.Equal(1, changedCount);

		state.SetUnspentPoints(3);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void Reset_ClearsProgressionPoints()
	{
		var state = new AdventureState();
		state.SetCharacter(MakeResourceCharacter());
		state.AddExperience(50);

		state.Reset();

		Assert.Equal(0, state.UnspentPoints);
		Assert.Equal(1, state.Level);
		Assert.Equal(0, state.Experience);
	}

	private static Spell MakeSpell(string id)
	{
		return new Spell
		{
			Id = id,
			Name = id,
			Description = "Spell.",
			ManaCost = 1,
			CombatEffect = SpellCombatEffect.Damage,
			CombatPower = 1,
		};
	}

	[Fact]
	public void SelectVerb_SetsSelection_AndRaisesChanged()
	{
		var state = new AdventureState();
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.SelectVerb(Verb.Look);

		Assert.Equal(Verb.Look, state.SelectedVerb);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void SelectVerb_ReplacesPreviousSelection()
	{
		var state = new AdventureState();
		state.SelectVerb(Verb.Walk);

		state.SelectVerb(Verb.Take);

		Assert.Equal(Verb.Take, state.SelectedVerb);
	}

	[Fact]
	public void SelectVerb_SameVerbAgain_DoesNotRaiseChanged()
	{
		var state = new AdventureState();
		state.SelectVerb(Verb.Talk);
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.SelectVerb(Verb.Talk);

		Assert.Equal(0, changedCount);
	}

	[Fact]
	public void SelectVerb_ClearsSelectedItem()
	{
		var state = new AdventureState();
		state.SelectItem(MakeItem());
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.SelectVerb(Verb.Look);

		Assert.Null(state.SelectedItem);
		Assert.Equal(Verb.Look, state.SelectedVerb);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void Say_SetsNarrationText_AndRaisesChanged()
	{
		var state = new AdventureState();
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.Say("Village Square.");

		Assert.Equal("Village Square.", state.NarrationText);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void Say_SameTextAgain_DoesNotRaiseChanged()
	{
		var state = new AdventureState();
		state.Say("Prompt");
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.Say("Prompt");

		Assert.Equal(0, changedCount);
	}

	[Fact]
	public void Verbs_AreInExpectedOrder()
	{
		Assert.Equal(
			new[] { Verb.Walk, Verb.Look, Verb.Take, Verb.Use, Verb.Talk },
			Enum.GetValues<Verb>());
	}

	[Fact]
	public void AddItem_AddsOnceAndRaisesChanged()
	{
		var state = new AdventureState();
		var item = MakeItem();
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		var added = state.AddItem(item);
		var addedAgain = state.AddItem(MakeItem());

		Assert.True(added);
		Assert.False(addedAgain);
		Assert.Single(state.Inventory);
		Assert.Same(item, state.Inventory[0]);
		Assert.True(state.HasItem("brass-key"));
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void HasItem_IsCaseInsensitive()
	{
		var state = new AdventureState();
		state.AddItem(MakeItem("brass-key", "Brass Key"));

		Assert.True(state.HasItem("BRASS-KEY"));
		Assert.False(state.HasItem("rope"));
	}

	[Fact]
	public void RemoveItem_RemovesAndClearsSelectedItem()
	{
		var state = new AdventureState();
		var item = MakeItem();
		state.AddItem(item);
		state.SelectItem(item);
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		var removed = state.RemoveItem("brass-key");

		Assert.True(removed);
		Assert.Empty(state.Inventory);
		Assert.Null(state.SelectedItem);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void RemoveItem_MissingItem_ReturnsFalse()
	{
		var state = new AdventureState();

		Assert.False(state.RemoveItem("missing"));
	}

	[Fact]
	public void SelectItem_SelectsItemClearsVerbAndRaisesChanged()
	{
		var state = new AdventureState();
		state.SelectVerb(Verb.Look);
		var item = MakeItem();
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.SelectItem(item);

		Assert.Same(item, state.SelectedItem);
		Assert.Null(state.SelectedVerb);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void SelectItem_SameItemAgain_DeselectsItem()
	{
		var state = new AdventureState();
		var item = MakeItem();
		state.SelectItem(item);
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.SelectItem(item);

		Assert.Null(state.SelectedItem);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void SelectItem_DifferentItem_ReplacesSelection()
	{
		var state = new AdventureState();
		state.SelectItem(MakeItem("key", "Key"));
		var other = MakeItem("rope", "Rope");

		state.SelectItem(other);

		Assert.Same(other, state.SelectedItem);
		Assert.Null(state.SelectedVerb);
	}

	[Fact]
	public void SetFlag_SetsAndClearsFlag()
	{
		var state = new AdventureState();
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		Assert.False(state.HasFlag("well.taken"));
		Assert.True(state.SetFlag("well.taken"));
		Assert.True(state.HasFlag("well.taken"));
		Assert.Equal(1, changedCount);

		Assert.False(state.SetFlag("well.taken"));
		Assert.Equal(1, changedCount);

		Assert.True(state.SetFlag("well.taken", false));
		Assert.False(state.HasFlag("well.taken"));
		Assert.Equal(2, changedCount);
	}

	[Fact]
	public void CompleteQuest_SetsCompletedQuestIdOnce()
	{
		var state = new AdventureState();
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		var completed = state.CompleteQuest("village-key");
		var completedAgain = state.CompleteQuest("other-quest");

		Assert.True(completed);
		Assert.False(completedAgain);
		Assert.Equal("village-key", state.CompletedQuestId);
		Assert.True(state.IsQuestCompleted);
		Assert.Equal(1, changedCount);
	}

	[Fact]
	public void Reset_ClearsAllState()
	{
		var state = new AdventureState();
		var item = MakeItem();
		state.Say("Village Square.");
		state.AddItem(item);
		state.SelectItem(item);
		state.SetFlag("well.taken");
		state.CompleteQuest("village-key");
		state.SetCharacter(Character.Create("Ada", new Archetype { Id = "warrior", Name = "Warrior" }));
		state.AddExperience(25);
		state.AddCoins(12);
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		state.Reset();

		Assert.Empty(state.Inventory);
		Assert.Null(state.SelectedItem);
		Assert.Null(state.SelectedVerb);
		Assert.Equal(string.Empty, state.NarrationText);
		Assert.False(state.HasFlag("well.taken"));
		Assert.False(state.IsQuestCompleted);
		Assert.Null(state.CompletedQuestId);
		Assert.Null(state.Character);
		Assert.Equal(0, state.Experience);
		Assert.Equal(0, state.Coins);
		Assert.Equal(1, changedCount);

		Assert.True(state.AddItem(item));
		Assert.True(state.SetFlag("well.taken"));
	}
}
