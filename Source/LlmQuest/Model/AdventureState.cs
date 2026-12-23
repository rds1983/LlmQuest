namespace LlmQuest.Model;

public sealed class AdventureState
{
    private readonly List<Item> _inventory = new();
    private readonly HashSet<string> _takenHotspots = new(StringComparer.OrdinalIgnoreCase);

    public Verb? SelectedVerb { get; private set; }

    public Item? SelectedItem { get; private set; }

    public IReadOnlyList<Item> Inventory => _inventory;

    public string NarrationText { get; private set; } = string.Empty;

    public bool IsQuestCompleted { get; private set; }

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

    public bool IsHotspotTaken(string hotspotId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hotspotId);
        return _takenHotspots.Contains(hotspotId);
    }

    public bool TryTakeItem(string hotspotId, Item item)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hotspotId);
        ArgumentNullException.ThrowIfNull(item);

        if (!_takenHotspots.Add(hotspotId))
        {
            return false;
        }

        if (!_inventory.Any(existing => string.Equals(existing.Id, item.Id, StringComparison.OrdinalIgnoreCase)))
        {
            _inventory.Add(item);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void CompleteQuest()
    {
        if (IsQuestCompleted)
        {
            return;
        }

        IsQuestCompleted = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Reset()
    {
        _inventory.Clear();
        _takenHotspots.Clear();
        SelectedVerb = null;
        SelectedItem = null;
        NarrationText = string.Empty;
        IsQuestCompleted = false;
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
