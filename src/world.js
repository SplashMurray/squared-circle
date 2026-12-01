// ===== IMPORTED WORLD (TEW real-world mod → world.json) =====
let WORLD = null;
const WA = ['brawl', 'tech', 'aerial', 'power', 'psych', 'safety', 'char', 'mic', 'acting', 'look', 'star', 'stamina', 'tough', 'athl'];
const PALETTE = ['#e4572e', '#29a0b1', '#7c3aed', '#16a34a', '#db2777', '#2563eb', '#ca8a04', '#0d9488', '#dc2626', '#9333ea'];
const palette = id => PALETTE[hash(id) % PALETTE.length];

async function loadWorld(onProgress) {
  if (typeof window !== 'undefined' && window.WORLD_DATA) { WORLD = window.WORLD_DATA; return true; }
  try {
    const r = await fetch('world.json');
    if (!r.ok) throw new Error(r.status);
    const reader = r.body && r.body.getReader ? r.body.getReader() : null;
    if (!reader) { WORLD = await r.json(); return true; }
    const chunks = []; let got = 0;
    for (;;) { const { done, value } = await reader.read(); if (done) break; chunks.push(value); got += value.length; onProgress && onProgress(got); }
    const all = new Uint8Array(got); let o = 0; for (const c of chunks) { all.set(c, o); o += c.length; }
    WORLD = JSON.parse(new TextDecoder().decode(all));
    return true;
  } catch (e) { WORLD = null; return false; }
}

function createCustomCompany(custom) {
  let id = (custom.short.toUpperCase().replace(/[^A-Z0-9]/g, '') || 'NEW').slice(0, 6); while (G.cos[id]) id += 'X';
  setupCompany({ id, name: custom.name, short: custom.short, color: custom.color, color2: custom.color2, home: custom.region, base: custom.base || REGIONS[custom.region], money: custom.money, target: 12, ppa: true, rp: Object.fromEntries(RK.map(r => [r, r === custom.region ? 4 : 0.5])), shows: [], ppv: null, dist: 0, intl: {}, own: true });
  [[custom.short + ' World Championship', 'M', 0, 1], [custom.short + ' Women’s Championship', 'F', 0, 1], [custom.short + ' Tag Team Championship', 'M', 1, 2]].forEach(([name, div, tag, tier]) => { const tid = nid('c'); G.titles[tid] = { id: tid, co: id, name, div, tag: !!tag, tier, prestige: 20, holder: [], since: 0, reigns: [] }; });
  G.player = id; G.owner = true; G.startMoney = custom.money;
  return id;
}

