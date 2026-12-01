// ===== BACKSTAGE & BUSINESS: morale causes, relationships, staff, development, dojos, merch, TV deals, sponsors, tours, brands =====

// ---------- relationships ----------
let RELX = null;
function relIndex() { RELX = { g: G, n: (G.rel || []).length, m: {} }; for (const r of G.rel || []) { (RELX.m[r.a] = RELX.m[r.a] || []).push(r); (RELX.m[r.b] = RELX.m[r.b] || []).push(r); } }
const relsOf = id => { if (!RELX || RELX.g !== G || RELX.n !== (G.rel || []).length) relIndex(); return RELX.m[id] || []; };
const relOther = (r, id) => r.a === id ? r.b : r.a;
const relBetween = (a, b) => relsOf(a).find(r => relOther(r, a) === b) || null;
function addRel(a, b, s, l) { const r = relBetween(a, b); if (r) { r.s = s; r.l = l; return r; } const n = { a, b, s, l, m: false }; G.rel.push(n); RELX = null; return n; }
const relLabel = r => r.l + (r.m ? '' : '');
const relCol = s => s >= 2 ? 'up' : s > 0 ? '' : s <= -2 ? 'dn' : 'muted';

// ---------- staff ----------
const STAFF_LVL = ['None', 'Basic', 'Solid', 'Excellent', 'World-class'];
const LVL_COST = [0, 0.4, 1.5, 5, 12];
const STAFF_BY_SIZE = [0, 0, 1, 1, 2, 3, 4];
const lvlCost = (c, l) => +(LVL_COST[l] * (0.15 + tierOf(c))).toFixed(2); // $K per week
const agentAsk = (s, co) => Math.max(1, Math.round((8 + Math.max(0, s.q - 50) * 3) * (0.08 + 0.92 * coTier(co))));
const staffOf = co => Object.values(G.staff || {}).filter(s => s.co === co);
const agentNeed = co => Math.max(1, Math.ceil(roster(co).filter(w => w.co === co).length / 12));
function agentBonus(co) {
  const ag = staffOf(co).sort((a, b) => b.q - a.q); const need = agentNeed(co);
  const big = sizeIdx(G.cos[co]) >= 4;
  if (!ag.length) return big ? -1 : 0;
  const top = ag.slice(0, need); const cov = Math.min(1, ag.length / need);
  return +(cov * (avg(top.map(s => s.q)) - 50) / 20 - (1 - cov) * (big ? 1 : 0.4)).toFixed(2);
}
function hireStaff(s, co, sal) { s.co = co; s.sal = sal; s.wk = 104; }

// ---------- potential & development ----------
function rollPot(w) {
  const o = overall(w); const a = w.age;
  return clamp(Math.round(o + (a <= 22 ? rnd(3, 8) : a <= 26 ? rnd(2, 6) : a <= 30 ? rnd(0, 3) : 0)), Math.round(o), 19);
}
const DEV_ATTR = { B: ['brawl', 'tough', 'power'], H: ['aerial', 'athl', 'stamina'], T: ['tech', 'psych', 'safety'], P: ['power', 'tough', 'brawl'], A: ['athl', 'tech', 'aerial'], E: ['char', 'mic', 'acting'], L: ['aerial', 'athl', 'char'], S: ['brawl', 'tech', 'tough'] };
function develop(w, c) {
  if (w.nw) return;
  if (w.pot == null) w.pot = rollPot(w);
  const a = w.age;
  // roughly +1 overall a year for a young wrestler with a good trainer (14 attribute points), tapering with age
  let p = a <= 24 ? 0.12 : a <= 28 ? 0.08 : a <= 32 ? 0.03 : 0.01;
  p *= 0.6 + 0.15 * (c.trainer || 0);
  if (c.dojo && a <= 26) p += Math.max(c.dojo.q, 30 + 15 * (c.trainer || 0)) / 1000;
  if (relsOf(w.id).some(r => r.m && r.b === w.id && G.w[r.a] && inRoster(G.w[r.a], w.co))) p += 0.03;
  if (G.day - w.last <= 14) p *= 1.2; // ring time helps
  if (overall(w) < w.pot && Math.random() < p) {
    const pref = DEV_ATTR[w.style] || []; const cand = [...pref, ...pref, 'psych', 'safety', 'char', 'mic', 'stamina', ...ALLATTR].filter(k => w.a[k] < 20);
    const k = pick(cand); if (k) { w.a[k]++; w.dev = (w.dev || 0) + 1; w.devY = (w.devY || 0) + 1; }
  }
  if (a >= 35 && Math.random() < (a - 34) * 0.012 * ((c.trainer || 0) >= 3 ? 0.7 : 1)) { const k = pick(['stamina', 'athl', 'aerial', 'power', 'look']); w.a[k] = clamp(w.a[k] - 1, 1, 20); }
}

