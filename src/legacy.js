// ===== A LIVING WORLD: careers, retirements, comebacks, legends, school classes, awards, Hall of Fame, dirt sheet =====

const yearOf = d => dateOf(d).getUTCFullYear();
const wAny = id => G.w[id] || (G.ret && G.ret[id]) || null;

// ---------- yearly stats (fed from runShow) ----------
function yStat(w, r, res, s) {
  const y = w.ys = w.ys || { m: 0, w: 0, l: 0, rs: 0, best: 0, p0: w.pop };
  if (s.type !== 'match') { y.seg = (y.seg || 0) + 1; return; }
  y.m++; y.rs += r; if (res === 'W') y.w++; else if (res === 'L') y.l++;
  if (r > y.best) y.best = r;
}
function recordMatch(s, r, ev, text) {
  if (s.type !== 'match' || r < 70) return;
  const L = G.moty = G.moty || [];
  L.push({ r: Math.round(r), t: text, ev: ev.name, co: ev.co, day: G.day, ids: s.sides.map(sd => [...sd]), y: yearOf(G.day), mt: s.mt });
  L.sort((a, b) => b.r - a.r);
  const yr = yearOf(G.day); G.moty = L.filter(m => m.y === yr).slice(0, 15).concat(L.filter(m => m.y !== yr && m.y >= yr - 10)).slice(0, 60);
}

// ---------- retirements ----------
const retAgeOf = w => w.ra || (w.ra = w.g === 'F' ? rint(34, 44) : rint(38, 50));
function retireChance(w) {
  const ra = retAgeOf(w), a = w.age;
  let p = a >= ra ? 0.3 + 0.12 * (a - ra) : a >= ra - 3 ? 0.05 : a >= 33 ? 0.006 : 0.001;
  if (w.pop >= 70) p *= 0.6; if (overall(w) < 8) p *= 1.5; if (w.mor < 25) p *= 1.4; if (w.occ) p *= 0.7;
  return Math.min(0.95, p);
}
function announceRetirement(w, why) {
  if (w.retiring) return;
  const weeks = w.pop >= 60 && w.co !== 'FA' ? rint(8, 30) : w.co !== 'FA' ? rint(2, 8) : 0;
  w.retiring = G.day + weeks * 7; w.retWhy = why || 'age';
  if (!weeks) return retire(w);
  const c = G.cos[w.co];
  if (w.pop >= 45 || w.co === G.player) news(`${w.name} has announced ${w.g === 'F' ? 'her' : 'his'} retirement — ${weeks >= 8 ? 'a farewell run begins now' : 'the last match is coming soon'}${c ? ` (${c.short})` : ''}.`, w.co);
  if (w.co === G.player) mail(w.name, 'I’m going to retire', `I've thought about it a lot. My body is telling me it's time — I'd like my last match to be in about ${weeks} week${weeks === 1 ? '' : 's'}.\n\nGive me a send-off worth remembering. If you really want me to stay, we can talk — but it would take a better deal.`, { wid: w.id, stay: w.id });
}
function retire(w) {
  if (!G.w[w.id]) return;
  for (const t of Object.values(G.titles)) if (t.holder.includes(w.id)) vacate(t);
  for (const k of Object.keys(G.teams)) if (G.teams[k].m.includes(w.id)) delete G.teams[k];
  G.feuds = G.feuds.filter(f => f.a !== w.id && f.b !== w.id);
  for (const st of Object.values(G.stables || {})) st.m = st.m.filter(i => i !== w.id);
  for (const k in G.cards) G.cards[k] = G.cards[k].filter(sg => !segIds(sg).includes(w.id));
  for (const x of Object.values(G.w)) if (x.mgr === w.id) x.mgr = null;
  w.ret = { day: G.day, co: w.co, age: w.age, why: w.retWhy || 'age', peak: Math.max(w.peak || 0, w.pop) };
  if (w.co === G.player) mail('Talent Relations', `${w.name} has retired`, `${w.name} has wrestled their last match and retired${w.retWhy === 'injury' ? ' after a career-ending injury' : ''}. They'll be remembered in the Hall of Fame discussions for years to come.`, { go: 'history' });
  if (w.pop >= 40 || w.co === G.player) news(`${w.name} has retired from in-ring competition${w.retWhy === 'injury' ? ' due to injury' : ''}.`, w.co === 'FA' ? null : w.co);
  w.co = 'RET'; w.alt = []; delete w.retiring; delete w.br;
  G.ret = G.ret || {}; G.ret[w.id] = w; delete G.w[w.id]; touch();
}
function careerInjury(w, weeks) {
  if (weeks >= 180 && w.age >= 33 && Math.random() < 0.25 + (w.age - 33) * 0.03) { w.retWhy = 'injury'; announceRetirement(w, 'injury'); if (w.retiring) w.retiring = G.day + 7; }
}
function retirementWeekly() {
  for (const w of Object.values(G.w)) if (w.retiring && G.day >= w.retiring && (w.co === 'FA' || G.day - w.last >= 0)) retire(w);
}
function retirementYearly() {
  for (const w of Object.values(G.w)) {
    if (w.retiring || w.nw || w.gen) continue;
    if (w.age >= 30 && Math.random() < retireChance(w)) announceRetirement(w, 'age');
  }
}

