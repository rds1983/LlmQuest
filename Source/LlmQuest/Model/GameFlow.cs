namespace LlmQuest.Model;

public sealed class GameFlow
{
    public GameMode Mode { get; private set; } = GameMode.Title;

    public event EventHandler? Changed;

    public bool StartNewGame()
    {
        if (Mode == GameMode.Playing)
        {
            return false;
        }

        Mode = GameMode.Playing;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool CompleteQuest()
    {
        if (Mode != GameMode.Playing)
        {
            return false;
        }

        Mode = GameMode.Victory;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool ReturnToTitle()
    {
        if (Mode == GameMode.Title)
        {
            return false;
        }

        Mode = GameMode.Title;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
