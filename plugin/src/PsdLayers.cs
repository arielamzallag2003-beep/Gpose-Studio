using System;
using System.Collections.Generic;
using System.Text;

namespace GPoseStudio;

internal static class PsdLayers
{
    public sealed class Layer
    {
        public string Name = "";
        public string Group = "";
        public int Left, Top, Width, Height;
        public bool Visible;
        public byte[] Rgba = Array.Empty<byte>();
    }

    private const int MaxSide = 30000;
    private const long MaxTotalPixels = 64L * 1024 * 1024;

    public static List<Layer> Read(byte[] d)
    {
        var r = new Reader(d);
        if (r.Ascii(4) != "8BPS") throw new FormatException("not a Photoshop file");
        int version = r.U16();
        if (version != 1) throw new FormatException("a large-document (.psb) file is not supported");
        r.Skip(6);
        int channels = r.U16();
        r.I32(); r.I32();
        int depth = r.U16(), mode = r.U16();
        if (depth != 8) throw new FormatException($"{depth}-bit documents are not supported");
        if (mode != 3) throw new FormatException("only RGB documents are supported");
        _ = channels;
        r.Skip((int)r.U32());
        r.Skip((int)r.U32());
        long lmEnd = r.U32(); lmEnd += r.Pos;
        long liLen = r.U32();
        if (liLen == 0) return new List<Layer>();
        int count = Math.Abs(r.I16());

        var recs = new List<(Layer L, (int Id, int Len)[] Ch, int Kind, int MaskL, int MaskT, int MaskW, int MaskH)>(count);
        for (int i = 0; i < count; i++)
        {
            var L = new Layer();
            int top = r.I32(), left = r.I32(), bottom = r.I32(), right = r.I32();
            L.Left = left; L.Top = top;
            long lw = (long)right - left, lh = (long)bottom - top;
            if (lw > MaxSide || lh > MaxSide) throw new FormatException("a layer is larger than a Photoshop file allows");
            L.Width = (int)Math.Max(0, lw); L.Height = (int)Math.Max(0, lh);
            int nch = r.U16();
            var ch = new (int, int)[nch];
            for (int c = 0; c < nch; c++) ch[c] = (r.I16(), (int)r.U32());
            if (r.Ascii(4) != "8BIM") throw new FormatException("broken layer record");
            r.Skip(4);
            r.Skip(1);
            r.Skip(1);
            int flags = r.U8();
            L.Visible = (flags & 2) == 0;
            r.Skip(1);
            long extraEnd = r.U32(); extraEnd += r.Pos;
            int maskLen = (int)r.U32();
            int mT = 0, mL = 0, mW = 0, mH = 0;
            if (maskLen >= 16)
            {
                int mt = r.I32(), ml = r.I32(), mb = r.I32(), mr = r.I32();
                mT = mt; mL = ml; mW = Math.Max(0, mr - ml); mH = Math.Max(0, mb - mt);
                r.Skip(maskLen - 16);
            }
            else r.Skip(maskLen);
            r.Skip((int)r.U32());
            int nameLen = r.U8();
            L.Name = Encoding.Latin1.GetString(d, r.Pos, nameLen);
            r.Skip(nameLen);
            r.Skip((4 - (nameLen + 1) % 4) % 4);
            int kind = 0;
            while (r.Pos + 12 <= extraEnd)
            {
                string sig = r.Ascii(4);
                if (sig != "8BIM" && sig != "8B64") break;
                string key = r.Ascii(4);
                int len = (int)r.U32();
                int start = r.Pos;
                if (len < 0 || start + (long)len > extraEnd) throw new FormatException("broken layer record");
                if (key == "luni" && len >= 4)
                {
                    int n = (int)r.U32();
                    if (n > 0 && 4 + n * 2 <= len) L.Name = Encoding.BigEndianUnicode.GetString(d, r.Pos, n * 2).TrimEnd('\0');
                }
                else if ((key == "lsct" || key == "lsdk") && len >= 4) kind = (int)r.U32();
                r.Pos = start + len;
            }
            r.Pos = (int)extraEnd;
            recs.Add((L, ch, kind, mL, mT, mW, mH));
        }

        long totalPixels = 0;
        foreach (var rec in recs)
        {
            var L = rec.L;
            int w = L.Width, h = L.Height;
            totalPixels += (long)w * h;
            if (totalPixels > MaxTotalPixels) throw new FormatException("the layers are far too big to be the textbox pack");
            var rgba = new byte[(long)w * h * 4];
            bool hasAlpha = false;
            for (int c = 0; c < rec.Ch.Length; c++)
            {
                var (id, len) = rec.Ch[c];
                int start = r.Pos;
                if (len < 0 || start + (long)len > d.Length) throw new FormatException("the file ends early");
                int cw = w, chh = h;
                if (id == -2 || id == -3) { cw = rec.MaskW; chh = rec.MaskH; }
                if (len >= 2 && cw > 0 && chh > 0 && id >= -1 && id <= 2 && (long)cw * chh <= (long)w * h)
                {
                    int comp = r.U16();
                    var plane = new byte[cw * chh];
                    if (comp == 0) Buffer.BlockCopy(d, r.Pos, plane, 0, Math.Min(plane.Length, len - 2));
                    else if (comp == 1) UnpackRle(d, r.Pos, plane, cw, chh);
                    else throw new FormatException("zip-compressed layers are not supported");
                    int off = id == -1 ? 3 : id;
                    if (id == -1) hasAlpha = true;
                    for (int i = 0; i < plane.Length; i++) rgba[i * 4 + off] = plane[i];
                }
                r.Pos = start + len;
            }
            if (!hasAlpha) for (int i = 0; i < w * h; i++) rgba[i * 4 + 3] = 255;
            L.Rgba = rgba;
        }

        var outp = new List<Layer>();
        var stack = new List<string>();
        for (int i = recs.Count - 1; i >= 0; i--)
        {
            var (L, _, kind, _, _, _, _) = recs[i];
            if (kind == 1 || kind == 2) { stack.Add(L.Name); continue; }
            if (kind == 3) { if (stack.Count > 0) stack.RemoveAt(stack.Count - 1); continue; }
            L.Group = string.Join("/", stack);
            outp.Add(L);
        }
        _ = lmEnd;
        return outp;
    }

