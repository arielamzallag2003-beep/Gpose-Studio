using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace GPoseStudio;

[SupportedOSPlatform("windows")]
internal static class TalkBox
{
    internal interface IGameFiles
    {
        byte[]? File(string path);
        (int W, int H, byte[] Bgra)? Texture(string path);
    }

    internal static IGameFiles? Files;

    public sealed class Style
    {
        public string Id = "", Label = "", Texture = "";
        public int Part;
        public uint TextColor;
        public bool Silhouette;
        public string Hint = "";
    }

    public static readonly Style[] Styles =
    {
        new() { Id = "normal",     Label = "Normal",             Texture = "ui/uld/Talk_Basic", Part = 0, TextColor = 0x000000 },
        new() { Id = "underwater", Label = "Underwater",         Texture = "ui/uld/Talk_Basic", Part = 1, TextColor = 0x000000 },
        new() { Id = "omicron",    Label = "Omicron",            Texture = "ui/uld/Talk_Other", Part = 0, TextColor = 0xFFFFFF },
        new() { Id = "yelling",    Label = "Yelling",            Texture = "ui/uld/Talk_Other", Part = 1, TextColor = 0x000000 },
        new() { Id = "book",       Label = "Book / scroll",      Texture = "ui/uld/Talk_Other", Part = 2, TextColor = 0x000000 },
        new() { Id = "godly",      Label = "Mysterious / godly", Texture = "ui/uld/Talk_Other", Part = 3, TextColor = 0x000000 },
        new() { Id = "ghoul",      Label = "Spooky ghoul",       Texture = "ui/uld/Talk_Other", Part = 4, TextColor = 0x000000 },
        new() { Id = "story",      Label = "Important story",    Texture = "ui/uld/Talk_Other", Part = 5, TextColor = 0xFFFFFF },
        new() { Id = "masked",     Label = "Masked man",         Texture = "ui/uld/Talk_Other", Part = 3, TextColor = 0xA12F51, Silhouette = true },
        new() { Id = "shimmer",    Label = "Shimmer",            Texture = "ui/uld/Talk_Basic", Part = 2, TextColor = 0xFFFFFF,
                Hint = "A game style the pack has no Material UI version of: it is drawn from the game in both skins." },
    };

    public static Style StyleFor(string? id)
    {
        foreach (var s in Styles) if (s.Id == id) return s;
        return Styles[0];
    }

    public const float BoxW = 680f, BoxH = 180f;
    private const float AnchorX = BoxW * 0.5f, AnchorY = BoxH * 0.5f;
    private const float FontSize = 18f;
    private const float NameX = 60f, NameY = 2f, NameH = 36f;
    private const float BodyX = 62f, BodyY = 42f, BodyW = 556f, LineSpacing = 28f;
    public const int GameLines = 3;
    private const float ShadowX = 22.5f, ShadowW = 360f, ShadowH = 45f;
    private const float NextX = 616f, NextY = 107f, AutoX = 614f, AutoY = 104f, IconW = 16f, IconH = 24f;
    private const float NameEdge = 1.15f;
    private const float ItalicShear = 0.21f;
    private const float BoldSpread = 0.55f;

    private const float HrPerUnit = 1.6f;
    private const int BandW = 1088, BandH = 288;

    public static readonly string[] Icons = { "None", "Next (the gem)", "Auto-advance" };

    public static TextRender.Raster Rasterise(TextMarker t, float boxPx)
    {
        try { return Render(t, boxPx); }
        catch (Exception ex)
        {
            Log($"could not draw the dialogue box: {ex.Message}");
            return default;
        }
    }

