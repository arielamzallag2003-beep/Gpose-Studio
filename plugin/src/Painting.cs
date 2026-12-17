using System;
using System.Collections.Generic;

namespace GPoseStudio;

internal static class Painting
{
    public const int Stride = 10;
    public const int MaxDabs = 60000;

    public static float Used(float[] dabs) => Math.Min(1f, dabs.Length / Stride / (float)MaxDabs);
    public static int Room(float[] dabs) => Math.Max(0, MaxDabs - dabs.Length / Stride);

    public static bool IsPainting(string property) => property is "Liq1Paint" or "Liq2Paint" or "Paint1Dabs" or "Paint2Dabs";
    public static bool IsTipList(string property) => property is "Liq1Tips" or "Liq2Tips" or "Paint1Tips" or "Paint2Tips";

    public static bool IsStrokeStart(float kind) => (MathF.Abs(kind) % 4f) >= 1.5f;
    public static bool IsErase(float kind) => kind < 0f;
    public static int Flips(float kind) => (int)(MathF.Abs(kind) / 4f) & 3;
    public static float Kind(bool erase, bool start, bool flipX, bool flipY)
        => (erase ? -1f : 1f) * ((start ? 2f : 1f) + (flipX ? 4f : 0f) + (flipY ? 8f : 0f));

    public static float[] Sanitise(float[]? a)
    {
        if (a == null || a.Length < Stride) return Array.Empty<float>();
        int n = Math.Min(a.Length / Stride, MaxDabs);
        var outp = new List<float>(n * Stride);
        for (int i = 0; i < n; i++)
        {
            int o = i * Stride;
            bool ok = true;
            for (int k = 0; k < Stride; k++) if (!float.IsFinite(a[o + k])) { ok = false; break; }
            if (!ok || a[o + 2] <= 0f) continue;
            float kind = a[o + 3];
            int flips = Flips(kind);
            bool start = IsStrokeStart(kind);
            outp.Add(Math.Clamp(a[o], -0.5f, 1.5f)); outp.Add(Math.Clamp(a[o + 1], -0.5f, 1.5f));
            outp.Add(Math.Clamp(a[o + 2], 0.0005f, 1.5f));
            outp.Add(Kind(kind < 0f, start, (flips & 1) != 0, (flips & 2) != 0));
            outp.Add(Math.Clamp(MathF.Round(a[o + 4]), 0f, 255f));
            outp.Add(a[o + 5] % (MathF.PI * 2f));
            outp.Add(Math.Clamp(a[o + 6], 0f, 4f)); outp.Add(Math.Clamp(a[o + 7], 0f, 4f)); outp.Add(Math.Clamp(a[o + 8], 0f, 4f));
            outp.Add(Math.Clamp(a[o + 9], 0f, 1f));
        }
        return outp.ToArray();
    }

    public static string[] SanitiseTips(string[]? t)
    {
        if (t == null) return Array.Empty<string>();
        var outp = new List<string>();
        foreach (var s in t) { if (outp.Count >= 256) break; outp.Add((s ?? "").Length > 300 ? s![..300] : s ?? ""); }
        return outp.ToArray();
    }

    public static float[] Append(float[] dabs, IReadOnlyList<float> stroke)
    {
        int add = Math.Min(stroke.Count / Stride, Room(dabs));
        if (add <= 0) return dabs;
        var outp = new float[dabs.Length + add * Stride];
        Array.Copy(dabs, outp, dabs.Length);
        for (int k = 0; k < add * Stride; k++) outp[dabs.Length + k] = stroke[k];
        return outp;
    }

    public static float[] UndoStroke(float[] dabs)
    {
        for (int i = dabs.Length / Stride - 1; i >= 0; i--)
            if (IsStrokeStart(dabs[i * Stride + 3]))
                return dabs[..(i * Stride)];
        return Array.Empty<float>();
    }

    public static int StrokeCount(float[] dabs)
    {
        int n = 0;
        for (int i = 0; i < dabs.Length / Stride; i++) if (IsStrokeStart(dabs[i * Stride + 3])) n++;
        return n;
    }

    public static float Revision(float[] dabs, string[]? tips = null)
    {
        if (dabs.Length == 0) return 0f;
        if (_revs.TryGetValue(dabs, out var known) && ReferenceEquals(known.Tips, tips)) return known.Rev;
        float rev = ComputeRevision(dabs, tips);
        _revs.AddOrUpdate(dabs, new RevBox(tips, rev));
        return rev;
    }

    private sealed record RevBox(string[]? Tips, float Rev);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<float[], RevBox> _revs = new();

    private static float ComputeRevision(float[] dabs, string[]? tips)
    {
        uint h = 2166136261;
        foreach (var v in dabs) { h ^= (uint)BitConverter.SingleToInt32Bits(v); h *= 16777619; }
        if (tips != null) foreach (var s in tips) foreach (var c in s) { h ^= c; h *= 16777619; }
        return (h % 1000003) + 1;
    }

    public static (float[] Dabs, string[] Tips) Get(PluginConfig c, int t) => t switch
    {
        1 => (c.Liq1Paint, c.Liq1Tips), 2 => (c.Liq2Paint, c.Liq2Tips),
        3 => (c.Paint1Dabs, c.Paint1Tips), _ => (c.Paint2Dabs, c.Paint2Tips),
    };

