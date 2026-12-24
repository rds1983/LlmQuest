using LlmQuest.Model;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class CombatScreen
{
	private readonly CombatEncounter _encounter;
	private readonly Action _onExit;
	private readonly Action _onDefeat;

	public CombatScreen(CombatEncounter encounter, Action onExit, Action onDefeat)
	{
		ArgumentNullException.ThrowIfNull(encounter);
		ArgumentNullException.ThrowIfNull(onExit);
		ArgumentNullException.ThrowIfNull(onDefeat);

		_encounter = encounter;
		_onExit = onExit;
		_onDefeat = onDefeat;

		BuildUI();
		_buttonAttack.Click += (_, _) => Perform(() => _encounter.Attack());
		_buttonSpell.Click += (_, _) => Perform(() => _encounter.CastSpell());
		_buttonItem.Click += (_, _) => Perform(() => _encounter.UseItem());
		_buttonFlee.Click += (_, _) => Perform(() => _encounter.TryFlee());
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
			_labelTitle.Text = _encounter.Outcome switch
			{
				CombatOutcome.Victory => "Victory!",
				CombatOutcome.Defeat => "Defeat",
				CombatOutcome.Fled => "Fled",
				_ => "Combat",
			};
			_panelActions.Visible = false;
			_buttonContinue.Visible = true;
			((Label)_buttonContinue.Content!).Text = _encounter.Outcome == CombatOutcome.Defeat
				? "Return to Title"
				: "Continue";
			return;
		}

		_labelTitle.Text = "Combat";
		_panelActions.Visible = true;
		_buttonContinue.Visible = false;
		_buttonSpell.Enabled = _encounter.CanCastSpell;
		_buttonSpell.Tooltip = $"Costs {CombatRules.SpellManaCost} mana";
		_buttonItem.Enabled = _encounter.CanUseItem;
		_buttonItem.Tooltip = _encounter.FindUsableItem()?.Name;
	}
}
