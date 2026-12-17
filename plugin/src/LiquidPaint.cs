using System;

namespace GPoseStudio;

internal static class LiquidPaint
{
    public const int MaskW = 1024, MaskH = 576, Channels = 4;

    private static PaintRaster.Canvas? _c1, _c2;
    private static readonly object _lock = new();

    public static byte[] BuildMask(float[] slot1, string[] tips1, float[] slot2, string[] tips2, float aspect)
        => BuildMask(slot1, tips1, slot2, tips2, aspect, out _);

    public static byte[] BuildMask(float[] slot1, string[] tips1, float[] slot2, string[] tips2, float aspect, out ushort[] anchors)
    {
        lock (_lock)
        {
            _c1 ??= new PaintRaster.Canvas(MaskW, MaskH, colour: false);
            _c2 ??= new PaintRaster.Canvas(MaskW, MaskH, colour: false);
            _c1.Update(slot1, tips1, aspect);
            _c2.Update(slot2, tips2, aspect);
            var m = new byte[MaskW * MaskH * Channels];
            for (int k = 0; k < MaskW * MaskH; k++)
            {
                m[k * Channels] = (byte)(Math.Clamp(_c1.Acc[k], 0f, 1f) * 255f + 0.5f);
                m[k * Channels + 1] = (byte)(Math.Clamp(_c2.Acc[k], 0f, 1f) * 255f + 0.5f);
            }
            DistanceBelow(m, MaskW, MaskH, 0, 2, Channels);
            DistanceBelow(m, MaskW, MaskH, 1, 3, Channels);
            anchors = new ushort[MaskW * MaskH * 4];
            Anchors(m, _c1.Anchor!, anchors, 0);
            Anchors(m, _c2.Anchor!, anchors, 1);
            return m;
        }
    }

    public static void DistanceBelow(byte[] m, int w, int h, int src, int dst, int channels)
    {
        for (int x = 0; x < w; x++)
        {
            int since = 255;
            for (int y = 0; y < h; y++)
            {
                int k = (y * w + x) * channels;
                since = m[k + src] >= 128 ? 0 : Math.Min(since + 1, 255);
                m[k + dst] = (byte)since;
            }
        }
    }

    public static void Anchors(byte[] m, float[] anchor, ushort[] outp, int s)
    {
        for (int x = 0; x < MaskW; x++)
        {
            ushort ax = 0, ay = 0;
            for (int y = 0; y < MaskH; y++)
            {
                int k = y * MaskW + x;
                if (m[k * Channels + s] > 0)
                {
                    ax = Pack(anchor[k * 3]); ay = Pack(anchor[k * 3 + 1]);
                }
                else if (m[k * Channels + 2 + s] >= 255) { ax = 0; ay = 0; }
                outp[k * 4 + s * 2] = ax; outp[k * 4 + s * 2 + 1] = ay;
            }
        }
    }

    private static ushort Pack(float v) => (ushort)Math.Clamp((int)MathF.Round(v * 65535f), 1, 65535);

    public static bool OnCharacter(int zone, bool onLens, bool atPoint) => !onLens && !atPoint && (zone & 7) == 2;

    public static void Reset() { lock (_lock) { _c1 = null; _c2 = null; } }
}
