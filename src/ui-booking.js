// ===== UI for booking depth: pushes, gimmicks, managers, stipulations, storylines, tournaments =====
// Continues the UI block opened in ui.js (shares its scope); concatenate straight after ui.js, then ui-backstage.js.

const ANGLE_HINT = {
  attack: 'A beat-down builds heat fast. Keep it short and give the victim a reason to want revenge.',
  betrayal: 'One partner or stablemate turns on the other: the traitor switches alignment and the team or stable breaks up. It lands far harder when they really are allies.',
  challenge: 'Lays down the challenge and makes the match official for your next major event, which becomes the storyline’s blow-off.',
  contract: 'A contract signing adds heat and books the match for your next major event.'
};
const MULTI_MIN = { multi: 3, br: 6, rumble: 10 };
const MULTI_FILL = { multi: 6, br: 12, rumble: 20 };

const statusChips = w => {
  let h = '';
  const ct = Object.values(G.titles).find(t => t.contender === w.id);
  if (ct) h += ` <span class="chip K" title="#1 contender: ${esc(ct.name)}">#1</span>`;
  if (w.case && G.titles[w.case]) h += ` <span class="chip K" title="Holds a briefcase for the ${esc(G.titles[w.case].name)}">💼</span>`;
  if (w.nw) h += ` <span class="chip role" title="Manager / valet — doesn't wrestle">MGR</span>`;
  if (w.mor < 25 && w.co === G.player) h += ` <span class="chip H" title="Very unhappy">☹</span>`;
  return h + brandChip(w);
};
const caseHolders = () => roster(G.player).filter(w => w.case && G.titles[w.case] && G.titles[w.case].holder.length && !w.inj);

function gimOptions(w) {
  const cur = w.gim ? w.gim.name : '';
  const list = Object.keys(GIMMICKS).map(k => [k, gimFit(w, k)]).sort((a, b) => b[1] - a[1]);
  return `${cur && !GIMMICKS[cur] ? `<option value="${esc(cur)}" selected>${esc(cur)} (current)</option>` : ''}${cur ? '' : '<option value="">— none —</option>'}${list.map(([k, f]) => `<option value="${esc(k)}" ${cur === k ? 'selected' : ''}>${esc(k)} · fit ${f}</option>`).join('')}`;
}
const pushSel = (w, attrs = '') => `<select data-ch="push" data-id="${w.id}" ${attrs}>${PUSHK.map(k => `<option value="${k}" ${pushOf(w, w.co) === k ? 'selected' : ''}>${PUSH[k].label}</option>`).join('')}</select>`;
const mgrSel = w => `<select data-ch="mgr" data-id="${w.id}"><option value="">No manager</option>${roster(G.player).filter(x => x.id !== w.id && (x.nw || x.a.mic >= 12)).sort((a, b) => (b.nw ? 1 : 0) - (a.nw ? 1 : 0) || entV(b) - entV(a)).map(x => `<option value="${x.id}" ${w.mgr === x.id ? 'selected' : ''}>${esc(x.name)}${x.nw ? ' (manager)' : ''} · ent ${entV(x).toFixed(0)}</option>`).join('')}</select>`;