// ---------- legends: deaths and comebacks ----------
function legendsYearly() {
  for (const w of Object.values(G.ret || {})) {
    w.age++;
    if (w.dead) continue;
    if (G.opt && G.opt.deaths === false) continue;
    if (w.age >= 68 && Math.random() < (w.age - 65) * 0.008) {
      w.dead = G.day;
      if ((w.ret && w.ret.peak >= 55) || isHof(w.name)) news(`In memoriam: ${w.name} has passed away at the age of ${w.age}. Tributes are pouring in from across the industry.`, null);
    }
  }
  // comebacks: a few recently retired names get the itch
  for (const w of Object.values(G.ret || {})) {
    if (w.dead || w.age > 52 || !w.ret || G.day - w.ret.day < 300 || (w.ret.peak || 0) < 45 || w.ret.why === 'injury') continue;
    if (Math.random() < 0.06) comeback(w, null);
  }
}
function comeback(w, co, sal) {
  delete G.ret[w.id]; G.w[w.id] = w; w.co = 'FA'; w.alt = []; w.occ = true; w.inj = 0; w.cond = 100; w.mor = 80; w.last = G.day; w.ra = w.age + rint(2, 5); w.comeback = G.day;
  w.pop = Math.max(w.pop, (w.ret.peak || w.pop) * 0.8); for (const r of RK) w.rp[r] = Math.max(w.rp[r], w.rp[r] * 1.1); syncW(w);
  touch();
  if (co) sign(w, co, sal, 52, true);
  news(`${w.name} is coming out of retirement${co ? ` to work for ${G.cos[co].short}` : ''}!`, co || null);
}
function comebackChance(w, c) {
  if (w.dead || w.age > 62 || (w.ret && w.ret.why === 'injury' && G.day - w.ret.day < 700)) return 0;
  return clamp(0.55 - Math.max(0, w.age - 45) * 0.03 + (sizeIdx(c) - 3) * 0.06 + ((w.ret && G.day - w.ret.day > 365) ? 0.1 : -0.1), 0.02, 0.85);
}

