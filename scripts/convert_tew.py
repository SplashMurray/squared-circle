"""Convert a TEW IX real-world database (e.g. Real World Chronicles) into The Squared Circle world.json."""
import json, math, sys, datetime
from collections import defaultdict, Counter
from jet4 import Jet4

SRC = sys.argv[1] if len(sys.argv) > 1 else 'RWC August 2026/TEW9.mdb'
OUT = sys.argv[2] if len(sys.argv) > 2 else 'world.json'
db = Jet4(SRC); T = db.tables()
R = lambda t: list(db.rows(T[t]))
OLE = lambda y, m, d: (datetime.date(y, m, d) - datetime.date(1899, 12, 30)).days
GAME_DAY = OLE(2026, 12, 7)
NONE = -85464

RK = ['NA', 'UK', 'EU', 'JP', 'MX', 'OZ']
# TEW region index -> (group, weight)
GROUP = {}
for i in range(1, 10): GROUP[i] = ('NA', 1.0)
GROUP[10] = ('NA', 0.2); GROUP[11] = ('NA', 0.15)
for i in range(12, 19): GROUP[i] = ('NA', 0.35)
for i in range(19, 25): GROUP[i] = ('MX', 1.0)
GROUP[23] = ('MX', 1.6)
for i, w in zip(range(25, 31), [1, 1.1, 0.6, 1.4, 0.5, 0.4]): GROUP[i] = ('UK', w)
for i, w in zip(range(31, 39), [0.6, 2.2, 1, 1.5, 0.5, 0.3, 0.8, 0.4]): GROUP[i] = ('JP', w)
for i, w in zip(range(39, 47), [1, 0.9, 0.9, 0.4, 1.3, 0.6, 0.8, 0.5]): GROUP[i] = ('EU', w)
for i, w in zip(range(47, 54), [1.3, 0.9, 0.5, 1.2, 0.6, 0.2, 0.6]): GROUP[i] = ('OZ', w)
REGNAME = {1: 'Great Lakes', 2: 'Mid-Atlantic', 3: 'Mid-South', 4: 'Midwest', 5: 'New England', 6: 'Pacific Northwest', 7: 'Southeast', 8: 'Southwest', 9: 'Tri-State',
           10: 'Puerto Rico', 11: 'Hawaii', 12: 'Maritimes', 13: 'Québec', 14: 'Ontario', 15: 'Alberta', 16: 'Saskatchewan', 17: 'Manitoba', 18: 'British Columbia',
           19: 'Northeast Mexico', 20: 'Northwest Mexico', 21: 'Southeast Mexico', 22: 'Southern Mexico', 23: 'Central Mexico', 24: 'Western Mexico',
           25: 'Midlands', 26: 'Northern England', 27: 'Scotland', 28: 'Southern England', 29: 'Ireland', 30: 'Wales',
           31: 'Tohoku', 32: 'Kanto', 33: 'Chubu', 34: 'Kansai', 35: 'Chugoku', 36: 'Shikoku', 37: 'Kyushu', 38: 'Hokkaido',
           39: 'France & Benelux', 40: 'Iberia', 41: 'Southern Europe', 42: 'Balkans', 43: 'Germany & Alps', 44: 'Scandinavia', 45: 'Central Europe', 46: 'Eastern Europe',
           47: 'New South Wales', 48: 'Queensland', 49: 'South Australia', 50: 'Victoria', 51: 'Western Australia', 52: 'Tasmania', 53: 'New Zealand', 54: 'India', 55: 'India', 56: 'India', 57: 'Middle East'}
NAT = {1: 'USA', 2: 'JPN', 3: 'CAN', 4: 'MEX', 5: 'ENG', 6: 'SCO', 7: 'WAL', 8: 'IRL', 9: 'CHN', 10: 'AUS', 11: 'NZL', 12: 'RSA', 13: 'BRA', 14: 'ESP', 16: 'GUM', 17: 'PUR', 18: 'PHI',
       19: 'FRA', 20: 'ITA', 21: 'NED', 22: 'GER', 23: 'AUT', 24: 'SUI', 25: 'RUS', 26: 'ESP', 29: 'PHI', 31: 'KOR', 34: 'TUR', 35: 'NGA', 37: 'UKR', 39: 'BUL', 40: 'CHI',
       48: 'NGA', 50: 'BLR', 54: 'HUN', 55: 'IND', 56: 'ISR', 69: 'TGA', 74: 'POR', 75: 'ITA', 81: 'DOM', 95: 'GHA', 112: 'SRB', 123: 'NIR', 167: 'SEN', 200: 'HKG', 60: 'CAN', 62: 'BEL', 61: 'CZE'}
