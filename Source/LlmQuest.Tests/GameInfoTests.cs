namespace LlmQuest.Tests;

public class GameInfoTests
{
    [Fact]
    public void Title_IsLlmQuest()
    {
        Assert.Equal("LLM Quest", GameInfo.Title);
    }
}
