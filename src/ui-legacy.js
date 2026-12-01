// ===== UI for the living world: History (awards, Hall of Fame, legends, records), title lineages, dirt sheet, retired profiles =====
// Continues the UI block opened in ui.js; concatenate after ui-backstage.js. Closes the block.

// ---------- title lineage ----------
function lineage(t) {
  const out = (t.lin || []).map(r => ({ n: r[0], from: r[1], to: r[2], def: r[3], old: true, vac: /^vacant$/i.test(r[0]) }));
  for (const r of t.reigns) out.push({ n: r.n || names(r.h), h: r.h, from: r.from, to: r.to, def: r.def ?? -1 });
  return out;
}
const reignDays = r => (r.to === null ? G.day : r.to) - r.from;
function lineagePanel(t) {
  const L = lineage(t); const all = UI.linAll === t.id; const show = all ? L : L.slice(-40);
  const cnt = {}; L.filter(r => !r.vac).forEach(r => cnt[r.n] = (cnt[r.n] || 0) + 1);
  const longest = L.filter(r => !r.vac).sort((a, b) => reignDays(b) - reignDays(a))[0];
  const most = Object.entries(cnt).sort((a, b) => b[1] - a[1])[0];
  const nmH = r => r.h ? wls(r.h) : esc(r.n);
  return `<div class="grid g3" style="margin-bottom:14px"><div class="panel pb"><div class="lbl">Reigns</div><div class="kpi">${L.length}</div><div class="small muted">${L.length ? 'since ' + fmtDate(L[0].from, false) : ''}</div></div>
    <div class="panel pb"><div class="lbl">Longest reign</div><div class="kpi" style="font-size:18px">${longest ? esc(longest.n) : '—'}</div><div class="small muted">${longest ? reignDays(longest).toLocaleString() + ' days' : ''}</div></div>
    <div class="panel pb"><div class="lbl">Most reigns</div><div class="kpi" style="font-size:18px">${most ? esc(most[0]) : '—'}</div><div class="small muted">${most ? most[1] + '×' : ''}</div></div></div>
   <div class="panel"><h3>Lineage<span class="r">${L.length > 40 ? `<a class="nm" data-act="linall" data-arg="${all ? '' : t.id}">${all ? 'Show latest 40' : `Show all ${L.length}`}</a>` : ''}</span></h3><div class="tw"><table><thead><tr><th>#</th><th>Champion(s)</th><th>Won</th><th>Lost</th><th class="n">Days</th><th class="n">Defences</th></tr></thead><tbody>${show.slice().reverse().map((r, i) => `<tr><td class="muted">${(all ? L.length : L.length) - i}</td><td>${nmH(r)}</td><td>${fmtDate(r.from, false)}</td><td>${r.to === null ? '<b class="up">Current</b>' : fmtDate(r.to, false)}</td><td class="n">${reignDays(r).toLocaleString()}</td><td class="n">${r.def >= 0 ? r.def : '—'}</td></tr>`).join('') || '<tr><td colspan="6" class="muted">No champions yet.</td></tr>'}</tbody></table></div>
   <div class="pb small muted">${t.lin && t.lin.length ? 'Historic reigns come from the Real World Chronicles database; reigns since your save began are tracked live.' : 'Reigns are tracked from the start of your save.'}</div></div>`;
}

