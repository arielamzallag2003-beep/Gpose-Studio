using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GPoseStudio;
using Xunit;

public class GradeTests
{
    [Fact]
    public void ACubeLutReadsRedFastestAndHonoursItsDomain()
    {
        var sb = new StringBuilder("TITLE \"t\"\n# a comment\nLUT_3D_SIZE 2\nDOMAIN_MIN 0 0 0\nDOMAIN_MAX 1 1 1\n");
        for (int b = 0; b < 2; b++) for (int g = 0; g < 2; g++) for (int r = 0; r < 2; r++) sb.Append($"{r} {g} {b}\n");
        var l = GradePresets.ReadCube(sb.ToString());
        Assert.Equal(2, l.Size);
        Assert.Equal(new[] { 1f, 0f, 0f }, l.Rgb[3..6]);
        Assert.Equal(new[] { 0f, 0f, 1f }, l.Rgb[12..15]);
        Assert.Throws<FormatException>(() => GradePresets.ReadCube("LUT_1D_SIZE 16\n0 0 0\n"));
        Assert.Throws<FormatException>(() => GradePresets.ReadCube("LUT_3D_SIZE 4\n0 0 0\n"));
    }

    [Fact]
    public void A3dlLutReadsBlueFastestAndScalesItsIntegers()
    {
        var sb = new StringBuilder("0 1023\n");
        for (int r = 0; r < 2; r++) for (int g = 0; g < 2; g++) for (int b = 0; b < 2; b++) sb.Append($"{r * 1023} {g * 1023} {b * 1023}\n");
        var l = GradePresets.Read3dl(sb.ToString());
        Assert.Equal(2, l.Size);
        Assert.Equal(new[] { 1f, 0f, 0f }, l.Rgb[3..6]);
        Assert.Equal(new[] { 0f, 1f, 0f }, l.Rgb[6..9]);
    }

    [Fact]
    public void ACurvesFileGivesItsPointsInputFirst()
    {
        var d = new List<byte>();
        void U(int v) { d.Add((byte)(v >> 8)); d.Add((byte)v); }
        U(4); U(2);
        U(3); U(0); U(0); U(192); U(128); U(255); U(255);
        U(2); U(0); U(0); U(255); U(255);
        var c = GradePresets.ReadAcv(d.ToArray());
        Assert.Equal(2, c.Count);
        Assert.Equal(128 / 255f, c[0][2], 4);
        Assert.Equal(192 / 255f, c[0][3], 4);
        var t = GradePresets.CurveTable(c[0]);
        Assert.Equal(192 / 255f, t[128], 2);
        Assert.Equal(0f, t[0], 3);
        Assert.Equal(1f, t[255], 3);
        Assert.Throws<FormatException>(() => GradePresets.ReadAcv(new byte[] { 0, 9, 0, 1 }));
    }

    [Fact]
    public void TheStraightCurveChangesNothing()
    {
        var t = GradePresets.CurveTable(new[] { 0f, 0f, 1f, 1f });
        for (int i = 0; i < 256; i++) Assert.Equal(i / 255f, t[i], 4);
    }

    [Fact]
    public void AGradientTableBlendsBetweenItsStops()
    {
        var t = GradePresets.GradientTable(new[] { 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f });
        Assert.Equal((1f, 0f, 0f), (t[0], t[1], t[2]));
        Assert.Equal((0f, 0f, 1f), (t[255 * 3], t[255 * 3 + 1], t[255 * 3 + 2]));
        Assert.Equal(0.5f, t[128 * 3 + 2], 1);
    }

    [Fact]
    public void PhotoshopColoursComeBackAsRgb()
    {
        var hsb = new Dictionary<string, object> { ["_class"] = "HSBC", ["H   "] = new ActionDescriptor.UnitFloat("#Ang", 120), ["Strt"] = 100.0, ["Brgh"] = 100.0 };
        Assert.Equal(new[] { 0f, 1f, 0f }, GradePresets.ReadColor(hsb)!.Select(v => MathF.Round(v, 3)).ToArray());
        var rgb = new Dictionary<string, object> { ["_class"] = "RGBC", ["Rd  "] = 255.0, ["Grn "] = 0.0, ["Bl  "] = 127.5 };
        Assert.Equal(0.5f, GradePresets.ReadColor(rgb)![2], 3);
    }

