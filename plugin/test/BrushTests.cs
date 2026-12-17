using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using GPoseStudio;
using Xunit;

public class BrushTests
{
    private static void U32(List<byte> o, long v) { o.Add((byte)(v >> 24)); o.Add((byte)(v >> 16)); o.Add((byte)(v >> 8)); o.Add((byte)v); }
    private static void Key(List<byte> o, string k) { if (k.Length == 4) { U32(o, 0); o.AddRange(Encoding.ASCII.GetBytes(k)); } else { U32(o, k.Length); o.AddRange(Encoding.ASCII.GetBytes(k)); } }
    private static void Uni(List<byte> o, string s) { U32(o, s.Length + 1); o.AddRange(Encoding.BigEndianUnicode.GetBytes(s)); o.Add(0); o.Add(0); }
    private static void F64(List<byte> o, double d) { long v = BitConverter.DoubleToInt64Bits(d); for (int i = 7; i >= 0; i--) o.Add((byte)(v >> (i * 8))); }

    private abstract record V;
    private sealed record T(string S) : V;
    private sealed record U(string Unit, double D) : V;
    private sealed record Bl(bool B) : V;
    private sealed record Db(double D) : V;
    private sealed record Ob(string Cls, (string K, V V)[] Items) : V;
    private sealed record Ls(V[] Items) : V;

    private static void Write(List<byte> o, V v)
    {
        switch (v)
        {
            case T t: o.AddRange(Encoding.ASCII.GetBytes("TEXT")); Uni(o, t.S); break;
            case U u: o.AddRange(Encoding.ASCII.GetBytes("UntF")); o.AddRange(Encoding.ASCII.GetBytes(u.Unit)); F64(o, u.D); break;
            case Bl b: o.AddRange(Encoding.ASCII.GetBytes("bool")); o.Add((byte)(b.B ? 1 : 0)); break;
            case Db d: o.AddRange(Encoding.ASCII.GetBytes("doub")); F64(o, d.D); break;
            case Ls l: o.AddRange(Encoding.ASCII.GetBytes("VlLs")); U32(o, l.Items.Length); foreach (var i in l.Items) Write(o, i); break;
            case Ob ob: o.AddRange(Encoding.ASCII.GetBytes("Objc")); Obj(o, ob); break;
        }
    }

    private static void Obj(List<byte> o, Ob ob)
    {
        Uni(o, ""); Key(o, ob.Cls); U32(o, ob.Items.Length);
        foreach (var (k, v) in ob.Items) { Key(o, k); Write(o, v); }
    }

    private static byte[] Abr(int w, int h, Func<int, int, byte> px, string id = "a1b2c3d4-0000-0000-0000-000000000001")
    {
        var o = new List<byte> { 0, 6, 0, 2 };
        var samp = new List<byte>();
        var s = new List<byte> { (byte)id.Length };
        s.AddRange(Encoding.ASCII.GetBytes(id));
        while (s.Count < 301) s.Add(0);
        U32(s, 0); U32(s, 0); U32(s, h); U32(s, w);
        s.Add(0); s.Add(8); s.Add(0);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) s.Add(px(x, y));
        U32(samp, s.Count); samp.AddRange(s);
        while (samp.Count % 4 != 0) samp.Add(0);
        o.AddRange(Encoding.ASCII.GetBytes("8BIMsamp")); U32(o, samp.Count); o.AddRange(samp);

