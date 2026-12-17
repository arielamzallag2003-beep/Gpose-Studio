using System;

namespace GPoseStudio;

internal static class GradeUpload
{
    public const int Rows = 3;
    private static string _lutName = "\0";
    private static int _lutSize;
    private static float _lutRev, _stripRev;
    private static float _stripKey = float.NaN;
    private static readonly object _lock = new();

    public static int LutSize { get { lock (_lock) return _lutSize; } }
    public static float LutRev { get { lock (_lock) return _lutRev; } }
    public static float StripRev { get { lock (_lock) return _stripRev; } }

    public static void Update(PluginConfig cfg)
    {
        lock (_lock)
        {
            string want = cfg.EnLut ? cfg.LutName ?? "" : "";
            if (want != _lutName)
            {
                _lutName = want;
                var lut = want.Length > 0 ? LutLibrary.Get(want) : null;
                if (lut == null) { GpuRenderer.SetLut(null, 0); _lutSize = 0; }
                else
                {
                    int n = lut.Size;
                    var data = new ushort[n * n * n * 4];
                    for (int i = 0; i < n * n * n; i++)
                    {
                        data[i * 4] = U16(lut.Rgb[i * 3]); data[i * 4 + 1] = U16(lut.Rgb[i * 3 + 1]);
                        data[i * 4 + 2] = U16(lut.Rgb[i * 3 + 2]); data[i * 4 + 3] = 65535;
                    }
                    GpuRenderer.SetLut(data, n);
                    _lutSize = n;
                }
                _lutRev++;
            }

            float key = Hash(cfg.CurveRgb) * 3f + Hash(cfg.CurveR) * 5f + Hash(cfg.CurveG) * 7f + Hash(cfg.CurveB) * 11f + Hash(cfg.GradMapStops) * 13f
                      + Hash(cfg.GradOverStops) * 17f + Hash(cfg.GradOverAlpha) * 19f;
            if (key != _stripKey)
            {
                _stripKey = key;
                var strip = new ushort[256 * Rows * 4];
                var master = GradePresets.CurveTable(cfg.CurveRgb);
                var r = GradePresets.CurveTable(cfg.CurveR);
                var g = GradePresets.CurveTable(cfg.CurveG);
                var b = GradePresets.CurveTable(cfg.CurveB);
                float Look(float[] t, float x) { float f = Math.Clamp(x, 0f, 1f) * 255f; int i = (int)f; float k = f - i; return i >= 255 ? t[255] : t[i] + (t[i + 1] - t[i]) * k; }
                for (int i = 0; i < 256; i++)
                {
                    float m = master[i];
                    strip[i * 4] = U16(Look(r, m)); strip[i * 4 + 1] = U16(Look(g, m)); strip[i * 4 + 2] = U16(Look(b, m)); strip[i * 4 + 3] = 65535;
                }
                if (cfg.GradMapStops.Length >= 8)
                {
                    var gt = GradePresets.GradientTable(cfg.GradMapStops);
                    for (int i = 0; i < 256; i++)
                    {
                        int o = (256 + i) * 4;
                        strip[o] = U16(gt[i * 3]); strip[o + 1] = U16(gt[i * 3 + 1]); strip[o + 2] = U16(gt[i * 3 + 2]); strip[o + 3] = 65535;
                    }
                }
                if (cfg.GradOverStops.Length >= 8)
                {
                    var gt = GradePresets.GradientTable(cfg.GradOverStops);
                    var at = GradePresets.AlphaTable(cfg.GradOverAlpha);
                    for (int i = 0; i < 256; i++)
                    {
                        int o = (512 + i) * 4;
                        strip[o] = U16(gt[i * 3]); strip[o + 1] = U16(gt[i * 3 + 1]); strip[o + 2] = U16(gt[i * 3 + 2]); strip[o + 3] = U16(at[i]);
                    }
                }
                GpuRenderer.SetStrip(strip);
                _stripRev++;
            }
        }
    }

    private static ushort U16(float v) => (ushort)(Math.Clamp(v, 0f, 1f) * 65535f + 0.5f);

    private static float Hash(float[] a)
    {
        uint h = 2166136261;
        foreach (var v in a) { h ^= (uint)BitConverter.SingleToInt32Bits(v); h *= 16777619; }
        return h % 100003;
    }

    public static void Reset()
    {
        lock (_lock) { _lutName = "\0"; _stripKey = float.NaN; }
        LutLibrary.Reset();
    }
}

internal static class PatternUpload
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
            string want = cfg.EnPattern ? cfg.PatternName ?? "" : "";
            if (want == _name) return;
            _name = want;
            var img = want.Length > 0 ? Patterns.Load(want) : null;
            if (img == null) { GpuRenderer.SetPattern(null, 0, 0); _aspect = 1f; }
            else { GpuRenderer.SetPattern(img.Value.Rgba, img.Value.W, img.Value.H); _aspect = (float)img.Value.W / Math.Max(img.Value.H, 1); }
            _rev++;
        }
    }

    public static void Reset() { lock (_lock) _name = "\0"; }
}