function pushTable(ros) {
  const rk = pushRanks(G.player);
  const list = gfilt(ros.filter(w => !w.nw)).sort((a, b) => PUSHK.indexOf(pushOf(a, a.co)) - PUSHK.indexOf(pushOf(b, b.co)) || b.pop - a.pop);
  const own = w => w.co === G.player;
  const rows = list.map(w => {
    const p = pushOf(w, w.co), d = rk[w.id];
    const diff = d ? PUSHK.indexOf(p) - PUSHK.indexOf(d) : 0;
    return `<tr><td>${face(w)}<span class="nm" data-go="profile:${w.id}">${esc(w.name)}</span>${statusChips(w)}</td><td class="n">${w.pop.toFixed(0)}</td>
     <td>${own(w) ? pushSel(w) : `<span class="muted small">${PUSH[p].label} (elsewhere)</span>`}</td>
     <td class="small">${d ? PUSH[d].label : '—'}${diff > 0 ? ' <span class="dn" title="Pushed below what they think they deserve">▼ unhappy</span>' : diff < 0 ? ' <span class="up" title="Pushed above their standing">▲</span>' : ''}</td>
     <td>${own(w) ? `<select data-ch="gim" data-id="${w.id}">${gimOptions(w)}</select>` : esc(w.gim ? w.gim.name : '—')}</td>
     <td style="min-width:110px"><div class="row" style="flex-wrap:nowrap"><span style="width:24px;text-align:right">${gimR(w)}</span><div class="sp">${bar(gimR(w))}</div></div></td>
     <td>${own(w) ? mgrSel(w) : mgrOf(w) ? esc(mgrOf(w).name) : '—'}</td></tr>`;
  }).join('');
  return `<div class="panel"><h3>Card positions & characters<span class="r row" style="gap:6px">${genderFilter()}<button class="btn sm" data-act="autopush">Set pushes by popularity</button></span></h3>
   <div class="pb small muted">Main-eventers gain the most from wins and lose the most from defeats; enhancement talent barely moves. Wrestlers pushed below the spot their popularity earns lose morale each week. A gimmick’s rating drifts towards how well it suits the wrestler (fit) — a brand-new gimmick starts low and takes months to get over.</div>
   <div class="tw"><table><thead><tr><th>Name</th><th class="n">Pop</th><th>Push</th><th>Expects</th><th>Gimmick</th><th>Gimmick rating</th><th>Manager</th></tr></thead><tbody>${rows || '<tr><td colspan="7" class="muted">Nobody here.</td></tr>'}</tbody></table></div></div>`;
}

