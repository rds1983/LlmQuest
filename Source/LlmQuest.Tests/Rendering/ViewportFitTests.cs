using LlmQuest.Rendering;
using Microsoft.Xna.Framework;

namespace LlmQuest.Tests.Rendering;

public class ViewportFitTests
{
    [Fact]
    public void Fit_SameAspect_FillsViewport()
    {
        Assert.Equal(new Rectangle(0, 0, 1280, 720), ViewportFit.Fit(1600, 900, 1280, 720));
    }

    [Fact]
    public void Fit_WiderViewport_PillarboxesHorizontally()
    {
        Assert.Equal(new Rectangle(249, 0, 1422, 800), ViewportFit.Fit(1600, 900, 1920, 800));
    }

    [Fact]
    public void Fit_TallerViewport_LetterboxesVertically()
    {
        Assert.Equal(new Rectangle(0, 119, 1000, 562), ViewportFit.Fit(1600, 900, 1000, 800));
    }

    [Fact]
    public void Fit_ZeroViewport_ReturnsEmpty()
    {
        Assert.Equal(Rectangle.Empty, ViewportFit.Fit(1600, 900, 0, 720));
        Assert.Equal(Rectangle.Empty, ViewportFit.Fit(1600, 900, 1280, 0));
    }

    [Theory]
    [InlineData(0, 900)]
    [InlineData(-1, 900)]
    [InlineData(1600, 0)]
    public void Fit_NonPositiveContent_Throws(int contentWidth, int contentHeight)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ViewportFit.Fit(contentWidth, contentHeight, 1280, 720));
    }

    [Fact]
    public void Fit_TinyViewport_KeepsAtLeastOnePixel()
    {
        var rect = ViewportFit.Fit(1600, 900, 1, 1);

        Assert.Equal(1, rect.Width);
        Assert.Equal(1, rect.Height);
    }

    [Fact]
    public void TryGetContentPoint_SameSize_IsIdentity()
    {
        var found = ViewportFit.TryGetContentPoint(
            new Rectangle(0, 0, 1600, 900), 1600, 900, new Point(123, 456), out var contentPoint);

        Assert.True(found);
        Assert.Equal(new Point(123, 456), contentPoint);
    }

    [Fact]
    public void TryGetContentPoint_ScaledViewport_MapsProportionally()
    {
        var found = ViewportFit.TryGetContentPoint(
            new Rectangle(0, 0, 1280, 720), 1600, 900, new Point(640, 360), out var contentPoint);

        Assert.True(found);
        Assert.Equal(new Point(800, 450), contentPoint);
    }

    [Fact]
    public void TryGetContentPoint_LetterboxedViewport_IgnoresBarsAndMapsContent()
    {
        var destination = ViewportFit.Fit(1600, 900, 1000, 800);
        Assert.Equal(new Rectangle(0, 119, 1000, 562), destination);

        Assert.False(ViewportFit.TryGetContentPoint(destination, 1600, 900, new Point(500, 118), out _));
        Assert.False(ViewportFit.TryGetContentPoint(destination, 1600, 900, new Point(0, 681), out _));

        var topLeft = ViewportFit.TryGetContentPoint(destination, 1600, 900, new Point(0, 119), out var topLeftPoint);
        Assert.True(topLeft);
        Assert.Equal(new Point(0, 0), topLeftPoint);

        var bottomRight = ViewportFit.TryGetContentPoint(destination, 1600, 900, new Point(999, 680), out var bottomRightPoint);
        Assert.True(bottomRight);
        Assert.Equal(new Point(1598, 898), bottomRightPoint);
    }

    [Fact]
    public void TryGetContentPoint_PillarboxedViewport_RejectsSideBars()
    {
        var destination = ViewportFit.Fit(1600, 900, 1920, 800);
        Assert.Equal(new Rectangle(249, 0, 1422, 800), destination);

        Assert.False(ViewportFit.TryGetContentPoint(destination, 1600, 900, new Point(248, 100), out _));
        var found = ViewportFit.TryGetContentPoint(destination, 1600, 900, new Point(249, 0), out var contentPoint);
        Assert.True(found);
        Assert.Equal(new Point(0, 0), contentPoint);
    }

    [Fact]
    public void MapContentRectToViewport_ScaledViewport_ScalesRect()
    {
        var mapped = ViewportFit.MapContentRectToViewport(
            new Rectangle(0, 0, 1280, 720), 1600, 900, new Rectangle(300, 430, 300, 280));

        Assert.Equal(new Rectangle(240, 344, 240, 224), mapped);
    }

    [Fact]
    public void MapContentRectToViewport_LetterboxedViewport_IncludesOffset()
    {
        var destination = ViewportFit.Fit(1600, 900, 1000, 800);

        var mapped = ViewportFit.MapContentRectToViewport(
            destination, 1600, 900, new Rectangle(0, 0, 1600, 900));

        Assert.Equal(destination, mapped);
    }
}
