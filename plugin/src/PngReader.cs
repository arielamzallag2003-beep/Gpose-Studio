using System;
using System.IO;
using System.IO.Compression;

namespace GPoseStudio;

internal static class PngReader
{
    public const int MaxSide = 16384;

    public static (int W, int H, byte[] Rgba) Decode(byte[] png)
    {
        if (png.Length < 33 || png[0] != 0x89 || png[1] != (byte)'P' || png[2] != (byte)'N' || png[3] != (byte)'G')
            throw new FormatException("not a PNG");
        int pos = 8, w = 0, h = 0, depth = 0, type = 0, interlace = 0;
        byte[]? palette = null, trns = null;
        using var idat = new MemoryStream();
        while (pos + 12 <= png.Length)
        {
            int len = (int)BE32(png, pos);
            string tag = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            int data = pos + 8;
            if (len < 0 || data + len + 4 > png.Length) throw new FormatException("the PNG ends early");
            switch (tag)
            {
                case "IHDR":
                    w = (int)BE32(png, data); h = (int)BE32(png, data + 4);
                    depth = png[data + 8]; type = png[data + 9]; interlace = png[data + 12];
                    break;
                case "PLTE": palette = png.AsSpan(data, len).ToArray(); break;
                case "tRNS": trns = png.AsSpan(data, len).ToArray(); break;
                case "IDAT": idat.Write(png, data, len); break;
            }
            if (tag == "IEND") break;
            pos = data + len + 4;
        }
        if (w <= 0 || h <= 0 || w > MaxSide || h > MaxSide) throw new FormatException("a PNG of an impossible size");
        if (interlace != 0) throw new FormatException("interlaced PNGs are not supported");
        if (depth != 8 && depth != 16 && !(type == 3 && depth is 1 or 2 or 4)) throw new FormatException($"{depth}-bit PNGs are not supported");
        int ch = type switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => throw new FormatException("an unknown PNG colour type") };
        int bitsPerPixel = ch * depth;
        int stride = (w * bitsPerPixel + 7) / 8;
        int bpp = Math.Max(1, bitsPerPixel / 8);

        var raw = new byte[(long)(stride + 1) * h];
        idat.Position = 0;
        using (var z = new ZLibStream(idat, CompressionMode.Decompress))
        {
            int got = 0;
            while (got < raw.Length) { int n = z.Read(raw, got, raw.Length - got); if (n <= 0) break; got += n; }
            if (got < raw.Length) throw new FormatException("the PNG's image data is short");
        }

        var prev = new byte[stride];
        var cur = new byte[stride];
        var rgba = new byte[(long)w * h * 4];
        for (int y = 0; y < h; y++)
        {
            int f = raw[(long)y * (stride + 1)];
            Buffer.BlockCopy(raw, y * (stride + 1) + 1, cur, 0, stride);
            for (int i = 0; i < stride; i++)
            {
                int a = i >= bpp ? cur[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0;
                int v = f switch
                {
                    0 => 0, 1 => a, 2 => b, 3 => (a + b) >> 1,
                    4 => Paeth(a, b, c),
                    _ => throw new FormatException("an unknown PNG row filter"),
                };
                cur[i] = (byte)(cur[i] + v);
            }
            for (int x = 0; x < w; x++)
            {
                byte r, g, bl, al = 255;
                if (type == 3)
                {
                    int idx = depth == 8 ? cur[x] : (cur[x * depth / 8] >> (8 - depth - (x * depth % 8))) & ((1 << depth) - 1);
                    if (palette == null || idx * 3 + 2 >= palette.Length) throw new FormatException("a PNG palette index out of range");
                    r = palette[idx * 3]; g = palette[idx * 3 + 1]; bl = palette[idx * 3 + 2];
                    if (trns != null && idx < trns.Length) al = trns[idx];
                }
                else
                {
                    byte S(int k) => cur[(x * ch + k) * (depth / 8)];
                    switch (type)
                    {
                        case 0: r = g = bl = S(0); break;
                        case 4: r = g = bl = S(0); al = S(1); break;
                        case 2: r = S(0); g = S(1); bl = S(2); break;
                        default: r = S(0); g = S(1); bl = S(2); al = S(3); break;
                    }
                }
                long o = ((long)y * w + x) * 4;
                rgba[o] = r; rgba[o + 1] = g; rgba[o + 2] = bl; rgba[o + 3] = al;
            }
            (prev, cur) = (cur, prev);
        }
        return (w, h, rgba);
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static uint BE32(byte[] d, int p) => (uint)(d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]);
}