NATREG = {'USA': 'NA', 'CAN': 'NA', 'PUR': 'NA', 'GUM': 'NA', 'DOM': 'NA', 'GHA': 'NA', 'NGA': 'NA', 'SEN': 'NA', 'JPN': 'JP', 'CHN': 'JP', 'KOR': 'JP', 'HKG': 'JP', 'PHI': 'JP',
          'MEX': 'MX', 'CHI': 'MX', 'BRA': 'MX', 'ENG': 'UK', 'SCO': 'UK', 'WAL': 'UK', 'IRL': 'UK', 'NIR': 'UK', 'AUS': 'OZ', 'NZL': 'OZ', 'TGA': 'OZ', 'IND': 'NA', 'RSA': 'UK'}

def pop(x):  # TEW popularity (0-100, lower-skewed) -> game scale
    return round(min(100, 100 * (max(0, x) / 95) ** 0.7), 1) if x > 0 else 0.5

def groupavg(row):
    acc = defaultdict(float); wt = defaultdict(float)
    for i in range(1, 54):
        g, w = GROUP[i]; acc[g] += row['Over%d' % i] * w; wt[g] += w
    return {g: pop(acc[g] / wt[g]) for g in RK}

# ---------------- promotions ----------------
feds = {f['UID']: f for f in R('tblFed')}
fover = {r['FedUID']: r for r in R('tblFedOver')}
contracts = R('tblContract')
cnt = Counter(c['FedUID'] for c in contracts if c['Position_Wrestler'] or c['Position_Occasional'])
REVIVE = {29: dict(nat=('SCO',), every=2, majors=['ICW Square Go!', "ICW Shug's Hoose Party", 'ICW Barramania', 'ICW Fear & Loathing'],
                  names=['Mark Coffey', 'Wolfgang', 'BT Gunn', 'Kez Evans', 'Jason Reed', 'Stevie Boy', 'Myles Kayman', 'Colton Davis', 'Brody Turnbull', 'Jake Lawless', 'Angel Hayze', 'Molly Spartan', 'Lewis Girvan', 'Leyton Buzzard', 'Kasey Owens'],
                  titles=[('ICW World Heavyweight Championship', 'M', False, 1), ('ICW Zero-G Championship', 'M', False, 2), ("ICW Women's World Championship", 'F', False, 1), ('ICW Tag Team Championships', 'M', True, 2)]),
          41: dict(nat=('IRL', 'NIR'), every=4, majors=['OTT ScrapperMania', 'OTT Anniversary Supershow', 'OTT WrestleRama'],
                  names=['LJ Cleary', 'Charlie Sterling', 'Big Damo', 'Session Moth Martina', 'Jordan Devlin', 'Sean Guinness', 'Debbie Keitel', 'Rory Coyle'],
                  titles=[('OTT World Championship', 'M', False, 1), ("OTT Women's Championship", 'F', False, 1), ('OTT Tag Team Championships', 'M', True, 2)])}
for u in REVIVE: cnt[u] = max(cnt[u], 12)
active = {u: f for u, f in feds.items() if (u in REVIVE or (f['CompanyOpening'] <= OLE(2026, 8, 1) and (f['CompanyClosing'] in (NONE, 0) or f['CompanyClosing'] > GAME_DAY))) and cnt[u] >= 4 and 1 <= f['Based_In'] <= 53}
used_ids = set()
def mkid(f):
    base = ''.join(ch for ch in f['Initials'].upper() if ch.isalnum())[:8] or 'FED%d' % f['UID']
    i, k = base, 2
    while i in used_ids: i = base + str(k); k += 1
    used_ids.add(i); return i
FID = {u: mkid(f) for u, f in sorted(active.items(), key=lambda x: -x[1]['Prestige'])}

bc = {b['UID']: b for b in R('tblBroadcaster')}
tvs = {t['UID']: t for t in R('tblTV')}
GRP_IDX = {g: [i for i in range(1, 54) if GROUP[i][0] == g] for g in RK}
def slot_level(b, g):
    idx = GRP_IDX[g]
    shown = [b.get('Shown%d' % i, 0) for i in idx]
    cover = sum(1 for s in shown if s > 0) / len(idx)
    if cover < 0.5: return 0
    s = max(shown); t = b['BroadcastType']; size = b['BroadcasterSize']
    if t == 11: return 1                      # YouTube
    if t in (9, 10, 12):                      # streaming / PPV platforms
        return 5 if size >= 7 else 3 if size >= 5 else 2 if s >= 2 else 1
    return 4 if (s >= 5 or size >= 5) else 3 if (s >= 3 or size >= 4) else 2 if s >= 2 else 1
