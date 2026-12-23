namespace LlmQuest.Model;

public sealed class RuleCondition
{
    public ConditionKind? Type { get; init; }

    public Verb? Verb { get; init; }

    public string? ItemId { get; init; }

    public string? FlagId { get; init; }

    public bool? Value { get; init; }
}
