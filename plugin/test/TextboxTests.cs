using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GPoseStudio;
using Xunit;

public class TextboxTests
{
    private sealed class L
    {
        public string Name = "";
        public int Kind;
        public int Left, Top, W, H;
        public byte[] Rgba = Array.Empty<byte>();
        public bool Rle = true;
        public bool Hidden;
    }

    private static void U16(List<byte> o, int v) { o.Add((byte)(v >> 8)); o.Add((byte)v); }
    private static void U32(List<byte> o, long v) { o.Add((byte)(v >> 24)); o.Add((byte)(v >> 16)); o.Add((byte)(v >> 8)); o.Add((byte)v); }
    private static void Ascii(List<byte> o, string s) => o.AddRange(Encoding.ASCII.GetBytes(s));

    private static byte[] Channel(L l, int c)
    {
        var plane = new byte[l.W * l.H];
        for (int i = 0; i < plane.Length; i++) plane[i] = l.Rgba[i * 4 + c];
        var o = new List<byte>();
        if (!l.Rle || plane.Length == 0) { U16(o, 0); o.AddRange(plane); return o.ToArray(); }
        U16(o, 1);
        var rows = new List<byte[]>();
        for (int y = 0; y < l.H; y++)
        {
            var r = new List<byte>();
            int x = 0;
            while (x < l.W)
            {
                int run = 1;
                while (x + run < l.W && run < 128 && plane[y * l.W + x + run] == plane[y * l.W + x]) run++;
                if (run >= 3) { r.Add((byte)(sbyte)(1 - run)); r.Add(plane[y * l.W + x]); x += run; continue; }
                int n = Math.Min(128, l.W - x);
                n = Math.Min(n, 2);
                r.Add((byte)(n - 1));
                for (int k = 0; k < n; k++) r.Add(plane[y * l.W + x + k]);
                x += n;
            }
            rows.Add(r.ToArray());
        }
        foreach (var r in rows) U16(o, r.Length);
        foreach (var r in rows) o.AddRange(r);
        return o.ToArray();
    }

    private static byte[] Psd(int w, int h, params L[] topToBottom)
    {
        var layers = new List<L>(topToBottom);
        layers.Reverse();
        var recs = new List<byte>();
        var data = new List<byte>();
        foreach (var l in layers)
        {
            int[] ids = { -1, 0, 1, 2 };
            var chans = new List<byte[]>();
            foreach (var id in ids) chans.Add(Channel(l, id == -1 ? 3 : id));
            U32(recs, l.Top); U32(recs, l.Left); U32(recs, l.Top + l.H); U32(recs, l.Left + l.W);
            U16(recs, ids.Length);
            for (int i = 0; i < ids.Length; i++) { U16(recs, (ushort)(short)ids[i]); U32(recs, chans[i].Length); }
            Ascii(recs, "8BIM"); Ascii(recs, "norm");
            recs.Add(255); recs.Add(0); recs.Add((byte)(l.Hidden ? 2 : 0)); recs.Add(0);
            var extra = new List<byte>();
            U32(extra, 0); U32(extra, 0);
            var nm = Encoding.ASCII.GetBytes(l.Name.Length > 200 ? l.Name.Substring(0, 200) : l.Name);
            extra.Add((byte)nm.Length); extra.AddRange(nm);
            for (int pad = (4 - (nm.Length + 1) % 4) % 4; pad > 0; pad--) extra.Add(0);
            if (l.Kind != 0) { Ascii(extra, "8BIM"); Ascii(extra, "lsct"); U32(extra, 4); U32(extra, l.Kind); }
            U32(recs, extra.Count); recs.AddRange(extra);
            foreach (var c in chans) data.AddRange(c);
        }
        var info = new List<byte>();
        U16(info, layers.Count);
        info.AddRange(recs); info.AddRange(data);
        if (info.Count % 2 == 1) info.Add(0);

        var o = new List<byte>();
        Ascii(o, "8BPS"); U16(o, 1); for (int i = 0; i < 6; i++) o.Add(0);
        U16(o, 3); U32(o, h); U32(o, w); U16(o, 8); U16(o, 3);
        U32(o, 0); U32(o, 0);
        U32(o, info.Count + 4 + 4);
        U32(o, info.Count); o.AddRange(info);
        U32(o, 0);
        return o.ToArray();
    }