// ---------- morale ----------
const MORC = { pay: 'Pay', push: 'Push', use: 'Air time', form: 'Wins & losses', title: 'Champion', locker: 'Locker room', story: 'Storyline', co: 'Company', merch: 'Merch sales' };
function moraleCauses(w, ranks, ctx) {
  const co = w.co, c = G.cos[co]; const m = {};
  const ask = w.ppa ? askPPA(w, co) : askSalary(w, co);
  m.pay = clamp(Math.round(((w.sal || 0) / Math.max(0.01, ask) - 1) * 25), -12, 6);
  if (!w.nw && ranks && ranks[w.id]) { const d = PUSHK.indexOf(w.push || 'MC') - PUSHK.indexOf(ranks[w.id]); m.push = d >= 2 ? -12 : d === 1 ? -5 : d <= -1 ? 4 : 0; } else m.push = 0;
  const apps = w.hist.filter(h => h.d >= G.day - 28).length;
  const expect = w.nw || w.occ ? 0 : w.pop >= 60 ? 3 : w.pop >= 30 ? 2 : 1;
  m.use = apps === 0 ? (expect ? (w.pop >= 25 ? -10 : -4) : 0) : apps < expect ? -4 : apps > expect ? 3 : 1;
  if (w.cond < 45) m.use -= 3;
  const res = w.hist.filter(h => h.res === 'W' || h.res === 'L').slice(0, 6);
  m.form = clamp(Math.round(res.reduce((a, h) => a + (h.res === 'W' ? 1.5 : -1.5), 0)), -8, 8);
  m.title = heldBy(w.id).length ? 5 : 0;
  let lk = 0; for (const r of relsOf(w.id)) { const o = G.w[relOther(r, w.id)]; if (o && inRoster(o, co)) lk += r.s > 0 ? r.s * 0.8 : r.s * 1.5; }
  if (ctx.leader && ctx.leader !== w.id) lk += 2;
  m.locker = clamp(Math.round(lk), -8, 6);
  m.story = ctx.feud.has(w.id) ? 3 : 0;
  m.co = (c.money < 0 ? -5 : 0) + (c.ratings.length && avg(c.ratings.slice(-6)) >= 68 ? 2 : 0) + (w.pop > c.pop + 25 ? -3 : 0) + (G.owner || co !== G.player ? 0 : G.board < 30 ? -2 : 0);
  m.merch = ctx.topMerch.has(w.id) ? 3 : 0;
  return m;
}
const morTotal = m => Object.values(m || {}).reduce((a, b) => a + b, 0);
function moraleWeekly() {
  for (const co in G.cos) {
    const c = G.cos[co]; const ros = roster(co).filter(w => w.co === co);
    const ranks = pushRanks(co);
    const ldr = ros.filter(w => (w.rsp || 0) >= 15 && w.age >= 30).sort((a, b) => (b.rsp || 0) - (a.rsp || 0) || b.pop - a.pop)[0];
    c.leader = ldr ? ldr.id : null;
    const ctx = { leader: c.leader, feud: new Set(G.feuds.filter(f => f.co === co).flatMap(f => [f.a, f.b])), topMerch: new Set(ros.filter(w => w.ms).sort((a, b) => b.ms - a.ms).slice(0, 3).map(w => w.id)) };
    for (const w of ros) {
      const m = moraleCauses(w, ranks, ctx); w.moc = m;
      const target = clamp(58 + morTotal(m), 5, 100);
      w.mor = clamp(w.mor + (target - w.mor) * 0.25, 0, 100);
      w.lowWk = w.mor < 20 ? (w.lowWk || 0) + 1 : 0;
      if (co === G.player && w.lowWk === 6) {
        const worst = Object.entries(m).sort((a, b) => a[1] - b[1])[0];
        mail(w.name, 'I want my release', `Things aren't working for me here. The biggest problem is ${MORC[worst[0]].toLowerCase()}. If you can't fix it I'd rather be released — and I won't be signing another deal with you.`, { wid: w.id });
      }
    }
  }
}