// ---------- retired profile ----------
function retiredProfile(w) {
  const r = w.ret || {}; const hof = (G.hof || []).find(h => h.n === w.name);
  const ch = comebackChance(w, P());
  const reigns = titleReignsByName(w.name);
  return { t: w.name, sub: w.dead ? 'Deceased' : 'Retired', h: `<div class="hdr"><div class="sp"><h2>${face(w, 44)}${esc(w.name)}</h2><div class="muted" style="margin-top:6px">${w.dead ? `Passed away ${fmtDate(w.dead, false)} at ${w.age}` : `Age ${w.age}`} · ${esc(w.nat)} · ${r.day > 0 ? `retired ${fmtDate(r.day, false)}${r.co && G.cos[r.co] ? ' from ' + esc(G.cos[r.co].short) : ''}${r.why === 'injury' ? ' (injury)' : ''}` : 'retired before your save began'}</div></div>${hof ? `<span class="chip K">Hall of Fame ${hof.y || ''}</span>` : ''}</div>
   <div class="grid g3"><div class="panel pb"><div class="lbl">Peak popularity</div><div class="kpi">${Math.round(r.peak || w.pop)}</div></div><div class="panel pb"><div class="lbl">Title reigns</div><div class="kpi">${reigns.n}</div><div class="small muted">${reigns.top} top-tier</div></div><div class="panel pb"><div class="lbl">Legacy score</div><div class="kpi">${Math.round(legacyScore(w))}</div><div class="small muted">70+ is Hall of Fame territory</div></div></div>
   ${(w.awards || []).length || (w.hon || []).length ? `<div class="panel" style="margin-top:14px"><h3>Honours</h3><div class="pb">${[...(w.awards || []), ...(w.hon || [])].map(h => `<div>🏆 ${esc(h)}</div>`).join('')}</div></div>` : ''}
   ${!w.dead && ch > 0 ? `<div class="panel pb row" style="margin-top:14px"><b>Bring them back?</b><span class="small muted">A part-time comeback deal. Roughly ${Math.round(ch * 100)}% chance they say yes; asking fee ${money(askPPA(w, G.player) * 1.5)} per appearance.</span><span class="sp"></span><button class="btn p" data-act="comeback" data-arg="${w.id}">Offer a comeback</button></div>` : ''}
   ${w.hist && w.hist.length ? `<div class="panel" style="margin-top:14px"><h3>Last matches</h3>${w.hist.slice(0, 8).map(h => `<div class="ev" style="grid-template-columns:100px minmax(0,1fr) 50px"><span class="muted">${fmtDate(h.d, false)}</span><span style="white-space:normal">${esc(h.t || h.e)}</span>${gChip(h.r)}</div>`).join('')}</div>` : ''}` };
}

