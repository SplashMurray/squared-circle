// ===== BOOKING DEPTH: push, stipulations, formats, storylines, gimmicks, managers, tournaments =====

// ---------- push (card position) ----------
const PUSH = {
  ME: { label: 'Main Event', gain: 1.3, loss: 1.25, cap: 30, win: 20 },
  UM: { label: 'Upper Midcard', gain: 1.1, loss: 1.05, cap: 18, win: 10 },
  MC: { label: 'Midcard', gain: 0.9, loss: 0.85, cap: 8, win: 0 },
  LC: { label: 'Lower Card', gain: 0.65, loss: 0.55, cap: 0, win: -10 },
  JB: { label: 'Enhancement', gain: 0.35, loss: 0.25, cap: -10, win: -25 }
};
const PUSHK = ['ME', 'UM', 'MC', 'LC', 'JB'];
const pushOf = (w, co) => (!co || w.co === co) ? (w.push || 'MC') : 'MC';
function pushRanks(co) {
  const ros = roster(co).filter(w => w.co === co && !w.nw).sort((a, b) => b.pop - a.pop); const m = {};
  ros.forEach((w, i) => { const f = i / Math.max(1, ros.length); m[w.id] = f < 0.08 ? 'ME' : f < 0.25 ? 'UM' : f < 0.6 ? 'MC' : f < 0.85 ? 'LC' : 'JB'; });
  return m;
}
function autoPushes(co) { const m = pushRanks(co); for (const id in m) G.w[id].push = m[id]; }

// ---------- formats & stipulations ----------
const MT = { singles: ['Singles', [1, 1]], tag: ['Tag Team', [2, 2]], triple: ['Triple Threat', [1, 1, 1]], four: ['Fatal 4-Way', [1, 1, 1, 1]], trios: ['Trios / Six-Man Tag', [3, 3]], multi: ['Multi-Man', null], br: ['Battle Royal', null], rumble: ['Rumble', null], cashin: ['Briefcase Cash-in', [1, 1]] };
const MULTI = ['multi', 'br', 'rumble'];
// [label, bonus at a major event, injury multiplier, favoured attribute, no disqualifications]
const STIPS = {
  none: ['No stipulation', 0, 1, null, false], street: ['Street Fight', 3, 1.6, 'brawl', true], hardcore: ['Hardcore / Deathmatch', 3, 1.9, 'tough', true],
  ladder: ['Ladder Match', 4, 1.8, 'aerial', true], cage: ['Steel Cage', 4, 1.5, 'brawl', true], tables: ['Tables Match', 2, 1.4, 'power', true],
  lms: ['Last Man Standing', 3, 1.5, 'tough', true], iquit: ['I Quit', 3, 1.3, 'psych', true], sub: ['Submission Match', 2, 1.1, 'tech', true],
  iron: ['Iron Man / 2 out of 3 Falls', 2, 1.2, 'stamina', false], lumber: ['Lumberjack', 1, 1.1, null, false]
};
const ANGLES = { attack: 'Attack', betrayal: 'Betrayal (turn)', challenge: 'Challenge for the next big show', contract: 'Contract signing' };
function normSeg(s) {
  if (s.type !== 'match') { s.kind = s.kind || 'attack'; return s; }
  if (['ladder', 'street', 'cage'].includes(s.mt)) { s.stip = s.mt; s.mt = 'singles'; }
  if (s.mt === 'six') s.mt = 'trios';
  if (!MT[s.mt]) s.mt = 'singles';
  s.stip = s.stip || 'none';
  return s;
}
const isNoDQ = s => s.type === 'match' && STIPS[s.stip || 'none'] && STIPS[s.stip || 'none'][4];