    private static TextRender.Raster Render(TextMarker t, float boxPx)
    {
        if (_packStale) { _packStale = false; DropPackImages(); }
        float u = Math.Clamp(boxPx, 8f, 8000f) / BoxH;
        var style = StyleFor(t.Box);
        var font = Font(FontSize * u);

        Bitmap? art = null; RectangleF artSrc = default, artDst = default;
        if (t.BoxSkin == 1 && TextboxPack.TryGet(style.Id, out var packed))
        {
            art = Cached("pack:" + packed.File, () => LoadPng(packed.File));
            if (art != null) { artSrc = new RectangleF(0, 0, art.Width, art.Height); artDst = packed.Rect; }
        }
        if (art == null)
        {
            art = GameTexture(style.Texture + "_hr1");
            if (art != null)
            {
                artSrc = new RectangleF(0, style.Part * BandH, BandW, BandH);
                artDst = new RectangleF(0, 0, BoxW, BoxH);
            }
        }

        string name = (t.Speaker ?? "").Trim();
        var bodyLines = font == null ? new List<List<Run>>() : Wrap(Runs(t.Text ?? ""), font, FontSize, BodyW);
        float nameW = font == null || name.Length == 0 ? 0f : Measure(Runs(name), font, FontSize);

        var bounds = new RectangleF(0, 0, BoxW, BoxH);
        if (art != null) bounds = RectangleF.Union(bounds, artDst);
        float shadowW = Math.Max(ShadowW, NameX - ShadowX + nameW + 70f);
        if (name.Length > 0) bounds = RectangleF.Union(bounds, new RectangleF(ShadowX, 0, shadowW, ShadowH));
        if (bodyLines.Count > 0)
            bounds = RectangleF.Union(bounds, new RectangleF(BodyX, BodyY, BodyW, bodyLines.Count * LineSpacing + 8f));
        bounds.Inflate(2f, 2f);

        int cw = (int)Math.Ceiling(bounds.Width * u), ch = (int)Math.Ceiling(bounds.Height * u);
        if (cw <= 0 || ch <= 0) return default;
        if ((long)cw * ch > MaxCanvasPixels)
        {
            Log($"the dialogue box would be {cw}x{ch} pixels, too big to draw; make it smaller or export at a lower size");
            return default;
        }
        PointF P(float x, float y) => new((x - bounds.X) * u, (y - bounds.Y) * u);
        RectangleF R(float x, float y, float w, float h) => new((x - bounds.X) * u, (y - bounds.Y) * u, w * u, h * u);

        using var canvas = new Bitmap(cw, ch, PixelFormat.Format32bppPArgb);
        using (var g = Quality(Graphics.FromImage(canvas)))
        {
            g.Clear(Color.Transparent);
            if (art != null)
            {
                float k = style.Silhouette ? 0f : 1f;
                Draw(g, art, R(artDst.X, artDst.Y, artDst.Width, artDst.Height), artSrc, k, k, k, 1f);
            }

            if (name.Length > 0)
            {
                var shadow = GameTexture("ui/uld/Talk_hr1");
                if (shadow != null) DrawShadow(g, shadow, R(ShadowX, 0, shadowW, ShadowH), u);
            }

            if (font != null && name.Length > 0)
            {
                float top = NameY + (NameH - font.LineHeight * FontSize / font.Size) * 0.5f;
                using var mask = TextMask(cw, ch, new List<List<Run>> { Runs(name) }, font, P(NameX, top), u, 0f);
                using var edge = Dilate(mask, NameEdge * u, Color.Black);
                g.DrawImageUnscaled(edge, 0, 0);
                DrawTinted(g, mask, 0xFFFFFF);
            }

            if (font != null && bodyLines.Count > 0)
            {
                using var mask = TextMask(cw, ch, bodyLines, font, P(BodyX, BodyY), u, LineSpacing * u);
                DrawTinted(g, mask, style.TextColor);
            }

            if (t.BoxIcon is 1 or 2)
            {
                var icons = GameTexture("ui/uld/Talk_hr1");
                if (icons != null)
                {
                    bool next = t.BoxIcon == 1;
                    var src = new RectangleF(next ? 576 : 612, 0, 32, 48);
                    Draw(g, icons, next ? R(NextX, NextY, IconW, IconH) : R(AutoX, AutoY, IconW, IconH), src, 1f, 1f, 1f, 1f);
                }
            }
        }

        var rgba = ToStraight(canvas, Math.Clamp(t.A, 0f, 1f));
        int offX = -(int)Math.Round((AnchorX - bounds.X) * u), offY = -(int)Math.Round((AnchorY - bounds.Y) * u);
        return new TextRender.Raster(cw, ch, rgba, offX, offY);
    }

