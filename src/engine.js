// ===== ENGINE v2 (no DOM) =====
let G = null;
const START_DATE = Date.UTC(2026, 11, 7); // Monday 7 Dec 2026
const DAY = 86400000;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const rnd = (a, b) => a + Math.random() * (b - a);
const rint = (a, b) => Math.floor(rnd(a, b + 1));
const pick = a => a[Math.floor(Math.random() * a.length)];
function hash(s) { let h = 2166136261; for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); } return h >>> 0; }
function rng(seed) { let s = seed || 1; return () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; }; }
const dateOf = d => new Date(START_DATE + d * DAY);
const dow = d => (1 + d) % 7;
const DOWS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
const MONS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
function fmtDate(d, withDow = true) { const t = dateOf(d); return (withDow ? DOWS[t.getUTCDay()] + ' ' : '') + t.getUTCDate() + ' ' + MONS[t.getUTCMonth()] + ' ' + t.getUTCFullYear(); }
function money(k) { const neg = k < 0; k = Math.abs(k); let s; if (k >= 1000) s = '$' + (k / 1000).toFixed(k >= 100000 ? 0 : 1) + 'M'; else if (k >= 10) s = '$' + Math.round(k) + 'K'; else s = '$' + Math.round(k * 1000).toLocaleString(); return neg ? '-' + s : s; }
const nid = p => p + (G.nid++);
const avg = a => a.length ? a.reduce((x, y) => x + y, 0) / a.length : 0;
const RK = Object.keys(REGIONS);

const ATTR = {
  inring: [['brawl', 'Brawling'], ['tech', 'Technical'], ['aerial', 'Aerial'], ['power', 'Power'], ['psych', 'Psychology'], ['safety', 'Safety']],
  ent: [['char', 'Charisma'], ['mic', 'Microphone'], ['acting', 'Acting'], ['look', 'Look'], ['star', 'Star Quality']],
  phys: [['stamina', 'Stamina'], ['tough', 'Toughness'], ['athl', 'Athleticism']]
};
const ALLATTR = [...ATTR.inring, ...ATTR.ent, ...ATTR.phys].map(a => a[0]);
const STYLE = {
  B: ['Brawler', { brawl: 4, power: 1, tough: 2, aerial: -3, tech: -1 }], T: ['Technician', { tech: 5, psych: 2, aerial: -1, power: -2 }],
  H: ['High Flyer', { aerial: 6, athl: 3, tech: 1, power: -4, tough: -1 }], P: ['Powerhouse', { power: 6, brawl: 2, aerial: -5, tech: -2, tough: 2 }],
  E: ['Entertainer', { char: 4, mic: 4, acting: 3, tech: -3, aerial: -2 }], A: ['All-Rounder', { brawl: 1, tech: 1, aerial: 1, power: 1, psych: 1, athl: 1 }],
  L: ['Luchador', { aerial: 5, athl: 2, tech: 2, power: -3, mic: -2 }], S: ['Strong Style', { brawl: 3, tech: 3, tough: 3, psych: 1, aerial: -2 }]
};
const ALIGN = { F: 'Face', H: 'Heel', T: 'Tweener' };

// ----- business model -----
// Venues: name, capacity, rent ($K)
const VENUES = [['Pub back room', 150, 0.15], ['Social club', 300, 0.4], ['Leisure centre', 600, 1.2], ['Town hall', 1200, 3.5], ['Concert venue', 2500, 9], ['Small arena', 5000, 25], ['Arena', 10000, 70], ['Large arena', 17000, 160], ['Stadium', 45000, 650], ['Mega stadium', 80000, 1400]];
const VPRICE = [0.012, 0.015, 0.018, 0.022, 0.03, 0.045, 0.06, 0.075, 0.09, 0.11];
const REGPRICE = { NA: 1, UK: 0.9, EU: 0.85, JP: 1, MX: 0.45, OZ: 0.9 };
const REGATT = { NA: 1, UK: 0.75, EU: 0.65, JP: 0.85, MX: 0.8, OZ: 0.6 };
const LVLS = ['None', 'Own stream', 'Streaming / regional', 'National TV', 'Major network', 'Global streaming'];
const LVL = ['No broadcast', 'Own streaming channel', 'Streaming partner / regional TV', 'National cable TV', 'Major network', 'Global streaming'];
const FEE = [0, 0.25, 6, 700, 1400, 2200];      // per-show base fee ($K), scaled by market & popularity
const PROD = [0.05, 0.2, 1.5, 110, 450, 750];   // production cost per broadcast event ($K)
const CEIL = [[0, 0], [38, 20], [52, 30], [74, 42], [92, 56], [100, 86]];
const CEIL_NONUS = [[0, 0], [42, 18], [62, 26], [86, 38], [96, 56], [100, 82]]; // Japan/Mexico/UK domestic TV goes further at home // exposure ceiling [home, abroad]
const THRESH = [0, 0, 20, 42, 66, 85];
const OFFER_RATING = [0, 0, 45, 58, 63, 67]; // sustained show quality the networks want to see          // home popularity needed for an offer at each level
const SIZES = ['Backyard', 'Local', 'Regional', 'Cult', 'National', 'International', 'Global'];
const SIZE_ROSTER = [10, 14, 18, 22, 30, 50, 75];

const venueIdx = cap => { const i = VENUES.findIndex(v => v[1] >= cap); return i < 0 ? VENUES.length - 1 : i; };
const rentFor = cap => { const i = venueIdx(cap); return VENUES[i][2] * cap / VENUES[i][1]; };
const priceFor = (cap, r, major) => VPRICE[venueIdx(cap)] * REGPRICE[r] * (major ? 1.5 : 1);
const natRegion = n => ({ USA: 'NA', CAN: 'NA', PUR: 'NA', AUS: 'OZ', NZL: 'OZ', TGA: 'OZ', IND: 'NA', RSA: 'UK', BRA: 'MX', DOM: 'NA', GUM: 'NA', CHN: 'JP', KOR: 'JP', HKG: 'JP', PHI: 'JP', NGA: 'NA', GHA: 'NA', SEN: 'NA', MAS: 'JP', ENG: 'UK', SCO: 'UK', WAL: 'UK', IRL: 'UK', NIR: 'UK', JPN: 'JP', MEX: 'MX', CHI: 'MX', PER: 'MX', ARG: 'MX' }[n] || 'EU');
function sizeIdx(c) { const v = RK.map(r => c.rp[r]).sort((a, b) => b - a); if (v[0] >= 82 && v[2] >= 62) return 6; if (v[0] >= 72 && v[1] >= 50) return 5; if (v[0] >= 55) return 4; if (v[0] >= 38) return 3; if (v[0] >= 22) return 2; if (v[0] >= 10) return 1; return 0; }
const sizeOf = c => SIZES[sizeIdx(c)];
const power = c => RK.reduce((a, r) => a + c.rp[r] * MARKET[r], 0) / RK.reduce((a, r) => a + MARKET[r], 0);
const tierOf = c => clamp(Math.pow(power(c) / 85, 2), 0.02, 1.1);
const coTier = id => G.cos[id] ? tierOf(G.cos[id]) : 0.1;
function syncCo(c) { c.pop = Math.max(...RK.map(r => c.rp[r])); }
const maxLvl = c => Math.max(c.dist || 0, ...c.shows.map(s => s.lvl || 0), c.ppv ? c.ppv.lvl : 0);
const AFF = { NA: { UK: 1, EU: 0.92, JP: 0.78, MX: 0.88, OZ: 0.95 }, UK: { NA: 0.85, EU: 1, JP: 0.7, MX: 0.55, OZ: 0.9 }, EU: { UK: 1, NA: 0.75, JP: 0.65, MX: 0.55, OZ: 0.7 }, JP: { NA: 0.85, UK: 0.8, EU: 0.72, MX: 0.6, OZ: 0.65 }, MX: { NA: 1, UK: 0.55, EU: 0.62, JP: 0.75, OZ: 0.5 }, OZ: { NA: 0.8, UK: 0.85, EU: 0.6, JP: 0.55, MX: 0.45 } };
const ceilFor = (lvl, home, c, r) => (c.home === 'NA' ? CEIL : CEIL_NONUS)[lvl][home ? 0 : 1] * (home || !r ? 1 : AFF[c.home][r]);
const intlCeil = (c, r) => c.intl && c.intl[r] && r !== c.home ? (r === 'NA' ? CEIL : CEIL_NONUS)[c.intl[r]][0] * 0.75 : 0;
const intlFee = c => c.intl ? Object.entries(c.intl).reduce((a, [r, l]) => a + FEE[l] * MARKET[r] / MARKET.NA * Math.pow(c.rp[r] / 60, 2) * 0.5, 0) : 0;
const tvFee = (c, lvl) => FEE[lvl] * MARKET[c.home] / MARKET.NA * Math.pow(c.rp[c.home] / 60, 2) * (c.home === 'NA' ? 1 : 1.6) * (lvl >= 3 ? dealMult(c) : 1);
const boardTarget = c => Math.round(42 + c.pop * 0.28);

