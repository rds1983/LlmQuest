namespace LlmQuest.Model;

public sealed class InteractionRule
{
    public List<RuleCondition> Conditions { get; init; } = new();

    public List<RuleEffect> Effects { get; init; } = new();
}
