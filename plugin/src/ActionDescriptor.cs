using System;
using System.Collections.Generic;
using System.Text;

namespace GPoseStudio;

internal static class ActionDescriptor
{
    public readonly record struct UnitFloat(string Unit, double Value);

    public sealed class Reader
    {
        private readonly byte[] _d;
        public int Pos;
        public Reader(byte[] d, int pos) { _d = d; Pos = pos; }
        private void Need(int n) { if (n < 0 || Pos < 0 || (long)Pos + n > _d.Length) throw new FormatException("the descriptor ends early"); }
        public uint U32() { Need(4); uint v = (uint)(_d[Pos] << 24 | _d[Pos + 1] << 16 | _d[Pos + 2] << 8 | _d[Pos + 3]); Pos += 4; return v; }
        public int I32() => (int)U32();
        public double F64() { Need(8); long v = 0; for (int i = 0; i < 8; i++) v = v << 8 | _d[Pos + i]; Pos += 8; return BitConverter.Int64BitsToDouble(v); }
        public long I64() { Need(8); long v = 0; for (int i = 0; i < 8; i++) v = v << 8 | _d[Pos + i]; Pos += 8; return v; }
        public byte U8() { Need(1); return _d[Pos++]; }
        public string Ascii(int n) { Need(n); var s = Encoding.ASCII.GetString(_d, Pos, n); Pos += n; return s; }
        public byte[] Bytes(int n) { Need(n); var b = _d.AsSpan(Pos, n).ToArray(); Pos += n; return b; }
        public string Unicode()
        {
            uint n = U32();
            if (n > 1 << 20) throw new FormatException("a string longer than any preset has");
            Need((int)n * 2);
            var s = Encoding.BigEndianUnicode.GetString(_d, Pos, (int)n * 2);
            Pos += (int)n * 2;
            return s.TrimEnd('\0');
        }
        public string Key() { uint n = U32(); if (n > 4096) throw new FormatException("a key longer than any preset has"); return Ascii(n == 0 ? 4 : (int)n); }
    }

    public static Dictionary<string, object> Read(byte[] d, int pos, out int end)
    {
        var r = new Reader(d, pos);
        var o = Obj(r, 0);
        end = r.Pos;
        return o;
    }

    private static Dictionary<string, object> Obj(Reader r, int depth)
    {
        if (depth > 64) throw new FormatException("descriptors nested deeper than any preset");
        r.Unicode();
        var o = new Dictionary<string, object> { ["_class"] = r.Key() };
        uint n = r.U32();
        if (n > 100000) throw new FormatException("more items than any preset has");
        for (uint i = 0; i < n; i++)
        {
            string k = r.Key();
            o[k] = Item(r, depth + 1);
        }
        return o;
    }

    private static object Item(Reader r, int depth)
    {
        string t = r.Ascii(4);
        switch (t)
        {
            case "Objc": case "GlbO": return Obj(r, depth);
            case "VlLs":
            {
                uint n = r.U32();
                if (n > 1000000) throw new FormatException("a list longer than any preset has");
                var l = new List<object>((int)Math.Min(n, 4096));
                for (uint i = 0; i < n; i++) l.Add(Item(r, depth + 1));
                return l;
            }
            case "TEXT": return r.Unicode();
            case "UntF": { string u = r.Ascii(4); return new UnitFloat(u, r.F64()); }
            case "UnFl":
            {
                string u = r.Ascii(4); uint n = r.U32();
                var l = new List<object>();
                for (uint i = 0; i < n; i++) l.Add(new UnitFloat(u, r.F64()));
                return l;
            }
            case "doub": return r.F64();
            case "long": return r.I32();
            case "comp": return r.I64();
            case "bool": return r.U8() != 0;
            case "enum": { string ty = r.Key(); return ty + "." + r.Key(); }
            case "type": case "GlbC": r.Unicode(); return r.Key();
            case "tdta": case "Pth ": { uint n = r.U32(); return r.Bytes((int)n); }
            case "alis": { uint n = r.U32(); return r.Bytes((int)n); }
            default: throw new FormatException($"descriptor value of type '{t}' is not handled");
        }
    }

    public static double Num(Dictionary<string, object>? o, string key, double fallback)
    {
        if (o == null || !o.TryGetValue(key, out var v)) return fallback;
        return v switch
        {
            UnitFloat u => u.Value,
            double d => d,
            int i => i,
            long l => l,
            bool b => b ? 1 : 0,
            _ => fallback,
        };
    }

    public static bool Bool(Dictionary<string, object>? o, string key, bool fallback)
        => o != null && o.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    public static string Text(Dictionary<string, object>? o, string key)
        => o != null && o.TryGetValue(key, out var v) && v is string s ? s : "";

    public static Dictionary<string, object>? Sub(Dictionary<string, object>? o, string key)
        => o != null && o.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;

    public static List<object>? List(Dictionary<string, object>? o, string key)
        => o != null && o.TryGetValue(key, out var v) ? v as List<object> : null;
}