function charPanel(w, own) {
  const mine = own && w.co === G.player;
  const m = mgrOf(w); const clients = Object.values(G.w).filter(x => x.mgr === w.id && inRoster(x, w.co));
  const ct = Object.values(G.titles).find(t => t.contender === w.id);
  const g = w.gim;
  return `<div class="grid g3" style="margin-top:14px">
   <div class="panel"><h3>Character</h3><div class="pb" style="display:grid;gap:10px">
    <div class="row"><span class="lbl">Push</span><span class="sp"></span>${mine && !w.nw ? pushSel(w) : `<b>${w.co === 'FA' ? '—' : PUSH[pushOf(w, w.co)].label}</b>`}</div>
    <div><div class="row"><span class="lbl">Gimmick</span><span class="sp"></span>${mine ? `<select data-ch="gim" data-id="${w.id}">${gimOptions(w)}</select>` : `<b>${esc(g ? g.name : '—')}</b>`}</div>
     ${g ? `<div class="row small" style="margin-top:6px"><span class="muted">Rating</span><span class="sp"></span><b>${gimR(w)}</b></div>${bar(gimR(w))}<div class="small muted" style="margin-top:4px">Suits ${esc(w.name.split(' ')[0])}: ${g.fit ?? '—'}/100${gimBase(g.name) && gimBase(g.name) !== g.name ? ` · plays as ${esc(gimBase(g.name))}` : ''}</div>` : ''}</div>
    <div class="row"><span class="lbl">Manager</span><span class="sp"></span>${mine && !w.nw ? mgrSel(w) : m ? wl(m.id) : '—'}</div>
    ${clients.length ? `<div><span class="lbl">Manages</span><div>${clients.map(x => wl(x.id)).join(', ')}</div></div>` : ''}
   </div></div>
   <div class="panel"><h3>Opportunities</h3><div class="pb" style="display:grid;gap:8px">
    ${ct ? `<div>#1 contender for the <span class="nm" data-go="title:${ct.id}">${esc(ct.name)}</span></div>` : ''}
    ${w.case && G.titles[w.case] ? `<div>💼 Holds a briefcase for the <span class="nm" data-go="title:${w.case}">${esc(G.titles[w.case].name)}</span> — expires ${fmtDate((w.caseDay || G.day) + 365, false)}.${mine ? ' Choose “Briefcase Cash-in” as the match format to use it.' : ''}</div>` : ''}
    ${!ct && !w.case ? '<div class="muted">No title opportunity at the moment.</div>' : ''}
   </div></div>
   <div class="panel"><h3>Honours</h3><div class="pb">${[...(w.awards || []), ...(w.hon || [])].length ? [...(w.awards || []), ...(w.hon || [])].slice().reverse().map(h => `<div>🏆 ${esc(h)}</div>`).join('') : '<span class="muted">No tournament wins yet this save.</span>'}</div></div>
  </div>`;
}

function stipHint(s) {
  const st = STIPS[s.stip || 'none']; if (!st || s.stip === 'none' || !s.stip) return '';
  const at = { brawl: 'Brawling', tough: 'Toughness', aerial: 'Aerial', power: 'Power', psych: 'Psychology', tech: 'Technical', stamina: 'Stamina' }[st[3]];
  return `<div class="small muted">${st[0]}: ${st[4] ? 'no disqualifications or count-outs · ' : ''}+${st[1]} on a major event (half on TV)${at ? ` · favours ${at}` : ''}${st[2] > 1.2 ? ` · injury risk ×${st[2]}` : ''}. Repeating a stipulation on the same show is marked down.</div>`;
}

function tourNote(s) {
  const inst = G.tours[s.tour.tid]; const m = inst && inst.matches.find(x => x.id === s.tour.mid);
  return `<div class="okbox">🏆 ${inst ? `${esc(inst.name)} ${inst.year} — ${esc(m ? m.round : '')}` : 'Tournament match'}. The entrants are set by the tournament.</div><div class="row">`;
}

function multiEditor(s) {
  const ids = s.sides.flat().filter(Boolean);
  const on = new Set(ids);
  const list = ids.map((id, k) => `<div class="row small" style="flex-wrap:nowrap;gap:6px"><span class="muted" style="width:22px">${k + 1}</span><span class="sp">${wl(id)}</span>${s.tour ? '' : `<button class="navbtn" style="width:24px;height:24px" data-act="delent" data-arg="${k}" title="Remove">✕</button>`}</div>`).join('');
  const opts = rosterOpts('', true).replace(/<option value="([^"]+)"/g, (m0, id) => on.has(id) ? `<option value="${id}" disabled` : m0);
  return `<div class="side"><b class="small">${ids.length} entrant${ids.length === 1 ? '' : 's'}${MULTI_MIN[s.mt] && ids.length < MULTI_MIN[s.mt] ? ` · needs at least ${MULTI_MIN[s.mt]}` : ''}</b>
   <div style="display:grid;gap:3px;max-height:260px;overflow:auto">${list || '<span class="muted small">Nobody yet.</span>'}</div>
   ${s.tour ? '' : `<div class="row" style="gap:6px"><select data-ch="addent" style="flex:1">${opts}</select><button class="btn sm" data-act="fillmulti">Fill to ${MULTI_FILL[s.mt]}</button></div>`}
   ${s.mt === 'rumble' ? '<div class="small muted">Rumbles want 15+ entrants and 35+ minutes, and play best on a major event.</div>' : ''}</div>`;
}

function tourDuePanel(ev, segs) {
  if (ev.co !== G.player) return '';
  const on = new Set(segs.filter(s => s.tour).map(s => s.tour.tid + ':' + s.tour.mid));
  const due = tourDue(ev).filter(({ inst, m }) => !on.has(inst.id + ':' + m.id));
  if (!due.length) return '';
  return `<div class="panel" style="margin-top:14px"><h3>Tournament matches available<span class="r"><a class="nm" data-go="tours">Tournaments</a></span></h3>${due.slice(0, 12).map(({ inst, m }) => `<div class="ev" style="grid-template-columns:minmax(0,1fr) auto"><div><b>${esc(inst.name)}</b> <span class="small muted">${esc(m.round)}${m.final ? ' · FINAL' : ''}</span><div class="small">${m.sides.length > 4 ? m.sides.length + ' entrants' : m.sides.map(sd => esc(names(sd))).join(' vs ')}</div></div><button class="btn sm ${m.final ? 'p' : ''}" data-act="addtour" data-arg="${inst.id}:${m.id}">Add</button></div>`).join('')}
   ${due.length > 12 ? `<div class="pb small muted">+${due.length - 12} more</div>` : ''}<div class="pb small muted">Matches you don't book before the final are decided off-air.</div></div>`;
}