// ---------- gimmicks ----------
const GIMMICKS = {
  'Monster': [['power', 'brawl', 'look'], 'H'], 'Fighting Champion': [['tech', 'psych', 'star'], 'F'], 'Underdog': [['aerial', 'char', 'stamina'], 'F'], 'Cocky Heel': [['mic', 'char', 'acting'], 'H'],
  'Comedy Act': [['acting', 'char', 'mic'], null], 'Bad Ass': [['brawl', 'char', 'tough'], null], 'Legitimate Athlete': [['tech', 'power', 'athl'], null], 'Daredevil': [['aerial', 'athl', 'tough'], 'F'],
  'Técnico': [['aerial', 'char', 'athl'], 'F'], 'Rudo': [['brawl', 'mic', 'acting'], 'H'], 'Strong Style Warrior': [['brawl', 'tech', 'tough'], null], 'Legend': [['psych', 'star', 'char'], null],
  'Rock Star': [['char', 'look', 'mic'], null], 'Authority Figure': [['mic', 'acting', 'star'], 'H'], 'Cult Leader': [['acting', 'mic', 'char'], 'H'], 'Hardcore Extremist': [['tough', 'brawl', 'char'], null],
  'Showoff': [['athl', 'char', 'look'], 'H'], 'Enforcer': [['power', 'tough', 'brawl'], null], 'Young Lion': [['tech', 'stamina', 'tough'], 'F'], 'Idol': [['look', 'char', 'star'], 'F'], 'Manager': [['mic', 'char', 'acting'], null]
};
const GIM_ALIAS = [[/rudo/i, 'Rudo'], [/t[ée]cnico/i, 'Técnico'], [/monster|beast|giant/i, 'Monster'], [/comed|clown|fun /i, 'Comedy Act'], [/cocky|arrogant|scoundrel/i, 'Cocky Heel'], [/legend|veteran/i, 'Legend'], [/martial|shoot|legitimate/i, 'Legitimate Athlete'],
  [/extrem|hardcore|deathmatch|crazy/i, 'Hardcore Extremist'], [/underdog/i, 'Underdog'], [/young lion|rookie/i, 'Young Lion'], [/idol/i, 'Idol'], [/bad ass/i, 'Bad Ass'], [/daredevil|thrill|highlight/i, 'Daredevil'], [/evil|cult|dark/i, 'Cult Leader'], [/rock|punk/i, 'Rock Star']];
function gimBase(name) { if (GIMMICKS[name]) return name; for (const [re, k] of GIM_ALIAS) if (re.test(name || '')) return k; return null; }
function gimFit(w, name) { const b = gimBase(name); if (!b) return null; const g = GIMMICKS[b]; let f = avg(g[0].map(k => w.a[k])) * 5; if (g[1] && w.align !== 'T' && g[1] !== w.align) f -= 12; return clamp(Math.round(f), 10, 98); }
function setGimmick(w, name, fresh) { const fit = gimFit(w, name) ?? 50; w.gim = { name, r: Math.round(fresh ? fit * 0.5 + 10 : fit * 0.8 + 8), fit }; }
const gimR = w => w && w.gim ? Math.round(w.gim.r) : 45;

// ---------- managers ----------
const mgrOf = w => w && w.mgr && G.w[w.mgr] && inRoster(G.w[w.mgr], w.co) ? G.w[w.mgr] : null;

// ---------- rating hooks ----------
function multiRating(s, ev, ws, R) {
  const irs = ws.map(w => inRing(w) * 5).sort((a, b) => b - a).slice(0, 6);
  const pops = ws.map(w => popIn(w, R)).sort((a, b) => b - a).slice(0, 6);
  let r = avg(irs) * 0.45 + avg(pops) * 0.3 + 14;
  const n = ws.length, t = s.time;
  if (s.mt === 'rumble') { r += ev.kind === 'PPV' ? 8 : 2; if (n < 15) r -= 6; if (t < 35) r -= 6; }
  else if (s.mt === 'br') { r += 3; if (t < 10) r -= 5; }
  else { if (t < 12) r -= 5; }
  return r;
}
function bookingAdjust(s, ev, r, ws, det) {
  const R = ev.region || 'NA';
  if (s.type === 'match') {
    normSeg(s);
    const st = STIPS[s.stip] || STIPS.none;
    if (s.stip !== 'none') {
      r += st[1] * (ev.kind === 'PPV' ? 1 : 0.5);
      if (st[3]) { const v = avg(ws.map(w => w.a[st[3]])); r += v >= 14 ? 2 : v <= 8 ? -3 : 0; }
      if (s.stip === 'iron' && s.time < 25) r -= 4;
      if (!det && ev._stips) r -= 3 * (ev._stips[s.stip] || 0);
    }
    r += (avg(ws.map(gimR)) - 50) / 20;
    if (ws.some(w => mgrOf(w)) && ['cheat', 'int'].includes(s.finish)) r += 2;
    if (s.title && G.titles[s.title] && G.titles[s.title].contender && segIds(s).includes(G.titles[s.title].contender)) r += 3;
    if (s.mt === 'cashin') r = Math.max(r, 58) + 6;
    if (s.tour) { const inst = G.tours && G.tours[s.tour.tid]; const def = inst && G.tdefs[inst.def]; if (def) r += (def.prestige || 40) / 20 + (s.tour.final ? 4 : 0); }
    const f = storyMatch(s, ev);
    if (f && isPayoffEvent(f, ev)) r += f.heat / 8 + ((f.beats || []).length >= 3 ? 3 : 0) + (f.stip && f.stip !== 'none' && s.stip === f.stip ? 3 : 0) - (f.spoil || 0) * 3;
  } else {
    const w = G.w[s.a]; const m = mgrOf(w);
    r += (gimR(w) - 50) / 6;
    if (m && s.type === 'promo') r = Math.max(r, r + (entV(m) - entV(w)) * 2.5 + 2);
    if (s.type === 'angle' && s.kind === 'betrayal' && s.b) { const tm = teamOf(s.a); const st = G.stables && Object.values(G.stables).find(x => x.m.includes(s.a) && x.m.includes(s.b)); if ((tm && tm.m.includes(s.b)) || st) r += 8; }
  }
  return r;
}

