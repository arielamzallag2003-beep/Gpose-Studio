using System;
using System.Threading.Tasks;

namespace GPoseStudio;

internal static class PaintUpload
{
    public const int LayerW = 1920, LayerH = 1080;

    private static readonly PaintRaster.Canvas?[] _canvas = new PaintRaster.Canvas?[2];
    private static readonly float[] _want = { -1f, -1f };
    private static readonly int[] _shown = new int[2];
    private static Task? _job;
    private static float _liqRev1 = -1f, _liqRev2 = -1f, _liqAspect = -1f;
    private static readonly object _lock = new();

    public static int Shown(int layer) { lock (_lock) return _shown[layer]; }

    public static void Update(PluginConfig cfg, float aspect, bool wait = false)
    {
        UpdateLiquids(cfg, aspect);
        Task? started = null;
        lock (_lock)
        {
            for (int L = 0; L < 2; L++)
            {
                bool on = L == 0 ? cfg.EnPaint1 : cfg.EnPaint2;
                var dabs = L == 0 ? cfg.Paint1Dabs : cfg.Paint2Dabs;
                var tips = L == 0 ? cfg.Paint1Tips : cfg.Paint2Tips;
                if (!on || dabs.Length == 0)
                {
                    if (_want[L] != 0f) { _want[L] = 0f; GpuRenderer.SetPaintLayer(L, null, 0, 0); _shown[L]++; }
                    continue;
                }
                float rev = Painting.Revision(dabs, tips) + aspect * 0.001f;
                if (rev == _want[L]) continue;
                if (_job != null && !_job.IsCompleted) continue;
                _want[L] = rev;
                int layer = L;
                _canvas[layer] ??= new PaintRaster.Canvas(LayerW, LayerH, colour: true);
                var canvas = _canvas[layer]!;
                _job = started = Task.Run(() =>
                {
                    try
                    {
                        canvas.Update(dabs, tips, aspect);
                        var bytes = canvas.ToRgba8();
                        GpuRenderer.SetPaintLayer(layer, bytes, LayerW, LayerH);
                        lock (_lock) _shown[layer]++;
                    }
                    catch (Exception ex) { try { Services.Log.Warning($"could not draw paint layer {layer + 1}: {ex.Message}"); } catch { } }
                });
                break;
            }
        }
        if (wait)
        {
            started?.Wait();
            if (started != null) Update(cfg, aspect, wait: true);
        }
    }

    private static void UpdateLiquids(PluginConfig cfg, float aspect)
    {
        float r1 = Painting.Revision(cfg.Liq1Paint, cfg.Liq1Tips), r2 = Painting.Revision(cfg.Liq2Paint, cfg.Liq2Tips);
        if (r1 == _liqRev1 && r2 == _liqRev2 && Math.Abs(aspect - _liqAspect) < 1e-3f) return;
        _liqRev1 = r1; _liqRev2 = r2; _liqAspect = aspect;
        if (cfg.Liq1Paint.Length == 0 && cfg.Liq2Paint.Length == 0) { GpuRenderer.SetPaintMask(null, 0, 0); return; }
        var mask = LiquidPaint.BuildMask(cfg.Liq1Paint, cfg.Liq1Tips, cfg.Liq2Paint, cfg.Liq2Tips, aspect, out var anchors);
        GpuRenderer.SetPaintMask(mask, LiquidPaint.MaskW, LiquidPaint.MaskH, anchors);
    }

    public static void Reset()
    {
        lock (_lock)
        {
            _canvas[0] = _canvas[1] = null;
            _want[0] = _want[1] = -1f;
            _liqRev1 = _liqRev2 = _liqAspect = -1f;
        }
        LiquidPaint.Reset();
    }
}
