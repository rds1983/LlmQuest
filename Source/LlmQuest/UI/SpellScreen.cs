using LlmQuest.Model;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class SpellScreen
{
	private readonly AdventureState _state;
	private readonly Action<string> _onCast;
	private readonly Action _onBack;

	public SpellScreen(AdventureState state, Action<string> onCast, Action onBack)
	{
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(onCast);
		ArgumentNullException.ThrowIfNull(onBack);

		_state = state;
		_onCast = onCast;
		_onBack = onBack;

		BuildUI();
		_buttonBack.MouseCursor = MouseCursorType.Hand;
		_buttonBack.Click += (_, _) => _onBack();
		Refresh();
	}

	private void Refresh()
	{
		_labelInfo.Text = $"MP {_state.Mana}/{_state.MaxMana}";
		_panelSpells.Widgets.Clear();
		var spells = _state.Spells.Where(spell => spell.ExplorationEffects.Count > 0).ToList();
		if (spells.Count == 0)
		{
			_panelSpells.Widgets.Add(new Label { Text = "No exploration spells known." });
			return;
		}

		foreach (var spell in spells)
		{
			var capturedSpell = spell;
			var button = new Button
			{
				Content = new Label { Text = $"{spell.Name} ({spell.ManaCost} MP)" },
				Enabled = _state.Mana >= spell.ManaCost,
				Tooltip = spell.Description,
				MouseCursor = MouseCursorType.Hand,
			};
			button.Click += (_, _) => _onCast(capturedSpell.Id);
			_panelSpells.Widgets.Add(button);
		}
	}
}
