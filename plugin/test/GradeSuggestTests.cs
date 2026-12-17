using System;
using System.IO;
using System.Linq;
using System.Numerics;
using GPoseStudio;
using Xunit;

public class GradeSuggestTests
{
    private static (byte[] Rgba, int W, int H, float[] Depth, int Gw, int Gh) Shot()
    {
        int w = 320, h = 180, gw = 80, gh = 45;
        var px = new byte[w * h * 4];
        var depth = new float[gw * gh];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                bool body = MathF.Abs(u - 0.5f) < 0.1f && v > 0.35f && v < 0.95f;
                bool face = MathF.Abs(u - 0.5f) < 0.05f && v > 0.18f && v <= 0.35f;
                Vector3 c = face ? new Vector3(0.88f, 0.68f, 0.55f)
                          : body ? new Vector3(0.75f, 0.12f, 0.14f)
                          : new Vector3(0.42f, 0.5f, 0.42f) * (0.6f + 0.6f * v);
                int i = (y * w + x) * 4;
                px[i] = (byte)(c.X * 255); px[i + 1] = (byte)(c.Y * 255); px[i + 2] = (byte)(c.Z * 255); px[i + 3] = 255;
            }
        for (int gy = 0; gy < gh; gy++)
            for (int gx = 0; gx < gw; gx++)
            {
                float u = (gx + 0.5f) / gw, v = (gy + 0.5f) / gh;
                bool ch = MathF.Abs(u - 0.5f) < 0.1f && v > 0.18f && v < 0.95f;
                depth[gy * gw + gx] = ch ? 3f : 12f;
            }
        return (px, w, h, depth, gw, gh);
    }

    [Fact]
    public void TheShotIsReadForItsCharacterPaletteAndCast()
    {
        var (px, w, h, d, gw, gh) = Shot();
        var a = GradeSuggest.Analyse(px, w, h, false, d, gw, gh);
        Assert.True(a.HasDepth);
        Assert.InRange(a.SubjectShare, 0.08f, 0.3f);
        Assert.True(a.KeyFromCharacter);
        Assert.True(a.Key.X > 0.5f && a.Key.Y < 0.3f, $"key {a.Key}");
        Assert.Contains(a.Character, s => s.Skin);
        Assert.True(a.CastStrength > 0.025f);
        Assert.True(a.Cast.Y > a.Cast.X && a.Cast.Y > a.Cast.Z);
    }

    [Fact]
    public void EverySuggestionNamesRealSettingsAndAppliesAtAStrength()
    {
        var (px, w, h, d, gw, gh) = Shot();
        var a = GradeSuggest.Analyse(px, w, h, false, d, gw, gh);
        var list = GradeSuggest.Build(a);
        Assert.True(list.Count >= 5);
        foreach (var s in list)
            foreach (var (k, v) in s.Values)
            {
                var p = typeof(PluginConfig).GetProperty(k);
                Assert.True(p != null, $"{s.Name}: no setting {k}");
                Assert.Equal(p!.PropertyType, v.GetType());
            }
        var nat = list.First(s => s.Name == "Natural");
        Assert.True((float)nat.Values["CdlSlopeG"] < (float)nat.Values["CdlSlopeR"]);

        var cfg = new PluginConfig();
        var comp = list.First(s => s.Name == "Complementary");
        Assert.True(GradeSuggest.Apply(cfg, comp, 0.5f) > 5);
        Assert.True(cfg.EnSplitTone);
        Assert.Equal(0.45f * 0.5f, cfg.StAmount, 3);
    }

    [Fact]
    public void WithoutDepthTheMiddleStandsInForTheCharacter()
    {
        var (px, w, h, _, _, _) = Shot();
        var a = GradeSuggest.Analyse(px, w, h, false, null, 0, 0);
        Assert.False(a.HasDepth);
        Assert.True(a.Key.X > 0.5f);
    }

    [Fact]
    public void ARealCharacterRenderGivesAColourfulKey()
    {
        var dir = Path.Combine(Path.GetTempPath(), "claude");
        var scene = Directory.Exists(dir) ? Directory.GetDirectories(dir, "scene_meddle", SearchOption.AllDirectories).FirstOrDefault() : null;
        if (scene == null || !File.Exists(Path.Combine(scene, "scene_color.png"))) return;
        var (w, h, rgba) = PngReader.Decode(File.ReadAllBytes(Path.Combine(scene, "scene_color.png")));
        var raw = File.ReadAllBytes(Path.Combine(scene, "scene_depth.bin"));
        int dw = BitConverter.ToInt32(raw, 0), dh = BitConverter.ToInt32(raw, 4);
        var z = new float[dw * dh];
        Buffer.BlockCopy(raw, 8, z, 0, z.Length * 4);
        var a = GradeSuggest.Analyse(rgba, w, h, false, z, dw, dh);
        Assert.True(a.HasDepth);
        Assert.InRange(a.SubjectShare, 0.05f, 0.8f);
        Assert.NotEmpty(a.Character);
    }
}
