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
}
