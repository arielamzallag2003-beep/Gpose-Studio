using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using GPoseStudio;
using Xunit;

public class KritaTests
{
    private static void Be32(List<byte> b, uint v) { b.Add((byte)(v >> 24)); b.Add((byte)(v >> 16)); b.Add((byte)(v >> 8)); b.Add((byte)v); }

    private static byte[] Gbr(string name, int w, int h, Func<int, int, byte> px, uint spacing = 25, int bpp = 1)
    {
        var nm = Encoding.UTF8.GetBytes(name + "\0");
        var b = new List<byte>();
        Be32(b, (uint)(28 + nm.Length)); Be32(b, 2); Be32(b, (uint)w); Be32(b, (uint)h); Be32(b, (uint)bpp);
        b.AddRange(Encoding.ASCII.GetBytes("GIMP")); Be32(b, spacing);
        b.AddRange(nm);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (bpp == 1) b.Add(px(x, y));
                else { b.Add(10); b.Add(20); b.Add(30); b.Add(px(x, y)); }
            }
        return b.ToArray();
    }

    private static byte Dot(int x, int y) => (byte)(x >= 2 && x < 6 && y >= 2 && y < 6 ? 255 : 0);

    [Fact]
    public void AGimpBrushGivesItsTipSpacingAndName()
    {
        var b = KritaResources.ReadGbr(Gbr("Pebble", 8, 8, Dot, 40), 0, out int end, "Krita");
        Assert.Equal("Pebble", b.Name);
        Assert.Equal(0.4f, b.Spacing, 3);
        Assert.Equal(4, b.W); Assert.Equal(4, b.H);
        Assert.All(b.Alpha, a => Assert.Equal(255, a));
        Assert.Equal(Gbr("Pebble", 8, 8, Dot, 40).Length, end);

        var c = KritaResources.ReadGbr(Gbr("Leaf", 8, 8, Dot, 25, 4), 0, out _, "Krita");
        Assert.Equal(4, c.W);
        Assert.Throws<FormatException>(() => KritaResources.ReadGbr(new byte[40], 0, out _, "x"));
    }

    [Fact]
    public void AnImageHoseIsOneBrushWithATipPerCell()
    {
        var b = new List<byte>();
        b.AddRange(Encoding.UTF8.GetBytes("Grass hose\n3 ncells:3 cellwidth:8 cellheight:8 step:100 dim:1 cols:3 rows:1 placement:constant rank0:3 sel0:angular\n"));
        for (int k = 0; k < 3; k++) b.AddRange(Gbr("cell", 8, 8, Dot, 30));
        var tips = KritaResources.ReadGih(b.ToArray(), "Krita", "fallback");
        Assert.Equal(3, tips.Count);
        Assert.All(tips, t => { Assert.Equal("Grass hose", t.Hose); Assert.Equal("angular", t.HoseMode); });
        Assert.Equal("Grass hose 2", tips[1].Name);
    }

    [Fact]
    public void AStrokeWithAHosePicksAmongItsTips()
    {
        var hose = new BrushLibrary.Entry { Key = "k", Spacing = 0.5f, FrameMode = "incremental", Frames = new List<string> { "a", "b", "c" } };
        var sb = new StrokeBuilder(hose, 7, 0.05f, 1f, 1, 1, 1, 1, false, 1, frames: new[] { 7, 8, 9 });
        sb.MoveTo(0.1f, 0.5f); sb.LineTo(0.6f, 0.5f);
        var tips = Enumerable.Range(0, sb.Count).Select(i => (int)sb.Dabs[i * Painting.Stride + 4]).ToList();
        Assert.Equal(new[] { 7, 8, 9, 7, 8, 9 }, tips.Take(6));
        var plain = new StrokeBuilder(hose, 7, 0.05f, 1f, 1, 1, 1, 1, false, 1);
        plain.MoveTo(0.1f, 0.5f); plain.LineTo(0.6f, 0.5f);
        Assert.All(Enumerable.Range(0, plain.Count), i => Assert.Equal(7f, plain.Dabs[i * Painting.Stride + 4]));
    }

    [Fact]
    public void AGimpGradientBecomesStopsWithItsOpacity()
    {
        var text = "GIMP Gradient\nName: Fire\n2\n0 0.25 0.5 0 0 0 1 1 0 0 1 0 0\n0.5 0.75 1 1 0 0 1 1 1 0 0 0 0\n";
        var (name, stops, alpha) = KritaResources.ReadGgr(text, "x");
        Assert.Equal("Fire", name);
        int n = stops.Length / 4;
        Assert.Equal(0f, stops[1]); Assert.Equal(0f, stops[2]);
        Assert.Equal(1f, stops[(n / 2) * 4 + 1], 2);
        Assert.Equal(1f, stops[(n - 1) * 4 + 2], 2);
        Assert.Equal(0f, alpha[^1], 2);
        Assert.Throws<FormatException>(() => KritaResources.ReadGgr("nope", "x"));
    }

    [Fact]
    public void GimpAndKritaPalettesReadTheirColours()
    {
        var (n, cols) = KritaResources.ReadGpl("GIMP Palette\nName: Retro\nColumns: 4\n#\n255   0   0\tRed\n  0 255   0 Green\n", "x");
        Assert.Equal("Retro", n);
        Assert.Equal(2, cols.Count);
        Assert.Equal(("Red", 1f, 0f, 0f), cols[0]);

        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            var e = z.CreateEntry("colorset.xml");
            using var w = new StreamWriter(e.Open());
            w.Write("<ColorSet name=\"Mine\" columns=\"2\"><ColorSetEntry name=\"Sky\" bitdepth=\"U8\"><RGB r=\"0.2\" g=\"0.4\" b=\"0.8\" space=\"sRGB\"/></ColorSetEntry></ColorSet>");
        }
        var (kn, kc) = KritaResources.ReadKpl(ms.ToArray(), "x");
        Assert.Equal("Mine", kn);
        Assert.Single(kc);
        Assert.Equal(0.8f, kc[0].B, 3);
    }

    [Fact]
    public void AGimpPatternIsReadInEveryDepth()
    {
        var nm = Encoding.UTF8.GetBytes("Weave\0");
        var b = new List<byte>();
        Be32(b, (uint)(24 + nm.Length)); Be32(b, 1); Be32(b, 2); Be32(b, 1); Be32(b, 3);
        b.AddRange(Encoding.ASCII.GetBytes("GPAT")); b.AddRange(nm);
        b.AddRange(new byte[] { 255, 0, 0, 0, 0, 255 });
        var (name, w, h, rgba) = KritaResources.ReadGimpPat(b.ToArray(), "x");
        Assert.Equal("Weave", name);
        Assert.Equal((2, 1), (w, h));
        Assert.Equal(new byte[] { 255, 0, 0, 255, 0, 0, 255, 255 }, rgba);
    }

    [Fact]
    public void MadeTexturesAreSeamlessGreyTiles()
    {
        foreach (var kind in Patterns.Makeable)
        {
            var (w, h, px) = Patterns.Make(kind, 0.4f, 7);
            Assert.Equal((512, 512), (w, h));
            double mean = 0, edge = 0, inner = 0;
            for (int i = 0; i < w * h; i++) mean += px[i * 4];
            mean /= w * h;
            Assert.InRange(mean, 60, 200);
            for (int y = 0; y < h; y++)
            {
                edge += Math.Abs(px[(y * w + w - 1) * 4] - px[(y * w) * 4]);
                inner += Math.Abs(px[(y * w + w / 2 - 1) * 4] - px[(y * w + w / 2) * 4]);
            }
            Assert.True(edge <= inner * 1.5 + h * 6, $"{kind}: seam {edge / h:0.0} vs {inner / h:0.0}");
        }
    }

    [Fact]
    public void KritasOwnResourcesReadWhereItIsInstalled()
    {
        if (!KritaResources.Roots().Any()) return;
        var gradients = KritaResources.Gradients();
        var palettes = KritaResources.Palettes();
        var brushes = KritaResources.Bundles().SelectMany(b => KritaResources.ReadBrushes(KritaResources.FromBundle(b, "brushes", ".gbr", ".gih", ".png"), "t")).ToList();
        Assert.NotEmpty(gradients);
        Assert.NotEmpty(palettes);
        Assert.True(brushes.Count > 50, $"only {brushes.Count} brush tips read");
        Assert.All(gradients, g => Assert.True(g.Stops.Length >= 8));
    }
}