    private static L Pixels(string name, int left, int top, int w, int h, byte r, byte g, byte b, bool rle = true)
    {
        var px = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++)
        {
            px[i * 4] = r; px[i * 4 + 1] = g; px[i * 4 + 2] = b;
            px[i * 4 + 3] = (byte)(i % w == 0 ? 0 : 255);
        }
        return new L { Name = name, Left = left, Top = top, W = w, H = h, Rgba = px, Rle = rle };
    }

    private static L Open(string name) => new() { Name = name, Kind = 1 };
    private static L Close() => new() { Name = "</Layer group>", Kind = 3 };

    private static byte[] PackLike() => Psd(400, 300,
        Open("Textbox"),
            Open("Material UI"),
                Pixels("Normal Textbox", 30, 40, 9, 5, 10, 20, 30),
                Pixels("Ghoulish Textbox", 31, 41, 7, 3, 1, 2, 3),
            Close(),
            Open("Vanilla"),
                Pixels("Normal Textbox", 21, 36, 6, 4, 200, 100, 50, rle: false),
            Close(),
        Close(),
        Pixels("SCREENSHOT GOES HERE", 0, 0, 4, 4, 0, 0, 0));

    [Fact]
    public void LayersComeOutWithTheirGroupPlaceAndPixels()
    {
        var layers = PsdLayers.Read(PackLike());
        Assert.Equal(4, layers.Count);

        var mat = layers.Find(l => l.Name == "Normal Textbox" && l.Group == "Textbox/Material UI");
        Assert.NotNull(mat);
        Assert.Equal((30, 40, 9, 5), (mat!.Left, mat.Top, mat.Width, mat.Height));
        Assert.Equal(new byte[] { 10, 20, 30, 255 }, mat.Rgba[4..8]);
        Assert.Equal(0, mat.Rgba[3]);

        var van = layers.Find(l => l.Group == "Textbox/Vanilla");
        Assert.NotNull(van);
        Assert.Equal(new byte[] { 200, 100, 50, 255 }, van!.Rgba[4..8]);

        Assert.Contains(layers, l => l.Name == "SCREENSHOT GOES HERE" && l.Group == "");
    }

    [Fact]
    public void SomethingThatIsNotAPsdIsRefusedNotMisread()
    {
        Assert.Throws<FormatException>(() => PsdLayers.Read(Encoding.ASCII.GetBytes("PK\u0003\u0004 not a psd at all, sorry")));
        var psb = PackLike();
        psb[5] = 2;
        Assert.Throws<FormatException>(() => PsdLayers.Read(psb));
    }

    [Fact]
    public void ABlockLengthThatPointsBackwardsIsRefusedRatherThanReadForEver()
    {
        var psd = PackLike();
        int at = Encoding.ASCII.GetString(psd).IndexOf("lsct", StringComparison.Ordinal);
        Assert.True(at > 0);
        psd[at + 4] = 0xFF; psd[at + 5] = 0xFF; psd[at + 6] = 0xFF; psd[at + 7] = 0xF0;
        Assert.Throws<FormatException>(() => PsdLayers.Read(psd));
    }

    [Fact]
    public void ALayerLargerThanTheFormatAllowsIsRefusedBeforeAnythingIsAllocated()
        => Assert.Throws<FormatException>(() => PsdLayers.Read(Psd(10, 10, Pixels("huge", 0, 0, 30001, 1, 1, 2, 3))));

    [Fact]
    public void ImportKeepsTheMaterialBoxesOnTheGameGrid()
    {
        var (ok, msg) = TextboxPack.ImportPsd(PackLike());
        Assert.True(ok, msg);
        Assert.True(TextboxPack.Installed);

        Assert.True(TextboxPack.TryGet("normal", out var art));
        Assert.True(File.Exists(art.File));
        Assert.Equal(20f / 1.6f, art.Rect.X, 3);
        Assert.Equal(30f / 1.6f, art.Rect.Y, 3);
        Assert.Equal(9f / 1.6f, art.Rect.Width, 3);

        Assert.True(TextboxPack.TryGet("ghoul", out _));
        Assert.False(TextboxPack.TryGet("omicron", out _));
    }

    [Fact]
    public void APsdWithoutTheBoxesSaysSo()
    {
        var (ok, msg) = TextboxPack.ImportPsd(Psd(50, 50, Pixels("Background", 0, 0, 5, 5, 1, 1, 1)));
        Assert.False(ok);
        Assert.Contains("Material UI", msg);
    }

    [Fact]
    public void AZipIsReadForThePsdInside()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gposestudio-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var zip = Path.Combine(dir, "Custom Textboxes 2.0.zip");
        using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
        {
            var e = z.CreateEntry("Custom Textboxes 2.0/Textboxes.psd");
            using var s = e.Open();
            var bytes = PackLike();
            s.Write(bytes, 0, bytes.Length);
        }
        var (ok, msg) = TextboxPack.Import(zip);
        Assert.True(ok, msg);
    }

    [Theory]
    [InlineData(0x41u, 'A')]
    [InlineData(0xC3A9u, 0xE9)]
    [InlineData(0xE28099u, 0x2019)]
    public void PackedUtf8BecomesTheCharacter(uint packed, int expected)
        => Assert.Equal(expected, FdtFont.Utf8ToCodePoint(packed));

    [Fact]
    public void AFontTableReadsItsGlyphsAndKerning()
    {
        var d = new byte[32 + 32 + 16 + 16 + 16];
        Encoding.ASCII.GetBytes("fcsv0100").CopyTo(d, 0);
        BitConverter.GetBytes(32u).CopyTo(d, 8);
        BitConverter.GetBytes(80u).CopyTo(d, 12);
        Encoding.ASCII.GetBytes("fthd").CopyTo(d, 32);
        BitConverter.GetBytes(1u).CopyTo(d, 36);
        BitConverter.GetBytes((ushort)1024).CopyTo(d, 48);
        BitConverter.GetBytes((ushort)1024).CopyTo(d, 50);
        BitConverter.GetBytes(18f).CopyTo(d, 52);
        BitConverter.GetBytes(24u).CopyTo(d, 56);
        BitConverter.GetBytes(19u).CopyTo(d, 60);
        int g = 64;
        BitConverter.GetBytes(0x41u).CopyTo(d, g);
        BitConverter.GetBytes((ushort)6).CopyTo(d, g + 6);
        BitConverter.GetBytes((ushort)100).CopyTo(d, g + 8);
        BitConverter.GetBytes((ushort)200).CopyTo(d, g + 10);
        d[g + 12] = 14; d[g + 13] = 24; d[g + 14] = unchecked((byte)(sbyte)-1); d[g + 15] = 0;
        Encoding.ASCII.GetBytes("knhd").CopyTo(d, 80);
        BitConverter.GetBytes(1u).CopyTo(d, 84);
        BitConverter.GetBytes(0x41u).CopyTo(d, 96);
        BitConverter.GetBytes(0x56u).CopyTo(d, 100);
        BitConverter.GetBytes(-2).CopyTo(d, 108);

        var f = FdtFont.Parse(d);
        Assert.Equal(18f, f.Size);
        Assert.Equal(19, f.Ascent);
        Assert.True(f.TryGet('A', out var a));
        Assert.Equal((1, 100, 200, 14, 24, 13), (a.Texture, a.X, a.Y, a.W, a.H, a.Advance));
        Assert.Equal(0, a.Channel);
        Assert.Equal(-2, f.Kerning('A', 'V'));
        Assert.Equal(0, f.Kerning('V', 'A'));
    }

    [Fact]
    public void ABoxWithNoWordsIsStillSomethingToDraw()
    {
        Assert.True(new TextMarker { Box = "normal", Text = "" }.HasContent());
        Assert.False(new TextMarker { Text = "" }.HasContent());
    }

    [Fact]
    public void CopiesAndCacheKeysCarryTheBox()
    {
        var t = new TextMarker { Box = "ghoul", BoxSkin = 1, Speaker = "Vlad", BoxIcon = 2 };
        var c = t.Clone();
        Assert.Equal(("ghoul", 1, "Vlad", 2), (c.Box, c.BoxSkin, c.Speaker, c.BoxIcon));
        var other = t.Clone();
        other.Speaker = "Someone else";
        Assert.NotEqual(t.PixelKey(100f), other.PixelKey(100f));
    }
}
