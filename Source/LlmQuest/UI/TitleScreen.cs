namespace LlmQuest.UI;

public partial class TitleScreen
{
    public TitleScreen(Action onNewGame, Action onQuit)
    {
        ArgumentNullException.ThrowIfNull(onNewGame);
        ArgumentNullException.ThrowIfNull(onQuit);

        BuildUI();

        _menuItemNewGame.Selected += (_, _) => onNewGame();
        _menuItemQuit.Selected += (_, _) => onQuit();
    }
}
