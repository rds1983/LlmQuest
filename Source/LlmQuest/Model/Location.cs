namespace LlmQuest.Model;

public sealed class Location
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Background { get; init; } = string.Empty;

    public List<Hotspot> Hotspots { get; init; } = new();

    public Hotspot? FindHotspotAt(int x, int y)
    {
        foreach (var hotspot in Hotspots)
        {
            if (hotspot.Contains(x, y))
            {
                return hotspot;
            }
        }

        return null;
    }
}