// ----- wrestlers -----
function genAttrs(name, style, pop, age) {
  const r = rng(hash(name));
  const q = 4.5 + pop * 0.115;
  const bias = Object.assign({ psych: 1, safety: 1, acting: -1, stamina: 1, tough: 1 }, STYLE[style][1]);
  const a = {};
  for (const k of ALLATTR) {
    let v = q + (bias[k] || 0) + (r() * 5 - 2.5);
    if (['char', 'mic', 'acting', 'star', 'look'].includes(k)) v += (pop - 55) * 0.05;
    if (k === 'star') v = pop / 5.2 + r() * 2;
    if (k === 'athl' && age > 33) v -= (age - 33) * 0.3;
    if (k === 'stamina' && age > 40) v -= (age - 40) * 0.3;
    if (k === 'psych') v += clamp((age - 27) * 0.18, -2, 3);
    a[k] = clamp(Math.round(v), 1, 20);
  }
  Object.assign(a, OVERRIDES[name] || {});
  return a;
}
const inRing = w => { const s = [w.a.brawl, w.a.tech, w.a.aerial, w.a.power].sort((x, y) => y - x); return s[0] * 0.35 + s[1] * 0.25 + w.a.psych * 0.25 + w.a.safety * 0.15; };
const entV = w => w.a.char * 0.35 + w.a.mic * 0.3 + w.a.acting * 0.1 + w.a.star * 0.25;
const overall = w => inRing(w) * 0.55 + entV(w) * 0.45;
const stars = w => Math.round(clamp((overall(w) - 4) / 3, 0.5, 5) * 2) / 2;
const popIn = (w, r) => w.rp ? w.rp[r] : w.pop;
function syncW(w) { w.pop = Math.max(...RK.map(r => w.rp[r])); }
const willing = (w, c) => c ? 1 + Math.max(0, w.pop - c.pop - 8) / 30 : 1;
function askSalary(w, coId) { const c = G.cos[coId]; const base = 30 + Math.pow(w.pop / 100, 3) * 4000; return Math.round(base * (0.3 + 0.7 * coTier(coId)) * (w.age > 45 ? 0.85 : 1) * (w.age < 23 ? 0.8 : 1) * willing(w, c)); }
function askPPA(w, coId) { const c = G.cos[coId]; return +((0.03 + Math.pow(w.pop / 100, 3) * 8) * (0.5 + 0.5 * coTier(coId)) * willing(w, c)).toFixed(2); }
const payStr = w => w.co === 'FA' ? '—' : w.ppa ? money(w.sal) + '/show' : money(w.sal) + '/yr';
const annualCost = w => w.ppa ? w.sal * 26 : w.sal;

function initRP(w) {
  const c = G.cos[w.co]; w.home = natRegion(w.nat); w.rp = {};
  for (const r of RK) {
    let v = c ? w.pop * (0.3 + 0.7 * c.rp[r] / c.pop) : w.pop * 0.4;
    if (r === w.home) v = Math.max(v, w.pop * 0.85);
    w.rp[r] = clamp(+v.toFixed(1), 1, 100);
  }
  syncW(w);
}
function makeWrestler(o) {
  const w = Object.assign({ id: nid('w'), mom: 0, mor: 70, cond: 100, inj: 0, rec: { w: 0, l: 0, d: 0 }, hist: [], last: -99 }, o);
  w.a = w.a || genAttrs(w.name, w.style, w.skill || w.pop, w.age); delete w.skill;
  initRP(w);
  if (w.co !== 'FA') { const c = G.cos[w.co]; w.ppa = !!c.ppa; w.sal = w.ppa ? askPPA(w, w.co) : askSalary(w, w.co); w.wk = rint(6, 150); } else { w.sal = 0; w.wk = 0; }
  G.w[w.id] = w; touch(); return w;
}
function genProspect(region) {
  region = region || pick(RK);
  const g = Math.random() < 0.35 ? 'F' : 'M';
  const P = NAMEPOOL[region];
  const name = P ? pick(g === 'F' ? P.f : P.m) + ' ' + pick(P.l) : pick(g === 'F' ? FIRSTF : FIRST) + ' ' + pick(LAST);
  const nat = P ? pick(P.n) : pick(['USA', 'USA', 'USA', 'CAN']);
  if (Object.values(G.w).some(x => x.name === name)) return null;
  const style = region === 'MX' ? pick(['L', 'L', 'H', 'B']) : region === 'JP' ? pick(['S', 'S', 'T', 'H', 'P']) : pick(Object.keys(STYLE));
  const age = rint(18, 30); const w = makeWrestler({ name, g, age, nat, style, pop: rint(4, 24), skill: clamp(rint(18, 52) + (age - 18) * 1.5, 15, 72), align: pick(['F', 'H']), co: 'FA', gen: true });
  for (const r of RK) if (r !== w.home) w.rp[r] = clamp(w.rp[r] * 0.35, 1, 100);
  syncW(w); return w;
}

// ----- new game -----
function setupCompany(c) {
  c.rp = Object.assign({ NA: 1, UK: 1, EU: 1, JP: 1, MX: 1 }, c.rp); c.dist = c.dist ?? Math.min(2, Math.max(0, ...(c.shows || []).map(s => s.lvl || 0))); c.intl = c.intl || {}; c.ratings = []; c.weekRev = 0; c.weekCost = 0;
  c.shows = c.shows || []; c.shows.forEach(s => { s.every = s.every || 1; s.off = s.off || 0; }); syncCo(c); G.cos[c.id] = c; return c;
}
function newGame(player, booker, custom) {
  if (typeof WORLD !== 'undefined' && WORLD) return newWorldGame(player, booker, custom);
  G = { v: 2, day: 0, player, booker: booker || 'You', cos: {}, w: {}, teams: {}, titles: {}, feuds: [], inbox: [], news: [], results: {}, cards: {}, custom: [], fin: [], nid: 1, board: 70, over: false, owner: false, offers: {} };
  for (const c of COMPANIES) setupCompany(JSON.parse(JSON.stringify(c)));
  for (const line of ROSTER.trim().split('\n')) {
    const [co, name, g, age, nat, style, pop, align] = line.split('|');
    makeWrestler({ name, g, age: +age, nat, style, pop: +pop, align, co });
  }
  for (const r of RK) for (let i = 0; i < 14; i++) genProspect(r);
  // pad small promotions with local regulars
  for (const c of Object.values(G.cos)) { let n = 0; while (roster(c.id).length < Math.min(c.target, 16) && n++ < 30) { const w = genProspect(c.home); if (w) { w.co = c.id; w.ppa = !!c.ppa; w.pop = clamp(w.pop + 8, 1, 100); initRP(w); w.sal = w.ppa ? askPPA(w, c.id) : askSalary(w, c.id); w.wk = rint(20, 100); w.gen = true; } } }
  const byName = n => Object.values(G.w).find(w => w.name === n);
  for (const [co, name, mem] of TAG_TEAMS) {
    const ids = mem.map(byName).filter(Boolean).filter(w => w.co === co).map(w => w.id);
    if (ids.length === 2) { const id = nid('t'); G.teams[id] = { id, co, name, m: ids }; }
  }
  if (custom) {
    const id = (custom.short.toUpperCase().replace(/[^A-Z0-9]/g, '') || 'NEW').slice(0, 6) + (G.cos[custom.short.toUpperCase()] ? 'X' : '');
    setupCompany({ id, name: custom.name, short: custom.short, color: custom.color, color2: custom.color2, home: custom.region, base: custom.base || REGIONS[custom.region], money: custom.money, target: 12, ppa: true, rp: Object.fromEntries(RK.map(r => [r, r === custom.region ? 4 : 0.5])), shows: [], ppv: null, dist: 0, own: true });
    TITLES[id] = [[custom.short + ' World Championship', 'M', 0, 1], [custom.short + ' Women’s Championship', 'F', 0, 1], [custom.short + ' Tag Team Championship', 'M', 1, 2]];
    G.player = player = id; G.owner = true; G.startMoney = custom.money;
  }
  for (const co in TITLES) {
    if (!G.cos[co]) continue;
    const used = new Set();
    const ros = roster(co).sort((a, b) => b.pop - a.pop);
    for (const [name, div, tag, tier] of TITLES[co]) {
      const id = nid('c');
      const t = { id, co, name, div, tag: !!tag, tier, prestige: G.cos[co].own ? 20 : tier === 1 ? rint(80, 92) : rint(62, 78), holder: [], since: 0, reigns: [] };
      if (!G.cos[co].own) {
        if (tag) { const tm = Object.values(G.teams).find(x => x.co === co && !x.m.some(m => used.has(m)) && G.w[x.m[0]].g === div); if (tm) { t.holder = [...tm.m]; tm.m.forEach(m => used.add(m)); } }
        else { const cands = ros.filter(w => w.g === div && !used.has(w.id)); const w = tier === 1 ? cands[0] : cands[Math.min(cands.length - 1, rint(2, 6))]; if (w) { t.holder = [w.id]; used.add(w.id); } }
        if (t.holder.length) t.reigns.push({ h: [...t.holder], from: -rint(20, 200), to: null });
      }
      G.titles[id] = t;
    }
  }
  for (const co in G.cos) aiFeuds(co, roster(co).length > 30 ? 4 : 2);
  const c = G.cos[player];
  if (G.owner) {
    mail('Your accountant', `${c.name} is open for business`, `Congratulations — you now own and book ${c.name}, based in ${c.base}.\n\nYou start with ${money(c.money)}, no roster, no TV and almost no fans. Here's how promotions grow:\n\n1. Sign wrestlers from Talent Search. Local prospects are cheap; established names cost far more to a tiny company.\n2. Book events in Schedule → Book an event. Start small: a pub back room or social club. Empty seats hurt the atmosphere.\n3. Launch a streaming channel (Company & Board) so people beyond the room can see you.\n4. Great shows grow your popularity in the region you run in. As you grow, streaming partners and TV networks will come calling.\n5. Tour other regions to build fans there. Global status needs strong popularity across several regions.\n\nRealistically, going from a back room to a global brand takes well over a decade of great booking. Don't run out of money: if the balance falls below ${money(-25 - c.money * 0.25)} you're bankrupt.`, { go: 'schedule' });
  } else {
    mail('Board of Directors', `Welcome to ${c.short}`, `Welcome aboard, ${G.booker}.\n\nThe board has appointed you Head Booker of ${c.name}. Put on great shows, grow the company's popularity across its regions, and keep the finances healthy.\n\nThe board expects an average show rating of at least ${boardTarget(c)} and will review confidence every four weeks.\n\nNote: champions were seeded from each roster's top stars at the start of this save — reassign them on the Championships screen if you'd rather follow real-world lineages.`, { go: 'home' });
  }
  bookingInit([]); backstageInit(null); legacyInit(null);
  return G;
}

