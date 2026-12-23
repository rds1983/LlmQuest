using LlmQuest.Data;
using LlmQuest.Model;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class SaveSelectScreen
{
	private static readonly Color DefaultTextColor = new(0xF0, 0xEA, 0xD6);

	private readonly List<(SaveSlot Slot, Label Label, string BaseText)> _rows = new();
	private readonly Action<SaveGame> _onLoad;
	private readonly Action _onBack;
	private SaveSlot? _selected;

	public SaveSelectScreen(
		IReadOnlyList<SaveSlot> slots,
		Func<string, string> locationNameResolver,
		Action<SaveGame> onLoad,
		Action onBack)
	{
		ArgumentNullException.ThrowIfNull(slots);
		ArgumentNullException.ThrowIfNull(locationNameResolver);
		ArgumentNullException.ThrowIfNull(onLoad);
		ArgumentNullException.ThrowIfNull(onBack);

		_onLoad = onLoad;
		_onBack = onBack;

		BuildUI();
		PopulateSlots(slots, locationNameResolver);
		UpdateSelection();

		_buttonLoad.Click += (_, _) => LoadSelected();
		_buttonBack.Click += (_, _) => _onBack();
	}

	private void PopulateSlots(IReadOnlyList<SaveSlot> slots, Func<string, string> locationNameResolver)
	{
		_labelEmpty.Visible = slots.Count == 0;
		_panelSlots.Widgets.Clear();
		_rows.Clear();

		foreach (var slot in slots)
		{
			var baseText = FormatSlot(slot, locationNameResolver);
			var label = new Label
			{
				Text = baseText,
				TextColor = DefaultTextColor,
			};
			var button = new Button
			{
				Content = label,
				HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Stretch,
			};
			var captured = slot;
			button.Click += (_, _) => Select(captured);
			_panelSlots.Widgets.Add(button);
			_rows.Add((slot, label, baseText));
		}
	}

	private static string FormatSlot(SaveSlot slot, Func<string, string> locationNameResolver)
	{
		if (!slot.IsReadable)
		{
			return $"{slot.Name}  -  Unreadable save";
		}

		var data = slot.Data!;
		var locationName = locationNameResolver(data.LocationId);
		var timestamp = slot.SavedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "unknown time";
		return $"{slot.Name}  -  {locationName}  -  {timestamp}";
	}

	private void Select(SaveSlot slot)
	{
		_selected = slot;
		UpdateSelection();
	}

	private void UpdateSelection()
	{
		foreach (var row in _rows)
		{
			var selected = ReferenceEquals(row.Slot, _selected);
			row.Label.Text = selected ? "> " + row.BaseText : row.BaseText;
			row.Label.TextColor = selected ? Color.Gold : DefaultTextColor;
		}

		_buttonLoad.Enabled = _selected is { IsReadable: true };
		_labelError.Text = string.Empty;
	}

	private void LoadSelected()
	{
		if (_selected?.Data is not SaveGame save)
		{
			_labelError.Text = "This save cannot be loaded.";
			return;
		}

		try
		{
			_onLoad(save);
		}
		catch (InvalidDataException ex)
		{
			_labelError.Text = ex.Message;
		}
	}
}
