namespace LlmQuest.Model;

public sealed class Quest
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string TargetHotspotId { get; init; } = string.Empty;

    public string RequiredItemId { get; init; } = string.Empty;

    public string VictoryText { get; init; } = string.Empty;

    public bool Matches(string itemId, string hotspotId)
    {
        return string.Equals(RequiredItemId, itemId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(TargetHotspotId, hotspotId, StringComparison.OrdinalIgnoreCase);
    }
}