// ---------- wrestling schools: a graduating class each year ----------
function schoolClass() {
  const list = (typeof WORLD !== 'undefined' && WORLD && WORLD.schools) || [];
  const yr = yearOf(G.day); const all = [];
  // named schools from the data, plus each region's many small local schools
  const LOCAL = { NA: 10, UK: 7, EU: 10, JP: 12, MX: 12, OZ: 5 };
  const bySchool = [...list.map(sc => Object.assign({}, sc, { n0: clamp(Math.round(rnd(0, 2) + sc.q / 35), 1, 4) })), ...RK.map(r => ({ n: `${REGIONS[r]} local schools`, r, q: 38, g: 'X', n0: Math.round(LOCAL[r] * rnd(0.7, 1.3)) }))];
  for (const sc of bySchool) {
    const n = sc.n0;
    for (let i = 0; i < n * 3 && all.filter(x => x.school === sc.n).length < n; i++) {
      const w = genProspect(sc.r); if (!w) continue;
      if (sc.g !== 'X' && w.g !== sc.g) { delete G.w[w.id]; continue; }
      w.age = rint(19, 25); w.school = sc.n; w.deb = yr; w.rookie = yr;
      const base = 4 + sc.q / 18;
      ALLATTR.forEach(k => w.a[k] = clamp(Math.round(base + rnd(-2.5, 3)), 1, 14));
      w.pot = clamp(Math.round(overall(w) + rnd(3, 9) + sc.q / 50), 7, 19); syncW(w);
      all.push(w);
    }
  }
  touch();
  const best = all.slice().sort((a, b) => (b.pot - overall(b)) - (a.pot - overall(a)))[0];
  if (all.length) {
    news(`The class of ${yr}: ${all.length} new wrestlers have graduated from schools around the world.${best ? ` Scouts are excited about ${best.name} (${best.school}).` : ''}`, null);
    mail('Scouting Department', `The class of ${yr}`, `${all.length} trainees have graduated from wrestling schools and are looking for their first bookings.\n\n${all.filter(w => w.home === (G.cos[G.player] || {}).home).slice(0, 10).map(w => `• ${w.name}, ${w.age} — ${w.school}`).join('\n') || 'None from your region this year.'}\n\nFind them in Talent Search → Prospects.`, { go: 'scout' });
  }
}