// ---------- locker-room events ----------
function lockerEvents() {
  for (const co in G.cos) {
    const c = G.cos[co]; if (Math.random() > 0.06) continue;
    const ros = roster(co).filter(w => w.co === co && !w.nw);
    // real-life heat: two people who can't stand each other in the same locker room
    const hot = (G.rel || []).filter(r => r.s <= -2 && G.w[r.a] && G.w[r.b] && G.w[r.a].co === co && G.w[r.b].co === co);
    if (hot.length && Math.random() < 0.5) {
      const r = pick(hot); const a = G.w[r.a], b = G.w[r.b];
      a.mor = clamp(a.mor - 6, 0, 100); b.mor = clamp(b.mor - 6, 0, 100);
      if (c.pop >= 35 || co === G.player) news(`Backstage: reports of a confrontation between ${a.name} and ${b.name} at ${c.short}.`, co);
      if (co === G.player) mail('Talent Relations', `Backstage incident: ${a.name} and ${b.name}`, `${a.name} and ${b.name} had to be separated backstage. There's real heat between them (${r.l.toLowerCase()}).\n\nBoth are unhappy. Putting them in the ring together can make for a gripping, stiff match — but it keeps the locker room tense.`, { wid: a.id });
      continue;
    }
    // new friendships form between regular tag partners; new heat forms when an unhappy wrestler resents a top star
    const tm = Object.values(G.teams).filter(t => t.co === co && t.m.every(i => G.w[i] && G.w[i].co === co));
    if (tm.length && Math.random() < 0.5) { const t = pick(tm); const r = relBetween(t.m[0], t.m[1]); if (!r || r.s < 2) addRel(t.m[0], t.m[1], 2, 'Friends'); continue; }
    const sad = ros.filter(w => w.mor < 25 && w.pop >= 30); const top = ros.filter(w => w.push === 'ME');
    if (sad.length && top.length) { const a = pick(sad), b = pick(top); if (a.id !== b.id && !relBetween(a.id, b.id)) { addRel(a.id, b.id, -2, 'Strong dislike'); if (co === G.player) mail('Talent Relations', `Tension: ${a.name} and ${b.name}`, `${a.name} has been complaining that ${b.name} gets everything handed to them. There's real resentment now.`, { wid: a.id }); } }
  }
}

// ---------- match effects ----------
function backstageAdjust(s, ev, r, ws, det) {
  if (!ws.length) return r;
  r += clamp((avg(ws.map(w => w.mor)) - 55) / 12, -3, 1.5);
  const c = G.cos[ev.co];
  if (s.type === 'match') {
    r += c.agentB ?? 0;
    for (const sd of s.sides) for (let i = 0; i < sd.length; i++) for (let j = i + 1; j < sd.length; j++) { const x = relBetween(sd[i], sd[j]); if (x && x.s > 0) { r += 1.5; i = sd.length; break; } }
    if (s.sides.length === 2) for (const a of s.sides[0]) for (const b of s.sides[1]) { const x = relBetween(a, b); if (x && x.s <= -2) r += 1; }
  } else if (s.b) { const x = relBetween(s.a, s.b); if (x && x.s <= -2) r += 2; }
  return r;
}

// ---------- dojos ----------
const dojoMonth = c => c.home === 'JP' ? 4 : c.home === 'MX' ? 3 : 7;
const dojoCost = c => Math.round(10 + 220 * tierOf(c));
const dojoUpkeep = c => c.dojo ? +((0.1 + c.dojo.fac / 50) * (0.2 + tierOf(c))).toFixed(2) : 0;
function graduate(c) {
  const d = c.dojo; const n = clamp(Math.round(1 + d.q / 35 + d.fac / 60 + rnd(-0.6, 0.6)), 1, 6);
  const out = [];
  for (let i = 0; i < n * 3 && out.length < n; i++) {
    const w = genProspect(c.home); if (!w) continue;
    if (d.g !== 'X' && w.g !== d.g) { delete G.w[w.id]; touch(); continue; }
    w.age = rint(19, 23); w.gen = false; w.dojo = c.id;
    const base = 4 + d.q / 22 + (c.trainer || 0) * 0.4;
    ALLATTR.forEach(k => w.a[k] = clamp(Math.round(base + rnd(-2, 2.5)), 1, 14));
    w.pot = clamp(Math.round(overall(w) + rnd(4, 9) + d.q / 40), 8, 19);
    for (const r of RK) w.rp[r] = clamp(r === c.home ? rnd(3, 9) : 1, 1, 100); syncW(w);
    const ppa = !!c.ppa; sign(w, c.id, +((ppa ? askPPA(w, c.id) : askSalary(w, c.id)) * 0.6).toFixed(2), 104, ppa);
    w.push = 'JB'; if (c.home === 'JP') setGimmick(w, 'Young Lion', false);
    out.push(w);
  }
  d.last = dateOf(G.day).getUTCFullYear(); (d.hist = d.hist || []).unshift({ y: d.last, ids: out.map(w => w.id), names: out.map(w => w.name) }); if (d.hist.length > 8) d.hist.pop();
  if (out.length && (c.pop >= 40 || c.id === G.player)) news(`${c.short}: ${out.length} graduate${out.length === 1 ? '' : 's'} of the ${d.name} make their debut — ${out.map(w => w.name).join(', ')}.`, c.id);
  if (c.id === G.player) mail('Head Trainer', `Graduation day at the ${d.name}`, `${out.length} trainee${out.length === 1 ? ' has' : 's have'} graduated and joined your roster on two-year developmental deals:\n\n${out.map(w => `• ${w.name}, ${w.age} (${STYLE[w.style][0]})`).join('\n')}\n\nThey're raw, but they have room to grow. Book them in openers and give them time — a good head trainer and ring time speed things up.`, { go: 'locker' });
}
function dojoWeekly() {
  const yr = dateOf(G.day).getUTCFullYear(), mo = dateOf(G.day).getUTCMonth() + 1;
  for (const c of Object.values(G.cos)) if (c.dojo && c.dojo.last !== yr && mo === dojoMonth(c) && (c.id === G.player || roster(c.id).length < (c.target || 20) * 1.3)) graduate(c);
}

