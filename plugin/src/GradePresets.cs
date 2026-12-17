using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GPoseStudio;

internal static class GradePresets
{

    public sealed record Lut(int Size, float[] Rgb);

    public static Lut ReadCube(string text)
    {
        int size = 0;
        float[] dmin = { 0, 0, 0 }, dmax = { 1, 1, 1 };
        var vals = new List<float>();
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts[0] == "LUT_3D_SIZE") { size = int.Parse(parts[1], CultureInfo.InvariantCulture); continue; }
            if (parts[0] == "LUT_1D_SIZE") throw new FormatException("1D LUTs are not supported, only 3D ones");
            if (parts[0] == "DOMAIN_MIN" && parts.Length >= 4) { for (int i = 0; i < 3; i++) dmin[i] = F(parts[i + 1]); continue; }
            if (parts[0] == "DOMAIN_MAX" && parts.Length >= 4) { for (int i = 0; i < 3; i++) dmax[i] = F(parts[i + 1]); continue; }
            if (char.IsLetter(parts[0][0])) continue;
            if (parts.Length < 3) continue;
            vals.Add(F(parts[0])); vals.Add(F(parts[1])); vals.Add(F(parts[2]));
        }
        if (size < 2 || size > 128) throw new FormatException("not a 3D LUT this plugin can use (size 2 to 128)");
        if (vals.Count < size * size * size * 3) throw new FormatException("the LUT has fewer entries than its size says");
        var rgb = vals.Take(size * size * size * 3).ToArray();
        for (int i = 0; i < rgb.Length; i++)
        {
            int c = i % 3;
            float span = dmax[c] - dmin[c];
            if (Math.Abs(span - 1f) > 1e-4f || Math.Abs(dmin[c]) > 1e-4f) rgb[i] = (rgb[i] - dmin[c]) / Math.Max(span, 1e-4f);
        }
        return new Lut(size, rgb);
    }

    public static Lut Read3dl(string text)
    {
        var lines = text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').ToList();
        int mesh = -1;
        var vals = new List<int>();
        foreach (var l in lines)
        {
            var parts = l.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (!parts.All(p => int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))) continue;
            if (mesh < 0 && parts.Length > 3) { mesh = parts.Length; continue; }
            if (parts.Length == 3) foreach (var p in parts) vals.Add(int.Parse(p, CultureInfo.InvariantCulture));
        }
        int n = mesh;
        if (n < 0) n = (int)Math.Round(Math.Cbrt(vals.Count / 3));
        if (n < 2 || n > 128 || vals.Count < n * n * n * 3) throw new FormatException("not a 3D LUT this plugin can use");
        int max = vals.Max();
        float scale = max <= 1023 ? 1023f : max <= 4095 ? 4095f : max <= 16383 ? 16383f : 65535f;
        var rgb = new float[n * n * n * 3];
        int k = 0;
        for (int r = 0; r < n; r++)
            for (int g = 0; g < n; g++)
                for (int b = 0; b < n; b++, k++)
                {
                    int o = ((b * n + g) * n + r) * 3;
                    rgb[o] = vals[k * 3] / scale; rgb[o + 1] = vals[k * 3 + 1] / scale; rgb[o + 2] = vals[k * 3 + 2] / scale;
                }
        return new Lut(n, rgb);
    }

    public static Lut ReadLut(string path)
    {
        var text = File.ReadAllText(path);
        return path.EndsWith(".3dl", StringComparison.OrdinalIgnoreCase) ? Read3dl(text) : ReadCube(text);
    }

    private static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

    public static List<float[]> ReadAcv(byte[] d)
    {
        int p = 0;
        int U16() { if (p + 2 > d.Length) throw new FormatException("the curves file ends early"); int v = d[p] << 8 | d[p + 1]; p += 2; return v; }
        int ver = U16();
        if (ver != 1 && ver != 4) throw new FormatException("not a Photoshop curves file");
        int count = U16();
        var outp = new List<float[]>();
        for (int c = 0; c < Math.Min(count, 16); c++)
        {
            int n = U16();
            if (n > 64) throw new FormatException("a curve with more points than Photoshop allows");
            var pts = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                int y = U16(), x = U16();
                pts[i * 2] = Math.Clamp(x / 255f, 0f, 1f); pts[i * 2 + 1] = Math.Clamp(y / 255f, 0f, 1f);
            }
            outp.Add(pts);
        }
        return outp;
    }

    public static float[] CurveTable(float[] pts, int n = 256)
    {
        var t = new float[n];
        if (pts.Length < 4) { for (int i = 0; i < n; i++) t[i] = i / (float)(n - 1); return t; }
        var xs = new List<float>(); var ys = new List<float>();
        var pairs = Enumerable.Range(0, pts.Length / 2).Select(i => (X: pts[i * 2], Y: pts[i * 2 + 1])).OrderBy(q => q.X).ToList();
        foreach (var (x, y) in pairs) { if (xs.Count > 0 && x - xs[^1] < 1e-4f) continue; xs.Add(x); ys.Add(y); }
        int m = xs.Count;
        if (m < 2) { for (int i = 0; i < n; i++) t[i] = ys[0]; return t; }
        var y2 = new double[m]; var u = new double[m];
        for (int i = 1; i < m - 1; i++)
        {
            double sig = (xs[i] - xs[i - 1]) / (double)(xs[i + 1] - xs[i - 1]);
            double pp = sig * y2[i - 1] + 2.0;
            y2[i] = (sig - 1.0) / pp;
            u[i] = (ys[i + 1] - ys[i]) / (double)(xs[i + 1] - xs[i]) - (ys[i] - ys[i - 1]) / (double)(xs[i] - xs[i - 1]);
            u[i] = (6.0 * u[i] / (xs[i + 1] - xs[i - 1]) - sig * u[i - 1]) / pp;
        }
        for (int k = m - 2; k >= 0; k--) y2[k] = y2[k] * y2[k + 1] + u[k];
        for (int i = 0; i < n; i++)
        {
            float x = i / (float)(n - 1);
            float v;
            if (x <= xs[0]) v = ys[0];
            else if (x >= xs[m - 1]) v = ys[m - 1];
            else
            {
                int k = 0;
                while (k < m - 2 && x > xs[k + 1]) k++;
                double h = xs[k + 1] - xs[k], a = (xs[k + 1] - x) / h, b = (x - xs[k]) / h;
                v = (float)(a * ys[k] + b * ys[k + 1] + ((a * a * a - a) * y2[k] + (b * b * b - b) * y2[k + 1]) * h * h / 6.0);
            }
            t[i] = Math.Clamp(v, 0f, 1f);
        }
        return t;
    }

    public static (float[] Weights, float[]? Tint) ReadBlw(byte[] d)
    {
        if (d.Length < 8) throw new FormatException("not a black & white preset");
        var o = ActionDescriptor.Read(d, 4, out _);
        string[] keys = { "Rd  ", "Yllw", "Grn ", "Cyn ", "Bl  ", "Mgnt" };
        float[] def = { 0.4f, 0.6f, 0.4f, 0.6f, 0.2f, 0.8f };
        var w = keys.Select((k, i) => (float)ActionDescriptor.Num(o, k, def[i] * 100) / 100f).ToArray();
        float[]? tint = null;
        if (ActionDescriptor.Bool(o, "useTint", false) && ReadColor(ActionDescriptor.Sub(o, "tintColor")) is { } t) tint = t;
        return (w, tint);
    }

    public static List<(string Name, float[] Stops, float[] Alpha)> ReadGrd(byte[] d)
    {
        if (d.Length < 10 || Encoding.ASCII.GetString(d, 0, 4) != "8BGR") throw new FormatException("not a Photoshop gradients file");
        int ver = d[4] << 8 | d[5];
        if (ver != 5) throw new FormatException("only gradients from Photoshop 6 or later are supported");
        var top = ActionDescriptor.Read(d, 10, out _);
        var outp = new List<(string, float[], float[])>();
        foreach (var g in ActionDescriptor.List(top, "GrdL")?.OfType<Dictionary<string, object>>() ?? Enumerable.Empty<Dictionary<string, object>>())
        {
            var grad = ActionDescriptor.Sub(g, "Grad");
            if (grad == null) continue;
            if (ActionDescriptor.List(grad, "Clrs") is not { } clrs) continue;
            var stops = new List<float>();
            foreach (var cs in clrs.OfType<Dictionary<string, object>>())
            {
                float pos = (float)ActionDescriptor.Num(cs, "Lctn", 0) / 4096f;
                string type = cs.TryGetValue("Type", out var ty) ? ty as string ?? "" : "";
                float[] c = type.EndsWith("BckC") ? new[] { 1f, 1f, 1f } : type.EndsWith("FrgC") ? new[] { 0f, 0f, 0f }
                          : ReadColor(ActionDescriptor.Sub(cs, "Clr ")) ?? new[] { 0.5f, 0.5f, 0.5f };
                stops.Add(Math.Clamp(pos, 0f, 1f)); stops.AddRange(c);
            }
            var alpha = new List<float>();
            foreach (var ts in ActionDescriptor.List(grad, "Trns")?.OfType<Dictionary<string, object>>() ?? Enumerable.Empty<Dictionary<string, object>>())
            {
                alpha.Add(Math.Clamp((float)ActionDescriptor.Num(ts, "Lctn", 0) / 4096f, 0f, 1f));
                alpha.Add(Math.Clamp((float)ActionDescriptor.Num(ts, "Opct", 100) / 100f, 0f, 1f));
            }
            if (stops.Count >= 8) outp.Add((CleanName(ActionDescriptor.Text(grad, "Nm  ")), stops.ToArray(), alpha.ToArray()));
        }
        return outp;
    }

    private static string CleanName(string n)
    {
        int eq = n.LastIndexOf('=');
        if (n.StartsWith("$$$") && eq >= 0) n = n[(eq + 1)..];
        return n.Replace('_', ' ').Trim();
    }

    public static float[]? ReadColor(Dictionary<string, object>? c)
    {
        if (c == null) return null;
        string cls = ActionDescriptor.Text(c, "_class");
        double N(string k, double f = 0) => ActionDescriptor.Num(c, k, f);
        switch (cls)
        {
            case "RGBC":
                return new[] { (float)(N("Rd  ") / 255), (float)(N("Grn ") / 255), (float)(N("Bl  ", N("Blue")) / 255) };
            case "Grsc":
            {
                float v = 1f - (float)(N("Gry ") / 100); return new[] { v, v, v };
            }
            case "HSBC":
            {
                double h = N("H   ") / 360.0, s = N("Strt") / 100.0, b = N("Brgh") / 100.0;
                double r = Math.Clamp(Math.Abs(h * 6 - 3) - 1, 0, 1), g = Math.Clamp(2 - Math.Abs(h * 6 - 2), 0, 1), bl = Math.Clamp(2 - Math.Abs(h * 6 - 4), 0, 1);
                return new[] { (float)(b * (1 - s + s * r)), (float)(b * (1 - s + s * g)), (float)(b * (1 - s + s * bl)) };
            }
            case "CMYC":
            {
                double cy = N("Cyn ") / 100, m = N("Mgnt") / 100, y = N("Ylw ") / 100, k = N("Blck") / 100;
                return new[] { (float)((1 - cy) * (1 - k)), (float)((1 - m) * (1 - k)), (float)((1 - y) * (1 - k)) };
            }
            case "LbCl":
            {
                double L = N("Lmnc"), a = N("A   "), bb = N("B   ");
                double fy = (L + 16) / 116, fx = fy + a / 500, fz = fy - bb / 200;
                double F3(double t) => t * t * t > 0.008856 ? t * t * t : (t - 16.0 / 116) / 7.787;
                double X = 0.9642 * F3(fx), Y = F3(fy), Z = 0.8249 * F3(fz);
                double r = 3.1339 * X - 1.6169 * Y - 0.4906 * Z, g = -0.9788 * X + 1.9161 * Y + 0.0335 * Z, b = 0.0719 * X - 0.2290 * Y + 1.4052 * Z;
                double G(double v) => v <= 0.0031308 ? 12.92 * v : 1.055 * Math.Pow(Math.Max(v, 0), 1 / 2.4) - 0.055;
                return new[] { (float)Math.Clamp(G(r), 0, 1), (float)Math.Clamp(G(g), 0, 1), (float)Math.Clamp(G(b), 0, 1) };
            }
            default: return null;
        }
    }

    public static float[] AlphaTable(float[] alpha, int n = 256)
    {
        var t = new float[n];
        int m = alpha.Length / 2;
        if (m == 0) { Array.Fill(t, 1f); return t; }
        var s = Enumerable.Range(0, m).Select(i => (P: alpha[i * 2], A: alpha[i * 2 + 1])).OrderBy(q => q.P).ToList();
        for (int i = 0; i < n; i++)
        {
            float x = i / (float)(n - 1);
            if (x <= s[0].P) { t[i] = s[0].A; continue; }
            if (x >= s[^1].P) { t[i] = s[^1].A; continue; }
            int k = 0;
            while (k < s.Count - 1 && x > s[k + 1].P) k++;
            float f = (x - s[k].P) / Math.Max(s[k + 1].P - s[k].P, 1e-5f);
            t[i] = s[k].A + (s[k + 1].A - s[k].A) * f;
        }
        return t;
    }

    public static float[] GradientTable(float[] stops, int n = 256)
    {
        var t = new float[n * 3];
        int m = stops.Length / 4;
        if (m == 0) return t;
        var s = Enumerable.Range(0, m).Select(i => (P: stops[i * 4], R: stops[i * 4 + 1], G: stops[i * 4 + 2], B: stops[i * 4 + 3])).OrderBy(q => q.P).ToList();
        for (int i = 0; i < n; i++)
        {
            float x = i / (float)(n - 1);
            int k = 0;
            while (k < s.Count - 1 && x > s[k + 1].P) k++;
            var a = s[k]; var b = s[Math.Min(k + 1, s.Count - 1)];
            float f = b.P > a.P ? Math.Clamp((x - a.P) / (b.P - a.P), 0f, 1f) : (x <= a.P ? 0f : 1f);
            if (x <= s[0].P) { a = b = s[0]; f = 0; }
            t[i * 3] = a.R + (b.R - a.R) * f; t[i * 3 + 1] = a.G + (b.G - a.G) * f; t[i * 3 + 2] = a.B + (b.B - a.B) * f;
        }
        return t;
    }

    public static List<(string Name, float R, float G, float B)> ReadAco(byte[] d)
    {
        int p = 0;
        int U16() { if (p + 2 > d.Length) throw new FormatException("the swatches file ends early"); int v = d[p] << 8 | d[p + 1]; p += 2; return v; }
        float F32() { if (p + 4 > d.Length) throw new FormatException("the swatches file ends early"); int v = d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]; p += 4; return BitConverter.Int32BitsToSingle(v); }
        (float, float, float)? Colour()
        {
            int space = U16();
            if (space == 20)
            {
                double X = F32(), Y = F32(), Z = F32();
                double r = 3.1338561 * X - 1.6168667 * Y - 0.4906146 * Z, g = -0.9787684 * X + 1.9161415 * Y + 0.0334540 * Z, bl = 0.0719453 * X - 0.2289914 * Y + 1.4052427 * Z;
                float G(double v) => (float)Math.Clamp(v <= 0.0031308 ? 12.92 * v : 1.055 * Math.Pow(Math.Max(v, 0), 1 / 2.4) - 0.055, 0, 1);
                return (G(r), G(g), G(bl));
            }
            int w = U16(), x = U16(), y = U16(), z = U16();
            switch (space)
            {
                case 0: return (w / 65535f, x / 65535f, y / 65535f);
                case 1:
                {
                    float h = w / 65535f, s = x / 65535f, v = y / 65535f;
                    float r = Math.Clamp(Math.Abs(h * 6 - 3) - 1, 0, 1), g = Math.Clamp(2 - Math.Abs(h * 6 - 2), 0, 1), b = Math.Clamp(2 - Math.Abs(h * 6 - 4), 0, 1);
                    return (v * (1 - s + s * r), v * (1 - s + s * g), v * (1 - s + s * b));
                }
                case 2: { float k = z / 65535f; return (w / 65535f * k, x / 65535f * k, y / 65535f * k); }
                case 8: { float g = 1f - w / 10000f; return (g, g, g); }
                case 7:
                {
                    var lab = new Dictionary<string, object> { ["_class"] = "LbCl", ["Lmnc"] = w / 100.0, ["A   "] = (short)x / 100.0, ["B   "] = (short)y / 100.0 };
                    var c = ReadColor(lab)!; return (c[0], c[1], c[2]);
                }
                default: return null;
            }
        }
        int ver = U16();
        if (ver != 1 && ver != 2) throw new FormatException("not a Photoshop swatches file");
        var first = new List<(string, float, float, float)>();
        var named = new List<(string, float, float, float)>();
        int count = U16();
        if (ver == 1)
        {
            for (int i = 0; i < count; i++) { var c = Colour(); if (c is { } v) first.Add(("", v.Item1, v.Item2, v.Item3)); }
            if (p + 4 > d.Length) return first;
            if (U16() != 2) return first;
            count = U16();
        }
        try
        {
            for (int i = 0; i < count; i++)
            {
                var c = Colour();
                if (p + 4 > d.Length) break;
                int nl = d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]; p += 4;
                if (nl < 0 || p + nl * 2 > d.Length) break;
                string name = System.Text.Encoding.BigEndianUnicode.GetString(d, p, nl * 2).TrimEnd('\0'); p += nl * 2;
                if (c is { } v) named.Add((name, v.Item1, v.Item2, v.Item3));
            }
        }
        catch (FormatException) { }
        return named.Count >= first.Count ? named : first;
    }

    public static IEnumerable<string> PhotoshopPresetFiles(string sub, params string[] exts)
    {
        foreach (var ps in BrushLibrary.PhotoshopFolders())
        {
            var dir = Path.Combine(ps, sub);
            if (!Directory.Exists(dir)) continue;
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories).ToList(); }
            catch { continue; }
            foreach (var f in files)
                if (exts.Any(e => f.EndsWith(e, StringComparison.OrdinalIgnoreCase))) yield return f;
        }
    }
}

