using System;
using System.Collections.Generic;
using GPoseStudio;
using Xunit;

public class LiquidPaintTests
{
    private static float[] Dab(float x, float y, float r, bool start = true, bool erase = false)
        => new[] { x, y, r, Painting.Kind(erase, start, false, false), 0f, 0f, 1f, 1f, 1f, 1f };

    private static float[] Line(float x0, float y0, float x1, float y1, float r, int n = 10, bool erase = false)
    {
        var s = new List<float>();
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            s.AddRange(Dab(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, r, i == 0, erase));
        }
        return s.ToArray();
    }

    private static readonly string[] Round = { BrushLibrary.RoundKey };
    private static byte[] Mask(float[] one, float[] two)
    {
        LiquidPaint.Reset();
        return LiquidPaint.BuildMask(one, Round, two, Round, 16f / 9f);
    }

    private static byte At(byte[] m, int x, int y, int ch) => m[(y * LiquidPaint.MaskW + x) * LiquidPaint.Channels + ch];

    [Fact]
    public void AStrokeIsMarkedSoUndoTakesBackExactlyThatStroke()
    {
        var a = Painting.Append(Array.Empty<float>(), Line(0.1f, 0.1f, 0.3f, 0.1f, 0.02f));
        var b = Painting.Append(a, Line(0.5f, 0.5f, 0.6f, 0.6f, 0.05f, 4, erase: true));
        Assert.Equal(2, Painting.StrokeCount(b));
        Assert.True(Painting.IsErase(b[a.Length + 3]) && Painting.IsStrokeStart(b[a.Length + 3]));
        Assert.Equal(a, Painting.UndoStroke(b));
        Assert.Empty(Painting.UndoStroke(a));
        Assert.Empty(Painting.UndoStroke(Array.Empty<float>()));
    }

    [Fact]
    public void ErasingTakesPaintAwayAndPaintingAgainPutsItBack()
    {
        var paint = Dab(0.5f, 0.5f, 0.1f);
        int cx = LiquidPaint.MaskW / 2, cy = LiquidPaint.MaskH / 2;
        var m = Mask(paint, Array.Empty<float>());
        Assert.Equal(255, At(m, cx, cy, 0));
        Assert.Equal(0, At(m, cx + 200, cy, 0));
        Assert.Equal(0, At(m, cx, cy, 1));

        var erased = Painting.Append(paint, Dab(0.5f, 0.5f, 0.05f, erase: true));
        Assert.Equal(0, At(Mask(erased, Array.Empty<float>()), cx, cy, 0));
        var again = Painting.Append(erased, Dab(0.5f, 0.5f, 0.03f));
        Assert.Equal(255, At(Mask(again, Array.Empty<float>()), cx, cy, 0));
    }

    [Fact]
    public void ALightEraserStillClearsEverythingUnderItsBody()
    {
        var paint = Dab(0.5f, 0.5f, 0.1f);
        var eraser = Dab(0.5f, 0.5f, 0.06f, erase: true);
        eraser[9] = 0.1f;
        var m = Mask(Painting.Append(paint, eraser), Array.Empty<float>());
        int cx = LiquidPaint.MaskW / 2, cy = LiquidPaint.MaskH / 2;
        for (int dx = -20; dx <= 20; dx += 5) Assert.Equal(0, At(m, cx + dx, cy, 0));
    }

    [Fact]
    public void EachPaintedPixelKnowsWhereItsDabTouchedDownAndADripCarriesIt()
    {
        LiquidPaint.Reset();
        var one = Painting.Append(Dab(0.25f, 0.3f, 0.03f), Dab(0.75f, 0.3f, 0.03f, start: false));
        var m = LiquidPaint.BuildMask(one, Round, Array.Empty<float>(), Round, 16f / 9f, out var an);
        int W = LiquidPaint.MaskW, H = LiquidPaint.MaskH;
        (float X, float Y) Anchor(int x, int y, int s) => (an[(y * W + x) * 4 + s * 2] / 65535f, an[(y * W + x) * 4 + s * 2 + 1] / 65535f);

        int y0 = (int)(0.3f * H);
        var left = Anchor((int)(0.25f * W) + 3, y0, 0);
        var right = Anchor((int)(0.75f * W) - 3, y0, 0);
        Assert.Equal(0.25f, left.X, 2); Assert.Equal(0.3f, left.Y, 2);
        Assert.Equal(0.75f, right.X, 2);
        var below = Anchor((int)(0.25f * W), y0 + 60, 0);
        Assert.Equal(0.25f, below.X, 2);
        Assert.Equal((0f, 0f), Anchor(W / 2, y0, 0));
        Assert.Equal((0f, 0f), Anchor((int)(0.25f * W), y0, 1));
        Assert.Equal(255, At(m, (int)(0.25f * W), y0, 0));
    }

    [Fact]
    public void ADabIsRoundInTheFrameWhateverItsShape()
    {
        var m = Mask(Dab(0.5f, 0.5f, 0.1f), Array.Empty<float>());
        int cx = LiquidPaint.MaskW / 2, cy = LiquidPaint.MaskH / 2;
        float ry = 0.1f * LiquidPaint.MaskH, rx = 0.1f / (16f / 9f) * LiquidPaint.MaskW;
        Assert.True(At(m, cx + (int)(rx * 0.5f), cy, 0) > 240 && At(m, cx, cy + (int)(ry * 0.5f), 0) > 240);
        Assert.Equal(0, At(m, cx + (int)(rx * 1.05f) + 1, cy, 0));
        Assert.Equal(0, At(m, cx, cy + (int)(ry * 1.05f) + 1, 0));
    }

    [Fact]
    public void BelowPaintTheDistanceToItCountsUpAndAboveThereIsNone()
    {
        var m = Mask(Array.Empty<float>(), Line(0.2f, 0.5f, 0.8f, 0.5f, 0.02f, 60));
        int x = LiquidPaint.MaskW / 2, mid = LiquidPaint.MaskH / 2;
        Assert.Equal(0, At(m, x, mid, 3));
        Assert.Equal(255, At(m, x, 10, 3));
        int edge = mid;
        while (At(m, x, edge + 1, 1) >= 128) edge++;
        Assert.Equal(1, At(m, x, edge + 1, 3));
        Assert.Equal(30, At(m, x, edge + 30, 3));
        Assert.Equal(255, At(m, 5, mid + 30, 3));
    }

    [Fact]
    public void AnythingOddInALookFileIsCleanedOrDropped()
    {
        var raw = new List<float>();
        raw.AddRange(Dab(0.5f, 0.5f, 0.05f));
        raw.AddRange(new[] { float.NaN, 0.5f, 0.05f, 1f, 0f, 0f, 1f, 1f, 1f, 1f });
        raw.AddRange(new[] { 9f, -9f, 5f, 7f, 900f, 0f, 9f, 9f, 9f, 9f });
        raw.AddRange(new[] { 0.2f, 0.2f, 0f, 1f, 0f, 0f, 1f, 1f, 1f, 1f });
        raw.AddRange(new[] { 0.1f, 0.1f });
        var s = Painting.Sanitise(raw.ToArray());
        Assert.Equal(2 * Painting.Stride, s.Length);
        Assert.Equal(Dab(0.5f, 0.5f, 0.05f), s[..Painting.Stride]);
        Assert.Equal(new[] { 1.5f, -0.5f, 1.5f }, s[Painting.Stride..(Painting.Stride + 3)]);
        Assert.Equal(255f, s[Painting.Stride + 4]);
        Assert.Equal(1f, s[Painting.Stride + 9]);
        Assert.Empty(Painting.Sanitise(null));

        var huge = new float[(Painting.MaxDabs + 50) * Painting.Stride];
        for (int i = 0; i < huge.Length; i += Painting.Stride) { huge[i + 2] = 0.01f; huge[i + 3] = 1f; huge[i + 9] = 1f; }
        Assert.Equal(Painting.MaxDabs * Painting.Stride, Painting.Sanitise(huge).Length);
    }

    [Fact]
    public void AFullPaintingKeepsWhatIsThereAndTakesOnlyWhatFits()
    {
        var full = new float[Painting.MaxDabs * Painting.Stride];
        for (int i = 0; i < full.Length; i += Painting.Stride) { full[i] = 0.25f; full[i + 2] = 0.01f; full[i + 3] = 1f; full[i + 9] = 1f; }
        full[3] = 2f;
        Assert.Same(full, Painting.Append(full, Dab(0.9f, 0.9f, 0.05f)));
        Assert.Equal(1f, Painting.Used(full));

        var almost = full[..((Painting.MaxDabs - 3) * Painting.Stride)];
        var stroke = Line(0.8f, 0.8f, 0.9f, 0.9f, 0.02f, 10);
        var after = Painting.Append(almost, stroke);
        Assert.Equal(Painting.MaxDabs * Painting.Stride, after.Length);
        Assert.Equal(almost, after[..almost.Length]);
        Assert.Equal(stroke[..(3 * Painting.Stride)], after[almost.Length..]);
    }

    [Fact]
    public void ADenseBrushIsSpacedOutButLaysDownAsMuch()
    {
        var dense = new BrushLibrary.Entry { Key = BrushLibrary.RoundKey, Spacing = 0.01f };
        var sb = new StrokeBuilder(dense, 0, 0.05f, 1f, 1f, 1f, 1f, 0.1f, false, 1, buildUp: true);
        sb.MoveTo(0.1f, 0.5f); sb.LineTo(0.9f, 0.5f);
        int n = sb.Count;
        Assert.InRange(n, 300, 340);
        float a = sb.Dabs[9];
        Assert.Equal(1f - MathF.Pow(0.9f, 2.5f), a, 3);
        var liq = new StrokeBuilder(dense, 0, 0.05f, 1f, 1f, 1f, 1f, 0.1f, false, 1);
        liq.MoveTo(0.1f, 0.5f);
        Assert.Equal(0.1f, liq.Dabs[9], 5);
        var capped = new StrokeBuilder(dense, 0, 0.05f, 1f, 1f, 1f, 1f, 0.1f, false, 1, limit: 50);
        capped.MoveTo(0.1f, 0.5f); capped.LineTo(0.9f, 0.5f);
        Assert.Equal(50, capped.Count);
        Assert.True(capped.Full);
    }

    [Fact]
    public void TheRevisionMovesWithThePaintingAndItsBrushes()
    {
        Assert.Equal(0f, Painting.Revision(Array.Empty<float>()));
        var a = Dab(0.5f, 0.5f, 0.05f);
        var b = Painting.Append(a, Dab(0.6f, 0.5f, 0.05f));
        Assert.NotEqual(0f, Painting.Revision(a));
        Assert.NotEqual(Painting.Revision(a), Painting.Revision(b));
        Assert.Equal(Painting.Revision(b), Painting.Revision((float[])b.Clone()));
        Assert.NotEqual(Painting.Revision(a, new[] { "x" }), Painting.Revision(a, new[] { "y" }));
    }

    [Fact]
    public void APaintingTravelsWithTheLookWhateverItsLength()
    {
        var src = new PluginConfig { EnLiq1 = true, EnPaint1 = true };
        src.Liq1Paint = Line(0.1f, 0.2f, 0.4f, 0.5f, 0.03f, 7);
        src.Liq1Tips = new[] { "Some pack/Splatter" };
        src.Liq2Paint = Dab(0.9f, 0.9f, 0.1f, erase: true);
        src.Paint1Dabs = Line(0.2f, 0.1f, 0.8f, 0.1f, 0.1f, 5);
        src.Paint1Tips = new[] { BrushLibrary.RoundKey, "Clouds/Soft 1" };
        var json = LookStore.Capture(src);

        var dst = new PluginConfig();
        Assert.True(LookStore.Apply(json, dst, LookStore.Part.All));
        Assert.Equal(src.Liq1Paint, dst.Liq1Paint);
        Assert.Equal(src.Liq1Tips, dst.Liq1Tips);
        Assert.Equal(src.Liq2Paint, dst.Liq2Paint);
        Assert.Equal(src.Paint1Dabs, dst.Paint1Dabs);
        Assert.Equal(src.Paint1Tips, dst.Paint1Tips);

        var other = new PluginConfig { Liq1Paint = Dab(0.3f, 0.3f, 0.02f) };
        Assert.True(LookStore.Apply(LookStore.Capture(other), dst, LookStore.Part.All));
        Assert.Equal(other.Liq1Paint, dst.Liq1Paint);
    }

    [Fact]
    public void AnUndoStepHoldsThePaintingByReferenceNotAsText()
    {
        var cfg = new PluginConfig { EnPaint1 = true, Paint1Dabs = Line(0.1f, 0.1f, 0.9f, 0.9f, 0.02f, 5000) };
        var before = LookStore.Snap(cfg);
        Assert.DoesNotContain("Paint1Dabs", before.Json);
        Assert.True(before.Json.Length * 3 < LookStore.Capture(cfg).Length);

        Assert.True(before.SameAs(LookStore.Snap(cfg)));
        var painted = cfg.Paint1Dabs;
        cfg.Paint1Dabs = Painting.Append(painted, Dab(0.5f, 0.5f, 0.1f));
        cfg.BloomAmount = 0.77f;
        Assert.False(before.SameAs(LookStore.Snap(cfg)));

        LookStore.Restore(before, cfg);
        Assert.Same(painted, cfg.Paint1Dabs);
        Assert.Equal(new PluginConfig().BloomAmount, cfg.BloomAmount);
    }

    [Fact]
    public void TheBrushIsNotPartOfALook()
    {
        var src = new PluginConfig { PaintingTarget = 2, PaintBrush = 0.2f, PaintTipKey = "x", PaintFlow = 0.3f, PaintSpacing = 2f };
        var dst = new PluginConfig();
        Assert.True(LookStore.Apply(LookStore.Capture(src), dst, LookStore.Part.All));
        var def = new PluginConfig();
        Assert.Equal(0, dst.PaintingTarget);
        Assert.Equal(def.PaintBrush, dst.PaintBrush);
        Assert.Equal(def.PaintTipKey, dst.PaintTipKey);
        Assert.Equal(def.PaintFlow, dst.PaintFlow);
        Assert.Equal(def.PaintSpacing, dst.PaintSpacing);
    }
}
