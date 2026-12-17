using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace GPoseStudio;

internal static class KritaResources
{
    public static IEnumerable<string> Roots()
    {
        var found = new List<string>();
        foreach (var pf in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                                   Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
        {
            try
            {
                if (string.IsNullOrEmpty(pf) || !Directory.Exists(pf)) continue;
                foreach (var d in Directory.EnumerateDirectories(pf, "Krita*"))
                {
                    var s = Path.Combine(d, "share", "krita");
                    if (Directory.Exists(s)) found.Add(s);
                }
            }
            catch { }
        }
        try
        {
            var user = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "krita");
            if (Directory.Exists(user)) found.Add(user);
        }
        catch { }
        return found.Distinct(StringComparer.OrdinalIgnoreCase);
    }

    public static IEnumerable<string> Bundles()
    {
        foreach (var r in Roots())
        {
            string[] files;
            try { files = Directory.Exists(Path.Combine(r, "bundles")) ? Directory.GetFiles(Path.Combine(r, "bundles"), "*.bundle") : Array.Empty<string>(); }
            catch { continue; }
            foreach (var f in files) yield return f;
        }
    }

    public static List<(string Name, string Ext, byte[] Data, string Source)> Find(string kind, params string[] exts)
    {
        var outp = new List<(string, string, byte[], string)>();
        bool Wanted(string n) => exts.Any(e => n.EndsWith(e, StringComparison.OrdinalIgnoreCase));
        foreach (var r in Roots())
        {
            var dir = Path.Combine(r, kind);
            try
            {
                if (Directory.Exists(dir))
                    foreach (var f in Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories).Where(Wanted))
                    {
                        try { if (new FileInfo(f).Length < 64L * 1024 * 1024) outp.Add((Path.GetFileNameWithoutExtension(f), Path.GetExtension(f).ToLowerInvariant(), File.ReadAllBytes(f), dir)); }
                        catch { }
                    }
            }
            catch { }
        }
        foreach (var b in Bundles()) outp.AddRange(FromBundle(b, kind, exts));
        return outp;
    }

    public static List<(string Name, string Ext, byte[] Data, string Source)> FromBundle(string bundle, string kind, params string[] exts)
    {
        var outp = new List<(string, string, byte[], string)>();
        try
        {
            using var z = ZipFile.OpenRead(bundle);
            foreach (var e in z.Entries)
            {
                if (!e.FullName.StartsWith(kind + "/", StringComparison.OrdinalIgnoreCase) || e.Length == 0 || e.Length > 64L * 1024 * 1024) continue;
                if (!exts.Any(x => e.FullName.EndsWith(x, StringComparison.OrdinalIgnoreCase))) continue;
                using var s = e.Open();
                using var ms = new MemoryStream();
                s.CopyTo(ms);
                outp.Add((Path.GetFileNameWithoutExtension(e.Name), Path.GetExtension(e.Name).ToLowerInvariant(), ms.ToArray(), bundle));
            }
        }
        catch { }
        return outp;
    }

    private static uint U32(byte[] d, int p)
    {
        if (p + 4 > d.Length) throw new FormatException("the brush file ends early");
        return (uint)(d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]);
    }

    public static BrushDef ReadGbr(byte[] d, int at, out int end, string pack, string? name = null)
    {
        uint hs = U32(d, at), ver = U32(d, at + 4), w = U32(d, at + 8), h = U32(d, at + 12), bpp = U32(d, at + 16);
        if (ver < 1 || ver > 3 || w == 0 || h == 0 || w > 8192 || h > 8192 || (bpp != 1 && bpp != 4)) throw new FormatException("not a GIMP brush");
        int fixedLen = ver == 1 ? 20 : 28;
        if (hs < fixedLen || hs > 4096) throw new FormatException("not a GIMP brush");
        float spacing = 0.25f;
        if (ver >= 2)
        {
            if (Encoding.ASCII.GetString(d, at + 20, 4) != "GIMP") throw new FormatException("not a GIMP brush");
            spacing = Math.Clamp(U32(d, at + 24) / 100f, 0.01f, 10f);
        }
        int nameLen = (int)hs - fixedLen;
        string nm = nameLen > 0 ? Encoding.UTF8.GetString(d, at + fixedLen, nameLen).TrimEnd('\0').Trim() : "";
        int data = at + (int)hs;
        long size = (long)w * h * bpp;
        if (data + size > d.Length) throw new FormatException("the brush file ends early");
        var a = new byte[w * h];
        for (int i = 0; i < w * h; i++) a[i] = bpp == 1 ? d[data + i] : d[data + i * 4 + 3];
        if (bpp == 1 && BorderMean(a, (int)w, (int)h) > 160) for (int i = 0; i < a.Length; i++) a[i] = (byte)(255 - a[i]);
        end = data + (int)size;
        var b = new BrushDef { Name = name ?? (nm.Length > 0 ? nm : "Brush"), Pack = pack, Spacing = spacing };
        (b.W, b.H, b.Alpha) = BrushImport.Shrink((int)w, (int)h, a);
        return b;
    }

    private static double BorderMean(byte[] a, int w, int h)
    {
        long s = 0; int n = 0;
        for (int x = 0; x < w; x++) { s += a[x] + a[(h - 1) * w + x]; n += 2; }
        for (int y = 0; y < h; y++) { s += a[y * w] + a[y * w + w - 1]; n += 2; }
        return n > 0 ? s / (double)n : 0;
    }

    public static List<BrushDef> ReadGih(byte[] d, string pack, string fallbackName)
    {
        int p = 0;
        string Line()
        {
            int s = p;
            while (p < d.Length && d[p] != (byte)'\n') p++;
            var t = Encoding.UTF8.GetString(d, s, p - s).Trim('\r', ' ');
            p++;
            return t;
        }
        string name = Line();
        string pars = Line();
        if (name.Length == 0) name = fallbackName;
        var opts = pars.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int n = int.TryParse(opts.FirstOrDefault(), out var nn) ? nn : 0;
        string sel = opts.FirstOrDefault(o => o.StartsWith("sel0:"))?[5..] ?? "random";
        string mode = sel switch { "incremental" => "incremental", "angular" => "angular", _ => "random" };
        if (n <= 0 || n > 512) throw new FormatException("not a GIMP image hose");
        var outp = new List<BrushDef>();
        for (int k = 0; k < n && p < d.Length; k++)
        {
            var b = ReadGbr(d, p, out p, pack, n == 1 ? name : name + " " + (k + 1));
            b.Hose = name; b.HoseMode = mode;
            outp.Add(b);
        }
        if (outp.Count == 1) { outp[0].Hose = ""; outp[0].Name = name; }
        return outp;
    }

    public static List<BrushDef> ReadBrushes(IEnumerable<(string Name, string Ext, byte[] Data, string Source)> files, string pack)
    {
        var outp = new List<BrushDef>();
        foreach (var (name, ext, data, _) in files)
        {
            try
            {
                if (ext == ".gbr") outp.Add(ReadGbr(data, 0, out _, pack, name.Replace('_', ' ')));
                else if (ext == ".gih") outp.AddRange(ReadGih(data, pack, name.Replace('_', ' ')));
                else if (ext == ".png")
                {
                    var b = BrushImport.ReadImage(data, name.Replace('_', ' '))[0];
                    b.Pack = pack;
                    outp.Add(b);
                }
            }
            catch { }
        }
        return outp;
    }

    public static (string Name, float[] Stops, float[] Alpha) ReadGgr(string text, string fallbackName)
    {
        var lines = text.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lines.Count < 3 || !lines[0].StartsWith("GIMP Gradient")) throw new FormatException("not a GIMP gradient");
        int i = 1;
        string name = fallbackName;
        if (lines[i].StartsWith("Name:")) { name = lines[i][5..].Trim(); i++; }
        if (!int.TryParse(lines[i], out int n) || n <= 0 || n > 4096) throw new FormatException("not a GIMP gradient");
        i++;
        var segs = new List<float[]>();
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        for (int k = 0; k < n && i < lines.Count; k++, i++)
        {
            var f = lines[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (f.Length < 13) throw new FormatException("a gradient segment is short");
            var v = new float[15];
            for (int j = 0; j < Math.Min(15, f.Length); j++) v[j] = float.Parse(f[j], inv);
            if (f.Length >= 15)
            {
                ApplyKind((int)v[13], v, 3);
                ApplyKind((int)v[14], v, 7);
            }
            segs.Add(v);
        }
        if (segs.Count == 0) throw new FormatException("the gradient is empty");
        const int N = 48;
        var stops = new List<float>();
        var alpha = new List<float>();
        for (int s = 0; s <= N; s++)
        {
            float x = s / (float)N;
            var (r, g, b, a) = EvalGgr(segs, x);
            stops.Add(x); stops.Add(r); stops.Add(g); stops.Add(b);
            alpha.Add(x); alpha.Add(a);
        }
        bool opaque = true;
        for (int k = 1; k < alpha.Count; k += 2) if (alpha[k] < 0.999f) { opaque = false; break; }
        return (name, stops.ToArray(), opaque ? Array.Empty<float>() : alpha.ToArray());
    }

    private static void ApplyKind(int kind, float[] v, int at)
    {
        if (kind == 1 || kind == 2) { v[at] = v[at + 1] = v[at + 2] = 0f; if (kind == 2) v[at + 3] = 0f; }
        else if (kind == 3 || kind == 4) { v[at] = v[at + 1] = v[at + 2] = 1f; if (kind == 4) v[at + 3] = 0f; }
    }

    private static (float, float, float, float) EvalGgr(List<float[]> segs, float x)
    {
        var s = segs.FirstOrDefault(q => x >= q[0] - 1e-6f && x <= q[2] + 1e-6f) ?? (x < segs[0][0] ? segs[0] : segs[^1]);
        float l = s[0], m = s[1], r = s[2];
        float len = Math.Max(r - l, 1e-6f);
        float pos = Math.Clamp((x - l) / len, 0f, 1f);
        float mid = Math.Clamp((m - l) / len, 1e-4f, 1f - 1e-4f);
        float lin = pos <= mid ? 0.5f * pos / mid : 0.5f + 0.5f * (pos - mid) / (1f - mid);
        float t = (int)s[11] switch
        {
            1 => MathF.Pow(pos, MathF.Log(0.5f) / MathF.Log(mid)),
            2 => (MathF.Sin(-MathF.PI / 2f + MathF.PI * lin) + 1f) / 2f,
            3 => MathF.Sqrt(1f - (lin - 1f) * (lin - 1f)),
            4 => 1f - MathF.Sqrt(1f - lin * lin),
            5 => pos < mid ? 0f : 1f,
            _ => lin,
        };
        float Mix(int k) => s[3 + k] + (s[7 + k] - s[3 + k]) * t;
        return (Mix(0), Mix(1), Mix(2), Mix(3));
    }

    public static (string Name, int W, int H, byte[] Rgba) ReadGimpPat(byte[] d, string fallbackName)
    {
        uint hs = U32(d, 0), ver = U32(d, 4), w = U32(d, 8), h = U32(d, 12), bpp = U32(d, 16);
        if (d.Length < 24 || Encoding.ASCII.GetString(d, 20, 4) != "GPAT") throw new FormatException("not a GIMP pattern");
        if (ver != 1 || w == 0 || h == 0 || w > 8192 || h > 8192 || bpp < 1 || bpp > 4 || hs < 24 || hs > 4096) throw new FormatException("not a GIMP pattern");
        string name = Encoding.UTF8.GetString(d, 24, (int)hs - 24).TrimEnd('\0').Trim();
        int p = (int)hs;
        if (p + (long)w * h * bpp > d.Length) throw new FormatException("the pattern ends early");
        var rgba = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++)
        {
            int s = p + i * (int)bpp, o = i * 4;
            switch (bpp)
            {
                case 1: rgba[o] = rgba[o + 1] = rgba[o + 2] = d[s]; rgba[o + 3] = 255; break;
                case 2: rgba[o] = rgba[o + 1] = rgba[o + 2] = d[s]; rgba[o + 3] = d[s + 1]; break;
                case 3: rgba[o] = d[s]; rgba[o + 1] = d[s + 1]; rgba[o + 2] = d[s + 2]; rgba[o + 3] = 255; break;
                default: rgba[o] = d[s]; rgba[o + 1] = d[s + 1]; rgba[o + 2] = d[s + 2]; rgba[o + 3] = d[s + 3]; break;
            }
        }
        return (name.Length > 0 ? name : fallbackName, (int)w, (int)h, rgba);
    }

    public static (string Name, List<(string Name, float R, float G, float B)> Colours) ReadGpl(string text, string fallbackName)
    {
        var lines = text.Replace("\r", "").Split('\n');
        if (lines.Length == 0 || !lines[0].Trim().StartsWith("GIMP Palette")) throw new FormatException("not a GIMP palette");
        string name = fallbackName;
        var outp = new List<(string, float, float, float)>();
        foreach (var raw in lines.Skip(1))
        {
            var l = raw.Trim();
            if (l.StartsWith("Name:")) { name = l[5..].Trim(); continue; }
            if (l.Length == 0 || l.StartsWith("#") || l.StartsWith("Columns:")) continue;
            var f = l.Split(new[] { ' ', '\t' }, 4, StringSplitOptions.RemoveEmptyEntries);
            if (f.Length < 3 || !int.TryParse(f[0], out var r) || !int.TryParse(f[1], out var g) || !int.TryParse(f[2], out var b)) continue;
            outp.Add((f.Length > 3 ? f[3].Trim() : "", Math.Clamp(r, 0, 255) / 255f, Math.Clamp(g, 0, 255) / 255f, Math.Clamp(b, 0, 255) / 255f));
            if (outp.Count >= 4096) break;
        }
        return (name, outp);
    }

    public static (string Name, List<(string Name, float R, float G, float B)> Colours) ReadKpl(byte[] zip, string fallbackName)
    {
        using var z = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        var e = z.GetEntry("colorset.xml") ?? throw new FormatException("not a Krita palette");
        using var s = e.Open();
        var doc = XDocument.Load(s);
        string name = doc.Root?.Attribute("name")?.Value ?? fallbackName;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var outp = new List<(string, float, float, float)>();
        foreach (var entry in doc.Descendants().Where(x => x.Name.LocalName == "ColorSetEntry"))
        {
            var rgb = entry.Elements().FirstOrDefault(x => x.Name.LocalName == "RGB");
            if (rgb == null) continue;
            float F(string a) => float.TryParse(rgb.Attribute(a)?.Value, System.Globalization.NumberStyles.Float, inv, out var v) ? Math.Clamp(v, 0f, 1f) : 0f;
            outp.Add((entry.Attribute("name")?.Value ?? "", F("r"), F("g"), F("b")));
            if (outp.Count >= 4096) break;
        }
        return (name.Length > 0 ? name : fallbackName, outp);
    }

    public static List<(string Name, List<(string Name, float R, float G, float B)> Colours)> Palettes()
    {
        var outp = new List<(string, List<(string, float, float, float)>)>();
        foreach (var (name, ext, data, _) in Find("palettes", ".gpl", ".kpl"))
        {
            try
            {
                var p = ext == ".kpl" ? ReadKpl(data, name) : ReadGpl(Encoding.UTF8.GetString(data), name);
                if (p.Colours.Count > 0) outp.Add(p);
            }
            catch { }
        }
        return outp.GroupBy(p => p.Item1).Select(g => g.First()).ToList();
    }

    public static List<(string Name, float[] Stops, float[] Alpha)> Gradients()
    {
        var outp = new List<(string, float[], float[])>();
        foreach (var (name, _, data, _) in Find("gradients", ".ggr"))
        {
            try { outp.Add(ReadGgr(Encoding.UTF8.GetString(data), name.Replace('_', ' '))); }
            catch { }
        }
        return outp.GroupBy(g => g.Item1).Select(g => g.First()).ToList();
    }
}
