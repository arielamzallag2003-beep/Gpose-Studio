using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GPoseStudio;

internal static class Patterns
{
    public const int MaxSide = 1024;

    public static List<(string Name, int W, int H, byte[] Rgba)> ReadPat(byte[] d)
    {
        var outp = new List<(string, int, int, byte[])>();
        if (d.Length < 10 || Encoding.ASCII.GetString(d, 0, 4) != "8BPT") throw new FormatException("not a Photoshop patterns file");
        int p = 4;
        int U16() { Need(2); int v = d[p] << 8 | d[p + 1]; p += 2; return v; }
        uint U32() { Need(4); uint v = (uint)(d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]); p += 4; return v; }
        void Need(int n) { if (n < 0 || p + n > d.Length) throw new FormatException("the patterns file ends early"); }
        int ver = U16();
        if (ver != 1) throw new FormatException("an unknown patterns file version");
        uint count = U32();
        for (uint k = 0; k < Math.Min(count, 2000u); k++)
        {
            U32();
            uint mode = U32();
            int h = U16(), w = U16();
            uint nameLen = U32();
            if (nameLen > 4096) throw new FormatException("a pattern name longer than any Photoshop writes");
            Need((int)nameLen * 2);
            string name = Encoding.BigEndianUnicode.GetString(d, p, (int)nameLen * 2).TrimEnd('\0');
            p += (int)nameLen * 2;
            Need(1); int idLen = d[p]; p += 1 + idLen;
            byte[]? palette = null;
            if (mode == 2) { Need(768); palette = d.AsSpan(p, 768).ToArray(); p += 768 + 4; }
            U32();
            uint vmLen = U32();
            int vmEnd = p + (int)vmLen;
            if (vmLen > (uint)(d.Length - p)) throw new FormatException("a pattern runs past the end of the file");
            p += 16;
            uint chans = U32();
            int want = mode switch { 3 => 3, 1 => 1, 2 => 1, 4 => 4, _ => 0 };
            var planes = new List<byte[]>();
            for (uint c = 0; c < chans + 2 && p + 4 <= vmEnd; c++)
            {
                uint written = U32();
                if (written == 0) continue;
                uint len = U32();
                int next = p + (int)len;
                if (len == 0 || next > vmEnd) break;
                if (planes.Count < want)
                {
                    U32();
                    int top = (int)U32(), left = (int)U32(), bottom = (int)U32(), right = (int)U32();
                    int depth = U16();
                    Need(1); int comp = d[p]; p++;
                    int cw = right - left, ch = bottom - top;
                    var plane = new byte[Math.Max(0, w * h)];
                    if (depth == 8 && cw == w && ch == h && w > 0 && h > 0)
                    {
                        if (comp == 0) Buffer.BlockCopy(d, p, plane, 0, Math.Min(plane.Length, next - p));
                        else UnpackRows(d, p, next, plane, w, h);
                    }
                    planes.Add(plane);
                }
                p = next;
            }
            p = vmEnd;
            if (w <= 0 || h <= 0 || planes.Count < want || want == 0) continue;
            var rgba = new byte[w * h * 4];
            for (int i = 0; i < w * h; i++)
            {
                byte r, g, b;
                if (mode == 3) { r = planes[0][i]; g = planes[1][i]; b = planes[2][i]; }
                else if (mode == 2 && palette != null) { int idx = planes[0][i]; r = palette[idx * 3]; g = palette[idx * 3 + 1]; b = palette[idx * 3 + 2]; }
                else if (mode == 4) { r = (byte)(255 - planes[0][i]); g = (byte)(255 - planes[1][i]); b = (byte)(255 - planes[2][i]); }
                else { r = g = b = planes[0][i]; }
                rgba[i * 4] = r; rgba[i * 4 + 1] = g; rgba[i * 4 + 2] = b; rgba[i * 4 + 3] = 255;
            }
            outp.Add((Clean(name), w, h, rgba));
        }
        return outp;
    }

    private static void UnpackRows(byte[] d, int pos, int end, byte[] plane, int w, int h)
    {
        int src = pos + h * 2;
        for (int y = 0; y < h && src < end; y++)
        {
            int rowLen = d[pos + y * 2] << 8 | d[pos + y * 2 + 1];
            int e = Math.Min(src + rowLen, end), x = 0, o = y * w;
            while (src < e && x < w)
            {
                int n = (sbyte)d[src++];
                if (n >= 0) { int k = Math.Min(n + 1, w - x); Buffer.BlockCopy(d, src, plane, o + x, Math.Min(k, Math.Max(0, e - src))); src += n + 1; x += k; }
                else if (n != -128) { int k = Math.Min(1 - n, w - x); byte v = d[src++]; for (int j = 0; j < k; j++) plane[o + x + j] = v; x += k; }
            }
            src = e;
        }
    }

    private static string Clean(string n)
    {
        int eq = n.LastIndexOf('=');
        if (n.StartsWith("$$$") && eq >= 0) n = n[(eq + 1)..];
        return n.Trim();
    }

    public static string? FolderOverride;
    public static string FolderPath
    {
        get
        {
            var d = FolderOverride ?? Path.Combine(Services.PluginInterface.GetPluginConfigDirectory(), "patterns");
            try { Directory.CreateDirectory(d); } catch { }
            return d;
        }
    }

    public static List<string> Names()
    {
        try { return Directory.EnumerateFiles(FolderPath, "*.png").Select(Path.GetFileNameWithoutExtension).OfType<string>().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(); }
        catch { return new List<string>(); }
    }

    public static string FileFor(string name) => Path.Combine(FolderPath, Safe(name) + ".png");
    public static string ThumbFor(string name) => Path.Combine(FolderPath, "thumbs", Safe(name) + ".png");
    public static string PickerImage(string name) => File.Exists(ThumbFor(name)) ? ThumbFor(name) : FileFor(name);

    private static string Safe(string n)
    {
        var s = new string(n.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
        return s.Length == 0 ? "pattern" : (s.Length > 80 ? s[..80] : s);
    }

    private static List<(string, int, int, byte[])> Read(string name, string ext, byte[] bytes)
    {
        if (ext == ".png") return new List<(string, int, int, byte[])> { Png(bytes, name) };
        if (bytes.Length > 24 && Encoding.ASCII.GetString(bytes, 20, 4) == "GPAT")
        {
            var (n, w, h, rgba) = KritaResources.ReadGimpPat(bytes, name);
            return new List<(string, int, int, byte[])> { (n, w, h, rgba) };
        }
        return ReadPat(bytes);
    }

    public static (bool Ok, string Message) Import(string path)
    {
        try
        {
            List<(string, int, int, byte[])> list;
            if (Directory.Exists(path) || path.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase))
            {
                var files = Directory.Exists(path)
                    ? Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories)
                        .Where(f => f.EndsWith(".pat", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        .Take(1000).Select(f => (Path.GetFileNameWithoutExtension(f), Path.GetExtension(f).ToLowerInvariant(), File.ReadAllBytes(f), f)).ToList()
                    : KritaResources.FromBundle(path, "patterns", ".pat", ".png");
                list = new();
                foreach (var (fn, fe, fb, _) in files) { try { list.AddRange(Read(fn.Replace('_', ' '), fe, fb)); } catch { } }
            }
            else
            {
                if (new FileInfo(path).Length > 200L * 1024 * 1024) return (false, "That file is far too big.");
                list = Read(Path.GetFileNameWithoutExtension(path), Path.GetExtension(path).ToLowerInvariant(), File.ReadAllBytes(path));
            }
            int n = 0;
            foreach (var (name, w, h, rgba) in list)
            {
                var (sw, sh, small) = Shrink(w, h, rgba, MaxSide);
                File.WriteAllBytes(FileFor(name), GPoseStudio.Png.Encode(sw, sh, small));
                var (tw, th, tiny) = Shrink(w, h, rgba, 64);
                Directory.CreateDirectory(Path.Combine(FolderPath, "thumbs"));
                File.WriteAllBytes(ThumbFor(name), GPoseStudio.Png.Encode(tw, th, tiny));
                n++;
            }
            return n > 0 ? (true, $"Added {n} pattern{(n == 1 ? "" : "s")} from {Path.GetFileNameWithoutExtension(path)}.") : (false, "No patterns the plugin can use were in that file.");
        }
        catch (FormatException ex) { return (false, Path.GetFileName(path) + ": " + ex.Message); }
        catch (Exception ex) { return (false, "Could not add it: " + ex.Message); }
    }

    private static (string, int, int, byte[]) Png(byte[] b, string name)
    {
        var (w, h, rgba) = PngReader.Decode(b);
        return (name, w, h, rgba);
    }

    private static (int, int, byte[]) Shrink(int w, int h, byte[] rgba, int max)
    {
        if (Math.Max(w, h) <= max) return (w, h, rgba);
        float s = (float)max / Math.Max(w, h);
        int ow = Math.Max(1, (int)(w * s)), oh = Math.Max(1, (int)(h * s));
        var o = new byte[ow * oh * 4];
        for (int y = 0; y < oh; y++)
            for (int x = 0; x < ow; x++)
            {
                int sx0 = x * w / ow, sx1 = Math.Max(sx0 + 1, (x + 1) * w / ow), sy0 = y * h / oh, sy1 = Math.Max(sy0 + 1, (y + 1) * h / oh);
                for (int c = 0; c < 4; c++)
                {
                    int sum = 0, cnt = 0;
                    for (int yy = sy0; yy < sy1; yy++) for (int xx = sx0; xx < sx1; xx++) { sum += rgba[(yy * w + xx) * 4 + c]; cnt++; }
                    o[(y * ow + x) * 4 + c] = (byte)(sum / cnt);
                }
            }
        return (ow, oh, o);
    }

    public static readonly string[] Makeable = { "Paper grain", "Canvas weave", "Screentone dots", "Screentone lines", "Crosshatch", "Film grain" };

    public static (int W, int H, byte[] Rgba) Make(string kind, float density, int seed)
    {
        const int N = 512;
        var v = new float[N * N];
        var rng = new Random(seed);
        density = Math.Clamp(density, 0f, 1f);
        float[] Lattice(int cells)
        {
            var l = new float[cells * cells];
            for (int i = 0; i < l.Length; i++) l[i] = (float)rng.NextDouble();
            return l;
        }
        float Noise(float[] l, int cells, float x, float y)
        {
            float fx = x * cells / N, fy = y * cells / N;
            int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
            float At(int xx, int yy) => l[((yy % cells + cells) % cells) * cells + (xx % cells + cells) % cells];
            float a = At(x0, y0) + (At(x0 + 1, y0) - At(x0, y0)) * tx;
            float b = At(x0, y0 + 1) + (At(x0 + 1, y0 + 1) - At(x0, y0 + 1)) * tx;
            return a + (b - a) * ty;
        }
        float Fbm(float x, float y, int baseCells, int oct, List<float[]> ls)
        {
            float s = 0, amp = 0.5f, tot = 0;
            for (int o = 0; o < oct; o++) { int c = baseCells << o; s += Noise(ls[o], c, x, y) * amp; tot += amp; amp *= 0.5f; }
            return s / tot;
        }
        int period = (int)(8 + density * 24);
        while (N % period != 0) period++;
        switch (kind)
        {
            case "Paper grain":
            {
                int bc = 8 + (int)((1 - density) * 24);
                var ls = Enumerable.Range(0, 5).Select(o => Lattice(bc << o)).ToList();
                var fib = Lattice(16);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float g = Fbm(x, y, bc, 5, ls);
                        float f = Noise(fib, 16, x, y * 4f);
                        v[y * N + x] = 0.5f + (g - 0.5f) * 0.9f + (f - 0.5f) * 0.25f;
                    }
                break;
            }
            case "Canvas weave":
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = (float)x / period, w = (float)y / period;
                        bool over = (((int)MathF.Floor(u) + (int)MathF.Floor(w)) & 1) == 0;
                        float warp = MathF.Sin(MathF.PI * (u - MathF.Floor(u)));
                        float weft = MathF.Sin(MathF.PI * (w - MathF.Floor(w)));
                        float thread = over ? warp * (0.6f + 0.4f * weft) : weft * (0.6f + 0.4f * warp);
                        v[y * N + x] = 0.3f + 0.5f * thread + ((float)rng.NextDouble() - 0.5f) * 0.08f;
                    }
                break;
            case "Screentone dots":
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float cx = (x % period) - period / 2f + 0.5f, cy = (y % period) - period / 2f + 0.5f;
                        float d = MathF.Sqrt(cx * cx + cy * cy) / (period * 0.35f);
                        v[y * N + x] = d < 1f ? 0.15f : 0.85f;
                    }
                break;
            case "Screentone lines":
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        v[y * N + x] = (y % period) < period * 0.4f ? 0.2f : 0.85f;
                break;
            case "Crosshatch":
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        bool a = ((x + y) % period) < Math.Max(1, period / 6);
                        bool b = ((x - y + N) % period) < Math.Max(1, period / 6);
                        v[y * N + x] = a || b ? 0.2f : 0.8f;
                    }
                break;
            default:
            {
                int c = 64 + (int)((1 - density) * 192);
                while (N % c != 0) c++;
                var l = Lattice(c);
                var l2 = Lattice(c * 2 > N ? c : c * 2);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        v[y * N + x] = 0.5f + (Noise(l, c, x, y) - 0.5f) * 0.7f + (Noise(l2, c * 2 > N ? c : c * 2, x, y) - 0.5f) * 0.4f;
                break;
            }
        }
        var rgba = new byte[N * N * 4];
        for (int i = 0; i < N * N; i++)
        {
            byte g = (byte)(Math.Clamp(v[i], 0f, 1f) * 255f + 0.5f);
            rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = g; rgba[i * 4 + 3] = 255;
        }
        return (N, N, rgba);
    }

    public static string MakeAndStore(string kind, float density, int seed)
    {
        var (w, h, rgba) = Make(kind, density, seed);
        string name = $"Made: {kind} {(int)(density * 100)}";
        File.WriteAllBytes(FileFor(name), GPoseStudio.Png.Encode(w, h, rgba));
        var (tw, th, tiny) = Shrink(w, h, rgba, 64);
        Directory.CreateDirectory(Path.Combine(FolderPath, "thumbs"));
        File.WriteAllBytes(ThumbFor(name), GPoseStudio.Png.Encode(tw, th, tiny));
        return name;
    }

    public static (int W, int H, byte[] Rgba)? Load(string name)
    {
        try { var f = FileFor(name); return File.Exists(f) ? PngReader.Decode(File.ReadAllBytes(f)) : null; }
        catch { return null; }
    }

    public static List<string> FindCandidates()
    {
        var krita = new List<string>();
        foreach (var b in KritaResources.Bundles())
        {
            try
            {
                using var z = System.IO.Compression.ZipFile.OpenRead(b);
                if (z.Entries.Any(e => e.FullName.StartsWith("patterns/", StringComparison.OrdinalIgnoreCase) && e.Length > 0)) krita.Add(b);
            }
            catch { }
        }
        foreach (var r in KritaResources.Roots())
        {
            var dir = Path.Combine(r, "patterns");
            try { if (Directory.Exists(dir) && Directory.EnumerateFiles(dir).Any()) krita.Add(dir); } catch { }
        }
        var outp = GradePresets.PhotoshopPresetFiles(Path.Combine("Presets", "Patterns"), ".pat").ToList();
        outp.AddRange(GradePresets.PhotoshopPresetFiles("Required", ".pat"));
        try
        {
            var dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(dl)) outp.AddRange(Directory.EnumerateFiles(dl, "*.pat"));
        }
        catch { }
        outp.AddRange(krita);
        return outp.Distinct().ToList();
    }
}