internal static class LutLibrary
{
    public static string? FolderOverride;
    public static string FolderPath
    {
        get
        {
            var d = FolderOverride ?? Path.Combine(Services.PluginInterface.GetPluginConfigDirectory(), "luts");
            try { Directory.CreateDirectory(d); } catch { }
            return d;
        }
    }

    private static readonly Dictionary<string, GradePresets.Lut?> _cache = new();
    private static readonly object _lock = new();

    public static List<string> Names()
    {
        try
        {
            return Directory.EnumerateFiles(FolderPath)
                .Where(f => f.EndsWith(".cube", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".3dl", StringComparison.OrdinalIgnoreCase))
                .Select(Path.GetFileName).OfType<string>().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch { return new List<string>(); }
    }

    public static GradePresets.Lut? Get(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Contains('/') || name.Contains('\\') || name.Contains("..")) return null;
        lock (_lock)
        {
            if (_cache.TryGetValue(name, out var l)) return l;
            try { l = GradePresets.ReadLut(Path.Combine(FolderPath, name)); }
            catch { l = null; }
            _cache[name] = l;
            return l;
        }
    }

    public static (bool Ok, string Message) Import(string path)
    {
        try
        {
            if (new FileInfo(path).Length > 64L * 1024 * 1024) return (false, "That file is far too big for a LUT.");
            GradePresets.ReadLut(path);
            var dest = Path.Combine(FolderPath, Path.GetFileName(path));
            File.Copy(path, dest, overwrite: true);
            lock (_lock) _cache.Remove(Path.GetFileName(path));
            return (true, "Added " + Path.GetFileNameWithoutExtension(path) + ".");
        }
        catch (FormatException ex) { return (false, Path.GetFileName(path) + ": " + ex.Message); }
        catch (Exception ex) { return (false, "Could not add it: " + ex.Message); }
    }

    public static List<string> FindCandidates()
    {
        var have = new HashSet<string>(Names(), StringComparer.OrdinalIgnoreCase);
        var outp = GradePresets.PhotoshopPresetFiles(Path.Combine("Presets", "3DLUTs"), ".cube", ".3dl").ToList();
        try
        {
            var dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(dl))
                outp.AddRange(Directory.EnumerateFiles(dl).Where(f => f.EndsWith(".cube", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".3dl", StringComparison.OrdinalIgnoreCase)));
        }
        catch { }
        return outp.Where(f => !have.Contains(Path.GetFileName(f))).Distinct().ToList();
    }

    public static void Reset() { lock (_lock) _cache.Clear(); }
}
