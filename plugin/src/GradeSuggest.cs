using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GPoseStudio;

internal static class GradeSuggest
{
    public sealed record Swatch(Vector3 Rgb, float Share, bool Skin);

    public sealed class Analysis
    {
        public List<Swatch> Character = new();
        public List<Swatch> Scene = new();
        public Vector3 Key;
        public bool KeyFromCharacter;
        public float P01, P50, P99;
        public float SubjectLuma, SceneLuma;
        public float SubjectShare;
        public bool HasDepth;
        public Vector3 Cast;
        public float CastStrength;
    }

    public sealed record Suggestion(string Name, string Description, Vector3 Shadow, Vector3 Highlight, Dictionary<string, object> Values);

    public static Analysis Analyse(byte[] rgba, int w, int h, bool swapRB, float[]? depth, int gw, int gh)
    {
        var a = new Analysis();
        Func<float, float, bool> isSubject;
        if (depth != null && gw > 1 && gh > 1 && depth.Length >= gw * gh)
        {
            var mid = new List<float>();
            for (int y = (int)(gh * 0.2f); y < (int)(gh * 0.85f); y++)
                for (int x = (int)(gw * 0.3f); x < (int)(gw * 0.7f); x++)
                {
                    float z = depth[y * gw + x];
                    if (float.IsFinite(z) && z > 0f) mid.Add(z);
                }
            if (mid.Count > 8)
            {
                mid.Sort();
                float zs = mid[(int)(mid.Count * 0.05f)];
                a.HasDepth = true;
                isSubject = (u, v) =>
                {
                    int gx = Math.Clamp((int)(u * gw), 0, gw - 1), gy = Math.Clamp((int)(v * gh), 0, gh - 1);
                    float z = depth[gy * gw + gx];
                    return float.IsFinite(z) && MathF.Abs(z - zs) <= zs * 0.35f;
                };
            }
            else isSubject = Ellipse;
        }
        else isSubject = Ellipse;

        int step = Math.Max(1, (int)MathF.Sqrt(w * h / 24000f));
        var subj = new List<(Vector3 Lab, Vector3 Rgb, float W)>();
        var all = new List<(Vector3 Lab, Vector3 Rgb, float W)>();
        var lumas = new List<float>();
        double sl = 0, sn = 0, bl = 0, bn = 0;
        Vector3 greySum = Vector3.Zero; double greyN = 0;
        for (int y = 0; y < h; y += step)
            for (int x = 0; x < w; x += step)
            {
                int i = (y * w + x) * 4;
                if (i + 2 >= rgba.Length) continue;
                float r = rgba[i] / 255f, g = rgba[i + 1] / 255f, b = rgba[i + 2] / 255f;
                if (swapRB) (r, b) = (b, r);
                var rgb = new Vector3(r, g, b);
                float l = Luma(rgb);
                lumas.Add(l);
                var lab = Oklab(rgb);
                float chroma = MathF.Sqrt(lab.Y * lab.Y + lab.Z * lab.Z);
                bool s = isSubject((x + 0.5f) / w, (y + 0.5f) / h);
                if (s) { sl += l; sn++; } else { bl += l; bn++; }
                if (l > 0.04f && l < 0.97f)
                {
                    float wgt = 0.15f + chroma * 6f;
                    all.Add((lab, rgb, wgt));
                    if (s) subj.Add((lab, rgb, wgt));
                }
                if (chroma < 0.035f && l > 0.15f && l < 0.9f) { greySum += rgb / MathF.Max(l, 0.05f); greyN++; }
            }
        if (lumas.Count == 0) return a;
        lumas.Sort();
        a.P01 = lumas[(int)(lumas.Count * 0.01f)];
        a.P50 = lumas[lumas.Count / 2];
        a.P99 = lumas[Math.Min(lumas.Count - 1, (int)(lumas.Count * 0.99f))];
        a.SubjectLuma = sn > 0 ? (float)(sl / sn) : a.P50;
        a.SceneLuma = bn > 0 ? (float)(bl / bn) : a.P50;
        a.SubjectShare = (float)(sn / Math.Max(1, sn + bn));
        if (greyN > 20)
        {
            var g = greySum / (float)greyN;
            a.Cast = g / MathF.Max((g.X + g.Y + g.Z) / 3f, 1e-3f);
            a.CastStrength = Vector3.Distance(a.Cast, Vector3.One);
        }
        else a.Cast = Vector3.One;

        a.Character = Palette(subj.Count >= 60 ? subj : all, 6);
        a.Scene = Palette(all, 6);
        PickKey(a);
        return a;
    }

