namespace LlmQuest.Model;

public sealed class AdventureState
{
    private readonly List<Item> _inventory = new();
    private readonly HashSet<string> _flags = new(StringComparer.OrdinalIgnoreCase);

    public Verb? SelectedVerb { get; private set; }

    public Item? SelectedItem { get; private set; }

    public IReadOnlyList<Item> Inventory => _inventory;

    public string NarrationText { get; private set; } = string.Empty;

    public string? CompletedQuestId { get; private set; }

    public bool IsQuestCompleted => CompletedQuestId is not null;

    public event EventHandler? Changed;

    public void SelectVerb(Verb verb)
    {
        if (SelectedVerb == verb && SelectedItem is null)
        {
            return;
        }

        SelectedVerb = verb;
        SelectedItem = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SelectItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var isSameItem = SelectedItem is not null
            && string.Equals(SelectedItem.Id, item.Id, StringComparison.OrdinalIgnoreCase);
        SelectedItem = isSameItem ? null : item;
        if (!isSameItem)
        {
            SelectedVerb = null;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public bool HasItem(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        return _inventory.Any(item => string.Equals(item.Id, itemId, StringComparison.OrdinalIgnoreCase));
    }

    public bool AddItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (HasItem(item.Id))
        {
            return false;
        }

        _inventory.Add(item);
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool RemoveItem(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        var index = _inventory.FindIndex(item => string.Equals(item.Id, itemId, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return false;
        }

        var removed = _inventory[index];
        _inventory.RemoveAt(index);
        if (SelectedItem is not null
            && string.Equals(SelectedItem.Id, removed.Id, StringComparison.OrdinalIgnoreCase))
        {
            SelectedItem = null;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool HasFlag(string flagId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(flagId);
        return _flags.Contains(flagId);
    }

    public bool SetFlag(string flagId, bool value = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(flagId);

        var changed = value ? _flags.Add(flagId) : _flags.Remove(flagId);
        if (changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return changed;
    }

    public bool CompleteQuest(string questId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(questId);

        if (CompletedQuestId is not null)
        {
            return false;
        }

        CompletedQuestId = questId;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void Reset()
    {
        _inventory.Clear();
        _flags.Clear();
        SelectedVerb = null;
        SelectedItem = null;
        NarrationText = string.Empty;
        CompletedQuestId = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Say(string text)
    {
        text ??= string.Empty;
        if (NarrationText == text)
        {
            return;
        }

        NarrationText = text;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
