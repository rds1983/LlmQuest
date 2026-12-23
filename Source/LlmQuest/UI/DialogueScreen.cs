using LlmQuest.Model;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class DialogueScreen
{
    private readonly DialogueRunner _runner;
    private readonly Action _onClosed;

    public DialogueScreen(DialogueRunner runner, Action onClosed)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(onClosed);

        _runner = runner;
        _onClosed = onClosed;

        BuildUI();
        Refresh();
    }

    private void Refresh()
    {
        if (_runner.IsFinished)
        {
            _onClosed();
            return;
        }

        var node = _runner.CurrentNode!;
        _labelSpeaker.Text = node.Speaker;
        _labelText.Text = node.Text;
        _panelChoices.Widgets.Clear();

        if (node.Choices.Count > 0)
        {
            var availableChoices = _runner.GetAvailableChoices();
            if (availableChoices.Count == 0)
            {
                AddChoiceButton("Leave", () =>
                {
                    _runner.Leave();
                    Refresh();
                });
            }
            else
            {
                foreach (var choice in availableChoices)
                {
                    var captured = choice;
                    AddChoiceButton(captured.Text, () =>
                    {
                        _runner.Choose(captured);
                        Refresh();
                    });
                }
            }
        }
        else
        {
            var label = node.Next is not null ? "Continue" : "Leave";
            AddChoiceButton(label, () =>
            {
                _runner.Advance();
                Refresh();
            });
        }
    }

    private void AddChoiceButton(string text, Action onClick)
    {
        var button = new Button
        {
            Content = new Label
            {
                Text = text,
                HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Center,
            },
        };
        button.Click += (_, _) => onClick();
        _panelChoices.Widgets.Add(button);
    }
}