// ---------- merchandise ----------
const MERCHK = [0.05, 0.3, 1.5, 5, 16, 35];
const merchUnit = (w, c) => Math.pow(popIn(w, c.home) / 100, 3) * (0.6 + gimR(w) / 125 + (w.a.char + w.a.look) / 50);
const merchMult = c => (0.5 + 0.12 * (c.merch ?? 2));
const merchUpCost = c => Math.round(Math.pow((c.merch ?? 2) + 1, 2) * (1 + 120 * tierOf(c)));
function merchWeekly(c) {
  let tot = 0; const k = MERCHK[maxLvl(c)] * merchMult(c);
  for (const w of roster(c.id)) { if (w.co !== c.id || w.nw) continue; const v = +(merchUnit(w, c) * k).toFixed(3); w.ms = v; w.msY = (w.msY || 0) + v; tot += v; }
  return tot;
}

// ---------- TV deals (player negotiation) ----------
const dealMult = c => c.deal && c.deal.until > G.day ? c.deal.mult : 1;
function tvLeverage(c, lvl) { return (c.rp[c.home] - THRESH[lvl]) / 15 + ((c.ratings.length ? avg(c.ratings.slice(-8)) : 50) - OFFER_RATING[lvl]) / 10; }
function negotiateTV(c, lvl, ask, years, clause, noise) {
  const lev = tvLeverage(c, lvl) + (clause ? 0.6 : 0) + (years - 1) * 0.25 + (noise || 0);
  const max = +(1 + clamp(lev, 0, 3) / 6).toFixed(2);
  if (ask <= max + 1e-9) return { ok: true, max };
  return { ok: false, max: Math.floor(max * 20) / 20 };
}
function signDeal(c, lvl, mult, years, clause) { c.deal = { lvl, mult, until: G.day + years * 364, minR: clause ? Math.max(45, Math.round(OFFER_RATING[lvl] - 3)) : 0, strikes: 0, signed: G.day }; }
function dealWeekly(c) {
  const d = c.deal; if (!d) return;
  if (d.minR && c.ratings.length >= 4 && avg(c.ratings.slice(-6)) < d.minR) {
    d.strikes++;
    if (d.strikes === 2) mail('Broadcast partner', 'Quality clause warning', `Your recent shows have averaged ${avg(c.ratings.slice(-6)).toFixed(0)}, below the ${d.minR} your deal requires. One more month like this and we'll cut the rights fee.`, { go: 'business' });
    if (d.strikes >= 6) { d.mult = Math.min(d.mult, 0.85); d.minR = 0; mail('Broadcast partner', 'Rights fee cut', `Show quality stayed below the level in your contract, so the rights fee has been cut to ${Math.round(d.mult * 100)}% of standard for the rest of the deal.`, { go: 'business' }); }
  } else if (d.strikes) d.strikes = Math.max(0, d.strikes - 1);
  if (d.until <= G.day && !d.renewMail) { d.renewMail = true; mail('Broadcast partner', 'Your TV deal is up for renewal', `Your ${LVL[d.lvl].toLowerCase()} deal has run its course. Until a new one is signed you're paid the standard rate.\n\nOpen the offer to negotiate the next contract.`, { tvrenew: maxLvl(c), noise: +rnd(-0.4, 0.4).toFixed(2) }); }
}

