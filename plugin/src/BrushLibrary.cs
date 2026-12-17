using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace GPoseStudio;

internal static class BrushLibrary
{
    public const string FolderName = "brushes";
    public const string RoundKey = "Round";
    public const string SoftKey = "Round (soft)";

    public sealed class Entry
    {
        public string Key { get; set; } = "";
        public string Name { get; set; } = "";
        public string Pack { get; set; } = "";
        public string File { get; set; } = "";
        public string Thumb { get; set; } = "";
        public int W { get; set; }
        public int H { get; set; }
        public float Spacing { get; set; } = 0.25f;
        public float SizeJitter { get; set; }
        public float AngleJitter { get; set; }
        public float Scatter { get; set; }
        public int Count { get; set; } = 1;
        public float Angle { get; set; }
        public float Roundness { get; set; } = 1f;
        public bool FlipX { get; set; }
        public bool FlipY { get; set; }
        public bool Follow { get; set; }
        public List<string>? Frames { get; set; }
        public string FrameMode { get; set; } = "random";
        public bool Hidden { get; set; }
    }

    private sealed class IndexFile
    {
        public int Version { get; set; } = 1;
        public List<Entry> Brushes { get; set; } = new();
    }

    public static string? FolderOverride;
    public static string FolderPath
    {
        get
        {
            var d = FolderOverride ?? Path.Combine(Services.PluginInterface.GetPluginConfigDirectory(), FolderName);
            try { Directory.CreateDirectory(d); } catch { }
            return d;
        }
    }

    private static readonly object _lock = new();
    private static List<Entry>? _entries;
    private static Dictionary<string, Entry>? _byKey;
    private static readonly Dictionary<string, PaintRaster.Tip?> _tips = new();

    public static IReadOnlyList<Entry> All
    {
        get
        {
            lock (_lock)
            {
                Load();
                return _entries!;
            }
        }
    }

    public static Entry? Find(string key)
    {
        lock (_lock) { Load(); return _byKey!.GetValueOrDefault(key); }
    }

    public static IEnumerable<string> Packs => All.Select(e => e.Pack).Distinct();

