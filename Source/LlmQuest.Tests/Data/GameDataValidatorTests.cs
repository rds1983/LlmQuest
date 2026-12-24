using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class GameDataValidatorTests
{
	private static Item MakeItem(string id = "brass-key", string name = "Brass Key")
	{
		return new Item { Id = id, Name = name };
	}

	private static RuleCondition VerbCondition(Verb verb) => new() { Type = ConditionKind.Verb, Verb = verb };

	private static RuleCondition SelectedItemCondition(string itemId) =>
		new() { Type = ConditionKind.SelectedItem, ItemId = itemId };

	private static RuleCondition HasItemCondition(string itemId) =>
		new() { Type = ConditionKind.HasItem, ItemId = itemId };

	private static RuleEffect SayEffect(string text) => new() { Type = EffectKind.Say, Text = text };

	private static RuleEffect GiveItemEffect(string itemId) =>
		new() { Type = EffectKind.GiveItem, ItemId = itemId };

	private static RuleEffect TakeItemEffect(string itemId) =>
		new() { Type = EffectKind.TakeItem, ItemId = itemId };

	private static RuleEffect CompleteQuestEffect(string questId) =>
		new() { Type = EffectKind.CompleteQuest, QuestId = questId };

	private static RuleEffect GoToLocationEffect(string locationId) =>
		new() { Type = EffectKind.GoToLocation, LocationId = locationId };

	private static InteractionRule MakeRule(IEnumerable<RuleCondition> conditions, IEnumerable<RuleEffect> effects)
	{
		return new InteractionRule
		{
			Conditions = conditions.ToList(),
			Effects = effects.ToList(),
		};
	}

	private static Hotspot MakeHotspot(string id = "well", params InteractionRule[] rules)
	{
		return new Hotspot
		{
			Id = id,
			Name = id,
			X = 0,
			Y = 0,
			Width = 10,
			Height = 10,
			Interactions = rules.ToList(),
		};
	}

	private static Location MakeLocation(string id = "village", params Hotspot[] hotspots)
	{
		return new Location
		{
			Id = id,
			Name = id,
			Background = "Images/village.png",
			Hotspots = hotspots.ToList(),
		};
	}

	private static Quest MakeQuest(string id = "village-key")
	{
		return new Quest
		{
			Id = id,
			Name = "The Cottage Key",
			VictoryText = "Done.",
		};
	}

	[Fact]
	public void Validate_ValidData_DoesNotThrow()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(
					new RuleCondition[] { SelectedItemCondition("brass-key"), HasItemCondition("brass-key") },
					new RuleEffect[]
					{
						SayEffect("Done."),
						GiveItemEffect("brass-key"),
						TakeItemEffect("brass-key"),
						CompleteQuestEffect("village-key"),
					})));
		var secondLocation = MakeLocation(
			"cellar",
			MakeHotspot(
				"door",
				MakeRule(new RuleCondition[] { VerbCondition(Verb.Walk) }, new RuleEffect[] { GoToLocationEffect("village") })));

		GameDataValidator.Validate(
			new[] { location, secondLocation },
			new[] { MakeItem() },
			new[] { MakeQuest() });
	}

	[Fact]
	public void Validate_ConditionUnknownItem_ThrowsInvalidDataException()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(new RuleCondition[] { SelectedItemCondition("missing-item") }, new RuleEffect[] { SayEffect("Hi.") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

		Assert.Contains("well", ex.Message);
		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void Validate_HasItemConditionUnknownItem_ThrowsInvalidDataException()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(new RuleCondition[] { HasItemCondition("missing-item") }, new RuleEffect[] { SayEffect("Hi.") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

		Assert.Contains("missing-item", ex.Message);
	}

	[Theory]
	[InlineData(EffectKind.GiveItem)]
	[InlineData(EffectKind.TakeItem)]
	public void Validate_ItemEffectUnknownItem_ThrowsInvalidDataException(EffectKind effectKind)
	{
		var effect = new RuleEffect { Type = effectKind, ItemId = "missing-item" };
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(new RuleCondition[] { VerbCondition(Verb.Take) }, new RuleEffect[] { effect })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void Validate_CompleteQuestUnknownQuest_ThrowsInvalidDataException()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Use) },
					new RuleEffect[] { CompleteQuestEffect("missing-quest") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

		Assert.Contains("missing-quest", ex.Message);
	}

	[Fact]
	public void Validate_GoToLocationUnknownLocation_ThrowsInvalidDataException()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Walk) },
					new RuleEffect[] { GoToLocationEffect("missing-location") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(new[] { location }, new[] { MakeItem() }, new[] { MakeQuest() }));

		Assert.Contains("missing-location", ex.Message);
	}

	[Fact]
	public void Validate_StartDialogueUnknownDialogue_ThrowsInvalidDataException()
	{
		var startDialogue = new RuleEffect { Type = EffectKind.StartDialogue, DialogueId = "missing-dialogue" };
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"spirit",
				MakeRule(new RuleCondition[] { VerbCondition(Verb.Talk) }, new RuleEffect[] { startDialogue })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { location },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>()));

		Assert.Contains("missing-dialogue", ex.Message);
	}

	[Fact]
	public void Validate_StartDialogueKnownDialogue_DoesNotThrow()
	{
		var dialogue = new Dialogue
		{
			Id = "hearth-spirit",
			Start = "greeting",
			Nodes = new List<DialogueNode>
			{
				new()
				{
					Id = "greeting",
					Speaker = "Hearth Spirit",
					Text = "Hello.",
					Choices = new List<DialogueChoice> { new() { Text = "Bye" } },
				},
			},
		};
		var startDialogue = new RuleEffect { Type = EffectKind.StartDialogue, DialogueId = "hearth-spirit" };
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"hearth",
				MakeRule(new RuleCondition[] { VerbCondition(Verb.Talk) }, new RuleEffect[] { startDialogue })));

		GameDataValidator.Validate(
			new[] { location },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			new[] { dialogue });
	}

	[Fact]
	public void Validate_DialogueNodeEffectUnknownItem_ThrowsInvalidDataException()
	{
		var dialogue = new Dialogue
		{
			Id = "d",
			Start = "a",
			Nodes = new List<DialogueNode>
			{
				new()
				{
					Id = "a",
					Speaker = "S",
					Text = "Hi.",
					Effects = new List<RuleEffect> { GiveItemEffect("missing-item") },
					Choices = new List<DialogueChoice> { new() { Text = "Bye" } },
				},
			},
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { MakeLocation("village") },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				new[] { dialogue }));

		Assert.Contains("d", ex.Message);
		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void Validate_DialogueChoiceConditionUnknownItem_ThrowsInvalidDataException()
	{
		var dialogue = new Dialogue
		{
			Id = "d",
			Start = "a",
			Nodes = new List<DialogueNode>
			{
				new()
				{
					Id = "a",
					Speaker = "S",
					Text = "Hi.",
					Choices = new List<DialogueChoice>
					{
						new()
						{
							Text = "Key",
							Conditions = new List<RuleCondition> { HasItemCondition("missing-item") },
						},
					},
				},
			},
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { MakeLocation("village") },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				new[] { dialogue }));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void Validate_LocationMusicKnown_DoesNotThrow()
	{
		var location = MakeLocationWithAudio("village", "Music/village-square.wav");

		GameDataValidator.Validate(
			new[] { location },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			MakeAudioCatalog());
	}

	[Fact]
	public void Validate_LocationMusicUnknown_ThrowsInvalidDataException()
	{
		var location = MakeLocationWithAudio("village", "Music/missing.wav");

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { location },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				MakeAudioCatalog()));

		Assert.Contains("missing.wav", ex.Message);
	}

	[Fact]
	public void Validate_PlaySoundKnown_DoesNotThrow()
	{
		var location = MakeLocationWithAudio(
			"village",
			null,
			MakeHotspot(
				"well",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Take) },
					new RuleEffect[] { PlaySoundEffect("pickup") })));

		GameDataValidator.Validate(
			new[] { location },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			MakeAudioCatalog());
	}

	[Fact]
	public void Validate_PlaySoundUnknown_ThrowsInvalidDataException()
	{
		var location = MakeLocationWithAudio(
			"village",
			null,
			MakeHotspot(
				"well",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Take) },
					new RuleEffect[] { PlaySoundEffect("missing-sound") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { location },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				MakeAudioCatalog()));

		Assert.Contains("missing-sound", ex.Message);
	}

	[Fact]
	public void Validate_DialogueNodePlaySoundUnknown_ThrowsInvalidDataException()
	{
		var dialogue = new Dialogue
		{
			Id = "d",
			Start = "a",
			Nodes = new List<DialogueNode>
			{
				new()
				{
					Id = "a",
					Speaker = "S",
					Text = "Hi.",
					Effects = new List<RuleEffect> { PlaySoundEffect("missing-sound") },
					Choices = new List<DialogueChoice> { new() { Text = "Bye" } },
				},
			},
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { MakeLocation("village") },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				new[] { dialogue },
				MakeAudioCatalog()));

		Assert.Contains("missing-sound", ex.Message);
	}

	[Fact]
	public void Validate_DialogueValidReferences_DoesNotThrow()
	{
		var dialogue = new Dialogue
		{
			Id = "d",
			Start = "a",
			Nodes = new List<DialogueNode>
			{
				new()
				{
					Id = "a",
					Speaker = "S",
					Text = "Hi.",
					Effects = new List<RuleEffect>
					{
						GiveItemEffect("brass-key"),
						CompleteQuestEffect("village-key"),
						GoToLocationEffect("village"),
					},
					Choices = new List<DialogueChoice>
					{
						new()
						{
							Text = "More",
							Conditions = new List<RuleCondition> { HasItemCondition("brass-key") },
							Effects = new List<RuleEffect>
							{
								new() { Type = EffectKind.SetFlag, FlagId = "spoken" },
							},
						},
					},
				},
			},
		};

		GameDataValidator.Validate(
			new[] { MakeLocation("village") },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			new[] { dialogue });
	}

	[Fact]
	public void Validate_QuestObjectiveUnknownItem_ThrowsInvalidDataException()
	{
		var quest = new Quest
		{
			Id = "village-key",
			Name = "The Cottage Key",
			VictoryText = "Done.",
			Objectives = new List<QuestObjective>
			{
				new()
				{
					Id = "find-key",
					Text = "Find the key.",
					Conditions = new List<RuleCondition> { HasItemCondition("missing-item") },
				},
			},
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { MakeLocation("village") },
				new[] { MakeItem() },
				new[] { quest }));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void Validate_QuestObjectiveKnownItem_DoesNotThrow()
	{
		var quest = new Quest
		{
			Id = "village-key",
			Name = "The Cottage Key",
			VictoryText = "Done.",
			Objectives = new List<QuestObjective>
			{
				new()
				{
					Id = "find-key",
					Text = "Find the key.",
					Conditions = new List<RuleCondition> { HasItemCondition("brass-key") },
				},
			},
		};

		GameDataValidator.Validate(
			new[] { MakeLocation("village") },
			new[] { MakeItem() },
			new[] { quest });
	}

	[Fact]
	public void Validate_StartCombatKnownMonster_DoesNotThrow()
	{
		var location = MakeLocation(
			"forest",
			MakeHotspot(
				"rocks",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Talk) },
					new RuleEffect[] { StartCombatEffect("moss-golem") })));

		GameDataValidator.Validate(
			new[] { location },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			null,
			new[] { MakeMonster("moss-golem") });
	}

	[Fact]
	public void Validate_StartCombatUnknownMonster_ThrowsInvalidDataException()
	{
		var location = MakeLocation(
			"forest",
			MakeHotspot(
				"rocks",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Talk) },
					new RuleEffect[] { StartCombatEffect("missing-monster") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { location },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				null,
				new[] { MakeMonster("moss-golem") }));

		Assert.Contains("missing-monster", ex.Message);
	}

	[Fact]
	public void Validate_EncounterKnownMonster_DoesNotThrow()
	{
		var location = MakeEncounterLocation("forest-wolf");

		GameDataValidator.Validate(
			new[] { location },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			null,
			new[] { MakeMonster("forest-wolf") });
	}

	[Fact]
	public void Validate_EncounterUnknownMonster_ThrowsInvalidDataException()
	{
		var location = MakeEncounterLocation("missing-beast");

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { location },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				null,
				new[] { MakeMonster("forest-wolf") }));

		Assert.Contains("missing-beast", ex.Message);
	}

	private static Location MakeEncounterLocation(string monsterId)
	{
		return new Location
		{
			Id = "forest",
			Name = "Forest",
			Background = "Images/forest.png",
			Encounters = new List<LocationEncounter>
			{
				new()
				{
					Trigger = EncounterTrigger.Enter,
					Chance = 50,
					Monsters = new List<EncounterEntry>
					{
						new() { MonsterId = monsterId, Weight = 1 },
					},
				},
			},
		};
	}

	[Fact]
	public void Validate_LearnSpellKnownSpell_DoesNotThrow()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Use) },
					new RuleEffect[] { LearnSpellEffect("glow") })));

		GameDataValidator.Validate(
			new[] { location },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			null,
			null,
			new[] { MakeSpell("glow") },
			null);
	}

	[Fact]
	public void Validate_LearnSpellUnknownSpell_ThrowsInvalidDataException()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"well",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Use) },
					new RuleEffect[] { LearnSpellEffect("missing-spell") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { location },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				null,
				null,
				new[] { MakeSpell("glow") },
				null));

		Assert.Contains("missing-spell", ex.Message);
	}

	[Fact]
	public void Validate_SpellExplorationEffectReferences_AreChecked()
	{
		var spell = new Spell
		{
			Id = "wish",
			Name = "Wish",
			Description = "Creates an item.",
			ManaCost = 5,
			ExplorationEffects = new List<RuleEffect>
			{
				new() { Type = EffectKind.GiveItem, ItemId = "missing-item" },
			},
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				Array.Empty<Location>(),
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				null,
				null,
				new[] { spell },
				null));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void Validate_ArchetypeStartingSpells_AreChecked()
	{
		var archetype = new Archetype
		{
			Id = "mage",
			Name = "Mage",
			Description = "Spellcaster.",
			Attributes = new CharacterAttributes { Strength = 1, Agility = 1, Intelligence = 1, Vitality = 1, Charisma = 1 },
			Skills = new CharacterSkills { Combat = 1, Magic = 1, Stealth = 1, Lockpicking = 1 },
			Spells = new List<string> { "spark" },
		};

		GameDataValidator.Validate(
			Array.Empty<Location>(),
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			null,
			null,
			new[] { MakeSpell("spark") },
			new[] { archetype });

		archetype = new Archetype
		{
			Id = "mage",
			Name = "Mage",
			Description = "Spellcaster.",
			Attributes = archetype.Attributes,
			Skills = archetype.Skills,
			Spells = new List<string> { "missing-spell" },
		};

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				Array.Empty<Location>(),
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				null,
				null,
				new[] { MakeSpell("spark") },
				new[] { archetype }));

		Assert.Contains("missing-spell", ex.Message);
	}

	[Fact]
	public void Validate_ShopStockKnownItem_DoesNotThrow()
	{
		var shop = MakeShop("market", "brass-key");
		GameDataValidator.Validate(
			Array.Empty<Location>(),
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			shops: new[] { shop });
	}

	[Fact]
	public void Validate_ShopStockUnknownItem_ThrowsInvalidDataException()
	{
		var shop = MakeShop("market", "missing-item");

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				Array.Empty<Location>(),
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				shops: new[] { shop }));

		Assert.Contains("missing-item", ex.Message);
	}

	[Fact]
	public void Validate_OpenShopKnownAndUnknownShop()
	{
		var location = MakeLocation(
			"village",
			MakeHotspot(
				"merchant",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Talk) },
					new RuleEffect[] { OpenShopEffect("market") })));

		GameDataValidator.Validate(
			new[] { location },
			new[] { MakeItem() },
			new[] { MakeQuest() },
			Array.Empty<Dialogue>(),
			shops: new[] { MakeShop("market", "brass-key") });

		location = MakeLocation(
			"village",
			MakeHotspot(
				"merchant",
				MakeRule(
					new RuleCondition[] { VerbCondition(Verb.Talk) },
					new RuleEffect[] { OpenShopEffect("missing-shop") })));

		var ex = Assert.Throws<InvalidDataException>(() =>
			GameDataValidator.Validate(
				new[] { location },
				new[] { MakeItem() },
				new[] { MakeQuest() },
				Array.Empty<Dialogue>(),
				shops: new[] { MakeShop("market", "brass-key") }));

		Assert.Contains("missing-shop", ex.Message);
	}

	private static RuleEffect OpenShopEffect(string shopId) =>
		new() { Type = EffectKind.OpenShop, ShopId = shopId };

	private static Shop MakeShop(string id, string itemId)
	{
		return new Shop
		{
			Id = id,
			Name = id,
			Description = "Shop.",
			Stock = new List<ShopEntry>
			{
				new() { ItemId = itemId, BuyPrice = 5, SellPrice = 2 },
			},
		};
	}

	private static RuleEffect LearnSpellEffect(string spellId) =>
		new() { Type = EffectKind.LearnSpell, SpellId = spellId };

	private static Spell MakeSpell(string id)
	{
		return new Spell
		{
			Id = id,
			Name = id,
			Description = "Spell.",
			ManaCost = 5,
			CombatEffect = SpellCombatEffect.Damage,
			CombatPower = 1,
		};
	}

	private static RuleEffect StartCombatEffect(string monsterId) =>
		new() { Type = EffectKind.StartCombat, MonsterId = monsterId };

	private static Monster MakeMonster(string id = "moss-golem")
	{
		return new Monster
		{
			Id = id,
			Name = id,
			Description = "Monster.",
			MaxHealth = 10,
			Attack = 2,
			Defense = 0,
			Speed = 1,
			RewardXp = 1,
			RewardCoins = 1,
		};
	}

	private static AudioCatalog MakeAudioCatalog()
	{
		return new AudioCatalog(new[] { "Music/village-square.wav" }, new[] { "pickup" });
	}

	private static RuleEffect PlaySoundEffect(string soundId) =>
		new() { Type = EffectKind.PlaySound, SoundId = soundId };

	private static Location MakeLocationWithAudio(string id, string? music, params Hotspot[] hotspots)
	{
		return new Location
		{
			Id = id,
			Name = id,
			Background = "Images/village.png",
			Music = music,
			Hotspots = hotspots.ToList(),
		};
	}
}
