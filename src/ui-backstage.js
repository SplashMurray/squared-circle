// ===== UI for backstage & business: locker room, staff, dojo, business, tours, brands =====
// Continues the UI block opened in ui.js (shares its scope); concatenate after ui-booking.js, then ui-legacy.js.

const morBar = w => `<div class="row" style="flex-wrap:nowrap;gap:6px"><span style="width:24px;text-align:right">${Math.round(w.mor)}</span><div class="sp" style="min-width:60px">${bar(w.mor)}</div></div>`;
const causeChips = (m, n = 3) => Object.entries(m || {}).filter(([, v]) => v).sort((a, b) => Math.abs(b[1]) - Math.abs(a[1])).slice(0, n).map(([k, v]) => `<span class="chip ${v > 0 ? 'F' : 'H'}" title="${MORC[k]} ${v > 0 ? '+' : ''}${v}">${MORC[k]} ${v > 0 ? '+' : ''}${v}</span>`).join(' ');
const potText = w => { if (w.nw || w.pot == null) return '—'; const g = w.pot - overall(w); return g >= 5 ? '<span class="up">Big upside</span>' : g >= 2.5 ? '<span class="up">Still improving</span>' : g >= 1 ? 'Some upside' : '<span class="muted">At their peak</span>'; };
const brandChip = w => { const c = G.cos[w.co]; return isSplit(c) && w.br ? `<span class="chip role" title="Brand">${esc(brandName(c, w.br))}</span>` : ''; };

function backstagePanel(w) {
  const rels = relsOf(w.id).map(r => ({ r, o: G.w[relOther(r, w.id)] })).filter(x => x.o).sort((a, b) => Math.abs(b.r.s) - Math.abs(a.r.s));
  const own = w.co === G.player;
  return `<div class="grid g3" style="margin-top:14px">
   <div class="panel"><h3>Morale<span class="r">${morH(w.mor)}</span></h3><div class="pb" style="display:grid;gap:6px">${morBar(w)}
    ${w.moc ? Object.entries(w.moc).map(([k, v]) => `<div class="row small"><span class="muted">${MORC[k]}</span><span class="sp"></span><b class="${v > 0 ? 'up' : v < 0 ? 'dn' : 'muted'}">${v > 0 ? '+' : ''}${v}</b></div>`).join('') : '<span class="small muted">Updated every Monday.</span>'}</div></div>
   <div class="panel"><h3>Locker room</h3><div class="pb" style="display:grid;gap:6px">${rels.slice(0, 10).map(({ r, o }) => `<div class="row small"><span class="nm" data-go="profile:${o.id}">${esc(o.name)}</span>${o.co !== 'FA' ? badge(o.co) : ''}<span class="sp"></span><span class="${relCol(r.s)}">${esc(r.l)}${r.m ? (r.a === w.id ? ' (mentor)' : ' (protégé)') : ''}</span></div>`).join('') || '<span class="muted small">No notable relationships.</span>'}
    ${G.cos[w.co] && G.cos[w.co].leader === w.id ? '<div class="small up">Locker-room leader: lifts everyone’s morale.</div>' : ''}</div></div>
   <div class="panel"><h3>Development & business</h3><div class="pb" style="display:grid;gap:8px">
    <div class="row small"><span class="muted">Potential</span><span class="sp"></span>${potText(w)}</div>
    <div class="row small"><span class="muted">Improved this save</span><span class="sp"></span><b>${w.dev ? '+' + w.dev + ' attribute points' : '—'}</b></div>
    ${w.school ? `<div class="row small"><span class="muted">Trained at</span><span class="sp"></span>${esc(w.school)}${w.rookie ? ' (class of ' + w.rookie + ')' : ''}</div>` : ''}
    ${w.dojo ? `<div class="row small"><span class="muted">Trained at</span><span class="sp"></span>${esc((G.cos[w.dojo] && G.cos[w.dojo].dojo && G.cos[w.dojo].dojo.name) || 'a dojo')}</div>` : ''}
    <div class="row small"><span class="muted">Merch this week</span><span class="sp"></span><b>${w.ms ? money(w.ms) : '—'}</b></div>
    <div class="row small"><span class="muted">Merch this year</span><span class="sp"></span><b>${w.msY ? money(w.msY) : '—'}</b></div>
    ${isSplit(G.cos[w.co]) ? `<div class="row small"><span class="muted">Brand</span><span class="sp"></span>${own ? brandSel(w) : esc(brandName(G.cos[w.co], w.br) || 'Both brands')}</div>` : ''}
   </div></div></div>`;
}
const brandSel = w => { const c = G.cos[w.co]; return `<select data-ch="brand" data-id="${w.id}"><option value="0">Both brands</option>${Object.entries(c.brands).map(([k, b]) => `<option value="${k}" ${+w.br === +k ? 'selected' : ''}>${esc(b.n)}</option>`).join('')}</select>`; };

