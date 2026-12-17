using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;

namespace GPoseStudio;

[SupportedOSPlatform("windows")]
internal static class SkyLibrary
{
    public const int MaxSide = 2048;
    public static string? FolderOverride;
    public static string FolderPath
    {
        get
        {
            var d = FolderOverride ?? Path.Combine(Services.PluginInterface.GetPluginConfigDirectory(), "skies");
            try { Directory.CreateDirectory(d); } catch { }
            return d;
        }
    }

    public static List<string> Names()
    {
        try
        {
            return Directory.EnumerateFiles(FolderPath, "*.png").Select(Path.GetFileNameWithoutExtension).OfType<string>()
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch { return new List<string>(); }
    }

    public static string FileFor(string name) => Path.Combine(FolderPath, name + ".png");
    public static string ThumbFor(string name) => Path.Combine(FolderPath, "thumbs", name + ".png");
    public static string PickerImage(string name) => File.Exists(ThumbFor(name)) ? ThumbFor(name) : FileFor(name);

    public static (bool Ok, string Message) Import(string path, string? name = null)
    {
        try
        {
            if (new FileInfo(path).Length > 200L * 1024 * 1024) return (false, "That picture is far too big.");
            name = Safe(name ?? Path.GetFileNameWithoutExtension(path));
            using var src = new Bitmap(path);
            float s = Math.Min(1f, (float)MaxSide / Math.Max(src.Width, src.Height));
            int w = Math.Max(1, (int)Math.Round(src.Width * s)), h = Math.Max(1, (int)Math.Round(src.Height * s));
            using var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, w, h));
            }
            dst.Save(FileFor(name), ImageFormat.Png);
            int tw = 192, th = Math.Max(1, h * tw / w);
            using (var thumb = new Bitmap(tw, th, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(thumb)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(dst, new Rectangle(0, 0, tw, th)); }
                Directory.CreateDirectory(Path.Combine(FolderPath, "thumbs"));
                thumb.Save(ThumbFor(name), ImageFormat.Png);
            }
            return (true, "Added " + name + ".");
        }
        catch (Exception ex) { return (false, Path.GetFileName(path) + ": " + ex.Message); }
    }

    private static string Safe(string n)
    {
        var s = new string(n.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
        return s.Length == 0 ? "sky" : (s.Length > 80 ? s[..80] : s);
    }

    public static List<(string Path, string Name)> PhotoshopSkies()
    {
        var outp = new List<(string, string)>();
        foreach (var ps in BrushLibrary.PhotoshopFolders())
        {
            var dir = Path.Combine(ps, "Required", "Sky_Presets");
            if (!Directory.Exists(dir)) continue;
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var d = File.ReadAllBytes(Path.Combine(dir, "DefaultSkies.sky"));
                var text = Encoding.Unicode.GetString(d, 0, d.Length & ~1);
                string? pending = null;
                foreach (Match m in Regex.Matches(text, @"\$\$\$/Presets/Skies/([A-Za-z0-9_]+)|([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})"))
                {
                    if (m.Groups[1].Success) pending = Pretty(m.Groups[1].Value);
                    else if (pending != null) { names.TryAdd(m.Groups[2].Value, pending); pending = null; }
                }
            }
            catch { }
            int k = 0;
            foreach (var f in Directory.EnumerateFiles(dir, "*.jpg").OrderBy(f => f))
            {
                k++;
                var id = Path.GetFileNameWithoutExtension(f);
                outp.Add((f, names.TryGetValue(id, out var n) ? n : "Photoshop sky " + k));
            }
            break;
        }
        return outp;
    }

    private static string Pretty(string s)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (i > 0 && (char.IsUpper(c) && !char.IsUpper(s[i - 1]) || char.IsDigit(c) != char.IsDigit(s[i - 1]))) sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    public static (int W, int H, byte[] Rgba)? Load(string name)
    {
        try
        {
            var f = FileFor(Safe(name));
            return File.Exists(f) ? PngReader.Decode(File.ReadAllBytes(f)) : null;
        }
        catch { return null; }
    }
}

[SupportedOSPlatform("windows")]
internal static class SkyUpload
{
    private static string _name = "\0";
    private static float _rev, _aspect = 1f;
    private static readonly object _lock = new();

    public static float Rev { get { lock (_lock) return _rev; } }
    public static float Aspect { get { lock (_lock) return _aspect; } }

    public static void Update(PluginConfig cfg)
    {
        lock (_lock)
        {
            string want = cfg.EnSky ? cfg.SkyName ?? "" : "";
            if (want == _name) return;
            _name = want;
            var img = want.Length > 0 ? SkyLibrary.Load(want) : null;
            if (img == null) { GpuRenderer.SetSky(null, 0, 0); _aspect = 1f; }
            else { GpuRenderer.SetSky(img.Value.Rgba, img.Value.W, img.Value.H); _aspect = (float)img.Value.W / Math.Max(img.Value.H, 1); }
            _rev++;
        }
    }

    public static void Reset() { lock (_lock) _name = "\0"; }
}