function extraWarnings(ev, segs) {
  const out = [];
  segs.forEach((s, i) => {
    if (s.type !== 'match') return;
    const n = s.sides.flat().filter(Boolean).length;
    if (MULTI_MIN[s.mt] && n < MULTI_MIN[s.mt]) out.push(`Segment ${i + 1}: a ${MT[s.mt][0]} needs at least ${MULTI_MIN[s.mt]} entrants.`);
    if (s.mt === 'cashin') { const h = G.w[s.sides[0][0]]; if (!h || !h.case) out.push(`Segment ${i + 1}: side 1 has no briefcase to cash in.`); else if (s.title !== h.case) out.push(`Segment ${i + 1}: ${h.name}'s briefcase is for the ${G.titles[h.case].name}.`); }
  });
  if (ev.co === G.player && ev.brand && isSplit(P())) { const bad = [...new Set(segs.flatMap(segIds))].filter(i => G.w[i] && G.w[i].co === G.player && G.w[i].br && G.w[i].br !== ev.brand); if (bad.length) out.push(`${bad.map(wn).join(', ')} ${bad.length === 1 ? 'is' : 'are'} on the ${brandName(P(), G.w[bad[0]].br)} brand, not ${brandName(P(), ev.brand)}.`); }
  if (ev.co === G.player) {
    for (const f of G.feuds.filter(f => f.co === G.player && f.status !== 'paid' && isPayoffEvent(f, ev))) {
      if (!segs.some(s => storyMatch(s, ev) === f)) out.push(`Fans were promised ${wn(f.a)} vs ${wn(f.b)} tonight — leave it off and the storyline collapses.`);
    }
    for (const { inst, m } of tourDue(ev).filter(x => x.m.final)) {
      if (!segs.some(s => s.tour && s.tour.tid === inst.id && s.tour.mid === m.id)) out.push(`The ${inst.name} final is scheduled for tonight — if it isn't on the card it will be decided off-air.`);
    }
  }
  return out;
}

