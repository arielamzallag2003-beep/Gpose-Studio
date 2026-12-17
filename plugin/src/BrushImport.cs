using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace GPoseStudio;

internal sealed class BrushDef
{
    public string Name = "";
    public string Pack = "";
    public int W, H;
    public byte[] Alpha = Array.Empty<byte>();
    public float Spacing = 0.25f;
    public float SizeJitter;
    public float AngleJitter;
    public float Scatter;
    public int Count = 1;
    public float Angle;
    public float Roundness = 1f;
    public bool FlipX, FlipY;
    public bool Follow;
    public string Hose = "";
    public string HoseMode = "random";
}

internal static class BrushImport
{
    public const int MaxTip = 640;

    public static List<BrushDef> ReadAbr(byte[] d, string pack)
    {
        if (d.Length < 4) throw new FormatException("not a brush file");
        int ver = d[0] << 8 | d[1], sub = d[2] << 8 | d[3];
        if (ver is 1 or 2) throw new FormatException("brushes from Photoshop 6 or older are not supported; save them again from a newer Photoshop");
        if (ver < 6 || ver > 10) throw new FormatException("not a Photoshop brush file");

        var samples = new Dictionary<string, (int W, int H, byte[] A)>();
        var order = new List<string>();
        Dictionary<string, object>? desc = null;
        int p = 4;
        while (p + 12 <= d.Length)
        {
            if (d[p] != '8' || d[p + 1] != 'B' || d[p + 2] != 'I' || d[p + 3] != 'M') break;
            string key = Encoding.ASCII.GetString(d, p + 4, 4);
            long len = (uint)(d[p + 8] << 24 | d[p + 9] << 16 | d[p + 10] << 8 | d[p + 11]);
            int body = p + 12;
            if (body + len > d.Length) throw new FormatException("the brush file ends early");
            if (key == "samp") ReadSamples(d, body, (int)len, sub, samples, order);
            else if (key == "desc")
            {
                try { desc = ActionDescriptor.Read(d, body + 4, out _); }
                catch (FormatException) { desc = null; }
            }
            p = body + (int)len;
            if ((p & 1) != 0 && p < d.Length && d[p] == 0) p++;
        }

        var outp = new List<BrushDef>();
        if (desc != null && ActionDescriptor.List(desc, "Brsh") is { } presets)
        {
            int k = 0;
            foreach (var pr in presets.OfType<Dictionary<string, object>>())
            {
                k++;
                var tip = ActionDescriptor.Sub(pr, "Brsh");
                if (tip == null) continue;
                var b = new BrushDef { Name = ActionDescriptor.Text(pr, "Nm  "), Pack = pack };
                if (b.Name.Length == 0) b.Name = $"{pack} {k}";
                string cls = ActionDescriptor.Text(tip, "_class");
                if (cls == "sampledBrush")
                {
                    string id = ActionDescriptor.Text(tip, "sampledData");
                    if (!samples.TryGetValue(id, out var s)) continue;
                    (b.W, b.H, b.Alpha) = Shrink(s.W, s.H, s.A);
                }
                else if (cls == "computedBrush")
                {
                    float hard = (float)ActionDescriptor.Num(tip, "Hrdn", 100) / 100f;
                    (b.W, b.H, b.Alpha) = Round(128, hard);
                }
                else continue;
                b.Angle = (float)ActionDescriptor.Num(tip, "Angl", 0);
                b.Roundness = Math.Clamp((float)ActionDescriptor.Num(tip, "Rndn", 100) / 100f, 0.02f, 1f);
                b.Spacing = Math.Clamp((float)ActionDescriptor.Num(tip, "Spcn", 25) / 100f, 0.01f, 10f);
                b.FlipX = ActionDescriptor.Bool(tip, "flipX", false) ^ ActionDescriptor.Bool(pr, "flipX", false);
                b.FlipY = ActionDescriptor.Bool(tip, "flipY", false) ^ ActionDescriptor.Bool(pr, "flipY", false);
                if (ActionDescriptor.Bool(pr, "useTipDynamics", false))
                {
                    b.SizeJitter = Math.Clamp((float)ActionDescriptor.Num(ActionDescriptor.Sub(pr, "szVr"), "jitter", 0) / 100f, 0f, 1f);
                    var ang = ActionDescriptor.Sub(pr, "angleDynamics");
                    b.AngleJitter = Math.Clamp((float)ActionDescriptor.Num(ang, "jitter", 0) / 100f, 0f, 1f);
                    int ctrl = (int)ActionDescriptor.Num(ang, "bVTy", 0);
                    b.Follow = ctrl is 5 or 6;
                }
                if (ActionDescriptor.Bool(pr, "useScatter", false))
                {
                    b.Scatter = Math.Clamp((float)ActionDescriptor.Num(pr, "Spcn", 0) / 100f, 0f, 10f);
                    b.Count = Math.Clamp((int)Math.Round(ActionDescriptor.Num(pr, "Cnt ", 1)), 1, 16);
                }
                outp.Add(b);
            }
        }
        if (outp.Count == 0)
        {
            int n = 0;
            foreach (var id in order)
            {
                var s = samples[id];
                var b = new BrushDef { Name = $"{pack} {++n}", Pack = pack };
                (b.W, b.H, b.Alpha) = Shrink(s.W, s.H, s.A);
                outp.Add(b);
            }
        }
        return outp;
    }

