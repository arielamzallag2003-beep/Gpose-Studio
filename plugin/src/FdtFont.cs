using System;
using System.Collections.Generic;
using System.Text;

namespace GPoseStudio;

internal sealed class FdtFont
{
    public readonly struct Glyph
    {
        public readonly int Texture;
        public readonly int Channel;
        public readonly int X, Y, W, H;
        public readonly int Advance;
        public readonly int OffY;
        public Glyph(int tex, int ch, int x, int y, int w, int h, int adv, int offY)
        { Texture = tex; Channel = ch; X = x; Y = y; W = w; H = h; Advance = adv; OffY = offY; }
    }

    public float Size { get; private set; }
    public int LineHeight { get; private set; }
    public int Ascent { get; private set; }
    public int TextureWidth { get; private set; }
    public int TextureHeight { get; private set; }

    private readonly Dictionary<int, Glyph> _glyphs = new();
    private readonly Dictionary<long, int> _kern = new();

    private static readonly int[] ChannelToBgra = { 2, 1, 0, 3 };

    public static FdtFont Parse(byte[] d)
    {
        if (d is null || d.Length < 64 || Encoding.ASCII.GetString(d, 0, 4) != "fcsv")
            throw new FormatException("not a font table");
        var f = new FdtFont();
        int fth = (int)U32(d, 8), kth = (int)U32(d, 12);
        if (Encoding.ASCII.GetString(d, fth, 4) != "fthd") throw new FormatException("no glyph table");
        int count = (int)U32(d, fth + 4);
        f.TextureWidth = U16(d, fth + 16);
        f.TextureHeight = U16(d, fth + 18);
        f.Size = BitConverter.ToSingle(d, fth + 20);
        f.LineHeight = (int)U32(d, fth + 24);
        f.Ascent = (int)U32(d, fth + 28);
        int at = fth + 32;
        for (int i = 0; i < count && at + 16 <= d.Length; i++, at += 16)
        {
            int cp = Utf8ToCodePoint(U32(d, at));
            int ti = U16(d, at + 6);
            int w = d[at + 12], h = d[at + 13];
            int adv = w + (sbyte)d[at + 14];
            int offY = (sbyte)d[at + 15];
            f._glyphs[cp] = new Glyph(ti / 4, ChannelToBgra[ti % 4], U16(d, at + 8), U16(d, at + 10), w, h, adv, offY);
        }
        if (kth > 0 && kth + 16 <= d.Length && Encoding.ASCII.GetString(d, kth, 4) == "knhd")
        {
            int kc = (int)U32(d, kth + 4);
            at = kth + 16;
            for (int i = 0; i < kc && at + 16 <= d.Length; i++, at += 16)
            {
                int l = Utf8ToCodePoint(U32(d, at)), r = Utf8ToCodePoint(U32(d, at + 4));
                f._kern[((long)l << 32) | (uint)r] = BitConverter.ToInt32(d, at + 12);
            }
        }
        return f;
    }

    public bool TryGet(int codePoint, out Glyph g) => _glyphs.TryGetValue(codePoint, out g);

    public int Kerning(int left, int right)
        => _kern.TryGetValue(((long)left << 32) | (uint)right, out var k) ? k : 0;

    internal static int Utf8ToCodePoint(uint packed)
    {
        if (packed < 0x80) return (int)packed;
        Span<byte> b = stackalloc byte[4];
        int n = 0;
        for (int s = 24; s >= 0; s -= 8)
        {
            byte v = (byte)(packed >> s);
            if (n == 0 && v == 0) continue;
            b[n++] = v;
        }
        var str = Encoding.UTF8.GetString(b.Slice(0, n));
        return str.Length == 0 ? 0 : char.ConvertToUtf32(str, 0);
    }

    private static uint U32(byte[] d, int o) => BitConverter.ToUInt32(d, o);
    private static int U16(byte[] d, int o) => BitConverter.ToUInt16(d, o);
}