// ---------- storylines ----------
S.feuds = () => {
  const mine = G.feuds.filter(f => f.co === G.player).sort((a, b) => (a.status === 'paid') - (b.status === 'paid') || b.heat - a.heat);
  const other = G.feuds.filter(f => f.co !== G.player && f.status !== 'paid').sort((a, b) => b.heat - a.heat).slice(0, 24);
  const evs = upcoming(G.player, G.day, 120).filter(e => !G.results[e.id]);
  const status = f => f.status === 'paid' ? '<span class="up">Paid off</span>' : f.payoff ? `Blow-off: <b>${esc(f.payName || '')}</b> <span class="small muted">in ${Math.max(0, f.payDay - G.day)} days</span>` : '<span class="muted">Building</span>';
  const open = G.feuds.find(f => f.id === UI.fopen);
  const row = f => `<tr><td>${wl(f.a)} <span class="muted">vs</span> ${wl(f.b)}</td><td style="width:16%">${bar(f.heat, '#e5534b')}</td><td class="n">${f.heat.toFixed(0)}</td><td style="white-space:normal">${status(f)}</td>
    <td>${f.status === 'paid' ? '' : `<select data-ch="fpay" data-id="${f.id}"><option value="">No blow-off yet</option>${evs.map(e => `<option value="${esc(e.id)}" ${f.payoff === e.id ? 'selected' : ''}>${e.kind === 'PPV' ? '★ ' : ''}${esc(e.name)} · ${fmtDate(e.day, false)}</option>`).join('')}</select>`}</td>
    <td>${f.status === 'paid' ? esc(STIPS[f.stip || 'none'][0]) : `<select data-ch="fstip" data-id="${f.id}">${Object.entries(STIPS).map(([k, v]) => `<option value="${k}" ${(f.stip || 'none') === k ? 'selected' : ''}>${v[0]}</option>`).join('')}</select>`}</td>
    <td class="n"><a class="nm" data-act="fopen" data-arg="${f.id}">${(f.beats || []).length} beats</a>${f.spoil ? ` <span class="dn" title="They already wrestled before the blow-off">−${f.spoil} spoiled</span>` : ''}</td><td class="n">${Math.floor((G.day - f.start) / 7)} wks</td>
    <td class="n"><button class="btn sm d" data-act="endfeud" data-arg="${f.id}">End</button></td></tr>`;
  const detail = open ? `<div class="panel" style="margin-top:14px"><h3>${esc(wn(open.a))} vs ${esc(wn(open.b))}<span class="r"><a class="nm" data-act="fopen" data-arg="">Close</a></span></h3>${(open.beats || []).slice().reverse().map(b => `<div class="ev" style="grid-template-columns:100px minmax(0,1fr) 50px"><span class="muted">${fmtDate(b.d, false)}</span><span style="white-space:normal">${esc(b.t)}</span>${gChip(b.r)}</div>`).join('') || '<div class="pb muted">Nothing has happened yet. Put them in promos, angles or tag matches on opposite sides to build heat.</div>'}</div>` : '';
  return { t: 'Storylines', sub: 'Build heat on TV, then pay it off at a major event', h: `
   <div class="panel pb row" style="margin-bottom:14px"><b>New storyline</b><select id="fa">${rosterOpts('', false)}</select><span class="muted">vs</span><select id="fb">${rosterOpts('', false)}</select>
    <select id="fpay"><option value="">Blow-off later</option>${evs.filter(e => e.kind === 'PPV').map(e => `<option value="${esc(e.id)}">${esc(e.name)} · ${fmtDate(e.day, false)}</option>`).join('')}</select><button class="btn p" data-act="newfeud">Start</button></div>
   <div class="panel"><h3>Your storylines</h3><div class="tw"><table><thead><tr><th>Rivalry</th><th>Heat</th><th></th><th>Status</th><th>Blow-off event</th><th>Stipulation</th><th class="n">Beats</th><th class="n">Age</th><th></th></tr></thead><tbody>${mine.map(row).join('') || '<tr><td colspan="9" class="muted">No active storylines. Fans want reasons to care.</td></tr>'}</tbody></table></div>
    <div class="pb small muted">Every promo, angle or match between the two is a beat. The blow-off match gets a bonus for heat, for three or more beats and for using the promised stipulation. Each time they wrestle before the blow-off, the payoff is worth less. If the blow-off event passes without the match, fans feel cheated.</div></div>
   ${detail}
   <div class="panel" style="margin-top:14px"><h3>Around the industry</h3><div class="tw"><table><thead><tr><th>Rivalry</th><th>Co.</th><th>Heat</th><th class="n"></th><th>Heading to</th></tr></thead><tbody>${other.map(f => `<tr><td>${wl(f.a)} <span class="muted">vs</span> ${wl(f.b)}</td><td>${badge(f.co)}</td><td style="width:20%">${bar(f.heat, '#e5534b')}</td><td class="n">${f.heat.toFixed(0)}</td><td class="small">${f.payName ? esc(f.payName) + (f.stip && f.stip !== 'none' ? ' · ' + STIPS[f.stip][0] : '') : '—'}</td></tr>`).join('')}</tbody></table></div></div>` };
};

