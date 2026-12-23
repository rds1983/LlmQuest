using LlmQuest.Model;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class JournalScreen
{
	private static readonly Color HeadingColor = Color.Gold;

	private readonly Action _onBack;

	public JournalScreen(IReadOnlyList<QuestStatus> entries, Action onBack)
	{
		ArgumentNullException.ThrowIfNull(entries);
		ArgumentNullException.ThrowIfNull(onBack);

		_onBack = onBack;

		BuildUI();
		Populate(entries);
		_buttonBack.Click += (_, _) => _onBack();
	}

	private void Populate(IReadOnlyList<QuestStatus> entries)
	{
		_panelEntries.Widgets.Clear();
		var active = entries.Where(entry => !entry.IsCompleted).ToList();
		var completed = entries.Where(entry => entry.IsCompleted).ToList();
		_labelEmpty.Visible = entries.Count == 0;

		if (active.Count > 0)
		{
			AddHeading("Active Quests");
			foreach (var entry in active)
			{
				AddQuestEntry(entry, includeVictoryText: false, includeDescription: true);
			}
		}

		if (completed.Count > 0)
		{
			AddHeading("Completed Quests");
			foreach (var entry in completed)
			{
				AddQuestEntry(entry, includeVictoryText: true, includeDescription: false);
			}
		}
	}

	private void AddHeading(string text)
	{
		_panelEntries.Widgets.Add(new Label
		{
			Text = text,
			TextColor = HeadingColor,
		});
	}

	private void AddQuestEntry(QuestStatus status, bool includeVictoryText, bool includeDescription)
	{
		_panelEntries.Widgets.Add(new Label
		{
			Text = status.Quest.Name,
		});

		if (includeDescription && !string.IsNullOrWhiteSpace(status.Quest.Description))
		{
			AddBody(status.Quest.Description);
		}

		if (includeVictoryText && !string.IsNullOrWhiteSpace(status.Quest.VictoryText))
		{
			AddBody(status.Quest.VictoryText);
		}

		foreach (var objective in status.Objectives)
		{
			AddBody($"{(objective.IsCompleted ? "[x]" : "[ ]")} {objective.Objective.Text}");
		}
	}

	private void AddBody(string text)
	{
		_panelEntries.Widgets.Add(new Label
		{
			Text = text,
			Wrap = true,
			Width = 960,
		});
	}
}
