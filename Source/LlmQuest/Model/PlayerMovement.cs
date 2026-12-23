using Microsoft.Xna.Framework;

namespace LlmQuest.Model;

public sealed class PlayerMovement
{
    public const float DefaultSpeed = 400f;

    public PlayerMovement(Vector2 startPosition)
    {
        Position = startPosition;
    }

    public Vector2 Position { get; private set; }

    public Vector2? Destination { get; private set; }

    public bool IsMoving => Destination is not null;

    public void MoveTo(Vector2 destination)
    {
        Destination = destination;
    }

    public bool Update(double elapsedSeconds)
    {
        if (Destination is not Vector2 destination)
        {
            return false;
        }

        if (elapsedSeconds <= 0 || double.IsNaN(elapsedSeconds))
        {
            return false;
        }

        var delta = destination - Position;
        var distance = delta.Length();
        var step = (float)(DefaultSpeed * elapsedSeconds);
        if (distance <= step)
        {
            Position = destination;
            Destination = null;
            return true;
        }

        Position += delta / distance * step;
        return false;
    }
}
