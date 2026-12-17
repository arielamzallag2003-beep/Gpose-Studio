using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GPoseStudio;

internal static class PaintRaster
{
    public sealed class Tip
    {
        public readonly float Roundness;
        private readonly List<(int W, int H, byte[] A)> _levels = new();
        public Tip(int w, int h, byte[] a, float roundness)
        {
            _levels.Add((w, h, a));
            Roundness = Math.Clamp(roundness, 0.02f, 1f);
        }
        public int W => _levels[0].W;
        public int H => _levels[0].H;

        public (int W, int H, byte[] A) Near(float px)
        {
            lock (_levels)
            {
                int i = 0;
                while (true)
                {
                    var cur = _levels[i];
                    if (Math.Max(cur.W, cur.H) <= Math.Max(px * 1.5f, 4f) || Math.Max(cur.W, cur.H) <= 4) return cur;
                    if (i + 1 >= _levels.Count) _levels.Add(Half(cur));
                    i++;
                }
            }
        }

        private static (int, int, byte[]) Half((int W, int H, byte[] A) t)
        {
            int w = Math.Max(1, t.W / 2), h = Math.Max(1, t.H / 2);
            var o = new byte[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Min(x * 2, t.W - 1), x1 = Math.Min(x * 2 + 1, t.W - 1);
                    int y0 = Math.Min(y * 2, t.H - 1), y1 = Math.Min(y * 2 + 1, t.H - 1);
                    o[y * w + x] = (byte)((t.A[y0 * t.W + x0] + t.A[y0 * t.W + x1] + t.A[y1 * t.W + x0] + t.A[y1 * t.W + x1] + 2) >> 2);
                }
            return (w, h, o);
        }
    }

    private static Tip? _fallback;
    public static Tip Fallback
    {
        get
        {
            if (_fallback != null) return _fallback;
            var (w, h, a) = BrushImport.Round(128, 0.85f);
            return _fallback = new Tip(w, h, a, 1f);
        }
    }

    public static void Stamp(float[] dabs, int from, int to, Func<int, Tip?> tipOf, float aspect,
                             float[] acc, int w, int h, bool colour, float[]? anchor = null)
    {
        aspect = Math.Max(aspect, 0.1f);
        float pxPerFhX = w / aspect, pxPerFhY = h;
        for (int i = from; i < to; i++)
        {
            int o = i * Painting.Stride;
            if (o + Painting.Stride > dabs.Length) break;
            float cx = dabs[o] * w, cy = dabs[o + 1] * h, r = dabs[o + 2], kind = dabs[o + 3];
            var tip = tipOf((int)dabs[o + 4]) ?? Fallback;
            float ang = dabs[o + 5];
            bool erase = Painting.IsErase(kind);
            int flips = Painting.Flips(kind);
            float cr = dabs[o + 6], cg = dabs[o + 7], cb = dabs[o + 8], flow = dabs[o + 9];
            if (r <= 0f || flow <= 0f) continue;

            float tw = tip.W, th = tip.H;
            float sw = tw >= th ? 2f * r : 2f * r * tw / th;
            float sh = (th >= tw ? 2f * r : 2f * r * th / tw) * tip.Roundness;
            float ca = MathF.Cos(ang), sa = MathF.Sin(ang);
            float hx = (MathF.Abs(ca) * sw + MathF.Abs(sa) * sh) * 0.5f * pxPerFhX;
            float hy = (MathF.Abs(sa) * sw + MathF.Abs(ca) * sh) * 0.5f * pxPerFhY;
            int x0 = Math.Max(0, (int)(cx - hx) - 1), x1 = Math.Min(w - 1, (int)(cx + hx) + 1);
            int y0 = Math.Max(0, (int)(cy - hy) - 1), y1 = Math.Min(h - 1, (int)(cy + hy) + 1);
            if (x0 > x1 || y0 > y1) continue;
            var lv = tip.Near(Math.Max(sw * pxPerFhX, sh * pxPerFhY));
            float invW = 1f / sw, invH = 1f / sh;

            void Row(int y)
            {
                float fy = (y + 0.5f - cy) / pxPerFhY;
                int row = y * w;
                for (int x = x0; x <= x1; x++)
                {
                    float fx = (x + 0.5f - cx) / pxPerFhX;
                    float lx = fx * ca + fy * sa, ly = -fx * sa + fy * ca;
                    float u = lx * invW + 0.5f, v = ly * invH + 0.5f;
                    if (u <= 0f || u >= 1f || v <= 0f || v >= 1f) continue;
                    if ((flips & 1) != 0) u = 1f - u;
                    if ((flips & 2) != 0) v = 1f - v;
                    float t = Sample(lv, u, v);
                    if (t <= 0.002f) continue;
                    float a = t * flow;
                    int k = row + x;
                    if (erase)
                    {
                        float keepE = 1f - Math.Min(1f, t * 3f);
                        if (!colour) { acc[k] *= keepE; if (anchor != null) anchor[k * 3 + 2] *= keepE; }
                        else { int qe = k * 4; acc[qe] *= keepE; acc[qe + 1] *= keepE; acc[qe + 2] *= keepE; acc[qe + 3] *= keepE; }
                        continue;
                    }
                    if (!colour)
                    {
                        if (a > acc[k]) acc[k] = a;
                        if (anchor != null)
                        {
                            float sc = a * (1.5f - Math.Min(MathF.Sqrt(fx * fx + fy * fy) / r, 1f));
                            int ak = k * 3;
                            if (sc > anchor[ak + 2]) { anchor[ak] = dabs[o]; anchor[ak + 1] = dabs[o + 1]; anchor[ak + 2] = sc; }
                        }
                    }
                    else
                    {
                        int q = k * 4;
                        float keep = 1f - a;
                        acc[q] = cr * a + acc[q] * keep; acc[q + 1] = cg * a + acc[q + 1] * keep;
                        acc[q + 2] = cb * a + acc[q + 2] * keep; acc[q + 3] = a + acc[q + 3] * keep;
                    }
                }
            }
            if ((y1 - y0) * (x1 - x0) > 40000) Parallel.For(y0, y1 + 1, Row);
            else for (int y = y0; y <= y1; y++) Row(y);
        }
    }

