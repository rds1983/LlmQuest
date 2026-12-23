using LlmQuest.Model;

namespace LlmQuest.Data;

public static class RuleValidator
{
    public static void ValidateRule(InteractionRule? rule, string context)
    {
        if (rule is null)
        {
            throw new InvalidDataException($"{context} is null.");
        }

        if (rule.Conditions is null || rule.Conditions.Count == 0)
        {
            throw new InvalidDataException($"{context} must have at least one condition.");
        }

        if (rule.Effects is null || rule.Effects.Count == 0)
        {
            throw new InvalidDataException($"{context} must have at least one effect.");
        }

        foreach (var condition in rule.Conditions)
        {
            ValidateCondition(condition, context);
        }

        foreach (var effect in rule.Effects)
        {
            ValidateEffect(effect, context);
        }
    }

    public static void ValidateCondition(RuleCondition? condition, string context)
    {
        if (condition is null)
        {
            throw new InvalidDataException($"{context} contains a null condition.");
        }

        switch (condition.Type)
        {
            case ConditionKind.Verb:
                if (condition.Verb is null)
                {
                    throw new InvalidDataException($"{context} has a 'verb' condition without a verb.");
                }
                break;

            case ConditionKind.SelectedItem:
            case ConditionKind.HasItem:
                if (string.IsNullOrWhiteSpace(condition.ItemId))
                {
                    throw new InvalidDataException($"{context} has a '{condition.Type.Value.ToString().ToLowerInvariant()}' condition without itemId.");
                }
                break;

            case ConditionKind.Flag:
                if (string.IsNullOrWhiteSpace(condition.FlagId))
                {
                    throw new InvalidDataException($"{context} has a 'flag' condition without flagId.");
                }
                break;

            case null:
                throw new InvalidDataException($"{context} has a condition without a type.");

            default:
                throw new InvalidDataException($"{context} has unknown condition type '{condition.Type}'.");
        }
    }

    public static void ValidateEffect(RuleEffect? effect, string context, bool allowStartDialogue = true)
    {
        if (effect is null)
        {
            throw new InvalidDataException($"{context} contains a null effect.");
        }

        switch (effect.Type)
        {
            case EffectKind.Say:
                if (string.IsNullOrWhiteSpace(effect.Text))
                {
                    throw new InvalidDataException($"{context} has a 'say' effect without text.");
                }
                break;

            case EffectKind.GiveItem:
            case EffectKind.TakeItem:
                if (string.IsNullOrWhiteSpace(effect.ItemId))
                {
                    throw new InvalidDataException($"{context} has a '{effect.Type.Value.ToString().ToLowerInvariant()}' effect without itemId.");
                }
                break;

            case EffectKind.SetFlag:
            case EffectKind.ClearFlag:
                if (string.IsNullOrWhiteSpace(effect.FlagId))
                {
                    throw new InvalidDataException($"{context} has a '{effect.Type.Value.ToString().ToLowerInvariant()}' effect without flagId.");
                }
                break;

            case EffectKind.CompleteQuest:
                if (string.IsNullOrWhiteSpace(effect.QuestId))
                {
                    throw new InvalidDataException($"{context} has a 'completeQuest' effect without questId.");
                }
                break;

            case EffectKind.GoToLocation:
                if (string.IsNullOrWhiteSpace(effect.LocationId))
                {
                    throw new InvalidDataException($"{context} has a 'goToLocation' effect without locationId.");
                }
                break;

            case EffectKind.PlaySound:
                if (string.IsNullOrWhiteSpace(effect.SoundId))
                {
                    throw new InvalidDataException($"{context} has a 'playSound' effect without soundId.");
                }
                break;

            case EffectKind.StartDialogue:
                if (!allowStartDialogue)
                {
                    throw new InvalidDataException($"{context} cannot use a 'startDialogue' effect inside a dialogue.");
                }

                if (string.IsNullOrWhiteSpace(effect.DialogueId))
                {
                    throw new InvalidDataException($"{context} has a 'startDialogue' effect without dialogueId.");
                }
                break;

            case null:
                throw new InvalidDataException($"{context} has an effect without a type.");

            default:
                throw new InvalidDataException($"{context} has unknown effect type '{effect.Type}'.");
        }
    }
}
