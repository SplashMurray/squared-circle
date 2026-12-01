// ===== UI =====
{
const SAVE_KEY = 'squaredCircle.save.v3';
const UI = { s: 'home', p: null, back: [], fwd: [], sort: { k: 'pop', d: -1 }, tab: {}, sel: 0, msg: null, gf: 'all', pick: null, booker: '', rf: null, mode: 'take' };
const $ = s => document.querySelector(s);
const esc = v => String(v ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const IC = {
  home: '<path d="M3 11l9-7 9 7v9a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z"/>', inbox: '<path d="M3 13l3-8h12l3 8v6H3z"/><path d="M3 13h5l1 3h6l1-3h5"/>',
  roster: '<circle cx="9" cy="8" r="3.5"/><path d="M2.5 20c.8-4 3.5-6 6.5-6s5.7 2 6.5 6"/><circle cx="17" cy="9" r="2.5"/><path d="M16 14c3 0 5 2 5.5 5"/>',
  planner: '<rect x="4" y="3" width="16" height="18" rx="2"/><path d="M8 8h8M8 12h8M8 16h5"/>', schedule: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M3 10h18M8 3v4M16 3v4"/>',
  titles: '<path d="M7 4h10v5a5 5 0 0 1-10 0z"/><path d="M7 6H4a3 3 0 0 0 3 4M17 6h3a3 3 0 0 1-3 4M12 14v4M8 21h8"/>', feuds: '<path d="M12 3c1 4 5 5 5 10a5 5 0 0 1-10 0c0-3 2-4 2-7 1 1 2 2 3-3z"/>',
  locker: '<rect x="4" y="3" width="7" height="18" rx="1"/><rect x="13" y="3" width="7" height="18" rx="1"/><path d="M9 10v2M15 10v2"/>', business: '<path d="M3 7h18v13H3z"/><path d="M8 7V4h8v3M3 12h18"/>',
  history: '<path d="M12 3l2.6 5.3 5.9.9-4.3 4.1 1 5.8L12 16.4 6.8 19.1l1-5.8L3.5 9.2l5.9-.9z"/>',
  tours: '<path d="M3 5h5v5H3zM3 14h5v5H3zM8 7.5h3v9H8M11 12h4M15 9.5h6v5h-6z"/>',
  world: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18"/>', scout: '<circle cx="11" cy="11" r="6"/><path d="M20 20l-4.5-4.5"/>',
  fin: '<path d="M4 20V10M10 20V4M16 20v-7M22 20H2"/>', news: '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M7 8h10M7 12h10M7 16h6"/>',
  company: '<path d="M4 21V7l8-4 8 4v14"/><path d="M9 21v-5h6v5M8 10h2M14 10h2"/>', settings: '<circle cx="12" cy="12" r="3"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M5 19l2-2M17 7l2-2"/>'
};
const face = (w, sz = 22) => { const u = w && picUrl('p', w.pic); return u ? `<img src="${u}" alt="" style="width:${sz}px;height:${sz}px;border-radius:50%;object-fit:cover;vertical-align:middle;margin-right:6px;background:#0f1114">` : ''; };
const logoImg = (c, h = 26) => { const u = c && picUrl('l', c.logo); return u ? `<img src="${u}" alt="${esc(c.short)}" style="height:${h}px;max-width:${h * 2.6}px;object-fit:contain;vertical-align:middle">` : ''; };
const regBars = (rp, col) => `<div style="display:grid;gap:6px">${RK.map(r => `<div><div class="row small"><span class="lbl">${REGIONS[r]}</span><span class="sp"></span><b>${rp[r].toFixed(0)}</b></div>${bar(rp[r], col)}</div>`).join('')}</div>`;
const NAV = [['home', 'Home'], ['inbox', 'Inbox'], ['roster', 'Roster'], ['locker', 'Locker Room'], ['planner', 'Show Planner'], ['schedule', 'Schedule'], ['titles', 'Championships'], ['feuds', 'Storylines'], ['tours', 'Tournaments'], ['scout', 'Talent Search'], ['world', 'World'], ['company', 'Company & Board'], ['fin', 'Finances'], ['business', 'Business'], ['news', 'News'], ['history', 'History'], ['settings', 'Save & Settings']];

const P = () => G.cos[G.player];
const attCls = v => v <= 5 ? 'a1' : v <= 10 ? 'a2' : v <= 15 ? 'a3' : 'a4';
const gcol = r => r >= 78 ? '#4ccf7a' : r >= 62 ? '#b4d455' : r >= 46 ? '#e9c46a' : '#e5534b';
const gChip = r => `<span class="grade" style="background:${gcol(r)}">${grade(r)}</span>`;
const bar = (v, c) => `<div class="bar"><i style="width:${clamp(v, 0, 100)}%;background:${c || gcol(v)}"></i></div>`;
const starsH = n => { let h = ''; for (let i = 1; i <= 5; i++) h += n >= i ? '★' : n >= i - 0.5 ? '⯪' : '<span class="e">★</span>'; return `<span class="stars">${h}</span>`; };
const lum = h => { h = (h || '#444').replace('#', ''); return (parseInt(h.slice(0, 2), 16) * 299 + parseInt(h.slice(2, 4), 16) * 587 + parseInt(h.slice(4, 6), 16) * 114) / 1000; };
const badge = co => { const c = G.cos[co]; return c ? `<span class="badge" style="--b:${c.color};--bf:${lum(c.color) > 150 ? '#111' : '#fff'}">${esc(c.short)}</span>` : `<span class="badge" style="--b:#3a3f49">FA</span>`; };
const kindL = k => k === 'PPV' ? 'Major event' : k === 'TV' ? 'Weekly TV' : 'Live event';
const wl = id => G.w[id] ? `<span class="nm" data-go="profile:${id}">${esc(G.w[id].name)}</span>` : G.ret && G.ret[id] ? `<span class="nm muted" data-go="profile:${id}">${esc(G.ret[id].name)}</span>` : '<span class="muted">Vacant</span>';
const wls = ids => ids.length ? ids.map(wl).join(' & ') : '<span class="muted">Vacant</span>';
const momH = m => m > 8 ? `<span class="up">▲▲</span>` : m > 2 ? `<span class="up">▲</span>` : m < -8 ? `<span class="dn">▼▼</span>` : m < -2 ? `<span class="dn">▼</span>` : '<span class="muted">●</span>';
const morH = m => m >= 75 ? '<span class="up">Superb</span>' : m >= 55 ? 'Good' : m >= 35 ? '<span style="color:var(--mid)">Poor</span>' : '<span class="dn">Very poor</span>';
const alignChip = a => `<span class="chip ${a}">${ALIGN[a]}</span>`;
function rankRole(w) {
  if (w.co === 'FA') return 'Free agent';
  if (w.push && PUSH[w.push]) return PUSH[w.push].label;
  const ros = roster(w.co).sort((a, b) => b.pop - a.pop); const i = ros.indexOf(w) / ros.length;
  return i < 0.1 ? 'Main Eventer' : i < 0.28 ? 'Upper Midcard' : i < 0.6 ? 'Midcard' : i < 0.82 ? 'Lower Midcard' : 'Opener';
}
const roleShort = r => ({ 'Main Eventer': 'ME', 'Main Event': 'ME', 'Upper Midcard': 'UM', 'Midcard': 'MC', 'Lower Midcard': 'LM', 'Lower Card': 'LC', 'Enhancement': 'JB', 'Opener': 'OP', 'Free agent': 'FA' }[r]);

function toast(t) { const e = $('#toast'); e.textContent = t; e.classList.add('on'); clearTimeout(toast.t); toast.t = setTimeout(() => e.classList.remove('on'), 2600); }
function modal(html) { $('#modal').innerHTML = `<div class="panel">${html}</div>`; $('#modal').classList.add('on'); }
function closeModal() { $('#modal').classList.remove('on'); }
function save(quiet) { const s = JSON.stringify(G); idbPut('save', SAVE_KEY, s).then(() => { if (!quiet) toast('Game saved'); }, () => { try { localStorage.setItem(SAVE_KEY, s); if (!quiet) toast('Game saved'); } catch (e) { if (!quiet) toast('Could not save in this browser — use Export in Settings'); } }); }
async function loadSave() { try { const s = await idbGet('save', SAVE_KEY); if (s) return JSON.parse(s); } catch (e) { } try { const s = localStorage.getItem(SAVE_KEY); return s ? JSON.parse(s) : null; } catch (e) { return null; } }
function go(s, p, noHist) { if (!noHist) { UI.back.push([UI.s, UI.p]); UI.fwd = []; } UI.s = s; UI.p = p ?? null; if (s === 'planner') UI.sel = 0; render(); $('#main') && ($('#main').scrollTop = 0); }

// ---------- sortable wrestler table ----------
function wTable(list, mode = 'own', force) {
  const { k, d } = force || UI.sort;
  const RG = mode === 'scout' ? (UI.rf || P().home) : mode === 'other' ? (G.cos[list[0]?.co]?.home || P().home) : P().home;
  const ask = w => P().ppa ? askPPA(w, G.player) : askSalary(w, G.player);
  const val = { name: w => w.name, role: w => PUSHK.indexOf(w.push || 'MC') * 1000 - w.pop, age: w => w.age, abil: w => overall(w), ir: w => inRing(w), ent: w => entV(w), pop: w => popIn(w, RG), mom: w => w.mom, mor: w => w.mor, cond: w => w.cond, wk: w => w.wk, sal: w => mode === 'scout' ? ask(w) : annualCost(w), co: w => w.co, style: w => w.style };
  const f = val[k] || val.pop;
  list = list.slice().sort((a, b) => { const x = f(a), y = f(b); return (x > y ? 1 : x < y ? -1 : 0) * d; });
  const th = (key, lbl, n) => `<th class="s ${n ? 'n' : ''}" data-act="sort" data-arg="${key}">${lbl}${k === key ? (d > 0 ? ' ▲' : ' ▼') : ''}</th>`;
  const rows = list.map(w => {
    const r = rankRole(w);
    return `<tr class="click" data-go="profile:${w.id}"><td>${face(w)}<span class="nm">${esc(w.name)}</span>${w.co !== G.player && inRoster(w, G.player) && mode === 'own' ? ' <span class="chip role" title="Non-exclusive: also works elsewhere">NX</span>' : ''}${w.inj > 0 ? ' <span class="chip H">INJ</span>' : ''}${heldBy(w.id).length ? ' <span class="chip T">C</span>' : ''}${statusChips(w)}</td>
    ${mode !== 'own' ? `<td>${badge(w.co)}</td>` : ''}<td><span class="chip role" title="${r}">${roleShort(r)}</span></td><td>${alignChip(w.align)}</td><td class="n">${w.age}</td><td>${w.g === 'F' ? 'W' : 'M'} · ${STYLE[w.style][0]}</td>
    <td>${starsH(stars(w))}</td><td class="n"><span class="att ${attCls(inRing(w))}">${inRing(w).toFixed(0)}</span></td><td class="n"><span class="att ${attCls(entV(w))}">${entV(w).toFixed(0)}</span></td>
    <td style="min-width:110px"><div class="row" style="flex-wrap:nowrap"><span style="width:24px;text-align:right">${popIn(w, RG).toFixed(0)}</span><div class="sp">${bar(popIn(w, RG))}</div></div></td>
    <td>${momH(w.mom)}</td>${mode === 'own' ? `<td>${morH(w.mor)}</td><td class="n">${w.cond.toFixed(0)}%</td>` : ''}
    <td class="n">${mode === 'scout' ? (w.co === 'FA' ? '—' : w.wk + ' wks') : w.wk + ' wks'}</td><td class="n">${mode === 'scout' ? money(ask(w)) + (P().ppa ? '/show' : '/yr') : mode === 'own' && w.co !== G.player ? money(askPPA(w, G.player)) + '/show' : payStr(w)}</td></tr>`;
  }).join('');
  return `<div class="tw"><table><thead><tr>${th('name', 'Name')}${mode !== 'own' ? th('co', 'Co.') : ''}${th('role', 'Pos')}<th>Align</th>${th('age', 'Age', 1)}${th('style', 'Style')}${th('abil', 'Ability')}${th('ir', 'In-ring', 1)}${th('ent', 'Ent.', 1)}${th('pop', 'Pop (' + RG + ')')}${th('mom', 'Mom')}${mode === 'own' ? th('mor', 'Morale') + th('cond', 'Cond.', 1) : ''}${th('wk', 'Contract', 1)}${th('sal', mode === 'scout' ? 'Asking' : 'Pay', 1)}</tr></thead><tbody>${rows || `<tr><td colspan="15" class="muted">Nobody here.</td></tr>`}</tbody></table></div>`;
}
const tabs = (key, list, def) => { const cur = UI.tab[key] || def || list[0][0]; return [cur, `<div class="tabs">${list.map(([k, l]) => `<a class="${k === cur ? 'on' : ''}" data-act="tab" data-arg="${key}:${k}">${l}</a>`).join('')}</div>`]; };
const genderFilter = () => `<select data-ch="gf"><option value="all">All divisions</option><option value="M" ${UI.gf === 'M' ? 'selected' : ''}>Men</option><option value="F" ${UI.gf === 'F' ? 'selected' : ''}>Women</option></select>`;
const gfilt = l => UI.gf === 'all' ? l : l.filter(w => w.g === UI.gf);

// ---------- screens ----------
const S = {};
S.home = () => {
  const c = P(); const nx = upcoming(G.player, G.day, 21).filter(e => !G.results[e.id])[0];
  const lastR = Object.values(G.results).filter(r => r.co === G.player).sort((a, b) => b.day - a.day)[0];
  const f = G.fin[G.fin.length - 1];
  const champs = titlesOf(G.player).map(t => `<tr><td>${esc(t.name)}</td><td>${wls(t.holder)}</td></tr>`).join('');
  const top = roster(G.player).sort((a, b) => b.pop - a.pop).slice(0, 8).map((w, i) => `<tr class="click" data-go="profile:${w.id}"><td class="muted">${i + 1}</td><td><span class="nm">${esc(w.name)}</span></td><td>${alignChip(w.align)}</td><td style="width:40%">${bar(w.pop)}</td><td class="n">${w.pop.toFixed(0)}</td></tr>`).join('');
  const inds = Object.values(G.cos).sort((a, b) => power(b) - power(a)).slice(0, 12).map((x, i) => `<tr class="click" data-go="company:${x.id}" ${x.id === G.player ? 'style="outline:1px solid var(--acc)"' : ''}><td class="muted">${i + 1}</td><td>${badge(x.id)} ${esc(x.name)}</td><td class="small muted">${sizeOf(x)}</td><td class="n">${power(x).toFixed(0)}</td><td class="n">${x.ratings.length ? avg(x.ratings.slice(-4)).toFixed(0) : '—'}</td></tr>`).join('');
  const nws = G.news.slice(0, 7).map(n => `<div style="padding:7px 12px;border-bottom:1px solid #1d2026">${badge(n.co)} <span class="small muted">${fmtDate(n.day, false)}</span><div>${esc(n.text)}</div></div>`).join('') || '<div class="pb muted">No news yet — hit Continue.</div>';
  return { t: 'Home', sub: `${c.name} · Head Booker ${esc(G.booker)}`, h: `
  <div class="grid g4">
   <div class="panel"><h3>Next show</h3><div class="pb">${nx ? `<div class="kpi">${esc(nx.name)}</div><div class="small muted">${REGIONS[nx.region]} · ${nx.cap.toLocaleString()} capacity</div><div class="muted">${fmtDate(nx.day)} · ${nx.kind}${nx.day === G.day ? ' · <b style="color:var(--bad)">TONIGHT</b>' : ` · in ${nx.day - G.day} day(s)`}</div><div class="small muted" style="margin:6px 0 10px">${(G.cards[nx.id] || []).length} segment(s) planned · ${nx.len} min</div><button class="btn p" data-go="planner:${nx.id}">Open show planner</button>` : `<div class="muted" style="margin-bottom:10px">Nothing scheduled in the next three weeks.</div><button class="btn p" data-go="schedule">Book an event</button>`}</div></div>
   ${G.owner ? `<div class="panel"><h3>Show quality</h3><div class="pb"><div class="kpi">${c.ratings.length ? avg(c.ratings.slice(-6)).toFixed(0) : '—'}</div>${bar(c.ratings.length ? avg(c.ratings.slice(-6)) : 0)}<div class="small muted" style="margin-top:8px">Average of your last 6 shows. Networks want ${OFFER_RATING[Math.min(5, maxLvl(c) + 1)] || '—'}+ before offering the next level.</div></div></div>` : `<div class="panel"><h3>Board confidence</h3><div class="pb"><div class="kpi">${G.board}<small>%</small></div>${bar(G.board)}<div class="small muted" style="margin-top:8px">Target average rating ${boardTarget(c)} · recent ${c.ratings.length ? avg(c.ratings.slice(-6)).toFixed(1) : '—'}</div></div></div>`}
   <div class="panel"><h3>Bank balance</h3><div class="pb"><div class="kpi">${money(c.money)}</div><div class="small muted" style="margin-top:6px">Last week: ${f ? `<span class="${f.rev - f.cost >= 0 ? 'up' : 'dn'}">${money(f.rev - f.cost)}</span>` : '—'} · Talent ≈ ${money(roster(G.player).reduce((a, w) => a + annualCost(w), 0))}/yr</div></div></div>
   <div class="panel"><h3>${sizeOf(c)} promotion<span class="r">${LVL[maxLvl(c)]}</span></h3><div class="pb">${regBars(c.rp, c.color)}</div></div>
  </div>
  <div class="grid g3" style="margin-top:14px">
   <div class="panel"><h3>Last show<span class="r">${lastR ? fmtDate(lastR.day, false) : ''}</span></h3>${lastR ? `<div class="pb row" data-go="results:${lastR.id}" style="cursor:pointer"><div class="kpi">${lastR.overall}</div>${gChip(lastR.overall)}<div class="sp"></div><span class="muted">${esc(lastR.name)}</span></div><table><tbody>${lastR.segs.slice(-4).map(s => `<tr><td style="white-space:normal">${esc(s.desc)}</td><td class="n">${gChip(s.r)}</td></tr>`).join('')}</tbody></table>` : '<div class="pb muted">You haven\'t run a show yet.</div>'}</div>
   <div class="panel"><h3>Champions</h3><table><tbody>${champs}</tbody></table></div>
   <div class="panel"><h3>Top stars</h3><table><tbody>${top}</tbody></table></div>
  </div>
  <div class="grid g2" style="margin-top:14px">
   <div class="panel"><h3>Industry standings<span class="r">size · power · avg rating (last 4)</span></h3><table><tbody>${inds}</tbody></table></div>
   <div class="panel"><h3>Latest news<span class="r"><a class="nm" data-go="news">All news</a></span></h3>${nws}</div>
  </div>` };
};

S.inbox = () => {
  const m = G.inbox.find(x => x.id === UI.p) || G.inbox[0];
  if (m) m.read = true;
  const list = G.inbox.map(x => `<div class="mi ${x.read ? '' : 'u'} ${m && x.id === m.id ? 'on' : ''}" data-act="openmail" data-arg="${x.id}"><b>${esc(x.subj)}</b><div>${esc(x.from)} · ${fmtDate(x.day, false)}</div></div>`).join('');
  return { t: 'Inbox', sub: `${G.inbox.filter(x => !x.read).length} unread`, h: `<div class="inbox"><div class="panel mlist">${list || '<div class="pb muted">Empty</div>'}</div>
   <div class="panel" style="overflow:auto">${m ? `<h3>${esc(m.subj)}<span class="r">${esc(m.from)} · ${fmtDate(m.day)}</span></h3><div class="pb"><div class="mbody">${esc(m.body)}</div><div class="row" style="margin-top:16px">${m.wid ? `<button class="btn p" data-go="profile:${m.wid}">View ${esc(wn(m.wid))}</button>` : ''}${m.go ? `<button class="btn" data-go="${m.go}">Go to ${m.go}</button>` : ''}${m.stay && !m.done ? `<button class="btn p" data-act="stay" data-arg="${m.id}">Offer a better deal to stay</button>` : m.stay ? `<span class="muted">${esc(m.done)}</span>` : ''}${m.spon && !m.done ? `<button class="btn p" data-act="acceptspon" data-arg="${m.id}">Accept sponsorship</button><button class="btn" data-act="declinespon" data-arg="${m.id}">Decline</button>` : m.spon ? `<span class="muted">${esc(m.done)}</span>` : ''}${m.pitch && !m.done ? `<button class="btn p" data-act="startpitch" data-arg="${m.id}">Start this storyline</button>` : m.pitch ? `<span class="muted">${esc(m.done)}</span>` : ''}${m.tvrenew && !m.done ? `<button class="btn p" data-act="tvneg" data-arg="${m.id}">Negotiate renewal</button>` : m.tvrenew ? `<span class="muted">${esc(m.done)}</span>` : ''}${m.offer >= 3 && !m.region && !m.done ? `<button class="btn p" data-act="tvneg" data-arg="${m.id}">Negotiate</button><button class="btn" data-act="declineoffer" data-arg="${m.id}">Decline</button>` : m.offer && !m.done ? `<button class="btn p" data-act="acceptoffer" data-arg="${m.id}">Accept offer</button><button class="btn" data-act="declineoffer" data-arg="${m.id}">Decline</button>` : m.offer ? `<span class="muted">${esc(m.done)}</span>` : ''}</div></div>` : ''}</div></div>` };
};

S.roster = () => {
  const [tab, th] = tabs('roster', [['all', 'Wrestlers'], ['push', 'Pushes & gimmicks'], ['brands', 'Brands'], ['teams', 'Tag teams'], ['stab', 'Stables'], ['inj', 'Injuries'], ['con', 'Contracts']]);
  const ros = roster(G.player);
  let body;
  if (tab === 'teams') {
    const tms = Object.values(G.teams).filter(t => t.co === G.player);
    body = `<div class="panel"><h3>Tag teams<span class="r"><button class="btn sm" data-act="newteam">Form a team</button></span></h3><table><thead><tr><th>Team</th><th>Members</th><th class="n">Avg pop</th><th>Titles</th><th></th></tr></thead><tbody>${tms.map(t => `<tr><td class="nm">${esc(t.name)}</td><td>${wls(t.m)}</td><td class="n">${avg(t.m.map(i => G.w[i].pop)).toFixed(0)}</td><td>${Object.values(G.titles).filter(x => x.tag && x.holder.length && x.holder.every(h => t.m.includes(h))).map(x => esc(x.name)).join(', ') || '—'}</td><td class="n"><button class="btn sm d" data-act="splitteam" data-arg="${t.id}">Split</button></td></tr>`).join('') || '<tr><td colspan="5" class="muted">No teams.</td></tr>'}</tbody></table></div>`;
  } else if (tab === 'stab') {
    const st = Object.values(G.stables || {}).filter(s => s.co === G.player);
    body = `<div class="panel"><h3>Stables</h3><table><thead><tr><th>Stable</th><th>Members</th></tr></thead><tbody>${st.map(s => `<tr><td class="nm">${picUrl('s', s.logo) ? `<img src="${picUrl('s', s.logo)}" alt="" style="height:22px;vertical-align:middle;margin-right:6px">` : ''}${esc(s.name)}</td><td style="white-space:normal">${wls(s.m.filter(i => G.w[i]))}</td></tr>`).join('') || '<tr><td colspan="2" class="muted">No stables.</td></tr>'}</tbody></table></div>`;
  } else if (tab === 'push') body = pushTable(ros);
  else if (tab === 'brands') body = brandsTab();
  else if (tab === 'inj') body = `<div class="panel">${wTable(ros.filter(w => w.inj > 0))}</div>`;
  else if (tab === 'con') body = `<div class="panel"><h3>Expiring soonest</h3>${wTable(ros, 'own', { k: 'wk', d: 1 })}</div>`;
  else body = `<div class="panel"><h3>${ros.length} wrestlers<span class="r">${genderFilter()}</span></h3>${wTable(gfilt(ros))}</div>`;
  return { t: 'Roster', sub: `${P().name} · talent ≈ ${money(ros.reduce((a, w) => a + annualCost(w), 0))}/yr`, h: th + body };
};

S.profile = () => {
  const w = G.w[UI.p]; if (!w) return G.ret && G.ret[UI.p] ? retiredProfile(G.ret[UI.p]) : { t: 'Not found', h: '' };
  const c = G.cos[w.co]; const own = inRoster(w, G.player);
  const [tab, th] = tabs('prof', [['ov', 'Overview'], ['con', 'Contract'], ['his', 'History'], ['ed', 'Edit']]);
  const ap = (title, list) => `<div class="panel"><h3>${title}</h3><div class="attrs">${list.map(([k, l]) => `<div>${l}</div><div><span class="att ${attCls(w.a[k])}">${w.a[k]}</span></div>`).join('')}</div></div>`;
  const feuds = G.feuds.filter(f => f.a === w.id || f.b === w.id);
  const tm = teamOf(w.id);
  const canOffer = !own && (w.co === 'FA' || w.wk <= 8);
  const actions = own ? `<button class="btn" data-act="offer" data-arg="${w.id}">Renew contract</button><button class="btn" data-act="turn" data-arg="${w.id}">Turn ${w.align === 'F' ? 'heel' : 'face'}</button><button class="btn" data-act="feudwith" data-arg="${w.id}">Start storyline</button><button class="btn d" data-act="release" data-arg="${w.id}">Release</button>`
    : `<button class="btn p" data-act="offer" data-arg="${w.id}" ${canOffer ? '' : 'disabled title="Under contract"'}>Offer contract</button>${!canOffer ? `<span class="small muted">Under contract with ${esc(c.short)} for ${w.wk} more weeks</span>` : ''}`;
  let body = '';
  if (tab === 'ov') body = `<div class="grid g4">${ap('In-ring', ATTR.inring)}${ap('Entertainment', ATTR.ent)}${ap('Physical', ATTR.phys)}
   <div class="panel"><h3>Status</h3><div class="pb" style="display:grid;gap:9px">
    <div class="row"><span class="lbl">Ability</span><span class="sp"></span>${starsH(stars(w))}</div>
    <div><div class="row"><span class="lbl">Popularity</span><span class="sp"></span><b>${w.pop.toFixed(1)}</b></div>${bar(w.pop)}</div>
    <div><div class="row"><span class="lbl">Condition</span><span class="sp"></span><b>${w.cond.toFixed(0)}%</b></div>${bar(w.cond)}</div>
    <div class="row"><span class="lbl">Momentum</span><span class="sp"></span>${momH(w.mom)} ${w.mom}</div>
    <div class="row"><span class="lbl">Morale</span><span class="sp"></span>${morH(w.mor)}</div>
    <div class="row"><span class="lbl">Record</span><span class="sp"></span>${w.rec.w}-${w.rec.l}-${w.rec.d}</div>
    <div class="row"><span class="lbl">Injury</span><span class="sp"></span>${w.inj > 0 ? `<span class="dn">Out ~${Math.ceil(w.inj / 7)} wk(s)</span>` : '<span class="up">Fit</span>'}</div>
    <div><span class="lbl">Titles</span><div>${heldBy(w.id).map(t => `<span class="nm" data-go="title:${t.id}">${esc(t.name)}</span>`).join('<br>') || '—'}</div></div>
    ${w.alt && w.alt.length || (w.co !== 'FA' && w.co !== G.player && inRoster(w, G.player)) ? `<div><span class="lbl">Also works for</span><div>${[w.co, ...(w.alt || [])].filter(x => x !== 'FA').map(x => badge(x) + ' ' + esc(G.cos[x].short)).join(' · ')}</div></div>` : ''}
    ${Object.values(G.stables || {}).filter(s => s.m.includes(w.id)).map(s => `<div><span class="lbl">Stable</span><div>${esc(s.name)} <span class="small muted">(${esc(G.cos[s.co] ? G.cos[s.co].short : '')})</span></div></div>`).join('')}
    <div><span class="lbl">Tag team</span><div>${tm ? esc(tm.name) + ' (' + wls(tm.m.filter(x => x !== w.id)) + ')' : '—'}</div></div>
    <div><span class="lbl">Popularity by region</span>${regBars(w.rp)}</div>
    <div><span class="lbl">Storylines</span><div>${feuds.map(f => `vs ${wl(f.a === w.id ? f.b : f.a)} <span class="small muted">heat ${f.heat.toFixed(0)}</span>`).join('<br>') || '—'}</div></div>
   </div></div></div>${charPanel(w, own)}${w.co !== 'FA' ? backstagePanel(w) : ''}`;
  else if (tab === 'con') body = `<div class="panel" style="max-width:640px"><h3>Contract</h3><div class="pb form"><span class="lbl">Company</span><div>${badge(w.co)} ${c ? esc(c.name) : 'Free agent'}</div><span class="lbl">Deal</span><div>${w.co === 'FA' ? '—' : (w.ppa ? 'Per appearance: ' : 'Written contract: ') + payStr(w)}</div><span class="lbl">Remaining</span><div>${w.co === 'FA' ? '—' : `${w.wk} weeks (expires ${fmtDate(G.day + w.wk * 7, false)})`}</div><span class="lbl">Asking from you</span><div>${money(askPPA(w, G.player))} per appearance, or ${money(askSalary(w, G.player))}/yr written</div></div></div>`;
  else if (tab === 'his') body = `<div class="panel"><table><thead><tr><th>Date</th><th>Event</th><th>Result</th><th>Segment</th><th class="n">Rating</th></tr></thead><tbody>${w.hist.map(h => `<tr><td>${fmtDate(h.d, false)}</td><td>${esc(h.e)}</td><td><b class="${h.res === 'W' ? 'up' : h.res === 'L' ? 'dn' : ''}">${h.res}</b></td><td style="white-space:normal">${esc(h.t)}</td><td class="n">${gChip(h.r)}</td></tr>`).join('') || '<tr><td colspan="5" class="muted">No appearances yet this save.</td></tr>'}</tbody></table></div>`;
  else body = `<div class="panel" style="max-width:820px"><h3>Edit wrestler<span class="r">Fix the database to match the real world as it changes</span></h3><div class="pb">
    <div class="form"><span class="lbl">Name</span><input type="text" id="e_name" value="${esc(w.name)}">
    <span class="lbl">Age</span><input type="number" id="e_age" value="${w.age}" min="16" max="70">
    <span class="lbl">Gender</span><select id="e_g"><option value="M">Men's division</option><option value="F" ${w.g === 'F' ? 'selected' : ''}>Women's division</option></select>
    <span class="lbl">Nationality</span><input type="text" id="e_nat" value="${esc(w.nat)}" maxlength="3">
    <span class="lbl">Style</span><select id="e_style">${Object.entries(STYLE).map(([k, v]) => `<option value="${k}" ${w.style === k ? 'selected' : ''}>${v[0]}</option>`).join('')}</select>
    <span class="lbl">Alignment</span><select id="e_align">${Object.entries(ALIGN).map(([k, v]) => `<option value="${k}" ${w.align === k ? 'selected' : ''}>${v}</option>`).join('')}</select>
    <span class="lbl">Popularity</span><input type="number" id="e_pop" value="${w.pop.toFixed(0)}" min="1" max="100">
    <span class="lbl">Company</span><select id="e_co"><option value="FA">Free agent</option>${Object.values(G.cos).map(x => `<option value="${x.id}" ${w.co === x.id ? 'selected' : ''}>${esc(x.name)}</option>`).join('')}</select></div>
    <div class="grid g3" style="margin-top:12px">${[ATTR.inring, ATTR.ent, ATTR.phys].map(l => `<div class="form" style="grid-template-columns:1fr 80px">${l.map(([k, lb]) => `<span class="lbl">${lb}</span><input type="number" min="1" max="20" id="e_${k}" value="${w.a[k]}">`).join('')}</div>`).join('')}</div>
    <div class="row" style="margin-top:14px"><button class="btn p" data-act="saveedit" data-arg="${w.id}">Save changes</button><span class="small muted">Changing company here moves them instantly and keeps their current contract length.</span></div></div></div>`;
  return { t: w.name, sub: `${c ? c.name : 'Free agent'} · ${rankRole(w)}`, h: `
   <div class="hdr" style="--hc:${c ? c.color : '#3a3f49'}"><div class="avatar" style="overflow:hidden">${picUrl('p', w.pic) ? `<img src="${picUrl('p', w.pic)}" alt="" style="width:100%;height:100%;object-fit:cover">` : esc(w.name.split(' ').map(x => x[0]).slice(0, 2).join(''))}</div>
   <div class="sp"><h2>${esc(w.name)}</h2><div class="row" style="margin-top:6px">${badge(w.co)}${alignChip(w.align)}<span class="chip role">${rankRole(w)}</span>${statusChips(w)}<span>${w.age} yrs · ${esc(w.nat)} · ${w.g === 'F' ? "Women's" : "Men's"} division · ${STYLE[w.style][0]}</span></div></div>
   <div style="text-align:right"><div class="lbl">Popularity</div><div class="kpi">${w.pop.toFixed(0)}</div></div></div>
   <div class="row" style="margin-bottom:12px">${actions}</div>${th}${body}` };
};

// ---------- planner ----------
function curEvent() {
  if (UI.p) { const e = findEvent(UI.p); if (e) return e; }
  return upcoming(G.player, G.day, 35).find(e => !G.results[e.id]);
}
function rosterOpts(sel, allowEmpty = true) {
  const ros = roster(G.player).sort((a, b) => b.pop - a.pop);
  const o = w => `<option value="${w.id}" ${w.id === sel ? 'selected' : ''} ${w.inj > 0 ? 'disabled' : ''}>${esc(w.name)} (${w.pop.toFixed(0)}${w.inj > 0 ? ', injured' : w.cond < 50 ? ', tired' : ''})</option>`;
  return (allowEmpty ? '<option value="">— choose —</option>' : '') + `<optgroup label="Men">${ros.filter(w => w.g === 'M').map(o).join('')}</optgroup><optgroup label="Women">${ros.filter(w => w.g === 'F').map(o).join('')}</optgroup>`;
}
function newSeg(type) {
  if (type === 'match') return { type, mt: 'singles', stip: 'none', sides: [[''], ['']], winner: 0, finish: 'clean', title: '', time: 10 };
  return { type, kind: type === 'angle' ? 'attack' : undefined, a: '', b: '', time: type === 'promo' ? 6 : 4 };
}
function fitSides(s) {
  if (MULTI.includes(s.mt)) { s.sides = s.sides.flat().filter(Boolean).map(x => [x]); if (s.winner >= s.sides.length) s.winner = 0; return; }
  if (s.mt === 'cashin') { const h = caseHolders()[0]; if (h) { const T = G.titles[h.case]; s.sides = [[h.id], [T.holder[0] || '']]; s.title = T.id; s.winner = 0; return; } }
  const shape = MT[s.mt][1]; s.sides = shape.map((n, k) => { const old = s.sides[k] || []; return Array.from({ length: n }, (_, j) => old[j] || ''); }); if (s.winner >= s.sides.length) s.winner = 0; }
function cardWarnings(ev, segs) {
  const out = []; const seen = {};
  segs.forEach((s, i) => {
    const ids = segIds(s);
    if (s.type === 'match' && s.sides.flat().some(x => !x)) out.push(`Segment ${i + 1}: empty slot(s).`);
    if (s.type !== 'match' && !s.a) out.push(`Segment ${i + 1}: no wrestler chosen.`);
    if (s.type === 'angle' && !s.b) out.push(`Segment ${i + 1}: an angle needs a victim.`);
    ids.forEach(id => { if (seen[id] !== undefined && seen[id] !== i) out.push(`${wn(id)} appears more than once.`); seen[id] = i; if (G.w[id] && G.w[id].inj > 0) out.push(`${wn(id)} is injured.`); });
    if (s.title && G.titles[s.title]) { const T = G.titles[s.title]; if (T.holder.length && !T.holder.every(h => ids.includes(h))) out.push(`${T.name}: champion isn't in the match — the winner will take the title.`); }
  });
  extraWarnings(ev, segs).forEach(x => out.push(x));
  const tot = segs.reduce((a, s) => a + (+s.time || 0), 0);
  if (tot > ev.len) out.push(`Card runs ${tot - ev.len} min over the ${ev.len}-minute slot.`);
  if (tot < ev.len * 0.55) out.push(`Card only fills ${tot} of ${ev.len} minutes — thin shows get marked down.`);
  return [...new Set(out)];
}
S.planner = () => {
  const ev = curEvent(); if (!ev) return { t: 'Show Planner', h: '<div class="panel pb">No upcoming shows.</div>' };
  UI.p = ev.id;
  if (G.results[ev.id]) return S.results(ev.id);
  const segs = G.cards[ev.id] = G.cards[ev.id] || [];
  if (UI.sel >= segs.length) UI.sel = Math.max(0, segs.length - 1);
  const tot = segs.reduce((a, s) => a + (+s.time || 0), 0);
  const ready = s => s.type === 'match' ? !s.sides.flat().some(x => !x) && s.sides.length >= 2 : s.a && (s.type !== 'angle' || s.b);
  const list = segs.map((s, i) => `<div class="seg ${i === UI.sel ? 'on' : ''}" data-act="selseg" data-arg="${i}"><span class="muted">${i + 1}</span><div><div class="ty">${s.type === 'match' ? (s.tour ? '🏆 ' : '') + MT[normSeg(s).mt][0] + (s.stip && s.stip !== 'none' ? ' · ' + STIPS[s.stip][0] : '') : s.type === 'promo' ? 'Promo' : 'Angle · ' + ANGLES[s.kind || 'attack']}${i === segs.length - 1 ? ' · MAIN EVENT' : ''}</div><div style="white-space:normal">${ready(s) ? esc(describe(s)) : '<span class="muted">Incomplete</span>'}</div></div><span class="muted">${s.time}m</span><div class="row" style="flex-wrap:nowrap;gap:4px">${ready(s) ? gChip(rateSegment(s, ev, true)) : ''}<button class="navbtn" style="width:24px;height:24px" data-act="segup" data-arg="${i}" title="Move up">↑</button><button class="navbtn" style="width:24px;height:24px" data-act="segdel" data-arg="${i}" title="Remove">✕</button></div></div>`).join('');
  const s = segs[UI.sel];
  let ed = '<div class="pb muted">Add a segment to start building the card, or press Auto-book to have your road agents draft one.</div>';
  if (s) {
    if (s.type === 'match') {
      const teams = Object.values(G.teams).filter(t => t.co === G.player);
      const sideH = s.sides.map((sd, k) => `<div class="side"><b class="small">Side ${k + 1}</b>${sd.length >= 2 && teams.length && !s.tour ? `<select data-ch="team" data-k="${k}"><option value="">Use a team…</option>${teams.map(t => `<option value="${t.id}">${esc(t.name)}</option>`).join('')}</select>` : ''}${s.tour ? `<div>${wls(sd)}</div>` : sd.map((id, j) => `<select data-ch="slot" data-k="${k}" data-j="${j}">${rosterOpts(id)}</select>`).join('')}</div>`).join('');
      ed = `<div class="pb" style="display:grid;gap:12px">
        ${s.tour ? tourNote(s) : `<div class="row"><label class="lbl">Format</label><select data-ch="mt">${Object.entries(MT).filter(([k]) => k !== 'cashin' || s.mt === 'cashin' || caseHolders().length).map(([k, v]) => `<option value="${k}" ${s.mt === k ? 'selected' : ''}>${v[0]}</option>`).join('')}</select>`}
        <label class="lbl">Stipulation</label><select data-ch="stip">${Object.entries(STIPS).map(([k, v]) => `<option value="${k}" ${(s.stip || 'none') === k ? 'selected' : ''}>${v[0]}</option>`).join('')}</select>
        <label class="lbl">Time</label><input type="number" data-ch="time" value="${s.time}" min="1" max="90" style="width:70px"> min</div>
        ${MULTI.includes(s.mt) ? multiEditor(s) : `<div class="slots">${sideH}</div>`}
        ${stipHint(s)}
        <div class="form"><span class="lbl">Winner</span><select data-ch="winner">${s.sides.map((sd, k) => `<option value="${k}" ${s.winner === k ? 'selected' : ''}>Side ${k + 1}${sd.some(Boolean) ? ': ' + esc(names(sd.filter(Boolean))) : ''}</option>`).join('')}${MULTI.includes(s.mt) || (s.tour && G.tours[s.tour.tid] && G.tours[s.tour.tid].kind !== 'league') ? '' : `<option value="-1" ${s.winner === -1 ? 'selected' : ''}>Draw / no winner</option>`}</select>
        <span class="lbl">Finish</span><select data-ch="finish">${Object.entries(FINISH).map(([k, v]) => `<option value="${k}" ${s.finish === k ? 'selected' : ''}>${v[0]}</option>`).join('')}</select>
        <span class="lbl">Championship</span><select data-ch="title"><option value="">Non-title</option>${titlesOf(G.player).map(t => `<option value="${t.id}" ${s.title === t.id ? 'selected' : ''}>${esc(t.name)} (${t.holder.length ? esc(names(t.holder)) : 'vacant'})</option>`).join('')}</select>
        ${s.sides.every(sd => sd.length === 1) && !s.title && !s.tour ? `<span class="lbl">Winner becomes</span><select data-ch="contender"><option value="">—</option>${titlesOf(G.player).filter(t => !t.tag).map(t => `<option value="${t.id}" ${s.contender === t.id ? 'selected' : ''}>#1 contender: ${esc(t.name)}${t.contender ? ' (now ' + esc(wn(t.contender)) + ')' : ''}</option>`).join('')}</select>` : ''}</div>
        ${ready(s) ? `<div class="okbox">Projected rating: <b>${rateSegment(s, ev, true)}</b> (${grade(rateSegment(s, ev, true))}) — before crowd variance on the night.${maxHeat(segIds(s)) ? ` Storyline heat ${maxHeat(segIds(s)).toFixed(0)}.` : ''}</div>` : ''}</div>`;
    } else {
      ed = `<div class="pb" style="display:grid;gap:12px"><div class="form">${s.type === 'angle' ? `<span class="lbl">Angle</span><select data-ch="kind">${Object.entries(ANGLES).map(([k, v]) => `<option value="${k}" ${(s.kind || 'attack') === k ? 'selected' : ''}>${v}</option>`).join('')}</select>` : ''}<span class="lbl">${s.type === 'promo' ? 'Speaker' : s.kind === 'betrayal' ? 'Traitor' : s.kind === 'challenge' || s.kind === 'contract' ? 'Instigator' : 'Attacker'}</span><select data-ch="a">${rosterOpts(s.a)}</select>
        <span class="lbl">${s.type === 'promo' ? 'Target (optional)' : s.kind === 'betrayal' ? 'Betrayed' : s.kind === 'challenge' || s.kind === 'contract' ? 'Opponent' : 'Victim'}</span><select data-ch="b">${rosterOpts(s.b)}</select>
        <span class="lbl">Time</span><div><input type="number" data-ch="time" value="${s.time}" min="1" max="30" style="width:70px"> min</div></div>
        <div class="small muted">${s.type === 'promo' ? 'Promos lean on Charisma, Microphone and Star Quality. Naming a target starts or heats up a storyline.' : ANGLE_HINT[s.kind || 'attack']}</div>
        ${ready(s) ? `<div class="okbox">Projected rating: <b>${rateSegment(s, ev, true)}</b> (${grade(rateSegment(s, ev, true))})</div>` : ''}</div>`;
    }
  }
  const warns = cardWarnings(ev, segs);
  const canRun = ev.day === G.day && segs.length && !segs.some(x => !ready(x));
  return { t: 'Show Planner', sub: `${ev.name} · ${fmtDate(ev.day)} · ${kindL(ev.kind)}`, h: `
   <div class="hdr" style="--hc:${P().color}"><div class="sp"><h2>${esc(ev.name)}</h2><div class="muted" style="margin-top:4px">${fmtDate(ev.day)} · ${ev.kind === 'PPV' ? 'Major event' : ev.kind === 'TV' ? 'Weekly television' : 'Live event'} · ${REGIONS[ev.region]} · ${VENUES[venueIdx(ev.cap)][0]} (${ev.cap.toLocaleString()}) · ${LVL[ev.lvl]} · ${ev.len} min${ev.brand && isSplit(P()) ? ' · ' + esc(brandName(P(), ev.brand)) + ' brand only' : ''}${ev.tour ? ' · on tour' : ''}</div><div class="muted small" style="margin-top:4px">Projected crowd with this card: <b>${Math.round(Math.min(ev.cap, demand(ev, segs))).toLocaleString()}</b> (${Math.round(Math.min(1, demand(ev, segs) / ev.cap) * 100)}% full)</div></div>
   <div style="min-width:200px"><div class="row"><span class="lbl">Time booked</span><span class="sp"></span><b>${tot} / ${ev.len} min</b></div>${bar(tot / ev.len * 100, tot > ev.len ? '#e5534b' : '#4f9dff')}</div></div>
   <div class="grid g12">
    <div class="panel"><h3>Running order<span class="r">${segs.length} segments</span></h3>${list}
     <div class="pb row"><button class="btn sm" data-act="addseg" data-arg="match">+ Match</button><button class="btn sm" data-act="addseg" data-arg="promo">+ Promo</button><button class="btn sm" data-act="addseg" data-arg="angle">+ Angle</button><span class="sp"></span><button class="btn sm" data-act="autobook">Auto-book</button><button class="btn sm d" data-act="clearcard">Clear</button></div></div>
    <div><div class="panel"><h3>${s ? `Segment ${UI.sel + 1}` : 'Segment editor'}${s ? `<span class="r">${['match', 'promo', 'angle'].map(t => `<button class="btn sm ${s.type === t ? 'p' : ''}" data-act="segtype" data-arg="${t}">${t[0].toUpperCase() + t.slice(1)}</button>`).join(' ')}</span>` : ''}</h3>${ed}</div>
     ${tourDuePanel(ev, segs)}${warns.map(w => `<div class="warnbox">${esc(w)}</div>`).join('')}
     <div class="row" style="margin-top:14px"><button class="btn p" style="height:44px;font-size:16px" data-act="runshow" ${canRun ? '' : 'disabled'}>Run the show</button><span class="muted small">${ev.day !== G.day ? `You can plan ahead; the show runs on ${fmtDate(ev.day, false)}.` : canRun ? 'Everything set — the crowd is waiting.' : 'Finish every segment to run the show.'}</span></div></div>
   </div>` };
};

S.results = (id) => {
  const r = G.results[id || UI.p]; if (!r) return { t: 'Results', h: '<div class="panel pb">Result not available.</div>' };
  const c = G.cos[r.co]; const ev = { cap: 0 };
  const mv = Object.entries(r.movers || {}).sort((a, b) => b[1] - a[1]);
  const mvH = l => l.map(([i, d]) => `<tr class="click" data-go="profile:${i}"><td><span class="nm">${esc(wn(i))}</span></td><td class="n ${d >= 0 ? 'up' : 'dn'}">${d > 0 ? '+' : ''}${d}</td></tr>`).join('') || '<tr><td class="muted">—</td></tr>';
  const inc = r.rev.tv + r.rev.gate + r.rev.ppv + r.rev.merch;
  return { t: `${r.name} — Report`, sub: `${c.name} · ${fmtDate(r.day)}`, h: `
   <div class="hdr" style="--hc:${c.color}"><div class="sp"><h2>${esc(r.name)}</h2><div class="muted" style="margin-top:4px">${fmtDate(r.day)} · ${kindL(r.kind)}</div></div><div style="text-align:center"><div class="lbl">Overall</div><div class="kpi" style="font-size:44px">${r.overall}</div>${gChip(r.overall)} <span class="stars">${starStr(r.overall)}</span></div></div>
   <div class="grid g4"><div class="panel pb"><div class="lbl">Attendance</div><div class="kpi">${r.att.toLocaleString()}</div><div class="small muted">${r.cap ? Math.round(r.att / r.cap * 100) + '% of ' + r.cap.toLocaleString() + ' · ' : ''}${REGIONS[r.region || c.home]}</div></div><div class="panel pb"><div class="lbl">${r.viewers ? 'TV viewers' : 'Popularity in ' + (r.region || c.home)}</div><div class="kpi">${r.viewers ? r.viewers.toFixed(2) + '<small>M</small>' : r.popAfter ? r.popAfter[r.region].toFixed(1) : '—'}</div>${r.popAfter ? `<div class="small ${r.popAfter[r.region] >= r.popBefore[r.region] ? 'up' : 'dn'}">${(r.popAfter[r.region] - r.popBefore[r.region] >= 0 ? '+' : '') + (r.popAfter[r.region] - r.popBefore[r.region]).toFixed(2)} from this show</div>` : ''}</div><div class="panel pb"><div class="lbl">Income</div><div class="kpi">${money(inc)}</div><div class="small muted">TV ${money(r.rev.tv)} · Gate ${money(r.rev.gate)} · PLE ${money(r.rev.ppv)} · Merch ${money(r.rev.merch)}</div></div><div class="panel pb"><div class="lbl">Profit</div><div class="kpi ${r.profit >= 0 ? 'up' : 'dn'}">${money(r.profit)}</div><div class="small muted">${r.costs ? `Production ${money(r.costs.prod)} · Venue ${money(r.costs.venue)} · Talent ${money(r.costs.talent)}${r.costs.travel ? ' · Travel ' + money(r.costs.travel) : ''}` : 'Costs ' + money(r.cost)}</div></div></div>
   <div class="grid g21" style="margin-top:14px"><div class="panel"><h3>Segments</h3><table><thead><tr><th>#</th><th>Segment</th><th>Result</th><th class="n">Rating</th></tr></thead><tbody>${r.segs.map((s, i) => `<tr><td class="muted">${i + 1}</td><td style="white-space:normal;max-width:300px"><b>${esc(s.desc)}</b></td><td style="white-space:normal">${esc(s.text)}</td><td class="n">${s.r} ${gChip(s.r)}</td></tr>`).join('')}</tbody></table></div>
   <div class="grid"><div class="panel"><h3>Popularity risers</h3><table><tbody>${mvH(mv.filter(x => x[1] > 0).slice(0, 6))}</tbody></table></div><div class="panel"><h3>Fallers</h3><table><tbody>${mvH(mv.filter(x => x[1] < 0).reverse().slice(0, 6))}</tbody></table></div></div></div>` };
};

S.schedule = () => {
  const [tab, th] = tabs('sched', [['mine', 'My schedule'], ['book', 'Book an event'], ['tour', 'Book a tour'], ['cal', 'Wrestling calendar']]);
  const c = P(); let body;
  if (tab === 'mine') {
    const up = upcoming(G.player, G.day, 56);
    const past = Object.values(G.results).filter(r => r.co === G.player).sort((a, b) => b.day - a.day).slice(0, 12);
    body = `<div class="grid g2"><div class="panel"><h3>Upcoming<span class="r"><button class="btn sm p" data-act="tab" data-arg="sched:book">Book an event</button></span></h3>${up.map(e => `<div class="ev ${e.kind === 'PPV' ? 'ppv' : ''}"><div><b>${fmtDate(e.day, false)}</b><div class="small muted">${DOWS[dow(e.day)]} · ${e.region}</div></div><div><b>${esc(e.name)}</b><div class="small muted">${e.kind === 'PPV' ? 'Major' : e.kind === 'TV' ? 'TV' : 'Live'} · ${VENUES[venueIdx(e.cap)][0]} (${e.cap.toLocaleString()}) · ${(G.cards[e.id] || []).length} segments</div></div><div class="row" style="gap:4px">${G.custom.some(x => x.id === e.id) && !G.results[e.id] ? `<button class="btn sm d" data-act="cancelev" data-arg="${esc(e.id)}">Cancel</button>` : ''}<button class="btn sm ${e.day === G.day ? 'p' : ''}" data-go="planner:${esc(e.id)}">${G.results[e.id] ? 'Report' : 'Plan'}</button></div></div>`).join('') || '<div class="pb muted">Nothing booked for the next eight weeks.</div>'}</div>
     <div class="panel"><h3>Recent results</h3>${past.map(r => `<div class="ev" data-go="results:${esc(r.id)}" style="cursor:pointer"><b>${fmtDate(r.day, false)}</b><div>${esc(r.name)}<div class="small muted">${r.att.toLocaleString()} fans${r.viewers ? ' · ' + r.viewers + 'M viewers' : ''} · profit ${money(r.profit)}</div></div><div>${r.overall} ${gChip(r.overall)}</div></div>`).join('') || '<div class="pb muted">No shows run yet.</div>'}</div></div>`;
  } else if (tab === 'book') {
    const f = UI.bk = UI.bk || { region: c.home, venue: 0, major: false, len: 120, rep: 0, day: '', name: '' };
    const evp = { co: c.id, region: f.region, major: f.major };
    const dem = demand(evp, []);
    const days = []; for (let d = G.day + 1; d <= G.day + 70; d++) if (!eventsOn(G.player, d).length) days.push(d);
    if (!days.includes(+f.day)) f.day = days.find(d => dow(d) === 6) || days[0];
    const vrows = VENUES.map((v, i) => { const att = Math.min(v[1], dem); const gate = att * priceFor(v[1], f.region, f.major); const rent = rentFor(v[1]) * (f.major ? 1.2 : 1) + (f.region !== c.home ? rentFor(v[1]) * 0.6 : 0); return `<tr class="click ${+f.venue === i ? '' : ''}" data-act="bkvenue" data-arg="${i}" style="${+f.venue === i ? 'outline:2px solid var(--acc)' : ''}"><td><b>${v[0]}</b></td><td class="n">${v[1].toLocaleString()}</td><td class="n">${money(rent)}</td><td class="n">${Math.round(att).toLocaleString()} <span class="muted small">(${Math.round(att / v[1] * 100)}%)</span></td><td class="n">${money(gate)}</td></tr>`; }).join('');
    body = `<div class="grid g12"><div class="panel"><h3>Event details</h3><div class="pb form">
      <span class="lbl">Name</span><input type="text" id="bkname" value="${esc(f.name || c.short + (f.major ? ' Supershow' : ' Live'))}">
      <span class="lbl">Date</span><select data-ch="bk" data-k="day">${days.map(d => `<option value="${d}" ${+f.day === d ? 'selected' : ''}>${fmtDate(d)}</option>`).join('')}</select>
      <span class="lbl">Region</span><select data-ch="bk" data-k="region">${RK.map(r => `<option value="${r}" ${f.region === r ? 'selected' : ''}>${REGIONS[r]}${r === c.home ? ' (home)' : ' — tour, travel costs'}</option>`).join('')}</select>
      <span class="lbl">Type</span><select data-ch="bk" data-k="major"><option value="">Regular event</option><option value="1" ${f.major ? 'selected' : ''}>Major event (bigger crowd draw, higher prices)</option></select>
      <span class="lbl">Length</span><select data-ch="bk" data-k="len">${[90, 120, 150, 180, 210].map(n => `<option ${+f.len === n ? 'selected' : ''}>${n}</option>`).join('')}</select>
      <span class="lbl">Repeat</span><select data-ch="bk" data-k="rep"><option value="0">Just once</option><option value="7" ${+f.rep === 7 ? 'selected' : ''}>Weekly × 8</option><option value="14" ${+f.rep === 14 ? 'selected' : ''}>Every 2 weeks × 6</option><option value="28" ${+f.rep === 28 ? 'selected' : ''}>Every 4 weeks × 6</option></select>
      <span class="lbl">Venue</span><b>${VENUES[f.venue][0]} · ${VENUES[f.venue][1].toLocaleString()} seats</b>
     </div><div class="pb row"><button class="btn p" data-act="bookev">Book event</button><span class="small muted">Streams on: ${LVL[f.major ? maxLvl(c) : Math.min(c.dist, maxLvl(c))]}</span></div></div>
     <div class="panel"><h3>Choose a venue<span class="r">estimated demand ${Math.round(dem).toLocaleString()} before the card is set</span></h3><table><thead><tr><th>Venue</th><th class="n">Capacity</th><th class="n">Rent</th><th class="n">Expected crowd</th><th class="n">Gate</th></tr></thead><tbody>${vrows}</tbody></table><div class="pb small muted">Star power and hot storylines on the card raise demand. A half-empty room hurts the atmosphere (and the rating); a sell-out lifts it.</div></div></div>`;
  } else if (tab === 'tour') body = tourForm();
  else {
    const start = G.day - ((dow(G.day) + 6) % 7);
    const show = Object.keys(G.cos).filter(k => k === G.player || G.cos[k].pop >= 40);
    let cells = ''; for (let d = start; d < start + 28; d++) { const evs = show.flatMap(co => eventsOn(co, d)); cells += `<div class="${d === G.day ? 'today' : ''}"><b>${dateOf(d).getUTCDate()}</b> <span class="muted">${MONS[dateOf(d).getUTCMonth()]}</span>${evs.map(e => { const cc = G.cos[e.co]; return `<span class="pill" style="--b:${e.kind === 'PPV' ? cc.color : '#2f343d'};--bf:${e.kind === 'PPV' && ['#c9a227', '#e5b80b', '#ffffff'].includes(cc.color) ? '#111' : '#fff'}" title="${esc(cc.short + ' ' + e.name)}" ${G.results[e.id] ? `data-go="results:${esc(e.id)}"` : ''}>${esc(cc.short)} · ${esc(e.name)}</span>`; }).join('')}</div>`; }
    body = `<div class="panel pb"><div class="cal">${['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'].map(d => `<b class="small muted" style="padding:0 6px">${d}</b>`).join('')}${cells}</div><div class="small muted" style="margin-top:8px">Showing your events and promotions with 40+ popularity somewhere.</div></div>`;
  }
  return { t: 'Schedule', sub: P().name, h: th + body };
};

S.titles = () => {
  const co = UI.tab.tco || G.player;
  const tl = `<div class="row" style="margin-bottom:14px"><select data-ch="tabsel" data-k="tco">${[G.player, ...Object.values(G.cos).filter(x => x.id !== G.player).sort((a, b) => power(b) - power(a)).map(x => x.id)].map(k => `<option value="${k}" ${k === co ? 'selected' : ''}>${esc(G.cos[k].name)}</option>`).join('')}</select></div>`;
  const cards = titlesOf(co).map(t => `<div class="panel" data-go="title:${t.id}" style="cursor:pointer"><h3>${esc(t.name)}<span class="r">${t.tier === 1 ? 'World title' : 'Secondary'}${t.tag ? ' · Tag' : ''}</span></h3><div class="pb" style="display:grid;gap:8px">${picUrl('b', t.pic) ? `<img src="${picUrl('b', t.pic)}" alt="" style="max-height:70px;max-width:100%;object-fit:contain;justify-self:start">` : ''}<div class="kpi" style="font-size:22px">${wls(t.holder)}</div><div class="small muted">${t.holder.length ? `Champion for ${G.day - (t.reigns[t.reigns.length - 1] || { from: G.day }).from} days` : 'Vacant'}</div><div><div class="row"><span class="lbl">Prestige</span><span class="sp"></span>${t.prestige.toFixed(0)}</div>${bar(t.prestige, G.cos[co].color)}</div></div></div>`).join('');
  return { t: 'Championships', sub: G.cos[co].name, h: tl + `<div class="grid g3">${cards}</div>` };
};
S.title = () => {
  const t = G.titles[UI.p]; if (!t) return { t: 'Title', h: '' };
  const own = t.co === G.player;
  const elig = roster(t.co).filter(w => w.g === t.div).sort((a, b) => b.pop - a.pop);
  const teams = Object.values(G.teams).filter(x => x.co === t.co);
  return { t: t.name, sub: G.cos[t.co].name, h: `<div class="hdr" style="--hc:${G.cos[t.co].color}"><div class="sp"><h2>${esc(t.name)}</h2><div class="muted" style="margin-top:6px">Current: ${wls(t.holder)} · Prestige ${t.prestige.toFixed(0)}</div></div></div>
   ${own ? `<div class="panel pb row" style="margin-bottom:14px"><span class="lbl">Booker's decision</span><select id="awardSel">${t.tag ? teams.map(x => `<option value="${x.id}">${esc(x.name)}</option>`).join('') : elig.map(w => `<option value="${w.id}">${esc(w.name)}</option>`).join('')}</select><button class="btn" data-act="award" data-arg="${t.id}">Award title</button><button class="btn d" data-act="vacate" data-arg="${t.id}" ${t.holder.length ? '' : 'disabled'}>Vacate</button><span class="small muted">Awarding off-screen is handy for setting real-world lineages; otherwise put the title on the line in the Show Planner.</span></div>` : ''}
   ${lineagePanel(t)}` };
};

S.scout = () => {
  const [tab, th] = tabs('scout', [['fa', 'Free agents'], ['exp', 'Expiring contracts'], ['pro', 'Prospects']]);
  let list = Object.values(G.w);
  if (tab === 'fa') list = list.filter(w => w.co === 'FA' && !w.gen);
  else if (tab === 'pro') list = list.filter(w => w.co === 'FA' && w.gen);
  else list = list.filter(w => w.co !== 'FA' && w.co !== G.player && w.wk <= 8);
  const rf = UI.rf || P().home; if (tab === 'pro') list = list.filter(w => w.home === rf);
  return { t: 'Talent Search', sub: 'Free agents can sign today. Rival talent becomes approachable in the final 8 weeks of their deal.', h: th + `<div class="panel"><h3>${list.length} found<span class="r row" style="gap:6px"><select data-ch="rf">${RK.map(r => `<option value="${r}" ${rf === r ? 'selected' : ''}>${tab === 'pro' ? 'Prospects from' : 'Popularity in'} ${REGIONS[r]}</option>`).join('')}</select>${genderFilter()}</span></h3>${wTable(gfilt(list).slice().sort((a, b) => popIn(b, rf) - popIn(a, rf)).slice(0, 300), 'scout')}</div>` };
};

S.world = () => {
  const cs = Object.values(G.cos).sort((a, b) => power(b) - power(a));
  return { t: 'World', sub: 'Promotions ranked by power (popularity weighted by market size)', h: `<div class="panel"><div class="tw"><table><thead><tr><th>#</th><th>Promotion</th><th>Size</th><th>Home</th><th class="n">Power</th>${RK.map(r => `<th class="n">${r}</th>`).join('')}<th>Broadcast</th><th class="n">Roster</th><th class="n">Bank</th><th class="n">Rating</th></tr></thead><tbody>${cs.map((c, i) => `<tr class="click" data-go="company:${c.id}"><td class="muted">${i + 1}</td><td>${badge(c.id)} <span class="nm">${esc(c.name)}</span>${c.id === G.player ? ' <span class="chip T">YOU</span>' : ''}</td><td>${sizeOf(c)}</td><td>${c.home}</td><td class="n"><b>${power(c).toFixed(0)}</b></td>${RK.map(r => `<td class="n" style="color:${gcol(c.rp[r] * 0.9 + 10)}">${c.rp[r].toFixed(0)}</td>`).join('')}<td class="small">${LVLS[maxLvl(c)]}</td><td class="n">${roster(c.id).length}</td><td class="n">${money(c.money)}</td><td class="n">${c.ratings.length ? avg(c.ratings.slice(-4)).toFixed(0) : '—'}</td></tr>`).join('')}</tbody></table></div></div>
  <div class="panel pb small muted" style="margin-top:12px">Sizes: Backyard → Local (10+) → Regional (22+) → Cult (38+) → National (55+) → International (72+ at home and 50+ in a second region) → Global (82+ at home and 62+ in three regions).</div>` };
};

S.company = () => {
  const id = UI.p || G.player; const c = G.cos[id]; UI.p = id; const mine = id === G.player;
  const [tab, th] = tabs('co', [['ov', 'Overview'], ['ros', 'Roster'], ['res', 'Recent shows']]);
  const res = Object.values(G.results).filter(r => r.co === id).sort((a, b) => b.day - a.day);
  let body;
  if (tab === 'ros') body = `<div class="panel"><h3>${roster(id).length} wrestlers<span class="r">${genderFilter()}</span></h3>${wTable(gfilt(roster(id)), 'other')}</div>`;
  else if (tab === 'res') body = `<div class="panel">${res.map(r => `<div class="ev" data-go="results:${esc(r.id)}" style="cursor:pointer"><b>${fmtDate(r.day, false)}</b><div>${esc(r.name)}<div class="small muted">${esc(r.segs[r.segs.length - 1]?.text || '')}</div></div><div>${r.overall} ${gChip(r.overall)}</div></div>`).join('') || '<div class="pb muted">No shows yet.</div>'}</div>`;
  else {
    const L = maxLvl(c);
    const showRows = c.shows.map((s, i) => `<tr><td><b>${esc(s.name)}</b></td><td>${s.every === 1 ? 'Weekly' : 'Every ' + s.every + ' wks'}, ${DOWS[s.dow]}</td><td class="small">${LVLS[Math.max(s.lvl, c.dist)]}</td><td>${mine ? `<select data-ch="showcap" data-k="${i}">${VENUES.map(v => `<option value="${v[1]}" ${venueIdx(s.cap) === VENUES.indexOf(v) ? 'selected' : ''}>${v[0]} (${v[1].toLocaleString()})</option>`).join('')}</select>` : s.cap.toLocaleString()}</td><td class="n">${money(Math.max(s.lvl, c.dist) ? tvFee(c, Math.max(s.lvl, c.dist)) : 0)}/show</td></tr>`).join('');
    const intl = Object.entries(c.intl || {}).map(([r, l]) => `<tr><td>${REGIONS[r]}</td><td class="small">${LVL[l]}</td><td class="n">${money(FEE[l] * MARKET[r] / MARKET.NA * Math.pow(c.rp[r] / 60, 2) * 0.5)}/week</td></tr>`).join('');
    const next = Math.min(5, L + 1);
    body = `<div class="grid g4"><div class="panel pb"><div class="lbl">Size</div><div class="kpi">${sizeOf(c)}</div><div class="small muted">Power ${power(c).toFixed(1)}</div></div><div class="panel pb"><div class="lbl">Bank</div><div class="kpi">${money(c.money)}</div></div><div class="panel pb"><div class="lbl">Roster</div><div class="kpi">${roster(id).length}</div></div><div class="panel pb"><div class="lbl">${mine && !G.owner ? 'Board confidence' : 'Avg rating'}</div><div class="kpi">${mine && !G.owner ? G.board + '%' : c.ratings.length ? avg(c.ratings).toFixed(0) : '—'}</div></div></div>
   <div class="grid g3" style="margin-top:14px"><div class="panel"><h3>Popularity by region<span class="r">home: ${REGIONS[c.home]}</span></h3><div class="pb">${regBars(c.rp, c.color)}</div></div>
   <div class="panel"><h3>Broadcasting<span class="r">${mine ? `<button class="btn sm" data-act="gobrands">${isSplit(c) ? 'Manage brands' : 'Brand split'}</button> ` : ''}${LVL[L]}</span></h3><table><tbody>${showRows || '<tr><td class="muted">No regular shows — events are booked one by one.</td></tr>'}${c.ppv ? `<tr><td><b>Monthly major</b></td><td>Every ${c.ppv.every} wks, ${DOWS[c.ppv.dow]}</td><td class="small">${LVLS[c.ppv.lvl]}</td><td>${c.ppv.cap.toLocaleString()}</td><td></td></tr>` : ''}</tbody></table>
     ${intl ? `<h3 style="border-top:1px solid #1a1c21">International deals</h3><table><tbody>${intl}</tbody></table>` : ''}
     <div class="pb small muted">${mine ? (maxLvl(c) < 1 ? `<div class="row" style="margin-bottom:8px"><button class="btn sm p" data-act="launchstream">Launch streaming channel ($1K)</button></div>Without one, only people in the room see your shows.` : L < 5 ? `Next step: ${LVL[next]} — needs ${THRESH[next]}+ popularity in ${REGIONS[c.home]} (now ${c.rp[c.home].toFixed(0)}) and an average show rating of ${OFFER_RATING[next]}+ (now ${c.ratings.length ? avg(c.ratings).toFixed(0) : '—'}).${L >= 3 ? ' Foreign networks may also offer international deals once you are popular enough there.' : ''}` : 'You are at the top of the broadcast ladder.') : ''}</div></div>
   <div class="panel"><h3>Championships</h3><table><tbody>${titlesOf(id).map(t => `<tr class="click" data-go="title:${t.id}"><td>${esc(t.name)}</td><td>${wls(t.holder)}</td></tr>`).join('')}</tbody></table></div></div>
   ${mine ? `<div class="panel" style="margin-top:14px"><h3>${G.owner ? 'Ownership' : 'The board’s expectations'}</h3><div class="pb">${G.owner ? `You own this promotion. There's no board to fire you, but if the bank balance falls below ${money(-25 - (G.startMoney || 0) * 0.25)} the company goes bankrupt.` : `Average show rating of <b>${boardTarget(c)}</b> or better, reviewed every four weeks. Keep the business profitable. If confidence drops near zero — or the bank goes deep into the red — you'll be fired.`}</div></div>` : ''}`;
  }
  return { t: c.name, sub: `${sizeOf(c)} · ${c.base}`, h: `<div class="hdr" style="--hc:${c.color}">${picUrl('l', c.logo) ? `<span style="background:#fff;border-radius:8px;padding:6px;display:inline-grid">${logoImg(c, 56)}</span>` : `<span class="badge" style="--b:${c.color2};--bf:${c.color};height:56px;min-width:76px;font-size:20px">${esc(c.short)}</span>`}<div class="sp"><h2>${esc(c.name)}</h2><div class="muted">${sizeOf(c)} promotion · ${esc(c.base)}</div></div></div>` + th + body };
};

S.fin = () => {
  const c = P(); const f = G.fin.slice(-16); const mx = Math.max(1, ...f.map(x => Math.abs(x.rev - x.cost)));
  const ros = roster(G.player).sort((a, b) => annualCost(b) - annualCost(a));
  const pay = ros.reduce((a, w) => a + annualCost(w), 0);
  return { t: 'Finances', sub: P().name, h: `<div class="grid g4"><div class="panel pb"><div class="lbl">Balance</div><div class="kpi">${money(c.money)}</div></div><div class="panel pb"><div class="lbl">Talent costs</div><div class="kpi">${money(pay)}<small>/yr</small></div><div class="small muted">Per-appearance deals estimated at 26 shows a year</div></div><div class="panel pb"><div class="lbl">Income last 4 wks</div><div class="kpi">${money(G.fin.slice(-4).reduce((a, x) => a + x.rev, 0))}</div></div><div class="panel pb"><div class="lbl">Profit last 4 wks</div><div class="kpi">${money(G.fin.slice(-4).reduce((a, x) => a + x.rev - x.cost, 0))}</div></div></div>
   <div class="grid g21" style="margin-top:14px"><div class="panel"><h3>Weekly profit<span class="r">last ${f.length} weeks</span></h3><div class="pb">${f.map(x => { const p = x.rev - x.cost; return `<div class="row" style="flex-wrap:nowrap;margin:3px 0"><span class="small muted" style="width:90px">${fmtDate(x.wk * 7, false)}</span><div class="sp" style="display:flex;${p < 0 ? 'justify-content:flex-end;' : ''}"><div style="height:14px;border-radius:3px;width:${Math.abs(p) / mx * 100}%;background:${p >= 0 ? '#4ccf7a' : '#e5534b'}"></div></div><span class="n" style="width:80px;text-align:right">${money(p)}</span></div>`; }).join('') || '<span class="muted">Weekly figures appear after your first Monday.</span>'}</div></div>
   <div class="panel"><h3>Highest earners</h3><table><tbody>${ros.slice(0, 12).map(w => `<tr class="click" data-go="profile:${w.id}"><td><span class="nm">${esc(w.name)}</span></td><td class="n">${payStr(w)}</td><td class="n muted">${w.wk} wks</td></tr>`).join('')}</tbody></table></div></div>` };
};

S.news = () => {
  const co = UI.tab.nco || 'all';
  const tl = `<div class="row" style="margin-bottom:14px"><select data-ch="tabsel" data-k="nco"><option value="all">All promotions</option>${Object.values(G.cos).sort((a, b) => power(b) - power(a)).map(x => `<option value="${x.id}" ${x.id === co ? 'selected' : ''}>${esc(x.name)}</option>`).join('')}</select></div>`;
  const l = G.news.filter(n => co === 'all' || n.co === co);
  const [nth, nb] = newsTabs(co); if (nb) return { t: 'News', sub: 'Around the wrestling world', h: nth + tl + nb };
  return { t: 'News', sub: 'Around the wrestling world', h: nth + tl + `<div class="panel">${l.map(n => `<div class="ev" style="grid-template-columns:110px 60px minmax(0,1fr)"><span class="muted">${fmtDate(n.day, false)}</span>${badge(n.co)}<span>${esc(n.text)}</span></div>`).join('') || '<div class="pb muted">Nothing yet.</div>'}</div>` };
};

S.settings = () => ({ t: 'Save & Settings', sub: 'Your game autosaves in this browser every time you continue', h: `<div class="grid g2">
  <div class="panel"><h3>Save</h3><div class="pb" style="display:grid;gap:10px"><div class="row"><button class="btn p" data-act="savenow">Save now</button><button class="btn" data-act="export">Export save</button></div><textarea id="xport" rows="6" placeholder="Exported save appears here — copy it somewhere safe." readonly></textarea><button class="btn sm" data-act="copyx" style="justify-self:start">Copy</button></div></div>
  <div class="panel"><h3>Load a save</h3><div class="pb" style="display:grid;gap:10px"><textarea id="iport" rows="6" placeholder="Paste an exported save here"></textarea><div class="row"><button class="btn" data-act="import">Load pasted save</button><input type="file" id="ifile" accept=".json,.txt"></div></div></div>
  <div class="panel"><h3>Picture pack<span class="r">${Object.keys(PICS).length} images loaded</span></h3><div class="pb" style="display:grid;gap:10px"><div class="small muted">Pick your TEW picture pack folder (e.g. SAMPP) or its .zip. Images stay in this browser — only the ones this world uses are kept.</div><div class="row"><label class="btn">Choose folder<input type="file" id="picdir" webkitdirectory multiple hidden></label><label class="btn">Choose .zip<input type="file" id="piczip" accept=".zip" hidden></label>${window.WORLD_DATA ? '<button class="btn" data-act="exportpics">Export trimmed pack (.zip)</button>' : ''}<button class="btn d" data-act="clearpics">Clear pictures</button></div><div id="picmsg" class="small muted"></div></div></div>
  ${typeof WORLD !== 'undefined' && WORLD ? `<div class="panel"><h3>World data</h3><div class="pb small">${esc(WORLD.credit)}</div></div>` : ''}
  <div class="panel"><h3>World</h3><div class="pb" style="display:grid;gap:8px"><label class="row"><input type="checkbox" data-ch="deaths" ${!G.opt || G.opt.deaths !== false ? 'checked' : ''}> Retired legends can pass away</label><div class="small muted">Retirements, comebacks, new graduates and awards always happen. Turn this off if you'd rather the game never reports the death of a real person.</div></div></div>
  <div class="panel"><h3>Booker</h3><div class="pb row"><input type="text" id="bname" value="${esc(G.booker)}"><button class="btn" data-act="rename">Update name</button></div></div>
  <div class="panel"><h3>New game</h3><div class="pb row"><span class="muted">Start over with a different promotion. Your current save will be replaced.</span><button class="btn d" data-act="newgame">New game</button></div></div>
 </div>` });

// ---------- start screen ----------
async function startScreen() {
  const saved = await loadSave();
  const LIST = typeof WORLD !== 'undefined' && WORLD ? WORLD.cos : COMPANIES;
  const diffOf = c => { const p = (c.rp ? Math.max(...Object.values(c.rp)) : 50); return p >= 85 ? 1 : p >= 65 ? 2 : p >= 48 ? 3 : p >= 32 ? 4 : 5; };
  UI.sreg = UI.sreg || 'all';
  UI.pick = UI.pick || (LIST.find(c => c.id === 'PROGRESS') || LIST[0]).id;
  const groups = [['Global & national giants', c => Math.max(...Object.values(c.rp)) >= 60], ['Established promotions', c => { const p = Math.max(...Object.values(c.rp)); return p >= 40 && p < 60; }], ['Independent scene', c => Math.max(...Object.values(c.rp)) < 40]];
  const inReg = c => UI.sreg === 'all' || c.home === UI.sreg;
  const card = c => `<div class="coc ${UI.pick === c.id ? 'on' : ''}" data-pick="${c.id}" style="--c:${c.color};--c2:${c.color2}"><div class="stripe"></div><div class="row"><b style="font:700 22px 'Barlow Condensed',sans-serif">${esc(c.short)}</b><span class="sp"></span><span class="small muted">${REGIONS[c.home]}</span></div><div>${esc(c.name)}</div><div class="small muted">${esc(c.base)}${c.region && c.region !== c.base ? ', ' + esc(c.region) : ''} · ${c.shows.map(s => esc(s.name)).join(', ')}</div><div class="row small"><span class="muted">Difficulty</span><span class="dots">${[1, 2, 3, 4, 5].map(i => `<i class="${i <= diffOf(c) ? 'f' : ''}"></i>`).join('')}</span></div></div>`;
  const take = `<div class="row" style="margin-top:14px">${['all', ...RK].map(r => `<button class="btn sm ${UI.sreg === r ? 'p' : ''}" data-sreg="${r}">${r === 'all' ? 'All regions' : REGIONS[r]} <span class="muted">${LIST.filter(c => r === 'all' || c.home === r).length}</span></button>`).join('')}</div>` + groups.map(([t, f]) => { const l = LIST.filter(f).filter(inReg); return l.length ? `<h3 style="margin:22px 0 0">${t}</h3><div class="cocards">${l.map(card).join('')}</div>` : ''; }).join('');
  const own = `<div class="panel" style="max-width:760px;margin-top:18px"><h3>Found your own promotion</h3><div class="pb form">
    <span class="lbl">Promotion name</span><input type="text" id="cname" value="${esc(UI.cname || 'Northern Grit Wrestling')}">
    <span class="lbl">Short name</span><input type="text" id="cshort" maxlength="6" value="${esc(UI.cshort || 'NGW')}">
    <span class="lbl">Home region</span><select id="creg">${RK.map(r => `<option value="${r}" ${(UI.creg || 'UK') === r ? 'selected' : ''}>${REGIONS[r]}</option>`).join('')}</select>
    <span class="lbl">Home town</span><input type="text" id="cbase" value="${esc(UI.cbase || 'Leeds, England')}">
    <span class="lbl">Colours</span><div class="row"><input type="color" id="ccol" value="${UI.ccol || '#d9480f'}" style="width:60px;height:36px;padding:2px"><input type="color" id="ccol2" value="${UI.ccol2 || '#141414'}" style="width:60px;height:36px;padding:2px"></div>
    <span class="lbl">Starting funds</span><select id="cmoney"><option value="15">$15K — savings and a dream (hard)</option><option value="40" selected>$40K — small business loan</option><option value="150">$150K — local backer</option><option value="600">$600K — serious investor (easier)</option></select>
   </div><div class="pb small muted">You start in a back room with no roster, no TV and a handful of fans. Growing into a global brand is possible but takes well over a decade of great booking.</div></div>`;
  document.body.innerHTML = `<div class="start"><h1>THE <span>SQUARED</span> CIRCLE</h1><div class="muted" style="font-size:17px">A wrestling booking simulation. Take over a promotion, or build one from a back room into a global brand.</div>
  ${saved && saved.cos && saved.v === (typeof WORLD !== 'undefined' && WORLD ? 3 : 2) ? `<div class="panel pb row" style="margin-top:18px;max-width:760px"><div class="sp"><b>Saved game</b><div class="small muted">${esc(saved.cos[saved.player].name)} · ${fmtDate(saved.day)} · Booker ${esc(saved.booker)}</div></div><button class="btn p" id="resume">Continue career</button></div>` : saved ? `<div class="warnbox" style="max-width:760px">An older save was found, but this version of the game uses a new world model and can't load it.</div>` : ''}
  <div class="tabs" style="margin-top:22px"><a class="${UI.mode === 'take' ? 'on' : ''}" data-mode="take">Take over a promotion</a><a class="${UI.mode === 'own' ? 'on' : ''}" data-mode="own">Start your own</a></div>
  ${UI.mode === 'own' ? own : take}
  <div class="row" style="margin-top:18px"><input type="text" id="booker" placeholder="Your name" value="${esc(UI.booker)}" style="width:240px;height:42px"><button class="btn p" id="startbtn" style="height:42px;font-size:16px">${UI.mode === 'own' ? 'Open the doors' : 'Start career'}</button></div>
  <div class="panel" style="max-width:760px;margin-top:22px"><h3>Picture pack (optional)<span class="r">${Object.keys(PICS).length} images loaded</span></h3><div class="pb row"><label class="btn sm">Choose folder<input type="file" id="picdir" webkitdirectory multiple hidden></label><label class="btn sm">Choose .zip<input type="file" id="piczip" accept=".zip" hidden></label><span id="spicmsg" class="small muted">Wrestler photos, logos and belts from a TEW picture pack. They stay in your browser.</span></div></div>
  ${typeof WORLD !== 'undefined' && WORLD ? `<p class="small muted" style="max-width:760px;margin-top:16px">${esc(WORLD.credit)}</p>` : ''}
  <p class="small muted" style="max-width:760px;margin-top:8px">Unofficial fan-made game. Rosters will drift from reality — every wrestler can be edited in-game. Ratings, storylines and results are simulated and don't describe real events.</p></div>
  <div id="modal"></div><div id="toast"></div>`;
  const keep = () => { UI.booker = $('#booker').value; if ($('#cname')) { UI.cname = $('#cname').value; UI.cshort = $('#cshort').value; UI.creg = $('#creg').value; UI.cbase = $('#cbase').value; UI.ccol = $('#ccol').value; UI.ccol2 = $('#ccol2').value; } };
  document.querySelectorAll('[data-pick]').forEach(e => e.onclick = () => { keep(); UI.pick = e.dataset.pick; startScreen(); });
  document.querySelectorAll('[data-mode]').forEach(e => e.onclick = () => { keep(); UI.mode = e.dataset.mode; startScreen(); });
  document.querySelectorAll('[data-sreg]').forEach(e => e.onclick = () => { keep(); UI.sreg = e.dataset.sreg; startScreen(); });
  $('#startbtn').onclick = () => {
    keep(); const bk = $('#booker').value.trim() || 'The Booker';
    if (UI.mode === 'own') {
      const nm = $('#cname').value.trim(), sh = $('#cshort').value.trim();
      if (!nm || !sh) { toast('Name your promotion first'); return; }
      newGame(null, bk, { name: nm, short: sh, region: $('#creg').value, base: $('#cbase').value.trim(), color: $('#ccol').value, color2: $('#ccol2').value, money: +$('#cmoney').value });
    } else newGame(UI.pick, bk);
    UI.s = 'home'; UI.back = []; save(true); boot();
  };
  if ($('#resume')) $('#resume').onclick = () => { G = saved; migrateSave(); boot(); };
}

function boot() {
  document.body.innerHTML = `<div id="app"><aside id="side"></aside><header id="top"></header><main id="main"></main></div><div id="modal"></div><div id="toast"></div>`;
  document.documentElement.style.setProperty('--acc', P().color);
  { const h = P().color.replace('#', ''); const lum = (parseInt(h.slice(0, 2), 16) * 299 + parseInt(h.slice(2, 4), 16) * 587 + parseInt(h.slice(4, 6), 16) * 114) / 1000; document.documentElement.style.setProperty('--acc2', lum > 150 ? '#111' : '#fff'); }
  render();
}

function render() {
  if (!G) return startScreen();
  const scr = (S[UI.s] || S.home)();
  const unread = G.inbox.filter(m => !m.read).length;
  const c = P();
  $('#side').innerHTML = `<div class="crest">${picUrl('l', c.logo) ? `<span style="background:#fff;border-radius:6px;padding:3px;display:inline-grid">${logoImg(c, 34)}</span>` : `<span class="badge">${esc(c.short)}</span>`}<div><b>${esc(c.name)}</b><small>${esc(G.booker)}</small></div></div><nav>${NAV.map(([k, l]) => `<a class="${UI.s === k || (k === 'roster' && UI.s === 'profile') || (k === 'tours' && UI.s === 'tour') || (k === 'titles' && UI.s === 'title') || (k === 'planner' && UI.s === 'results') ? 'on' : ''}" data-go="${k}" title="${l}"><svg viewBox="0 0 24 24">${IC[k]}</svg><span>${l}</span>${k === 'inbox' && unread ? `<b class="cnt">${unread}</b>` : ''}</a>`).join('')}</nav><div class="foot">The Squared Circle · v1</div>`;
  const pend = playerPending().length;
  $('#top').innerHTML = `<button class="navbtn" data-act="back" title="Back">‹</button><button class="navbtn" data-act="fwd" title="Forward">›</button>
   <div id="ttl"><h1>${esc(scr.t)}</h1><div>${scr.sub || ''}</div></div>
   <input id="search" list="wlist" placeholder="Search wrestlers…"><datalist id="wlist">${Object.values(G.w).map(w => `<option value="${esc(w.name)}">`).join('')}</datalist>
   <div id="date"><b>${fmtDate(G.day)}</b><span>Week ${Math.floor(G.day / 7) + 1}</span></div>
   <button id="cont" class="${pend ? 'warn' : ''}" data-act="cont">${G.over ? 'Game over' : pend ? 'Show tonight' : 'Continue'}<svg viewBox="0 0 24 24"><path d="M8 5l8 7-8 7z"/></svg></button>`;
  $('#main').innerHTML = scr.h;
}

// ---------- actions ----------
const A = {
  back() { const b = UI.back.pop(); if (b) { UI.fwd.push([UI.s, UI.p]); [UI.s, UI.p] = b; render(); } },
  fwd() { const f = UI.fwd.pop(); if (f) { UI.back.push([UI.s, UI.p]); [UI.s, UI.p] = f; render(); } },
  cont() {
    if (G.over) return toast('Game over — start a new game in Save & Settings');
    const pend = playerPending();
    if (pend.length) { if (UI.s !== 'planner' || UI.p !== pend[0].id) go('planner', pend[0].id); toast(`${pend[0].name} is tonight — run the show to continue.`); return; }
    const before = G.inbox.length; let n = 0;
    do { advanceDay(); n++; } while (n < 7 && !playerPending().length && G.inbox.length === before);
    save(true);
    if (playerPending().length) { go('planner', playerPending()[0].id); toast('Show day!'); } else if (G.inbox.length > before) { go('inbox', G.inbox[0].id); } else render();
  },
  sort(k) { UI.sort = { k, d: UI.sort.k === k ? -UI.sort.d : (k === 'name' || k === 'age' || k === 'wk' ? 1 : -1) }; render(); },
  tab(arg) { const [k, v] = arg.split(':'); UI.tab[k] = v; render(); },
  openmail(id) { UI.p = id; render(); },
  selseg(i) { UI.sel = +i; render(); },
  addseg(t) { const segs = G.cards[UI.p]; segs.push(newSeg(t)); UI.sel = segs.length - 1; render(); },
  segup(i) { i = +i; const s = G.cards[UI.p]; if (i > 0) { [s[i - 1], s[i]] = [s[i], s[i - 1]]; UI.sel = i - 1; render(); } },
  segdel(i) { G.cards[UI.p].splice(+i, 1); render(); },
  segtype(t) { const segs = G.cards[UI.p]; segs[UI.sel] = newSeg(t); if (t === 'angle') segs[UI.sel].kind = 'attack'; render(); },
  autobook() { const ev = findEvent(UI.p); G.cards[ev.id] = buildCard(ev); UI.sel = 0; render(); toast('Your road agents drafted a card — tweak anything you like.'); },
  clearcard() { G.cards[UI.p] = []; render(); },
  runshow() {
    const ev = findEvent(UI.p); const segs = G.cards[ev.id];
    segs.forEach(s => { s.time = +s.time || 1; });
    runShow(ev, segs); delete G.cards[ev.id]; save(true); go('results', ev.id, true);
  },
  offer(id) {
    const w = G.w[id]; const ppaDef = w.co === G.player ? w.ppa : !!P().ppa;
    const aP = askPPA(w, G.player), aS = askSalary(w, G.player);
    modal(`<h3>${w.co === G.player ? 'Renew' : 'Offer'} contract — ${esc(w.name)}</h3><div class="pb" style="display:grid;gap:10px"><div class="form"><span class="lbl">Deal type</span><select id="oft" data-ch="oft"><option value="ppa" ${ppaDef ? 'selected' : ''}>Per appearance (paid each show)</option><option value="w" ${ppaDef ? '' : 'selected'}>Written contract (annual salary)</option></select>
      <span class="lbl">Asking</span><b id="ofask">${ppaDef ? money(aP) + ' per appearance' : money(aS) + ' / yr'}</b><span class="lbl">Your offer ($K)</span><input type="number" id="ofs" value="${ppaDef ? aP : aS}" min="0.01" step="${ppaDef ? 0.01 : 5}"><span class="lbl">Length</span><select id="ofl"><option value="26">6 months</option><option value="52" selected>1 year</option><option value="104">2 years</option><option value="156">3 years</option></select></div>
      <div class="small muted">Per-appearance talent only costs you when booked. Wrestlers much more popular than your promotion want a premium to work for you.</div><div id="ofr"></div><div class="row"><button class="btn p" data-act="propose" data-arg="${id}">Propose</button><button class="btn" data-act="close">Close</button></div></div>`);
    UI.ofw = id;
  },
  propose(id) {
    const w = G.w[id]; const ppa = $('#oft').value === 'ppa'; const amt = +$('#ofs').value, wk = +$('#ofl').value; const r = evalOffer(w, amt, wk, ppa);
    if (r.ok) { const from = w.co; const nx = sign(w, G.player, amt, wk, ppa); if (nx === 'nonexclusive') r.msg = `${w.name} agreed a non-exclusive deal at ${money(amt)} per appearance and will keep working for ${G.cos[w.co].short}.`; if (from !== G.player && P().pop >= 30) news(`${w.name} has signed with ${P().short}.`, G.player); save(true); closeModal(); toast(r.msg); render(); }
    else { $('#ofr').innerHTML = `<div class="warnbox">${esc(r.msg)}</div>`; if (r.counter) $('#ofs').value = r.counter; }
  },
  release(id) { const w = G.w[id]; const cost = w.ppa || w.co !== G.player ? 0 : Math.round(w.sal * w.wk / 52 * 0.25); modal(`<h3>Release ${esc(w.name)}?</h3><div class="pb"><p>Buying out the remaining ${w.wk} weeks will cost <b>${money(cost)}</b>. Any titles they hold will be vacated.</p><div class="row"><button class="btn d" data-act="doRelease" data-arg="${id}">Release</button><button class="btn" data-act="close">Cancel</button></div></div>`); },
  doRelease(id) { const w = G.w[id]; P().money -= w.ppa || w.co !== G.player ? 0 : Math.round(w.sal * w.wk / 52 * 0.25); leave(w, G.player); news(`${w.name} has been released by ${P().short}.`, G.player); closeModal(); save(true); render(); },
  turn(id) { const w = G.w[id]; w.align = w.align === 'F' ? 'H' : 'F'; w.mom = clamp(w.mom + 8, -50, 50); toast(`${w.name} has turned ${ALIGN[w.align].toLowerCase()}!`); render(); },
  feudwith(id) { modal(`<h3>Start a storyline for ${esc(wn(id))}</h3><div class="pb row"><select id="fopp">${rosterOpts('', false)}</select><button class="btn p" data-act="doFeud" data-arg="${id}">Start</button><button class="btn" data-act="close">Cancel</button></div>`); },
  doFeud(id) { const b = $('#fopp').value; if (b && b !== id) { addFeud(G.player, id, b, 20); closeModal(); toast('Storyline started — book them together to build heat.'); render(); } },
  newfeud() { const a = $('#fa').value, b = $('#fb').value; if (a === b) return toast('Pick two different wrestlers'); addFeud(G.player, a, b, 20); render(); },
  endfeud(id) { G.feuds = G.feuds.filter(f => f.id !== id); render(); },
  newteam() { modal(`<h3>Form a tag team</h3><div class="pb" style="display:grid;gap:10px"><input type="text" id="tname" placeholder="Team name"><div class="row"><select id="t1">${rosterOpts('', false)}</select><select id="t2">${rosterOpts('', false)}</select></div><div class="row"><button class="btn p" data-act="doTeam">Create</button><button class="btn" data-act="close">Cancel</button></div></div>`); },
  doTeam() { const a = $('#t1').value, b = $('#t2').value, n = $('#tname').value.trim(); if (!n || a === b) return toast('Name the team and pick two different wrestlers'); [a, b].forEach(x => { const t = teamOf(x); if (t) delete G.teams[t.id]; }); const id = nid('t'); G.teams[id] = { id, co: G.player, name: n, m: [a, b] }; closeModal(); render(); },
  splitteam(id) { delete G.teams[id]; render(); },
  award(id) { const t = G.titles[id]; const v = $('#awardSel').value; if (!v) return; const h = t.tag ? G.teams[v].m.slice() : [v]; const last = t.reigns[t.reigns.length - 1]; if (last && last.to === null) last.to = G.day; t.holder = h; t.reigns.push({ h: [...h], from: G.day, to: null }); news(`${names(h)} has been awarded the ${t.name}.`, t.co); render(); },
  vacate(id) { vacate(G.titles[id]); render(); },
  saveedit(id) {
    const w = G.w[id]; const v = k => $('#e_' + k).value;
    w.name = v('name').trim() || w.name; w.age = clamp(+v('age') || w.age, 16, 70); w.g = v('g'); w.nat = v('nat').toUpperCase().slice(0, 3); w.style = v('style'); w.align = v('align'); { const np = clamp(+v('pop') || w.pop, 1, 100), f = np / w.pop; RK.forEach(r => w.rp[r] = clamp(w.rp[r] * f, 1, 100)); syncW(w); }
    ALLATTR.forEach(k => w.a[k] = clamp(Math.round(+v(k) || w.a[k]), 1, 20));
    const co = v('co'); if (co !== w.co) { if (co === 'FA') leave(w); else { if (w.co !== 'FA') leave(w); w.co = co; w.ppa = !!G.cos[co].ppa; w.sal = w.ppa ? askPPA(w, co) : askSalary(w, co); w.wk = w.wk > 0 ? w.wk : 52; } }
    save(true); toast('Saved'); render();
  },
  close() { closeModal(); },
  exportpics() { toast('Building zip…'); exportTrimmedPack().then(n => toast(n ? `Saved ${n} pictures — copy the zip to your other device` : 'No pictures loaded yet'), () => toast('Could not build the zip')); },
  clearpics() { idbClear('pics').then(() => { for (const k in PICS) { URL.revokeObjectURL(PICS[k]); delete PICS[k]; } toast('Pictures cleared'); render(); }); },
  bkvenue(i) { UI.bk.venue = +i; UI.bk.name = $('#bkname').value; render(); },
  bookev() {
    const f = UI.bk, c = P(); const base = ($('#bkname').value.trim() || c.short + ' Live').slice(0, 40);
    const n = f.rep ? (+f.rep === 7 ? 8 : 6) : 1; let made = 0;
    for (let k = 0; k < n; k++) {
      const d = +f.day + k * (+f.rep || 0); if (eventsOn(G.player, d).length) continue;
      const name = n > 1 ? `${base} ${k + 1}` : base;
      G.custom.push({ id: `${c.id}-${d}-${name.replace(/[^A-Za-z0-9 ]/g, '')}`, co: c.id, day: d, name, kind: f.major ? 'PPV' : 'LIVE', cap: VENUES[f.venue][1], len: +f.len, region: f.region, major: !!f.major });
      made++;
    }
    UI.bk.name = ''; UI.tab.sched = 'mine'; save(true); toast(`${made} event${made === 1 ? '' : 's'} booked`); render();
  },
  cancelev(id) { G.custom = G.custom.filter(e => e.id !== id); delete G.cards[id]; const c = P(); c.rp[c.home] = Math.max(0.5, c.rp[c.home] - 0.3); syncCo(c); toast('Event cancelled — fans noticed'); render(); },
  launchstream() { const c = P(); if (c.money < 1) return toast('You need $1K'); c.money -= 1; c.dist = Math.max(c.dist, 1); c.shows.forEach(s => s.lvl = Math.max(s.lvl, 1)); toast('Streaming channel launched — your events now reach beyond the room'); render(); },
  acceptoffer(mid) {
    const m = G.inbox.find(x => x.id === mid); const c = P();
    if (m.region) { c.intl[m.region] = m.offer; m.done = 'Accepted'; G.offers[m.region + m.offer] = 'done'; news(`${c.short} lands a ${LVL[m.offer].toLowerCase()} deal in ${REGIONS[m.region]}.`, c.id); render(); return; }
    if (m.offer >= 3 && !c.shows.some(s => s.every === 1)) {
      modal(`<h3>Create your weekly TV show</h3><div class="pb" style="display:grid;gap:10px"><div class="form"><span class="lbl">Show name</span><input type="text" id="tvn" value="${esc(c.short)} Unleashed"><span class="lbl">Day</span><select id="tvd">${[1, 2, 3, 4, 5, 6, 0].map(d => `<option value="${d}" ${d === 4 ? 'selected' : ''}>${DOWS[d]}</option>`).join('')}</select><span class="lbl">Venue</span><select id="tvv">${VENUES.map((v, i) => `<option value="${v[1]}" ${i === Math.max(2, venueIdx(demand({ co: c.id, region: c.home, major: false }, []) * 0.8)) ? 'selected' : ''}>${v[0]} (${v[1].toLocaleString()})</option>`).join('')}</select></div><div class="small muted">A monthly major event on Sundays is added too. You can change venues later in Company & Board.</div><div class="row"><button class="btn p" data-act="doTV" data-arg="${mid}">Sign the deal</button><button class="btn" data-act="close">Cancel</button></div></div>`);
      return;
    }
    acceptOffer(c, m.offer); m.done = 'Accepted'; G.offers[m.offer] = 'done'; save(true); toast('Deal signed'); render();
  },
  doTV(mid) { const m = G.inbox.find(x => x.id === mid); const c = P(); acceptOffer(c, m.offer, { name: $('#tvn').value.trim() || c.short + ' Weekly', dow: +$('#tvd').value, cap: +$('#tvv').value }); m.done = 'Accepted'; G.offers[m.offer] = 'done'; closeModal(); save(true); toast('Deal signed — your weekly show is on the schedule'); render(); },
  declineoffer(mid) { const m = G.inbox.find(x => x.id === mid); m.done = 'Declined'; G.offers[(m.region || '') + m.offer] = false; render(); },
  savenow() { save(); },
  export() { $('#xport').value = JSON.stringify(G); },
  copyx() { const t = $('#xport').value; if (!t) return toast('Export first'); navigator.clipboard.writeText(t).then(() => toast('Copied'), () => { $('#xport').select(); toast('Select-all is ready — press Ctrl/Cmd+C'); }); },
  import() { try { const g = JSON.parse($('#iport').value); if (!g.cos || !g.w) throw 0; G = g; migrateSave(); save(true); UI.s = 'home'; boot(); toast('Save loaded'); } catch (e) { toast("That doesn't look like a Squared Circle save"); } },
  rename() { G.booker = $('#bname').value.trim() || G.booker; render(); },
  newgame() { modal(`<h3>Start a new game?</h3><div class="pb"><p>This replaces your current save in this browser.</p><div class="row"><button class="btn d" data-act="doNew">Start over</button><button class="btn" data-act="close">Cancel</button></div></div>`); },
  doNew() { try { localStorage.removeItem(SAVE_KEY); } catch (e) { } idbPut('save', SAVE_KEY, '').catch(() => { }); G = null; UI.pick = null; startScreen(); }
};
const CH = {
  gf(el) { UI.gf = el.value; render(); },
  tabsel(el) { UI.tab[el.dataset.k] = el.value; render(); },
  rf(el) { UI.rf = el.value; render(); },
  bk(el) { const k = el.dataset.k; UI.bk.name = $('#bkname') ? $('#bkname').value : ''; UI.bk[k] = k === 'major' ? !!el.value : k === 'region' ? el.value : +el.value; render(); },
  showcap(el) { P().shows[+el.dataset.k].cap = +el.value; render(); },
  oft(el) { const w = G.w[UI.ofw]; const p = el.value === 'ppa'; $('#ofask').textContent = p ? money(askPPA(w, G.player)) + ' per appearance' : money(askSalary(w, G.player)) + ' / yr'; $('#ofs').value = p ? askPPA(w, G.player) : askSalary(w, G.player); $('#ofs').step = p ? 0.01 : 5; },
  mt(el) { const s = G.cards[UI.p][UI.sel]; s.mt = el.value; fitSides(s); render(); },
  slot(el) { const s = G.cards[UI.p][UI.sel]; s.sides[+el.dataset.k][+el.dataset.j] = el.value; render(); },
  team(el) { const s = G.cards[UI.p][UI.sel]; const t = G.teams[el.value]; if (t) { const k = +el.dataset.k; s.sides[k][0] = t.m[0]; s.sides[k][1] = t.m[1]; } render(); },
  winner(el) { G.cards[UI.p][UI.sel].winner = +el.value; render(); },
  finish(el) { G.cards[UI.p][UI.sel].finish = el.value; render(); },
  title(el) { G.cards[UI.p][UI.sel].title = el.value; render(); },
  time(el) { G.cards[UI.p][UI.sel].time = clamp(+el.value || 1, 1, 90); render(); },
  a(el) { G.cards[UI.p][UI.sel].a = el.value; render(); },
  b(el) { G.cards[UI.p][UI.sel].b = el.value; render(); }
};
document.addEventListener('click', e => {
  const a = e.target.closest('[data-act]');
  if (a && !a.disabled) { e.stopPropagation(); A[a.dataset.act] && A[a.dataset.act](a.dataset.arg, a); return; }
  const g = e.target.closest('[data-go]');
  if (g) { const [s, p] = g.dataset.go.split(':'); if (['planner', 'company'].includes(s) && !p) go(s, s === 'company' ? G.player : null); else go(s, p); return; }
  if (e.target.id === 'modal') closeModal();
});
document.addEventListener('change', e => {
  const el = e.target.closest('[data-ch]'); if (el && CH[el.dataset.ch]) { CH[el.dataset.ch](el); return; }
  if (e.target.id === 'search') { const w = Object.values(G.w).find(x => x.name.toLowerCase() === e.target.value.toLowerCase()); if (w) go('profile', w.id); }
  if ((e.target.id === 'picdir' || e.target.id === 'piczip') && e.target.files.length) {
    const msg = t => { const m = document.getElementById('picmsg') || document.getElementById('spicmsg'); if (m) m.textContent = t; };
    msg('Importing…');
    const job = e.target.id === 'picdir' ? importPicFolder(e.target.files, (d, n) => msg(`Imported ${d} of ${n}…`)) : importPicZip(e.target.files[0], (d, n, t) => msg(t || `Imported ${d} of ${n}…`));
    job.then(n => { msg(`Done — ${n} new images.`); toast(`${n} pictures imported`); if (G) render(); }, err => msg('Could not read those files: ' + err));
    return;
  }
  if (e.target.id === 'ifile' && e.target.files[0]) { e.target.files[0].text().then(t => { $('#iport').value = t; A.import(); }); }
});
document.addEventListener('keydown', e => {
  if (e.key === 'Enter' && e.target.id === 'search') { const q = e.target.value.toLowerCase(); const w = Object.values(G.w).find(x => x.name.toLowerCase().includes(q)); if (w) go('profile', w.id); }
  if (e.key === 'Escape') closeModal();
});
window.__sc = { A, UI, render, go };
// Android hardware back button (Capacitor App plugin, if present)
try {
  const App = window.Capacitor && window.Capacitor.Plugins && window.Capacitor.Plugins.App;
  if (App) App.addListener('backButton', () => { if (document.getElementById('modal') && document.getElementById('modal').classList.contains('on')) return closeModal(); if (G && UI.back.length) A.back(); else App.minimizeApp ? App.minimizeApp() : App.exitApp(); });
} catch (e) { }
document.body.innerHTML = '<div class="start"><h1>THE <span>SQUARED</span> CIRCLE</h1><div class="muted" id="ld">Loading the wrestling world…</div></div>';
Promise.all([loadWorld(n => { const e = document.getElementById('ld'); if (e) e.textContent = `Loading the wrestling world… ${(n / 1048576).toFixed(1)} MB`; }), loadStoredPics()]).then(() => startScreen());
// (the UI block continues in ui-booking.js, which closes it)