function newWorldGame(player, booker, custom) {
  G = { v: 3, world: WORLD.source, day: 0, player, booker: booker || 'You', cos: {}, w: {}, teams: {}, titles: {}, stables: {}, feuds: [], inbox: [], news: [], results: {}, cards: {}, custom: [], fin: [], nid: 1, board: 70, over: false, owner: false, offers: {}, rv: 0 };
  for (const c0 of WORLD.cos) {
    const c = JSON.parse(JSON.stringify(c0));
    c.color = c.color || palette(c.id); c.color2 = '#141414';
    c.rp = Object.fromEntries(RK.map(r => [r, Math.max(0.5, c.rp[r] ?? 0.5)]));
    setupCompany(c);
  }
  const ids = [];
  for (const r of WORLD.w) {
    const a = {}; WA.forEach((k, j) => a[k] = r.a[j]);
    const rp = {}; RK.forEach((k, j) => rp[k] = Math.max(1, r.rp[j] || 1));
    const w = { id: nid('w'), name: r.n, g: r.g, age: r.age, nat: r.nat, home: RK.includes(r.home) ? r.home : 'EU', style: r.st, align: r.al, co: G.cos[r.co] ? r.co : 'FA', alt: (r.alt || []).filter(x => G.cos[x] && x !== r.co), a, rp, pic: r.pic, occ: !!r.occ, nw: !!r.nw, gim: r.gim && r.gim[0] ? { name: r.gim[0], r: r.gim[1] } : null, mom: 0, mor: 70, cond: 100, inj: 0, rec: { w: 0, l: 0, d: 0 }, hist: [], last: -99 };
    syncW(w);
    if (w.co === 'FA' && w.alt.length) w.co = w.alt.shift();
    if (w.co !== 'FA') { w.ppa = w.co === r.co ? !!r.ppa : true; w.sal = w.ppa ? askPPA(w, w.co) : askSalary(w, w.co); w.wk = r.wk > 0 ? r.wk : rint(26, 104); } else { w.ppa = false; w.sal = 0; w.wk = 0; }
    G.w[w.id] = w; ids.push(w.id);
  }
  touch();
  WORLD.w.forEach((r, i) => { if (r.mgr != null && ids[r.mgr] && G.w[ids[i]]) G.w[ids[i]].mgr = ids[r.mgr]; });
  for (const id of ids) { const w = G.w[id]; if (w.gim) w.gim.fit = gimFit(w, w.gim.name) ?? w.gim.r; }
  for (const [co, name, m] of WORLD.teams) { const id = nid('t'); G.teams[id] = { id, co, name, m: m.map(i => ids[i]) }; }
  for (const [co, name, m, logo] of WORLD.stables) { const id = nid('s'); G.stables[id] = { id, co, name, m: m.map(i => ids[i]), logo }; }
  for (const t of WORLD.titles) {
    const id = nid('c'); const holder = t.holder.map(i => ids[i]).filter(h => G.w[h] && inRoster(G.w[h], t.co));
    G.titles[id] = { id, co: t.co, name: t.name, div: t.div, tag: t.tag, size: t.size || (t.tag ? 2 : 1), tier: t.tier, prestige: t.prestige, holder, since: -t.since, reigns: holder.length ? [{ h: [...holder], from: -t.since, to: null }] : [], pic: t.pic };
  }
  if (custom) player = createCustomCompany(custom);
  for (const r of RK) for (let i = 0; i < 6; i++) genProspect(r);
  for (const co in G.cos) aiFeuds(co, roster(co).length > 30 ? 4 : 2);
  bookingInit(WORLD.tourneys || []);
  backstageInit(ids);
  legacyInit(ids);
  const c = G.cos[player];
  if (G.owner) mail('Your accountant', `${c.name} is open for business`, `Congratulations — you now own and book ${c.name}, based in ${c.base}.\n\nYou start with ${money(c.money)}, no roster, no TV and almost no fans. Here's how promotions grow:\n\n1. Sign wrestlers from Talent Search. Local prospects are cheap; established names cost far more to a tiny company. Many indie wrestlers will work for you on a non-exclusive, per-appearance basis while keeping their other bookings.\n2. Book events in Schedule → Book an event. Start small: a pub back room or social club. Empty seats hurt the atmosphere.\n3. Launch a streaming channel (Company & Board) so people beyond the room can see you.\n4. Great shows grow your popularity in the region you run in. As you grow, streaming partners and TV networks will come calling.\n5. Tour other regions to build fans there. Global status needs strong popularity across several regions.\n\nRealistically, going from a back room to a global brand takes well over a decade of great booking. If the balance falls below ${money(-25 - c.money * 0.25)} you're bankrupt.`, { go: 'schedule' });
  else mail('Board of Directors', `Welcome to ${c.short}`, `Welcome aboard, ${G.booker}.\n\nThe board has appointed you Head Booker of ${c.name}. Put on great shows, grow the company's popularity across its regions, and keep the finances healthy.\n\nThe board expects an average show rating of at least ${boardTarget(c)} and will review confidence every four weeks.\n\nThis world comes from ${WORLD.source}: rosters, champions, tag teams and stables are as the mod had them at its release.`, { go: 'home' });
  mail('Talent Relations', 'Roster report', `Your roster has ${roster(player).length} wrestlers${roster(player).some(w => w.co !== player) ? `, ${roster(player).filter(w => w.co !== player).length} of them on non-exclusive deals who also work elsewhere` : ''}. Anyone under 8 weeks remaining on their deal can walk at expiry.`, { go: 'roster' });
  return G;
}

// ===== IndexedDB: saves & picture pack =====
let IDB = null;
function idb() {
  if (IDB) return IDB;
  IDB = new Promise((res, rej) => { try { const r = indexedDB.open('squared-circle', 1); r.onupgradeneeded = () => { r.result.createObjectStore('pics'); r.result.createObjectStore('save'); }; r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); } catch (e) { rej(e); } });
  return IDB;
}
async function idbPut(store, key, val) { const db = await idb(); return new Promise((res, rej) => { const tx = db.transaction(store, 'readwrite'); tx.objectStore(store).put(val, key); tx.oncomplete = () => res(true); tx.onerror = () => rej(tx.error); }); }
async function idbGet(store, key) { const db = await idb(); return new Promise((res, rej) => { const tx = db.transaction(store); const q = tx.objectStore(store).get(key); q.onsuccess = () => res(q.result); q.onerror = () => rej(q.error); }); }
async function idbClear(store) { const db = await idb(); return new Promise(res => { const tx = db.transaction(store, 'readwrite'); tx.objectStore(store).clear(); tx.oncomplete = () => res(true); }); }