// ---------- awards ----------
const AWARD_CATS = [['wotym', 'Wrestler of the Year'], ['wotyf', "Women's Wrestler of the Year"], ['tag', 'Tag Team of the Year'], ['rook', 'Rookie of the Year'], ['imp', 'Most Improved'], ['match', 'Match of the Year'], ['feud', 'Feud of the Year'], ['show', 'Show of the Year'], ['promo', 'Promotion of the Year'], ['booker', 'Booker of the Year']];
function wScore(w) {
  const y = w.ys; if (!y || y.m < 10) return -1;
  const tt = heldBy(w.id).filter(t => t.tier === 1).length;
  const c = G.cos[w.co];
  return y.rs / y.m + (w.pop - (y.p0 ?? w.pop)) * 1.2 + tt * 6 + (y.w - y.l) * 0.3 + (c ? power(c) * 0.08 : 0) + w.pop * 0.15;
}
function giveAwards() {
  const yr = yearOf(G.day); G.awards = G.awards || {}; if (G.awards[yr] || G.day < (G.awStart || 0)) return;
  const A = {}; const act = Object.values(G.w).filter(w => w.co !== 'FA' && !w.nw);
  const best = (list, f) => list.map(x => [x, f(x)]).filter(x => x[1] > -1).sort((a, b) => b[1] - a[1])[0];
  const W1 = best(act.filter(w => w.g === 'M'), wScore); if (W1) A.wotym = { ids: [W1[0].id], n: W1[0].name, co: W1[0].co };
  const W2 = best(act.filter(w => w.g === 'F'), wScore); if (W2) A.wotyf = { ids: [W2[0].id], n: W2[0].name, co: W2[0].co };
  const T = best(Object.values(G.teams).filter(t => t.m.every(i => G.w[i])), t => { const ws = t.m.map(i => G.w[i]); if (ws.some(w => !w.ys || w.ys.m < 8)) return -1; return avg(ws.map(w => w.ys.rs / w.ys.m)) + avg(ws.map(w => w.pop)) * 0.2 + (Object.values(G.titles).some(x => x.tag && x.holder.length && x.holder.every(h => t.m.includes(h))) ? 8 : 0); });
  if (T) A.tag = { ids: T[0].m.slice(), n: T[0].name, co: T[0].co };
  const R = best(act.filter(w => (w.rookie && w.rookie >= yr - 1) || (w.deb && w.deb >= yr - 1)), w => w.ys && w.ys.m >= 6 ? w.ys.rs / w.ys.m + (w.pop - (w.ys.p0 ?? w.pop)) * 2 : -1);
  if (R) A.rook = { ids: [R[0].id], n: R[0].name, co: R[0].co };
  const I = best(act, w => w.devY ? w.devY * 3 + (w.pop - ((w.ys && w.ys.p0) ?? w.pop)) : -1); if (I) A.imp = { ids: [I[0].id], n: I[0].name, co: I[0].co };
  const M = (G.moty || []).filter(m => m.y === yr)[0]; if (M) A.match = M.ids.length > 4 ? { n: `${(MT[M.mt] || ['Multi-man match'])[0]} — ${M.ev}`, co: M.co, detail: `rated ${M.r}` } : { ids: M.ids.flat(), n: M.ids.map(sd => names(sd)).join(' vs '), co: M.co, detail: `${M.ev} · rated ${M.r}` };
  const F = (G.fotY || []).filter(f => f.y === yr).sort((a, b) => b.s - a.s)[0]; if (F) A.feud = { ids: [F.a, F.b], n: `${F.an} vs ${F.bn}`, co: F.co };
  const shows = Object.values(G.results).filter(r => r.day >= G.day - 364 && r.overall > 0 && r.name);
  const S2 = shows.sort((a, b) => b.overall - a.overall)[0]; if (S2) A.show = { n: S2.name, co: S2.co, detail: `${Math.round(S2.overall)}` };
  const pr = best(Object.values(G.cos), c => c.ratings.length >= 6 ? avg(c.ratings.slice(-40)) + (c.pop - (c.pop0 ?? c.pop)) * 2 + power(c) * 0.1 : -1);
  if (pr) A.promo = { n: pr[0].name, co: pr[0].id };
  const bk = best(Object.values(G.cos), c => c.ratings.length >= 8 ? avg(c.ratings.slice(-40)) + Math.min(10, power(c) / 10) : -1);
  if (bk) A.booker = { n: bk[0].id === G.player ? G.booker : `${bk[0].short} creative team`, co: bk[0].id, player: bk[0].id === G.player };
  G.awards[yr] = A;
  for (const [k] of AWARD_CATS) { const a = A[k]; if (!a || !a.ids) continue; for (const i of a.ids) { const w = G.w[i]; if (!w) continue; popAdj(w, 2.5, { region: G.cos[w.co] ? G.cos[w.co].home : w.home, co: w.co, kind: 'PPV' }); w.mor = clamp(w.mor + 10, 0, 100); (w.awards = w.awards || []).push(`${yr} ${AWARD_CATS.find(x => x[0] === k)[1]}`); } }
  news(`${yr} awards: Wrestler of the Year ${A.wotym ? A.wotym.n : '—'}; Women's Wrestler of the Year ${A.wotyf ? A.wotyf.n : '—'}; Match of the Year ${A.match ? A.match.n : '—'}; Promotion of the Year ${A.promo ? A.promo.n : '—'}.`, null);
  const lines = AWARD_CATS.map(([k, l]) => `${l}: ${A[k] ? A[k].n + (A[k].co && G.cos[A[k].co] ? ` (${G.cos[A[k].co].short})` : '') : '—'}`).join('\n');
  mail('Awards Committee', `The ${yr} end-of-year awards`, `${lines}\n\n${AWARD_CATS.some(([k]) => A[k] && A[k].co === G.player) ? 'Congratulations — your promotion is among this year’s winners.' : 'Better luck next year.'}`, { go: 'history' });
  // reset yearly stats
  for (const w of Object.values(G.w)) { w.ys = { m: 0, w: 0, l: 0, rs: 0, best: 0, p0: w.pop }; w.devY = 0; }
  for (const c of Object.values(G.cos)) c.pop0 = c.pop;
}

