using LlmQuest.Model;

namespace LlmQuest.Tests.Model;

public class GameFlowTests
{
    [Fact]
    public void InitialMode_IsTitle()
    {
        Assert.Equal(GameMode.Title, new GameFlow().Mode);
    }

    [Fact]
    public void StartNewGame_FromTitle_TransitionsToPlayingAndRaisesChanged()
    {
        var flow = new GameFlow();
        var changedCount = 0;
        flow.Changed += (_, _) => changedCount++;

        var changed = flow.StartNewGame();

        Assert.True(changed);
        Assert.Equal(GameMode.Playing, flow.Mode);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void StartNewGame_FromPlaying_ReturnsFalseAndDoesNotRaiseChanged()
    {
        var flow = new GameFlow();
        flow.StartNewGame();
        var changedCount = 0;
        flow.Changed += (_, _) => changedCount++;

        var changed = flow.StartNewGame();

        Assert.False(changed);
        Assert.Equal(GameMode.Playing, flow.Mode);
        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void StartNewGame_FromVictory_TransitionsToPlaying()
    {
        var flow = new GameFlow();
        flow.StartNewGame();
        flow.CompleteQuest();

        var changed = flow.StartNewGame();

        Assert.True(changed);
        Assert.Equal(GameMode.Playing, flow.Mode);
    }

    [Fact]
    public void CompleteQuest_FromPlaying_TransitionsToVictory()
    {
        var flow = new GameFlow();
        flow.StartNewGame();
        var changedCount = 0;
        flow.Changed += (_, _) => changedCount++;

        var changed = flow.CompleteQuest();

        Assert.True(changed);
        Assert.Equal(GameMode.Victory, flow.Mode);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void CompleteQuest_FromTitle_ReturnsFalseAndDoesNotRaiseChanged()
    {
        var flow = new GameFlow();
        var changedCount = 0;
        flow.Changed += (_, _) => changedCount++;

        var changed = flow.CompleteQuest();

        Assert.False(changed);
        Assert.Equal(GameMode.Title, flow.Mode);
        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void CompleteQuest_FromVictory_ReturnsFalseAndDoesNotRaiseChanged()
    {
        var flow = new GameFlow();
        flow.StartNewGame();
        flow.CompleteQuest();
        var changedCount = 0;
        flow.Changed += (_, _) => changedCount++;

        var changed = flow.CompleteQuest();

        Assert.False(changed);
        Assert.Equal(GameMode.Victory, flow.Mode);
        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void ReturnToTitle_FromPlaying_TransitionsToTitle()
    {
        var flow = new GameFlow();
        flow.StartNewGame();
        var changedCount = 0;
        flow.Changed += (_, _) => changedCount++;

        var changed = flow.ReturnToTitle();

        Assert.True(changed);
        Assert.Equal(GameMode.Title, flow.Mode);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void ReturnToTitle_FromVictory_TransitionsToTitle()
    {
        var flow = new GameFlow();
        flow.StartNewGame();
        flow.CompleteQuest();

        var changed = flow.ReturnToTitle();

        Assert.True(changed);
        Assert.Equal(GameMode.Title, flow.Mode);
    }

    [Fact]
    public void ReturnToTitle_FromTitle_ReturnsFalseAndDoesNotRaiseChanged()
    {
        var flow = new GameFlow();
        var changedCount = 0;
        flow.Changed += (_, _) => changedCount++;

        var changed = flow.ReturnToTitle();

        Assert.False(changed);
        Assert.Equal(GameMode.Title, flow.Mode);
        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void FullLifecycle_TitlePlayingVictoryTitlePlaying()
    {
        var flow = new GameFlow();

        Assert.True(flow.StartNewGame());
        Assert.Equal(GameMode.Playing, flow.Mode);

        Assert.True(flow.CompleteQuest());
        Assert.Equal(GameMode.Victory, flow.Mode);

        Assert.True(flow.ReturnToTitle());
        Assert.Equal(GameMode.Title, flow.Mode);

        Assert.True(flow.StartNewGame());
        Assert.Equal(GameMode.Playing, flow.Mode);
    }
}