let RC = null;
function touch() { if (G) G.rv = (G.rv || 0) + 1; }
function rosterIndex() { if (RC && RC.g === G && RC.v === G.rv) return RC; const m = {}; for (const w of Object.values(G.w)) { (m[w.co] = m[w.co] || []).push(w); if (w.alt) for (const a of w.alt) if (a !== w.co) (m[a] = m[a] || []).push(w); } RC = { g: G, v: G.rv, m }; return RC; }
const roster = co => (rosterIndex().m[co] || []).slice();
const inRoster = (w, co) => w.co === co || (!!w.alt && w.alt.includes(co));
const active = co => roster(co).filter(w => w.inj <= 0);
const wn = id => (G.w[id] ? G.w[id].name : G.ret && G.ret[id] ? G.ret[id].name : '?');
const names = ids => ids.map(wn).join(' & ');
function mail(from, subj, body, extra = {}) { G.inbox.unshift(Object.assign({ id: nid('m'), day: G.day, from, subj, body, read: false }, extra)); if (G.inbox.length > 150) G.inbox.length = 150; }
function news(text, co) { G.news.unshift({ day: G.day, text, co }); if (G.news.length > 250) G.news.length = 250; }
const titlesOf = co => Object.values(G.titles).filter(t => t.co === co);
const heldBy = id => Object.values(G.titles).filter(t => t.holder.includes(id));
const teamOf = id => Object.values(G.teams).find(t => t.m.includes(id));

// ===== Schedule =====
function evFrom(c, s, d, kind, name) { return { id: `${c.id}-${d}-${name}`, co: c.id, day: d, name, kind, cap: s.cap, len: s.len, lvl: Math.max(s.lvl || 0, c.dist || 0), region: c.home, major: kind === 'PPV', brand: kind === 'PPV' ? 0 : (s.brand || 0) }; }
function eventsOn(co, d) {
  const c = G.cos[co], out = [], wd = dow(d), wk = Math.floor(d / 7);
  const hit = (s) => s.dow === wd && (((wk - (s.off || 0)) % (s.every || 1)) + (s.every || 1)) % (s.every || 1) === 0;
  for (const s of c.shows) if (hit(s)) out.push(evFrom(c, s, d, s.lvl >= 3 ? 'TV' : 'LIVE', s.name));
  if (c.ppv && hit(c.ppv)) { const t = dateOf(d), bm = c.ppv.byMonth && c.ppv.byMonth[t.getUTCMonth() + 1]; const nm = bm && bm.length ? bm[Math.floor((t.getUTCDate() - 1) / 7) % bm.length] : c.ppv.names[Math.floor(wk / c.ppv.every) % c.ppv.names.length]; out.push(evFrom(c, c.ppv, d, 'PPV', nm)); }
  for (const e of G.custom) if (e.co === co && e.day === d) out.push(Object.assign({}, e, { lvl: e.major ? maxLvl(c) : Math.min(c.dist || 0, maxLvl(c)) }));
  return out;
}
function upcoming(co, from, days) { const out = []; for (let d = from; d < from + days; d++) out.push(...eventsOn(co, d)); return out; }
function findEvent(id) { const [co, d] = id.split('-'); return G.cos[co] ? eventsOn(co, +d).find(e => e.id === id) : null; }

// ===== Feuds =====
const feudBetween = (a, b) => G.feuds.find(f => (f.a === a && f.b === b) || (f.a === b && f.b === a));
function addFeud(co, a, b, heat = 25) {
  if (a === b) return null;
  let f = feudBetween(a, b); if (f) return f;
  f = { id: nid('f'), co, a, b, heat, start: G.day }; G.feuds.push(f); return f;
}
function aiFeuds(co, n) {
  const ros = active(co).filter(w => !w.nw).sort((a, b) => b.pop - a.pop);
  const split = isSplit(G.cos[co]); if (split) n *= 2;
  let tries = 0;
  while (G.feuds.filter(f => f.co === co).length < n && tries++ < 30) {
    const top = ros.slice(0, Math.max(6, Math.floor(ros.length * 0.5)));
    const a = pick(top), b = a && pick(top.filter(x => x.g === a.g && x.id !== a.id && (!split || !a.br || !x.br || x.br === a.br) && (x.align !== a.align || Math.random() < 0.2)));
    if (a && b && !G.feuds.some(f => [f.a, f.b].includes(a.id) || [f.a, f.b].includes(b.id))) addFeud(co, a.id, b.id, rint(15, 40));
  }
}

// ===== Simulation =====
const FINISH = { clean: ['Clean finish', 0], sub: ['Submission', 1], cheat: ['Cheating heel win', -1], dq: ['Disqualification', -7], co: ['Count-out', -8], int: ['Interference', -3], nc: ['No contest', -10] };
function grade(r) { return r >= 92 ? 'A*' : r >= 85 ? 'A' : r >= 78 ? 'B+' : r >= 70 ? 'B' : r >= 62 ? 'C+' : r >= 54 ? 'C' : r >= 46 ? 'D+' : r >= 38 ? 'D' : r >= 28 ? 'E' : 'F'; }
function starStr(r) { const s = Math.round(clamp(r / 20, 0, 5) * 4) / 4; const f = Math.floor(s), q = s - f; return '★'.repeat(f) + (q === 0.25 ? '¼' : q === 0.5 ? '½' : q === 0.75 ? '¾' : '') || 'DUD'; }
function segIds(s) { return s.type === 'match' ? s.sides.flat().filter(Boolean) : [s.a, s.b].filter(Boolean); }
function maxHeat(ids) { let h = 0; for (let i = 0; i < ids.length; i++) for (let j = i + 1; j < ids.length; j++) { const f = feudBetween(ids[i], ids[j]); if (f) h = Math.max(h, f.heat); } return h; }
function popAdj(w, d, ev) {
  const c0 = ev && G.cos[ev.co];
  const cap = c0 ? (w.co === ev.co ? PUSH[w.push || 'MC'].cap : 8) + 10 : 30;
  const room = r => d > 0 ? Math.min(1, (100 - w.rp[r]) / 35) * (c0 ? clamp((c0.rp[r] + cap - w.rp[r]) / 30, 0.05, 1) * (ev.sc || 1) : 1) * (0.8 + gimR(w) / 250) : 1;
  const r0 = ev ? ev.region : w.home;
  w.rp[r0] = clamp(w.rp[r0] + d * room(r0), 1, 100);
  if (ev && ev.lvl > 0) { const c = G.cos[ev.co]; for (const r of RK) if (r !== r0) w.rp[r] = clamp(w.rp[r] + d * ceilFor(ev.lvl, r === c.home, c, r) / 100 * 0.7 * room(r), 1, 100); }
  syncW(w);
}

