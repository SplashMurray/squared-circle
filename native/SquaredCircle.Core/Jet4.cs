// Minimal read-only Jet4 (.mdb, Access 2000+) reader: table definitions and rows (text, numbers, memo).
// Port of scripts/jet4.py. Enough to read a TEW IX database.
using System.Text;

namespace SquaredCircle;

public class Jet4
{
    const int PG = 4096;
    readonly byte[] d; readonly int npages;
    Dictionary<int, List<int>> pagesByTdef;
    public Jet4(byte[] data) { d = data; npages = d.Length / PG; }

    ushort U16(int o) => BitConverter.ToUInt16(d, o);
    uint U32(int o) => BitConverter.ToUInt32(d, o);

    record Col(int type, int num, int varOff, int flags, int fixOff, int size, string name);

    List<Col> Tdef(int pg)
    {
        int p0 = pg * PG;
        if (d[p0] != 2) throw new InvalidDataException($"page {pg} is not a table definition");
        var buf = new List<byte>(d.AsSpan(p0, PG).ToArray());
        uint nxt = U32(p0 + 4);
        while (nxt != 0) { int q = (int)nxt * PG; buf.AddRange(d.AsSpan(q + 8, PG - 8).ToArray()); nxt = U32(q + 4); }
        var b = buf.ToArray();
        int numCols = BitConverter.ToUInt16(b, 45); int numRidx = (int)BitConverter.ToUInt32(b, 51);
        int off = 63 + numRidx * 12;
        var raw = new List<(int type, int num, int varOff, int flags, int fixOff, int size)>();
        for (int i = 0; i < numCols; i++)
        {
            raw.Add((b[off], BitConverter.ToUInt16(b, off + 5), BitConverter.ToUInt16(b, off + 7), b[off + 15], BitConverter.ToUInt16(b, off + 21), BitConverter.ToUInt16(b, off + 23)));
            off += 25;
        }
        var cols = new List<Col>();
        foreach (var c in raw)
        {
            int ln = BitConverter.ToUInt16(b, off); off += 2;
            string name = Encoding.Unicode.GetString(b, off, ln); off += ln;
            cols.Add(new Col(c.type, c.num, c.varOff, c.flags, c.fixOff, c.size, name));
        }
        return cols.OrderBy(c => c.num).ToList();
    }

    List<int> PagesFor(int tdefPg)
    {
        if (pagesByTdef == null)
        {
            pagesByTdef = new();
            for (int n = 1; n < npages; n++)
            {
                int o = n * PG;
                if (d[o] == 1 && d[o + 1] == 1) { int t = (int)U32(o + 4); if (!pagesByTdef.TryGetValue(t, out var l)) pagesByTdef[t] = l = new(); l.Add(n); }
            }
        }
        return pagesByTdef.TryGetValue(tdefPg, out var x) ? x : new();
    }

    public IEnumerable<Dictionary<string, object>> Rows(int tdefPg)
    {
        var cols = Tdef(tdefPg);
        foreach (int n in PagesFor(tdefPg))
        {
            int p = n * PG; int nrows = U16(p + 12); int prevEnd = PG;
            for (int i = 0; i < nrows; i++)
            {
                int raw = U16(p + 14 + i * 2); int start = raw & 0x1FFF; int end = prevEnd; prevEnd = start;
                if ((raw & 0x8000) != 0 || (raw & 0x4000) != 0)
                {
                    if ((raw & 0x4000) != 0 && (raw & 0x8000) == 0) { var r = Overflow(p, start); if (r != null) { Dictionary<string, object> row = null; try { row = Crack(r, cols); } catch { } if (row != null) yield return row; } }
                    continue;
                }
                if (end <= start) continue;
                Dictionary<string, object> rr = null;
                try { rr = Crack(d.AsSpan(p + start, end - start).ToArray(), cols); } catch { }
                if (rr != null) yield return rr;
            }
        }
    }

    byte[] Overflow(int p, int start)
    {
        int rnum = d[p + start]; int pg = d[p + start + 1] | (d[p + start + 2] << 8) | (d[p + start + 3] << 16);
        int q = pg * PG; if (q + PG > d.Length || d[q] != 1) return null;
        int nrows = U16(q + 12); if (rnum >= nrows) return null;
        int s = U16(q + 14 + rnum * 2) & 0x1FFF; int e = rnum == 0 ? PG : U16(q + 14 + (rnum - 1) * 2) & 0x1FFF;
        return e > s ? d.AsSpan(q + s, e - s).ToArray() : null;
    }

