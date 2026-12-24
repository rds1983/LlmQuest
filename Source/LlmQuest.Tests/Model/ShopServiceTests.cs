using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class ShopServiceTests
{
	private static readonly DateTimeOffset FixedTime = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

	private static Character MakeCharacter()
	{
		return Character.Create("Aria", new Archetype
		{
			Id = "mage",
			Name = "Mage",
			Attributes = new CharacterAttributes
			{
				Strength = 7,
				Agility = 9,
				Intelligence = 15,
				Vitality = 9,
				Charisma = 11,
			},
			Skills = new CharacterSkills { Combat = 3, Magic = 14, Stealth = 3, Lockpicking = 5 },
		});
	}

	private static Dictionary<string, Item> MakeItems()
	{
		return new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase)
		{
			["healing-herb"] = new Item { Id = "healing-herb", Name = "Healing Herb", CombatHeal = 15 },
			["trail-ration"] = new Item { Id = "trail-ration", Name = "Trail Ration", CombatHeal = 8 },
			["lucky-charm"] = new Item { Id = "lucky-charm", Name = "Lucky Charm" },
			["brass-key"] = new Item { Id = "brass-key", Name = "Brass Key" },
		};
	}

	private static Shop MakeShop()
	{
		return new Shop
		{
			Id = "market",
			Name = "Market",
			Description = "Wares.",
			Stock = new List<ShopEntry>
			{
				new() { ItemId = "healing-herb", BuyPrice = 8, SellPrice = 3 },
				new() { ItemId = "trail-ration", BuyPrice = 5, SellPrice = 2 },
				new() { ItemId = "lucky-charm", BuyPrice = 20, SellPrice = 8 },
			},
		};
	}

	private static AdventureState MakeState(int coins = 0, params string[] itemIds)
	{
		var items = MakeItems();
		var state = new AdventureState();
		state.SetCharacter(MakeCharacter());
		foreach (var itemId in itemIds)
		{
			state.AddItem(items[itemId]);
		}

		if (coins > 0)
		{
			state.AddCoins(coins);
		}

		return state;
	}

	[Fact]
	public void FindEntry_MatchesCaseInsensitively()
	{
		var shop = MakeShop();

		Assert.Equal("healing-herb", ShopService.FindEntry(shop, "HEALING-HERB")?.ItemId);
		Assert.Null(ShopService.FindEntry(shop, "missing"));
		Assert.Null(ShopService.FindEntry(shop, string.Empty));
	}

	[Fact]
	public void CanBuy_ReflectsStockOwnershipCapacityAndCoins()
	{
		var shop = MakeShop();
		var items = MakeItems();
		var entry = ShopService.FindEntry(shop, "trail-ration")!;
		var state = MakeState(coins: 5);

		Assert.True(ShopService.CanBuy(shop, entry, state, items));

		var owned = MakeState(coins: 5, "trail-ration");
		Assert.False(ShopService.CanBuy(shop, entry, owned, items));

		var poor = MakeState(coins: 4);
		Assert.False(ShopService.CanBuy(shop, entry, poor, items));

		var full = MakeState(coins: 50, "healing-herb", "trail-ration", "lucky-charm", "brass-key");
		while (full.Inventory.Count < ShopService.MaxInventoryItems)
		{
			full.AddItem(new Item { Id = $"filler-{full.Inventory.Count}", Name = $"Filler {full.Inventory.Count}" });
		}

		Assert.Equal(ShopService.MaxInventoryItems, full.Inventory.Count);
		Assert.False(ShopService.CanBuy(shop, entry, full, items));

		Assert.False(ShopService.CanBuy(shop, entry, new AdventureState(), items));
		Assert.False(ShopService.CanBuy(shop, new ShopEntry { ItemId = "missing", BuyPrice = 1 }, state, items));
	}

	[Fact]
	public void CanSell_RequiresOwnedItemWithSellPrice()
	{
		var shop = MakeShop();
		var state = MakeState(itemIds: new[] { "healing-herb", "brass-key" });

		Assert.True(ShopService.CanSell(shop, "healing-herb", state));
		Assert.False(ShopService.CanSell(shop, "brass-key", state));
		Assert.False(ShopService.CanSell(shop, "trail-ration", state));
		Assert.False(ShopService.CanSell(shop, "healing-herb", new AdventureState()));
	}

	[Fact]
	public void TryBuy_Success_SpendsCoinsAndAddsItem()
	{
		var shop = MakeShop();
		var items = MakeItems();
		var state = MakeState(coins: 10);
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		Assert.True(ShopService.TryBuy(shop, "trail-ration", state, items, out var message));

		Assert.Equal("Bought Trail Ration for 5 coins.", message);
		Assert.Equal(5, state.Coins);
		Assert.True(state.HasItem("trail-ration"));
		Assert.True(changedCount >= 2);
	}

	[Fact]
	public void TryBuy_DuplicateItem_FailsWithoutCharging()
	{
		var shop = MakeShop();
		var items = MakeItems();
		var state = MakeState(coins: 20, "healing-herb");

		Assert.False(ShopService.TryBuy(shop, "healing-herb", state, items, out var message));

		Assert.Contains("already carry", message, StringComparison.OrdinalIgnoreCase);
		Assert.Equal(20, state.Coins);
		Assert.Single(state.Inventory);
	}

	[Fact]
	public void TryBuy_InsufficientCoins_FailsWithoutAddingItem()
	{
		var shop = MakeShop();
		var items = MakeItems();
		var state = MakeState(coins: 7);

		Assert.False(ShopService.TryBuy(shop, "healing-herb", state, items, out var message));

		Assert.Contains("Not enough coins", message, StringComparison.OrdinalIgnoreCase);
		Assert.Equal(7, state.Coins);
		Assert.False(state.HasItem("healing-herb"));
	}

	[Fact]
	public void TryBuy_FullInventoryOrUnknownStockOrMissingCharacter_Fails()
	{
		var shop = MakeShop();
		var items = MakeItems();
		var full = MakeState(coins: 100, "healing-herb", "lucky-charm", "brass-key");
		while (full.Inventory.Count < ShopService.MaxInventoryItems)
		{
			full.AddItem(new Item { Id = $"filler-{full.Inventory.Count}", Name = $"Filler {full.Inventory.Count}" });
		}

		Assert.False(ShopService.TryBuy(shop, "trail-ration", full, items, out var fullMessage));
		Assert.Contains("full", fullMessage, StringComparison.OrdinalIgnoreCase);
		Assert.Equal(100, full.Coins);

		var state = MakeState(coins: 100);
		Assert.False(ShopService.TryBuy(shop, "brass-key", state, items, out var stockMessage));
		Assert.Contains("not sold", stockMessage, StringComparison.OrdinalIgnoreCase);
		Assert.False(ShopService.TryBuy(shop, "missing", state, items, out _));
		Assert.False(ShopService.TryBuy(shop, string.Empty, state, items, out _));

		Assert.False(ShopService.TryBuy(shop, "trail-ration", new AdventureState(), items, out var characterMessage));
		Assert.Contains("character", characterMessage, StringComparison.OrdinalIgnoreCase);

		var noItemCatalog = new Dictionary<string, Item>();
		Assert.False(ShopService.TryBuy(shop, "trail-ration", state, noItemCatalog, out var unavailableMessage));
		Assert.Contains("unavailable", unavailableMessage, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void TrySell_Success_RemovesItemAndAddsCoins()
	{
		var shop = MakeShop();
		var state = MakeState(coins: 1, "healing-herb");
		var changedCount = 0;
		state.Changed += (_, _) => changedCount++;

		Assert.True(ShopService.TrySell(shop, "healing-herb", state, out var message));

		Assert.Equal("Sold Healing Herb for 3 coins.", message);
		Assert.Equal(4, state.Coins);
		Assert.False(state.HasItem("healing-herb"));
		Assert.True(changedCount >= 2);
	}

	[Fact]
	public void TrySell_NotOwnedUnsellableOrZeroPriceItem_Fails()
	{
		var shop = MakeShop();
		var state = MakeState(itemIds: "brass-key");

		Assert.False(ShopService.TrySell(shop, "healing-herb", state, out var notOwned));
		Assert.Contains("do not carry", notOwned, StringComparison.OrdinalIgnoreCase);
		Assert.False(ShopService.TrySell(shop, "brass-key", state, out var unsellable));
		Assert.Contains("cannot be sold", unsellable, StringComparison.OrdinalIgnoreCase);
		Assert.True(state.HasItem("brass-key"));
		Assert.Equal(0, state.Coins);

		var zeroSellShop = new Shop
		{
			Id = "zero",
			Name = "Zero",
			Description = "D.",
			Stock = new List<ShopEntry>
			{
				new() { ItemId = "healing-herb", BuyPrice = 5, SellPrice = 0 },
			},
		};
		var herbState = MakeState(itemIds: "healing-herb");
		Assert.False(ShopService.TrySell(zeroSellShop, "healing-herb", herbState, out _));
		Assert.True(herbState.HasItem("healing-herb"));

		Assert.False(ShopService.TrySell(shop, "healing-herb", new AdventureState(), out var noCharacter));
		Assert.Contains("character", noCharacter, StringComparison.OrdinalIgnoreCase);
		Assert.False(ShopService.TrySell(shop, string.Empty, state, out _));
	}

	[Fact]
	public void BuyAndSell_StateRoundTripsThroughSaveCodec()
	{
		var shop = MakeShop();
		var items = MakeItems();
		var state = MakeState(coins: 18);
		Assert.True(ShopService.TryBuy(shop, "trail-ration", state, items, out _));
		Assert.True(ShopService.TryBuy(shop, "healing-herb", state, items, out _));
		Assert.True(ShopService.TrySell(shop, "healing-herb", state, out _));
		Assert.Equal(8, state.Coins);

		var save = new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = FixedTime,
			Character = state.Character,
			Health = state.Health,
			Mana = state.Mana,
			Experience = state.Experience,
			Coins = state.Coins,
			UnspentPoints = state.UnspentPoints,
			LocationId = "village-square",
			HeroX = 100f,
			HeroY = 200f,
			Inventory = state.Inventory.Select(item => item.Id).ToList(),
			KnownSpells = state.Spells.Select(spell => spell.Id).ToList(),
			Flags = state.Flags.OrderBy(flag => flag, StringComparer.OrdinalIgnoreCase).ToList(),
			Mode = GameMode.Playing,
			Narration = "Traded.",
		};

		var loaded = SaveCodec.Deserialize(SaveCodec.Serialize(save));

		Assert.Equal(8, loaded.Coins);
		Assert.Equal(new[] { "trail-ration" }, loaded.Inventory);
	}
}
