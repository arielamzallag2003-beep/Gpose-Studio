using System;
using System.Linq;
using GPoseStudio;
using Xunit;

public class GuideLinesTests
{
    [Fact]
    public void SpiralIsOneUnbrokenCurveInsideTheFrame()
    {
        var l = GuideLines.Spiral(0);
        Assert.Equal((0f, 0f), (MathF.Round(l[0].X0, 4), MathF.Round(l[0].Y0, 4)));
        for (int i = 1; i < l.Count; i++)
        {
            Assert.Equal(l[i - 1].X1, l[i].X0, 4);
            Assert.Equal(l[i - 1].Y1, l[i].Y0, 4);
        }
        Assert.All(l, s => { Assert.InRange(s.X1, -1e-4f, 1.0001f); Assert.InRange(s.Y1, -1e-4f, 1.0001f); });
        Assert.Equal(0.7236f, l[^1].X1, 1);
        Assert.Equal(0.2764f, l[^1].Y1, 1);
    }

    [Theory]
    [InlineData(1, true, false)]
    [InlineData(2, false, true)]
    [InlineData(3, true, true)]
    public void TurningMirrorsTheSpiral(int turn, bool x, bool y)
    {
        var a = GuideLines.Spiral(0)[^1];
        var b = GuideLines.Spiral(turn)[^1];
        Assert.Equal(x ? 1f - a.X1 : a.X1, b.X1, 4);
        Assert.Equal(y ? 1f - a.Y1 : a.Y1, b.Y1, 4);
    }

    [Theory]
    [InlineData(16f / 9f)]
    [InlineData(1f)]
    [InlineData(0.8f)]
    public void TrianglesMeetTheDiagonalSquarelyInPixels(float aspect)
    {
        var l = GuideLines.Triangle(aspect, 0);
        float dx = (l[0].X1 - l[0].X0) * aspect, dy = l[0].Y1 - l[0].Y0;
        foreach (var s in l.Skip(1))
        {
            Assert.Equal(0f, dx * (s.X1 - s.X0) * aspect + dy * (s.Y1 - s.Y0), 4);
            Assert.Equal(1f, s.X1 + s.Y1, 4);
        }
    }

    [Fact]
    public void MarginIsTheSameWidthAllRound()
    {
        var l = GuideLines.MarginFrame(16f / 9f);
        Assert.Equal(l[0].X0 * 16f / 9f, l[0].Y0, 4);
    }

    [Fact]
    public void BurningBlendsOnceWhereLinesCross()
    {
        const int W = 200, H = 120;
        var px = new byte[W * H * 4];
        GuideLines.Burn(px, W, H, GuideLines.Diagonals(), 3f, 0.5f);
        Assert.InRange(Enumerable.Range(0, W * H).Max(i => px[i * 4]), 126, 129);
        Assert.InRange(px[(60 * W + 100) * 4], 120, 129);
        Assert.Equal(0, px[(60 * W + 10) * 4]);
        Assert.All(Enumerable.Range(0, W * H), i => Assert.Equal(0, px[i * 4 + 3]));
    }

    [Fact]
    public void BurningSurvivesTinyAndSteepFrames()
    {
        foreach (var (w, h) in new[] { (1, 1), (3, 900), (900, 3) })
        {
            var px = new byte[w * h * 4];
            var all = new PluginConfig { GuideDiagonals = true, GuideTriangle = true, GuideSpiral = true, GuideMargin = true };
            GuideLines.Burn(px, w, h, GuideLines.For(all, (float)w / h), 4.8f, 1f);
        }
    }

    [Fact]
    public void GuidesAndBlurCheckStayOutOfLooks()
    {
        foreach (var k in new[] { "GuideDiagonals", "GuideTriangle", "GuideSpiral", "GuideMargin", "GuideTurn", "DebugShowBlur" })
            Assert.Contains(k, LookStore.Exclude);
    }
}