    private static void ReadSamples(byte[] d, int start, int len, int sub, Dictionary<string, (int, int, byte[])> outp, List<string> order)
    {
        int q = start, end = start + len;
        while (q + 4 <= end)
        {
            long size = (uint)(d[q] << 24 | d[q + 1] << 16 | d[q + 2] << 8 | d[q + 3]);
            long next = q + 4 + ((size + 3) / 4) * 4;
            if (size <= 0 || next > end) break;
            int idLen = d[q + 4];
            string id = Encoding.ASCII.GetString(d, q + 5, Math.Min(idLen, end - q - 5));
            int r = q + 4 + (sub == 1 ? 47 : 301);
            if (r + 19 > next) { q = (int)next; continue; }
            int top = I32(d, r), left = I32(d, r + 4), bottom = I32(d, r + 8), right = I32(d, r + 12);
            int depth = d[r + 16] << 8 | d[r + 17];
            int comp = d[r + 18];
            int w = right - left, h = bottom - top;
            q = (int)next;
            if (w <= 0 || h <= 0 || w > 30000 || h > 30000 || (long)w * h > 64L * 1024 * 1024) continue;
            if (depth != 8 && depth != 16) continue;
            int bytes = depth / 8;
            var plane = new byte[(long)w * h];
            int data = r + 19;
            try
            {
                if (comp == 0)
                {
                    for (long i = 0; i < (long)w * h && data + i * bytes < next; i++) plane[i] = d[data + i * bytes];
                }
                else
                {
                    int src = data + h * 2;
                    for (int y = 0; y < h; y++)
                    {
                        int rowLen = d[data + y * 2] << 8 | d[data + y * 2 + 1];
                        int e = Math.Min(src + rowLen, (int)next), x = 0, o = y * w;
                        var row = new byte[w * bytes];
                        while (src < e && x < row.Length)
                        {
                            int c = (sbyte)d[src++];
                            if (c >= 0) { int k = Math.Min(c + 1, row.Length - x); Buffer.BlockCopy(d, src, row, x, Math.Min(k, e - src)); src += c + 1; x += k; }
                            else if (c != -128) { int k = Math.Min(1 - c, row.Length - x); byte v = d[src++]; for (int j = 0; j < k; j++) row[x + j] = v; x += k; }
                        }
                        for (int i = 0; i < w; i++) plane[o + i] = row[i * bytes];
                        src = e;
                    }
                }
            }
            catch (IndexOutOfRangeException) { continue; }
            outp[id] = (w, h, plane);
            order.Add(id);
        }
    }

