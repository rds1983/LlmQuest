using System.Text.Json;
using System.Text.Json.Serialization;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class DialogueLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static Dialogue Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        Dialogue? dialogue;
        try
        {
            dialogue = JsonSerializer.Deserialize<Dialogue>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid dialogue JSON: {ex.Message}", ex);
        }

        if (dialogue is null)
        {
            throw new InvalidDataException("Dialogue JSON is empty.");
        }

        Validate(dialogue);
        return dialogue;
    }

    public static Dialogue LoadFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path must not be empty.", nameof(path));
        }

        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (InvalidDataException ex)
        {
            throw new InvalidDataException($"Dialogue file '{path}' is invalid: {ex.Message}", ex);
        }
    }

    public static IReadOnlyList<Dialogue> LoadDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException("Directory must not be empty.", nameof(directory));
        }

        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Dialogues directory not found: '{directory}'.");
        }

        var dialogues = new List<Dialogue>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            var dialogue = LoadFile(path);
            if (!ids.Add(dialogue.Id))
            {
                throw new InvalidDataException($"Dialogue file '{path}' has duplicate id '{dialogue.Id}'.");
            }

            dialogues.Add(dialogue);
        }

        return dialogues;
    }

    private static void Validate(Dialogue dialogue)
    {
        var missingFields = new List<string>();
        if (string.IsNullOrWhiteSpace(dialogue.Id))
        {
            missingFields.Add("id");
        }

        if (string.IsNullOrWhiteSpace(dialogue.Start))
        {
            missingFields.Add("start");
        }

        if (missingFields.Count > 0)
        {
            throw new InvalidDataException($"Dialogue is missing required field(s): {string.Join(", ", missingFields)}.");
        }

        if (dialogue.Nodes is null || dialogue.Nodes.Count == 0)
        {
            throw new InvalidDataException($"Dialogue '{dialogue.Id}' must have at least one node.");
        }

        var nodeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var references = new List<(string Context, string NodeId)>();

        for (var nodeIndex = 0; nodeIndex < dialogue.Nodes.Count; nodeIndex++)
        {
            var node = dialogue.Nodes[nodeIndex];
            if (node is null)
            {
                throw new InvalidDataException($"Dialogue '{dialogue.Id}' contains a null node at index {nodeIndex}.");
            }

            var nodeMissingFields = new List<string>();
            if (string.IsNullOrWhiteSpace(node.Id))
            {
                nodeMissingFields.Add("id");
            }

            if (string.IsNullOrWhiteSpace(node.Speaker))
            {
                nodeMissingFields.Add("speaker");
            }

            if (string.IsNullOrWhiteSpace(node.Text))
            {
                nodeMissingFields.Add("text");
            }

            if (nodeMissingFields.Count > 0)
            {
                throw new InvalidDataException(
                    $"Dialogue '{dialogue.Id}' node {nodeIndex} is missing required field(s): {string.Join(", ", nodeMissingFields)}.");
            }

            if (!nodeIds.Add(node.Id))
            {
                throw new InvalidDataException($"Dialogue '{dialogue.Id}' has duplicate node id '{node.Id}'.");
            }

            var nodeContext = $"Dialogue '{dialogue.Id}' node '{node.Id}'";

            if (node.Choices is null)
            {
                throw new InvalidDataException($"{nodeContext} has invalid 'choices' (expected an array).");
            }

            if (node.Effects is null)
            {
                throw new InvalidDataException($"{nodeContext} has invalid 'effects' (expected an array).");
            }

            if (node.Choices.Count == 0 && string.IsNullOrWhiteSpace(node.Next))
            {
                throw new InvalidDataException($"{nodeContext} must define 'next' or at least one choice.");
            }

            if (node.Next is not null)
            {
                if (string.IsNullOrWhiteSpace(node.Next))
                {
                    throw new InvalidDataException($"{nodeContext} has an empty 'next' node id.");
                }

                references.Add((nodeContext, node.Next));
            }

            foreach (var effect in node.Effects)
            {
                RuleValidator.ValidateEffect(effect, $"{nodeContext} effect", allowStartDialogue: false);
            }

            foreach (var choice in node.Choices)
            {
                if (choice is null)
                {
                    throw new InvalidDataException($"{nodeContext} contains a null choice.");
                }

                var choiceContext = $"{nodeContext} choice";
                if (string.IsNullOrWhiteSpace(choice.Text))
                {
                    throw new InvalidDataException($"{choiceContext} is missing required field(s): text.");
                }

                if (choice.Conditions is null)
                {
                    throw new InvalidDataException($"{choiceContext} has invalid 'conditions' (expected an array).");
                }

                if (choice.Effects is null)
                {
                    throw new InvalidDataException($"{choiceContext} has invalid 'effects' (expected an array).");
                }

                foreach (var condition in choice.Conditions)
                {
                    RuleValidator.ValidateCondition(condition, choiceContext);
                }

                foreach (var effect in choice.Effects)
                {
                    RuleValidator.ValidateEffect(effect, choiceContext, allowStartDialogue: false);
                }

                if (choice.Next is not null)
                {
                    if (string.IsNullOrWhiteSpace(choice.Next))
                    {
                        throw new InvalidDataException($"{choiceContext} has an empty 'next' node id.");
                    }

                    references.Add((choiceContext, choice.Next));
                }
            }
        }

        if (!nodeIds.Contains(dialogue.Start))
        {
            throw new InvalidDataException($"Dialogue '{dialogue.Id}' start node '{dialogue.Start}' was not found.");
        }

        foreach (var (context, nodeId) in references)
        {
            if (!nodeIds.Contains(nodeId))
            {
                throw new InvalidDataException($"{context} references unknown node '{nodeId}'.");
            }
        }
    }
}