fed_slots = defaultdict(list)
for s in R('tblBroadcasterSlot'):
    if s['FedUID'] in active and s['BroadcasterUID'] in bc and bc[s['BroadcasterUID']]['Active']: fed_slots[s['FedUID']].append(s)

cards = defaultdict(list)
for c in R('tblCard'):
    if c['Fed'] in active and not c['Dormant'] and c['Schedule'] in (3, 4): cards[c['Fed']].append(c)

def demand(rp, mult=1.0): return 60 * math.exp(rp / 14.5) * mult
VENUES = [150, 300, 600, 1200, 2500, 5000, 10000, 17000, 45000, 80000]
def venue(d): return next((v for v in VENUES if v >= d), VENUES[-1])

dept = {d['FedUID']: d for d in R('tblFedDept')}
BRANDS = defaultdict(dict)
for b in R('tblFedBrand'):
    if b['FedUID'] in active: BRANDS[b['FedUID']][b['Brand']] = dict(n=b['Name'], logo=b['Logo'])
DOJOS = {}
for d in R('tblDojo'):
    if d['Active'] and d['Owner'] in active and (d['DojoClosing'] in (NONE, 0) or d['DojoClosing'] > GAME_DAY):
        o = DOJOS.get(d['Owner'])
        if not o or d['Training'] > o['q']: DOJOS[d['Owner']] = dict(name=d['Name'], q=d['Training'], fac=d['Facilities'], logo=d['Logo'], g={1: 'M', 5: 'F'}.get(d['Gender'], 'X'))
cos = []
for u, f in active.items():
    home = GROUP[f['Based_In']][0]
    rp = groupavg(fover[u])
    rp[home] = max(rp[home], 3)
    lv = {g: 0 for g in RK}
    for s in fed_slots[u]:
        for g in RK: lv[g] = max(lv[g], slot_level(bc[s['BroadcasterUID']], g))
    homeL = lv[home]
    dist = min(2, homeL) if homeL else (1 if f['Prestige'] >= 15 else 0)
    shows = []
    for t in tvs.values():
        if t['Fed'] != u or t['Dormant'] or t['B_Show']: continue
        L = 0
        for s in fed_slots[u]:
            if s['TVShow'] == t['UID']: L = max(L, slot_level(bc[s['BroadcasterUID']], home))
        L = L or max(1, min(homeL, 2))
        shows.append(dict(name=t['Name'], dow=t['Showday'] % 7, every=1, off=0, lvl=L, cap=venue(demand(rp[home]) * 0.9), len=max(60, t['Length'] * 30), **({'brand': t['Brand']} if t['Brand'] in BRANDS[u] else {})))
    cl = cards[u]
    majors = [c for c in cl if c['Importance'] >= 40] or sorted(cl, key=lambda c: -c['Importance'])[:4]
    minors = [c for c in cl if c not in majors]
    by_month = defaultdict(list)
    for c in sorted(majors, key=lambda c: (c['EventLockMonth'], c['NextEventDate'])): by_month[str(max(1, min(12, c['EventLockMonth'])))].append(c['Name'])
    ppv = None
    if u in REVIVE:
        majors = [dict(Name=n, EventLockMonth=3 * i + 2, NextEventDate=0, Length=6, Importance=60) for i, n in enumerate(REVIVE[u]['majors'])]
        by_month = defaultdict(list); [by_month[str(m['EventLockMonth'])].append(m['Name']) for m in majors]
        rp[home] = max(rp[home], 30)
    if majors:
        every = max(4, min(13, round(52 / max(1, len(majors)))))
        a_tier = [c['Name'] for c in majors if c.get('Importance', 0) >= 70]
        ppv = dict(a=a_tier, dow=0 if home != 'MX' else 5, every=every, off=len(cos) % every, lvl=max(homeL, dist), cap=venue(demand(rp[home], 2.2)), len=max(120, max(c['Length'] for c in majors) * 30),
                   names=[c['Name'] for c in sorted(majors, key=lambda c: c['EventLockMonth'])], byMonth=by_month)
    if not shows:
        n = len(minors) + len(majors)
        every = REVIVE[u]['every'] if u in REVIVE else 1 if n >= 40 else 2 if n >= 18 else 4
        shows.append(dict(name=(f['Initials'] + ' Live')[:40], dow=6, every=every, off=0, lvl=max(dist, homeL), cap=venue(demand(rp[home]) * 0.9), len=120))
    intl = {g: min(l, 4) for g, l in lv.items() if g != home and l >= 2}
    cos.append(dict(id=FID[u], uid=u, name=f['Name'], short=f['Initials'][:10], home=home, base=(f['GeogTag1'] or REGNAME.get(f['Based_In'], '')), region=REGNAME.get(f['Based_In'], ''),
                    money=round(f['Money'] / 1000, 1), prestige=f['Prestige'], rp=rp, shows=shows, ppv=ppv, dist=dist, intl=intl, logo=f['Logo'], ppa=homeL < 3,
                    target=max(10, min(80, cnt[u])),
                    **({'brands': {str(k): v for k, v in BRANDS[u].items()}} if len(BRANDS[u]) >= 2 else {}), **({'dojo': DOJOS[u]} if u in DOJOS else {})))

