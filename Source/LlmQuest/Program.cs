namespace LlmQuest;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var game = new LlmQuestGame();
        game.Run();
    }
}
