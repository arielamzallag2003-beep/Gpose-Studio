using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace GPoseStudio;

internal static class TextboxPack
{
    public const string FolderName = "textboxes";
    private const string IndexName = "pack.json";
    public const long MaxBytes = 400L * 1024 * 1024;

    private const float UnitsPerPx = 1f / 1.6f;
    private const int NormalInsetX = 11, NormalInsetY = 26;
    private const int DefaultOriginX = 948, DefaultOriginY = 1320;

    public static string FolderPath
    {
        get
        {
            var d = Path.Combine(Services.PluginInterface.GetPluginConfigDirectory(), FolderName);
            try { Directory.CreateDirectory(d); } catch {  }
            return d;
        }
    }

    private sealed class Index
    {
        public int Version { get; set; } = 1;
        public Dictionary<string, float[]> Layers { get; set; } = new();
    }

    private static Index? _index;
    private static bool _loaded;
    private static readonly object _lock = new();

    public static bool Installed
    {
        get { var i = Load(); return i != null && i.Layers.Count > 0; }
    }

    public static bool TryGet(string styleId, out (string File, System.Drawing.RectangleF Rect) art)
    {
        art = default;
        var i = Load();
        if (i == null || !i.Layers.TryGetValue(styleId, out var r) || r is not { Length: 4 }) return false;
        var file = Path.Combine(FolderPath, FileFor(styleId));
        if (!File.Exists(file)) return false;
        art = (file, new System.Drawing.RectangleF(r[0], r[1], r[2], r[3]));
        return true;
    }

    private static string FileFor(string styleId) => "material-" + styleId + ".png";

    private static Index? Load()
    {
        lock (_lock)
        {
            if (_loaded) return _index;
            _loaded = true;
            try
            {
                var p = Path.Combine(FolderPath, IndexName);
                _index = File.Exists(p) ? JsonSerializer.Deserialize<Index>(File.ReadAllText(p)) : null;
            }
            catch { _index = null; }
            return _index;
        }
    }

    public static string? FindDownloaded()
    {
        try
        {
            var dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (!Directory.Exists(dl)) return null;
            string? best = null;
            DateTime when = DateTime.MinValue;
            foreach (var f in Directory.EnumerateFiles(dl))
            {
                var n = Path.GetFileName(f);
                bool zip = n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("textbox", StringComparison.OrdinalIgnoreCase);
                bool psd = n.Equals("Textboxes.psd", StringComparison.OrdinalIgnoreCase);
                if (!zip && !psd) continue;
                var t = File.GetLastWriteTimeUtc(f);
                if (t > when) { when = t; best = f; }
            }
            return best;
        }
        catch { return null; }
    }

    public static (bool Ok, string Message) Import(string path)
    {
        try
        {
            if (!File.Exists(path)) return (false, "That file is not there any more.");
            if (new FileInfo(path).Length > MaxBytes) return (false, "That file is far too big to be the textbox pack.");
            byte[]? psd = null;
            if (path.EndsWith(".psd", StringComparison.OrdinalIgnoreCase)) psd = File.ReadAllBytes(path);
            else
            {
                using var zip = ZipFile.OpenRead(path);
                foreach (var e in zip.Entries)
                {
                    if (!e.FullName.EndsWith(".psd", StringComparison.OrdinalIgnoreCase)) continue;
                    if (e.Length > MaxBytes) return (false, "The .psd in that zip is far too big to be the textbox pack.");
                    using var s = e.Open();
                    using var ms = new MemoryStream((int)e.Length);
                    var buf = new byte[81920];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0)
                    {
                        if (ms.Length + n > MaxBytes) return (false, "The .psd in that zip is far too big to be the textbox pack.");
                        ms.Write(buf, 0, n);
                    }
                    psd = ms.ToArray();
                    break;
                }
                if (psd == null) return (false, "There is no .psd in that zip.");
            }
            return ImportPsd(psd);
        }
        catch (InvalidDataException) { return (false, "That is not a zip file the plugin can read."); }
        catch (FormatException ex) { return (false, "Could not read the .psd: " + ex.Message); }
        catch (Exception ex) { return (false, "Import failed: " + ex.Message); }
    }

    internal static (bool Ok, string Message) ImportPsd(byte[] psd)
    {
        var layers = PsdLayers.Read(psd);

        int ox = DefaultOriginX, oy = DefaultOriginY;
        foreach (var l in layers)
            if (InGroup(l, "Vanilla") && l.Name.StartsWith("Normal Textbox", StringComparison.OrdinalIgnoreCase))
            { ox = l.Left - NormalInsetX; oy = l.Top - NormalInsetY; break; }

        var index = new Index();
        var dir = FolderPath;
        foreach (var style in TalkBoxStyles.All)
        {
            if (string.IsNullOrEmpty(style.PsdLayer)) continue;
            PsdLayers.Layer? hit = null;
            foreach (var l in layers)
                if (InGroup(l, "Material UI") && l.Name.StartsWith(style.PsdLayer, StringComparison.OrdinalIgnoreCase) && l.Width > 0)
                { hit = l; break; }
            if (hit == null) continue;
            File.WriteAllBytes(Path.Combine(dir, FileFor(style.Id)), Png.Encode(hit.Width, hit.Height, hit.Rgba));
            index.Layers[style.Id] = new[]
            {
                (hit.Left - ox) * UnitsPerPx, (hit.Top - oy) * UnitsPerPx,
                hit.Width * UnitsPerPx, hit.Height * UnitsPerPx,
            };
        }
        if (index.Layers.Count == 0)
            return (false, "That .psd has no Material UI textbox layers. Is it the Custom Textboxes pack?");

        File.WriteAllText(Path.Combine(dir, IndexName), JsonSerializer.Serialize(index, new JsonSerializerOptions { WriteIndented = true }));
        lock (_lock) { _index = index; _loaded = true; }
        return (true, $"Imported {index.Layers.Count} Material UI textboxes.");
    }

    private static bool InGroup(PsdLayers.Layer l, string group)
    {
        foreach (var part in l.Group.Split('/'))
            if (part.Equals(group, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}

internal static class TalkBoxStyles
{
    public readonly record struct Entry(string Id, string PsdLayer);

    public static readonly Entry[] All =
    {
        new("normal", "Normal Textbox"), new("underwater", "Underwater Textbox"),
        new("omicron", "Omicron Textbox"), new("yelling", "Shouting Textbox"),
        new("book", "Scroll Textbox"), new("godly", "Godly Textbox"),
        new("ghoul", "Ghoulish Textbox"), new("story", "Dialogue Textbox"),
        new("masked", "Dark Texbox"), new("shimmer", ""),
    };
}