// ---------- sponsors ----------
const SP_A = ['Apex', 'Ironclad', 'Redline', 'Northstar', 'Volt', 'Summit', 'Blackrock', 'Crimson', 'Harbor', 'Falcon', 'Granite', 'Nova', 'Riverside', 'Sakura', 'Dragonfly', 'Southern Cross', 'Thistle', 'Kingsway', 'Lone Star', 'Maple Leaf', 'Rising Sun', 'Sierra', 'Copperhead', 'Bulldog'];
const SP_B = ['Energy Drinks', 'Motors', 'Gaming', 'Gyms', 'Burgers', 'Mobile', 'Insurance', 'Supplements', 'Tools', 'Credit Union', 'Brewing', 'Logistics', 'Pizza', 'Sportswear', 'Car Wash', 'Ramen', 'Taco Co.', 'Barbers'];
const SP_COND = {
  none: ['No conditions', 1],
  family: ['Family friendly: no street fights, hardcore, tables, last man standing or I Quit matches', 1.4],
  quality: ['Keep the average show rating at or above the agreed level', 1.3],
  crowds: ['Every show at least 60% full', 1.25],
  star: ['Their chosen star must appear on every TV show and major event', 1.35]
};
const sponsorSlots = c => 1 + Math.floor(sizeIdx(c) / 2);
function sponsorOffer(c) {
  const kind = pick(['none', 'none', 'family', 'quality', 'crowds', 'star']);
  const star = kind === 'star' ? roster(c.id).filter(w => w.co === c.id && !w.nw && w.inj <= 0).sort((a, b) => b.pop - a.pop)[0] : null;
  if (kind === 'star' && !star) return null;
  const wk = +((0.05 + Math.pow(power(c) / 100, 2.2) * 120) * rnd(0.7, 1.3) * SP_COND[kind][1]).toFixed(2);
  return { name: pick(SP_A) + ' ' + pick(SP_B), kind, wk, len: pick([26, 52, 52]), minR: kind === 'quality' ? Math.max(45, Math.round((c.ratings.length ? avg(c.ratings.slice(-6)) : 50) - 3)) : 0, star: star ? star.id : null };
}
function sponsorBreach(sp, why) {
  sp.strikes = (sp.strikes || 0) + 1;
  if (sp.strikes >= 2) { G.spons = G.spons.filter(x => x !== sp); mail(sp.name, 'We are ending our sponsorship', `${why}\n\nThat breaks our agreement for the second time, so we're pulling out.`, { go: 'business' }); }
  else mail(sp.name, 'Sponsorship warning', `${why}\n\nThat's not what we signed up for. Do it again and we walk.`, { go: 'business' });
}
function sponsorShow(ev, segs, res) {
  if (ev.co !== G.player || !G.spons) return;
  for (const sp of [...G.spons]) {
    if (sp.kind === 'family' && segs.some(s => s.type === 'match' && ['street', 'hardcore', 'tables', 'lms', 'iquit'].includes(s.stip))) sponsorBreach(sp, `${ev.name} featured exactly the kind of violent match we asked you not to run.`);
    else if (sp.kind === 'crowds' && res.fill < 0.6) sponsorBreach(sp, `${ev.name} was only ${Math.round(res.fill * 100)}% full.`);
    else if (sp.kind === 'star' && ev.kind !== 'LIVE' && G.w[sp.star] && G.w[sp.star].inj <= 0 && inRoster(G.w[sp.star], G.player) && !segs.some(s => segIds(s).includes(sp.star))) sponsorBreach(sp, `${G.w[sp.star].name} wasn't on ${ev.name}.`);
  }
}
function sponsorWeekly(c) {
  G.spons = G.spons || [];
  let inc = 0;
  for (const sp of [...G.spons]) {
    if (sp.until <= G.day) { G.spons = G.spons.filter(x => x !== sp); mail(sp.name, 'Sponsorship complete', `Our deal has ended. Thanks for having us — we may be back.`); continue; }
    if (sp.kind === 'quality' && c.ratings.length >= 3 && avg(c.ratings.slice(-6)) < sp.minR && !sp.warnWk) { sp.warnWk = 4; sponsorBreach(sp, `Your shows are averaging ${avg(c.ratings.slice(-6)).toFixed(0)}, below the ${sp.minR} we agreed.`); }
    if (sp.warnWk) sp.warnWk--;
    if (sp.kind === 'star' && (!G.w[sp.star] || !inRoster(G.w[sp.star], G.player))) { G.spons = G.spons.filter(x => x !== sp); mail(sp.name, 'We are ending our sponsorship', `Our deal was built around ${wn(sp.star)}, who is no longer with you.`); continue; }
    inc += sp.wk;
  }
  const pending = G.inbox.some(m => m.spon && !m.done && G.day - m.day < 21);
  if (!pending && G.spons.length < sponsorSlots(c) && Math.random() < 0.12) {
    const o = sponsorOffer(c);
    if (o) mail(o.name, `Sponsorship offer: ${money(o.wk)} a week`, `${o.name} would like to sponsor ${c.short}.\n\nPayment: ${money(o.wk)} per week for ${o.len} weeks (${money(o.wk * o.len)} in total).\nCondition: ${SP_COND[o.kind][0]}${o.kind === 'quality' ? ` — at least ${o.minR}` : ''}${o.star ? ` — ${wn(o.star)}` : ''}.\n\nBreak the condition twice and they pull out.`, { spon: o });
  }
  return inc;
}

