using Microsoft.Xna.Framework;

namespace LlmQuest.Rendering;

public static class ViewportFit
{
    public static Rectangle Fit(int contentWidth, int contentHeight, int viewportWidth, int viewportHeight)
    {
        if (contentWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(contentWidth), "Content width must be positive.");
        }

        if (contentHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(contentHeight), "Content height must be positive.");
        }

        if (viewportWidth <= 0 || viewportHeight <= 0)
        {
            return Rectangle.Empty;
        }

        var width = viewportWidth;
        var height = viewportHeight;

        if ((long)viewportWidth * contentHeight <= (long)viewportHeight * contentWidth)
        {
            height = Math.Max(1, (int)((long)contentHeight * viewportWidth / contentWidth));
        }
        else
        {
            width = Math.Max(1, (int)((long)contentWidth * viewportHeight / contentHeight));
        }

        var x = (viewportWidth - width) / 2;
        var y = (viewportHeight - height) / 2;
        return new Rectangle(x, y, width, height);
    }
}
