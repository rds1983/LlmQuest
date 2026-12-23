namespace LlmQuest.Model;

public sealed class InteractionEngine
{
    private readonly IReadOnlyDictionary<string, Item> _items;
    private readonly Action<string>? _playSound;
    private readonly Action<string>? _goToLocation;
    private readonly Action<string>? _startDialogue;

    public InteractionEngine(
        IReadOnlyDictionary<string, Item> items,
        Action<string>? playSound = null,
        Action<string>? goToLocation = null,
        Action<string>? startDialogue = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items = items;
        _playSound = playSound;
        _goToLocation = goToLocation;
        _startDialogue = startDialogue;
    }

    public bool TryExecute(IReadOnlyList<InteractionRule> rules, AdventureState state, Verb? verb, Item? selectedItem)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(state);

        foreach (var rule in rules)
        {
            if (!Matches(rule, state, verb, selectedItem))
            {
                continue;
            }

            Apply(rule.Effects, state);
            return true;
        }

        return false;
    }

    public static bool Matches(InteractionRule rule, AdventureState state, Verb? verb, Item? selectedItem)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(state);

        foreach (var condition in rule.Conditions)
        {
            if (!Matches(condition, state, verb, selectedItem))
            {
                return false;
            }
        }

        return true;
    }

    public static bool Matches(RuleCondition condition, AdventureState state, Verb? verb, Item? selectedItem)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(state);

        if (condition.Type is not ConditionKind type)
        {
            return false;
        }

        return type switch
        {
            ConditionKind.Verb => condition.Verb is not null && verb == condition.Verb,
            ConditionKind.SelectedItem => selectedItem is not null
                && condition.ItemId is not null
                && string.Equals(selectedItem.Id, condition.ItemId, StringComparison.OrdinalIgnoreCase),
            ConditionKind.HasItem => condition.ItemId is not null && state.HasItem(condition.ItemId),
            ConditionKind.Flag => condition.FlagId is not null
                && state.HasFlag(condition.FlagId) == (condition.Value ?? true),
            _ => false,
        };
    }

    public void Apply(IReadOnlyList<RuleEffect> effects, AdventureState state)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(state);

        foreach (var effect in effects)
        {
            Apply(effect, state);
        }
    }

    public static string GetFallbackNarration(Item? selectedItem, string hotspotName)
    {
        ArgumentNullException.ThrowIfNull(hotspotName);

        return selectedItem is not null
            ? $"The {selectedItem.Name} doesn't work on the {hotspotName}."
            : "Nothing happens.";
    }

    private void Apply(RuleEffect effect, AdventureState state)
    {
        if (effect.Type is not EffectKind type)
        {
            throw new InvalidOperationException("Effect is missing a valid type.");
        }

        switch (type)
        {
            case EffectKind.Say:
                state.Say(effect.Text ?? string.Empty);
                break;

            case EffectKind.GiveItem:
                state.AddItem(GetItem(effect.ItemId));
                break;

            case EffectKind.TakeItem:
                state.RemoveItem(effect.ItemId ?? string.Empty);
                break;

            case EffectKind.SetFlag:
                state.SetFlag(effect.FlagId ?? string.Empty, true);
                break;

            case EffectKind.ClearFlag:
                state.SetFlag(effect.FlagId ?? string.Empty, false);
                break;

            case EffectKind.CompleteQuest:
                state.CompleteQuest(effect.QuestId ?? string.Empty);
                break;

            case EffectKind.GoToLocation:
                _goToLocation?.Invoke(effect.LocationId ?? string.Empty);
                break;

            case EffectKind.PlaySound:
                _playSound?.Invoke(effect.SoundId ?? string.Empty);
                break;

            case EffectKind.StartDialogue:
                _startDialogue?.Invoke(effect.DialogueId ?? string.Empty);
                break;

            default:
                throw new InvalidOperationException($"Unknown effect type '{type}'.");
        }
    }

    private Item GetItem(string? itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId) || !_items.TryGetValue(itemId, out var item))
        {
            throw new InvalidOperationException($"Effect references unknown item '{itemId}'.");
        }

        return item;
    }
}