    public static int LineCount(string? text)
    {
        try
        {
            var f = Font(FontSize);
            return f == null ? 0 : Wrap(Runs(text ?? ""), f, FontSize, BodyW).Count;
        }
        catch { return 0; }
    }

    private readonly struct Run
    {
        public readonly string Text; public readonly bool Bold, Italic;
        public Run(string s, bool b, bool i) { Text = s; Bold = b; Italic = i; }
    }

    private static List<Run> Runs(string s)
    {
        var outp = new List<Run>();
        bool b = false, it = false;
        var cur = new System.Text.StringBuilder();
        void Flush() { if (cur.Length > 0) { outp.Add(new Run(cur.ToString(), b, it)); cur.Clear(); } }
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '*')
            {
                Flush();
                if (i + 1 < s.Length && s[i + 1] == '*') { b = !b; i++; }
                else it = !it;
                continue;
            }
            if (s[i] == '\r') continue;
            cur.Append(s[i]);
        }
        Flush();
        return outp;
    }

    private static List<List<Run>> Wrap(List<Run> runs, FdtFont f, float em, float width)
    {
        var lines = new List<List<Run>>();
        var line = new List<Run>();
        float lineW = 0f;
        var word = new List<Run>();
        void PutWord(bool forceBreakAfter)
        {
            if (word.Count > 0)
            {
                float ww = Measure(word, f, em);
                bool lead = line.Count > 0;
                float sp = lead ? Measure(new List<Run> { new(" ", word[0].Bold, word[0].Italic) }, f, em) : 0f;
                if (lead && lineW + sp + ww > width)
                {
                    lines.Add(line); line = new List<Run>(); lineW = 0f; lead = false; sp = 0f;
                }
                if (lead) line.Add(new Run(" ", word[0].Bold, word[0].Italic));
                line.AddRange(word);
                lineW += sp + ww;
                word = new List<Run>();
            }
            if (forceBreakAfter) { lines.Add(line); line = new List<Run>(); lineW = 0f; }
        }
        foreach (var r in runs)
        {
            int start = 0;
            for (int i = 0; i <= r.Text.Length; i++)
            {
                bool end = i == r.Text.Length;
                char c = end ? '\0' : r.Text[i];
                if (end || c == ' ' || c == '\n')
                {
                    if (i > start) word.Add(new Run(r.Text.Substring(start, i - start), r.Bold, r.Italic));
                    if (!end) PutWord(c == '\n');
                    start = i + 1;
                }
            }
        }
        PutWord(false);
        if (line.Count > 0) lines.Add(line);
        while (lines.Count > 0 && lines[^1].Count == 0) lines.RemoveAt(lines.Count - 1);
        return lines;
    }

    private static float Measure(List<Run> runs, FdtFont f, float em)
    {
        float k = em / f.Size, w = 0f;
        int prev = 0;
        foreach (var r in runs)
            foreach (var cp in CodePoints(r.Text))
            {
                if (!f.TryGet(cp, out var gl) && !f.TryGet('?', out gl)) continue;
                w += (f.Kerning(prev, cp) + gl.Advance) * k + (r.Bold ? BoldSpread : 0f);
                prev = cp;
            }
        return w;
    }

    private static IEnumerable<int> CodePoints(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length) { yield return char.ConvertToUtf32(s[i], s[i + 1]); i++; }
            else yield return s[i];
        }
    }

    private static Bitmap TextMask(int w, int h, List<List<Run>> lines, FdtFont f, PointF origin, float u, float lineStepPx)
    {
        var mask = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using var g = Quality(Graphics.FromImage(mask));
        g.Clear(Color.Transparent);
        float k = FontSize * u / f.Size;
        for (int li = 0; li < lines.Count; li++)
        {
            float x = origin.X, top = origin.Y + li * lineStepPx;
            int prev = 0;
            foreach (var r in lines[li])
                foreach (var cp in CodePoints(r.Text))
                {
                    if (!f.TryGet(cp, out var gl) && !f.TryGet('?', out gl)) continue;
                    x += f.Kerning(prev, cp) * k;
                    prev = cp;
                    if (gl.W > 0 && gl.H > 0 && cp != ' ')
                    {
                        var cell = Glyph(f, gl);
                        if (cell != null)
                        {
                            float gy = top + gl.OffY * k, gw = gl.W * k, gh = gl.H * k;
                            float baseline = top + f.Ascent * k;
                            for (int pass = 0; pass < (r.Bold ? 2 : 1); pass++)
                            {
                                float gx = x + pass * BoldSpread * u;
                                float sh = r.Italic ? ItalicShear : 0f;
                                var pts = new[]
                                {
                                    new PointF(gx + (baseline - gy) * sh, gy),
                                    new PointF(gx + gw + (baseline - gy) * sh, gy),
                                    new PointF(gx + (baseline - gy - gh) * sh, gy + gh),
                                };
                                Draw(g, cell, pts, new RectangleF(0, 0, cell.Width, cell.Height), 1f, 1f, 1f, 1f);
                            }
                        }
                    }
                    x += gl.Advance * k + (r.Bold ? BoldSpread * u : 0f);
                }
        }
        return mask;
    }

    private static readonly int[] AxisSizes = { 12, 14, 18, 36 };
    private static readonly Dictionary<int, FdtFont?> _fonts = new();
    private static readonly Dictionary<string, (int W, int H, byte[] Bgra)?> _fontTex = new();

    private static FdtFont? Font(float emPx)
    {
        int want = AxisSizes[^1];
        foreach (var s in AxisSizes) if (s >= emPx - 0.25f) { want = s; break; }
        lock (_fonts)
        {
            if (_fonts.TryGetValue(want, out var f)) return f;
            FdtFont? loaded = null;
            try
            {
                var data = Files?.File($"common/font/AXIS_{want}.fdt");
                if (data != null) loaded = FdtFont.Parse(data);
            }
            catch (Exception ex) { Log($"could not read the game font Axis {want}: {ex.Message}"); }
            _fonts[want] = loaded;
            return loaded;
        }
    }

    private static Bitmap? Glyph(FdtFont f, FdtFont.Glyph gl)
    {
        string key = $"glyph:{f.Size}:{gl.Texture}:{gl.Channel}:{gl.X}:{gl.Y}:{gl.W}:{gl.H}";
        return Cached(key, () =>
        {
            (int W, int H, byte[] Bgra)? tex;
            string path = $"common/font/font{gl.Texture + 1}.tex";
            lock (_fontTex)
            {
                if (!_fontTex.TryGetValue(path, out tex)) { tex = Files?.Texture(path); _fontTex[path] = tex; }
            }
            if (tex is not { } t) return null;
            var bgra = new byte[gl.W * gl.H * 4];
            for (int y = 0; y < gl.H; y++)
                for (int x = 0; x < gl.W; x++)
                {
                    int sx = gl.X + x, sy = gl.Y + y;
                    if (sx >= t.W || sy >= t.H) continue;
                    byte a = t.Bgra[(sy * t.W + sx) * 4 + gl.Channel];
                    int d = (y * gl.W + x) * 4;
                    bgra[d] = bgra[d + 1] = bgra[d + 2] = 255;
                    bgra[d + 3] = a;
                }
            return FromBgra(gl.W, gl.H, bgra);
        });
    }

    private static readonly object _gdi = new();
    private const long MaxCanvasPixels = 40L * 1024 * 1024;
    private static readonly Dictionary<string, Bitmap?> _cache = new();

    private static Bitmap? Cached(string key, Func<Bitmap?> make)
    {
        lock (_cache)
        {
            if (_cache.TryGetValue(key, out var b)) return b;
            Bitmap? made = null;
            try { made = make(); }
            catch (Exception ex) { Log($"could not load {key}: {ex.Message}"); }
            _cache[key] = made;
            return made;
        }
    }

    public static void Reset()
    {
        var gone = new List<Bitmap?>();
        lock (_cache)
        {
            gone.AddRange(_cache.Values);
            _cache.Clear();
        }
        lock (_gdi) foreach (var b in gone) b?.Dispose();
        lock (_fonts) _fonts.Clear();
        lock (_fontTex) _fontTex.Clear();
        Files = null;
    }

    public static void ForgetPack()
    {
        _packStale = true;
        System.Threading.Interlocked.Increment(ref _packGeneration);
    }

    private static volatile bool _packStale;
    private static int _packGeneration;
    public static int PackGeneration => System.Threading.Volatile.Read(ref _packGeneration);

    private static void DropPackImages()
    {
        var gone = new List<Bitmap?>();
        lock (_cache)
        {
            var keys = new List<string>();
            foreach (var k in _cache.Keys) if (k.StartsWith("pack:", StringComparison.Ordinal)) keys.Add(k);
            foreach (var k in keys) { gone.Add(_cache[k]); _cache.Remove(k); }
        }
        lock (_gdi) foreach (var b in gone) b?.Dispose();
    }

    private static Bitmap? GameTexture(string path)
        => Cached("game:" + path, () => Files?.Texture(path + ".tex") is { } t ? FromBgra(t.W, t.H, t.Bgra) : null);

    private static Bitmap? LoadPng(string path)
    {
        if (!System.IO.File.Exists(path)) return null;
        using var fromFile = new Bitmap(path);
        var copy = new Bitmap(fromFile.Width, fromFile.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(copy)) { g.Clear(Color.Transparent); g.DrawImageUnscaled(fromFile, 0, 0); }
        return copy;
    }

    private static Bitmap FromBgra(int w, int h, byte[] bgra)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < h; y++) Marshal.Copy(bgra, y * w * 4, data.Scan0 + y * data.Stride, w * 4);
        }
        finally { bmp.UnlockBits(data); }
        return bmp;
    }

    private static Graphics Quality(Graphics g)
    {
        g.CompositingMode = CompositingMode.SourceOver;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        return g;
    }

    private static void Draw(Graphics g, Bitmap img, RectangleF dst, RectangleF src, float r, float gg, float b, float a)
        => Draw(g, img, new[] { dst.Location, new PointF(dst.Right, dst.Top), new PointF(dst.Left, dst.Bottom) }, src, r, gg, b, a);

    private static void Draw(Graphics g, Bitmap img, PointF[] dst, RectangleF src, float r, float gg, float b, float a)
    {
        using var attrs = new ImageAttributes();
        attrs.SetWrapMode(WrapMode.TileFlipXY);
        if (r != 1f || gg != 1f || b != 1f || a != 1f)
            attrs.SetColorMatrix(new ColorMatrix(new[]
            {
                new[] { r, 0f, 0f, 0f, 0f }, new[] { 0f, gg, 0f, 0f, 0f }, new[] { 0f, 0f, b, 0f, 0f },
                new[] { 0f, 0f, 0f, a, 0f }, new[] { 0f, 0f, 0f, 0f, 1f },
            }));
        lock (_gdi) g.DrawImage(img, dst, src, GraphicsUnit.Pixel, attrs);
    }

    private static void DrawTinted(Graphics g, Bitmap mask, uint rgb)
    {
        float r = ((rgb >> 16) & 255) / 255f, gg = ((rgb >> 8) & 255) / 255f, b = (rgb & 255) / 255f;
        Draw(g, mask, new RectangleF(0, 0, mask.Width, mask.Height), new RectangleF(0, 0, mask.Width, mask.Height), r, gg, b, 1f);
    }

    private static void DrawShadow(Graphics g, Bitmap tex, RectangleF dst, float u)
    {
        const float srcW = 576f, srcH = 72f, capL = 100f, capR = 2f;
        float l = capL / HrPerUnit * u, rr = capR / HrPerUnit * u;
        Draw(g, tex, new RectangleF(dst.X, dst.Y, l, dst.Height), new RectangleF(0, 0, capL, srcH), 1f, 1f, 1f, 1f);
        Draw(g, tex, new RectangleF(dst.X + l, dst.Y, Math.Max(dst.Width - l - rr, 0f), dst.Height),
             new RectangleF(capL, 0, srcW - capL - capR, srcH), 1f, 1f, 1f, 1f);
        Draw(g, tex, new RectangleF(dst.Right - rr, dst.Y, rr, dst.Height), new RectangleF(srcW - capR, 0, capR, srcH), 1f, 1f, 1f, 1f);
    }

    private static Bitmap Dilate(Bitmap mask, float radius, Color c)
    {
        int w = mask.Width, h = mask.Height;
        var a = AlphaOf(mask);
        int rad = (int)Math.Ceiling(radius + 0.5f);
        var outA = new byte[w * h];
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (a[y * w + x] != 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        x0 = Math.Max(0, x0 - rad); y0 = Math.Max(0, y0 - rad);
        x1 = Math.Min(w - 1, x1 + rad); y1 = Math.Min(h - 1, y1 + rad);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float best = 0f;
                for (int dy = -rad; dy <= rad; dy++)
                {
                    int yy = y + dy;
                    if (yy < 0 || yy >= h) continue;
                    for (int dx = -rad; dx <= rad; dx++)
                    {
                        int xx = x + dx;
                        if (xx < 0 || xx >= w) continue;
                        byte v = a[yy * w + xx];
                        if (v == 0) continue;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        float wgt = Math.Clamp(radius + 0.5f - d, 0f, 1f);
                        float s = v * wgt;
                        if (s > best) best = s;
                    }
                }
                outA[y * w + x] = (byte)Math.Clamp((int)(best + 0.5f), 0, 255);
            }
        var bgra = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++)
        {
            bgra[i * 4] = c.B; bgra[i * 4 + 1] = c.G; bgra[i * 4 + 2] = c.R; bgra[i * 4 + 3] = outA[i];
        }
        return FromBgra(w, h, bgra);
    }

    private static byte[] AlphaOf(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var outA = new byte[w * h];
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[w * 4];
            for (int y = 0; y < h; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, w * 4);
                for (int x = 0; x < w; x++) outA[y * w + x] = row[x * 4 + 3];
            }
        }
        finally { bmp.UnlockBits(data); }
        return outA;
    }

    private static byte[] ToStraight(Bitmap bmp, float opacity)
    {
        int w = bmp.Width, h = bmp.Height;
        var rgba = new byte[w * h * 4];
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[w * 4];
            for (int y = 0; y < h; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, w * 4);
                for (int x = 0; x < w; x++)
                {
                    int s = x * 4, d = (y * w + x) * 4;
                    rgba[d] = row[s + 2]; rgba[d + 1] = row[s + 1]; rgba[d + 2] = row[s];
                    rgba[d + 3] = (byte)Math.Clamp((int)(row[s + 3] * opacity + 0.5f), 0, 255);
                }
            }
        }
        finally { bmp.UnlockBits(data); }
        return rgba;
    }

    private static void Log(string m)
    {
        try { Services.Log.Warning(m); } catch {  }
    }
}