// ---------- Locker Room ----------
S.locker = () => {
  const c = P(); const [tab, th] = tabs('lock', [['mor', 'Morale'], ['rel', 'Relationships'], ['staff', 'Staff'], ['dojo', c.dojo ? c.dojo.name : 'Dojo']]);
  const ros = roster(G.player).filter(w => w.co === G.player);
  let body;
  if (tab === 'rel') {
    const ids = new Set(roster(G.player).map(w => w.id));
    const list = (G.rel || []).filter(r => ids.has(r.a) && ids.has(r.b)).sort((a, b) => a.s - b.s);
    body = `<div class="panel"><h3>${list.length} relationships inside your locker room</h3><div class="tw"><table><thead><tr><th>Between</th><th>Relationship</th><th class="n">Strength</th><th>Effect</th></tr></thead><tbody>${list.map(r => `<tr><td>${wl(r.a)} <span class="muted">&</span> ${wl(r.b)}</td><td class="${relCol(r.s)}">${esc(r.l)}${r.m ? ` (${esc(wn(r.a))} mentors)` : ''}</td><td class="n">${r.s > 0 ? '+' : ''}${r.s}</td><td class="small muted">${r.s <= -2 ? 'Both less happy; stiff, heated matches against each other; risk of backstage trouble' : r.s < 0 ? 'Slightly less happy together' : r.m ? 'Protégé develops faster; teaming works well' : 'Happier together; better as tag partners'}</td></tr>`).join('') || '<tr><td colspan="4" class="muted">No known relationships.</td></tr>'}</tbody></table></div>
     <div class="pb small muted">Relationships come from the Real World Chronicles data and change over time: regular tag partners become friends, and resentful wrestlers fall out with the stars above them.</div></div>`;
  } else if (tab === 'staff') {
    const mine = staffOf(G.player).sort((a, b) => b.q - a.q); const need = agentNeed(G.player);
    const fa = Object.values(G.staff).filter(s => s.co === 'FA' && s.age < 78).sort((a, b) => b.q - a.q).slice(0, 40);
    const sRow = (s, hire) => `<tr><td>${esc(s.name)}</td><td class="n">${s.age}</td><td>${esc(s.nat)}</td><td style="min-width:110px"><div class="row" style="flex-wrap:nowrap"><span style="width:24px;text-align:right">${s.q}</span><div class="sp">${bar(s.q)}</div></div></td><td class="n">${money(hire ? agentAsk(s, G.player) : s.sal)}/yr</td>${hire ? `<td class="n"><button class="btn sm p" data-act="hireagent" data-arg="${s.id}">Hire</button></td>` : `<td class="n">${s.wk} wks</td><td class="n"><button class="btn sm" data-act="renewagent" data-arg="${s.id}">Renew</button> <button class="btn sm d" data-act="fireagent" data-arg="${s.id}">Release</button></td>`}</tr>`;
    const lvlRow = (k, label, eff) => `<div class="row" style="gap:10px"><b style="width:130px">${label}</b><select data-ch="stafflvl" data-k="${k}">${STAFF_LVL.map((n, i) => `<option value="${i}" ${(c[k] || 0) === i ? 'selected' : ''}>${n} — ${money(lvlCost(c, i))}/wk</option>`).join('')}</select><span class="small muted">${eff}</span></div>`;
    body = `<div class="grid g2"><div class="panel"><h3>Departments</h3><div class="pb" style="display:grid;gap:12px">
      ${lvlRow('trainer', 'Head trainer', 'Faster development for younger wrestlers; slows veterans’ decline at Excellent or better.')}
      ${lvlRow('creative', 'Creative team', 'Storyline heat fades more slowly, gimmicks get over faster, and the team pitches storylines.')}
     </div></div>
     <div class="panel"><h3>Road agents<span class="r">match quality ${c.agentB >= 0 ? '+' : ''}${(c.agentB || 0).toFixed(1)}</span></h3><div class="pb small muted">Road agents lay out matches. You need about one per 12 wrestlers (${need} for your roster); the best ${need} set the quality bonus.</div>
      <table><thead><tr><th>Agent</th><th class="n">Age</th><th>Nat.</th><th>Quality</th><th class="n">Salary</th><th class="n">Contract</th><th></th></tr></thead><tbody>${mine.map(s => sRow(s)).join('') || '<tr><td colspan="7" class="muted">No road agents — your matches are laid out by the wrestlers themselves.</td></tr>'}</tbody></table></div></div>
     <div class="panel" style="margin-top:14px"><h3>Available road agents</h3><div class="tw"><table><thead><tr><th>Agent</th><th class="n">Age</th><th>Nat.</th><th>Quality</th><th class="n">Asking</th><th></th></tr></thead><tbody>${fa.map(s => sRow(s, true)).join('') || '<tr><td colspan="6" class="muted">Nobody available.</td></tr>'}</tbody></table></div></div>`;
  } else if (tab === 'dojo') {
    if (!c.dojo) body = `<div class="panel" style="max-width:720px"><h3>Open a training school</h3><div class="pb" style="display:grid;gap:10px"><div>A dojo turns out a class of homegrown trainees every year, on cheap developmental deals and with plenty of room to grow. Young wrestlers on your roster also develop faster.</div><div class="form"><span class="lbl">School name</span><input type="text" id="dojoname" value="${esc(c.short)} Academy"></div><div class="row"><button class="btn p" data-act="opendojo">Open for ${money(dojoCost(c))}</button><span class="small muted">Upkeep about ${money((0.1 + 20 / 50) * (0.2 + tierOf(c)))}/week</span></div></div></div>`;
    else {
      const d = c.dojo; const grads = ros.filter(w => w.dojo === c.id).sort((a, b) => a.age - b.age);
      const nextY = d.last === dateOf(G.day).getUTCFullYear() ? d.last + 1 : dateOf(G.day).getUTCFullYear();
      body = `<div class="grid g3"><div class="panel pb"><div class="lbl">Training quality</div><div class="kpi">${Math.max(d.q, 30 + 15 * (c.trainer || 0))}</div>${bar(Math.max(d.q, 30 + 15 * (c.trainer || 0)))}<div class="small muted" style="margin-top:6px">A better head trainer raises this.</div></div>
        <div class="panel pb"><div class="lbl">Facilities</div><div class="kpi">${d.fac}</div>${bar(d.fac)}<div class="row" style="margin-top:8px"><button class="btn sm" data-act="dojoup" ${d.fac >= 100 ? 'disabled' : ''}>Upgrade (+15) for ${money(Math.round((8 + d.fac) * (1 + 60 * tierOf(c))))}</button></div></div>
        <div class="panel pb"><div class="lbl">Next graduation</div><div class="kpi" style="font-size:22px">${MONS[dojoMonth(c) - 1]} ${nextY}</div><div class="small muted">Expect ${clamp(Math.round(1 + d.q / 35 + d.fac / 60), 1, 6)} graduates · upkeep ${money(dojoUpkeep(c))}/week</div></div></div>
       <div class="panel" style="margin-top:14px"><h3>Homegrown talent on your roster</h3>${wTable(grads)}</div>
       <div class="panel" style="margin-top:14px"><h3>Graduating classes</h3>${(d.hist || []).map(h => `<div class="ev" style="grid-template-columns:60px minmax(0,1fr)"><b>${h.y}</b><span>${h.ids.map((id, i) => G.w[id] ? wl(id) : esc(h.names[i])).join(', ')}</span></div>`).join('') || '<div class="pb muted">No classes yet this save.</div>'}</div>`;
    }
  } else {
    const list = gfilt(ros.filter(w => !w.nw)).sort((a, b) => a.mor - b.mor);
    const unhappy = list.filter(w => w.mor < 35).length;
    body = `<div class="grid g4" style="margin-bottom:14px"><div class="panel pb"><div class="lbl">Average morale</div><div class="kpi">${ros.length ? avg(ros.map(w => w.mor)).toFixed(0) : '—'}</div></div><div class="panel pb"><div class="lbl">Unhappy</div><div class="kpi ${unhappy ? 'dn' : ''}">${unhappy}</div></div><div class="panel pb"><div class="lbl">Locker-room leader</div><div class="kpi" style="font-size:20px">${c.leader ? wl(c.leader) : '—'}</div></div><div class="panel pb"><div class="lbl">Road agents</div><div class="kpi">${staffOf(G.player).length}<small> / ${agentNeed(G.player)} needed</small></div></div></div>
     <div class="panel"><h3>Morale, unhappiest first<span class="r">${genderFilter()}</span></h3><div class="tw"><table><thead><tr><th>Name</th><th>Morale</th><th>Biggest factors</th><th>Push</th><th class="n">Shows (4 wks)</th><th class="n">Contract</th></tr></thead><tbody>${list.map(w => `<tr class="click" data-go="profile:${w.id}"><td>${face(w)}<span class="nm">${esc(w.name)}</span>${statusChips(w)}</td><td style="min-width:120px">${morBar(w)}</td><td style="white-space:normal">${causeChips(w.moc)}</td><td class="small">${PUSH[pushOf(w, w.co)].label}</td><td class="n">${w.hist.filter(h => h.d >= G.day - 28).length}</td><td class="n">${w.wk} wks</td></tr>`).join('')}</tbody></table></div>
     <div class="pb small muted">Morale moves each week towards a level set by pay, push, air time, recent results, titles, friends and enemies on the roster, storylines, merch sales and how the company is doing. Happy wrestlers perform better and re-sign more cheaply; miserable ones ask to leave.</div></div>`;
  }
  return { t: 'Locker Room', sub: `${c.name} · morale, relationships, staff and training`, h: th + body };
};