    Dictionary<string, object> Crack(byte[] r, List<Col> cols)
    {
        int L = r.Length; int ncols = BitConverter.ToUInt16(r, 0); int bms = (ncols + 7) / 8;
        int nm = L - bms;
        // the variable-length offset table is only meaningful when the table has variable-length columns
        int nvar = cols.Any(c => (c.flags & 1) == 0) ? BitConverter.ToUInt16(r, L - bms - 2) : 0;
        if (L - bms - 4 - nvar * 2 < 0) nvar = 0;
        var voffs = new int[nvar + 1]; for (int j = 0; j <= nvar && nvar > 0; j++) voffs[j] = BitConverter.ToUInt16(r, L - bms - 4 - j * 2);
        var outD = new Dictionary<string, object>();
        foreach (var c in cols)
        {
            int k = c.num; bool present = k < ncols && ((r[nm + k / 8] >> (k % 8)) & 1) != 0;
            if (c.type == 1) { outD[c.name] = present; continue; }
            if (!present) { outD[c.name] = null; continue; }
            if ((c.flags & 1) != 0) { int o = 2 + c.fixOff; outD[c.name] = Fixed(c.type, r, o, c.size); }
            else
            {
                int j = c.varOff; if (j >= nvar) { outD[c.name] = null; continue; }
                int a = voffs[j], b = voffs[j + 1]; if (b < a || b > L) { outD[c.name] = null; continue; }
                var v = r.AsSpan(a, b - a).ToArray();
                outD[c.name] = c.type == 10 ? Text(v) : c.type == 12 ? Memo(v) : null;
            }
        }
        return outD;
    }

    static object Fixed(int t, byte[] r, int o, int size) => t switch
    {
        2 => (double)r[o],
        3 => (double)BitConverter.ToInt16(r, o),
        4 => (double)BitConverter.ToInt32(r, o),
        5 => BitConverter.ToInt64(r, o) / 10000.0,
        6 => (double)BitConverter.ToSingle(r, o),
        7 or 8 => BitConverter.ToDouble(r, o),
        _ => null
    };

    static string Text(byte[] v)
    {
        if (v.Length >= 2 && v[0] == 0xFF && v[1] == 0xFE)
        {
            var sb = new StringBuilder(); bool comp = true; int i = 2;
            while (i < v.Length)
            {
                if (v[i] == 0) { comp = !comp; i++; continue; }
                if (comp) { sb.Append((char)v[i]); i++; }
                else { if (i + 1 < v.Length) sb.Append(Encoding.Unicode.GetString(v, i, 2)); i += 2; }
            }
            return sb.ToString();
        }
        return Encoding.Unicode.GetString(v, 0, v.Length - v.Length % 2);
    }

    string Memo(byte[] v)
    {
        if (v.Length < 12) return null;
        uint ln0 = BitConverter.ToUInt32(v, 0); uint flag = ln0 & 0xC0000000; int ln = (int)(ln0 & 0x3FFFFFFF);
        if (flag == 0x80000000) return Text(v.AsSpan(12, Math.Min(ln, v.Length - 12)).ToArray());
        uint ptr = BitConverter.ToUInt32(v, 4); int rnum = (int)(ptr & 0xFF); int pg = (int)(ptr >> 8);
        var data = new List<byte>();
        while (pg != 0 && data.Count < ln + 8)
        {
            int q = pg * PG; if (q + PG > d.Length) break;
            int nrows = U16(q + 12); if (rnum >= nrows) break;
            int s = U16(q + 14 + rnum * 2) & 0x1FFF; int e = rnum == 0 ? PG : U16(q + 14 + (rnum - 1) * 2) & 0x1FFF;
            if (e <= s) break;
            var chunk = d.AsSpan(q + s, e - s).ToArray();
            if (flag == 0x40000000) { data.AddRange(chunk); break; }
            uint nxt = BitConverter.ToUInt32(chunk, 0); data.AddRange(chunk.Skip(4));
            rnum = (int)(nxt & 0xFF); pg = (int)(nxt >> 8);
        }
        return Text(data.Take(ln).ToArray());
    }

    public Dictionary<string, int> Tables()
    {
        var outD = new Dictionary<string, int>();
        foreach (var r in Rows(2))
            if (r.TryGetValue("Type", out var t) && t is double td && td == 1 && r.TryGetValue("Name", out var n) && n is string s && !s.StartsWith("MSys") && r["Id"] is double id)
                outD[s] = (int)((long)id & 0x00FFFFFF);
        return outD;
    }
}
