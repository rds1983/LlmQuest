namespace LlmQuest.Model;

public sealed class Hotspot
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }

    public string DefaultResponse { get; init; } = string.Empty;

    public Dictionary<Verb, string> Responses { get; init; } = new();

    public bool Contains(int x, int y)
    {
        return x >= X && y >= Y && x < X + Width && y < Y + Height;
    }

    public string GetResponse(Verb verb)
    {
        return Responses.TryGetValue(verb, out var response) ? response : DefaultResponse;
    }
}