# ---------------- wrestlers ----------------
W = {w['UID']: w for w in R('tblWorker')}
S = {s['WorkerUID']: s for s in R('tblWorkerSkill')}
O = {o['WorkerUID']: o for o in R('tblWorkerOver')}
byw = defaultdict(list)
for c in contracts:
    if c['FedUID'] in active and (c['Position_Wrestler'] or c['Position_Occasional']): byw[c['WorkerUID']].append(c)

def a20(v): return max(1, min(20, round((v or 0) / 5)))
def style(s, nat):
    vals = dict(B=s['Brawl'], H=s['Air'], T=s['Technical'], P=s['Power'])
    top = max(vals, key=vals.get)
    if s['Charisma'] + s['Mic'] > 2 * vals[top] + 25: return 'E'
    if top == 'H' and nat in ('MEX', 'PUR', 'CHI'): return 'L'
    if top in ('T', 'B') and nat == 'JPN' and s['Puroresu'] >= 60: return 'S'
    if sorted(vals.values())[-2] >= vals[top] - 4 and min(vals.values()) >= 45: return 'A'
    return top

wout, WIDX = [], {}
for u, w in W.items():
    if w['Dead'] or w['Retired'] or not w['Active']: continue
    cs = byw.get(u, [])
    if not (w['Position_Wrestler'] or w['Position_Occasional'] or cs): continue
    if u not in S or u not in O: continue
    s = S[u]
    nat = NAT.get(w['Nationality'], 'INT')
    cs = sorted(cs, key=lambda c: (c['WrittenContract'], c['ExclusiveContract'], active[c['FedUID']]['Prestige']), reverse=True)
    prim = cs[0] if cs else None
    bd = w['Birthday']
    age = int((GAME_DAY - bd) / 365.25) if bd and bd > 0 else 30
    if age < 16 or age > 75: age = 30
    rp = groupavg(O[u])
    wk = round(prim['Daysleft'] * 4.33) if prim and prim['WrittenContract'] and prim['Daysleft'] > 0 else -1
    rec = dict(n=(prim['Name'] if prim and prim['Name'] else w['Name']), g='F' if w['Gender'] == 5 else 'M', age=age, nat=nat, home=NATREG.get(nat, 'EU'),
               st=style(s, nat), rp=[rp[g] for g in RK],
               a=[a20(s['Brawl']), a20(s['Technical']), a20(s['Air']), a20(s['Power']), a20(s['Psych']), a20(s['Safety']), a20(s['Charisma']), a20(s['Mic']), a20(s['Act']), a20(s['Looks']), a20(s['Star']), a20(s['Stamina']), a20(s['Tough']), a20(s['Athletic'])],
               co=FID[prim['FedUID']] if prim else 'FA', alt=[FID[c['FedUID']] for c in cs[1:] if FID[c['FedUID']] != (FID[prim['FedUID']] if prim else None)],
               ppa=not (prim and prim['WrittenContract']), wk=wk, al='F' if (prim['Face'] if prim else True) else 'H',
               pic=(prim['Picture'] if prim and prim['Picture'] else w['Picture']) or '', occ=bool(not w['Position_Wrestler'] and w['Position_Occasional']),
               rsp=a20(s['Respect']), **({'ra': w['Age_Retires']} if w['Age_Retires'] else {}), **({'deb': (datetime.date(1899, 12, 30) + datetime.timedelta(days=int(w['DebutDate']))).year} if w['DebutDate'] and w['DebutDate'] > 0 else {}), **({'br': prim['Brand']} if prim and len(BRANDS[prim['FedUID']]) >= 2 and prim['Brand'] in BRANDS[prim['FedUID']] else {}),
               gim=[(prim['PlasterCaster_Gimmick'] or '') if prim else '', (prim['PlasterCaster_Rating'] * 16 if prim and prim['PlasterCaster_Rating'] and prim['PlasterCaster_Rating'] > 0 else 45)], mgrUID=(prim['Manager'] if prim else 0))
    if rec['n'] in ('', None): continue
    WIDX[u] = len(wout); wout.append(rec)

