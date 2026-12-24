namespace LlmQuest.Model;

public static class ShopService
{
	public const int MaxInventoryItems = 6;

	public static ShopEntry? FindEntry(Shop shop, string itemId)
	{
		ArgumentNullException.ThrowIfNull(shop);
		if (string.IsNullOrWhiteSpace(itemId))
		{
			return null;
		}

		return shop.Stock.FirstOrDefault(entry =>
			string.Equals(entry.ItemId, itemId, StringComparison.OrdinalIgnoreCase));
	}

	public static bool CanBuy(Shop shop, ShopEntry entry, AdventureState state, IReadOnlyDictionary<string, Item> items)
	{
		ArgumentNullException.ThrowIfNull(shop);
		ArgumentNullException.ThrowIfNull(entry);
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(items);

		if (state.Character is null || !items.ContainsKey(entry.ItemId))
		{
			return false;
		}

		return !state.HasItem(entry.ItemId)
			&& state.Inventory.Count < MaxInventoryItems
			&& state.Coins >= entry.BuyPrice;
	}

	public static bool CanSell(Shop shop, string itemId, AdventureState state)
	{
		ArgumentNullException.ThrowIfNull(shop);
		ArgumentNullException.ThrowIfNull(state);

		var entry = FindEntry(shop, itemId);
		return entry is not null && entry.SellPrice > 0 && state.Character is not null && state.HasItem(itemId);
	}

	public static bool TryBuy(
		Shop shop,
		string itemId,
		AdventureState state,
		IReadOnlyDictionary<string, Item> items,
		out string message)
	{
		ArgumentNullException.ThrowIfNull(shop);
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(items);

		var entry = FindEntry(shop, itemId);
		if (entry is null)
		{
			message = "That item is not sold here.";
			return false;
		}

		if (!items.TryGetValue(entry.ItemId, out var item))
		{
			message = "That item is unavailable.";
			return false;
		}

		if (state.Character is null)
		{
			message = "A character is required to trade.";
			return false;
		}

		if (state.HasItem(item.Id))
		{
			message = "You already carry that item.";
			return false;
		}

		if (state.Inventory.Count >= MaxInventoryItems)
		{
			message = "Your inventory is full.";
			return false;
		}

		if (!state.SpendCoins(entry.BuyPrice))
		{
			message = "Not enough coins.";
			return false;
		}

		if (!state.AddItem(item))
		{
			state.AddCoins(entry.BuyPrice);
			message = "You already carry that item.";
			return false;
		}

		message = $"Bought {item.Name} for {entry.BuyPrice} coins.";
		return true;
	}

	public static bool TrySell(Shop shop, string itemId, AdventureState state, out string message)
	{
		ArgumentNullException.ThrowIfNull(shop);
		ArgumentNullException.ThrowIfNull(state);

		var entry = FindEntry(shop, itemId);
		if (entry is null || entry.SellPrice <= 0)
		{
			message = "That item cannot be sold here.";
			return false;
		}

		if (state.Character is null)
		{
			message = "A character is required to trade.";
			return false;
		}

		var item = state.Inventory.FirstOrDefault(inventoryItem =>
			string.Equals(inventoryItem.Id, entry.ItemId, StringComparison.OrdinalIgnoreCase));
		if (item is null)
		{
			message = "You do not carry that item.";
			return false;
		}

		if (!state.RemoveItem(item.Id))
		{
			message = "You do not carry that item.";
			return false;
		}

		state.AddCoins(entry.SellPrice);
		message = $"Sold {item.Name} for {entry.SellPrice} coins.";
		return true;
	}
}