// ---------- Business ----------
S.business = () => {
  const c = P(); const [tab, th] = tabs('biz', [['ov', 'Overview'], ['tv', 'TV deal'], ['sp', 'Sponsors'], ['merch', 'Merchandise']]);
  const L = maxLvl(c); const d = c.deal;
  let body;
  if (tab === 'tv') {
    body = `<div class="panel" style="max-width:820px"><h3>Television<span class="r">${LVL[L]}</span></h3><div class="pb form">
      <span class="lbl">Rights fee</span><div>${L >= 3 ? `${money(tvFee(c, L))} per weekly show${d && d.until > G.day ? ` (${Math.round(d.mult * 100)}% of standard)` : ' (standard rate)'}` : L ? `${money(tvFee(c, L))} per show` : 'No TV'}</div>
      <span class="lbl">Contract</span><div>${d && d.until > G.day ? `Signed ${fmtDate(d.signed, false)}, runs to ${fmtDate(d.until, false)} (${Math.ceil((d.until - G.day) / 7)} weeks left)` : L >= 3 ? 'No long-term deal — standard rate, renegotiate when the network makes an offer' : 'Networks start negotiating at national cable level'}</div>
      <span class="lbl">Quality clause</span><div>${d && d.minR ? `Average show rating ${d.minR}+ (recent average ${c.ratings.length ? avg(c.ratings.slice(-6)).toFixed(0) : '—'}${d.strikes ? `, ${d.strikes} warning${d.strikes === 1 ? '' : 's'}` : ''})` : 'None'}</div>
      <span class="lbl">International</span><div>${Object.entries(c.intl || {}).map(([r, l]) => `${REGIONS[r]}: ${LVL[l]}`).join(' · ') || 'None'}</div>
      <span class="lbl">Bargaining power</span><div>${L >= 3 ? `${tvLeverage(c, L) >= 2 ? '<span class="up">Strong</span>' : tvLeverage(c, L) >= 0.5 ? 'Fair' : '<span class="dn">Weak</span>'} — popularity at home ${c.rp[c.home].toFixed(0)} (network needs ${THRESH[L]}), recent ratings ${c.ratings.length ? avg(c.ratings.slice(-8)).toFixed(0) : '—'} (wants ${OFFER_RATING[L]})` : '—'}</div>
     </div><div class="pb small muted">When a network offers a deal you can negotiate the fee, the length and whether to accept a quality clause. Longer deals and quality clauses buy a bigger fee; a strong position lets you ask for more.</div></div>`;
  } else if (tab === 'sp') {
    body = `<div class="panel"><h3>Sponsors<span class="r">${(G.spons || []).length} of ${sponsorSlots(c)} slots</span></h3><table><thead><tr><th>Sponsor</th><th class="n">Per week</th><th>Condition</th><th class="n">Weeks left</th><th class="n">Warnings</th><th></th></tr></thead><tbody>${(G.spons || []).map(sp => `<tr><td><b>${esc(sp.name)}</b></td><td class="n">${money(sp.wk)}</td><td class="small" style="white-space:normal">${esc(SP_COND[sp.kind][0])}${sp.minR ? ' — ' + sp.minR : ''}${sp.star ? ' — ' + esc(wn(sp.star)) : ''}</td><td class="n">${Math.ceil((sp.until - G.day) / 7)}</td><td class="n ${sp.strikes ? 'dn' : ''}">${sp.strikes || 0}</td><td class="n"><button class="btn sm d" data-act="dropspon" data-arg="${esc(sp.name)}">End</button></td></tr>`).join('') || '<tr><td colspan="6" class="muted">No sponsors yet. Offers arrive in your inbox as the company grows.</td></tr>'}</tbody></table>
      <div class="pb small muted">Bigger promotions get more slots and bigger offers. Sponsors with conditions pay more — break the condition twice and they pull out.</div></div>`;
  } else if (tab === 'merch') {
    const ros = roster(G.player).filter(w => w.co === G.player && !w.nw).sort((a, b) => (b.msY || 0) - (a.msY || 0));
    body = `<div class="grid g3" style="margin-bottom:14px"><div class="panel pb"><div class="lbl">Merchandise department</div><div class="kpi">${c.merch ?? 2}<small>/10</small></div>${bar((c.merch ?? 2) * 10)}<div class="row" style="margin-top:8px"><button class="btn sm" data-act="merchup" ${(c.merch ?? 2) >= 10 ? 'disabled' : ''}>Upgrade for ${money(merchUpCost(c))}</button></div></div>
      <div class="panel pb"><div class="lbl">Retail & online sales</div><div class="kpi">${money(c.merchWk || 0)}<small>/week</small></div><div class="small muted">Grows with your stars’ popularity, their gimmicks and your TV reach (${LVL[L]}).</div></div>
      <div class="panel pb"><div class="lbl">Arena merch</div><div class="kpi">${money(avg(Object.values(G.results).filter(r => r.co === G.player && r.rev).slice(-6).map(r => r.rev.merch)) || 0)}<small>/show</small></div><div class="small muted">Sold at the venue, based on the crowd.</div></div></div>
     <div class="panel"><h3>Top sellers this year</h3><div class="tw"><table><thead><tr><th>#</th><th>Name</th><th class="n">This week</th><th class="n">This year</th><th>Gimmick</th><th class="n">Pop</th></tr></thead><tbody>${ros.slice(0, 25).map((w, i) => `<tr class="click" data-go="profile:${w.id}"><td class="muted">${i + 1}</td><td>${face(w)}<span class="nm">${esc(w.name)}</span></td><td class="n">${money(w.ms || 0)}</td><td class="n"><b>${money(w.msY || 0)}</b></td><td class="small">${esc(w.gim ? w.gim.name : '—')}</td><td class="n">${popIn(w, c.home).toFixed(0)}</td></tr>`).join('')}</tbody></table></div><div class="pb small muted">Your top three sellers get a morale boost.</div></div>`;
  } else {
    const res = Object.values(G.results).filter(r => r.co === G.player && r.rev && r.day > G.day - 28);
    const sum = k => res.reduce((a, r) => a + (r.rev[k] || 0), 0);
    const staffC = staffOf(G.player).reduce((a, s) => a + s.sal / 52, 0) * 4, deptC = (lvlCost(c, c.trainer || 0) + lvlCost(c, c.creative || 0) + dojoUpkeep(c)) * 4;
    const spon = (G.spons || []).reduce((a, s) => a + s.wk, 0) * 4, merch = (c.merchWk || 0) * 4;
    const talent = roster(G.player).reduce((a, w) => a + (w.co === G.player && !w.ppa ? w.sal / 13 : 0), 0) + res.reduce((a, r) => a + (r.costs ? r.costs.talent : 0), 0);
    const rows = [['TV rights', sum('tv')], ['Gate', sum('gate')], ['Pay-per-view / premium events', sum('ppv')], ['Arena merch', sum('merch')], ['Retail & online merch', merch], ['Sponsors', spon]];
    const costs = [['Talent', talent], ['Production, venues and travel', res.reduce((a, r) => a + (r.costs ? r.costs.prod + r.costs.venue + (r.costs.travel || 0) : 0), 0)], ['Road agents', staffC], ['Trainer, creative and dojo', deptC]];
    const tr = l => l.map(([k, v]) => `<tr><td>${k}</td><td class="n">${money(v)}</td></tr>`).join('');
    body = `<div class="grid g2"><div class="panel"><h3>Income, last 4 weeks (estimated)</h3><table><tbody>${tr(rows)}<tr><td><b>Total</b></td><td class="n"><b>${money(rows.reduce((a, x) => a + x[1], 0))}</b></td></tr></tbody></table></div>
     <div class="panel"><h3>Costs, last 4 weeks (estimated)</h3><table><tbody>${tr(costs)}<tr><td><b>Total</b></td><td class="n"><b>${money(costs.reduce((a, x) => a + x[1], 0))}</b></td></tr></tbody></table></div></div>
     <div class="grid g3" style="margin-top:14px"><div class="panel pb" data-act="tab" data-arg="biz:tv" style="cursor:pointer"><div class="lbl">TV</div><div class="kpi" style="font-size:20px">${LVL[L]}</div><div class="small muted">${d && d.until > G.day ? `${Math.round(d.mult * 100)}% deal to ${fmtDate(d.until, false)}` : 'Standard rate'}</div></div>
      <div class="panel pb" data-act="tab" data-arg="biz:sp" style="cursor:pointer"><div class="lbl">Sponsors</div><div class="kpi">${(G.spons || []).length}<small> / ${sponsorSlots(c)}</small></div><div class="small muted">${money(spon / 4)}/week</div></div>
      <div class="panel pb" data-act="tab" data-arg="biz:merch" style="cursor:pointer"><div class="lbl">Merch department</div><div class="kpi">${c.merch ?? 2}<small>/10</small></div><div class="small muted">${money(c.merchWk || 0)}/week retail</div></div></div>`;
  }
  return { t: 'Business', sub: `${c.name} · TV, sponsors and merchandise`, h: th + body };
};