// ---------- tours ----------
const TOUR_FALLBACK = { NA: ['Chicago', 'Philadelphia', 'Dallas', 'Atlanta', 'Toronto', 'Las Vegas', 'Orlando', 'Boston', 'Detroit', 'Seattle'], UK: ['London', 'Manchester', 'Glasgow', 'Birmingham', 'Cardiff', 'Leeds', 'Newcastle', 'Dublin', 'Bristol', 'Belfast'], EU: ['Berlin', 'Paris', 'Madrid', 'Milan', 'Vienna', 'Oberhausen', 'Stockholm', 'Warsaw', 'Brussels', 'Amsterdam'], JP: ['Tokyo', 'Osaka', 'Nagoya', 'Sapporo', 'Fukuoka', 'Sendai', 'Hiroshima', 'Kobe', 'Yokohama', 'Niigata'], MX: ['Mexico City', 'Guadalajara', 'Monterrey', 'Puebla', 'Tijuana', 'Acapulco', 'León', 'Querétaro', 'Mérida', 'Cancún'], OZ: ['Melbourne', 'Sydney', 'Brisbane', 'Perth', 'Adelaide', 'Auckland', 'Wellington', 'Hobart', 'Gold Coast', 'Canberra'] };
function tourVenues(region, cap, n) {
  const list = typeof WORLD !== 'undefined' && WORLD && WORLD.venues && WORLD.venues[region] ? WORLD.venues[region].filter(v => v[1] >= cap * 0.5 && v[1] <= cap * 2.5) : [];
  const out = list.sort(() => Math.random() - 0.5).slice(0, n).map(v => ({ name: v[0], cap: Math.min(v[1], cap) }));
  const fb = TOUR_FALLBACK[region].slice().sort(() => Math.random() - 0.5);
  while (out.length < n) out.push({ name: fb[out.length % fb.length], cap });
  return out;
}
function bookTour(c, o) {
  const id = nid('tour'); const vs = tourVenues(o.region, o.cap, o.n); let d = o.start, made = 0, skipped = 0;
  for (let k = 0; k < o.n; k++) {
    while (eventsOn(c.id, d).length && d < o.start + o.n * (o.gap + 3)) d++;
    if (eventsOn(c.id, d).length) { skipped++; continue; }
    const name = `${o.name} — ${vs[k].name}`.slice(0, 60);
    G.custom.push({ id: `${c.id}-${d}-${name.replace(/[^A-Za-z0-9 ]/g, '')}`, co: c.id, day: d, name, kind: 'LIVE', cap: vs[k].cap, len: o.len || 120, region: o.region, major: k === o.n - 1 && o.finale, tour: id, tourName: o.name });
    made++; d += o.gap;
  }
  (G.tours2 = G.tours2 || {})[id] = { id, co: c.id, name: o.name, region: o.region, start: o.start, n: made };
  return made;
}

// ---------- brands ----------
const isSplit = c => !!(c && c.brands && new Set(c.shows.map(s => s.brand).filter(Boolean)).size >= 2);
const brandName = (c, b) => c && c.brands && c.brands[b] ? c.brands[b].n : '';
function brandOK(w, ev) { if (!ev.brand || !w.br || w.co !== ev.co) return true; return w.br === ev.brand || !isSplit(G.cos[ev.co]); }
function brandOfTitle(t) { const c = G.cos[t.co]; if (!isSplit(c) || !t.holder.length) return t.brand || 0; const bs = new Set(t.holder.map(h => G.w[h] && G.w[h].br).filter(Boolean)); return bs.size === 1 ? [...bs][0] : t.brand || 0; }
function draftBrands(c) {
  const ks = Object.keys(c.brands).map(Number); const cnt = Object.fromEntries(ks.map(k => [k, { M: 0, F: 0, p: 0 }]));
  const ros = roster(c.id).filter(w => w.co === c.id && !w.occ).sort((a, b) => b.pop - a.pop);
  for (const w of ros) { const g = w.g; const k = ks.sort((a, b) => cnt[a][g] - cnt[b][g] || cnt[a].p - cnt[b].p)[0]; w.br = k; cnt[k][g]++; cnt[k].p += w.pop; }
  for (const t of titlesOf(c.id)) t.brand = brandOfTitle(t);
}
function assignBrand(w, c) {
  if (!isSplit(c) || w.co !== c.id) return;
  const ks = Object.keys(c.brands).map(Number); const n = k => roster(c.id).filter(x => x.br === k && x.g === w.g).length;
  w.br = ks.sort((a, b) => n(a) - n(b))[0];
}

