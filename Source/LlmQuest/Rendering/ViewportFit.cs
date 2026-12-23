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

    public static bool TryGetContentPoint(
        Rectangle destination,
        int contentWidth,
        int contentHeight,
        Point viewportPoint,
        out Point contentPoint)
    {
        if (contentWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(contentWidth), "Content width must be positive.");
        }

        if (contentHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(contentHeight), "Content height must be positive.");
        }

        contentPoint = default;
        if (destination.Width <= 0 || destination.Height <= 0 || !destination.Contains(viewportPoint))
        {
            return false;
        }

        var x = (int)((long)(viewportPoint.X - destination.X) * contentWidth / destination.Width);
        var y = (int)((long)(viewportPoint.Y - destination.Y) * contentHeight / destination.Height);
        contentPoint = new Point(x, y);
        return true;
    }

    public static Rectangle MapContentRectToViewport(
        Rectangle destination,
        int contentWidth,
        int contentHeight,
        Rectangle contentRect)
    {
        if (contentWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(contentWidth), "Content width must be positive.");
        }

        if (contentHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(contentHeight), "Content height must be positive.");
        }

        if (destination.Width <= 0 || destination.Height <= 0)
        {
            return Rectangle.Empty;
        }

        var left = destination.X + (int)((long)contentRect.X * destination.Width / contentWidth);
        var top = destination.Y + (int)((long)contentRect.Y * destination.Height / contentHeight);
        var right = destination.X + (int)((long)contentRect.Right * destination.Width / contentWidth);
        var bottom = destination.Y + (int)((long)contentRect.Bottom * destination.Height / contentHeight);
        return new Rectangle(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }
}