// ---------- storylines ----------
function storyMatch(s, ev) {
  if (s.type !== 'match' || MULTI.includes(s.mt)) return null;
  const ids = segIds(s);
  return G.feuds.find(f => f.co === ev.co && ids.includes(f.a) && ids.includes(f.b) && s.sides.findIndex(sd => sd.includes(f.a)) !== s.sides.findIndex(sd => sd.includes(f.b)));
}
const isPayoffEvent = (f, ev) => f.payoff && (f.payoff === ev.id || (f.payDay && ev.day >= f.payDay && ev.kind === 'PPV'));
function nextMajor(co, from, within = 75) { return upcoming(co, from, within).find(e => e.kind === 'PPV') || null; }
function planPayoff(f, ev, stip, title) { if (ev) { f.payoff = ev.id; f.payDay = ev.day; f.payName = ev.name; } f.stip = stip || f.stip || 'none'; if (title) f.title = title; f.status = 'build'; }
function storyHook(s, r, ev, out) {
  const ids = segIds(s);
  for (const f of G.feuds) {
    if (f.co !== ev.co || f.status === 'paid' || !(ids.includes(f.a) && ids.includes(f.b))) continue;
    (f.beats = f.beats || []).push({ d: G.day, t: out.desc, r }); if (f.beats.length > 14) f.beats.shift();
    if (s.type === 'match' && !MULTI.includes(s.mt) && s.sides.findIndex(sd => sd.includes(f.a)) !== s.sides.findIndex(sd => sd.includes(f.b))) {
      if (isPayoffEvent(f, ev)) {
        f.status = 'paid'; f.ended = G.day; (G.fotY = G.fotY || []).push({ y: dateOf(G.day).getUTCFullYear(), a: f.a, b: f.b, an: wn(f.a), bn: wn(f.b), co: f.co, s: f.heat + r + (f.beats || []).length * 2 }); if (G.fotY.length > 60) G.fotY.shift();
        if (s.winner >= 0) s.sides[s.winner].forEach(i => popAdj(G.w[i], 2 + f.heat / 40, ev));
        out.text += ` The ${wn(f.a)}–${wn(f.b)} storyline paid off${f.heat >= 70 ? ' in front of a red-hot crowd' : ''}.`;
        if (G.cos[ev.co].pop >= 35 || ev.co === G.player) news(`${wn(f.a)} vs ${wn(f.b)} delivered its blow-off at ${G.cos[ev.co].short} ${ev.name}.`, ev.co);
      } else if (f.payoff) f.spoil = (f.spoil || 0) + 1;
    }
  }
  if (s.type === 'angle' && s.b) {
    const a = G.w[s.a], b = G.w[s.b]; const f = feudBetween(s.a, s.b);
    if (s.kind === 'betrayal' && a) {
      const tm = Object.values(G.teams).find(t => t.m.includes(s.a) && t.m.includes(s.b));
      if (tm) { delete G.teams[tm.id]; out.text += ` ${tm.name} are finished.`; }
      if (G.stables) for (const st of Object.values(G.stables)) if (st.m.includes(s.a) && st.m.includes(s.b)) { st.m = st.m.filter(x => x !== s.a); out.text += ` ${a.name} has been thrown out of ${st.name}.`; }
      a.align = a.align === 'F' ? 'H' : 'F'; a.mom = clamp(a.mom + 10, -50, 50);
      out.text += ` ${a.name} has turned ${ALIGN[a.align].toLowerCase()}!`;
      if (f) f.heat = clamp(f.heat + 18, 0, 100);
    } else if (s.kind === 'challenge' && f && !f.payoff) { planPayoff(f, nextMajor(ev.co, G.day + 1)); if (f.payName) out.text += ` The match is set for ${f.payName}.`; }
    else if (s.kind === 'contract' && f) { f.heat = clamp(f.heat + 6, 0, 100); if (!f.payoff) planPayoff(f, nextMajor(ev.co, G.day + 1)); }
  }
}
function storyWeekly() {
  for (const f of [...G.feuds]) {
    if (f.status === 'paid' && G.day - (f.ended || G.day) > 6) { G.feuds = G.feuds.filter(x => x !== f); continue; }
    if (f.status !== 'paid' && f.payDay && G.day > f.payDay + 1 && G.results[f.payoff] !== undefined) {
      const c = G.cos[f.co]; c.rp[c.home] = Math.max(0.5, c.rp[c.home] - 0.4); syncCo(c);
      [f.a, f.b].forEach(i => { if (G.w[i]) G.w[i].mor = clamp(G.w[i].mor - 5, 0, 100); });
      if (f.co === G.player) mail('Head of Creative', `${wn(f.a)} vs ${wn(f.b)} never happened`, `Fans were promised ${wn(f.a)} vs ${wn(f.b)} at ${f.payName}, and it didn't happen. The storyline has collapsed and the crowd feels cheated.\n\nPopularity took a small hit and both wrestlers are unhappy.`);
      G.feuds = G.feuds.filter(x => x !== f); continue;
    }
    if (f.co !== G.player && !f.payoff) planPayoff(f, nextMajor(f.co, G.day + 7), Math.random() < 0.3 ? pick(['street', 'cage', 'lms', 'ladder', 'iquit', 'tables']) : 'none');
  }
}