    [Fact]
    public void LutsAndCurvesTravelWithTheLook()
    {
        var src = new PluginConfig
        {
            EnLut = true, LutName = "Film.cube", EnCurves = true,
            CurveRgb = new[] { 0f, 0f, 0.3f, 0.2f, 0.7f, 0.85f, 1f, 1f }, CurveB = new[] { 0f, 0.1f, 1f, 0.9f },
            GradMapStops = new[] { 0f, 0.1f, 0.1f, 0.3f, 1f, 1f, 0.9f, 0.6f }, GradMapName = "Dusk",
        };
        var dst = new PluginConfig();
        Assert.True(LookStore.Apply(LookStore.Capture(src), dst, LookStore.Part.All));
        Assert.Equal("Film.cube", dst.LutName);
        Assert.Equal(src.CurveRgb, dst.CurveRgb);
        Assert.Equal(src.CurveB, dst.CurveB);
        Assert.Equal(src.GradMapStops, dst.GradMapStops);
        Assert.Equal("Dusk", dst.GradMapName);
        var bg = new PluginConfig();
        Assert.True(LookStore.Apply(LookStore.Capture(src), bg, LookStore.Part.Background));
        Assert.Equal("", bg.LutName);
    }
}

public class PatternTests
{
    private static byte[] Pat()
    {
        var o = new List<byte>();
        void U16(int v) { o.Add((byte)(v >> 8)); o.Add((byte)v); }
        void U32(long v) { o.Add((byte)(v >> 24)); o.Add((byte)(v >> 16)); o.Add((byte)(v >> 8)); o.Add((byte)v); }
        o.AddRange(Encoding.ASCII.GetBytes("8BPT")); U16(1); U32(1);
        U32(1); U32(1); U16(2); U16(2);
        string name = "Test Paper";
        U32(name.Length); o.AddRange(Encoding.BigEndianUnicode.GetBytes(name));
        o.Add(4); o.AddRange(Encoding.ASCII.GetBytes("abcd"));
        var vm = new List<byte>();
        void V32(long v) { vm.Add((byte)(v >> 24)); vm.Add((byte)(v >> 16)); vm.Add((byte)(v >> 8)); vm.Add((byte)v); }
        for (int i = 0; i < 4; i++) V32(i < 2 ? 0 : 2);
        V32(1);
        var ch = new List<byte>();
        void C32(long v) { ch.Add((byte)(v >> 24)); ch.Add((byte)(v >> 16)); ch.Add((byte)(v >> 8)); ch.Add((byte)v); }
        C32(8); C32(0); C32(0); C32(2); C32(2); ch.Add(0); ch.Add(8); ch.Add(0);
        ch.AddRange(new byte[] { 10, 20, 30, 40 });
        V32(1); V32(ch.Count); vm.AddRange(ch);
        V32(0); V32(0);
        U32(3); U32(vm.Count); o.AddRange(vm);
        return o.ToArray();
    }

    [Fact]
    public void APatternFileGivesItsTilesAndNames()
    {
        var l = Patterns.ReadPat(Pat());
        var p = Assert.Single(l);
        Assert.Equal("Test Paper", p.Name);
        Assert.Equal((2, 2), (p.W, p.H));
        Assert.Equal(new byte[] { 30, 30, 30, 255 }, p.Rgba[8..12]);
        Assert.Throws<FormatException>(() => Patterns.ReadPat(Encoding.ASCII.GetBytes("8BPS not a pattern file")));
    }
}

public class SwatchTests
{
    [Fact]
    public void SwatchesComeBackNamedWhenTheFileNamesThem()
    {
        var o = new List<byte>();
        void U16(int v) { o.Add((byte)(v >> 8)); o.Add((byte)v); }
        U16(1); U16(1); U16(0); U16(65535); U16(0); U16(32768); U16(0);
        U16(2); U16(1); U16(0); U16(65535); U16(0); U16(32768); U16(0);
        string n = "Pink";
        o.Add(0); o.Add(0); o.Add(0); o.Add((byte)(n.Length + 1));
        o.AddRange(Encoding.BigEndianUnicode.GetBytes(n)); o.Add(0); o.Add(0);
        var l = GradePresets.ReadAco(o.ToArray());
        var s = Assert.Single(l);
        Assert.Equal("Pink", s.Name);
        Assert.Equal(1f, s.R, 3); Assert.Equal(0f, s.G, 3); Assert.Equal(0.5f, s.B, 2);
        Assert.Throws<FormatException>(() => GradePresets.ReadAco(new byte[] { 0, 9, 0, 0 }));
    }
}
