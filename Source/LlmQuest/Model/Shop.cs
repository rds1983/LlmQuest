namespace LlmQuest.Model;

public sealed class Shop
{
	public string Id { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;

	public List<ShopEntry> Stock { get; init; } = new();
}