    private static float Sample((int W, int H, byte[] A) t, float u, float v)
    {
        float x = u * t.W - 0.5f, y = v * t.H - 0.5f;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        float At(int xx, int yy) => xx < 0 || yy < 0 || xx >= t.W || yy >= t.H ? 0f : t.A[yy * t.W + xx];
        float a = At(ix, iy) + (At(ix + 1, iy) - At(ix, iy)) * fx;
        float b = At(ix, iy + 1) + (At(ix + 1, iy + 1) - At(ix, iy + 1)) * fx;
        return (a + (b - a) * fy) * (1f / 255f);
    }

    public sealed class Canvas
    {
        public readonly int W, H;
        public readonly bool Colour;
        public readonly float[] Acc;
        public readonly float[]? Anchor;
        private float[] _drawn = Array.Empty<float>();
        private string[] _tips = Array.Empty<string>();
        private float _aspect = -1f;

        public Canvas(int w, int h, bool colour)
        {
            W = w; H = h; Colour = colour;
            Acc = new float[w * h * (colour ? 4 : 1)];
            if (!colour) Anchor = new float[w * h * 3];
        }

        public bool Update(float[] dabs, string[] tips, float aspect)
        {
            bool sameBase = Math.Abs(aspect - _aspect) < 1e-4f && SameTips(tips) && dabs.Length >= _drawn.Length
                            && dabs.AsSpan(0, _drawn.Length).SequenceEqual(_drawn);
            if (sameBase && dabs.Length == _drawn.Length) return false;
            int from = 0;
            if (sameBase) from = _drawn.Length / Painting.Stride;
            else { Array.Clear(Acc); if (Anchor != null) Array.Clear(Anchor); }
            var cache = new Dictionary<int, Tip?>();
            Tip? TipOf(int i)
            {
                if (cache.TryGetValue(i, out var t)) return t;
                t = i >= 0 && i < tips.Length ? BrushLibrary.Tip(tips[i]) : null;
                cache[i] = t;
                return t;
            }
            Stamp(dabs, from, dabs.Length / Painting.Stride, TipOf, aspect, Acc, W, H, Colour, Anchor);
            _drawn = (float[])dabs.Clone();
            _tips = (string[])tips.Clone();
            _aspect = aspect;
            return true;
        }

        private bool SameTips(string[] t)
        {
            if (t.Length < _tips.Length) return false;
            for (int i = 0; i < _tips.Length; i++) if (t[i] != _tips[i]) return false;
            return true;
        }

        public byte[] ToRgba8()
        {
            var b = new byte[W * H * 4];
            for (int i = 0; i < b.Length; i++) b[i] = (byte)(Math.Clamp(Acc[i], 0f, 1f) * 255f + 0.5f);
            return b;
        }
    }
}
