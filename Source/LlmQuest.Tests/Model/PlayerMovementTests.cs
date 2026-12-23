using LlmQuest.Model;
using Microsoft.Xna.Framework;

namespace LlmQuest.Tests.Model;

public class PlayerMovementTests
{
    [Fact]
    public void Constructor_SetsPosition_AndIsNotMoving()
    {
        var movement = new PlayerMovement(new Vector2(10, 20));

        Assert.Equal(10f, movement.Position.X);
        Assert.Equal(20f, movement.Position.Y);
        Assert.False(movement.IsMoving);
        Assert.Null(movement.Destination);
    }

    [Fact]
    public void MoveTo_SetsDestination_AndMakesMoving()
    {
        var movement = new PlayerMovement(Vector2.Zero);

        movement.MoveTo(new Vector2(100, 0));

        Assert.True(movement.IsMoving);
        Assert.True(movement.Destination.HasValue);
        Assert.Equal(new Vector2(100, 0), movement.Destination.Value);
    }

    [Fact]
    public void Update_WithoutDestination_ReturnsFalseAndKeepsPosition()
    {
        var movement = new PlayerMovement(new Vector2(5, 6));

        Assert.False(movement.Update(1.0));
        Assert.Equal(new Vector2(5, 6), movement.Position);
    }

    [Fact]
    public void Update_MovesAtSpeedTimesElapsedTime_WithoutArrivingYet()
    {
        var movement = new PlayerMovement(Vector2.Zero);
        movement.MoveTo(new Vector2(300, 400));

        var arrived = movement.Update(0.5);

        Assert.False(arrived);
        Assert.True(movement.IsMoving);
        Assert.Equal(120f, movement.Position.X, 3);
        Assert.Equal(160f, movement.Position.Y, 3);
    }

    [Fact]
    public void Update_StepsTowardTarget_AndArrivesExactly()
    {
        var movement = new PlayerMovement(Vector2.Zero);
        movement.MoveTo(new Vector2(400, 0));

        Assert.False(movement.Update(0.25));
        Assert.Equal(100f, movement.Position.X, 3);

        Assert.False(movement.Update(0.25));
        Assert.Equal(200f, movement.Position.X, 3);

        Assert.False(movement.Update(0.25));
        Assert.Equal(300f, movement.Position.X, 3);

        Assert.True(movement.Update(0.25));
        Assert.Equal(new Vector2(400, 0), movement.Position);
        Assert.False(movement.IsMoving);
        Assert.Null(movement.Destination);

        Assert.False(movement.Update(0.25));
    }

    [Fact]
    public void Update_LargeStep_ClampsToDestination()
    {
        var movement = new PlayerMovement(Vector2.Zero);
        movement.MoveTo(new Vector2(100, 0));

        var arrived = movement.Update(10);

        Assert.True(arrived);
        Assert.Equal(new Vector2(100, 0), movement.Position);
        Assert.False(movement.IsMoving);
    }

    [Fact]
    public void Update_AlreadyAtDestination_ArrivesOnFirstUpdate()
    {
        var movement = new PlayerMovement(new Vector2(50, 50));
        movement.MoveTo(new Vector2(50, 50));

        Assert.True(movement.Update(1.0 / 60));
        Assert.Equal(new Vector2(50, 50), movement.Position);
        Assert.False(movement.IsMoving);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.5)]
    [InlineData(double.NaN)]
    public void Update_NonPositiveOrNaNEllapsed_DoesNotMove(double elapsed)
    {
        var movement = new PlayerMovement(Vector2.Zero);
        movement.MoveTo(new Vector2(400, 0));

        Assert.False(movement.Update(elapsed));
        Assert.Equal(Vector2.Zero, movement.Position);
        Assert.True(movement.IsMoving);
    }

    [Fact]
    public void Update_IsFrameRateIndependent_ForSameTotalTime()
    {
        var single = new PlayerMovement(Vector2.Zero);
        single.MoveTo(new Vector2(400, 0));
        single.Update(0.5);

        var stepped = new PlayerMovement(Vector2.Zero);
        stepped.MoveTo(new Vector2(400, 0));
        for (var i = 0; i < 30; i++)
        {
            stepped.Update(0.5 / 30);
        }

        Assert.Equal(single.Position.X, stepped.Position.X, 2);
        Assert.Equal(single.Position.Y, stepped.Position.Y, 2);
    }
}