// ---------- weekly business for every company ----------
function businessWeekly() {
  const wk = Math.floor(G.day / 7);
  for (const c of Object.values(G.cos)) {
    let rev = merchWeekly(c), cost = 0;
    c.merchWk = +rev.toFixed(2);
    for (const s of staffOf(c.id)) cost += s.sal / 52;
    cost += lvlCost(c, c.trainer || 0) + lvlCost(c, c.creative || 0) + dojoUpkeep(c);
    if (c.id === G.player) { rev += sponsorWeekly(c); dealWeekly(c); }
    c.money += rev - cost; c.weekRev += rev; c.weekCost += cost;
    c.agentB = agentBonus(c.id);
    if (c.id !== G.player && wk % 4 === 3) aiStaff(c);
    if (c.id !== G.player && wk % 52 === 20) aiBrandSplit(c);
  }
  for (const s of Object.values(G.staff || {})) if (s.co !== 'FA') { s.wk--; if (s.wk <= 0) { if (s.co !== G.player && Math.random() < 0.7) s.wk = 104; else { if (s.co === G.player) mail('Talent Relations', `${s.name} has left`, `Road agent ${s.name}'s contract expired.`, { go: 'locker' }); s.co = 'FA'; } } else if (s.co === G.player && s.wk === 6) mail('Talent Relations', `${s.name}: contract expiring`, `Road agent ${s.name}'s deal ends in 6 weeks. Renew from the Locker Room → Staff tab.`, { go: 'locker' }); }
}
function aiStaff(c) {
  const need = agentNeed(c.id); const have = staffOf(c.id).length;
  if (have < need && c.money > 0) { const fa = Object.values(G.staff).filter(s => s.co === 'FA' && s.age < 76).sort((a, b) => b.q - a.q).find(s => agentAsk(s, c.id) < c.money * 0.2 + 20); if (fa) hireStaff(fa, c.id, agentAsk(fa, c.id)); }
  const tgt = STAFF_BY_SIZE[sizeIdx(c)] ?? 0; c.trainer = tgt; c.creative = tgt;
}

function backstageWeekly() {
  const wk = Math.floor(G.day / 7);
  moraleWeekly(); lockerEvents(); dojoWeekly();
  for (const w of Object.values(G.w)) if (w.co !== 'FA') develop(w, G.cos[w.co]);
  if (wk % 52 === 4) { for (const s of Object.values(G.staff || {})) { s.age++; if (s.age > 78 && s.co === 'FA') delete G.staff[s.id]; } for (const w of Object.values(G.w)) w.msY = 0; }
}

// ---------- setup ----------
function backstageInit(ids) {
  G.rel = G.rel || []; G.staff = G.staff || {}; G.spons = G.spons || [];
  const W_ = typeof WORLD !== 'undefined' && WORLD ? WORLD : null;
  let map = ids;
  if (W_ && !map) { const byName = {}; for (const w of Object.values(G.w)) byName[w.name] = byName[w.name] || w.id; map = W_.w.map(r => byName[r.n] || null); }
  if (W_ && map) {
    W_.w.forEach((r, i) => { const w = G.w[map[i]]; if (!w) return; if (r.rsp) w.rsp = r.rsp; if (r.br && w.co === r.co) w.br = r.br; });
    if (!G.rel.length) for (const [i, j, s, l, m] of W_.rels || []) { const a = map[i], b = map[j]; if (G.w[a] && G.w[b]) G.rel.push({ a, b, s, l, m: !!m }); }
    if (!Object.keys(G.staff).length) for (const s of W_.staff || []) { const id = nid('st'); G.staff[id] = { id, name: s.n, age: s.age, nat: s.nat, q: s.q, co: G.cos[s.co] ? s.co : 'FA', pic: s.pic, sal: 0, wk: rint(30, 150) }; G.staff[id].sal = G.staff[id].co === 'FA' ? 0 : agentAsk(G.staff[id], G.staff[id].co); }
  }
  RELX = null;
  for (const c of Object.values(G.cos)) {
    const t = STAFF_BY_SIZE[sizeIdx(c)] ?? 0;
    c.trainer = c.trainer ?? t; c.creative = c.creative ?? t; c.merch = c.merch ?? Math.min(10, Math.round(1 + sizeIdx(c) * 1.5));
    if (c.dojo) { c.dojo.hist = c.dojo.hist || []; c.dojo.last = c.dojo.last ?? dateOf(G.day).getUTCFullYear() - (dateOf(G.day).getUTCMonth() + 1 > dojoMonth(c) ? 0 : 1); }
    if (isSplit(c)) for (const T of titlesOf(c.id)) T.brand = brandOfTitle(T);
    if (c.id !== G.player && !staffOf(c.id).length) aiStaff(c);
    c.agentB = agentBonus(c.id);
  }
  for (const w of Object.values(G.w)) if (w.pot == null && !w.nw) w.pot = rollPot(w);
  const pc = G.cos[G.player];
  if (pc && staffOf(G.player).length < agentNeed(G.player) && roster(G.player).length >= 6) mail('Talent Relations', 'You need road agents', `${pc.short} has ${staffOf(G.player).length} road agent${staffOf(G.player).length === 1 ? '' : 's'} for a roster that needs about ${agentNeed(G.player)}. Agents lay out the matches — without enough of them, match quality suffers.\n\nHire experienced agents from Locker Room → Staff.`, { go: 'locker' });
}