function rateSegment(s, ev, det) {
  const R = ev.region || 'NA';
  const ids = segIds(s); const ws = ids.map(i => G.w[i]).filter(Boolean);
  if (!ws.length) return 0;
  const heat = s.type === 'match' ? maxHeat(ids) : (s.b ? maxHeat([s.a, s.b]) : 0);
  const pop = avg(ws.map(w => popIn(w, R))), mom = avg(ws.map(w => w.mom));
  let r;
  if (s.type === 'match' && (normSeg(s), MULTI.includes(s.mt))) {
    r = multiRating(s, ev, ws, R);
  } else if (s.type === 'match') {
    const irs = ws.map(w => inRing(w) * 5);
    const work = avg(irs) * 0.6 + Math.max(...irs) * 0.4;
    r = work * 0.62 + pop * 0.12 + heat * 0.12 + 8 + mom / 8;
    const ideal = 6 + pop / 6, t = s.time;
    if (t < ideal * 0.5) r -= 10; else if (t > ideal * 1.7) r -= 6;
    ws.forEach(w => { if (t > w.a.stamina * 1.6) r -= 2; });
    const cond = avg(ws.map(w => w.cond)); if (cond < 65) r -= (65 - cond) / 4;
    const al = s.sides.map(sd => sd.map(i => G.w[i]).filter(Boolean).map(w => w.align));
    if (al.length >= 2 && ((al[0].includes('F') && al[1].includes('H')) || (al[0].includes('H') && al[1].includes('F')))) r += 3; else if (al.length === 2 && al[0][0] === al[1][0]) r -= 2;
    if (ids.length >= 2) r += ((hash(ids.slice().sort().join()) % 9) - 4);
    if (s.title && G.titles[s.title]) r += G.titles[s.title].prestige / 18;
    r += (FINISH[s.finish] || FINISH.clean)[1];
    if (t <= 4) r = Math.min(r, 42);
    if (s.mt === 'tag' || s.mt === 'trios') { const tms = s.sides.map(sd => teamOf(sd[0])); if (tms[0] && tms[0].m.every(m => s.sides[0].includes(m))) r += 2; if (tms[1] && tms[1].m.every(m => s.sides[1].includes(m))) r += 2; }
  } else if (s.type === 'promo') {
    const w = G.w[s.a]; r = entV(w) * 5 * 0.62 + popIn(w, R) * 0.15 + heat * 0.12 + 7 + w.mom / 10;
    if (s.time < 3) r -= 8; else if (s.time > 12) r -= 7;
  } else {
    r = avg(ws.map(entV)) * 5 * 0.4 + pop * 0.25 + heat * 0.18 + 8;
    if (s.time > 8) r -= 5;
  }
  r = bookingAdjust(s, ev, r, ws, det);
  r = backstageAdjust(s, ev, r, ws, det);
  return Math.round(clamp(r + (det ? 0 : rnd(-6, 6)), 5, 100));
}

function describe(s) {
  if (s.type === 'promo') return `${wn(s.a)} promo${s.b ? ' targeting ' + wn(s.b) : ''}`;
  if (s.type === 'angle') return s.kind === 'betrayal' ? `Betrayal: ${wn(s.a)} turns on ${wn(s.b)}` : s.kind === 'challenge' ? `${wn(s.a)} challenges ${wn(s.b)}` : s.kind === 'contract' ? `Contract signing: ${wn(s.a)} & ${wn(s.b)}` : `Angle: ${wn(s.a)} attacks ${wn(s.b)}`;
  normSeg(s);
  const tour = s.tour && G.tours && G.tours[s.tour.tid]; const tm = tour && tour.matches.find(x => x.id === s.tour.mid);
  const pre = (tour ? `${tour.name}${tm ? ' ' + tm.round : ''} — ` : '') + (s.title && G.titles[s.title] ? G.titles[s.title].name + ' — ' : '') + (s.contender && G.titles[s.contender] ? `#1 contender (${G.titles[s.contender].name}) — ` : '');
  const body = MULTI.includes(s.mt) ? `${MT[s.mt][0]} (${s.sides.length} entrants)` : s.sides.map(names).join(' vs. ');
  const tags = [['triple', 'four', 'trios', 'cashin'].includes(s.mt) ? MT[s.mt][0] : '', s.stip && s.stip !== 'none' ? STIPS[s.stip][0] : ''].filter(Boolean);
  return pre + body + (tags.length ? ` (${tags.join(', ')})` : '');
}
function narrate(s, r) {
  if (s.type === 'promo') return r >= 75 ? `${wn(s.a)} had the crowd hanging on every word.` : r >= 55 ? `${wn(s.a)} delivered a solid promo.` : `${wn(s.a)}'s promo fell flat with the audience.`;
  if (s.type === 'angle') return s.kind === 'betrayal' ? `${wn(s.a)} turned on ${wn(s.b)}${r >= 70 ? ' — the building was stunned.' : '.'}` : s.kind === 'challenge' ? `${wn(s.a)} laid down the challenge to ${wn(s.b)}.` : s.kind === 'contract' ? `${wn(s.a)} and ${wn(s.b)} signed the contract${r >= 65 ? ', and it ended in a brawl.' : '.'}` : r >= 70 ? `${wn(s.a)} blindsided ${wn(s.b)}, and the crowd erupted.` : `${wn(s.a)} attacked ${wn(s.b)} after the segment.`;
  if (s.winner < 0) return `The match ended without a winner after ${s.time} minutes.`;
  if (MULTI.includes(s.mt)) { const win = names(s.sides[s.winner]); const last = s.sides.filter((_, i) => i !== s.winner).slice(0, 2).map(names).join(' and '); return `${win} won the ${MT[s.mt][0].toLowerCase()}${s.stip === 'ladder' ? ' by pulling down the prize' : ''}, outlasting ${s.sides.length - 1} others including ${last}, after ${s.time} minutes.${r >= 80 ? ' A memorable spectacle.' : ''}`; }
  const win = names(s.sides[s.winner]), los = s.sides.filter((_, i) => i !== s.winner).map(names).join(' and ');
  const stipHow = { ladder: 'by climbing the ladder', cage: 'by escaping the cage', lms: 'as the opponent failed to answer the ten count', iquit: 'by forcing an "I quit"', tables: 'by putting the opponent through a table', sub: 'by submission', iron: 'on falls' }[s.stip];
  const how = stipHow && s.finish === 'clean' ? stipHow : { clean: 'by pinfall', sub: 'by submission', cheat: 'by pinfall with a handful of tights', dq: 'by disqualification', co: 'by count-out', int: 'after outside interference', nc: '' }[s.finish] || 'by pinfall';
  const crowd = r >= 85 ? ' An instant classic.' : r >= 72 ? ' The crowd was hot throughout.' : r < 45 ? ' The audience never got into it.' : '';
  return `${win} defeated ${los} ${how} in ${s.time} minutes.${crowd}`;
}

// demand: how many people want a ticket
function demand(ev, segs) {
  const c = G.cos[ev.co], R = ev.region;
  const ids = [...new Set((segs || []).flatMap(segIds))];
  const top = ids.map(i => popIn(G.w[i], R)).sort((a, b) => b - a).slice(0, 3);
  const starF = top.length ? clamp(1 + (avg(top) - c.rp[R]) / 90, 0.7, 1.6) : 0.8;
  const hype = segs && segs.length ? avg(segs.map(s => maxHeat(segIds(s)))) : 0;
  return 60 * Math.exp(c.rp[R] / 14.5) * REGATT[R] * (ev.major ? 2.2 : 1) * starF * (1 + hype / 200);
}