    private static bool Ellipse(float u, float v)
    {
        float dx = (u - 0.5f) / 0.22f, dy = (v - 0.55f) / 0.42f;
        return dx * dx + dy * dy < 1f;
    }

    public static void PickKey(Analysis a)
    {
        Swatch? best = null; float bestScore = 0f;
        foreach (var s in a.Character)
        {
            if (s.Skin) continue;
            float score = s.Share * Chroma(s.Rgb);
            if (score > bestScore) { bestScore = score; best = s; }
        }
        a.KeyFromCharacter = best != null && Chroma(best.Rgb) > 0.04f;
        if (!a.KeyFromCharacter)
        {
            foreach (var s in a.Scene)
            {
                float score = s.Share * Chroma(s.Rgb);
                if (score > bestScore) { bestScore = score; best = s; }
            }
        }
        a.Key = best != null && Chroma(best.Rgb) > 0.03f ? best.Rgb : new Vector3(0.85f, 0.6f, 0.4f);
    }

    private static List<Swatch> Palette(List<(Vector3 Lab, Vector3 Rgb, float W)> px, int k)
    {
        var outp = new List<Swatch>();
        if (px.Count == 0) return outp;
        k = Math.Min(k, px.Count);
        var cents = new List<Vector3> { px.OrderByDescending(p => p.W).First().Lab };
        while (cents.Count < k)
        {
            int far = 0; float farD = -1f;
            for (int i = 0; i < px.Count; i++)
            {
                float d = cents.Min(c => Vector3.DistanceSquared(c, px[i].Lab)) * px[i].W;
                if (d > farD) { farD = d; far = i; }
            }
            cents.Add(px[far].Lab);
        }
        var assign = new int[px.Count];
        for (int it = 0; it < 10; it++)
        {
            for (int i = 0; i < px.Count; i++)
            {
                int bi = 0; float bd = float.MaxValue;
                for (int c = 0; c < cents.Count; c++) { float d = Vector3.DistanceSquared(cents[c], px[i].Lab); if (d < bd) { bd = d; bi = c; } }
                assign[i] = bi;
            }
            var sum = new Vector3[cents.Count]; var wsum = new float[cents.Count];
            for (int i = 0; i < px.Count; i++) { sum[assign[i]] += px[i].Lab * px[i].W; wsum[assign[i]] += px[i].W; }
            for (int c = 0; c < cents.Count; c++) if (wsum[c] > 0f) cents[c] = sum[c] / wsum[c];
        }
        var count = new int[cents.Count];
        foreach (var a in assign) count[a]++;
        for (int c = 0; c < cents.Count; c++)
        {
            if (count[c] == 0) continue;
            var rgb = FromOklab(cents[c]);
            outp.Add(new Swatch(rgb, count[c] / (float)px.Count, IsSkin(rgb)));
        }
        return outp.OrderByDescending(s => s.Share).ToList();
    }

