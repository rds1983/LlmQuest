namespace LlmQuest.UI;

public partial class TitleScreen
{
	public TitleScreen(
		bool hasSaves,
		Action onContinue,
		Action onNewGame,
		Action onLoad,
		Action onOptions,
		Action onQuit)
	{
		ArgumentNullException.ThrowIfNull(onContinue);
		ArgumentNullException.ThrowIfNull(onNewGame);
		ArgumentNullException.ThrowIfNull(onLoad);
		ArgumentNullException.ThrowIfNull(onOptions);
		ArgumentNullException.ThrowIfNull(onQuit);

		BuildUI();

		_menuItemContinue.Enabled = hasSaves;
		_menuItemLoad.Enabled = hasSaves;
		_menuItemContinue.Selected += (_, _) => onContinue();
		_menuItemNewGame.Selected += (_, _) => onNewGame();
		_menuItemLoad.Selected += (_, _) => onLoad();
		_menuItemOptions.Selected += (_, _) => onOptions();
		_menuItemQuit.Selected += (_, _) => onQuit();
	}
}