function runShow(ev, segs) {
  const c = G.cos[ev.co], R = ev.region; const res = { id: ev.id, co: ev.co, name: ev.name, kind: ev.kind, day: ev.day, region: R, lvl: ev.lvl, cap: ev.cap, segs: [], movers: {} };
  const before = {}; segs.forEach(s => segIds(s).forEach(i => before[i] = G.w[i].pop));
  res.att = Math.round(Math.min(ev.cap, demand(ev, segs) * rnd(0.85, 1.12)));
  ev.sc = clamp(Math.log10(Math.max(res.att, 30)) / 4.6, 0.25, 1) * (ev.lvl >= 3 ? 1.15 : 1);
  const fill = res.att / ev.cap;
  ev._stips = {};
  segs.forEach((s, idx) => {
    if (s.type === 'match') { normSeg(s); if (isNoDQ(s) && ['dq', 'co'].includes(s.finish)) s.finish = 'clean'; }
    const r = rateSegment(s, ev);
    if (s.type === 'match' && s.stip && s.stip !== 'none') ev._stips[s.stip] = (ev._stips[s.stip] || 0) + 1;
    const out = { desc: describe(s), text: narrate(s, r), r, type: s.type, main: idx === segs.length - 1 };
    applySegment(s, r, ev, out, idx === segs.length - 1);
    res.segs.push(out);
  });
  let wsum = 0, rs = 0;
  res.segs.forEach((o, i) => { const w = o.main ? 2.2 : i === res.segs.length - 2 ? 1.3 : o.type === 'match' ? 1 : 0.8; wsum += w; rs += o.r * w; });
  let ov = wsum ? rs / wsum : 20;
  const used = segs.reduce((a, s) => a + (+s.time || 0), 0);
  if (used < ev.len * 0.55) ov -= 6; if (used > ev.len + 10) ov -= 4;
  if (segs.length < 3) ov -= 8;
  if (fill < 0.35) ov -= 5; else if (fill > 0.95) ov += 2;
  res.overall = Math.round(clamp(ov, 5, 100));
  res.fill = fill;
  res.viewers = ev.lvl >= 3 ? +(Math.pow(c.rp[c.home] / 100, 6) * 3 * MARKET[c.home] * (0.75 + res.overall / 250) * (ev.kind === 'PPV' ? 0.6 : 1) * (ev.lvl === 5 ? 1.4 : 1)).toFixed(2) : 0;
  const allIds = [...new Set(segs.flatMap(segIds))];
  const fee = ev.lvl >= 1 ? tvFee(c, ev.lvl) : 0;
  res.rev = { tv: ev.kind !== 'PPV' ? Math.round((fee + (ev.kind === 'TV' ? intlFee(c) : 0)) * 10) / 10 : 0, gate: +(res.att * priceFor(ev.cap, R, ev.major)).toFixed(1), ppv: ev.kind === 'PPV' && ev.lvl >= 1 ? +(fee * (ev.lvl >= 3 ? 2.6 : 3) * (0.6 + res.overall / 150)).toFixed(1) : 0, merch: +(res.att * 0.004 * (1 + avg(allIds.map(i => popIn(G.w[i], R))) / 50)).toFixed(1) };
  const ppa = allIds.reduce((a, i) => { const w = G.w[i]; return a + (w.co === ev.co ? (w.ppa ? w.sal : 0) : askPPA(w, ev.co)); }, 0);
  const travel = (R !== c.home ? rentFor(ev.cap) * 0.6 + allIds.length * (0.15 + tierOf(c) * 3) : 0) * (ev.tour ? 0.45 : 1);
  res.costs = { prod: PROD[ev.lvl] * (ev.kind === 'PPV' ? 2 : 1), venue: rentFor(ev.cap) * (ev.major ? 1.2 : 1), talent: ppa, travel };
  res.cost = +(res.costs.prod + res.costs.venue + res.costs.talent + res.costs.travel).toFixed(1);
  const income = res.rev.tv + res.rev.gate + res.rev.ppv + res.rev.merch;
  res.profit = +(income - res.cost).toFixed(1); c.money += res.profit; c.weekRev += income; c.weekCost += res.cost;
  c.ratings.push(res.overall); if (c.ratings.length > 12) c.ratings.shift();
  res.popBefore = { ...c.rp };
  exposure(c, ev, res);
  res.popAfter = { ...c.rp };
  allIds.forEach(i => { const d = G.w[i].pop - before[i]; if (Math.abs(d) >= 0.05) res.movers[i] = +d.toFixed(1); });
  G.results[ev.id] = res;
  sponsorShow(ev, segs, res);
  if (ev.co !== G.player) {
    const top = res.segs[res.segs.length - 1];
    if (c.pop >= 30 || ev.kind === 'PPV') news(`${c.short} ${ev.name}: rated ${res.overall} (${grade(res.overall)}). Main event: ${top ? top.text : '—'}`, ev.co);
    pruneResults(ev.co);
  } else pruneResults(ev.co, 40);
  return res;
}
// Company popularity: every show pulls regional popularity toward a target set by quality and reach
function exposure(c, ev, res) {
  const q = 0.45 + 0.55 * clamp((res.overall - 20) / 45, 0, 1.3);
  const sat = r => maxLvl(c) < 3 ? 1 : Math.max(0.75, 1 - 0.08 * Object.values(G.cos).filter(o => o !== c && o.rp[r] > c.rp[r] && o.rp[r] >= 40 && maxLvl(o) >= 3).length);
  const move = (r, T, k, soft) => { const d = T - c.rp[r]; c.rp[r] = clamp(c.rp[r] + d * (d < 0 ? k * (soft ? 0 : 0.6) : k), 0.5, 100); };
  const liveCeil = clamp(6 * Math.log(Math.max(res.att, 20)) - 7, 0, 62);
  move(ev.region, liveCeil * q, (ev.major ? 0.03 : 0.015) * (ev.tour ? 1.6 : 1), true);
  if (ev.lvl > 0) for (const r of RK) move(r, Math.max(ceilFor(ev.lvl, r === c.home, c, r), ev.kind !== 'LIVE' ? intlCeil(c, r) : 0) * q * sat(r), ev.kind === 'PPV' ? 0.011 : ev.kind === 'TV' ? 0.006 : 0.0045, false);
  syncCo(c);
}
function pruneResults(co, keep = 8) { const ks = Object.keys(G.results).filter(k => k.startsWith(co + '-')).sort((a, b) => G.results[a].day - G.results[b].day); while (ks.length > keep) delete G.results[ks.shift()]; }