    public static List<Suggestion> Build(Analysis a)
    {
        var key = a.Key;
        var lab = Oklab(key);
        float hue = MathF.Atan2(lab.Z, lab.Y);
        float ch = Math.Clamp(MathF.Sqrt(lab.Y * lab.Y + lab.Z * lab.Z), 0.06f, 0.16f);
        Vector3 Hue(float dh, float l, float c) => FromOklab(new Vector3(l, c * MathF.Cos(hue + dh), c * MathF.Sin(hue + dh)));
        var comp = Hue(MathF.PI, 0.45f, ch);
        var keyHi = Hue(0f, 0.82f, ch);
        var warmer = Hue(0.5f, 0.8f, ch);
        var cooler = Hue(-0.5f, 0.4f, ch);

        var basis = new Dictionary<string, object>();
        float inB = a.P01 > 0.03f ? Math.Clamp(a.P01 - 0.01f, 0f, 0.12f) : 0f;
        float inW = a.P99 < 0.96f ? Math.Clamp(a.P99 + 0.02f, 0.82f, 1f) : 1f;
        float norm = Math.Clamp((a.P50 - inB) / Math.Max(inW - inB, 0.05f), 0.05f, 0.95f);
        float gamma = Math.Clamp(MathF.Log(norm) / MathF.Log(0.45f), 0.75f, 1.45f);
        if (inB > 0f || inW < 1f || MathF.Abs(gamma - 1f) > 0.04f)
        {
            basis["EnLevels"] = true; basis["LvAmount"] = 1f;
            basis["LvInBlack"] = inB; basis["LvInWhite"] = inW; basis["LvGamma"] = gamma;
            basis["LvOutBlack"] = 0f; basis["LvOutWhite"] = 1f;
        }
        if (a.CastStrength > 0.025f)
        {
            var c = a.Cast;
            basis["EnCdl"] = true; basis["CdlAmount"] = 1f;
            basis["CdlSlopeR"] = Math.Clamp(1f / c.X, 0.8f, 1.25f); basis["CdlSlopeG"] = Math.Clamp(1f / c.Y, 0.8f, 1.25f); basis["CdlSlopeB"] = Math.Clamp(1f / c.Z, 0.8f, 1.25f);
            basis["CdlOffR"] = 0f; basis["CdlOffG"] = 0f; basis["CdlOffB"] = 0f;
            basis["CdlPowR"] = 1f; basis["CdlPowG"] = 1f; basis["CdlPowB"] = 1f; basis["CdlSat"] = 1f;
        }
        float stand = a.SubjectLuma - a.SceneLuma;

        Dictionary<string, object> With(params (string K, object V)[] kv)
        {
            var d = new Dictionary<string, object>(basis);
            foreach (var (k, v) in kv) d[k] = v;
            return d;
        }
        (string, object)[] SplitTone(Vector3 shadow, Vector3 high, float amount, float balance = 0.5f)
        {
            Vector3 T(Vector3 c) => Vector3.Clamp(new Vector3(0.5f) + (c - new Vector3(Luma(c))) * 0.9f, Vector3.Zero, Vector3.One);
            var s = T(shadow); var hgh = T(high);
            return new (string, object)[]
            {
                ("EnSplitTone", true), ("StAmount", amount), ("StBalance", balance),
                ("StShadowR", s.X), ("StShadowG", s.Y), ("StShadowB", s.Z),
                ("StHighR", hgh.X), ("StHighG", hgh.Y), ("StHighB", hgh.Z),
            };
        }

        var outp = new List<Suggestion>
        {
            new("Natural", "Black, white and the middle put right, and the colour cast taken out. Nothing added.",
                new Vector3(Luma(key) * 0.3f), new Vector3(0.92f), With(("Vibrance", 0.1f))),

            new("Complementary", "Your colour in the highlights, its opposite in the shadows: the character's colour carries the picture.",
                comp, keyHi, With(SplitTone(comp, keyHi, 0.45f).Concat(new (string, object)[] { ("Vibrance", 0.15f), ("Contrast", 0.06f) }).ToArray())),

            new("Harmony", "Neighbours of your colour, warmer above and cooler below: calm, all of a piece.",
                cooler, warmer, With(SplitTone(cooler, warmer, 0.38f).Concat(new (string, object)[] { ("Saturation", 0.05f) }).ToArray())),

            new("Character pop", "The scene behind pulled back -- quieter and a touch darker -- so the character steps forward.",
                new Vector3(0.25f), keyHi, With(("EnSubjectIso", true), ("BgPushStrength", Math.Clamp(0.3f - stand, 0.15f, 0.45f)),
                                                ("EnRim", true), ("SubjectPop", 0.35f), ("EnLens", true), ("Vignette", 0.22f), ("Vibrance", 0.12f))),

            new("Moody", "Darker and denser, the opposite colour in the shadows, a soft vignette: evening, rain, a story.",
                Hue(MathF.PI, 0.25f, ch), Hue(0f, 0.7f, ch * 0.7f),
                With(SplitTone(Hue(MathF.PI, 0.3f, ch), keyHi, 0.35f, 0.4f).Concat(new (string, object)[]
                    { ("Gamma", -0.08f), ("Contrast", 0.1f), ("Saturation", -0.12f), ("EnLens", true), ("Vignette", 0.32f) }).ToArray())),

            new("Duotone", "The whole picture in two colours made from yours: a poster, a cover, a title card.",
                FromOklab(new Vector3(0.18f, ch * 0.6f * MathF.Cos(hue + MathF.PI), ch * 0.6f * MathF.Sin(hue + MathF.PI))), keyHi,
                With(("EnGradMap", true), ("GradMap", 0.55f),
                     ("GmShadowR", Hue(MathF.PI, 0.2f, ch).X), ("GmShadowG", Hue(MathF.PI, 0.2f, ch).Y), ("GmShadowB", Hue(MathF.PI, 0.2f, ch).Z),
                     ("GmMidR", Hue(0f, 0.55f, ch).X), ("GmMidG", Hue(0f, 0.55f, ch).Y), ("GmMidB", Hue(0f, 0.55f, ch).Z),
                     ("GmHighR", Hue(0f, 0.92f, ch * 0.5f).X), ("GmHighG", Hue(0f, 0.92f, ch * 0.5f).Y), ("GmHighB", Hue(0f, 0.92f, ch * 0.5f).Z))),
        };
        return outp;
    }