// ---------- tournaments ----------
function tourView(inst) {
  const nm = sd => sd.map(i => G.w[i] ? `<span class="nm" data-go="profile:${i}">${esc(G.w[i].name)}</span>` : '?').join(' & ');
  let body = '';
  if (inst.kind === 'bracket') {
    const rounds = [...new Set(inst.matches.map(m => m.round))];
    body = `<div class="bracket">${rounds.map(r => `<div><div class="lbl" style="margin-bottom:6px">${esc(r)}</div>${inst.matches.filter(m => m.round === r).map(m => `<div class="bm">${m.sides.map((sd, k) => `<div class="${m.done ? (m.winner === k ? 'w' : 'l') : ''}">${nm(sd)}</div>`).join('')}${m.done && m.r ? `<span class="small muted">${m.r}</span>` : ''}</div>`).join('')}</div>`).join('')}</div>`;
  } else if (inst.kind === 'league') {
    body = `<div class="grid g2">${inst.blocks.map((b, bi) => `<div><div class="lbl" style="margin:0 0 6px">Block ${'AB'[bi]}</div><table><thead><tr><th>#</th><th>Entrant</th><th class="n">W</th><th class="n">L</th><th class="n">D</th><th class="n">Pts</th></tr></thead><tbody>${standings(inst, bi).map((t, k) => `<tr ${k === 0 ? 'style="background:#1f2a22"' : ''}><td class="muted">${k + 1}</td><td>${nm(t.key.split('+'))}</td><td class="n">${t.w}</td><td class="n">${t.l}</td><td class="n">${t.d}</td><td class="n"><b>${t.p}</b></td></tr>`).join('')}</tbody></table></div>`).join('')}</div>`;
    const fin = inst.matches.find(m => m.final);
    const left = inst.matches.filter(m => !m.done && !m.final).length;
    body += `<div class="small muted" style="margin-top:8px">${left} block match${left === 1 ? '' : 'es'} left. ${fin ? `Final: ${fin.sides.map(nm).join(' vs ')}${fin.done ? ' — won by ' + nm(fin.sides[fin.winner]) : ''}` : 'Block winners meet in the final.'}</div>`;
  } else {
    const m = inst.matches[0];
    body = `<div class="small" style="columns:3 180px">${m.sides.map((sd, k) => `<div class="${m.done ? (m.winner === k ? 'up' : 'muted') : ''}">${k + 1}. ${nm(sd)}</div>`).join('')}</div>`;
  }
  return `<div class="panel" style="margin-bottom:14px"><h3>${badge(inst.co)} ${esc(inst.name)} ${inst.year}<span class="r">${TKIND[inst.kind]}${inst.tag ? ' · tag' : ''} · ${inst.status === 'done' ? 'won by <b>' + esc(names(inst.winner)) + '</b>' : `final at ${esc(inst.finalName)}, ${fmtDate(inst.finalDay, false)}`}</span></h3><div class="pb">${body}</div></div>`;
}

