"""Build the game's built-in picture pack from a TEW picture pack (e.g. SAMPP) and data/world.json.
Usage: python3 scripts/build_pack.py path/to/SAMPP.zip native/SquaredCircle.App/DefaultPics.zip
Only images the world uses are kept, under p/ (people) l/ (logos) b/ (belts) s/ (stables) n/ (banners) e/ (event logos)."""
import json, re, sys, zipfile
src, out = sys.argv[1], sys.argv[2]
d = json.load(open('data/world.json'))
need = {'p': set(), 'l': set(), 'b': set(), 's': set(), 'n': set()}
add = lambda k, n: n and need[k].add(n.lower())
for w in d['w'] + d.get('legends', []) + d.get('staff', []): add('p', w.get('pic'))
ev = set()
for c in d['cos']:
    add('l', c.get('logo')); add('n', c.get('logo'))
    if c.get('dojo'): add('l', c['dojo'].get('logo'))
    sh = c['short']
    names = [s['name'] for s in c['shows']]
    if c.get('ppv'): names += c['ppv'].get('names', []) + [x for v in c['ppv'].get('byMonth', {}).values() for x in v]
    for n in names: ev.add(n.lower()); ev.add((sh + ' ' + n).lower())
for t in d['titles'] + d.get('tourneys', []): add('b', t.get('pic'))
for t in d.get('tourneys', []): ev.add(t['card'].lower())
for s in d['stables']:
    if len(s) > 3: add('s', s[3])
FOLD = {'people': 'p', 'logos': 'l', 'belts': 'b', 'stables': 's', 'banners': 'n', 'events': 'e', 'tv': 'e'}
z = zipfile.ZipFile(src); o = zipfile.ZipFile(out, 'w', zipfile.ZIP_STORED)
done = set(); size = 0
for info in z.infolist():
    p = info.filename.split('/')
    if len(p) < 3 or not p[-1] or p[-2].lower() not in FOLD: continue
    k = FOLD[p[-2].lower()]; f = p[-1]
    if k == 'e':
        base = re.sub(r'\.(jpg|jpeg|gif|png)$', '', f.lower())
        if base not in ev: continue
        name = base + f[f.rfind('.'):].lower()
    else:
        if f.lower() not in need[k]: continue
        name = f
    key = k + '/' + name.lower()
    if key in done: continue
    done.add(key); data = z.read(info)
    if k == 'p':  # 150x150 photos: JPEG is far smaller than GIF (the game sniffs the format, so the file name stays)
        try:
            from PIL import Image; import io
            b = io.BytesIO(); Image.open(io.BytesIO(data)).convert('RGB').save(b, 'JPEG', quality=86, optimize=True)
            if len(b.getvalue()) < len(data): data = b.getvalue()
        except Exception: pass
    size += len(data)
    o.writestr(k + '/' + name, data)
o.close()
print(len(done), 'images', round(size / 1e6, 1), 'MB')