// ---------- Hall of Fame ----------
const isHof = n => (G.hof || []).some(h => h.n === n);
function titleReignsByName(name) {
  let n = 0, top = 0;
  for (const t of Object.values(G.titles)) {
    const cnt = (t.lin || []).filter(r => r[0].split(' & ').includes(name)).length + t.reigns.filter(r => (r.n || names(r.h)).split(' & ').includes(name)).length;
    n += cnt; if (t.tier === 1) top += cnt;
  }
  return { n, top };
}
function legacyScore(w) {
  const tr = titleReignsByName(w.name);
  const awards = (w.awards || []).length + Object.values(HIST_EOY()).filter(a => a.wotym === w.name || a.wotyf === w.name).length * 2;
  const peak = Math.max(w.ret ? w.ret.peak || 0 : 0, w.pop || 0, ...Object.values(w.rp || {}));
  const career = w.deb ? Math.min(30, yearOf(G.day) - w.deb) : 12;
  return peak * 0.9 + tr.top * 5 + tr.n * 1.2 + awards * 8 + career * 0.6;
}
const HIST_EOY = () => (typeof WORLD !== 'undefined' && WORLD && WORLD.eoy) || [];
function hofInduct() {
  const yr = yearOf(G.day); G.hof = G.hof || []; if (G.hof.some(h => h.y === yr && h.game)) return;
  const cands = Object.values(G.ret || {}).filter(w => !isHof(w.name) && (!w.ret || G.day - w.ret.day > 300 || w.ret.day < 0)).map(w => [w, legacyScore(w)]).sort((a, b) => b[1] - a[1]);
  const pick3 = cands.filter(x => x[1] >= 70).slice(0, rint(3, 5));
  if (!pick3.length) return;
  for (const [w, sc] of pick3) G.hof.push({ n: w.name, id: w.id, y: yr, game: true, score: Math.round(sc), dead: !!w.dead });
  news(`Hall of Fame class of ${yr}: ${pick3.map(x => x[0].name + (x[0].dead ? ' (posthumous)' : '')).join(', ')}.`, null);
  mail('Hall of Fame', `Class of ${yr} announced`, `This year's inductees:\n\n${pick3.map(([w]) => `• ${w.name}${w.dead ? ' (posthumous)' : ''}`).join('\n')}`, { go: 'history' });
}

// ---------- dirt sheet ----------
function dirt(kind, text, co) { G.dirt = G.dirt || []; G.dirt.unshift({ day: G.day, kind, text, co }); if (G.dirt.length > 300) G.dirt.length = 300; }
function dirtWeekly() {
  // weekly ratings round-up
  const wk = Object.values(G.results).filter(r => r.day > G.day - 7 && r.overall > 0 && r.name && G.cos[r.co]).sort((a, b) => b.overall - a.overall);
  G.ratingsWk = wk.map(r => ({ co: r.co, n: r.name, r: Math.round(r.overall), att: r.att || 0, day: r.day, kind: r.kind }));
  const big = wk.filter(r => power(G.cos[r.co]) >= 25).slice(0, 5);
  if (big.length) dirt('ratings', `Ratings round-up: ${big.map(r => `${r.name.toLowerCase().startsWith(G.cos[r.co].short.toLowerCase()) ? r.name : G.cos[r.co].short + ' ' + r.name} ${Math.round(r.overall)}`).join(' · ')}.`, null);
  const others = Object.values(G.w).filter(w => w.co !== 'FA' && w.co !== G.player && !w.nw && G.cos[w.co]);
  // contract rumours
  const exp = others.filter(w => w.wk > 0 && w.wk <= 8 && w.pop >= 45 && !w.ppa && Math.random() < 0.35).sort((a, b) => b.pop - a.pop).slice(0, 2);
  for (const w of exp) { const suitor = Object.values(G.cos).filter(c => c.id !== w.co && c.money > 50 && power(c) >= power(G.cos[w.co]) * 0.85 && power(c) >= w.pop * 0.5).sort((a, b) => power(b) - power(a))[rint(0, 1)]; dirt('contract', `${w.name}'s deal with ${G.cos[w.co].short} runs out in ${w.wk} weeks.${suitor ? ` ${suitor.short} is said to be interested.` : ' No word yet on a new contract.'}`, w.co); }
  // unhappy talent
  const sad = others.filter(w => w.mor < 30 && w.pop >= 40 && Math.random() < 0.25).sort((a, b) => b.pop - a.pop).slice(0, 1);
  for (const w of sad) { const worst = w.moc ? Object.entries(w.moc).sort((a, b) => a[1] - b[1])[0] : null; dirt('backstage', `Sources say ${w.name} is frustrated in ${G.cos[w.co].short}${worst ? `, mostly over ${MORC[worst[0]].toLowerCase()}` : ''}.`, w.co); }
  // retirement whispers
  const old = others.filter(w => !w.retiring && w.age >= retAgeOf(w) - 1 && w.pop >= 45 && Math.random() < 0.08).slice(0, 1);
  for (const w of old) dirt('rumour', `There's talk that ${w.name} (${w.age}) is thinking about hanging up the boots.`, w.co);
  // injuries
  const hurt = others.filter(w => w.inj >= 28 && w.pop >= 45 && !(w.injNews > G.day - 90) && Math.random() < 0.5).slice(0, 2);
  for (const w of hurt) { w.injNews = G.day; dirt('injury', `${w.name} (${G.cos[w.co].short}) is expected to be out for around ${Math.round(w.inj / 7)} weeks.`, w.co); }
  // morale in rival locker rooms
  const co = pick(Object.values(G.cos).filter(c => c.id !== G.player && power(c) >= 20));
  if (co && Math.random() < 0.3) { const ros = roster(co.id).filter(w => w.co === co.id); const m = ros.length ? avg(ros.map(w => w.mor)) : 60; dirt('backstage', m < 50 ? `Morale in the ${co.short} locker room is said to be low right now.` : m > 68 ? `Word is the ${co.short} locker room is in a good place — people are happy with the direction.` : `Things are steady backstage in ${co.short}.`, co.id); }
}