S.tours = () => {
  const [tab, th] = tabs('tours', [['mine', 'Your tournaments'], ['world', 'Around the world'], ['new', 'Create a tournament']]);
  let body;
  if (tab === 'world') {
    const run = Object.values(G.tours).filter(t => t.co !== G.player && t.status === 'running').sort((a, b) => power(G.cos[b.co]) - power(G.cos[a.co]));
    const defs = Object.values(G.tdefs).filter(d => d.co !== G.player && G.cos[d.co]).sort((a, b) => power(G.cos[b.co]) - power(G.cos[a.co]) || a.month - b.month);
    body = `${run.slice(0, 6).map(tourView).join('')}<div class="panel"><h3>Annual tournaments</h3><div class="tw"><table><thead><tr><th>Co.</th><th>Tournament</th><th>Format</th><th>Month</th><th>Recent winners</th></tr></thead><tbody>${defs.map(d => `<tr><td>${badge(d.co)}</td><td><b>${esc(d.name)}</b>${d.flag ? ` <span class="chip role">${esc(d.flag)}</span>` : ''}</td><td class="small">${TKIND[d.kind]}${d.tag ? ' · tag' : ''}${d.div === 'F' ? " · women's" : ''}</td><td class="small">${MONS[(d.month || 1) - 1]}</td><td class="small" style="white-space:normal">${d.hist.slice(-3).reverse().map(h => `${h.y}: ${esc(h.w)}`).join(' · ') || '—'}</td></tr>`).join('')}</tbody></table></div></div>`;
  } else if (tab === 'new') {
    const f = UI.nt = UI.nt || { name: P().short + ' Cup', kind: 'bracket', div: 'M', tag: false, size: 8, fin: '', repeat: true };
    const evs = upcoming(G.player, G.day + 7, 120).filter(e => !G.results[e.id]);
    const sizes = { bracket: [4, 8, 16], league: [8, 10, 12, 16], rumble: [10, 15, 20, 30], ladder: [4, 6, 8], gauntlet: [6, 8, 10] }[f.kind];
    if (!sizes.includes(+f.size)) f.size = sizes[1] || sizes[0];
    body = `<div class="panel" style="max-width:760px"><h3>Create a tournament</h3><div class="pb form">
      <span class="lbl">Name</span><input type="text" id="nt_name" value="${esc(f.name)}">
      <span class="lbl">Format</span><select data-ch="nt" data-k="kind">${Object.entries(TKIND).map(([k, v]) => `<option value="${k}" ${f.kind === k ? 'selected' : ''}>${v}</option>`).join('')}</select>
      <span class="lbl">Division</span><select data-ch="nt" data-k="div"><option value="M">Men</option><option value="F" ${f.div === 'F' ? 'selected' : ''}>Women</option></select>
      <span class="lbl">Entrants</span><div class="row"><select data-ch="nt" data-k="size">${sizes.map(n => `<option ${+f.size === n ? 'selected' : ''}>${n}</option>`).join('')}</select>${['bracket', 'league'].includes(f.kind) ? `<label class="row small"><input type="checkbox" data-ch="nt" data-k="tag" ${f.tag ? 'checked' : ''}> Tag teams</label>` : ''}</div>
      <span class="lbl">Final at</span><select data-ch="nt" data-k="fin">${evs.map(e => `<option value="${esc(e.id)}" ${f.fin === e.id ? 'selected' : ''}>${e.kind === 'PPV' ? '★ ' : ''}${esc(e.name)} · ${fmtDate(e.day, false)}</option>`).join('')}</select>
      <span class="lbl">Every year</span><label class="row small"><input type="checkbox" data-ch="nt" data-k="repeat" ${f.repeat ? 'checked' : ''}> Run it again each year at the same show</label>
     </div><div class="pb row"><button class="btn p" data-act="mktour" ${evs.length ? '' : 'disabled'}>Start tournament</button><span class="small muted">The best available wrestlers are seeded by popularity and push. Knockout and league matches appear in the Show Planner until the final.</span></div></div>`;
  } else {
    const run = Object.values(G.tours).filter(t => t.co === G.player).sort((a, b) => (a.status === 'done') - (b.status === 'done') || a.finalDay - b.finalDay);
    const defs = Object.values(G.tdefs).filter(d => d.co === G.player);
    body = `${run.map(tourView).join('') || '<div class="panel pb muted" style="margin-bottom:14px">No tournament is running right now.</div>'}
     <div class="panel"><h3>Your annual tournaments<span class="r"><button class="btn sm p" data-act="tab" data-arg="tours:new">Create</button></span></h3><table><thead><tr><th>Tournament</th><th>Format</th><th>Final</th><th>Past winners</th><th></th></tr></thead><tbody>${defs.map(d => `<tr><td><b>${esc(d.name)}</b></td><td class="small">${TKIND[d.kind]}${d.tag ? ' · tag' : ''}${d.div === 'F' ? " · women's" : ''}</td><td class="small">${esc(d.card || '')} (${MONS[(d.month || 1) - 1]})</td><td class="small" style="white-space:normal">${d.hist.slice().reverse().map(h => `${h.y}: ${esc(h.w)}`).join(' · ') || '—'}</td><td class="n"><button class="btn sm d" data-act="deltdef" data-arg="${d.id}">Retire</button></td></tr>`).join('') || '<tr><td colspan="5" class="muted">None yet.</td></tr>'}</tbody></table>
     <div class="pb small muted">Rumble and ladder winners earn a title shot (ladder winners get a briefcase to cash in any time within a year). Other winners become #1 contender, except junior and rookie tournaments.</div></div>`;
  }
  return { t: 'Tournaments', sub: 'Rumbles, ladder matches, knockout cups and round-robin leagues', h: th + body };
};

// ---------- save migration ----------
function migrateSave() {
  if (!G.staff) backstageInit(null);
  if (!G.dirt) legacyInit(null);
  if (!G.tdefs) bookingInit(typeof WORLD !== 'undefined' && WORLD && G.v === 3 ? (WORLD.tourneys || []) : []);
  G.tours = G.tours || {};
}

