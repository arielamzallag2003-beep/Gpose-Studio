using System;
using System.Collections.Generic;
using System.Text;

namespace GPoseStudio;

internal static class BinaryPlist
{
    public readonly record struct Uid(long Value);

    public static object? Read(byte[] d)
    {
        if (d.Length < 40 || Encoding.ASCII.GetString(d, 0, 8) != "bplist00") throw new FormatException("not a binary plist");
        int t = d.Length - 32;
        int offSize = d[t + 6], refSize = d[t + 7];
        long count = BE(d, t + 8, 8), top = BE(d, t + 16, 8), table = BE(d, t + 24, 8);
        if (offSize is < 1 or > 8 || refSize is < 1 or > 8 || count <= 0 || count > 1_000_000 || table < 8 || table + count * offSize > t)
            throw new FormatException("a broken plist trailer");
        var offsets = new long[count];
        for (long i = 0; i < count; i++) offsets[i] = BE(d, (int)(table + i * offSize), offSize);
        var ctx = new Ctx(d, offsets, refSize);
        return ctx.Obj(top, 0);
    }

    private static long BE(byte[] d, int pos, int n)
    {
        if (pos < 0 || pos + n > d.Length) throw new FormatException("the plist ends early");
        long v = 0;
        for (int i = 0; i < n; i++) v = v << 8 | d[pos + i];
        return v;
    }

    private sealed class Ctx
    {
        private readonly byte[] _d; private readonly long[] _off; private readonly int _ref;
        public Ctx(byte[] d, long[] off, int r) { _d = d; _off = off; _ref = r; }

        private (long Len, int Pos) Length(int pos, int low)
        {
            if (low != 0xF) return (low, pos);
            int marker = _d[pos];
            int n = 1 << (marker & 0xF);
            return (BE(_d, pos + 1, n), pos + 1 + n);
        }

        public object? Obj(long index, int depth)
        {
            if (index < 0 || index >= _off.Length) throw new FormatException("a plist reference out of range");
            if (depth > 64) throw new FormatException("a plist nested deeper than any brush");
            int p = (int)_off[index];
            if (p < 0 || p >= _d.Length) throw new FormatException("a plist object out of range");
            int m = _d[p], hi = m >> 4, lo = m & 0xF;
            p++;
            switch (hi)
            {
                case 0x0: return lo == 8 ? false : lo == 9 ? true : null;
                case 0x1: return BE(_d, p, Math.Min(1 << lo, 8));
                case 0x2:
                    if (lo == 2) { int b = (int)BE(_d, p, 4); return (double)BitConverter.Int32BitsToSingle(b); }
                    return BitConverter.Int64BitsToDouble(BE(_d, p, 8));
                case 0x3: return BitConverter.Int64BitsToDouble(BE(_d, p, 8));
                case 0x4: { var (n, q) = Length(p, lo); Check(q, n); return _d.AsSpan(q, (int)n).ToArray(); }
                case 0x5: { var (n, q) = Length(p, lo); Check(q, n); return Encoding.ASCII.GetString(_d, q, (int)n); }
                case 0x6: { var (n, q) = Length(p, lo); Check(q, n * 2); return Encoding.BigEndianUnicode.GetString(_d, q, (int)n * 2); }
                case 0x8: return new Uid(BE(_d, p, lo + 1));
                case 0xA:
                {
                    var (n, q) = Length(p, lo); Check(q, n * _ref);
                    var l = new List<object?>((int)Math.Min(n, 4096));
                    for (long i = 0; i < n; i++) l.Add(Obj(BE(_d, q + (int)i * _ref, _ref), depth + 1));
                    return l;
                }
                case 0xD:
                {
                    var (n, q) = Length(p, lo); Check(q, n * 2 * _ref);
                    var o = new Dictionary<string, object?>();
                    for (long i = 0; i < n; i++)
                    {
                        var k = Obj(BE(_d, q + (int)i * _ref, _ref), depth + 1) as string ?? "";
                        o[k] = Obj(BE(_d, q + (int)(n + i) * _ref, _ref), depth + 1);
                    }
                    return o;
                }
                default: return null;
            }
        }

        private void Check(int pos, long n)
        {
            if (n < 0 || pos + n > _d.Length) throw new FormatException("a plist value runs past its end");
        }
    }

    public static (Dictionary<string, object?> Root, List<object?> Objects)? Keyed(byte[] d)
    {
        if (Read(d) is not Dictionary<string, object?> top) return null;
        if (top.GetValueOrDefault("$objects") is not List<object?> objs) return null;
        if (top.GetValueOrDefault("$top") is not Dictionary<string, object?> t) return null;
        if (t.GetValueOrDefault("root") is not Uid u || u.Value < 0 || u.Value >= objs.Count) return null;
        return objs[(int)u.Value] is Dictionary<string, object?> root ? (root, objs) : null;
    }

    public static object? Resolve(object? v, List<object?> objs)
        => v is Uid u && u.Value >= 0 && u.Value < objs.Count ? objs[(int)u.Value] : v;
}
