using LlmQuest.Data;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class SaveNameScreen
{
	private static readonly Color DefaultTextColor = new(0xF0, 0xEA, 0xD6);

	private readonly List<(string Name, Label Label, string BaseText)> _slotRows = new();
	private readonly string _defaultName;
	private readonly Func<string, string> _locationNameResolver;
	private readonly Action<string> _onSave;
	private readonly Action _onCancel;
	private string? _selectedName;

	public SaveNameScreen(
		IReadOnlyList<SaveSlot> slots,
		string defaultName,
		Func<string, string> locationNameResolver,
		Action<string> onSave,
		Action onCancel)
	{
		ArgumentNullException.ThrowIfNull(slots);
		ArgumentNullException.ThrowIfNull(defaultName);
		ArgumentNullException.ThrowIfNull(locationNameResolver);
		ArgumentNullException.ThrowIfNull(onSave);
		ArgumentNullException.ThrowIfNull(onCancel);

		_defaultName = defaultName;
		_locationNameResolver = locationNameResolver;
		_onSave = onSave;
		_onCancel = onCancel;

		BuildUI();
		PopulateSlots(slots);
		SelectNewSave();

		_buttonNewSave.Click += (_, _) => SelectNewSave();
		_buttonSave.Click += (_, _) => SaveClicked();
		_buttonCancel.Click += (_, _) => _onCancel();
	}

	private void PopulateSlots(IReadOnlyList<SaveSlot> slots)
	{
		_labelNoSaves.Visible = slots.Count == 0;
		_panelSaves.Widgets.Clear();
		_slotRows.Clear();

		foreach (var slot in slots)
		{
			var baseText = FormatSlot(slot, _locationNameResolver);
			var label = new Label
			{
				Text = baseText,
				TextColor = DefaultTextColor,
			};
			var button = new Button { Content = label };
			var slotName = slot.Name;
			button.Click += (_, _) => SelectExisting(slotName);
			_panelSaves.Widgets.Add(button);
			_slotRows.Add((slotName, label, baseText));
		}
	}

	private static string FormatSlot(SaveSlot slot, Func<string, string> locationNameResolver)
	{
		if (!slot.IsReadable)
		{
			return $"{slot.Name}  -  Unreadable save";
		}

		var timestamp = slot.SavedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "unknown time";
		var locationName = locationNameResolver(slot.Data!.LocationId);
		return $"{slot.Name}  -  {locationName}  -  {timestamp}";
	}

	private void SelectExisting(string name)
	{
		_selectedName = name;
		_textBoxName.Enabled = false;
		_textBoxName.Text = name;
		_labelError.Text = string.Empty;
		RefreshRows();
	}

	private void SelectNewSave()
	{
		_selectedName = null;
		_textBoxName.Enabled = true;
		_textBoxName.Text = _defaultName;
		_labelError.Text = string.Empty;
		RefreshRows();
	}

	private void RefreshRows()
	{
		foreach (var row in _slotRows)
		{
			var selected = string.Equals(row.Name, _selectedName, StringComparison.OrdinalIgnoreCase);
			row.Label.Text = selected ? "> " + row.BaseText : row.BaseText;
			row.Label.TextColor = selected ? Color.Gold : DefaultTextColor;
		}
	}

	private void SaveClicked()
	{
		var name = _selectedName ?? _textBoxName.Text;
		if (!SaveStore.TryValidateName(name, out var error))
		{
			_labelError.Text = error ?? "Invalid save name.";
			return;
		}

		_onSave(SaveStore.NormalizeName(name));
	}
}