function applySegment(s, r, ev, out, main) {
  const R = ev.region; const ids = segIds(s), mult = main ? 1.4 : 1, ppv = ev.kind === 'PPV' ? 1.3 : 1;
  const label = G.cos[ev.co].short + ' ' + ev.name;
  const PF = w => PUSH[pushOf(w, ev.co)]; const multi = s.type === 'match' && MULTI.includes(s.mt);
  ids.forEach(i => { const w = G.w[i]; w.last = G.day; w.mor = clamp(w.mor + 2, 0, 100); const d = (r - (38 + popIn(w, R) * 0.4)) / 30 * mult * (multi ? 0.4 : 1); popAdj(w, d * (d > 0 ? PF(w).gain : PF(w).loss), ev); const m = mgrOf(w); if (m && d > 0) popAdj(m, d * 0.3, ev); });
  const H = (w, res) => { w.hist.unshift({ d: G.day, e: label, t: out.text, r, res }); if (w.hist.length > 15) w.hist.pop(); yStat(w, r, res, s); };
  if (s.type === 'match') {
    const t = s.time;
    ids.forEach(i => { const w = G.w[i]; w.cond = clamp(w.cond - t * 1.4 * (1.15 - w.a.stamina / 30), 5, 100); });
    if (s.winner >= 0) {
      s.sides.forEach((sd, k) => sd.forEach(i => {
        const w = G.w[i]; if (!w) return;
        if (k === s.winner) { w.rec.w++; popAdj(w, (multi ? (s.mt === 'rumble' ? 3 : 1.5) : 0.6) * mult * ppv * PF(w).gain, ev); w.mom = clamp(w.mom + 6 * ppv, -50, 50); }
        else { w.rec.l++; if (!multi) popAdj(w, -(r >= 80 ? 0.15 : 0.5) * mult * PF(w).loss, ev); w.mom = clamp(w.mom - 5, -50, 50); w.mor = clamp(w.mor - 1, 0, 100); }
        H(w, k === s.winner ? 'W' : 'L');
      }));
    } else s.sides.flat().forEach(i => { const w = G.w[i]; if (!w) return; w.rec.d++; H(w, 'D'); });
    const T = s.title && G.titles[s.title];
    if (T && s.winner >= 0) {
      const ws = s.sides[s.winner];
      const retained = T.holder.length && T.holder.every(h => ws.includes(h));
      if (!retained && !['dq', 'co', 'nc'].includes(s.finish)) {
        const newH = T.tag ? ws.slice(0, T.size || 2) : [ws[0]];
        const last = T.reigns[T.reigns.length - 1]; if (last && last.to === null) last.to = G.day;
        T.holder = newH; T.since = G.day; T.reigns.push({ h: [...newH], n: names(newH), from: G.day, to: null, def: 0 });
        newH.forEach(i => { popAdj(G.w[i], 3, ev); G.w[i].mom = clamp(G.w[i].mom + 10, -50, 50); });
        out.text += ` NEW ${T.name.toUpperCase()}!`; out.titleChange = true;
        const msg = `${names(newH)} won the ${T.name} at ${label}.`;
        news(msg, ev.co); if (ev.co !== G.player && T.tier === 1 && G.cos[ev.co].pop >= 50) mail('News Desk', `Title change in ${G.cos[ev.co].short}`, msg);
      } else { out.text += ` (${T.name} retained)`; const lr = T.reigns[T.reigns.length - 1]; if (retained && lr && lr.to === null) lr.def = (lr.def || 0) + 1; }
      T.prestige = clamp(T.prestige + (r - 58) / 22, 5, 100);
    }
    if (!multi) for (let i = 0; i < ids.length; i++) for (let j = i + 1; j < ids.length; j++) { const f = feudBetween(ids[i], ids[j]); if (f) f.heat = clamp(f.heat + (f.payoff && !isPayoffEvent(f, ev) ? 3 : 6) + (r - 55) / 6, 0, 100); }
    ids.forEach(i => {
      const w = G.w[i]; const p = 0.0045 * t / 10 * (w.cond < 50 ? 2 : 1) * (w.a.tough < 9 ? 1.5 : 1) * (STIPS[s.stip || 'none'] || STIPS.none)[2] * (multi ? 0.5 : 1);
      if (Math.random() < p) {
        w.inj = Math.random() < 0.05 ? rint(120, 300) : rint(7, 60); out.text += ` ${w.name} was ${w.inj >= 120 ? 'seriously ' : ''}injured during the match.`; careerInjury(w, w.inj);
        if (w.co === G.player) mail('Medical Team', `${w.name} injured`, `${w.name} picked up an injury during ${ev.name} and is expected to miss around ${Math.ceil(w.inj / 7)} week(s).\n\nAny titles they hold remain on them unless you vacate.`, { wid: w.id });
      }
    });
  } else {
    if (s.b) { const f = addFeud(ev.co, s.a, s.b, 20); f.heat = clamp(f.heat + (s.type === 'angle' ? 14 : 9) + (r - 55) / 8, 0, 100); }
    if (s.type === 'angle') { const a = G.w[s.a]; if (a) a.mom = clamp(a.mom + 3, -50, 50); }
    ids.forEach(i => H(G.w[i], '—'));
  }
  storyHook(s, r, ev, out); titleHook(s, out, ev);
  if (s.tour) tourResult(s.tour.tid, s.tour.mid, s.winner, r);
  recordMatch(s, r, ev, out.text);
}
function buildCard(ev) {
  const co = ev.co, ppv = ev.kind === 'PPV', R = ev.region;
  const pool = active(co).filter(w => w.cond > 35 && !w.nw && brandOK(w, ev)).map(w => ({ w, k: popIn(w, R) + w.mom / 3 + rnd(-8, 8) })).sort((a, b) => b.k - a.k).map(x => x.w);
  const used = new Set(), segs = [];
  const free = w => w && !used.has(w.id) && w.inj <= 0 && inRoster(w, co) && w.last !== G.day && brandOK(w, ev);
  const take = ws => ws.forEach(w => used.add(w.id));
  const nMatch = ppv ? (pool.length >= 18 ? 7 : 6) : ev.kind === 'TV' ? (ev.len >= 150 && pool.length >= 24 ? 7 : ev.len >= 100 && pool.length >= 16 ? 6 : 5) : clamp(Math.floor(pool.length / 2.4), 3, 6);
  const decide = (sides, T, inst) => {
    const sc = sides.map(sd => -repeatPen(sd, inst) + avg(sd.map(i => popIn(G.w[i], R) + G.w[i].mom * 0.5 + PUSH[pushOf(G.w[i], co)].win * 0.6)) + rnd(0, 22) + (T && T.holder.length && T.holder.every(h => sd.includes(h)) ? (ppv ? 10 : 22) : 0));
    return sc.indexOf(Math.max(...sc));
  };
  // promised blow-offs come first: fans were told these matches would happen tonight
  for (const f of G.feuds.filter(f => f.co === co && f.status !== 'paid' && isPayoffEvent(f, ev))) {
    const a = G.w[f.a], b = G.w[f.b]; if (!free(a) || !free(b)) continue;
    take([a, b]); const sides = [[a.id], [b.id]];
    const T = f.title && G.titles[f.title] && G.titles[f.title].holder.length && [a.id, b.id].includes(G.titles[f.title].holder[0]) ? f.title : '';
    segs.push({ type: 'match', mt: 'singles', stip: f.stip || 'none', sides, title: T, time: rint(15, 22), finish: 'clean', winner: decide(sides, T && G.titles[T]), big: true });
  }
  aiBookingExtras(ev, segs, free, take, (sides, inst) => decide(sides, null, inst));
  const ts = titlesOf(co).filter(T => T.holder.length && T.holder.every(h => free(G.w[h])));
  for (const T of ts) {
    if (!(ppv ? Math.random() < 0.8 : Math.random() < (ev.kind === 'TV' ? 0.25 : 0.35))) continue;
    const hs = T.holder.map(h => G.w[h]);
    if (T.tag && (T.size || 2) === 3) {
      const ch = pool.filter(w => free(w) && w.g === T.div && !T.holder.includes(w.id)).slice(0, 3);
      if (ch.length < 3) continue; take(hs); take(ch);
      const sides = [T.holder.slice(), ch.map(w => w.id)]; segs.push({ type: 'match', mt: 'trios', sides, title: T.id, time: rint(10, 15), finish: 'clean', winner: decide(sides, T) });
    } else if (T.tag) {
      const tm = Object.values(G.teams).find(t => t.co === co && t.m.every(m => free(G.w[m])) && !t.m.some(m => T.holder.includes(m) || heldBy(m).some(x => x.tag)) && G.w[t.m[0]].g === T.div);
      if (!tm) continue; take(hs); take(tm.m.map(m => G.w[m]));
      const sides = [T.holder.slice(), tm.m.slice()]; segs.push({ type: 'match', mt: 'tag', sides, title: T.id, time: rint(10, 16), finish: 'clean', winner: decide(sides, T) });
    } else {
      let ch = T.contender && G.w[T.contender]; const f = G.feuds.find(f => (f.a === hs[0].id || f.b === hs[0].id));
      if (!free(ch) && f) ch = G.w[f.a === hs[0].id ? f.b : f.a];
      if (!free(ch) || ch.g !== T.div || heldBy(ch.id).length) ch = pool.find(w => free(w) && w.g === T.div && w.id !== hs[0].id && !heldBy(w.id).length && (T.tier === 1 ? true : w.pop < hs[0].pop + 10));
      if (!ch) continue; take([hs[0], ch]);
      const sides = [[hs[0].id], [ch.id]];
      segs.push({ type: 'match', mt: 'singles', stip: ppv && Math.random() < 0.2 ? pick(['ladder', 'street', 'cage', 'lms', 'iquit']) : (f && isPayoffEvent(f, ev) ? f.stip : 'none'), sides, title: T.id, time: T.tier === 1 ? rint(16, ppv ? 28 : 20) : rint(10, 16), finish: 'clean', winner: decide(sides, T) });
    }
  }
  for (const T of titlesOf(co).filter(T => !T.holder.length && !T.tag)) {
    const cands = pool.filter(w => free(w) && w.g === T.div && !heldBy(w.id).length).slice(0, 2);
    if (cands.length === 2 && (ppv || Math.random() < 0.5)) { take(cands); const sides = cands.map(w => [w.id]); segs.push({ type: 'match', mt: 'singles', sides, title: T.id, time: rint(12, 18), finish: 'clean', winner: decide(sides) }); }
  }
  for (const f of G.feuds.filter(f => f.co === co)) {
    if (segs.filter(s => s.type === 'match').length >= nMatch) break;
    const a = G.w[f.a], b = G.w[f.b];
    const pay = isPayoffEvent(f, ev);
    if (free(a) && free(b) && (pay || (ppv && (!f.payoff || Math.random() < 0.4)) || Math.random() < (f.payoff ? 0.15 : 0.45))) { take([a, b]); const sides = [[a.id], [b.id]]; segs.push({ type: 'match', mt: 'singles', stip: pay ? (f.stip || 'none') : 'none', sides, time: pay ? rint(15, 22) : rint(10, 16), finish: pay ? 'clean' : Math.random() < 0.25 ? pick(['dq', 'int', 'cheat']) : 'clean', winner: decide(sides), big: pay }); }
    else if (free(a) && free(b) && Math.random() < 0.75) { take([a, b]); const ang = Math.random() < 0.5; segs.push({ type: ang ? 'angle' : 'promo', kind: ang ? (f.payoff ? pick(['attack', 'attack', 'contract']) : 'challenge') : undefined, a: a.id, b: b.id, time: rint(4, 8) }); }
  }
  const tms = Object.values(G.teams).filter(t => t.co === co && t.m.every(m => free(G.w[m])));
  if (tms.length >= 2 && segs.filter(s => s.type === 'match').length < nMatch) { const [x, y] = tms.sort(() => Math.random() - 0.5); take([...x.m, ...y.m].map(m => G.w[m])); const sides = [x.m.slice(), y.m.slice()]; segs.push({ type: 'match', mt: 'tag', sides, time: rint(8, 13), finish: 'clean', winner: decide(sides) }); }
  const women = () => pool.filter(w => free(w) && w.g === 'F');
  let wm = segs.filter(s => s.type === 'match' && G.w[s.sides[0][0]].g === 'F').length;
  while (wm < (ppv ? 2 : 1) && women().length >= 2 && segs.filter(s => s.type === 'match').length < nMatch + 1) { const [a, b] = women(); take([a, b]); const sides = [[a.id], [b.id]]; segs.push({ type: 'match', mt: 'singles', sides, time: rint(8, 14), finish: 'clean', winner: decide(sides) }); wm++; }
  let guard = 0;
  while (segs.filter(s => s.type === 'match').length < nMatch && guard++ < 20) {
    const f = pool.filter(free); if (f.length < 2) break;
    const a = f[Math.min(f.length - 1, rint(0, 4))]; const b = f.filter(x => x.id !== a.id && x.g === a.g)[rint(0, 3)];
    if (!b) { used.add(a.id); continue; }
    take([a, b]); const sides = [[a.id], [b.id]];
    segs.push({ type: 'match', mt: 'singles', sides, time: ev.len >= 150 ? rint(9, 15) : rint(6, 12), finish: Math.random() < 0.1 ? 'cheat' : 'clean', winner: decide(sides) });
  }
  const star = pool.find(free); if (star && !ppv) { used.add(star.id); segs.unshift({ type: 'promo', a: star.id, b: '', time: rint(5, 9) }); }
  const score = s => s.type !== 'match' ? -1 : avg(segIds(s).slice(0, 6).map(i => popIn(G.w[i], R))) + (s.title ? (G.titles[s.title].tier === 1 ? 30 : 6) : 0) + (s.big ? 40 : 0);
  const first = segs[0] && segs[0].type === 'promo' && !segs[0].b ? [segs.shift()] : [];
  const rest = segs.sort(() => Math.random() - 0.5);
  if (!rest.length) return first;
  const mainIdx = rest.reduce((bi, s, i) => score(s) > score(rest[bi]) ? i : bi, 0);
  const me = rest.splice(mainIdx, 1);
  if (me[0] && me[0].type === 'match') me[0].time = Math.max(me[0].time, ppv ? 22 : 16);
  const card = [...first, ...rest, ...me];
  aiCashIns(card, co);
  let tot = card.reduce((a, s) => a + s.time, 0);
  while (tot > ev.len - 8 && card.length > 3) { const s = card.find(s => s.time > 6 && s !== me[0]); if (!s) break; s.time--; tot--; }
  return card;
}

