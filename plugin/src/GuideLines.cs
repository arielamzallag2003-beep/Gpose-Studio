using System;
using System.Collections.Generic;

namespace GPoseStudio;

public static class GuideLines
{
    public readonly record struct Line(float X0, float Y0, float X1, float Y1);

    public static List<Line> Diagonals() => new() { new(0f, 0f, 1f, 1f), new(0f, 1f, 1f, 0f) };

    public const float Margin = 0.06f;

    public static List<Line> MarginFrame(float aspect)
    {
        float mx = aspect >= 1f ? Margin / aspect : Margin, my = aspect >= 1f ? Margin : Margin * aspect;
        return new() { new(mx, my, 1f - mx, my), new(1f - mx, my, 1f - mx, 1f - my), new(1f - mx, 1f - my, mx, 1f - my), new(mx, 1f - my, mx, my) };
    }

    public static List<Line> Triangle(float aspect, int turn)
    {
        float a = Math.Max(aspect, 1e-3f), len2 = a * a + 1f;
        float fx = a / len2, fy = a * a / len2;
        var l = new List<Line> { new(0f, 1f, 1f, 0f), new(0f, 0f, fx / a, fy), new(1f, 1f, 1f - fx / a, 1f - fy) };
        return Turn(l, turn & 1);
    }

    public static List<Line> Spiral(int turn)
    {
        const double Phi = 1.6180339887498949;
        const int Arcs = 9, Steps = 18;
        double x = 0, y = 0, w = Phi, h = 1;
        var l = new List<Line>(Arcs * Steps);
        for (int k = 0; k < Arcs; k++)
        {
            double s, cx, cy, from;
            switch (k & 3)
            {
                case 0: s = h; cx = x + s; cy = y + s; from = Math.PI; x += s; w -= s; break;
                case 1: s = w; cx = x; cy = y + s; from = 1.5 * Math.PI; y += s; h -= s; break;
                case 2: s = h; cx = x + w - s; cy = y; from = 0; w -= s; break;
                default: s = w; cx = x + w; cy = y + h - s; from = 0.5 * Math.PI; h -= s; break;
            }
            for (int i = 0; i < Steps; i++)
            {
                double t0 = from + 0.5 * Math.PI * i / Steps, t1 = from + 0.5 * Math.PI * (i + 1) / Steps;
                l.Add(new((float)((cx + s * Math.Cos(t0)) / Phi), (float)(cy + s * Math.Sin(t0)),
                          (float)((cx + s * Math.Cos(t1)) / Phi), (float)(cy + s * Math.Sin(t1))));
            }
        }
        return Turn(l, turn ^ 2);
    }

    private static List<Line> Turn(List<Line> l, int turn)
    {
        if ((turn & 3) == 0) return l;
        bool fx = (turn & 1) != 0, fy = (turn & 2) != 0;
        for (int i = 0; i < l.Count; i++)
        {
            var s = l[i];
            l[i] = new(fx ? 1f - s.X0 : s.X0, fy ? 1f - s.Y0 : s.Y0, fx ? 1f - s.X1 : s.X1, fy ? 1f - s.Y1 : s.Y1);
        }
        return l;
    }

    public static List<Line> For(PluginConfig cfg, float aspect)
    {
        var l = new List<Line>();
        if (cfg.GuideDiagonals) l.AddRange(Diagonals());
        if (cfg.GuideTriangle) l.AddRange(Triangle(aspect, cfg.GuideTurn));
        if (cfg.GuideSpiral) l.AddRange(Spiral(cfg.GuideTurn));
        if (cfg.GuideMargin) l.AddRange(MarginFrame(aspect));
        return l;
    }

    public static void Burn(byte[] rgba, int w, int h, List<Line> lines, float thickness, float alpha)
    {
        if (lines.Count == 0 || w <= 0 || h <= 0 || alpha <= 0f) return;
        var cov = new byte[w * h];
        float half = Math.Max(thickness, 1f) * 0.5f;
        foreach (var s in lines)
        {
            float x0 = s.X0 * w, y0 = s.Y0 * h, x1 = s.X1 * w, y1 = s.Y1 * h;
            float dx = x1 - x0, dy = y1 - y0, len = MathF.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f) continue;
            bool flat = Math.Abs(dx) >= Math.Abs(dy);
            float reach = (half + 1f) * len / Math.Max(Math.Abs(dx), Math.Abs(dy));
            int major = flat ? w : h, minor = flat ? h : w;
            float m0 = flat ? x0 : y0, m1 = flat ? x1 : y1, n0 = flat ? y0 : x0, slope = flat ? dy / dx : dx / dy;
            int a = Math.Clamp((int)MathF.Floor(Math.Min(m0, m1) - half), 0, major - 1), b = Math.Clamp((int)MathF.Ceiling(Math.Max(m0, m1) + half), 0, major - 1);
            for (int i = a; i <= b; i++)
            {
                float mid = n0 + (i + 0.5f - m0) * slope;
                int c = Math.Max((int)MathF.Floor(mid - reach), 0), d = Math.Min((int)MathF.Ceiling(mid + reach), minor - 1);
                for (int j = c; j <= d; j++)
                {
                    float px = (flat ? i : j) + 0.5f, py = (flat ? j : i) + 0.5f;
                    float t = Math.Clamp(((px - x0) * dx + (py - y0) * dy) / (len * len), 0f, 1f);
                    float ex = px - (x0 + dx * t), ey = py - (y0 + dy * t);
                    float v = Math.Clamp(half + 0.5f - MathF.Sqrt(ex * ex + ey * ey), 0f, 1f);
                    int o = flat ? j * w + i : i * w + j;
                    byte q = (byte)(v * 255f + 0.5f);
                    if (q > cov[o]) cov[o] = q;
                }
            }
        }
        for (int o = 0; o < cov.Length; o++)
        {
            if (cov[o] == 0) continue;
            float al = alpha * cov[o] / 255f;
            for (int k = 0; k < 3; k++) rgba[o * 4 + k] = (byte)(rgba[o * 4 + k] * (1f - al) + 255f * al + 0.5f);
        }
    }
}
