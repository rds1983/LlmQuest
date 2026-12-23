namespace LlmQuest.Model;

public sealed class AdventureState
{
    public Verb? SelectedVerb { get; private set; }

    public string NarrationText { get; private set; } = string.Empty;

    public event EventHandler? Changed;

    public void SelectVerb(Verb verb)
    {
        if (SelectedVerb == verb)
        {
            return;
        }

        SelectedVerb = verb;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Say(string text)
    {
        text ??= string.Empty;
        if (NarrationText == text)
        {
            return;
        }

        NarrationText = text;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
