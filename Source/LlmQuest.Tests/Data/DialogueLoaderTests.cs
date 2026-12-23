using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class DialogueLoaderTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestDialogueTests-{Guid.NewGuid():N}");

    public DialogueLoaderTests()
    {
        Directory.CreateDirectory(_tempDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static string SingleNodeDialogue(string nodeJson)
    {
        return $$"""{"id":"d","start":"a","nodes":[{{nodeJson}}]}""";
    }

    [Fact]
    public void Parse_ValidDialogue_ReadsNodesChoicesConditionsAndEffects()
    {
        var dialogue = DialogueLoader.Parse(
            """
            {
              "id": "hermit",
              "start": "greeting",
              "nodes": [
                {
                  "id": "greeting",
                  "speaker": "Hermit",
                  "text": "Hello.",
                  "effects": [ { "type": "setFlag", "flagId": "met" } ],
                  "choices": [
                    { "text": "Who are you?", "next": "about" },
                    {
                      "text": "Show key",
                      "conditions": [ { "type": "hasItem", "itemId": "brass-key" } ],
                      "effects": [ { "type": "giveItem", "itemId": "brass-key" } ],
                      "next": "about"
                    },
                    { "text": "Bye", "next": null }
                  ]
                },
                {
                  "id": "about",
                  "speaker": "Hermit",
                  "text": "A wanderer.",
                  "next": "greeting"
                }
              ]
            }
            """);

        Assert.Equal("hermit", dialogue.Id);
        Assert.Equal("greeting", dialogue.Start);
        Assert.Equal(2, dialogue.Nodes.Count);

        var greeting = dialogue.Nodes[0];
        Assert.Equal("greeting", greeting.Id);
        Assert.Equal("Hermit", greeting.Speaker);
        Assert.Equal("Hello.", greeting.Text);
        var effect = Assert.Single(greeting.Effects);
        Assert.Equal(EffectKind.SetFlag, effect.Type);
        Assert.Equal("met", effect.FlagId);
        Assert.Equal(3, greeting.Choices.Count);

        var firstChoice = greeting.Choices[0];
        Assert.Equal("Who are you?", firstChoice.Text);
        Assert.Equal("about", firstChoice.Next);
        Assert.Empty(firstChoice.Conditions);
        Assert.Empty(firstChoice.Effects);

        var secondChoice = greeting.Choices[1];
        var condition = Assert.Single(secondChoice.Conditions);
        Assert.Equal(ConditionKind.HasItem, condition.Type);
        Assert.Equal("brass-key", condition.ItemId);
        var choiceEffect = Assert.Single(secondChoice.Effects);
        Assert.Equal(EffectKind.GiveItem, choiceEffect.Type);
        Assert.Equal("brass-key", choiceEffect.ItemId);

        Assert.Null(greeting.Choices[2].Next);

        var about = dialogue.Nodes[1];
        Assert.Equal("greeting", about.Next);
        Assert.Empty(about.Choices);
    }

    [Fact]
    public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
    {
        var dialogue = DialogueLoader.Parse(
            """
            {
              // dialogue data
              "ID": "d",
              "Start": "a",
              "Nodes": [
                { "Id": "a", "Speaker": "S", "Text": "Hi", "Choices": [ { "Text": "Bye", }, ], },
              ],
            }
            """);

        Assert.Equal("d", dialogue.Id);
        Assert.Equal("a", dialogue.Start);
        Assert.Single(dialogue.Nodes);
    }

    [Theory]
    [InlineData("""{"start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}]}""", "id")]
    [InlineData("""{"id":"d","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}]}""", "start")]
    public void Parse_MissingDialogueField_ThrowsInvalidDataException(string json, string field)
    {
        var ex = Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse(json));

        Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_NoNodes_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse("""{"id":"d","start":"a","nodes":[]}"""));
    }

    [Theory]
    [InlineData("""{"speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}""", "id")]
    [InlineData("""{"id":"a","text":"Hi","choices":[{"text":"Bye"}]}""", "speaker")]
    [InlineData("""{"id":"a","speaker":"S","choices":[{"text":"Bye"}]}""", "text")]
    public void Parse_MissingNodeField_ThrowsInvalidDataException(string nodeJson, string field)
    {
        var ex = Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse(SingleNodeDialogue(nodeJson)));

        Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_DuplicateNodeIds_ThrowsInvalidDataException()
    {
        var json = """
        {"id":"d","start":"a","nodes":[
          {"id":"a","speaker":"S","text":"One","choices":[{"text":"Bye"}]},
          {"id":"A","speaker":"S","text":"Two","choices":[{"text":"Bye"}]}
        ]}
        """;

        var ex = Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse(json));

        Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_UnknownStartNode_ThrowsInvalidDataException()
    {
        var json = """{"id":"d","start":"missing","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}]}""";

        var ex = Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse(json));

        Assert.Contains("missing", ex.Message);
    }

    [Fact]
    public void Parse_NodeWithoutNextOrChoices_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() =>
            DialogueLoader.Parse(SingleNodeDialogue("""{"id":"a","speaker":"S","text":"Hi"}""")));
    }

    [Fact]
    public void Parse_NodeUnknownNext_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() =>
            DialogueLoader.Parse(SingleNodeDialogue("""{"id":"a","speaker":"S","text":"Hi","next":"missing"}""")));
    }

    [Fact]
    public void Parse_ChoiceUnknownNext_ThrowsInvalidDataException()
    {
        var ex = Assert.Throws<InvalidDataException>(() =>
            DialogueLoader.Parse(SingleNodeDialogue("""{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Go","next":"missing"}]}""")));

        Assert.Contains("missing", ex.Message);
    }

    [Fact]
    public void Parse_ChoiceMissingText_ThrowsInvalidDataException()
    {
        var ex = Assert.Throws<InvalidDataException>(() =>
            DialogueLoader.Parse(SingleNodeDialogue("""{"id":"a","speaker":"S","text":"Hi","choices":[{"next":null}]}""")));

        Assert.Contains("text", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_ChoiceConditionMissingRequiredField_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() =>
            DialogueLoader.Parse(SingleNodeDialogue(
                """{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Go","conditions":[{"type":"hasItem"}]}]}""")));
    }

    [Fact]
    public void Parse_EffectMissingRequiredField_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() =>
            DialogueLoader.Parse(SingleNodeDialogue(
                """{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Go","effects":[{"type":"setFlag"}]}]}""")));
    }

    [Fact]
    public void Parse_StartDialogueEffectInsideDialogue_ThrowsInvalidDataException()
    {
        var ex = Assert.Throws<InvalidDataException>(() =>
            DialogueLoader.Parse(SingleNodeDialogue(
                """{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Go","effects":[{"type":"startDialogue","dialogueId":"other"}]}]}""")));

        Assert.Contains("startDialogue", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("""{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Go","conditions":[{"type":"dance"}]}]}""")]
    [InlineData("""{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Go","effects":[{"type":"dance"}]}]}""")]
    public void Parse_UnknownConditionOrEffectType_ThrowsInvalidDataException(string nodeJson)
    {
        Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse(SingleNodeDialogue(nodeJson)));
    }

    [Fact]
    public void Parse_MalformedJson_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse("{"));
    }

    [Fact]
    public void Parse_NullJson_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => DialogueLoader.Parse("null"));
    }

    [Fact]
    public void LoadFile_ReadsDialogueFromDisk()
    {
        var path = Path.Combine(_tempDirectory, "d.json");
        File.WriteAllText(path, SingleNodeDialogue("""{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}"""));

        var dialogue = DialogueLoader.LoadFile(path);

        Assert.Equal("d", dialogue.Id);
    }

    [Fact]
    public void LoadFile_InvalidFile_IncludesPathInMessage()
    {
        var path = Path.Combine(_tempDirectory, "broken.json");
        File.WriteAllText(path, "{}");

        var ex = Assert.Throws<InvalidDataException>(() => DialogueLoader.LoadFile(path));

        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void LoadDirectory_LoadsJsonFilesInPathOrder_AndIgnoresOtherFiles()
    {
        File.WriteAllText(Path.Combine(_tempDirectory, "notes.txt"), "ignore me");
        File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"second","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}]}""");
        File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"first","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}]}""");

        var dialogues = DialogueLoader.LoadDirectory(_tempDirectory);

        Assert.Equal(new[] { "first", "second" }, dialogues.Select(dialogue => dialogue.Id).ToArray());
    }

    [Fact]
    public void LoadDirectory_DuplicateIds_ThrowsInvalidDataException()
    {
        File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), """{"id":"dup","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}]}""");
        File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), """{"id":"dup","start":"a","nodes":[{"id":"a","speaker":"S","text":"Hi","choices":[{"text":"Bye"}]}]}""");

        Assert.Throws<InvalidDataException>(() => DialogueLoader.LoadDirectory(_tempDirectory));
    }

    [Fact]
    public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            DialogueLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
    }
}