// ---------- creative team pitches ----------
function creativePitch() {
  const c = G.cos[G.player]; if (!c || !(c.creative >= 1)) return;
  const busy = new Set(G.feuds.filter(f => f.co === G.player).flatMap(f => [f.a, f.b]));
  const ros = roster(G.player).filter(w => w.co === G.player && !w.nw && !busy.has(w.id) && w.inj <= 0);
  const ideas = [];
  for (const a of ros) for (const b of ros) {
    if (a.id >= b.id || a.g !== b.g || a.align === b.align || (isSplit(c) && a.br && b.br && a.br !== b.br) || (G.pitched || {})[a.id + b.id] > G.day - 180) continue;
    const pa = PUSHK.indexOf(a.push || 'MC'), pb = PUSHK.indexOf(b.push || 'MC'); if (Math.abs(pa - pb) > 1 || Math.max(pa, pb) > 2) continue;
    const r = relBetween(a.id, b.id);
    ideas.push({ a, b, sc: a.pop + b.pop + (r && r.s <= -2 ? 25 : 0) + (r && r.s > 0 && (teamOf(a.id) || {}).m && teamOf(a.id).m.includes(b.id) ? 20 : 0) + rnd(0, 30 - c.creative * 5) * -1 + rnd(0, 20), r });
  }
  ideas.sort((x, y) => y.sc - x.sc);
  const pick2 = ideas.slice(0, Math.min(2, c.creative >= 3 ? 2 : 1));
  if (!pick2.length) return;
  const pitch = pick2[0]; (G.pitched = G.pitched || {})[pitch.a.id + pitch.b.id] = G.day;
  const why = pitch.r && pitch.r.s <= -2 ? `There's genuine heat between them backstage (${pitch.r.l.toLowerCase()}) — it'll come through on screen.` : `${pitch.a.name} (${ALIGN[pitch.a.align].toLowerCase()}) and ${pitch.b.name} (${ALIGN[pitch.b.align].toLowerCase()}) are at a similar level and neither has a storyline.`;
  const nm = nextMajor(G.player, G.day + 21);
  mail('Creative Team', `Pitch: ${pitch.a.name} vs ${pitch.b.name}`, `${why}\n\n${nm ? `Build it on TV and blow it off at ${nm.name} (${fmtDate(nm.day, false)}).` : 'Build it on TV and pay it off at your next big show.'}${pick2[1] ? `\n\nAlso worth a look: ${pick2[1].a.name} vs ${pick2[1].b.name}.` : ''}`, { pitch: [pitch.a.id, pitch.b.id], payoff: nm ? nm.id : null, wid: pitch.a.id });
}

// ---------- creating and running brand splits (any promotion) ----------
// A new show starts on the company's own streaming/live level; networks only carry shows already on TV.
function addBrandShow(c, o) {
  const lvl = Math.min(c.dist || 0, 2);
  const every = +o.every || 1;
  c.shows.push({ name: (o.name || c.short + ' Show').slice(0, 40), dow: +o.dow, every, off: (Math.floor(G.day / 7) + 1) % every, lvl, cap: +o.cap || 300, len: +o.len || 120, brand: +o.brand || undefined, own: true });
}
function createSplit(c, names, assign, extra) {
  c.brands = {}; names.forEach((n, i) => c.brands[i + 1] = { n: (n || 'Brand ' + (i + 1)).slice(0, 30) });
  c.shows.forEach((s, i) => { const b = +assign[i]; if (b) s.brand = b; else delete s.brand; });
  (extra || []).forEach(o => addBrandShow(c, o));
  draftBrands(c);
  if (c.pop >= 25 || c.id === G.player) news(`${c.short} has split its roster into brands: ${names.join(' and ')}.`, c.id);
}
function endSplit(c) { c.shows.forEach(s => delete s.brand); roster(c.id).forEach(w => { if (w.co === c.id) delete w.br; }); titlesOf(c.id).forEach(t => t.brand = 0); if (c.pop >= 25 || c.id === G.player) news(`${c.short} has ended its brand split.`, c.id); }
function splitProblems(names, assign, extra) {
  const out = [];
  if (names.length < 2) out.push('A split needs at least two brands.');
  names.forEach((n, i) => { if (!assign.some(b => +b === i + 1) && !(extra || []).some(o => +o.brand === i + 1)) out.push(`${n || 'Brand ' + (i + 1)} has no show — give it one of your shows or add a new one.`); });
  return out;
}
// AI promotions decide for themselves once a year
function aiBrandSplit(c) {
  const weekly = c.shows.filter(s => (s.every || 1) === 1);
  const ros = roster(c.id).filter(w => w.co === c.id && !w.nw).length;
  if (!isSplit(c) && weekly.length >= 2 && ros >= 90 && power(c) >= 60 && Math.random() < 0.2) createSplit(c, weekly.slice(0, 2).map(s => s.name.replace(new RegExp('^' + c.short + '\\s*', 'i'), '') || s.name), c.shows.map(s => { const k = weekly.indexOf(s); return k >= 0 && k < 2 ? k + 1 : 0; }), []);
  else if (isSplit(c) && ros < 40 && Math.random() < 0.5) endSplit(c);
}
