using Microsoft.Xna.Framework;

namespace LlmQuest.Model;

public sealed class Location
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Background { get; init; } = string.Empty;

    public int? StartX { get; init; }

    public int? StartY { get; init; }

    public List<Hotspot> Hotspots { get; init; } = new();

    public Vector2 GetStartPosition(int backgroundWidth, int backgroundHeight)
    {
        var x = StartX ?? backgroundWidth / 2f;
        var y = StartY ?? backgroundHeight - 240f;
        return new Vector2(x, y);
    }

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
