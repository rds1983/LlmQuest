namespace LlmQuest.UI;

public partial class ErrorScreen
{
	public ErrorScreen(string message, Action onQuit)
	{
		ArgumentNullException.ThrowIfNull(onQuit);

		BuildUI();
		_labelMessage.Text = message;
		_buttonQuit.Click += (_, _) => onQuit();
	}
}
