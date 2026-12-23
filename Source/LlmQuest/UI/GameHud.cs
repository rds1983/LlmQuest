using LlmQuest.Model;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class GameHud
{
    private static readonly Color DefaultTextColor = new(0xF0, 0xEA, 0xD6);
    private static readonly Color SelectedTextColor = Color.Gold;

    private readonly AdventureState _state;
    private readonly Dictionary<Verb, Label> _verbLabels;

    public GameHud(AdventureState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _state = state;
        BuildUI();

        _verbLabels = new Dictionary<Verb, Label>
        {
            [Verb.Walk] = GetLabel(_buttonWalk),
            [Verb.Look] = GetLabel(_buttonLook),
            [Verb.Take] = GetLabel(_buttonTake),
            [Verb.Use] = GetLabel(_buttonUse),
            [Verb.Talk] = GetLabel(_buttonTalk),
        };

        _buttonWalk.Click += (_, _) => _state.SelectVerb(Verb.Walk);
        _buttonLook.Click += (_, _) => _state.SelectVerb(Verb.Look);
        _buttonTake.Click += (_, _) => _state.SelectVerb(Verb.Take);
        _buttonUse.Click += (_, _) => _state.SelectVerb(Verb.Use);
        _buttonTalk.Click += (_, _) => _state.SelectVerb(Verb.Talk);

        _state.Changed += (_, _) => Refresh();
        Refresh();
    }

    public void SetHoverName(string? hotspotName)
    {
        _labelHover.Text = hotspotName ?? string.Empty;
    }

    public bool IsPointOverHud(Point point)
    {
        return _panelBottom.ContainsGlobalPoint(point);
    }

    private void Refresh()
    {
        foreach (var pair in _verbLabels)
        {
            pair.Value.TextColor = _state.SelectedVerb == pair.Key ? SelectedTextColor : DefaultTextColor;
        }

        _labelNarration.Text = _state.NarrationText;
    }

    private static Label GetLabel(Button button)
    {
        return button.Content as Label
            ?? throw new InvalidOperationException($"Button '{button.Id}' does not have a label.");
    }
}
