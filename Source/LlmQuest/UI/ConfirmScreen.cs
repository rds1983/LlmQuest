namespace LlmQuest.UI;

public partial class ConfirmScreen
{
	public ConfirmScreen(string title, string message, Action onConfirm, Action onCancel)
	{
		ArgumentNullException.ThrowIfNull(title);
		ArgumentNullException.ThrowIfNull(message);
		ArgumentNullException.ThrowIfNull(onConfirm);
		ArgumentNullException.ThrowIfNull(onCancel);

		BuildUI();

		_labelTitle.Text = title;
		_labelMessage.Text = message;
		_buttonConfirm.Click += (_, _) => onConfirm();
		_buttonCancel.Click += (_, _) => onCancel();
	}
}