    private static void Load()
    {
        if (_entries != null) return;
        var list = new List<Entry>
        {
            new() { Key = RoundKey, Name = "Round", Pack = "Built in", Spacing = 0.12f, W = 128, H = 128 },
            new() { Key = SoftKey, Name = "Round (soft)", Pack = "Built in", Spacing = 0.1f, W = 128, H = 128 },
        };
        try
        {
            var p = Path.Combine(FolderPath, "index.json");
            if (File.Exists(p) && JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(p)) is { } idx)
                list.AddRange(idx.Brushes.Where(b => b.Key.Length > 0 && b.Key != RoundKey && b.Key != SoftKey));
        }
        catch {  }
        _entries = list;
        _byKey = new Dictionary<string, Entry>();
        foreach (var e in list) _byKey.TryAdd(e.Key, e);
    }

    public static PaintRaster.Tip? Tip(string key)
    {
        lock (_lock)
        {
            if (_tips.TryGetValue(key, out var t)) return t;
            Load();
            PaintRaster.Tip? made = null;
            if (key == RoundKey) { var (w, h, a) = BrushImport.Round(128, 0.85f); made = new PaintRaster.Tip(w, h, a, 1f); }
            else if (key == SoftKey) { var (w, h, a) = BrushImport.Round(128, 0f); made = new PaintRaster.Tip(w, h, a, 1f); }
            else if (_byKey!.TryGetValue(key, out var e))
            {
                try
                {
                    var (w, h, rgba) = PngReader.Decode(File.ReadAllBytes(Path.Combine(FolderPath, e.File)));
                    var a = new byte[w * h];
                    for (int i = 0; i < a.Length; i++) a[i] = rgba[i * 4 + 3];
                    made = new PaintRaster.Tip(w, h, a, e.Roundness);
                }
                catch { made = null; }
            }
            _tips[key] = made;
            return made;
        }
    }

    private static void WriteThumb(BrushDef d, string path)
    {
        const int T = 96;
        float s = Math.Min(1f, (float)T / Math.Max(d.W, d.H));
        int w = Math.Max(1, (int)(d.W * s)), h = Math.Max(1, (int)(d.H * s));
        var rgba = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int sx0 = x * d.W / w, sx1 = Math.Max(sx0 + 1, (x + 1) * d.W / w), sy0 = y * d.H / h, sy1 = Math.Max(sy0 + 1, (y + 1) * d.H / h);
                int sum = 0, cnt = 0;
                for (int yy = sy0; yy < sy1; yy++) for (int xx = sx0; xx < sx1; xx++) { sum += d.Alpha[yy * d.W + xx]; cnt++; }
                int o = (y * w + x) * 4;
                rgba[o] = rgba[o + 1] = rgba[o + 2] = 255; rgba[o + 3] = (byte)(sum / cnt);
            }
        File.WriteAllBytes(path, Png.Encode(w, h, rgba));
    }

    public static string ThumbFile(string key)
    {
        var e = Find(key);
        if (e == null || e.File.Length == 0) return "";
        if (e.Thumb.Length > 0) { var t = Path.Combine(FolderPath, e.Thumb); if (File.Exists(t)) return t; }
        return Path.Combine(FolderPath, e.File);
    }

    public static string TipFile(string key)
    {
        var e = Find(key);
        return e == null || e.File.Length == 0 ? "" : Path.Combine(FolderPath, e.File);
    }

    public static (bool Ok, string Message, int Count) Import(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                var files = Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories)
                    .Where(f => f.EndsWith(".gbr", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".gih", StringComparison.OrdinalIgnoreCase))
                    .Take(2000)
                    .Select(f => (Path.GetFileNameWithoutExtension(f), Path.GetExtension(f).ToLowerInvariant(), File.ReadAllBytes(f), f));
                var fromDir = KritaResources.ReadBrushes(files, DirPackName(path));
                if (fromDir.Count == 0) return (false, "No brushes the plugin can use were found in that folder.", 0);
                return Store(fromDir);
            }
            if (!File.Exists(path)) return (false, "That file is not there any more.", 0);
            var info = new FileInfo(path);
            if (info.Length > 600L * 1024 * 1024) return (false, "That file is far too big for a brush set.", 0);
            var bytes = File.ReadAllBytes(path);
            string pack = Path.GetFileNameWithoutExtension(path).Trim();
            var defs = path.EndsWith(".brushset", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".brush", StringComparison.OrdinalIgnoreCase)
                ? BrushImport.ReadBrushset(bytes, pack)
                : path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? BrushImport.ReadImage(bytes, pack)
                : path.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase)
                    ? KritaResources.ReadBrushes(KritaResources.FromBundle(path, "brushes", ".gbr", ".gih", ".png"), pack.Replace('_', ' '))
                : path.EndsWith(".gbr", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".gih", StringComparison.OrdinalIgnoreCase)
                    ? KritaResources.ReadBrushes(new[] { (pack, Path.GetExtension(path).ToLowerInvariant(), bytes, path) }, pack)
                : BrushImport.ReadAbr(bytes, pack);
            if (defs.Count == 0) return (false, "No brushes the plugin can use were found in that file.", 0);
            return Store(defs);
        }
        catch (FormatException ex) { return (false, "Could not read it: " + ex.Message, 0); }
        catch (InvalidDataException) { return (false, "That is not a brush file the plugin can read.", 0); }
        catch (Exception ex) { return (false, "Import failed: " + ex.Message, 0); }
    }

    internal static (bool Ok, string Message, int Count) Store(List<BrushDef> defs)
    {
        if (defs.Count == 1 && defs[0].Pack == "My pictures") return StorePicture(defs[0]);
        string pack = defs[0].Pack;
        string slug = Slug(pack);
        var dir = Path.Combine(FolderPath, slug);
        lock (_lock)
        {
            Load();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var kept = _entries!.Where(e => e.Pack != pack && e.Pack != "Built in").ToList();
            var taken = new HashSet<string>(kept.Select(e => e.Key));
            var hoseHead = new Dictionary<string, Entry>();
            int n = 0;
            foreach (var d in defs)
            {
                n++;
                string file = Path.Combine(slug, n + ".png");
                var rgba = new byte[d.W * d.H * 4];
                for (int i = 0; i < d.W * d.H; i++) { rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = 255; rgba[i * 4 + 3] = d.Alpha[i]; }
                File.WriteAllBytes(Path.Combine(FolderPath, file), Png.Encode(d.W, d.H, rgba));
                string thumb = Path.Combine(slug, n + "_t.png");
                WriteThumb(d, Path.Combine(FolderPath, thumb));
                string key = pack + "/" + d.Name;
                for (int k = 2; !taken.Add(key); k++) key = pack + "/" + d.Name + " #" + k;
                var entry = new Entry
                {
                    Key = key, Name = d.Name, Pack = pack, File = file, Thumb = thumb, W = d.W, H = d.H,
                    Spacing = d.Spacing, SizeJitter = d.SizeJitter, AngleJitter = d.AngleJitter, Scatter = d.Scatter,
                    Count = d.Count, Angle = d.Angle, Roundness = d.Roundness, FlipX = d.FlipX, FlipY = d.FlipY, Follow = d.Follow,
                };
                if (d.Hose.Length > 0)
                {
                    if (hoseHead.TryGetValue(d.Hose, out var head)) { entry.Hidden = true; head.Frames!.Add(key); }
                    else { entry.Name = d.Hose; entry.Frames = new List<string> { key }; entry.FrameMode = d.HoseMode; hoseHead[d.Hose] = entry; }
                }
                kept.Add(entry);
            }
            var json = JsonSerializer.Serialize(new IndexFile { Brushes = kept }, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(FolderPath, "index.json"), json);
            _entries = null; _byKey = null; _tips.Clear();
        }
        int shown = defs.Count(d => d.Hose.Length == 0) + defs.Where(d => d.Hose.Length > 0).Select(d => d.Hose).Distinct().Count();
        return (true, $"Imported {shown} brushes from {pack}.", shown);
    }

    private static (bool Ok, string Message, int Count) StorePicture(BrushDef d)
    {
        const string pack = "My pictures";
        string slug = Slug(pack);
        lock (_lock)
        {
            Load();
            Directory.CreateDirectory(Path.Combine(FolderPath, slug));
            var kept = _entries!.Where(e => e.Pack != "Built in").ToList();
            var taken = new HashSet<string>(kept.Select(e => e.Key));
            string key = pack + "/" + d.Name;
            for (int k = 2; !taken.Add(key); k++) key = pack + "/" + d.Name + " #" + k;
            string file = Path.Combine(slug, Guid.NewGuid().ToString("N")[..12] + ".png");
            var rgba = new byte[d.W * d.H * 4];
            for (int i = 0; i < d.W * d.H; i++) { rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = 255; rgba[i * 4 + 3] = d.Alpha[i]; }
            File.WriteAllBytes(Path.Combine(FolderPath, file), Png.Encode(d.W, d.H, rgba));
            string thumb = file[..^4] + "_t.png";
            WriteThumb(d, Path.Combine(FolderPath, thumb));
            kept.Add(new Entry { Key = key, Name = d.Name, Pack = pack, File = file, Thumb = thumb, W = d.W, H = d.H, Spacing = d.Spacing });
            File.WriteAllText(Path.Combine(FolderPath, "index.json"),
                JsonSerializer.Serialize(new IndexFile { Brushes = kept }, new JsonSerializerOptions { WriteIndented = true }));
            _entries = null; _byKey = null; _tips.Clear();
        }
        return (true, $"Added {d.Name} as a brush.", 1);
    }

    public static void RemovePack(string pack)
    {
        lock (_lock)
        {
            Load();
            var kept = _entries!.Where(e => e.Pack != pack && e.Pack != "Built in").ToList();
            try
            {
                var dir = Path.Combine(FolderPath, Slug(pack));
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                File.WriteAllText(Path.Combine(FolderPath, "index.json"),
                    JsonSerializer.Serialize(new IndexFile { Brushes = kept }, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
            _entries = null; _byKey = null; _tips.Clear();
        }
    }

    private static string Slug(string pack)
    {
        var s = new string(pack.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()).Trim('_');
        return s.Length == 0 ? "pack" : (s.Length > 48 ? s[..48] : s);
    }

    public static List<string> FindCandidates()
    {
        var outp = new List<string>();
        void Scan(string dir, bool deep)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                foreach (var f in Directory.EnumerateFiles(dir, "*.*", deep ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly))
                    if (f.EndsWith(".abr", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".brushset", StringComparison.OrdinalIgnoreCase))
                        outp.Add(f);
            }
            catch { }
        }
        Scan(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), false);
        foreach (var ps in PhotoshopFolders())
        {
            Scan(Path.Combine(ps, "Presets", "Brushes"), true);
            var def = Path.Combine(ps, "Required", "Default Brushes.abr");
            if (File.Exists(def)) outp.Add(def);
        }
        foreach (var b in KritaResources.Bundles())
        {
            try
            {
                using var z = System.IO.Compression.ZipFile.OpenRead(b);
                if (z.Entries.Any(e => e.FullName.StartsWith("brushes/", StringComparison.OrdinalIgnoreCase)
                                       && (e.Name.EndsWith(".gbr", StringComparison.OrdinalIgnoreCase) || e.Name.EndsWith(".gih", StringComparison.OrdinalIgnoreCase))))
                    outp.Add(b);
            }
            catch { }
        }
        foreach (var r in KritaResources.Roots())
        {
            var dir = Path.Combine(r, "brushes");
            try
            {
                if (Directory.Exists(dir) && Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories)
                        .Any(f => f.EndsWith(".gbr", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".gih", StringComparison.OrdinalIgnoreCase)))
                    outp.Add(dir);
            }
            catch { }
        }
        var have = new HashSet<string>(Packs);
        return outp.Distinct().Where(f => !have.Contains(PackName(f))).ToList();
    }

    private static string DirPackName(string dir)
        => dir.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), StringComparison.OrdinalIgnoreCase)
            ? "Krita brushes (mine)" : "Krita brushes";

    public static string PackName(string path) => Directory.Exists(path)
        ? DirPackName(path)
        : path.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileNameWithoutExtension(path).Trim().Replace('_', ' ')
            : Path.GetFileNameWithoutExtension(path).Trim();

    public static IEnumerable<string> PhotoshopFolders()
    {
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        };
        var found = new List<string>();
        foreach (var r in roots)
        {
            try
            {
                var adobe = Path.Combine(r, "Adobe");
                if (!Directory.Exists(adobe)) continue;
                found.AddRange(Directory.EnumerateDirectories(adobe, "Adobe Photoshop*"));
            }
            catch { }
        }
        return found.OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase);
    }

    public static void Reset()
    {
        lock (_lock) { _entries = null; _byKey = null; _tips.Clear(); }
    }
}
