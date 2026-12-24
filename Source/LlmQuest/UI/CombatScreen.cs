using LlmQuest.Model;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class CombatScreen
{
	private readonly CombatEncounter _encounter;
	private readonly Action _onExit;
	private readonly Action _onDefeat;
	private bool _spellPickerOpen;

	public CombatScreen(CombatEncounter encounter, Action onExit, Action onDefeat)
	{
		ArgumentNullException.ThrowIfNull(encounter);
		ArgumentNullException.ThrowIfNull(onExit);
		ArgumentNullException.ThrowIfNull(onDefeat);

		_encounter = encounter;
		_onExit = onExit;
		_onDefeat = onDefeat;

		BuildUI();
		foreach (var button in new[]
		{
			_buttonAttack, _buttonSpell, _buttonItem, _buttonFlee, _buttonSpellBack, _buttonContinue,
		})
		{
			button.MouseCursor = MouseCursorType.Hand;
		}
		_buttonAttack.Click += (_, _) => Perform(() => _encounter.Attack());
		_buttonSpell.Click += (_, _) => ShowSpellPicker();
		_buttonItem.Click += (_, _) => Perform(() => _encounter.UseItem());
		_buttonFlee.Click += (_, _) => Perform(() => _encounter.TryFlee());
		_buttonSpellBack.Click += (_, _) =>
		{
			_spellPickerOpen = false;
			Refresh();
		};
		_buttonContinue.Click += (_, _) =>
		{
			if (_encounter.Outcome == CombatOutcome.Defeat)
			{
				_onDefeat();
			}
			else
			{
				_onExit();
			}
		};

		Refresh();
	}

	private void ShowSpellPicker()
	{
		if (_encounter.IsFinished || !_encounter.CanCastAnySpell)
		{
			return;
		}

		_spellPickerOpen = true;
		Refresh();
	}

	private void CastSpell(Spell spell)
	{
		if (_encounter.IsFinished || !_encounter.CanCastSpell(spell))
		{
			return;
		}

		_encounter.CastSpell(spell);
		_spellPickerOpen = false;
		Refresh();
	}

	private void Perform(Func<bool> action)
	{
		if (_encounter.IsFinished)
		{
			return;
		}

		action();
		Refresh();
	}

	private void Refresh()
	{
		_labelMonster.Text = $"{_encounter.Monster.Name}   HP {_encounter.MonsterHealth}/{_encounter.MonsterMaxHealth}";
		_labelPlayer.Text = $"{_encounter.PlayerName}   HP {_encounter.PlayerHealth}/{_encounter.PlayerMaxHealth}   MP {_encounter.PlayerMana}/{_encounter.PlayerMaxMana}";
		var visibleLog = _encounter.Log.Skip(Math.Max(0, _encounter.Log.Count - 8));
		_labelLog.Text = string.Join(Environment.NewLine, visibleLog);

		if (_encounter.IsFinished)
		{
			_spellPickerOpen = false;
			_labelTitle.Text = _encounter.Outcome switch
			{
				CombatOutcome.Victory => "Victory!",
				CombatOutcome.Defeat => "Defeat",
				CombatOutcome.Fled => "Fled",
				_ => "Combat",
			};
			_panelActions.Visible = false;
			_panelSpells.Visible = false;
			_panelLog.Height = 260;
			_buttonContinue.Visible = true;
			((Label)_buttonContinue.Content!).Text = _encounter.Outcome == CombatOutcome.Defeat
				? "Return to Title"
				: "Continue";
			return;
		}

		_labelTitle.Text = "Combat";
		_buttonContinue.Visible = false;
		_buttonSpell.Enabled = _encounter.CanCastAnySpell;
		_buttonSpell.Tooltip = "Choose a spell";
		_buttonItem.Enabled = _encounter.CanUseItem;
		_buttonItem.Tooltip = _encounter.FindUsableItem()?.Name;

		if (_spellPickerOpen)
		{
			_panelLog.Height = 120;
			_panelActions.Visible = false;
			_panelSpells.Visible = true;
			RefreshSpellButtons();
			return;
		}

		_panelLog.Height = 260;
		_panelSpells.Visible = false;
		_panelActions.Visible = true;
	}

	private void RefreshSpellButtons()
	{
		_panelSpellButtons.Widgets.Clear();
		var spells = _encounter.KnownSpells.Where(spell => spell.CombatEffect is not null).ToList();
		if (spells.Count == 0)
		{
			_panelSpellButtons.Widgets.Add(new Label { Text = "No combat spells known." });
			return;
		}

		foreach (var spell in spells)
		{
			var capturedSpell = spell;
			var button = new Button
			{
				Content = new Label { Text = $"{spell.Name} ({spell.ManaCost} MP)" },
				Enabled = _encounter.CanCastSpell(spell),
				Tooltip = spell.Description,
				MouseCursor = MouseCursorType.Hand,
			};
			button.Click += (_, _) => CastSpell(capturedSpell);
			_panelSpellButtons.Widgets.Add(button);
		}
	}
}
