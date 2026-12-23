namespace LlmQuest.Model;

public sealed class Hotspot
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }

    public List<InteractionRule> Interactions { get; init; } = new();

    public bool Contains(int x, int y)
    {
        return x >= X && y >= Y && x < X + Width && y < Y + Height;
    }
}