// ---------- TV negotiation modal ----------
function tvNegModal(mid) {
  const m = G.inbox.find(x => x.id === mid); const c = P(); const lvl = m.tvrenew || m.offer;
  const n = UI.neg = UI.neg && UI.neg.mid === mid ? UI.neg : { mid, ask: 1.1, years: 2, clause: false };
  modal(`<h3>${m.tvrenew ? 'Renew' : 'Negotiate'}: ${LVL[lvl]}</h3><div class="pb" style="display:grid;gap:10px">
    <div class="small muted">Standard rights fee at today's popularity: <b>${money(FEE[lvl] * MARKET[c.home] / MARKET.NA * Math.pow(c.rp[c.home] / 60, 2) * (c.home === 'NA' ? 1 : 1.6))}</b> per weekly show. Your bargaining power is ${tvLeverage(c, lvl) >= 2 ? 'strong' : tvLeverage(c, lvl) >= 0.5 ? 'fair' : 'weak'}.</div>
    <div class="form"><span class="lbl">Fee you want</span><select id="neg_ask">${[1, 1.05, 1.1, 1.2, 1.3, 1.4, 1.5].map(x => `<option value="${x}" ${n.ask === x ? 'selected' : ''}>${Math.round(x * 100)}% of standard</option>`).join('')}</select>
    <span class="lbl">Length</span><select id="neg_years">${[1, 2, 3, 5].map(y => `<option value="${y}" ${n.years === y ? 'selected' : ''}>${y} year${y > 1 ? 's' : ''}${y > 1 ? ' (the network likes security)' : ''}</option>`).join('')}</select>
    <span class="lbl">Quality clause</span><label class="row small"><input type="checkbox" id="neg_clause" ${n.clause ? 'checked' : ''}> Guarantee an average rating of ${Math.max(45, Math.round(OFFER_RATING[lvl] - 3))}+ (fee is cut if you miss it)</label></div>
    <div id="negr">${n.msg ? `<div class="${n.ok ? 'okbox' : 'warnbox'}">${esc(n.msg)}</div>` : ''}</div>
    <div class="row"><button class="btn p" data-act="tvpropose" data-arg="${mid}">Propose</button><button class="btn" data-act="close">Close</button><span class="small muted">${3 - (m.tries || 0)} attempt${3 - (m.tries || 0) === 1 ? '' : 's'} left before they walk away</span></div></div>`);
}