    public static void Set(PluginConfig c, int t, float[] dabs, string[] tips)
    {
        switch (t)
        {
            case 1: c.Liq1Paint = dabs; c.Liq1Tips = tips; break;
            case 2: c.Liq2Paint = dabs; c.Liq2Tips = tips; break;
            case 3: c.Paint1Dabs = dabs; c.Paint1Tips = tips; break;
            default: c.Paint2Dabs = dabs; c.Paint2Tips = tips; break;
        }
    }

    public static int TipIndex(ref string[] tips, string key)
    {
        int i = Array.IndexOf(tips, key);
        if (i >= 0) return i;
        if (tips.Length >= 256) return 0;
        var l = new List<string>(tips) { key };
        tips = l.ToArray();
        return tips.Length - 1;
    }
}

internal sealed class StrokeBuilder
{
    private readonly List<float> _dabs = new();
    private readonly float _r, _aspect, _cr, _cg, _cb, _flow, _spacing;
    private readonly int _tip, _limit;
    private readonly int[] _frames;
    private readonly string _frameMode;
    private int _frameNext;
    private readonly bool _erase;
    private readonly BrushLibrary.Entry _brush;
    private readonly Random _rng;
    private float _lx, _ly, _carry;
    private bool _started;

    public IReadOnlyList<float> Dabs => _dabs;
    public int Count => _dabs.Count / Painting.Stride;

    public const float MinSpacing = 0.025f;

    public StrokeBuilder(BrushLibrary.Entry? brush, int tip, float radius, float aspect,
                         float r, float g, float b, float flow, bool erase, int seed, float spacing = 1f,
                         bool buildUp = false, int limit = Painting.MaxDabs, int[]? frames = null)
    {
        _frames = frames is { Length: > 1 } ? frames : Array.Empty<int>();
        _frameMode = brush?.FrameMode ?? "random";
        _spacing = Math.Clamp(spacing, 0.05f, 10f);
        _brush = brush ?? new BrushLibrary.Entry { Key = BrushLibrary.RoundKey, Spacing = 0.12f };
        _tip = tip; _r = Math.Max(radius, 0.0005f); _aspect = Math.Max(aspect, 0.1f);
        _cr = r; _cg = g; _cb = b; _flow = Math.Clamp(flow, 0f, 1f); _erase = erase;
        _limit = Math.Max(limit, 0);
        _rng = new Random(seed);
        float asked = Math.Max(_brush.Spacing * _spacing * 2f * _r, 1e-6f);
        Step = Math.Max(Math.Max(asked, MinSpacing * 2f * _r), 0.0012f);
        if (buildUp && !erase && Step > asked) _flow = 1f - MathF.Pow(1f - _flow, Step / asked);
    }

    private float Step { get; }
    public bool Full => Count >= _limit;

    public void MoveTo(float x, float y)
    {
        _lx = x; _ly = y; _carry = 0f;
        Stamp(x, y, 0f);
    }

    public void LineTo(float x, float y)
    {
        float dx = (x - _lx) * _aspect, dy = y - _ly;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist <= 1e-6f) return;
        float dir = MathF.Atan2(dy, dx);
        float step = Step;
        float t = step - _carry;
        while (t <= dist + 1e-5f && !Full)
        {
            float f = t / dist;
            Stamp(_lx + (x - _lx) * f, _ly + (y - _ly) * f, dir);
            t += step;
        }
        _carry = dist - (t - step);
        _lx = x; _ly = y;
    }

    private void Stamp(float x, float y, float dir)
    {
        int count = Math.Clamp(_brush.Count, 1, 16);
        for (int c = 0; c < count && !Full; c++)
        {
            float rad = _r * (1f - _brush.SizeJitter * (float)_rng.NextDouble());
            float ang = _brush.Angle * MathF.PI / 180f + (_brush.Follow ? dir : 0f)
                      + ((float)_rng.NextDouble() - 0.5f) * 2f * MathF.PI * _brush.AngleJitter;
            float ox = 0f, oy = 0f;
            if (_brush.Scatter > 0f)
            {
                float s = ((float)_rng.NextDouble() - 0.5f) * 2f * _brush.Scatter * 2f * _r;
                float a = ((float)_rng.NextDouble() - 0.5f) * _brush.Scatter * _r;
                float nx = -MathF.Sin(dir), ny = MathF.Cos(dir);
                ox = nx * s + MathF.Cos(dir) * a; oy = ny * s + MathF.Sin(dir) * a;
            }
            bool start = !_started;
            _started = true;
            int tip = _tip;
            if (_frames.Length > 0)
            {
                int n = _frames.Length;
                tip = _frameMode switch
                {
                    "incremental" => _frames[_frameNext++ % n],
                    "angular" => _frames[(int)(((dir / (2f * MathF.PI)) % 1f + 1f) % 1f * n) % n],
                    _ => _frames[_rng.Next(n)],
                };
            }
            _dabs.Add(x + ox / _aspect); _dabs.Add(y + oy); _dabs.Add(rad);
            _dabs.Add(Painting.Kind(_erase, start, _brush.FlipX, _brush.FlipY));
            _dabs.Add(tip); _dabs.Add(ang);
            _dabs.Add(_cr); _dabs.Add(_cg); _dabs.Add(_cb); _dabs.Add(_flow);
        }
    }
}
