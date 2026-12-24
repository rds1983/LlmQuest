namespace LlmQuest.Model;

public sealed class ShopEntry
{
	public string ItemId { get; init; } = string.Empty;

	public int BuyPrice { get; init; }

	public int SellPrice { get; init; }
}