// ---------- tours (schedule tab) ----------
function tourForm() {
  const c = P(); const f = UI.tf = UI.tf || { name: c.short + ' Road Trip', region: c.home, n: 6, gap: 1, cap: VENUES[Math.max(0, venueIdx(demand({ co: c.id, region: c.home, major: false }, []) * 0.8))][1], start: '', len: 120, finale: true };
  const days = []; for (let d = G.day + 3; d <= G.day + 90; d++) days.push(d);
  if (!days.includes(+f.start)) f.start = days.find(d => dow(d) === 4) || days[0];
  const dem = demand({ co: c.id, region: f.region, major: false }, []);
  const rent = rentFor(+f.cap), gate = Math.min(+f.cap, dem) * priceFor(+f.cap, f.region, false);
  const trav = f.region !== c.home ? (rentFor(+f.cap) * 0.6 + 12 * (0.15 + tierOf(c) * 3)) * 0.45 : 0;
  return `<div class="grid g12"><div class="panel"><h3>Book a tour</h3><div class="pb form">
    <span class="lbl">Tour name</span><input type="text" id="tf_name" value="${esc(f.name)}">
    <span class="lbl">Region</span><select data-ch="tf" data-k="region">${RK.map(r => `<option value="${r}" ${f.region === r ? 'selected' : ''}>${REGIONS[r]}${r === c.home ? ' (home)' : ''}</option>`).join('')}</select>
    <span class="lbl">Dates</span><select data-ch="tf" data-k="n">${[3, 4, 5, 6, 8, 10, 12, 15].map(n => `<option ${+f.n === n ? 'selected' : ''}>${n}</option>`).join('')}</select>
    <span class="lbl">Schedule</span><select data-ch="tf" data-k="gap">${[[1, 'Every night'], [2, 'Every other night'], [3, 'Twice a week'], [7, 'Weekly']].map(([g, l]) => `<option value="${g}" ${+f.gap === g ? 'selected' : ''}>${l}</option>`).join('')}</select>
    <span class="lbl">Starts</span><select data-ch="tf" data-k="start">${days.map(d => `<option value="${d}" ${+f.start === d ? 'selected' : ''}>${fmtDate(d)}</option>`).join('')}</select>
    <span class="lbl">Venue size</span><select data-ch="tf" data-k="cap">${VENUES.map(v => `<option value="${v[1]}" ${+f.cap === v[1] ? 'selected' : ''}>${v[0]} (${v[1].toLocaleString()})</option>`).join('')}</select>
    <span class="lbl">Finale</span><label class="row small"><input type="checkbox" data-ch="tf" data-k="finale" ${f.finale ? 'checked' : ''}> Make the last night a major event</label>
   </div><div class="pb row"><button class="btn p" data-act="booktour">Book tour</button><span class="small muted">Shows are named after real venues in the region where the data has them.</span></div></div>
   <div class="panel"><h3>Tour economics<span class="r">per night, before the card is set</span></h3><div class="pb" style="display:grid;gap:8px">
    <div class="row"><span>Expected crowd</span><span class="sp"></span><b>${Math.round(Math.min(+f.cap, dem)).toLocaleString()}</b><span class="muted small">&nbsp;(${Math.round(Math.min(1, dem / f.cap) * 100)}% full)</span></div>
    <div class="row"><span>Gate</span><span class="sp"></span><b>${money(gate)}</b></div>
    <div class="row"><span>Venue rent</span><span class="sp"></span><b>${money(rent)}</b></div>
    <div class="row"><span>Travel (tour rate)</span><span class="sp"></span><b>${money(trav)}</b></div>
    <div class="small muted">Touring cuts travel costs by more than half compared with one-off trips, and back-to-back nights build popularity in the region about 60% faster than isolated live events.</div></div></div></div>`;
}

