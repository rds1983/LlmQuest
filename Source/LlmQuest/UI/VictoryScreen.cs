using LlmQuest.Model;

namespace LlmQuest.UI;

public partial class VictoryScreen
{
    public VictoryScreen(Quest quest, Action onRestart, Action onQuit)
    {
        ArgumentNullException.ThrowIfNull(quest);
        ArgumentNullException.ThrowIfNull(onRestart);
        ArgumentNullException.ThrowIfNull(onQuit);

        BuildUI();

        _labelQuestName.Text = quest.Name;
        _labelText.Text = quest.VictoryText;
        _buttonRestart.Click += (_, _) => onRestart();
        _buttonQuit.Click += (_, _) => onQuit();
    }
}