const PICS = {};
const PICFOLDERS = { people: 'p', logos: 'l', belts: 'b', stables: 's' };
const picUrl = (kind, name) => name ? PICS[kind + ':' + String(name).toLowerCase()] || null : null;
async function loadStoredPics() {
  try {
    const db = await idb();
    await new Promise(res => { const tx = db.transaction('pics'); const cur = tx.objectStore('pics').openCursor(); cur.onsuccess = () => { const c = cur.result; if (c) { PICS[c.key] = URL.createObjectURL(c.value); c.continue(); } else res(); }; cur.onerror = () => res(); });
  } catch (e) { }
  return Object.keys(PICS).length;
}
function neededPics() {
  const s = new Set(); const src = WORLD || { w: [], cos: [], titles: [], stables: [] };
  src.w.forEach(w => w.pic && s.add('p:' + w.pic.toLowerCase()));
  src.cos.forEach(c => c.logo && s.add('l:' + c.logo.toLowerCase()));
  src.titles.forEach(t => t.pic && s.add('b:' + t.pic.toLowerCase()));
  src.stables.forEach(t => t[3] && s.add('s:' + t[3].toLowerCase()));
  return s;
}
// entries: [{path, blob(): Promise<Blob>}]
async function importPicEntries(entries, onProgress) {
  const need = neededPics(); const todo = [];
  for (const e of entries) {
    const parts = e.path.split('/'); if (parts.length < 2) continue;
    const kind = PICFOLDERS[parts[parts.length - 2].toLowerCase()]; if (!kind) continue;
    const key = kind + ':' + parts[parts.length - 1].toLowerCase();
    if (need.has(key) && !PICS[key]) todo.push([key, e]);
  }
  let done = 0;
  for (const [key, e] of todo) {
    const blob = await e.blob();
    PICS[key] = URL.createObjectURL(blob);
    try { await idbPut('pics', key, blob); } catch (err) { }
    if (++done % 50 === 0) onProgress && onProgress(done, todo.length);
  }
  return done;
}
async function importPicFolder(files, onProgress) {
  return importPicEntries([...files].map(f => ({ path: (f.webkitRelativePath || f.name).replace(/\\/g, '/'), blob: async () => f })), onProgress);
}
async function importPicZip(file, onProgress) {
  const load = src => new Promise((res, rej) => { const s = document.createElement('script'); s.src = src; s.onload = res; s.onerror = rej; document.head.appendChild(s); });
  if (!window.JSZip) await load('vendor/jszip.min.js').catch(() => load('https://cdnjs.cloudflare.com/ajax/libs/jszip/3.10.1/jszip.min.js'));
  onProgress && onProgress(0, 0, 'Reading the zip…');
  const zip = await JSZip.loadAsync(file);
  const entries = []; zip.forEach((path, f) => { if (!f.dir) entries.push({ path, blob: () => f.async('blob') }); });
  return importPicEntries(entries, onProgress);
}

// Build a small zip of only the images this world uses (handy for moving a pack from PC to Android)
async function exportTrimmedPack() {
  const load = src => new Promise((res, rej) => { const s = document.createElement('script'); s.src = src; s.onload = res; s.onerror = rej; document.head.appendChild(s); });
  if (!window.JSZip) await load('vendor/jszip.min.js').catch(() => load('https://cdnjs.cloudflare.com/ajax/libs/jszip/3.10.1/jszip.min.js'));
  const db = await idb(); const zip = new JSZip(); const dir = { p: 'People', l: 'Logos', b: 'Belts', s: 'Stables' };
  let n = 0;
  await new Promise(res => { const tx = db.transaction('pics'); const cur = tx.objectStore('pics').openCursor(); cur.onsuccess = () => { const c = cur.result; if (c) { const [k, name] = [c.key.slice(0, 1), c.key.slice(2)]; zip.file('SquaredCirclePack/' + dir[k] + '/' + name, c.value); n++; c.continue(); } else res(); }; cur.onerror = () => res(); });
  if (!n) return 0;
  const blob = await zip.generateAsync({ type: 'blob', compression: 'STORE' });
  const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = 'squared-circle-pictures.zip'; document.body.appendChild(a); a.click(); a.remove();
  return n;
}