// ---------- History screen ----------
S.history = () => {
  const [tab, th] = tabs('hist', [['aw', 'Awards'], ['hof', 'Hall of Fame'], ['leg', 'Legends'], ['rec', 'Records']]);
  let body;
  if (tab === 'hof') {
    const list = (G.hof || []).slice().sort((a, b) => (b.y || 0) - (a.y || 0));
    const byY = {}; list.forEach(h => (byY[h.y || 'Charter'] = byY[h.y || 'Charter'] || []).push(h));
    const nm = h => { const w = Object.values(G.ret || {}).find(x => x.name === h.n) || Object.values(G.w).find(x => x.name === h.n); return w ? `<span class="nm" data-go="profile:${w.id}">${esc(h.n)}</span>` : esc(h.n); };
    body = `<div class="panel"><h3>Hall of Fame<span class="r">${list.length} members</span></h3>${Object.entries(byY).sort((a, b) => (+b[0] || 0) - (+a[0] || 0)).map(([y, hs]) => `<div class="ev" style="grid-template-columns:80px minmax(0,1fr)"><b>${y}</b><span>${hs.map(h => nm(h) + (h.icon ? ' <span class="chip K" title="Icon">★</span>' : '') + (h.dead ? ' <span class="muted small">(posthumous)</span>' : '') + (h.game ? '' : '')).join(', ')}</span></div>`).join('')}
      <div class="pb small muted">A new class is inducted every March. Candidates are retired wrestlers judged on peak popularity, title reigns, awards and career length.</div></div>`;
  } else if (tab === 'leg') {
    const f = UI.legf || 'all';
    let list = Object.values(G.ret || {});
    if (f === 'alive') list = list.filter(w => !w.dead); else if (f === 'recent') list = list.filter(w => w.ret && w.ret.day > 0);
    list = list.sort((a, b) => (b.ret ? b.ret.peak || 0 : 0) - (a.ret ? a.ret.peak || 0 : 0)).slice(0, 200);
    body = `<div class="panel"><h3>Retired legends<span class="r"><select data-ch="legf"><option value="all">All</option><option value="alive" ${f === 'alive' ? 'selected' : ''}>Living</option><option value="recent" ${f === 'recent' ? 'selected' : ''}>Retired during your save</option></select></span></h3><div class="tw"><table><thead><tr><th>Name</th><th class="n">Age</th><th>Nat.</th><th class="n">Peak pop</th><th>Retired</th><th>Status</th><th></th></tr></thead><tbody>${list.map(w => `<tr class="click" data-go="profile:${w.id}"><td>${face(w)}<span class="nm">${esc(w.name)}</span>${isHof(w.name) ? ' <span class="chip K">HOF</span>' : ''}</td><td class="n">${w.age}</td><td>${esc(w.nat)}</td><td class="n">${Math.round(w.ret ? w.ret.peak || w.pop : w.pop)}</td><td class="small">${w.ret && w.ret.day > 0 ? fmtDate(w.ret.day, false) + (w.ret.co && G.cos[w.ret.co] ? ' · ' + esc(G.cos[w.ret.co].short) : '') : 'Before your save'}</td><td class="small">${w.dead ? '<span class="muted">Deceased</span>' : w.ret && w.ret.why === 'injury' ? 'Injury' : 'Retired'}</td><td class="n">${!w.dead && comebackChance(w, P()) > 0 ? '<span class="small up">Could return</span>' : ''}</td></tr>`).join('')}</tbody></table></div></div>`;
  } else if (tab === 'rec') {
    const scope = UI.recs || 'mine';
    const ts = Object.values(G.titles).filter(t => scope === 'all' ? true : t.co === G.player);
    const rows = []; const cnt = {};
    for (const t of ts) for (const r of lineage(t).filter(r => !r.vac)) { rows.push({ t, r, d: reignDays(r) }); const k = r.n; cnt[k] = cnt[k] || { n: k, c: 0, top: 0 }; cnt[k].c++; if (t.tier === 1) cnt[k].top++; }
    const longest = rows.slice().sort((a, b) => b.d - a.d).slice(0, 15);
    const most = Object.values(cnt).sort((a, b) => b.c - a.c).slice(0, 15);
    const defs = rows.filter(x => x.r.def > 0).sort((a, b) => b.r.def - a.r.def).slice(0, 15);
    const tbl = (h, list, f) => `<div class="panel"><h3>${h}</h3><table><tbody>${list.map((x, i) => `<tr><td class="muted">${i + 1}</td>${f(x)}</tr>`).join('') || '<tr><td class="muted">Nothing yet.</td></tr>'}</tbody></table></div>`;
    body = `<div class="row" style="margin-bottom:14px"><select data-ch="recs"><option value="mine">${esc(P().name)}</option><option value="all" ${scope === 'all' ? 'selected' : ''}>Every promotion</option></select></div><div class="grid g3">
      ${tbl('Longest reigns', longest, x => `<td>${esc(x.r.n)}<div class="small muted">${esc(x.t.name)}</div></td><td class="n">${x.d.toLocaleString()} days</td>`)}
      ${tbl('Most title reigns', most, x => `<td>${esc(x.n)}</td><td class="n">${x.c}<span class="small muted"> (${x.top} top-tier)</span></td>`)}
      ${tbl('Most defences in one reign', defs, x => `<td>${esc(x.r.n)}<div class="small muted">${esc(x.t.name)}</div></td><td class="n">${x.r.def}</td>`)}</div>`;
  } else {
    const gy = Object.keys(G.awards || {}).map(Number); const hy = HIST_EOY().map(a => a.y);
    const years = [...new Set([...gy, ...hy])].sort((a, b) => b - a);
    const y = +(UI.awy || years[0] || yearOf(G.day));
    const A = (G.awards || {})[y]; const H2 = HIST_EOY().find(a => a.y === y);
    const cell = (a, k) => a ? `${a.ids && a.ids.length <= 4 ? a.ids.map(i => wAny(i) ? `<span class="nm" data-go="profile:${i}">${esc(wAny(i).name)}</span>` : '').join(k === 'feud' || k === 'match' ? ' vs ' : ' & ') : esc(a.n)}${a.co && G.cos[a.co] ? ' ' + badge(a.co) : ''}${a.detail ? `<div class="small muted">${esc(a.detail)}</div>` : ''}` : '<span class="muted">—</span>';
    body = `<div class="row" style="margin-bottom:14px"><select data-ch="awy">${years.map(x => `<option ${x === y ? 'selected' : ''}>${x}</option>`).join('')}</select><span class="small muted">${A ? 'Decided in your save' : H2 ? 'Real-world history from Real World Chronicles' : ''}</span></div>
     <div class="panel"><h3>${y} end-of-year awards</h3><table><tbody>${A ? AWARD_CATS.map(([k, l]) => `<tr><td style="width:240px"><b>${l}</b></td><td>${cell(A[k], k)}</td></tr>`).join('') : H2 ? [['Wrestler of the Year', H2.wotym], ["Women's Wrestler of the Year", H2.wotyf], ['Tag Team of the Year', H2.tag], ['Rookie of the Year', H2.rook], ['Most Improved', H2.imp], ['Match of the Year', H2.match + (H2.at ? ' — ' + H2.at : '')], ['Show of the Year', H2.show], ['Promotion of the Year', H2.promo]].map(([l, v]) => `<tr><td style="width:240px"><b>${l}</b></td><td>${v ? esc(v) : '<span class="muted">—</span>'}</td></tr>`).join('') : '<tr><td class="muted">The first awards of your save are handed out in late December.</td></tr>'}</tbody></table>
     <div class="pb small muted">Awards are decided each December from the year's match ratings, popularity growth, titles, records and the best shows, matches and storylines. Winners get a popularity and morale boost.</div></div>`;
  }
  return { t: 'History', sub: 'Awards, the Hall of Fame, legends and records', h: th + body };
};