// ===== Time =====
function playerPending() { return eventsOn(G.player, G.day).filter(e => !G.results[e.id]); }
function advanceDay() {
  for (const co in G.cos) if (co !== G.player) for (const ev of eventsOn(co, G.day)) if (!G.results[ev.id]) { const card = buildCard(ev); if (card.length >= 2) runShow(ev, card); }
  G.custom = G.custom.filter(e => e.day >= G.day - 1 || G.results[e.id]);
  G.day++;
  tourDaily();
  for (const w of Object.values(G.w)) {
    w.cond = clamp(w.cond + 6, 0, 100);
    if (w.inj > 0) { w.inj--; if (w.inj === 0 && w.co === G.player) mail('Medical Team', `${w.name} cleared to compete`, `${w.name} has been medically cleared and is available for booking again.`, { wid: w.id }); }
  }
  if (dow(G.day) === 1) weekly();
}

function weekly() {
  const wk = Math.floor(G.day / 7);
  businessWeekly();
  for (const co in G.cos) {
    const c = G.cos[co]; const pay = roster(co).reduce((a, w) => a + (w.co === co && !w.ppa ? w.sal : 0), 0) / 52;
    const overhead = 0.03 + Math.pow(tierOf(c), 2) * 130; // office, staff, travel admin
    c.money -= pay + overhead; c.weekCost += pay + overhead;
    if (co === G.player) { G.fin.push({ wk, rev: +c.weekRev.toFixed(1), cost: +c.weekCost.toFixed(1), bal: +c.money.toFixed(1), pay: +pay.toFixed(1) }); if (G.fin.length > 104) G.fin.shift(); }
    c.weekRev = 0; c.weekCost = 0;
    for (const r of RK) c.rp[r] = clamp(c.rp[r] * 0.9993, 0.5, 100);
    if (co !== G.player && c.money < -50 - tierOf(c) * 20000) { c.money = 20 + tierOf(c) * 10000; if (c.pop > 25) news(`${c.short} has secured new investment to stay afloat.`, co); }
    syncCo(c);
  }
  for (const w of Object.values(G.w)) {
    w.mom = Math.round(w.mom * 0.82);
    if (w.co === 'FA') { for (const r of RK) w.rp[r] = clamp(w.rp[r] * 0.997, 1, 100); syncW(w); continue; }
    const c = G.cos[w.co];
    if (G.day - w.last > 14) { for (const r of RK) w.rp[r] = clamp(w.rp[r] * 0.995, 1, 100); }
    else { for (const r of RK) w.rp[r] = clamp(w.rp[r] * 0.998, 1, 100); const L = maxLvl(c); if (L >= 3) for (const r of RK) { const T = c.rp[r] * 0.75; if (w.rp[r] < T) w.rp[r] += 0.025 * (T - w.rp[r]) * (L - 2); } }
    syncW(w);
    w.wk--;
    if (w.co === G.player) {
      if (w.wk === 8 || w.wk === 3) mail('Talent Relations', `${w.name}: contract expiring`, `${w.name}'s contract expires in ${w.wk} weeks. Current deal: ${payStr(w)}.\n\nOpen the profile to offer a renewal, or let them walk.`, { wid: w.id });
      if (w.mor < 30 && Math.random() < 0.25) mail(w.name, 'Unhappy with my position', `I'm not happy with how I'm being used. I want to be on the shows and I want a real storyline. If nothing changes I won't be re-signing.`, { wid: w.id });
    }
    if (w.wk <= 0) {
      if (w.co !== G.player && Math.random() < (w.pop > 30 ? 0.75 : 0.45) && w.age < 50) { w.wk = rint(52, 156); w.sal = w.ppa ? askPPA(w, w.co) : askSalary(w, w.co); }
      else { const old = w.co; leave(w); if (G.cos[old].pop > 35) news(`${w.name} has left ${G.cos[old].short} after their contract expired.`, old); if (old === G.player) mail('Talent Relations', `${w.name} has left`, `${w.name}'s contract expired and they are now a free agent.`, { wid: w.id }); }
    }
  }
  G.feuds.forEach(f => f.heat -= (3 - 0.4 * ((G.cos[f.co] && G.cos[f.co].creative) || 0)) * (isSplit(G.cos[f.co]) ? 0.5 : 1)); // split brands: each rivalry only gets one show a week
  G.feuds = G.feuds.filter(f => f.heat > 0 && G.w[f.a].co === f.co && G.w[f.b].co === f.co && (f.co === G.player || G.day - f.start < 84 || (f.payDay && G.day <= f.payDay + 2)));
  for (const co in G.cos) if (co !== G.player) aiFeuds(co, roster(co).length > 30 ? 4 : 2);
  // AI signings
  for (const co in G.cos) {
    if (co === G.player) continue; const c = G.cos[co];
    const target = Math.round(Math.max(c.target || 12, SIZE_ROSTER[sizeIdx(c)]) * (isSplit(c) ? 1.4 : 1)); // each brand needs its own roster
    let need = target - roster(co).length, n = 0;
    while (need-- > 0 && n++ < 3 && (c.money > 0 || roster(co).length < 8)) {
      const fa = Object.values(G.w).filter(w => w.co === 'FA' && (c.ppa ? askPPA(w, co) * 30 : askSalary(w, co)) < Math.max(c.money * 0.5, 15) && (c.pop < 45 ? w.home === c.home : true) && (co === 'NXT' ? w.age <= 32 && w.pop < 66 : true) && willing(w, c) < 1.6)
        .sort((a, b) => (popIn(b, c.home) + overall(b) * 3) - (popIn(a, c.home) + overall(a) * 3) + rnd(-10, 10))[0];
      if (!fa) break;
      { const ppa = !!c.ppa; sign(fa, co, ppa ? askPPA(fa, co) : askSalary(fa, co), rint(52, 156), ppa); if (c.pop >= 35 || fa.pop >= 45) news(`${c.short} has signed ${fa.name}.`, co); if (fa.pop > 60) mail('News Desk', `${fa.name} signs with ${c.short}`, `Free agent ${fa.name} has agreed a deal with ${c.name}.`, { wid: fa.id }); }
    }
  }
  for (const r of RK) { let n = Object.values(G.w).filter(w => w.co === 'FA' && w.gen && w.home === r).length; while (n++ < (G.world ? 6 : 12)) genProspect(r); }
  if (wk % 52 === 4) {
    for (const w of Object.values(G.w)) {
      w.age++; // development and decline happen week to week (backstage.js)
    }
    // retire very old free agents
    for (const w of Object.values(G.w)) if (w.co === 'FA' && (!w.alt || !w.alt.length) && (w.age > 52 || (w.gen && w.age > 34 && w.pop < 20))) delete G.w[w.id];
    touch();
  }
  backstageWeekly();
  legacyWeekly();
  if (wk % 4 === 1) creativePitch();
  bookingWeekly();
  if (wk % 4 === 2) broadcastMarket();
  if (wk % 4 === 0 && wk > 0) boardReview();
}