# ---------------- managers ----------------
allc = defaultdict(list)
for c in contracts:
    if c['FedUID'] in active: allc[c['WorkerUID']].append(c)
for r in list(wout):
    mu = r.pop('mgrUID', 0)
    if not mu or mu not in W or W[mu]['Dead'] or W[mu]['Retired']: continue
    if mu not in WIDX and mu in S and mu in O:
        mw = W[mu]; ms = S[mu]; nat = NAT.get(mw['Nationality'], 'INT'); rp = groupavg(O[mu])
        mc = next((c for c in allc.get(mu, []) if FID.get(c['FedUID']) == r['co']), None)
        bd = mw['Birthday']; age = int((GAME_DAY - bd) / 365.25) if bd and bd > 0 else 35
        WIDX[mu] = len(wout)
        wout.append(dict(n=(mc['Name'] if mc and mc['Name'] else mw['Name']), g='F' if mw['Gender'] == 5 else 'M', age=age if 16 <= age <= 85 else 35, nat=nat, home=NATREG.get(nat, 'EU'), st='E', rp=[rp[g] for g in RK],
             a=[a20(ms['Brawl']), a20(ms['Technical']), a20(ms['Air']), a20(ms['Power']), a20(ms['Psych']), a20(ms['Safety']), a20(ms['Charisma']), a20(ms['Mic']), a20(ms['Act']), a20(ms['Looks']), a20(ms['Star']), a20(ms['Stamina']), a20(ms['Tough']), a20(ms['Athletic'])],
             co=r['co'], alt=[], ppa=True, wk=-1, al=r['al'], pic=(mc['Picture'] if mc and mc['Picture'] else mw['Picture']) or '', occ=True, nw=True, gim=['Manager', 60]))
    if mu in WIDX: r['mgr'] = WIDX[mu]

# ---------------- revived promotions: attach rosters ----------------
byname = {}
for i, r in enumerate(wout): byname.setdefault(r['n'], i)
for u, rv in REVIVE.items():
    fid = FID[u]; picked = []
    for nm in rv['names']:
        i = byname.get(nm)
        if i is not None: picked.append(i)
    natpool = sorted([i for i, r in enumerate(wout) if r['nat'] in rv['nat'] and r['co'] == 'FA' and not r['occ'] and 18 <= r['age'] <= 45], key=lambda i: -wout[i]['rp'][1])
    for i in natpool:
        if len(picked) >= 20: break
        if i not in picked: picked.append(i)
    for i in picked:
        r = wout[i]
        if r['co'] == 'FA': r['co'] = fid; r['ppa'] = True; r['wk'] = -1
        elif fid not in r['alt'] and r['co'] != fid and r['ppa']: r['alt'].append(fid)
    print('revived', fid, len(picked), [wout[i]['n'] for i in picked][:12])

# ---------------- titles ----------------
titles = []
belts = [b for b in R('tblBelt') if b['Active'] and b['Fed'] in active and not b['Achievement'] and not b['AnnualTitle'] and b['Style'] in (1, 2, 3)]
byfed = defaultdict(list)
for b in belts: byfed[b['Fed']].append(b)
for u, bl in byfed.items():
    for g in (1, 2, 0):
        sing = sorted([b for b in bl if b['BeltGender'] == g and b['Style'] == 1], key=lambda b: -b['Prestige'])
        for k, b in enumerate(sing + [b for b in bl if b['BeltGender'] == g and b['Style'] in (2, 3)]):
            hs = [WIDX[b['Holder%d' % i]] for i in (1, 2, 3) if b['Holder%d' % i] in WIDX][:b['Style']]
            if b['Style'] == 1: hs = hs[:1]
            titles.append(dict(co=FID[u], name=b['Name'] if 'Champion' in b['Name'] else b['Name'] + (' Championship' if b['Style'] == 1 else ' Championships'),
                               div='F' if g == 2 else 'M', tag=b['Style'] >= 2, size=b['Style'], tier=1 if (b['Style'] == 1 and (k == 0 or b['Prestige'] >= 0.85 * sing[0]['Prestige'])) else 2, prestige=max(10, b['Prestige']), holder=hs, buid=b['UID'],
                               since=int(GAME_DAY - b['BeltCaptured']) if b['BeltCaptured'] and b['BeltCaptured'] > 0 else 60, pic=b['Picture']))

for u, rv in REVIVE.items():
    for nm, div, tag, tier in rv['titles']:
        titles.append(dict(co=FID[u], name=nm, div=div, tag=tag, tier=tier, prestige=35 if tier == 1 else 25, holder=[], since=0, pic=''))