// ---------- weekly / yearly hooks ----------
function legacyWeekly() {
  const wk = Math.floor(G.day / 7); const d = dateOf(G.day); const mo = d.getUTCMonth() + 1, dd = d.getUTCDate();
  retirementWeekly(); dirtWeekly();
  for (const w of Object.values(G.w)) if (w.pop > (w.peak || 0)) w.peak = w.pop;
  if (wk % 52 === 4) { retirementYearly(); legendsYearly(); }
  if (mo === 6 && dd <= 7) schoolClass();
  if (mo === 12 && dd >= 22 && dd <= 28) giveAwards();
  if (mo === 3 && dd >= 22 && dd <= 28) hofInduct();
}
function legacyInit(map) {
  G.ret = G.ret || {}; G.dirt = G.dirt || []; G.awards = G.awards || {}; G.moty = G.moty || []; G.fotY = G.fotY || []; G.opt = G.opt || { deaths: true };
  const W_ = typeof WORLD !== 'undefined' && WORLD ? WORLD : null;
  if (W_) {
    if (!map) { const byName = {}; for (const w of Object.values(G.w)) byName[w.name] = byName[w.name] || w.id; map = W_.w.map(r => byName[r.n] || null); }
    W_.w.forEach((r, i) => { const w = G.w[map[i]]; if (!w) return; if (r.ra && !w.ra) w.ra = r.ra; if (r.deb && !w.deb) w.deb = r.deb; });
    if (!G.hof) G.hof = (W_.hall || []).map(h => ({ n: h.n, y: h.y, icon: h.icon }));
    if (!Object.keys(G.ret).length) for (const l of W_.legends || []) {
      if (Object.values(G.w).some(w => w.name === l.n)) continue;
      const w = makeWrestler({ name: l.n, g: l.g, age: l.age, nat: l.nat, style: l.st, pop: Math.max(...l.rp), skill: 50, align: 'F', co: 'FA' });
      ALLATTR.forEach((k, i) => w.a[k] = l.a[i]); RK.forEach((r, i) => w.rp[r] = l.rp[i]); w.pic = l.pic; if (l.deb) w.deb = l.deb; syncW(w);
      w.ret = { day: -1, co: null, age: l.age, why: 'age', peak: Math.max(...l.rp) }; w.co = 'RET';
      G.ret[w.id] = w; delete G.w[w.id];
    }
    for (const t of Object.values(G.titles)) if (!t.lin) { const src = W_.titles.find(x => x.co === t.co && x.name === t.name); if (src && src.lin) t.lin = src.lin.map(r => [r[0], G.day + r[1], G.day + r[2], r[3]]); }
  }
  G.hof = G.hof || []; G.awStart = G.awStart ?? G.day + 200;
  for (const c of Object.values(G.cos)) c.pop0 = c.pop0 ?? c.pop;
  for (const w of Object.values(G.w)) { w.ys = w.ys || { m: 0, w: 0, l: 0, rs: 0, best: 0, p0: w.pop }; w.peak = w.peak || w.pop; }
  touch();
}