// TV / streaming offers and downgrades
function broadcastMarket() {
  for (const c of Object.values(G.cos)) {
    const L = maxLvl(c), home = c.rp[c.home];
    if (L >= 2 && home < THRESH[L] - 14) {
      const nl = L - 1; c.shows.forEach(s => { if (s.lvl > nl) s.lvl = nl; }); if (c.ppv && c.ppv.lvl > nl) c.ppv.lvl = nl; c.dist = Math.min(c.dist, nl);
      if (c.id === G.player) mail('Broadcast partner', 'Your broadcast deal has been downgraded', `With popularity falling to ${home.toFixed(0)} in ${REGIONS[c.home]}, your partner has moved you down to: ${LVL[nl]}.`, { go: 'company' });
      continue;
    }
    if (L >= 3) for (const r of RK) {
      if (r === c.home) continue; const cur = c.intl[r] || 0;
      if (cur >= 2 && c.rp[r] < THRESH[cur] - 26) { c.intl[r] = cur - 1; if (c.id === G.player) mail('Broadcast partner', `${REGIONS[r]} deal downgraded`, `Your ${REGIONS[r]} partner has cut back to: ${LVL[cur - 1]}.`, { go: 'company' }); continue; }
      const il = Math.max(2, cur + 1); if (il > 4 || il > L || sizeIdx(c) < 4 || c.rp[r] < THRESH[il] - 16 || avg(c.ratings) < OFFER_RATING[il]) continue;
      if (c.id === G.player) { const key = r + il; if (G.offers[key]) continue; G.offers[key] = true;
        mail('Broadcast partner', `Offer: ${LVL[il]} in ${REGIONS[r]}`, `A broadcaster in ${REGIONS[r]} wants to air ${c.short}'s television.\n\nEstimated fee: ${money(FEE[il] * MARKET[r] / MARKET.NA * Math.pow(c.rp[r] / 60, 2) * 0.5)} per weekly show at today's popularity there (${c.rp[r].toFixed(0)}).\nReach: great shows can push your ${REGIONS[r]} popularity towards ${Math.round(intlCeil({ intl: { [r]: il }, home: c.home }, r))}.\n\nThis is how a promotion breaks into new countries without moving there.`, { offer: il, region: r }); }
      else if (il <= 3 && sizeIdx(c) >= 4 && Math.random() < 0.02) { c.intl[r] = il; if (c.pop >= 40) news(`${c.short} lands a ${LVL[il].toLowerCase()} deal in ${REGIONS[r]}.`, c.id); }
    }
    if (L >= 5 || L < 1) continue;
    const nl = L + 1;
    if (home < THRESH[nl] || (nl === 5 && power(c) < 54) || avg(c.ratings) < OFFER_RATING[nl]) continue;
    if (c.id === G.player) {
      if (G.offers[nl]) continue;
      G.offers[nl] = true;
      const fee = tvFee(c, nl);
      mail('Broadcast partner', `Offer: ${LVL[nl]}`, `A ${LVL[nl].toLowerCase()} partner wants to carry ${c.short}.\n\nEstimated fee: ${money(fee)} per broadcast (rises and falls with your popularity).\nProduction costs at this level: about ${money(PROD[nl])} per broadcast.\nReach: up to ${CEIL[nl][0]} popularity at home and ${CEIL[nl][1]} abroad from great shows.\n\n${nl >= 3 ? 'This needs a weekly television show. If you don’t have one, accepting will create it.' : 'All your events will stream on the partner platform.'}`, { offer: nl });
    } else if (Math.random() < 0.12) acceptOffer(c, nl);
  }
}
function acceptOffer(c, nl, opts = {}) {
  if (nl <= 2) { c.dist = nl; c.shows.forEach(s => { s.lvl = Math.max(s.lvl || 0, nl); }); if (c.ppv) c.ppv.lvl = Math.max(c.ppv.lvl, nl); }
  else {
    const weekly = c.shows.filter(s => (s.every || 1) === 1);
    if (weekly.length) weekly.forEach(s => s.lvl = Math.max(s.lvl, nl));
    else c.shows.push({ name: opts.name || c.short + ' Weekly', dow: opts.dow ?? 4, every: 1, off: 0, lvl: nl, cap: opts.cap || VENUES[Math.max(2, venueIdx(demand({ co: c.id, region: c.home, major: false }) * 0.8))][1], len: 120 });
    c.shows.forEach(s => { if (s.every !== 1) s.lvl = Math.max(s.lvl, Math.min(nl, 2)); });
    if (c.ppv) c.ppv.lvl = Math.max(c.ppv.lvl, nl); else c.ppv = { dow: 0, every: 4, off: (Math.floor(G.day / 7) + 2) % 4, lvl: nl, cap: VENUES[Math.min(9, venueIdx(demand({ co: c.id, region: c.home, major: true })))][1], len: 180, names: [c.short + ' Uprising', c.short + ' Breakthrough', c.short + ' Summer Slaughter', c.short + ' Final Chapter', c.short + ' Homecoming', c.short + ' Supershow'] };
    c.dist = Math.max(c.dist, 2);
  }
  if (c.pop >= 25) news(`${c.short} has agreed a ${LVL[nl].toLowerCase()} deal.`, c.id);
}

function leave(w, co) {
  co = co || w.co; if (co === 'FA') return;
  if (w.alt) w.alt = w.alt.filter(a => a !== co);
  if (w.co === co) { if (w.alt && w.alt.length) { w.co = w.alt.shift(); w.ppa = true; w.sal = askPPA(w, w.co); w.wk = rint(26, 104); } else { w.co = 'FA'; w.sal = 0; w.wk = 0; w.ppa = false; } }
  Object.values(G.titles).forEach(t => { if (t.co === co && t.holder.includes(w.id)) vacate(t); });
  Object.values(G.teams).forEach(t => { if (t.co === co && t.m.includes(w.id)) delete G.teams[t.id]; });
  G.feuds = G.feuds.filter(f => !(f.co === co && (f.a === w.id || f.b === w.id))); touch();
}
function vacate(t) { const last = t.reigns[t.reigns.length - 1]; if (last && last.to === null) last.to = G.day; t.holder = []; if (G.cos[t.co].pop > 30) news(`The ${t.name} has been vacated.`, t.co); }
function sign(w, co, sal, wk, ppa) {
  w.alt = w.alt || [];
  if (ppa && w.co !== 'FA' && w.co !== co && w.ppa) { if (!w.alt.includes(co)) w.alt.push(co); w.mor = clamp(w.mor + 5, 0, 100); touch(); return 'nonexclusive'; }
  if (w.co !== 'FA' && w.co !== co) { leave(w, w.co); w.alt = w.alt || []; if (w.co !== 'FA' && w.co !== co && !w.alt.includes(w.co)) w.alt.push(w.co); }
  w.alt = w.alt.filter(a => a !== co);
  if (!ppa) [...w.alt].forEach(a => leave(w, a));
  w.co = co; w.ppa = !!ppa; w.sal = +sal; w.wk = wk; w.mor = clamp(w.mor + 10, 0, 100); w.last = G.day - 1; delete w.br; assignBrand(w, G.cos[co]); touch();
}

function boardReview() {
  const c = G.cos[G.player]; const ar = avg(c.ratings.slice(-6));
  const recent = G.fin.slice(-4); const profit = recent.reduce((a, f) => a + f.rev - f.cost, 0);
  const broke = -25 - (G.startMoney || 0) * 0.25;
  if (G.owner) {
    if (c.money < broke) { G.over = true; mail('Your accountant', 'Bankrupt', `${c.name} has run out of money and can't pay its debts. The promotion has closed.\n\nStart a new game from Save & Settings.`); }
    else if (c.money < 0) mail('Your accountant', 'Cash warning', `You're overdrawn at ${money(c.money)}. If it falls below ${money(broke)} the promotion goes under. Cut costs: smaller venues, fewer or cheaper talent.`, { go: 'fin' });
    return;
  }
  const tgt = boardTarget(c);
  const d = clamp((ar - tgt) * 0.9, -12, 10) + (profit >= 0 ? 3 : -4) + (c.money < 0 ? -10 : 0);
  G.board = Math.round(clamp(G.board + d, 0, 100));
  const mood = G.board >= 75 ? 'delighted with' : G.board >= 55 ? 'satisfied with' : G.board >= 35 ? 'concerned about' : 'very unhappy with';
  mail('Board of Directors', 'Monthly board review', `The board is ${mood} the direction of the company.\n\nAverage show rating (recent): ${ar.toFixed(1)} (target ${tgt})\nProfit over the last 4 weeks: ${money(profit)}\nBank balance: ${money(c.money)}\n\nBoard confidence: ${G.board}%${G.board < 25 ? '\n\nThis is a warning: if things do not improve quickly, the board will look for a new booker.' : ''}`, { go: 'company' });
  if (G.board <= 8 || c.money < -tierOf(c) * 40000 - 50) { G.over = true; mail('Board of Directors', 'You have been relieved of your duties', `The board has decided to part ways with you. Thank you for your service.\n\nYou can start a new game from Save & Settings.`); }
}

function evalOffer(w, amt, wk, ppa) {
  const ask = ppa ? askPPA(w, G.player) : askSalary(w, G.player); const c = G.cos[G.player];
  if (w.co !== 'FA' && w.co !== G.player && w.wk > 8) return { ok: false, msg: `${w.name} is under contract with ${G.cos[w.co].short} for another ${w.wk} weeks and won't negotiate until 8 weeks remain.` };
  if (w.co === G.player && w.wk > 26) return { ok: false, msg: `${w.name} still has ${w.wk} weeks on their deal and doesn't want to renegotiate yet.` };
  if (!ppa && sizeIdx(c) < 3 && w.pop < 40) { /* fine */ }
  let f = 1 - Math.max(0, c.pop - 60) / 300;
  if (w.co === G.player) f += (60 - w.mor) / 150;
  if (wk >= 104 && w.age > 38) f -= 0.05; if (wk <= 26) f += 0.05;
  if (ppa && w.co !== 'FA' && w.co !== G.player && G.cos[w.co] && !G.cos[w.co].ppa) f += 0.25; // stepping down from a salaried job
  const need = +(ask * f).toFixed(2);
  if (amt >= need) return { ok: true, msg: `${w.name} has accepted ${ppa ? money(amt) + ' per appearance' : money(amt) + '/yr'} for ${wk} weeks.` };
  if (amt >= need * 0.85) return { ok: false, counter: need, msg: `${w.name}'s people say they're close, but want ${money(need)}${ppa ? ' per appearance' : '/yr'}.` };
  return { ok: false, msg: `${w.name} rejected the offer. They're looking for something nearer ${money(need)}${ppa ? ' per appearance' : '/yr'}.` };
}