# ---------------- tournaments (annual events) ----------------
cardsAll = {c['UID']: c for c in R('tblCard')}
LEAGUE = ('G1', 'Carnival', 'N-1', 'Continental Classic', '5STAR', 'DREAM STAR', 'League', 'Super Juniors', 'Fire Festival', 'D-Ou', 'Ikkitousen', 'Grand Prix', 'Royal Road', 'King of DDT')
tourneys = []
for b in R('tblBelt'):
    if not b['Active'] or b['Fed'] not in active or not (b['Achievement'] or b['AnnualTitle']): continue
    card = cardsAll.get(b['CardUID'])
    if not card or not card['EventLockMonth']: continue
    nm = b['Name']; at = b['AnnualType']
    if at in (16, 13): kind = 'rumble'
    elif at == 8: kind = 'ladder'
    elif at == 17: kind = 'gauntlet'
    elif b['Style'] == 1 and any(k.lower() in nm.lower() for k in LEAGUE) and 'Tag' not in nm: kind = 'league'
    elif at in (1, 2, 3): kind = 'bracket'
    else: kind = 'bracket'
    tag = b['Style'] >= 2
    if tag and kind in ('rumble', 'ladder', 'gauntlet'): continue
    flag = {3: 'junior', 4: 'deathmatch', 5: 'rookie'}.get(b['Function'], '')
    tourneys.append(dict(co=FID[b['Fed']], name=nm, kind=kind, tag=tag, div='F' if b['BeltGender'] == 2 else 'M', month=card['EventLockMonth'], card=card['Name'], flag=flag, prestige=b['Prestige'], pic=b['Picture']))

# ---------------- teams & stables ----------------
def shared(ids):
    cos_ = [set([wout[i]['co']] + wout[i]['alt']) for i in ids]
    common = set.intersection(*cos_) - {'FA'}
    if not common: return None
    pr = {c: wout[ids[0]]['co'] == c for c in common}
    return max(common, key=lambda c: (pr[c], c))
teams = []
seen = set()
for t in R('tblTeam'):
    if t['Fed'] not in active or t['Worker1'] not in WIDX or t['Worker2'] not in WIDX: continue
    ids = [WIDX[t['Worker1']], WIDX[t['Worker2']]]; co = FID[t['Fed']]
    if not all(co == wout[i]['co'] or co in wout[i]['alt'] for i in ids): continue
    key = (co, tuple(sorted(ids)))
    if key in seen or any(k[0] == co and set(k[1]) & set(ids) for k in seen): continue
    seen.add(key); teams.append([co, t['Name'], ids])
stables = []
for s in R('tblStable'):
    if not s['Active'] or s['Fed'] not in active: continue
    ids = [WIDX[s['Member%d' % i]] for i in range(1, 19) if s['Member%d' % i] in WIDX]
    if len(ids) >= 2: stables.append([FID[s['Fed']], s['Name'], ids, s['Logo']])

# ---------------- locker-room relationships ----------------
# TEW codes, read from examples in the data: professional 1 trust, 2 respect, 3 friends, 4 close friends, 5 dislike, 6 strong dislike, 7 hatred, 8 uneasy;
# romantic 1 married, 2/3/6 together, 4/5 exes; any family code = family. Mentor flag: Worker1 mentored Worker2.
PREL = {1: (2, 'Trust'), 2: (1, 'Respect'), 3: (2, 'Friends'), 4: (3, 'Close friends'), 5: (-1, 'Dislike'), 6: (-2, 'Strong dislike'), 7: (-3, 'Hatred'), 8: (-1, 'Uneasy')}
RREL = {1: (3, 'Married'), 2: (2, 'Together'), 3: (2, 'Together'), 4: (-1, 'Exes'), 5: (-1, 'Exes'), 6: (2, 'Together')}
rels = []
for r in R('tblRelation'):
    a, b = r['Worker1'], r['Worker2']
    if a not in WIDX or b not in WIDX or a == b: continue
    opts = []
    if r['F_Rel']: opts.append((2, 'Family'))
    if r['R_Rel'] in RREL: opts.append(RREL[r['R_Rel']])
    if r['P_Rel'] in PREL: opts.append(PREL[r['P_Rel']])
    if r['Mentor']: opts.append((2, 'Mentor'))
    if not opts: continue
    sc, lab = min(opts, key=lambda o: o[0]) if any(o[0] < 0 for o in opts) else max(opts, key=lambda o: o[0])
    rels.append([WIDX[a], WIDX[b], sc, lab, 1 if r['Mentor'] else 0])