// ---------- actions ----------
Object.assign(A, {
  autopush() { autoPushes(G.player); toast('Pushes set by popularity'); render(); },
  delent(k) { const s = G.cards[UI.p][UI.sel]; s.sides.splice(+k, 1); if (s.winner >= s.sides.length) s.winner = 0; render(); },
  fillmulti() {
    const segs = G.cards[UI.p]; const s = segs[UI.sel]; const used = new Set(segs.flatMap(segIds));
    const g = s.sides[0] && G.w[s.sides[0][0]] ? G.w[s.sides[0][0]].g : 'M';
    const add = roster(G.player).filter(w => !w.nw && !w.inj && w.g === g && !used.has(w.id)).sort((a, b) => b.pop - a.pop);
    while (s.sides.length < MULTI_FILL[s.mt] && add.length) s.sides.push([add.shift().id]);
    render();
  },
  addtour(arg) {
    const [tid, mid] = arg.split(':'); const inst = G.tours[tid]; const m = inst && inst.matches.find(x => x.id === mid); if (!m) return;
    const segs = G.cards[UI.p]; const s = tourSeg(inst, m); s.winner = 0;
    if (m.final) segs.push(s); else segs.splice(Math.max(0, segs.length - 1), 0, s);
    UI.sel = segs.indexOf(s); render();
  },
  fopen(id) { UI.fopen = id || null; render(); },
  newfeud() {
    const a = $('#fa').value, b = $('#fb').value; if (!a || !b || a === b) return toast('Pick two different wrestlers');
    const f = addFeud(G.player, a, b, 20); const ev = $('#fpay').value && findEvent($('#fpay').value); if (f && ev) planPayoff(f, ev);
    render();
  },
  mktour() {
    const f = UI.nt; f.name = $('#nt_name').value.trim(); if (!f.name) return toast('Name the tournament');
    if (!f.fin) f.fin = (upcoming(G.player, G.day + 7, 120).find(e => !G.results[e.id]) || {}).id;
    if (!f.fin) return toast('Book an event for the final first');
    const inst = createTourney({ name: f.name, kind: f.kind, tag: f.tag && ['bracket', 'league'].includes(f.kind), div: f.div, finalId: f.fin, size: +f.size, repeat: f.repeat });
    if (!inst) { const d = Object.values(G.tdefs).find(d => d.own && d.name === f.name && !d.hist.length); if (d) delete G.tdefs[d.id]; return toast('Not enough available wrestlers for that tournament'); }
    if (f.repeat) G.tdefs[inst.def].finalId = null;
    UI.nt = null; UI.tab.tours = 'mine'; save(true); toast(`${inst.name} is under way`); render();
  },
  deltdef(id) { const d = G.tdefs[id]; if (!d) return; delete G.tdefs[id]; for (const t of Object.values(G.tours)) if (t.def === id && t.status === 'running') t.status = 'done'; toast(`${d.name} retired`); render(); }
});
Object.assign(CH, {
  stip(el) { G.cards[UI.p][UI.sel].stip = el.value; render(); },
  contender(el) { G.cards[UI.p][UI.sel].contender = el.value || null; render(); },
  kind(el) { G.cards[UI.p][UI.sel].kind = el.value; render(); },
  addent(el) { if (!el.value) return; const s = G.cards[UI.p][UI.sel]; s.sides.push([el.value]); render(); },
  push(el) { const w = G.w[el.dataset.id]; w.push = el.value; render(); },
  gim(el) { const w = G.w[el.dataset.id]; if (!el.value || (w.gim && w.gim.name === el.value)) return; setGimmick(w, el.value, true); toast(`${w.name} is now a ${el.value} — new gimmicks take time to get over`); render(); },
  mgr(el) { G.w[el.dataset.id].mgr = el.value || null; render(); },
  fpay(el) { const f = G.feuds.find(x => x.id === el.dataset.id); if (!f) return; if (!el.value) { f.payoff = f.payDay = f.payName = null; f.status = null; } else planPayoff(f, findEvent(el.value)); render(); },
  fstip(el) { const f = G.feuds.find(x => x.id === el.dataset.id); if (f) f.stip = el.value; render(); },
  nt(el) { const k = el.dataset.k; UI.nt.name = $('#nt_name').value; UI.nt[k] = el.type === 'checkbox' ? el.checked : el.value; render(); }
});
// (the UI block continues in ui-backstage.js, which closes it)