        var desc = new List<byte>();
        U32(desc, 16);
        Obj(desc, new Ob("null", new (string, V)[]
        {
            ("Brsh", new Ls(new V[]
            {
                new Ob("brushPreset", new (string, V)[]
                {
                    ("Nm  ", new T("Test Spatter")),
                    ("Brsh", new Ob("sampledBrush", new (string, V)[]
                    {
                        ("Dmtr", new U("#Pxl", 100)), ("Angl", new U("#Ang", 30)), ("Rndn", new U("#Prc", 50)),
                        ("Spcn", new U("#Prc", 40)), ("sampledData", new T(id)),
                    })),
                    ("useTipDynamics", new Bl(true)),
                    ("szVr", new Ob("brVr", new (string, V)[] { ("jitter", new U("#Prc", 60)) })),
                    ("angleDynamics", new Ob("brVr", new (string, V)[] { ("jitter", new U("#Prc", 25)) })),
                    ("useScatter", new Bl(true)),
                    ("Spcn", new U("#Prc", 150)),
                    ("Cnt ", new Db(3)),
                }),
            })),
        }));
        o.AddRange(Encoding.ASCII.GetBytes("8BIMdesc")); U32(o, desc.Count); o.AddRange(desc);
        return o.ToArray();
    }

    [Fact]
    public void APhotoshopPresetBringsItsTipAndItsDynamics()
    {
        var d = Abr(40, 30, (x, y) => (byte)(x >= 10 && x < 30 && y >= 5 && y < 25 ? 200 : 0));
        var l = BrushImport.ReadAbr(d, "Pack");
        var b = Assert.Single(l);
        Assert.Equal("Test Spatter", b.Name);
        Assert.Equal((20, 20), (b.W, b.H));
        Assert.Equal(200, b.Alpha[0]);
        Assert.Equal(0.4f, b.Spacing, 3);
        Assert.Equal(0.6f, b.SizeJitter, 3);
        Assert.Equal(0.25f, b.AngleJitter, 3);
        Assert.Equal(1.5f, b.Scatter, 3);
        Assert.Equal(3, b.Count);
        Assert.Equal(30f, b.Angle, 3);
        Assert.Equal(0.5f, b.Roundness, 3);
    }

    [Fact]
    public void WithoutReadablePresetsTheTipsAreStillKept()
    {
        var d = Abr(8, 8, (x, y) => 255).ToList();
        int at = Encoding.ASCII.GetString(d.ToArray()).IndexOf("8BIMdesc", StringComparison.Ordinal);
        d.RemoveRange(at, d.Count - at);
        var b = Assert.Single(BrushImport.ReadAbr(d.ToArray(), "Pack"));
        Assert.Equal("Pack 1", b.Name);
    }

    [Fact]
    public void OldOrForeignBrushFilesAreRefusedWithAReason()
    {
        Assert.Throws<FormatException>(() => BrushImport.ReadAbr(new byte[] { 0, 1, 0, 3, 0, 0 }, "p"));
        Assert.Throws<FormatException>(() => BrushImport.ReadAbr(Encoding.ASCII.GetBytes("PK\u0003\u0004 not a brush"), "p"));
    }

    private sealed class Bp
    {
        private readonly List<byte[]> _objs = new();
        public int Str(string s) { var b = new List<byte>(); var a = Encoding.ASCII.GetBytes(s); Len(b, 0x50, a.Length); b.AddRange(a); return Add(b); }
        public int Real(double d) { var b = new List<byte> { 0x23 }; long v = BitConverter.DoubleToInt64Bits(d); for (int i = 7; i >= 0; i--) b.Add((byte)(v >> (i * 8))); return Add(b); }
        public int Int(long v) { var b = new List<byte> { 0x13 }; for (int i = 7; i >= 0; i--) b.Add((byte)(v >> (i * 8))); return Add(b); }
        public int Uid(int v) => Add(new List<byte> { 0x80, (byte)v });
        public int Arr(params int[] refs) { var b = new List<byte>(); Len(b, 0xA0, refs.Length); foreach (var r in refs) b.Add((byte)r); return Add(b); }
        public int Dict(params (int K, int V)[] kv) { var b = new List<byte>(); Len(b, 0xD0, kv.Length); foreach (var p in kv) b.Add((byte)p.K); foreach (var p in kv) b.Add((byte)p.V); return Add(b); }
        private static void Len(List<byte> b, int m, int n) { if (n < 15) b.Add((byte)(m | n)); else { b.Add((byte)(m | 15)); b.Add(0x10); b.Add((byte)n); } }
        private int Add(List<byte> b) { _objs.Add(b.ToArray()); return _objs.Count - 1; }
        public byte[] Build(int top)
        {
            var o = new List<byte>(Encoding.ASCII.GetBytes("bplist00"));
            var offs = new List<int>();
            foreach (var b in _objs) { offs.Add(o.Count); o.AddRange(b); }
            int table = o.Count;
            foreach (var x in offs) { o.Add((byte)(x >> 8)); o.Add((byte)x); }
            o.AddRange(new byte[6]); o.Add(2); o.Add(1);
            void L(long v) { for (int i = 7; i >= 0; i--) o.Add((byte)(v >> (i * 8))); }
            L(_objs.Count); L(top); L(table);
            return o.ToArray();
        }
    }

    private static byte[] Archive(string name, double spacing, double jitter)
    {
        var p = new Bp();
        int kName = p.Str("name"), kSp = p.Str("plotSpacing"), kJ = p.Str("dynamicsJitterSize");
        int nameStr = p.Str(name);
        int nul = p.Str("$null");
        int uidName = p.Uid(3);
        int vSp = p.Real(spacing), vJ = p.Real(jitter);
        int root = p.Dict((kName, uidName), (kSp, vSp), (kJ, vJ));
        int objs = p.Arr(nul, root, nul, nameStr);
        int uidRoot = p.Uid(1);
        int kRoot = p.Str("root"), top = p.Dict((kRoot, uidRoot));
        int kTop = p.Str("$top"), kObjs = p.Str("$objects");
        return p.Build(p.Dict((kTop, top), (kObjs, objs)));
    }

    [Fact]
    public void AProcreateSetBringsEachBrushWithItsShape()
    {
        var rgba = new byte[16 * 16 * 4];
        for (int i = 0; i < 16 * 16; i++) { byte v = (byte)(i % 16 < 8 ? 255 : 0); rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = v; rgba[i * 4 + 3] = 255; }
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Put(string n, byte[] b) { using var s = z.CreateEntry(n).Open(); s.Write(b); }
            Put("AAA/Brush.archive", Archive("Drip", 0.3, 0.5));
            Put("AAA/Shape.png", Png.Encode(16, 16, rgba));
            Put("BBB/Brush.archive", Archive("Round one", 0.1, 0));
        }
        var l = BrushImport.ReadBrushset(ms.ToArray(), "Set");
        Assert.Equal(2, l.Count);
        var drip = l.Single(b => b.Name == "Drip");
        Assert.Equal((8, 16), (drip.W, drip.H));
        Assert.Equal(0.3f, drip.Spacing, 3);
        Assert.Equal(0.5f, drip.SizeJitter, 3);
        Assert.Equal(128, l.Single(b => b.Name == "Round one").W);
    }

    [Fact]
    public void APngTheWriterWroteReadsBackExactly()
    {
        var rgba = new byte[7 * 5 * 4];
        new Random(3).NextBytes(rgba);
        var (w, h, back) = PngReader.Decode(Png.Encode(7, 5, rgba));
        Assert.Equal((7, 5), (w, h));
        Assert.Equal(rgba, back);
        Assert.Throws<FormatException>(() => PngReader.Decode(new byte[40]));
    }

    [Fact]
    public void AStrokeLaysStampsAtTheBrushSpacingAndKeepsItsRandomness()
    {
        var brush = new BrushLibrary.Entry { Key = "k", Spacing = 0.5f, SizeJitter = 0.5f, Count = 2 };
        var a = new StrokeBuilder(brush, 0, 0.05f, 1f, 1, 0, 0, 1, false, seed: 7);
        a.MoveTo(0.1f, 0.5f); a.LineTo(0.6f, 0.5f);
        Assert.Equal(22, a.Count);
        Assert.True(Painting.IsStrokeStart(a.Dabs[3]));
        Assert.False(Painting.IsStrokeStart(a.Dabs[Painting.Stride + 3]));
        var b = new StrokeBuilder(brush, 0, 0.05f, 1f, 1, 0, 0, 1, false, seed: 7);
        b.MoveTo(0.1f, 0.5f); b.LineTo(0.6f, 0.5f);
        Assert.Equal(a.Dabs, b.Dabs);
        for (int i = 0; i < a.Count; i++) Assert.InRange(a.Dabs[i * Painting.Stride + 2], 0.025f, 0.05f);
    }

    [Fact]
    public void AStampIsTheTipTurnedAndPlaced()
    {
        var a = new byte[20 * 20];
        for (int y = 0; y < 20; y++) for (int x = 0; x < 10; x++) a[y * 20 + x] = 255;
        var tip = new PaintRaster.Tip(20, 20, a, 1f);
        var dab = new float[] { 0.5f, 0.5f, 0.25f, 2f, 0f, MathF.PI, 1f, 0f, 0f, 1f };
        var acc = new float[100 * 100];
        PaintRaster.Stamp(dab, 0, 1, _ => tip, 1f, acc, 100, 100, colour: false);
        Assert.True(acc[50 * 100 + 65] > 0.9f);
        Assert.True(acc[50 * 100 + 35] < 0.1f);
        var rgba = new float[100 * 100 * 4];
        PaintRaster.Stamp(dab, 0, 1, _ => tip, 1f, rgba, 100, 100, colour: true);
        int k = (50 * 100 + 65) * 4;
        Assert.True(rgba[k] > 0.9f && rgba[k + 1] < 0.01f && rgba[k + 3] > 0.9f);
    }

    [Fact]
    public void ACanvasStampsOnlyWhatIsNewUnlessThePastChanged()
    {
        var c = new PaintRaster.Canvas(64, 36, colour: false);
        var one = Painting.Append(Array.Empty<float>(), new float[] { 0.3f, 0.5f, 0.1f, 2f, 0, 0, 1, 1, 1, 1 });
        Assert.True(c.Update(one, new[] { BrushLibrary.RoundKey }, 16f / 9f));
        Assert.False(c.Update(one, new[] { BrushLibrary.RoundKey }, 16f / 9f));
        float before = c.Acc[18 * 64 + 19];
        var two = Painting.Append(one, new float[] { 0.7f, 0.5f, 0.1f, 2f, 0, 0, 1, 1, 1, 1 });
        Assert.True(c.Update(two, new[] { BrushLibrary.RoundKey }, 16f / 9f));
        Assert.Equal(before, c.Acc[18 * 64 + 19]);
        Assert.True(c.Acc[18 * 64 + 45] > 0.5f);
        Assert.True(c.Update(Painting.UndoStroke(two), new[] { BrushLibrary.RoundKey }, 16f / 9f));
        Assert.True(c.Acc[18 * 64 + 45] < 0.01f);
    }

    [Fact]
    public void ImportedBrushesLiveInTheirOwnFolderAndCanBeForgotten()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gps-brush-test-" + Guid.NewGuid().ToString("N"));
        var old = BrushLibrary.FolderOverride;
        BrushLibrary.FolderOverride = dir;
        try
        {
            BrushLibrary.Reset();
            var path = Path.Combine(Path.GetTempPath(), "gps-test-" + Guid.NewGuid().ToString("N") + ".abr");
            File.WriteAllBytes(path, Abr(12, 12, (x, y) => 180));
            var (ok, msg, n) = BrushLibrary.Import(path);
            Assert.True(ok, msg);
            Assert.Equal(1, n);
            string pack = Path.GetFileNameWithoutExtension(path);
            var e = BrushLibrary.Find(pack + "/Test Spatter");
            Assert.NotNull(e);
            var tip = BrushLibrary.Tip(e!.Key);
            Assert.NotNull(tip);
            Assert.Equal(12, tip!.W);
            Assert.NotNull(BrushLibrary.Find(BrushLibrary.RoundKey));
            BrushLibrary.RemovePack(pack);
            Assert.Null(BrushLibrary.Find(pack + "/Test Spatter"));
            File.Delete(path);
        }
        finally
        {
            BrushLibrary.FolderOverride = old;
            BrushLibrary.Reset();
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