# ---------------- road agents ----------------
staff = []
fedc = {}
for c in contracts:
    if c['Position_Roadagent'] and c['FedUID'] in active: fedc.setdefault(c['WorkerUID'], c['FedUID'])
for u, w in W.items():
    if w['Dead'] or u not in S: continue
    s_ = S[u]; bd = w['Birthday']; age = int((GAME_DAY - bd) / 365.25) if bd and bd > 0 else 50
    q = round(s_['Psych'] * 0.55 + s_['Experience'] * 0.3 + s_['Respect'] * 0.15)
    if u in fedc: co = FID[fedc[u]]
    elif w['Retired'] and q >= 72 and 38 <= age <= 75 and not w['LeftBusiness']: co = 'FA'
    else: continue
    staff.append(dict(n=w['Name'], age=age, nat=NAT.get(w['Nationality'], 'INT'), q=q, co=co, pic=w['Picture'] or ''))
print('agents', len(staff), 'contracted', sum(1 for x in staff if x['co'] != 'FA'))

# ---------------- venues for tours ----------------
# every active venue: [name, capacity, importance, owning promotion id or '']
venues = defaultdict(list)
for l in R('tblLocation'):
    if not l['Active'] or not l['Venue'] or l['Region'] not in GROUP or l['Capacity'] < 100: continue
    if l['LocationClosing'] not in (NONE, 0) and l['LocationClosing'] < GAME_DAY: continue
    venues[GROUP[l['Region']][0]].append([l['Name'], l['Capacity'], l['Importance'], FID.get(l['Owned'], '')])
venues = {g: sorted(vs, key=lambda v: (-v[2], -v[1])) for g, vs in venues.items()}

# ---------------- history: title lineages, awards, Hall of Fame, legends, schools ----------------
WN = {w['UID']: w['Name'] for w in W.values()}
pre = defaultdict(list)
for h in R('tblBeltPreHistory'):
    if h['BeltLost'] and h['BeltLost'] > 0 and h['BeltCaptured'] and h['BeltCaptured'] > 0:
        nm = ' & '.join(x for x in [h['Holder_Name1'] or WN.get(h['Holder1'], ''), h['Holder_Name2'] or WN.get(h['Holder2'], ''), h['Holder_Name3'] or WN.get(h['Holder3'], '')] if x)
        pre[h['BeltUID']].append((h['BeltOrder'], nm, int(h['BeltCaptured'] - GAME_DAY), int(h['BeltLost'] - GAME_DAY), h['Defences']))
nlin = 0
for t in titles:
    u = t.pop('buid', None)
    if u in pre: t['lin'] = [list(x[1:]) for x in sorted(pre[u])]; nlin += len(t['lin'])
FEDN = {f['UID']: f['Name'] for f in feds.values()}
eoy = []
for a in R('tblEOYAward'):
    tag = ' & '.join(x for x in [WN.get(a['MaleTag1'], ''), WN.get(a['MaleTag2'], '')] if x)
    eoy.append(dict(y=a['Year'], wotym=WN.get(a['MaleOverall'], ''), wotyf=WN.get(a['FemaleOverall'], ''), rook=WN.get(a['MaleYoung'], ''), tag=tag, imp=WN.get(a['Improved'], ''),
                    match=a['Match'] or '', at=a['Match_At'] or '', show=a['Card'] or '', promo=FEDN.get(a['Fed'], '')))
hall = []
for h in R('tblHall'):
    nm = ' & '.join(x for x in [WN.get(h['Worker1UID'], ''), WN.get(h['Worker2UID'], '')] if x) or h['RecordName']
    y = (datetime.date(1899, 12, 30) + datetime.timedelta(days=int(h['InductedDate']))).year if h['InductedDate'] and h['InductedDate'] > 0 else 0
    hall.append(dict(n=nm, y=y, icon=bool(h['Icon'])))
legends = []
for u, w in W.items():
    if not w['Retired'] or w['Dead'] or u not in O or u not in S or w['NonWrestler'] if 'NonWrestler' in w else False: continue
    rp = groupavg(O[u]); pk = max(rp.values())
    if pk < 25: continue
    bd = w['Birthday']; age = int((GAME_DAY - bd) / 365.25) if bd and bd > 0 else 55
    if age < 25 or age > 95: continue
    nat = NAT.get(w['Nationality'], 'INT'); s_ = S[u]
    legends.append(dict(n=w['Name'], g='F' if w['Gender'] == 5 else 'M', age=age, nat=nat, home=NATREG.get(nat, 'EU'), st=style(s_, nat), rp=[rp[g] for g in RK],
                        a=[a20(s_['Brawl']), a20(s_['Technical']), a20(s_['Air']), a20(s_['Power']), a20(s_['Psych']), a20(s_['Safety']), a20(s_['Charisma']), a20(s_['Mic']), a20(s_['Act']), a20(s_['Looks']), a20(s_['Star']), a20(s_['Stamina']), a20(s_['Tough']), a20(s_['Athletic'])],
                        pic=w['Picture'] or '', **({'deb': (datetime.date(1899, 12, 30) + datetime.timedelta(days=int(w['DebutDate']))).year} if w['DebutDate'] and w['DebutDate'] > 0 else {})))
