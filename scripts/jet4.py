"""Minimal read-only Jet4 (.mdb) reader: table definitions + rows (text, numbers, memo)."""
import struct, sys

PG = 4096

class Jet4:
    def __init__(self, path):
        self.d = open(path, 'rb').read()
        self.npages = len(self.d) // PG
        self._pages_by_tdef = None

    def page(self, n):
        return self.d[n * PG:(n + 1) * PG]

    # ---------- table definition ----------
    def tdef(self, pg):
        p = self.page(pg)
        assert p[0] == 2, f'page {pg} is not a TDEF'
        buf = bytearray(p)
        nxt = struct.unpack_from('<I', p, 4)[0]
        while nxt:
            q = self.page(nxt)
            buf += q[8:]
            nxt = struct.unpack_from('<I', q, 4)[0]
        b = bytes(buf)
        num_rows = struct.unpack_from('<I', b, 16)[0]
        num_var = struct.unpack_from('<H', b, 43)[0]
        num_cols = struct.unpack_from('<H', b, 45)[0]
        num_idx = struct.unpack_from('<I', b, 47)[0]
        num_ridx = struct.unpack_from('<I', b, 51)[0]
        off = 63 + num_ridx * 12
        cols = []
        for i in range(num_cols):
            c = b[off:off + 25]
            cols.append(dict(type=c[0], num=struct.unpack_from('<H', c, 5)[0], var_off=struct.unpack_from('<H', c, 7)[0],
                             flags=c[15], fix_off=struct.unpack_from('<H', c, 21)[0], size=struct.unpack_from('<H', c, 23)[0]))
            off += 25
        for c in cols:
            ln = struct.unpack_from('<H', b, off)[0]; off += 2
            c['name'] = b[off:off + ln].decode('utf-16-le'); off += ln
        cols.sort(key=lambda c: c['num'])
        return dict(rows=num_rows, cols=cols)

    # ---------- data pages ----------
    def pages_for(self, tdef_pg):
        if self._pages_by_tdef is None:
            m = {}
            for n in range(1, self.npages):
                p = self.d[n * PG:n * PG + 8]
                if p[0] == 1 and p[1] == 1:
                    m.setdefault(struct.unpack_from('<I', p, 4)[0], []).append(n)
            self._pages_by_tdef = m
        return self._pages_by_tdef.get(tdef_pg, [])

    def rows(self, tdef_pg):
        td = self.tdef(tdef_pg)
        cols = td['cols']
        for n in self.pages_for(tdef_pg):
            p = self.page(n)
            nrows = struct.unpack_from('<H', p, 12)[0]
            prev_end = PG
            for i in range(nrows):
                raw = struct.unpack_from('<H', p, 14 + i * 2)[0]
                start = raw & 0x1FFF
                end = prev_end
                prev_end = start
                if raw & 0x8000 or raw & 0x4000:   # deleted or overflow pointer
                    if raw & 0x4000 and not raw & 0x8000:
                        r = self._overflow(p, start)
                        if r: yield self._crack(r, cols)
                    continue
                if end <= start: continue
                try:
                    yield self._crack(p[start:end], cols)
                except Exception:
                    pass

    def _overflow(self, p, start):
        rnum = p[start]; pg = struct.unpack_from('<I', p[start:start + 4] + b'\0', 1)[0] & 0xFFFFFF
        q = self.page(pg)
        if q[0] != 1: return None
        nrows = struct.unpack_from('<H', q, 12)[0]
        if rnum >= nrows: return None
        s = struct.unpack_from('<H', q, 14 + rnum * 2)[0] & 0x1FFF
        e = PG if rnum == 0 else struct.unpack_from('<H', q, 14 + (rnum - 1) * 2)[0] & 0x1FFF
        return q[s:e]

    def _crack(self, r, cols):
        L = len(r)
        ncols = struct.unpack_from('<H', r, 0)[0]
        bms = (ncols + 7) // 8
        nullmask = r[L - bms:]
        nvar = struct.unpack_from('<H', r, L - bms - 2)[0]
        voffs = [struct.unpack_from('<H', r, L - bms - 4 - j * 2)[0] for j in range(nvar + 1)]
        out = {}
        for c in cols:
            k = c['num']
            present = k < ncols and (nullmask[k // 8] >> (k % 8)) & 1
            t = c['type']
            if t == 1: out[c['name']] = bool(present); continue
            if not present: out[c['name']] = None; continue
            if c['flags'] & 1:  # fixed
                o = 2 + c['fix_off']
                v = r[o:o + c['size']]
                out[c['name']] = self._fixed(t, v)
            else:
                j = c['var_off']
                if j >= nvar: out[c['name']] = None; continue
                v = r[voffs[j]:voffs[j + 1]]
                out[c['name']] = self._var(t, v)
        return out

    def _fixed(self, t, v):
        if t == 2: return v[0]
        if t == 3: return struct.unpack('<h', v[:2])[0]
        if t == 4: return struct.unpack('<i', v[:4])[0]
        if t == 5: return struct.unpack('<q', v[:8])[0] / 10000
        if t == 6: return struct.unpack('<f', v[:4])[0]
        if t in (7, 8): return struct.unpack('<d', v[:8])[0]
        return v

    def _text(self, v):
        if v[:2] == b'\xff\xfe':
            out, comp, i = [], True, 2
            while i < len(v):
                if v[i] == 0: comp = not comp; i += 1; continue
                if comp: out.append(chr(v[i])); i += 1
                else: out.append(v[i:i + 2].decode('utf-16-le', 'replace')); i += 2
            return ''.join(out)
        return v.decode('utf-16-le', 'replace')

    def _var(self, t, v):
        if t == 10: return self._text(v)
        if t == 12: return self._memo(v)
        return v

    def _memo(self, v):
        if len(v) < 12: return None
        ln = struct.unpack_from('<I', v, 0)[0]
        flag, ln = ln & 0xC0000000, ln & 0x3FFFFFFF
        if flag == 0x80000000: return self._text(v[12:12 + ln])
        ptr = struct.unpack_from('<I', v, 4)[0]
        rnum, pg = ptr & 0xFF, ptr >> 8
        data = b''
        while pg and len(data) < ln + 8:
            q = self.page(pg)
            nrows = struct.unpack_from('<H', q, 12)[0]
            if rnum >= nrows: break
            s = struct.unpack_from('<H', q, 14 + rnum * 2)[0] & 0x1FFF
            e = PG if rnum == 0 else struct.unpack_from('<H', q, 14 + (rnum - 1) * 2)[0] & 0x1FFF
            chunk = q[s:e]
            if flag == 0x40000000: data += chunk; break
            nxt = struct.unpack_from('<I', chunk, 0)[0]
            data += chunk[4:]
            rnum, pg = nxt & 0xFF, nxt >> 8
        return self._text(data[:ln])

    def tables(self):
        out = {}
        for r in self.rows(2):
            if r.get('Type') == 1 and r.get('Name') and not r['Name'].startswith('MSys'):
                out[r['Name']] = r['Id'] & 0x00FFFFFF
        return out


if __name__ == '__main__':
    db = Jet4(sys.argv[1])
    for name, pg in sorted(db.tables().items()):
        td = db.tdef(pg)
        print(f"{name:32} rows={td['rows']:6}  cols={len(td['cols'])}")