// ---------- brands (roster tab) ----------
const DOWOPTS = d => [1, 2, 3, 4, 5, 6, 0].map(x => `<option value="${x}" ${+d === x ? 'selected' : ''}>${DOWS[x]}</option>`).join('');
const EVERYOPTS = e => [[1, 'Weekly'], [2, 'Every 2 weeks'], [4, 'Every 4 weeks']].map(([v, l]) => `<option value="${v}" ${+e === v ? 'selected' : ''}>${l}</option>`).join('');
const showWhen = s => `${(s.every || 1) === 1 ? 'Weekly' : 'Every ' + s.every + ' wks'}, ${DOWS[s.dow]} · ${LVLS[s.lvl || 0]}`;
function newShowForm(c, brands, prefix) {
  const f = UI[prefix] = UI[prefix] || { name: c.short + ' ' + (brands[1] || 'Show'), brand: 1, dow: 3, every: 1, cap: VENUES[Math.max(0, venueIdx(demand({ co: c.id, region: c.home, major: false }, []) * 0.7))][1] };
  return `<div class="form"><span class="lbl">Show name</span><input type="text" id="${prefix}_name" value="${esc(f.name)}">
    <span class="lbl">Brand</span><select data-ch="nsf" data-p="${prefix}" data-k="brand">${brands.map((n, i) => `<option value="${i + 1}" ${+f.brand === i + 1 ? 'selected' : ''}>${esc(n || 'Brand ' + (i + 1))}</option>`).join('')}</select>
    <span class="lbl">When</span><div class="row"><select data-ch="nsf" data-p="${prefix}" data-k="every">${EVERYOPTS(f.every)}</select><select data-ch="nsf" data-p="${prefix}" data-k="dow">${DOWOPTS(f.dow)}</select></div>
    <span class="lbl">Venue</span><select data-ch="nsf" data-p="${prefix}" data-k="cap">${VENUES.map(v => `<option value="${v[1]}" ${+f.cap === v[1] ? 'selected' : ''}>${v[0]} (${v[1].toLocaleString()})</option>`).join('')}</select></div>
   <div class="small muted">New shows start on ${LVL[Math.min(c.dist || 0, 2)].toLowerCase()} — only shows already on a TV network carry its fee. Each show adds production and venue costs and needs a card every time it runs.</div>`;
}
function brandsTab() {
  const c = P(); const ros = roster(G.player).filter(w => w.co === G.player && !w.nw).sort((a, b) => b.pop - a.pop);
  if (!isSplit(c)) {
    const b = UI.bs = UI.bs || { names: c.shows.filter(s => (s.every || 1) === 1).length >= 2 ? c.shows.filter(s => (s.every || 1) === 1).slice(0, 2).map(s => s.name.replace(new RegExp('^' + c.short + '\\s*', 'i'), '') || s.name) : [c.short + ' Red', c.short + ' Blue'], assign: c.shows.map((s, i) => i < 2 ? i + 1 : 0), add: [] };
    while (b.assign.length < c.shows.length) b.assign.push(0);
    const probs = splitProblems(b.names, b.assign, b.add);
    return `<div class="grid g2"><div class="panel"><h3>Create a brand split</h3><div class="pb" style="display:grid;gap:12px">
      <div class="small muted">Split your roster into separate brands. Each brand's shows use only its own wrestlers and champions; major events and shared shows bring everyone together. More wrestlers get TV time and storylines, but each show has fewer stars, and rivalries need wrestlers on the same brand.</div>
      <div class="form"><span class="lbl">Brands</span><select data-ch="bsn">${[2, 3].map(n => `<option ${b.names.length === n ? 'selected' : ''}>${n}</option>`).join('')}</select>
      ${b.names.map((n, i) => `<span class="lbl">Brand ${i + 1}</span><input type="text" class="bsname" data-i="${i}" value="${esc(n)}">`).join('')}</div>
      <div><div class="lbl" style="margin-bottom:6px">Your shows</div><table><tbody>${c.shows.map((s, i) => `<tr><td><b>${esc(s.name)}</b><div class="small muted">${showWhen(s)}</div></td><td class="n"><select data-ch="bsa" data-i="${i}"><option value="0">Shared (all brands)</option>${b.names.map((n, k) => `<option value="${k + 1}" ${+b.assign[i] === k + 1 ? 'selected' : ''}>${esc(n || 'Brand ' + (k + 1))}</option>`).join('')}</select></td></tr>`).join('') || '<tr><td class="muted">No regular shows yet.</td></tr>'}
       ${b.add.map((o, k) => `<tr><td><b>${esc(o.name)}</b> <span class="chip T">NEW</span><div class="small muted">${(+o.every === 1 ? 'Weekly' : 'Every ' + o.every + ' wks')}, ${DOWS[o.dow]} · ${esc(b.names[o.brand - 1] || '')}</div></td><td class="n"><button class="btn sm d" data-act="bsdel" data-arg="${k}">Remove</button></td></tr>`).join('')}</tbody></table></div>
      ${probs.map(p => `<div class="warnbox">${esc(p)}</div>`).join('')}
      <div class="row"><button class="btn p" data-act="mksplit" ${probs.length ? 'disabled' : ''}>Create the split</button><span class="small muted">You can rename brands, move shows and redraft at any time.</span></div></div></div>
     <div class="panel"><h3>Launch a new show for a brand</h3><div class="pb" style="display:grid;gap:10px">${newShowForm(c, b.names, 'nsa')}<div class="row"><button class="btn" data-act="bsadd">Add to the plan</button></div></div></div></div>`;
  }
  const ks = Object.keys(c.brands); const names = ks.map(k => c.brands[k].n);
  const cnt = k => ros.filter(w => +w.br === +k);
  return `<div class="grid g${Math.min(4, ks.length + 1)}" style="margin-bottom:14px">${ks.map(k => `<div class="panel pb"><div class="lbl">${esc(c.brands[k].n)}</div><div class="kpi">${cnt(k).length}<small> wrestlers</small></div><div class="small muted">Avg pop ${cnt(k).length ? avg(cnt(k).map(w => w.pop)).toFixed(0) : '—'} · ${c.shows.filter(s => +s.brand === +k).map(s => esc(s.name)).join(', ') || 'no show'}</div></div>`).join('')}
    <div class="panel pb"><div class="lbl">Shared</div><div class="kpi">${ros.filter(w => !w.br).length}<small> wrestlers</small></div><div class="row" style="margin-top:8px"><button class="btn sm" data-act="redraft">Balanced draft</button><button class="btn sm d" data-act="unify">End the split</button></div></div></div>
   <div class="grid g2" style="margin-bottom:14px"><div class="panel"><h3>Brands & shows</h3><div class="pb" style="display:grid;gap:10px">
     <div class="form">${ks.map(k => `<span class="lbl">Brand ${k}</span><div class="row"><input type="text" class="brname" data-k="${k}" value="${esc(c.brands[k].n)}" style="flex:1"></div>`).join('')}</div>
     <div class="row"><button class="btn sm" data-act="brrename">Save names</button>${ks.length < 3 ? '<button class="btn sm" data-act="braddbrand">Add a third brand</button>' : ''}</div>
     <table><tbody>${c.shows.map((s, i) => `<tr><td><b>${esc(s.name)}</b><div class="small muted">${showWhen(s)}</div></td><td class="n"><select data-ch="showbrand" data-i="${i}"><option value="0">Shared (all brands)</option>${ks.map(k => `<option value="${k}" ${+s.brand === +k ? 'selected' : ''}>${esc(c.brands[k].n)}</option>`).join('')}</select>${s.own ? ` <button class="btn sm d" data-act="dropshow" data-arg="${i}">Cancel show</button>` : ''}</td></tr>`).join('')}</tbody></table>
     ${ks.filter(k => !c.shows.some(s => +s.brand === +k)).map(k => `<div class="warnbox">${esc(c.brands[k].n)} has no show of its own.</div>`).join('')}</div></div>
    <div class="panel"><h3>Launch a new show</h3><div class="pb" style="display:grid;gap:10px">${newShowForm(c, names, 'nsb')}<div class="row"><button class="btn p" data-act="brnewshow">Launch show</button></div></div></div></div>
   <div class="panel"><h3>Brand assignments</h3><div class="tw"><table><thead><tr><th>Name</th><th class="n">Pop</th><th>Push</th><th>Brand</th><th>Titles</th></tr></thead><tbody>${ros.map(w => `<tr><td>${face(w)}<span class="nm" data-go="profile:${w.id}">${esc(w.name)}</span>${statusChips(w)}</td><td class="n">${w.pop.toFixed(0)}</td><td class="small">${PUSH[pushOf(w, w.co)].label}</td><td>${brandSel(w)}</td><td class="small">${heldBy(w.id).map(t => esc(t.name)).join(', ')}</td></tr>`).join('')}</tbody></table></div>
   <div class="pb small muted">Champions take their titles with them: a title belongs to its champion's brand. “Both brands” wrestlers can appear anywhere.</div></div>`;
}