legends = sorted(legends, key=lambda l: -max(l['rp']))[:450]
owned = {d['name'] for d in DOJOS.values()}
schools = []
for d in R('tblDojo'):
    if not d['Active'] or d['Name'] in owned or d['Based_In'] not in GROUP or (d['DojoClosing'] not in (NONE, 0) and d['DojoClosing'] < GAME_DAY): continue
    schools.append(dict(n=d['Name'], r=GROUP[d['Based_In']][0], q=d['Training'], g={1: 'M', 5: 'F'}.get(d['Gender'], 'X')))
print('lineage reigns', nlin, 'eoy', len(eoy), 'hall', len(hall), 'legends', len(legends), 'schools', len(schools), Counter(x['r'] for x in schools))

info = R('tblInfo')[0]
world = dict(source=info['Title'], credit='World data converted from Real World Chronicles (RWC August 2026) by Team RWC — Questlove & Regulus, with thanks to Fleisch, southside_hitmen, Devil_Cyborg & NLG.',
             picdir=info['Picdir'], cos=sorted(cos, key=lambda c: -c['prestige']), w=wout, titles=titles, teams=teams, stables=stables, tourneys=tourneys, rels=rels, staff=staff, venues=venues, eoy=eoy, hall=hall, legends=legends, schools=schools)
json.dump(world, open(OUT, 'w'), ensure_ascii=False, separators=(',', ':'))
print('rels', len(rels), Counter(r[3] for r in rels)); print('dojos', len(DOJOS), 'brands', {FID[u]: len(b) for u, b in BRANDS.items()})
print('tournaments', len(tourneys), Counter(t['kind'] for t in tourneys)); print('promotions', len(cos), 'wrestlers', len(wout), 'with company', sum(1 for w in wout if w['co'] != 'FA'), 'titles', len(titles), 'teams', len(teams), 'stables', len(stables))
import os; print('bytes', os.path.getsize(OUT))

# ---------------- brand colours from logos (colour only; logos are not shipped) ----------------
try:
    from PIL import Image
    import colorsys, os
    LOGODIR = 'pack/SAMPP GIF May 2026/Logos'
    def brand(fn):
        p = os.path.join(LOGODIR, fn or '')
        if not fn or not os.path.exists(p): return None
        im = Image.open(p).convert('RGB').resize((48, 48))
        best, score = None, -1
        cnt = Counter(((r // 24) * 24, (g // 24) * 24, (b // 24) * 24) for r, g, b in im.getdata())
        for (r, g, b), n in cnt.items():
            h, l, s = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
            sc = n * (s ** 1.5) * (1 - abs(l - 0.5) * 1.6) if 0.32 <= l <= 0.72 and s > 0.35 else 0
            if sc > score: best, score = (r, g, b), sc
        if score < 2: return None
        return '#%02x%02x%02x' % tuple(min(255, v + 12) for v in best)
    KNOWN = dict(WWE='#c8102e', AEW='#c9a227', NJPW='#d4002a', CMLL='#1f4fb4', NOAH='#00a651', AJPW='#d11f2f', TNA='#1f6fd1', STARDOM='#ff4fa3', AAA='#e0115f', NXT='#e5b80b',
                 DRAGONGA='#e8381b', DDT='#e60033', TJPW='#f472b6', ROH='#b91c1c', WXW='#e2001a', NWA='#b8962e', MLW='#b5121b', GCW='#e5e5e5', PROGRESS='#e4002b', REVPRO='#c40000',
                 EVE='#9b1c8c', MARIGOLD='#f2b705', BJW='#1e3a8a', GLEAT='#7c3aed', ZERO1='#dc2626', SENDAIGI='#ec4899', ICERIBBO='#38bdf8', PWA='#16a34a', MCW='#0ea5e9')
    for c in world['cos']:
        c['color'] = KNOWN.get(c['id']) or brand(c['logo']) or None
    json.dump(world, open(OUT, 'w'), ensure_ascii=False, separators=(',', ':'))
    print('colours', sum(1 for c in world['cos'] if c['color']), 'of', len(world['cos']))
except Exception as e:
    print('colour step skipped', e)