    private static int I32(byte[] d, int p) => d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3];

    public static List<BrushDef> ReadBrushset(byte[] zipBytes, string pack)
    {
        using var zip = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var entries = new Dictionary<string, ZipArchiveEntry>();
        foreach (var e in zip.Entries) entries.TryAdd(e.FullName.Replace('\\', '/'), e);
        var folders = new List<string>();
        if (entries.TryGetValue("brushset.plist", out var setPlist))
        {
            try
            {
                if (BinaryPlist.Read(ReadEntry(setPlist, 1 << 20)) is Dictionary<string, object?> set)
                {
                    if (set.GetValueOrDefault("name") is string nm && nm.Length > 0) pack = nm;
                    if (set.GetValueOrDefault("brushes") is List<object?> l) folders.AddRange(l.OfType<string>());
                }
            }
            catch (FormatException) { }
        }
        foreach (var k in entries.Keys)
            if (k.EndsWith("/Brush.archive") && k.Count(c => c == '/') == 1)
            {
                var f = k[..k.IndexOf('/')];
                if (!folders.Contains(f)) folders.Add(f);
            }
        if (folders.Count == 0 && entries.ContainsKey("Brush.archive")) folders.Add("");

        var outp = new List<BrushDef>();
        int n = 0;
        foreach (var f in folders)
        {
            string pre = f.Length == 0 ? "" : f + "/";
            if (!entries.TryGetValue(pre + "Brush.archive", out var arch)) continue;
            n++;
            var b = new BrushDef { Pack = pack, Name = $"{pack} {n}" };
            Dictionary<string, object?>? root = null; List<object?>? objs = null;
            try { if (BinaryPlist.Keyed(ReadEntry(arch, 4 << 20)) is { } kv) (root, objs) = kv; }
            catch (FormatException) { }
            float F(string key, float fallback)
            {
                var v = root == null ? null : BinaryPlist.Resolve(root.GetValueOrDefault(key), objs!);
                return v switch { double dv => (float)dv, long lv => lv, bool bv => bv ? 1f : 0f, _ => fallback };
            }
            if (root != null && objs != null && BinaryPlist.Resolve(root.GetValueOrDefault("name"), objs) is string name && name.Length > 0)
                b.Name = name.Length <= 3 && name.All(char.IsDigit) ? $"{pack} {name}" : name;

            bool inverted = F("shapeInverted", 0) > 0.5f;
            if (entries.TryGetValue(pre + "Shape.png", out var shape))
            {
                try
                {
                    var (w, h, rgba) = PngReader.Decode(ReadEntry(shape, 64 << 20));
                    var a = new byte[w * h];
                    for (int i = 0; i < w * h; i++)
                    {
                        int lum = (rgba[i * 4] * 77 + rgba[i * 4 + 1] * 150 + rgba[i * 4 + 2] * 29) >> 8;
                        lum = lum * rgba[i * 4 + 3] / 255;
                        a[i] = (byte)(inverted ? 255 - lum : lum);
                    }
                    (b.W, b.H, b.Alpha) = Shrink(w, h, a);
                }
                catch (FormatException) { continue; }
            }
            else
            {
                string bundled = root != null && objs != null && BinaryPlist.Resolve(root.GetValueOrDefault("bundledShapePath"), objs) is string bs ? bs : "";
                (b.W, b.H, b.Alpha) = Round(128, bundled.Contains("Soft", StringComparison.OrdinalIgnoreCase) ? 0f : 0.9f);
            }
            b.Spacing = Math.Clamp(F("plotSpacing", 0.1f), 0.02f, 4f);
            b.Scatter = Math.Clamp(F("plotJitter", 0f) * 2f, 0f, 10f);
            b.SizeJitter = Math.Clamp(F("dynamicsJitterSize", 0f), 0f, 1f);
            b.AngleJitter = Math.Clamp(F("shapeScatter", 0f), 0f, 1f);
            if (F("shapeRandomise", 0) > 0.5f) b.AngleJitter = Math.Max(b.AngleJitter, 1f);
            b.Follow = F("shapeRotation", 0f) > 0.5f;
            b.Roundness = Math.Clamp(F("shapeRoundness", 1f), 0.02f, 1f);
            b.Angle = F("shapeAngle", 0f) * 360f;
            b.Count = Math.Clamp((int)Math.Round(F("shapeCount", 1f / 16f) * 16f), 1, 16);
            b.FlipX = F("shapeFlipXJitter", 0) > 0.5f; b.FlipY = F("shapeFlipYJitter", 0) > 0.5f;
            outp.Add(b);
        }
        return outp;
    }

    private static byte[] ReadEntry(ZipArchiveEntry e, long cap)
    {
        if (e.Length > cap) throw new FormatException("a file in the set is far too big");
        using var s = e.Open();
        using var ms = new MemoryStream();
        var buf = new byte[81920];
        int n;
        while ((n = s.Read(buf, 0, buf.Length)) > 0)
        {
            if (ms.Length + n > cap) throw new FormatException("a file in the set is far too big");
            ms.Write(buf, 0, n);
        }
        return ms.ToArray();
    }

    public static List<BrushDef> ReadImage(byte[] png, string name)
    {
        var (w, h, rgba) = PngReader.Decode(png);
        bool hasAlpha = false;
        for (int i = 0; i < w * h && !hasAlpha; i++) if (rgba[i * 4 + 3] < 250) hasAlpha = true;
        var a = new byte[w * h];
        for (int i = 0; i < w * h; i++)
            a[i] = hasAlpha ? rgba[i * 4 + 3] : (byte)((rgba[i * 4] * 77 + rgba[i * 4 + 1] * 150 + rgba[i * 4 + 2] * 29) >> 8);
        var b = new BrushDef { Name = name, Pack = "My pictures", Spacing = 0.5f };
        (b.W, b.H, b.Alpha) = Shrink(w, h, a);
        return new List<BrushDef> { b };
    }

    public static (int W, int H, byte[] A) Round(int size, float hard)
    {
        var a = new byte[size * size];
        float c = (size - 1) * 0.5f;
        hard = Math.Clamp(hard, 0f, 0.98f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = MathF.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / (c + 0.5f);
                float t = Math.Clamp((d - hard) / Math.Max(1f - hard, 0.02f), 0f, 1f);
                float v = 1f - t * t * (3f - 2f * t);
                a[y * size + x] = (byte)(Math.Clamp(v, 0f, 1f) * 255f + 0.5f);
            }
        return (size, size, a);
    }

    public static (int W, int H, byte[] A) Shrink(int w, int h, byte[] a)
    {
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (a[y * w + x] > 2) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) return (1, 1, new byte[] { 0 });
        int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
        float s = Math.Min(1f, (float)MaxTip / Math.Max(cw, ch));
        int ow = Math.Max(1, (int)Math.Round(cw * s)), oh = Math.Max(1, (int)Math.Round(ch * s));
        var o = new byte[ow * oh];
        for (int y = 0; y < oh; y++)
        {
            int sy0 = y0 + y * ch / oh, sy1 = Math.Max(sy0 + 1, y0 + (y + 1) * ch / oh);
            for (int x = 0; x < ow; x++)
            {
                int sx0 = x0 + x * cw / ow, sx1 = Math.Max(sx0 + 1, x0 + (x + 1) * cw / ow);
                int sum = 0, cnt = 0;
                for (int yy = sy0; yy < sy1; yy++)
                    for (int xx = sx0; xx < sx1; xx++) { sum += a[yy * w + xx]; cnt++; }
                o[y * ow + x] = (byte)(sum / Math.Max(cnt, 1));
            }
        }
        return (ow, oh, o);
    }
}