// ---------- actions ----------
Object.assign(A, {
  hireagent(id) { const s = G.staff[id]; const c = P(); const ask = agentAsk(s, G.player); hireStaff(s, G.player, ask); c.agentB = agentBonus(G.player); save(true); toast(`${s.name} joins as a road agent (${money(ask)}/yr)`); render(); },
  renewagent(id) { const s = G.staff[id]; s.sal = agentAsk(s, G.player); s.wk = 104; toast(`${s.name} renewed for two years at ${money(s.sal)}/yr`); render(); },
  fireagent(id) { const s = G.staff[id]; const cost = Math.round(s.sal * s.wk / 52 * 0.25); P().money -= cost; s.co = 'FA'; s.sal = 0; P().agentB = agentBonus(G.player); toast(`${s.name} released (${money(cost)} buyout)`); render(); },
  opendojo() { const c = P(); const cost = dojoCost(c); if (c.money < cost) return toast(`You need ${money(cost)}`); c.money -= cost; c.dojo = { name: ($('#dojoname').value.trim() || c.short + ' Academy').slice(0, 40), q: 30, fac: 20, logo: '', g: 'X', hist: [], last: dateOf(G.day).getUTCFullYear() }; news(`${c.short} has opened the ${c.dojo.name}.`, c.id); save(true); toast('Your training school is open — the first class graduates next year'); render(); },
  dojoup() { const c = P(), d = c.dojo; const cost = Math.round((8 + d.fac) * (1 + 60 * tierOf(c))); if (c.money < cost) return toast(`You need ${money(cost)}`); c.money -= cost; d.fac = Math.min(100, d.fac + 15); d.q = Math.min(100, d.q + 4); toast('Facilities upgraded'); render(); },
  merchup() { const c = P(); const cost = merchUpCost(c); if (c.money < cost) return toast(`You need ${money(cost)}`); c.money -= cost; c.merch = (c.merch ?? 2) + 1; toast('Merchandise department expanded'); render(); },
  dropspon(name) { G.spons = (G.spons || []).filter(s => s.name !== name); toast(`${name} sponsorship ended`); render(); },
  acceptspon(mid) { const m = G.inbox.find(x => x.id === mid); const o = m.spon; if ((G.spons || []).length >= sponsorSlots(P())) return toast('All sponsor slots are full — end a deal first'); G.spons.push(Object.assign({}, o, { until: G.day + o.len * 7, strikes: 0 })); m.done = 'Accepted'; news(`${P().short} announces a sponsorship deal with ${o.name}.`, G.player); save(true); render(); },
  declinespon(mid) { const m = G.inbox.find(x => x.id === mid); m.done = 'Declined'; render(); },
  startpitch(mid) { const m = G.inbox.find(x => x.id === mid); const [a, b] = m.pitch; if (!G.w[a] || !G.w[b] || !inRoster(G.w[a], G.player) || !inRoster(G.w[b], G.player)) return toast('That pitch is out of date'); const f = addFeud(G.player, a, b, 25); const ev = m.payoff && findEvent(m.payoff); if (f && ev && !G.results[ev.id]) planPayoff(f, ev); m.done = 'Storyline started'; toast('Storyline started'); render(); },
  tvneg(mid) { tvNegModal(mid); },
  tvpropose(mid) {
    const m = G.inbox.find(x => x.id === mid); const c = P(); const lvl = m.tvrenew || m.offer;
    const n = UI.neg; n.ask = +$('#neg_ask').value; n.years = +$('#neg_years').value; n.clause = $('#neg_clause').checked;
    m.noise = m.noise ?? +rnd(-0.4, 0.4).toFixed(2);
    const r = negotiateTV(c, lvl, n.ask, n.years, n.clause, m.noise);
    if (r.ok) {
      signDeal(c, lvl, n.ask, n.years, n.clause); UI.neg = null; closeModal();
      if (m.tvrenew) { m.done = 'Renewed'; toast(`Deal signed: ${Math.round(n.ask * 100)}% for ${n.years} year${n.years > 1 ? 's' : ''}`); save(true); render(); }
      else A.acceptoffer(mid);
      return;
    }
    m.tries = (m.tries || 0) + 1;
    if (m.tries >= 3) { m.done = 'The network walked away'; if (!m.tvrenew) G.offers[m.offer] = false; UI.neg = null; closeModal(); toast('The network walked away — they may come back later'); render(); return; }
    n.ok = false; n.msg = r.max > 1 ? `They won't go that high. Their best: about ${Math.round(r.max * 100)}% of standard on these terms.` : `They'll only pay the standard rate on these terms. A longer deal or a quality clause might move them.`;
    tvNegModal(mid);
  },
  booktour() {
    const f = UI.tf, c = P(); f.name = ($('#tf_name').value.trim() || c.short + ' Tour').slice(0, 40);
    const made = bookTour(c, { name: f.name, region: f.region, n: +f.n, gap: +f.gap, cap: +f.cap, start: +f.start, len: 120, finale: f.finale });
    UI.tf = null; UI.tab.sched = 'mine'; save(true); toast(`${made} tour date${made === 1 ? '' : 's'} booked`); render();
  },
  mksplit() { const c = P(); const b = UI.bs; keepBs(); if (splitProblems(b.names, b.assign, b.add).length) return render(); createSplit(c, b.names, b.assign, b.add); UI.bs = null; save(true); toast('Brand split created — check the draft'); render(); },
  bsadd() { const c = P(); keepBs(); const f = UI.nsa; f.name = ($('#nsa_name').value.trim() || c.short + ' Show'); UI.bs.add.push(Object.assign({}, f)); UI.nsa = null; render(); },
  bsdel(k) { keepBs(); UI.bs.add.splice(+k, 1); render(); },
  brrename() { const c = P(); document.querySelectorAll('.brname').forEach(e => { if (e.value.trim()) c.brands[e.dataset.k].n = e.value.trim().slice(0, 30); }); toast('Brand names saved'); render(); },
  braddbrand() { const c = P(); const k = Math.max(...Object.keys(c.brands).map(Number)) + 1; c.brands[k] = { n: 'Brand ' + k }; toast('Third brand added — give it a show and draft wrestlers to it'); render(); },
  brnewshow() { const c = P(); const f = UI.nsb; f.name = ($('#nsb_name').value.trim() || c.short + ' Show'); addBrandShow(c, f); UI.nsb = null; news(`${c.short} launches a new show: ${f.name}.`, c.id); save(true); toast(`${f.name} added to your schedule`); render(); },
  dropshow(i) { const c = P(); const s = c.shows[+i]; if (!s || !s.own) return; c.shows.splice(+i, 1); toast(`${s.name} cancelled`); render(); },
  gobrands() { UI.tab.roster = 'brands'; go('roster'); },
  redraft() { draftBrands(P()); toast('Rosters redrafted'); render(); },
  unify() { endSplit(P()); toast('Brand split ended'); render(); }
});
function keepBs() { if (!UI.bs) return; document.querySelectorAll('.bsname').forEach(e => UI.bs.names[+e.dataset.i] = e.value.trim()); }
Object.assign(CH, {
  bsn(el) { keepBs(); const n = +el.value; const b = UI.bs; while (b.names.length < n) b.names.push(P().short + ' ' + ['Red', 'Blue', 'Gold'][b.names.length]); b.names.length = n; b.assign = b.assign.map(x => x > n ? 0 : x); b.add = b.add.filter(o => o.brand <= n); render(); },
  bsa(el) { keepBs(); UI.bs.assign[+el.dataset.i] = +el.value; render(); },
  nsf(el) { keepBs(); const p = el.dataset.p; const nm = $('#' + p + '_name'); if (nm) UI[p].name = nm.value; UI[p][el.dataset.k] = +el.value; render(); },
  showbrand(el) { const c = P(); const s = c.shows[+el.dataset.i]; if (+el.value) s.brand = +el.value; else delete s.brand; toast(isSplit(c) ? 'Show updated' : 'With fewer than two branded shows the split is paused'); render(); },
  stafflvl(el) { P()[el.dataset.k] = +el.value; render(); },
  brand(el) { const w = G.w[el.dataset.id]; w.br = +el.value || undefined; for (const t of titlesOf(G.player)) t.brand = brandOfTitle(t); render(); },
  tf(el) { const k = el.dataset.k; UI.tf.name = $('#tf_name') ? $('#tf_name').value : UI.tf.name; UI.tf[k] = el.type === 'checkbox' ? el.checked : k === 'region' ? el.value : +el.value; render(); }
});
// (the UI block continues in ui-legacy.js, which closes it)