    private static void UnpackRle(byte[] d, int pos, byte[] plane, int w, int h)
    {
        int src = pos + h * 2;
        for (int y = 0; y < h; y++)
        {
            int rowLen = (d[pos + y * 2] << 8) | d[pos + y * 2 + 1];
            int end = src + rowLen, x = 0, o = y * w;
            while (src < end && x < w)
            {
                int n = (sbyte)d[src++];
                if (n >= 0)
                {
                    int k = Math.Min(n + 1, w - x);
                    Buffer.BlockCopy(d, src, plane, o + x, k);
                    src += n + 1; x += k;
                }
                else if (n != -128)
                {
                    int k = Math.Min(1 - n, w - x);
                    byte v = d[src++];
                    for (int j = 0; j < k; j++) plane[o + x + j] = v;
                    x += k;
                }
            }
            src = end;
        }
    }

    private sealed class Reader
    {
        private readonly byte[] _d;
        public int Pos;
        public Reader(byte[] d) { _d = d; }
        private void Need(int n) { if (n < 0 || Pos < 0 || (long)Pos + n > _d.Length) throw new FormatException("the file ends early"); }
        public string Ascii(int n) { Need(n); var s = Encoding.ASCII.GetString(_d, Pos, n); Pos += n; return s; }
        public void Skip(int n) { Need(n); Pos += n; }
        public int U8() { Need(1); return _d[Pos++]; }
        public int U16() { Need(2); int v = (_d[Pos] << 8) | _d[Pos + 1]; Pos += 2; return v; }
        public int I16() => (short)U16();
        public uint U32() { Need(4); uint v = (uint)(_d[Pos] << 24 | _d[Pos + 1] << 16 | _d[Pos + 2] << 8 | _d[Pos + 3]); Pos += 4; return v; }
        public int I32() => (int)U32();
    }
}