    public static int Apply(PluginConfig cfg, Suggestion s, float strength)
    {
        int n = 0;
        strength = Math.Clamp(strength, 0f, 1.5f);
        foreach (var (k, v) in s.Values)
        {
            var p = typeof(PluginConfig).GetProperty(k);
            if (p == null || !p.CanWrite) continue;
            if (p.PropertyType == typeof(float) && v is float f)
            {
                float was = (float)p.GetValue(cfg)!;
                p.SetValue(cfg, was + (f - was) * strength);
            }
            else if (p.PropertyType == typeof(bool) && v is bool b) p.SetValue(cfg, b);
            else if (p.PropertyType == typeof(int) && v is int i) p.SetValue(cfg, i);
            else continue;
            n++;
        }
        return n;
    }

    public static float Luma(Vector3 c) => 0.2126f * c.X + 0.7152f * c.Y + 0.0722f * c.Z;

    public static float Chroma(Vector3 rgb) { var l = Oklab(rgb); return MathF.Sqrt(l.Y * l.Y + l.Z * l.Z); }

    public static bool IsSkin(Vector3 rgb)
    {
        var l = Oklab(rgb);
        float c = MathF.Sqrt(l.Y * l.Y + l.Z * l.Z);
        float h = MathF.Atan2(l.Z, l.Y) * 180f / MathF.PI;
        return l.X > 0.45f && c > 0.025f && c < 0.13f && h > 25f && h < 80f;
    }

    public static Vector3 Oklab(Vector3 srgb)
    {
        static float Lin(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        float r = Lin(srgb.X), g = Lin(srgb.Y), b = Lin(srgb.Z);
        float l = MathF.Cbrt(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b);
        float m = MathF.Cbrt(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b);
        float s = MathF.Cbrt(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b);
        return new Vector3(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                           1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                           0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    public static Vector3 FromOklab(Vector3 lab)
    {
        float l = lab.X + 0.3963377774f * lab.Y + 0.2158037573f * lab.Z;
        float m = lab.X - 0.1055613458f * lab.Y - 0.0638541728f * lab.Z;
        float s = lab.X - 0.0894841775f * lab.Y - 1.2914855480f * lab.Z;
        l = l * l * l; m = m * m * m; s = s * s * s;
        float r = 4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s;
        float g = -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s;
        float b = -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s;
        static float Gam(float v) { v = Math.Clamp(v, 0f, 1f); return v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f; }
        return new Vector3(Gam(r), Gam(g), Gam(b));
    }
}
