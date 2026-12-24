using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class AdventureContentTests
{
	private static readonly string TestDataDirectory = Path.Combine(AppContext.BaseDirectory, "TestData");

	private static string CategoryDirectory(string category)
	{
		return Path.Combine(TestDataDirectory, "GameJson", category);
	}

	[Fact]
	public void ShippedAdventure_LoadsAndPassesFullCrossReferenceValidation()
	{
		var locations = LocationLoader.LoadDirectory(CategoryDirectory("Locations"));
		var items = ItemLoader.LoadDirectory(CategoryDirectory("Items"));
		var quests = QuestLoader.LoadDirectory(CategoryDirectory("Quests"));
		var dialogues = DialogueLoader.LoadDirectory(CategoryDirectory("Dialogues"));
		var archetypes = ArchetypeLoader.LoadDirectory(CategoryDirectory("Archetypes"));
		var monsters = MonsterLoader.LoadDirectory(CategoryDirectory("Monsters"));
		var spells = SpellLoader.LoadDirectory(CategoryDirectory("Spells"));
		var shops = ShopLoader.LoadDirectory(CategoryDirectory("Shops"));

		GameDataValidator.Validate(locations, items, quests, dialogues, null, monsters, spells, archetypes, shops);

		Assert.True(locations.Count >= 3);
		Assert.Contains(locations, location => location.Id == "village-square");
		Assert.Contains(locations, location => location.Id == "forest-path");
		Assert.Contains(locations, location => location.Id == "cottage-interior");
		Assert.Contains(dialogues, dialogue => dialogue.Id == "hearth-spirit");
		Assert.Contains(dialogues, dialogue => dialogue.Id == "forest-guide");
		Assert.Contains(shops, shop => shop.Id == "village-market");
	}

	[Fact]
	public void ShippedQuest_IsMultiStepAndGatedByKeyGuardianCottageAndBlessing()
	{
		var quest = QuestLoader.LoadDirectory(CategoryDirectory("Quests")).Single(q => q.Id == "village-key");

		Assert.Equal("The Hearth's Welcome", quest.Name);
		Assert.Contains("The End", quest.VictoryText, StringComparison.OrdinalIgnoreCase);
		Assert.True(quest.Objectives.Count >= 4);
		Assert.Contains(quest.Objectives, objective => objective.Id == "find-brass-key"
			&& objective.Conditions.Any(c => c.Type == ConditionKind.HasItem && c.ItemId == "brass-key"));
		Assert.Contains(quest.Objectives, objective => objective.Id == "defeat-moss-golem"
			&& objective.Conditions.Any(c => c.Type == ConditionKind.Flag && c.FlagId == "moss-golem-defeated" && c.Value == true));
		Assert.Contains(quest.Objectives, objective => objective.Id == "unlock-cottage"
			&& objective.Conditions.Any(c => c.Type == ConditionKind.Flag && c.FlagId == "cottage-unlocked" && c.Value == true));
		Assert.Contains(quest.Objectives, objective => objective.Id == "receive-hearth-blessing"
			&& objective.Conditions.Any(c => c.Type == ConditionKind.Flag && c.FlagId == "hearth-blessing" && c.Value == true));
	}

	[Fact]
	public void ShippedAdventure_HasGuideNpcGatedGuardianAndVillageInteractions()
	{
		var locations = LocationLoader.LoadDirectory(CategoryDirectory("Locations"));
		var dialogues = DialogueLoader.LoadDirectory(CategoryDirectory("Dialogues"));
		var forest = locations.Single(location => location.Id == "forest-path");
		var village = locations.Single(location => location.Id == "village-square");

		var guide = forest.Hotspots.Single(hotspot => hotspot.Id == "guide");
		var guideTalk = guide.Interactions.Single(rule =>
			rule.Conditions.Any(c => c.Type == ConditionKind.Verb && c.Verb == Verb.Talk));
		Assert.Contains(guideTalk.Effects, e => e.Type == EffectKind.StartDialogue && e.DialogueId == "forest-guide");
		var guideDialogue = dialogues.Single(d => d.Id == "forest-guide");
		var guideGreeting = guideDialogue.Nodes.Single(node => node.Id == "greeting");
		Assert.True(guideGreeting.Choices.Count >= 4);

		var rocks = forest.Hotspots.Single(hotspot => hotspot.Id == "rocks");
		var wakeRule = rocks.Interactions.First(rule =>
			rule.Conditions.Any(c => c.Type == ConditionKind.Verb && c.Verb == Verb.Talk));
		Assert.Contains(wakeRule.Conditions, c => c.Type == ConditionKind.Flag && c.FlagId == "moss-golem-defeated" && c.Value == false);
		Assert.Contains(wakeRule.Effects, e => e.Type == EffectKind.StartCombat && e.MonsterId == "moss-golem");
		Assert.Contains(rocks.Interactions, rule =>
			rule.Conditions.Any(c => c.Type == ConditionKind.Flag && c.FlagId == "moss-golem-defeated" && c.Value == true)
			&& rule.Effects.All(e => e.Type != EffectKind.StartCombat));

		var merchant = village.Hotspots.Single(hotspot => hotspot.Id == "merchant");
		Assert.Contains(merchant.Interactions, rule =>
			rule.Effects.Any(e => e.Type == EffectKind.OpenShop && e.ShopId == "village-market"));

		var well = village.Hotspots.Single(hotspot => hotspot.Id == "well");
		Assert.Contains(well.Interactions, rule =>
			rule.Effects.Any(e => e.Type == EffectKind.LearnSpell && e.SpellId == "glow")
			&& rule.Effects.Any(e => e.Type == EffectKind.LearnSpell && e.SpellId == "firebolt"));

		var cottage = village.Hotspots.Single(hotspot => hotspot.Id == "cottage");
		Assert.DoesNotContain(cottage.Interactions, rule =>
			rule.Conditions.Any(c => c.Type == ConditionKind.SelectedItem && c.ItemId == "brass-key")
			&& rule.Effects.Any(e => e.Type == EffectKind.CompleteQuest));
	}

	[Fact]
	public void ShippedItems_HaveIconsAndFilesExist()
	{
		var items = ItemLoader.LoadDirectory(CategoryDirectory("Items"));

		Assert.All(items, item => Assert.False(string.IsNullOrWhiteSpace(item.Icon)));
		Assert.Equal("Images/Items/healing-herb.png", items.Single(item => item.Id == "healing-herb").Icon);
		Assert.Equal("Images/Items/trail-ration.png", items.Single(item => item.Id == "trail-ration").Icon);
		Assert.Equal("Images/Items/lucky-charm.png", items.Single(item => item.Id == "lucky-charm").Icon);

		foreach (var item in items)
		{
			var path = Path.Combine(
				TestDataDirectory,
				"Binary",
				item.Icon.Replace('/', Path.DirectorySeparatorChar));
			Assert.True(File.Exists(path), $"Missing icon file for item '{item.Id}': '{path}'.");
			var bytes = File.ReadAllBytes(path);
			Assert.True(
				bytes.Length > 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
				$"Item icon '{item.Id}' must be a PNG.");
		}
	}

	[Fact]
	public void ShippedHearthDialogue_ProvidesGuardianGatedEnding()
	{
		var golem = MonsterLoader.LoadDirectory(CategoryDirectory("Monsters")).Single(monster => monster.Id == "moss-golem");
		Assert.Equal("moss-golem-defeated", golem.VictoryFlag);

		var hearth = DialogueLoader.LoadDirectory(CategoryDirectory("Dialogues")).Single(dialogue => dialogue.Id == "hearth-spirit");
		var greeting = hearth.Nodes.Single(node => node.Id == "greeting");
		var ending = greeting.Choices.Single(choice =>
			choice.Effects.Any(effect => effect.Type == EffectKind.CompleteQuest && effect.QuestId == "village-key"));

		Assert.Null(ending.Next);
		Assert.Contains(ending.Conditions, c => c.Type == ConditionKind.Flag && c.FlagId == "moss-golem-defeated" && c.Value == true);
		Assert.Contains(ending.Conditions, c => c.Type == ConditionKind.Flag && c.FlagId == "cottage-unlocked" && c.Value == true);
		Assert.Contains(ending.Effects, e => e.Type == EffectKind.SetFlag && e.FlagId == "hearth-blessing");
	}
}
