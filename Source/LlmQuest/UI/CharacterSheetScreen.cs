using LlmQuest.Model;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class CharacterSheetScreen
{
	private readonly AdventureState _state;
	private readonly Action _onClose;

	public CharacterSheetScreen(AdventureState state, Action onClose)
	{
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(onClose);

		_state = state;
		_onClose = onClose;

		BuildUI();
		_buttonClose.MouseCursor = MouseCursorType.Hand;
		_buttonClose.Click += (_, _) => _onClose();
		Refresh();
	}

	private void Refresh()
	{
		var character = _state.Character;
		if (character is null)
		{
			_labelTitle.Text = "Character";
			_labelSummary.Text = string.Empty;
			_labelProgress.Text = string.Empty;
			_panelAttributes.Widgets.Clear();
			_panelSkills.Widgets.Clear();
			return;
		}

		_labelTitle.Text = $"{character.Name} the {FormatArchetype(character.ArchetypeId)}";
		_labelSummary.Text = $"Level {_state.Level}    HP {_state.Health}/{_state.MaxHealth}    MP {_state.Mana}/{_state.MaxMana}";
		var into = _state.ExperienceIntoLevel;
		var toNext = _state.ExperienceToNextLevel;
		_labelProgress.Text = $"XP {into}/{into + toNext}    Unspent points: {_state.UnspentPoints}";

		_panelAttributes.Widgets.Clear();
		_panelAttributes.Widgets.Add(new Label { Text = "Attributes", TextColor = Color.Gold });
		foreach (var kind in Enum.GetValues<AttributeKind>())
		{
			AddAttributeRow(kind);
		}

		_panelSkills.Widgets.Clear();
		_panelSkills.Widgets.Add(new Label { Text = "Skills", TextColor = Color.Gold });
		foreach (var kind in Enum.GetValues<SkillKind>())
		{
			AddSkillRow(kind);
		}
	}

	private void AddAttributeRow(AttributeKind kind)
	{
		var character = _state.Character!;
		var value = character.Attributes.Get(kind);
		var canIncrease = _state.UnspentPoints > 0 && value < ProgressionRules.MaxStat;
		var row = new HorizontalStackPanel { Spacing = 6 };
		row.Widgets.Add(new Label { Text = $"{kind.ToString().ToUpperInvariant()}  {value}" });
		var button = new Button
		{
			Content = new Label { Text = "+" },
			Enabled = canIncrease,
			Tooltip = $"Spend 1 point to raise {kind}",
			MouseCursor = MouseCursorType.Hand,
		};
		button.Click += (_, _) =>
		{
			if (_state.SpendAttributePoint(kind))
			{
				Refresh();
			}
		};
		row.Widgets.Add(button);
		_panelAttributes.Widgets.Add(row);
	}

	private void AddSkillRow(SkillKind kind)
	{
		var character = _state.Character!;
		var value = character.Skills.Get(kind);
		var canIncrease = _state.UnspentPoints > 0 && value < ProgressionRules.MaxStat;
		var row = new HorizontalStackPanel { Spacing = 6 };
		row.Widgets.Add(new Label { Text = $"{kind}  {value}" });
		var button = new Button
		{
			Content = new Label { Text = "+" },
			Enabled = canIncrease,
			Tooltip = $"Spend 1 point to raise {kind}",
			MouseCursor = MouseCursorType.Hand,
		};
		button.Click += (_, _) =>
		{
			if (_state.SpendSkillPoint(kind))
			{
				Refresh();
			}
		};
		row.Widgets.Add(button);
		_panelSkills.Widgets.Add(row);
	}

	private static string FormatArchetype(string archetypeId)
	{
		if (string.IsNullOrWhiteSpace(archetypeId))
		{
			return "Adventurer";
		}

		var trimmed = archetypeId.Trim();
		return char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
	}
}
