using LlmQuest.Data;
using LlmQuest.Model;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class CharacterCreationScreen
{
	private static readonly Color DefaultTextColor = new(0xF0, 0xEA, 0xD6);
	private static readonly Color SelectedTextColor = Color.Gold;

	private readonly Action<Character> _onStart;
	private readonly Action _onBack;
	private readonly List<(Archetype Archetype, Label Label, string BaseText)> _archetypeRows = new();
	private Archetype? _selected;

	public CharacterCreationScreen(
		IReadOnlyList<Archetype> archetypes,
		string initialName,
		Action<Character> onStart,
		Action onBack)
	{
		ArgumentNullException.ThrowIfNull(archetypes);
		ArgumentNullException.ThrowIfNull(initialName);
		ArgumentNullException.ThrowIfNull(onStart);
		ArgumentNullException.ThrowIfNull(onBack);

		if (archetypes.Count == 0)
		{
			throw new ArgumentException("At least one archetype is required.", nameof(archetypes));
		}

		_onStart = onStart;
		_onBack = onBack;

		BuildUI();
		_textBoxName.Text = initialName;
		PopulateArchetypes(archetypes);
		Select(archetypes[0]);

		_buttonStart.Click += (_, _) => StartClicked();
		_buttonBack.Click += (_, _) => _onBack();
	}

	private void PopulateArchetypes(IReadOnlyList<Archetype> archetypes)
	{
		_panelArchetypes.Widgets.Clear();
		_archetypeRows.Clear();

		foreach (var archetype in archetypes)
		{
			var label = new Label
			{
				Text = archetype.Name,
				TextColor = DefaultTextColor,
			};
			var button = new Button { Content = label };
			var captured = archetype;
			button.Click += (_, _) => Select(captured);
			_panelArchetypes.Widgets.Add(button);
			_archetypeRows.Add((archetype, label, archetype.Name));
		}
	}

	private void Select(Archetype archetype)
	{
		_selected = archetype;
		_labelError.Text = string.Empty;

		foreach (var row in _archetypeRows)
		{
			var selected = string.Equals(row.Archetype.Id, archetype.Id, StringComparison.OrdinalIgnoreCase);
			row.Label.Text = selected ? "> " + row.BaseText : row.BaseText;
			row.Label.TextColor = selected ? SelectedTextColor : DefaultTextColor;
		}

		_labelDescription.Text = archetype.Description;
		_labelAttributes.Text = FormatAttributes(archetype.Attributes);
		_labelSkills.Text = FormatSkills(archetype.Skills);
	}

	private void StartClicked()
	{
		var name = (_textBoxName.Text ?? string.Empty).Trim();
		if (name.Length == 0)
		{
			_labelError.Text = "Please enter a name.";
			return;
		}

		if (name.Length > CharacterValidator.MaxNameLength)
		{
			_labelError.Text = $"Name must be at most {CharacterValidator.MaxNameLength} characters.";
			return;
		}

		if (_selected is null)
		{
			_labelError.Text = "Choose an archetype.";
			return;
		}

		_onStart(Character.Create(name, _selected));
	}

	private static string FormatAttributes(CharacterAttributes attributes)
	{
		return $"Attributes{Environment.NewLine}" +
			$"Strength: {attributes.Strength}{Environment.NewLine}" +
			$"Agility: {attributes.Agility}{Environment.NewLine}" +
			$"Intelligence: {attributes.Intelligence}{Environment.NewLine}" +
			$"Vitality: {attributes.Vitality}{Environment.NewLine}" +
			$"Charisma: {attributes.Charisma}";
	}

	private static string FormatSkills(CharacterSkills skills)
	{
		return $"Skills{Environment.NewLine}" +
			$"Combat: {skills.Combat}{Environment.NewLine}" +
			$"Magic: {skills.Magic}{Environment.NewLine}" +
			$"Stealth: {skills.Stealth}{Environment.NewLine}" +
			$"Lockpicking: {skills.Lockpicking}";
	}
}