// ---------- news tabs ----------
function newsTabs(co) {
  const [tab, th] = tabs('news', [['head', 'Headlines'], ['dirt', 'Dirt sheet'], ['rat', 'Weekly ratings']]);
  if (tab === 'head') return [th, null];
  if (tab === 'rat') {
    const L = G.ratingsWk || [];
    return [th, `<div class="panel"><h3>Last week's shows, best first</h3><table><thead><tr><th>#</th><th>Show</th><th>Promotion</th><th>Type</th><th class="n">Crowd</th><th class="n">Rating</th></tr></thead><tbody>${L.map((r, i) => `<tr ${r.co === G.player ? 'style="background:#1f2a22"' : ''}><td class="muted">${i + 1}</td><td><b>${esc(r.n)}</b></td><td>${badge(r.co)}</td><td class="small">${r.kind || ''}</td><td class="n">${r.att ? Math.round(r.att).toLocaleString() : '—'}</td><td class="n">${gChip(r.r)}</td></tr>`).join('') || '<tr><td colspan="6" class="muted">Updated every Monday.</td></tr>'}</tbody></table></div>`];
  }
  const K = { ratings: 'Ratings', contract: 'Contracts', backstage: 'Backstage', rumour: 'Rumour', injury: 'Injury' };
  const L = (G.dirt || []).filter(d => co === 'all' || d.co === co);
  return [th, `<div class="panel">${L.map(d => `<div class="ev" style="grid-template-columns:110px 92px minmax(0,1fr)"><span class="muted">${fmtDate(d.day, false)}</span><span class="chip role">${K[d.kind] || d.kind}</span><span>${d.co && G.cos[d.co] ? badge(d.co) + ' ' : ''}${esc(d.text)}</span></div>`).join('') || '<div class="pb muted">Nothing on the wire yet.</div>'}<div class="pb small muted">Rumours and reports from around the industry. Not everything here turns out to be true.</div></div>`];
}

// ---------- actions ----------
Object.assign(A, {
  linall(id) { UI.linAll = id || null; render(); },
  comeback(id) {
    const w = G.ret[id]; if (!w) return; const c = P(); const ch = comebackChance(w, c);
    w.asked = w.asked || {}; if (w.asked[G.player] && G.day - w.asked[G.player] < 180) return toast(`${w.name} already turned you down recently`);
    w.asked[G.player] = G.day;
    if (Math.random() < ch) { const fee = +(askPPA(w, G.player) * 1.5).toFixed(2); comeback(w, G.player, fee); mail(w.name, 'I’m coming back', `You made me an offer I couldn't refuse. One more run — let's make it count.`, { wid: w.id }); save(true); toast(`${w.name} is coming out of retirement!`); go('profile', w.id); }
    else { toast(`${w.name} isn't interested — maybe in six months`); render(); }
  },
  stay(mid) {
    const m = G.inbox.find(x => x.id === mid); const w = G.w[m.stay]; if (!w || !w.retiring) { m.done = 'Already decided'; return render(); }
    const ch = clamp(0.6 - (w.age - retAgeOf(w)) * 0.08 + (w.mor - 50) / 200 - (w.retWhy === 'injury' ? 0.5 : 0), 0.05, 0.85);
    if (Math.random() < ch) { delete w.retiring; w.ra = w.age + rint(1, 3); w.sal = +(w.sal * 1.25).toFixed(2); w.mor = clamp(w.mor + 10, 0, 100); m.done = 'Stayed on a better deal'; news(`${w.name} has changed their mind and will keep wrestling.`, G.player); toast(`${w.name} will stay — at 25% more pay`); }
    else { m.done = 'Retiring anyway'; toast(`${w.name} has made up their mind`); }
    render();
  }
});
Object.assign(CH, {
  awy(el) { UI.awy = +el.value; render(); },
  legf(el) { UI.legf = el.value; render(); },
  recs(el) { UI.recs = el.value; render(); },
  deaths(el) { G.opt = G.opt || {}; G.opt.deaths = el.checked; render(); }
});
} // end of UI block