// ---------- contenders & briefcases ----------
function topTitle(co, div, not) { return titlesOf(co).filter(t => !t.tag && t.div === div && t.tier === 1 && t.id !== not).sort((a, b) => b.prestige - a.prestige)[0] || null; }
function titleHook(s, out, ev) {
  if (s.type !== 'match' || s.winner < 0) return;
  const ws = s.sides[s.winner];
  if (s.contender && G.titles[s.contender] && ws.length === 1) { const T = G.titles[s.contender]; if (!T.holder.includes(ws[0])) { T.contender = ws[0]; out.text += ` ${wn(ws[0])} is now #1 contender for the ${T.name}.`; } }
  if (s.title && G.titles[s.title]) { const T = G.titles[s.title]; if (T.contender && segIds(s).includes(T.contender)) T.contender = null; }
  if (s.mt === 'cashin') { const h = s.sides[0][0]; if (G.w[h]) { G.w[h].case = null; out.text = `${wn(h)} CASHED IN! ` + out.text; } }
}

// ---------- tournaments ----------
const TKIND = { rumble: 'Rumble', ladder: 'Ladder match', gauntlet: 'Gauntlet', bracket: 'Knockout', league: 'Round-robin league' };
function initTourneys(list) { G.tdefs = G.tdefs || {}; G.tours = G.tours || {}; (list || []).forEach(t => { if (!G.cos[t.co]) return; const id = nid('td'); G.tdefs[id] = Object.assign({ id, hist: [] }, t); }); }
function tourLead(def) { return ['rumble', 'ladder', 'gauntlet'].includes(def.kind) ? 21 : def.kind === 'league' ? 42 : /16/.test(def.name) ? 42 : 28; }
function findFinal(def, from) {
  if (def.finalId) return findEvent(def.finalId);
  let d0 = from; for (let k = 0; k < 400 && dateOf(d0).getUTCMonth() + 1 !== def.month; k++) d0++;
  const evs = []; for (let d = d0; d < d0 + 31 && dateOf(d).getUTCMonth() + 1 === def.month; d++) evs.push(...eventsOn(def.co, d));
  if (!evs.length) return null;
  const words = (def.card || def.name).toLowerCase().split(/[^a-z0-9]+/).filter(x => x.length > 2 && x !== (G.cos[def.co].short || '').toLowerCase());
  const score = e => words.filter(x => e.name.toLowerCase().includes(x)).length;
  const best = evs.sort((a, b) => score(b) - score(a) || (b.kind === 'PPV') - (a.kind === 'PPV') || b.day - a.day)[0];
  if (score(best) > 0 || !def.card) return best;
  // the promotion has no matching show: add the tournament's own final as a special event late in the month
  const c = G.cos[def.co]; let d = d0; while (dateOf(d + 1).getUTCMonth() + 1 === def.month) d++;
  const want = c.ppv ? c.ppv.dow : 0; while (dow(d) !== want && d > d0) d--;
  while (eventsOn(def.co, d).length && d > d0) d--;
  if (eventsOn(def.co, d).length) return best;
  const cap = Math.max(c.ppv ? c.ppv.cap : 0, ...c.shows.map(s => s.cap * 2), 300);
  const nm = def.card.replace(/[^A-Za-z0-9 !&'.-]/g, '').slice(0, 50);
  const e = { id: `${def.co}-${d}-${nm.replace(/[^A-Za-z0-9 ]/g, '')}`, co: def.co, day: d, name: def.card, kind: 'PPV', cap, len: 180, region: c.home, major: true, special: true };
  G.custom.push(e);
  if (def.co === G.player) mail('Head of Creative', `${def.card} added to your schedule`, `${def.card} — the final of the ${def.name} — has been added to your calendar on ${fmtDate(d)}. You can change the venue by cancelling it and booking your own event in its place.`, { go: 'schedule' });
  return findEvent(e.id) || best;
}
function tourEntrants(def, co) {
  let pool = active(co).filter(w => !w.nw && w.co === co && (def.div === 'F' ? w.g === 'F' : w.g === 'M'));
  if (def.flag === 'junior') pool = pool.filter(w => w.a.aerial >= w.a.power);
  if (def.flag === 'rookie') pool = pool.filter(w => w.age <= 27).sort((a, b) => a.pop - b.pop);
  if (def.flag === 'deathmatch') pool = pool.filter(w => w.a.tough >= 11 || w.a.brawl >= 13);
  if (['rumble', 'ladder'].includes(def.kind)) { const T = topTitle(co, def.div); if (T) pool = pool.filter(w => !T.holder.includes(w.id)); }
  pool = pool.sort((a, b) => (b.pop + PUSH[pushOf(b, co)].win / 2) - (a.pop + PUSH[pushOf(a, co)].win / 2));
  if (def.tag) {
    const out = [], used = new Set();
    for (const t of Object.values(G.teams).filter(t => t.co === co && t.m.every(m => pool.some(w => w.id === m)))) { if (t.m.some(m => used.has(m))) continue; out.push([...t.m]); t.m.forEach(m => used.add(m)); }
    const rest = pool.filter(w => !used.has(w.id));
    for (let i = 0; i + 1 < rest.length; i += 2) out.push([rest[i].id, rest[i + 1].id]);
    return out;
  }
  return pool.map(w => [w.id]);
}
function startTour(def, fin) {
  const co = def.co; let ent = tourEntrants(def, co);
  const want = def.size || (def.kind === 'rumble' ? Math.min(30, Math.max(10, Math.floor(ent.length * 0.6))) : def.kind === 'ladder' ? 6 : def.kind === 'gauntlet' ? 8 : def.kind === 'league' ? clamp(Math.floor(ent.length * 0.4 / 2) * 2, 8, 20) : (/16/.test(def.name) && ent.length >= 16 ? 16 : 8));
  ent = ent.slice(0, def.kind === 'bracket' ? (ent.length >= want ? want : ent.length >= 8 ? 8 : 4) : want);
  if (ent.length < (def.kind === 'rumble' ? 6 : 4)) { def.skip = fin.day; return null; }
  const inst = { id: nid('tr'), def: def.id, co, name: def.name, kind: def.kind, tag: !!def.tag, year: dateOf(fin.day).getUTCFullYear(), finalId: fin.id, finalDay: fin.day, finalName: fin.name, entrants: ent, matches: [], status: 'running', start: G.day, n: 0 };
  const M = (sides, round, extra) => inst.matches.push(Object.assign({ id: 'm' + (++inst.n), sides, round, done: false, winner: null }, extra || {}));
  if (['rumble', 'ladder', 'gauntlet'].includes(def.kind)) M(ent, 'Final', { final: true });
  else if (def.kind === 'bracket') { const k = ent.length; for (let i = 0; i < k / 2; i++) M([ent[i], ent[k - 1 - i]], roundName(k), { final: k === 2 }); }
  else {
    const blocks = [[], []]; ent.forEach((e, i) => blocks[(i % 4 === 0 || i % 4 === 3) ? 0 : 1].push(e));
    inst.blocks = blocks.map(b => b.map(e => e.join('+')));
    blocks.forEach((b, bi) => { for (let i = 0; i < b.length; i++) for (let j = i + 1; j < b.length; j++) M([b[i], b[j]], 'Block ' + 'AB'[bi], { block: bi }); });
    inst.matches.sort(() => Math.random() - 0.5);
  }
  G.tours[inst.id] = inst;
  const c = G.cos[co];
  if (c.pop >= 35 || co === G.player) news(`${c.short} announced the ${inst.year} ${def.name}: ${ent.length} ${def.tag ? 'teams' : 'entrants'}, final at ${fin.name} (${fmtDate(fin.day, false)}).`, co);
  if (co === G.player) mail('Head of Creative', `${def.name} ${inst.year} is under way`, `The ${def.name} (${TKIND[def.kind].toLowerCase()}) has ${ent.length} ${def.tag ? 'teams' : 'entrants'}. The final is at ${fin.name} on ${fmtDate(fin.day)}.\n\n${def.kind === 'bracket' || def.kind === 'league' ? 'Book the tournament matches on your shows from the Show Planner (they appear under "Tournament matches"). Anything not booked by the final is decided off-air.' : 'Add it to the card of ' + fin.name + ' from the Show Planner.'}`, { go: 'tours' });
  return inst;
}
const roundName = k => k === 2 ? 'Final' : k === 4 ? 'Semi-final' : k === 8 ? 'Quarter-final' : 'Round of ' + k;
function tourDue(ev) {
  const out = [];
  for (const inst of Object.values(G.tours || {})) {
    if (inst.co !== ev.co || inst.status !== 'running' || ev.day > inst.finalDay) continue;
    for (const m of inst.matches) {
      if (m.done) continue;
      if (m.final && ev.id !== inst.finalId) continue;
      if (!m.final && ev.day > inst.finalDay) continue;
      const ok = sd => sd.every(i => G.w[i] && G.w[i].inj <= 0 && inRoster(G.w[i], ev.co));
      if (m.sides.length > 2 && !m.done) { const keep = m.sides.filter(ok); if (keep.length >= 3 && keep.length < m.sides.length) m.sides = keep; } // injured entrants withdraw from rumbles, ladders and gauntlets
      if (!m.sides.every(ok)) continue;
      out.push({ inst, m });
    }
  }
  return out;
}
function tourSeg(inst, m) {
  const def = G.tdefs[inst.def] || {};
  const n = m.sides.length;
  const mt = inst.kind === 'rumble' ? 'rumble' : inst.kind === 'gauntlet' ? 'br' : inst.kind === 'ladder' ? 'multi' : inst.tag ? 'tag' : 'singles';
  const stip = inst.kind === 'ladder' ? 'ladder' : def.flag === 'deathmatch' ? 'hardcore' : 'none';
  const time = mt === 'rumble' ? (n >= 25 ? 55 : 35) : mt === 'br' ? 25 : mt === 'multi' ? 20 : m.final ? 22 : rint(10, 16);
  return { type: 'match', mt, stip, sides: m.sides.map(x => x.slice()), finish: 'clean', winner: 0, title: '', time, tour: { tid: inst.id, mid: m.id, final: !!m.final } };
}
function tourScore(ids, co, inst) { return avg(ids.map(i => G.w[i] ? G.w[i].pop + G.w[i].mom * 0.5 + PUSH[pushOf(G.w[i], co)].win : 0)) - repeatPen(ids, inst); }
// Recent winners are less likely to win again: bookers rarely run it back.
function repeatPen(ids, inst) {
  const def = inst && G.tdefs[inst.def]; if (!def || !def.hist.length) return 0;
  const h = def.hist.slice(-3).reverse(); let p = 0;
  h.forEach((e, k) => { if (ids.some(i => (e.ids || []).includes(i))) p += [16, 9, 5][k]; });
  return p;
}
function tourResult(tid, mid, winner, r) {
  const inst = G.tours && G.tours[tid]; if (!inst) return; const m = inst.matches.find(x => x.id === mid); if (!m || m.done) return;
  if (winner < 0 && inst.kind !== 'league') winner = Math.random() < 0.5 ? 0 : 1;
  m.done = true; m.winner = winner; m.r = r;
  advanceTour(inst);
}
function autoSim(inst, m) {
  const sc = m.sides.map(sd => tourScore(sd, inst.co, inst) + rnd(0, 25));
  const win = sc.indexOf(Math.max(...sc));
  m.sides.forEach((sd, k) => sd.forEach(i => { if (G.w[i]) { if (k === win) G.w[i].rec.w++; else G.w[i].rec.l++; } }));
  m.done = true; m.winner = win; m.r = rint(40, 60); m.offair = true;
  advanceTour(inst);
}
function advanceTour(inst) {
  const live = inst.matches.filter(m => !m.done);
  if (inst.kind === 'bracket') {
    const cur = inst.matches.filter(m => m.round === inst.matches[inst.matches.length - 1].round);
    if (cur.every(m => m.done)) {
      if (cur.length === 1 && cur[0].final) return finishTour(inst, cur[0]);
      const ws = cur.map(m => m.sides[m.winner]); const k = ws.length;
      for (let i = 0; i < k / 2; i++) inst.matches.push({ id: 'm' + (++inst.n), sides: [ws[2 * i], ws[2 * i + 1]], round: roundName(k), done: false, winner: null, final: k === 2 });
    }
  } else if (inst.kind === 'league') {
    const fin = inst.matches.find(m => m.final);
    if (fin && fin.done) return finishTour(inst, fin);
    if (!fin && !live.length) {
      const top = inst.blocks.map((b, bi) => standings(inst, bi)[0]);
      const sides = top.map(t => t.key.split('+'));
      if (sides.length < 2) { const s0 = standings(inst, 0); sides.push(s0[1].key.split('+')); }
      inst.matches.push({ id: 'm' + (++inst.n), sides, round: 'Final', done: false, winner: null, final: true });
    }
  } else if (!live.length) finishTour(inst, inst.matches[0]);
}
function standings(inst, bi) {
  const pts = {}; inst.blocks[bi].forEach(k => pts[k] = { key: k, p: 0, w: 0, l: 0, d: 0 });
  inst.matches.filter(m => m.block === bi && m.done).forEach(m => {
    const [a, b] = m.sides.map(s => s.join('+'));
    if (m.winner < 0) { pts[a].p++; pts[b].p++; pts[a].d++; pts[b].d++; }
    else { const w = m.winner === 0 ? a : b, l = m.winner === 0 ? b : a; pts[w].p += 2; pts[w].w++; pts[l].l++; }
  });
  return Object.values(pts).sort((x, y) => y.p - x.p || tourScore(y.key.split('+'), inst.co, inst) - tourScore(x.key.split('+'), inst.co, inst));
}
function finishTour(inst, m) {
  const def = G.tdefs[inst.def]; const ws = m.sides[m.winner]; const c = G.cos[inst.co];
  inst.status = 'done'; inst.winner = ws;
  if (def) { def.hist.push({ y: inst.year, w: names(ws), ids: ws }); if (def.hist.length > 30) def.hist.shift(); }
  const ev = { co: inst.co, region: c.home, lvl: maxLvl(c), sc: 1, kind: 'PPV' };
  ws.forEach(i => { const w = G.w[i]; if (!w) return; popAdj(w, 2 + (def ? def.prestige / 30 : 1), ev); w.mom = clamp(w.mom + 12, -50, 50); (w.hon = w.hon || []).push(`${inst.name} ${inst.year}`); });
  let prize = '';
  if (!inst.tag && def && def.flag !== 'rookie' && def.flag !== 'junior') {
    const w = G.w[ws[0]]; const T = topTitle(inst.co, w.g, null);
    const T2 = T && T.holder.includes(w.id) ? topTitle(inst.co, w.g, T.id) : T;
    if (inst.kind === 'ladder' && T2) { w.case = T2.id; w.caseDay = G.day; prize = ` and a guaranteed shot at the ${T2.name} whenever they choose to cash in`; }
    else if (T2 && !T2.holder.includes(w.id)) { T2.contender = w.id; prize = ` and a shot at the ${T2.name}`; }
  }
  const msg = `${names(ws)} won the ${inst.year} ${inst.name}${prize}.`;
  if (c.pop >= 30 || inst.co === G.player) news(msg, inst.co);
  if (inst.co === G.player) mail('Head of Creative', `${inst.name} ${inst.year}: winner`, msg + (m.offair ? '\n\nThe final was decided off-air because it wasn’t on the card.' : ''), { go: 'tours' });
  const old = Object.values(G.tours).filter(t => t.def === inst.def && t.status === 'done').sort((a, b) => b.finalDay - a.finalDay).slice(2); old.forEach(t => delete G.tours[t.id]);
}
function tourDaily() {
  if (!G.tdefs) return;
  for (const inst of Object.values(G.tours)) {
    if (inst.status !== 'running') continue;
    if (G.day >= inst.finalDay) for (const m of inst.matches.filter(m => !m.done && !m.final)) autoSim(inst, m);
    if (G.day > inst.finalDay) { const f = inst.matches.find(m => !m.done && m.final); if (f) autoSim(inst, f); else if (inst.status === 'running' && !inst.matches.some(m => !m.done)) advanceTour(inst); }
  }
}
function tourWeekly() {
  if (!G.tdefs) return;
  for (const def of Object.values(G.tdefs)) {
    if (!G.cos[def.co] || Object.values(G.tours).some(t => t.def === def.id && t.status === 'running')) continue;
    const fin = findFinal(def, G.day + 1); if (!fin || (def.skip && def.skip >= fin.day)) continue;
    const yr = dateOf(fin.day).getUTCFullYear();
    if (Object.values(G.tours).some(t => t.def === def.id && (t.finalId === fin.id || t.year === yr)) || def.hist.some(h => h.y === yr)) continue;
    if (fin.day - G.day <= tourLead(def)) startTour(def, fin);
  }
}
function createTourney(o) {
  const id = nid('td'); const ev = findEvent(o.finalId);
  G.tdefs[id] = { id, co: G.player, name: o.name, kind: o.kind, tag: !!o.tag, div: o.div, month: dateOf(ev.day).getUTCMonth() + 1, card: ev.name, flag: '', prestige: 30, hist: [], finalId: o.repeat ? null : o.finalId, size: o.size || null, own: true };
  return startTour(G.tdefs[id], ev);
}

// ---------- AI booking additions ----------
function aiBookingExtras(ev, segs, free, take, decideP) {
  const co = ev.co;
  // tournament matches (finals as the main event)
  const due = tourDue(ev);
  let k = ev.kind === 'PPV' ? 3 : 2;
  for (const { inst, m } of due.sort((a, b) => (b.m.final ? 1 : 0) - (a.m.final ? 1 : 0))) {
    if (!m.final && k-- <= 0) continue;
    if (m.sides.length > 2) { const av = m.sides.filter(sd => sd.every(i => free(G.w[i]))); if (av.length >= Math.max(3, Math.ceil(m.sides.length * 0.6))) m.sides = av; }
    const ws = m.sides.flat().map(i => G.w[i]);
    if (!ws.every(free)) continue;
    const s = tourSeg(inst, m); take(ws); s.winner = decideP(s.sides, inst); s.big = m.final; segs.push(s);
  }
}
function aiCashIns(card, co) {
  for (let i = 0; i < card.length; i++) {
    const s = card[i]; if (s.type !== 'match' || !s.title) continue;
    const T = G.titles[s.title]; if (!T || T.tier !== 1 || T.tag) continue;
    const holder = Object.values(G.w).find(w => w.case === T.id && inRoster(w, co) && w.inj <= 0 && !segIds(s).includes(w.id) && !card.some(x => segIds(x).includes(w.id)));
    if (!holder || Math.random() > 0.22) continue;
    const champSide = s.winner >= 0 ? s.sides[s.winner] : s.sides[0];
    card.splice(i + 1, 0, { type: 'match', mt: 'cashin', stip: 'none', sides: [[holder.id], [champSide[0]]], title: T.id, finish: 'clean', winner: Math.random() < 0.85 ? 0 : 1, time: rint(1, 4) });
    i++;
  }
}

// ---------- weekly upkeep ----------
function bookingWeekly() {
  const wk = Math.floor(G.day / 7);
  if (wk % 4 === 1) for (const co in G.cos) if (co !== G.player) autoPushes(co);
  const ranks = pushRanks(G.player);
  for (const w of roster(G.player)) {
    if (w.co !== G.player || w.nw || !ranks[w.id]) continue;
    const diff = PUSHK.indexOf(w.push || 'MC') - PUSHK.indexOf(ranks[w.id]);
    if (diff >= 2 && w.mor < 40 && Math.random() < 0.15) mail(w.name, 'I deserve a bigger push', `I'm one of the most popular people on this roster and I'm being booked as ${PUSH[w.push || 'MC'].label.toLowerCase()}. The fans want to see me higher up the card.`, { wid: w.id });
  }
  for (const w of Object.values(G.w)) {
    if (w.gim && G.day - w.last <= 7) { const fit = gimFit(w, w.gim.name) ?? w.gim.fit ?? w.gim.r; w.gim.r = clamp(w.gim.r + (fit - w.gim.r) * 0.06 * (1 + 0.25 * ((G.cos[w.co] && G.cos[w.co].creative) || 0)), 5, 100); }
    if (w.case && G.day - (w.caseDay || 0) > 365) { w.case = null; if (w.co === G.player) mail('Head of Creative', `${w.name}'s briefcase has expired`, `${w.name} never cashed in, and the contract has run out.`, { wid: w.id }); }
  }
  storyWeekly(); tourWeekly();
}
function bookingInit(tourList) {
  for (const co in G.cos) autoPushes(co);
  for (const w of Object.values(G.w)) if (!w.gim) setGimmick(w, w.nw ? 'Manager' : w.style === 'L' ? (w.align === 'H' ? 'Rudo' : 'Técnico') : w.style === 'P' ? 'Monster' : w.style === 'E' ? (w.align === 'H' ? 'Cocky Heel' : 'Rock Star') : w.align === 'H' ? 'Bad Ass' : 'Underdog');
  initTourneys(tourList);
  for (const f of G.feuds) if (f.co !== G.player) planPayoff(f, nextMajor(f.co, G.day + 7));
}
