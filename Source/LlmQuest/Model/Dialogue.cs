namespace LlmQuest.Model;

public sealed class Dialogue
{
    public string Id { get; init; } = string.Empty;

    public string Start { get; init; } = string.Empty;

    public List<DialogueNode> Nodes { get; init; } = new();

    public DialogueNode? FindNode(string? nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return null;
        }

        foreach (var node in Nodes)
        {
            if (string.Equals(node.Id, nodeId, StringComparison.OrdinalIgnoreCase))
            {
                return node;
            }
        }

        return null;
    }
}
