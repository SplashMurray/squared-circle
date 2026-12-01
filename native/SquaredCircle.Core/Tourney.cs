// Tournaments: annual and one-off brackets, round-robin leagues, rumbles, ladder matches and gauntlets.
// Ported from the tournament section of src/booking.js.
using System.Text.RegularExpressions;
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static partial class Sim
{
    public static readonly Dictionary<string, string> TKIND = new() { ["rumble"] = "Rumble", ["ladder"] = "Ladder match", ["gauntlet"] = "Gauntlet", ["bracket"] = "Knockout", ["league"] = "Round-robin league" };
    static bool isMultiKind(string k) => k is "rumble" or "ladder" or "gauntlet";
    public static int tourLead(TDef d) => isMultiKind(d.kind) ? 21 : d.kind == "league" ? 42 : d.name.Contains("16") ? 42 : 28;

    public static Ev findFinal(TDef def, int from)
    {
        if (def.finalId != null) return findEvent(def.finalId);
        int d0 = from; for (int k = 0; k < 400 && dateOf(d0).Month != def.month; k++) d0++;
        var evs = new List<Ev>(); for (int d = d0; d < d0 + 31 && dateOf(d).Month == def.month; d++) evs.AddRange(eventsOn(def.co, d));
        if (evs.Count == 0) return null;
        string sh = (G.cos[def.co].shortName ?? "").ToLowerInvariant();
        var words = Regex.Split((string.IsNullOrEmpty(def.card) ? def.name : def.card).ToLowerInvariant(), "[^a-z0-9]+").Where(x => x.Length > 2 && x != sh).ToList();
        int score(Ev e) => words.Count(x => e.name.ToLowerInvariant().Contains(x));
        var best = evs.OrderByDescending(score).ThenByDescending(e => e.kind == "PPV" ? 1 : 0).ThenByDescending(e => e.day).First();
        if (score(best) > 0 || string.IsNullOrEmpty(def.card)) return best;
        // the promotion has no matching show: add the tournament's own final late in the month
        var c = G.cos[def.co]; int dd = d0; while (dateOf(dd + 1).Month == def.month) dd++;
        int want = c.ppv?.dow ?? 0; while (dow(dd) != want && dd > d0) dd--;
        while (eventsOn(def.co, dd).Count > 0 && dd > d0) dd--;
        if (eventsOn(def.co, dd).Count > 0) return best;
        int cap = new[] { c.ppv?.cap ?? 0, 300 }.Concat(c.shows.Select(s => s.cap * 2)).Max();
        string nm = Regex.Replace(def.card, "[^A-Za-z0-9 ]", "");
        var e = new CustomEvent { id = $"{def.co}-{dd}-{nm}", co = def.co, day = dd, name = def.card, kind = "PPV", cap = cap, len = 180, region = c.home, major = true, special = true };
        G.custom.Add(e);
        if (def.co == G.player) mail("Head of Creative", $"{def.card} added to your schedule", $"{def.card} — the final of the {def.name} — has been added to your calendar on {fmtDate(dd)}.", go: "schedule");
        return findEvent(e.id) ?? best;
    }

    public static List<List<string>> tourEntrants(TDef def, string co)
    {
        var pool = active(co).Where(w => !w.nw && w.co == co && (def.div == "F" ? w.g == "F" : w.g == "M")).ToList();
        if (def.flag == "junior") pool = pool.Where(w => w.a["aerial"] >= w.a["power"]).ToList();
        if (def.flag == "rookie") pool = pool.Where(w => w.age <= 27).ToList();
        if (def.flag == "deathmatch") pool = pool.Where(w => w.a["tough"] >= 11 || w.a["brawl"] >= 13).ToList();
        if (def.kind is "rumble" or "ladder") { var T = topTitle(co, def.div); if (T != null) pool = pool.Where(w => !T.holder.Contains(w.id)).ToList(); }
        pool = pool.OrderByDescending(w => w.pop + PUSH[pushOf(w, co)].win / 2.0).ToList();
        if (def.tag)
        {
            var outL = new List<List<string>>(); var used = new HashSet<string>(); var ids = pool.Select(w => w.id).ToHashSet();
            foreach (var t in G.teams.Values.Where(t => t.co == co && t.m.All(ids.Contains))) { if (t.m.Any(used.Contains)) continue; outL.Add(new(t.m)); foreach (var m in t.m) used.Add(m); }
            var rest = pool.Where(w => !used.Contains(w.id)).ToList();
            for (int i = 0; i + 1 < rest.Count; i += 2) outL.Add(new() { rest[i].id, rest[i + 1].id });
            return outL;
        }
        return pool.Select(w => new List<string> { w.id }).ToList();
    }

    public static string roundName(int k) => k == 2 ? "Final" : k == 4 ? "Semi-final" : k == 8 ? "Quarter-final" : "Round of " + k;

    public static TInst startTour(TDef def, Ev fin)
    {
        string co = def.co; var ent = tourEntrants(def, co);
        int want = def.size > 0 ? def.size : def.kind == "rumble" ? Math.Min(30, Math.Max(10, (int)(ent.Count * 0.6))) : def.kind == "ladder" ? 6 : def.kind == "gauntlet" ? 8
            : def.kind == "league" ? (int)clamp(Math.Floor(ent.Count * 0.4 / 2) * 2, 8, 20) : (def.name.Contains("16") && ent.Count >= 16 ? 16 : 8);
        int take = def.kind == "bracket" ? (ent.Count >= want ? want : ent.Count >= 8 ? 8 : 4) : want;
        ent = ent.Take(take).ToList();
        if (ent.Count < (def.kind == "rumble" ? 6 : 4)) { def.skip = fin.day; return null; }
        var inst = new TInst { id = nid("tr"), def = def.id, co = co, name = def.name, kind = def.kind, tag = def.tag, year = yearOf(fin.day), finalId = fin.id, finalDay = fin.day, finalName = fin.name, entrants = ent, start = G.day };
        void M(List<List<string>> sides, string round, bool final = false, int block = -1) => inst.matches.Add(new TMatch { id = "m" + (++inst.n), sides = sides.Select(x => new List<string>(x)).ToList(), round = round, final = final, block = block });
        if (isMultiKind(def.kind)) M(ent, "Final", true);
        else if (def.kind == "bracket") { int k = ent.Count; for (int i = 0; i < k / 2; i++) M(new() { ent[i], ent[k - 1 - i] }, roundName(k), k == 2); }
        else
        {
            var blocks = new[] { new List<List<string>>(), new List<List<string>>() };
            for (int i = 0; i < ent.Count; i++) blocks[(i % 4 == 0 || i % 4 == 3) ? 0 : 1].Add(ent[i]);
            inst.blocks = blocks.Select(b => b.Select(e => string.Join("+", e)).ToList()).ToList();
            for (int bi = 0; bi < 2; bi++) { var b = blocks[bi]; for (int i = 0; i < b.Count; i++) for (int j = i + 1; j < b.Count; j++) M(new() { b[i], b[j] }, "Block " + "AB"[bi], false, bi); }
            inst.matches = inst.matches.Shuffle();
        }
        G.tinst[inst.id] = inst;
        var c = G.cos[co];
        if (c.pop >= 35 || co == G.player) news($"{c.shortName} announced the {inst.year} {def.name}: {ent.Count} {(def.tag ? "teams" : "entrants")}, final at {fin.name} ({fmtDate(fin.day, false)}).", co);
        if (co == G.player) mail("Head of Creative", $"{def.name} {inst.year} is under way", $"The {def.name} ({TKIND[def.kind].ToLower()}) has {ent.Count} {(def.tag ? "teams" : "entrants")}. The final is at {fin.name} on {fmtDate(fin.day)}.\n\n{(def.kind is "bracket" or "league" ? "Book the tournament matches on your shows from the Show Planner (they're listed under Tournament matches). Anything not booked by the final is decided off-air." : "Add it to the card of " + fin.name + " from the Show Planner.")}", go: "tourneys");
        return inst;
    }

    public record Due(TInst inst, TMatch m);
    public static List<Due> tourDue(Ev ev)
    {
        var outL = new List<Due>();
        foreach (var inst in G.tinst.Values)
        {
            if (inst.co != ev.co || inst.status != "running" || ev.day > inst.finalDay) continue;
            foreach (var m in inst.matches)
            {
                if (m.done || (m.final && ev.id != inst.finalId)) continue;
                bool ok(List<string> sd) => sd.All(i => W(i) is Wrestler w && w.inj <= 0 && inRoster(w, ev.co));
                if (m.sides.Count > 2) { var keep = m.sides.Where(ok).ToList(); if (keep.Count >= 3 && keep.Count < m.sides.Count) m.sides = keep; }
                if (!m.sides.All(ok)) continue;
                outL.Add(new Due(inst, m));
            }
        }
        return outL;
    }
    public static Segment tourSeg(TInst inst, TMatch m)
    {
        G.tdefs.TryGetValue(inst.def, out var def); int n = m.sides.Count;
        string mt = inst.kind == "rumble" ? "rumble" : inst.kind == "gauntlet" ? "br" : inst.kind == "ladder" ? "multi" : inst.tag ? "tag" : "singles";
        string stip = inst.kind == "ladder" ? "ladder" : def?.flag == "deathmatch" ? "hardcore" : "none";
        int time = mt == "rumble" ? (n >= 25 ? 55 : 35) : mt == "br" ? 25 : mt == "multi" ? 20 : m.final ? 22 : rint(10, 16);
        return new Segment { type = "match", mt = mt, stip = stip, sides = m.sides.Select(x => new List<string>(x)).ToList(), finish = "clean", winner = 0, title = "", time = time, tref = new TRef { tid = inst.id, mid = m.id, final = m.final } };
    }
    public static double repeatPen(IEnumerable<string> ids, TInst inst)
    {
        if (inst == null || !G.tdefs.TryGetValue(inst.def, out var def) || def.hist.Count == 0) return 0;
        var h = def.hist.Skip(Math.Max(0, def.hist.Count - 3)).Reverse().ToList(); double p = 0; var pen = new[] { 16, 9, 5 };
        for (int k = 0; k < h.Count; k++) if (ids.Any(i => h[k].ids.Contains(i))) p += pen[k];
        return p;
    }
    public static double tourScore(IEnumerable<string> ids, string co, TInst inst) => avg(ids.Select(i => W(i) is Wrestler w ? w.pop + w.mom * 0.5 + PUSH[pushOf(w, co)].win : 0)) - repeatPen(ids, inst);
    public static void tourResult(string tid, string mid, int winner, double r)
    {
        if (!G.tinst.TryGetValue(tid, out var inst)) return; var m = inst.matches.FirstOrDefault(x => x.id == mid); if (m == null || m.done) return;
        if (winner < 0 && inst.kind != "league") winner = rand() < 0.5 ? 0 : 1;
        m.done = true; m.winner = winner; m.r = r;
        advanceTour(inst);
    }
    static void autoSim(TInst inst, TMatch m)
    {
        var sc = m.sides.Select(sd => tourScore(sd, inst.co, inst) + rnd(0, 25)).ToList(); int win = sc.IndexOf(sc.Max());
        for (int k = 0; k < m.sides.Count; k++) foreach (var i in m.sides[k]) if (W(i) is Wrestler w) { if (k == win) w.rec.w++; else w.rec.l++; }
        m.done = true; m.winner = win; m.r = rint(40, 60); m.offair = true;
        advanceTour(inst);
    }
    static void advanceTour(TInst inst)
    {
        var live = inst.matches.Where(m => !m.done).ToList();
        if (inst.kind == "bracket")
        {
            string lastRound = inst.matches[^1].round; var cur = inst.matches.Where(m => m.round == lastRound).ToList();
            if (cur.All(m => m.done))
            {
                if (cur.Count == 1 && cur[0].final) { finishTour(inst, cur[0]); return; }
                var ws = cur.Select(m => m.sides[m.winner]).ToList(); int k = ws.Count;
                for (int i = 0; i < k / 2; i++) inst.matches.Add(new TMatch { id = "m" + (++inst.n), sides = new() { ws[2 * i], ws[2 * i + 1] }, round = roundName(k), final = k == 2 });
            }
        }
        else if (inst.kind == "league")
        {
            var fin = inst.matches.FirstOrDefault(m => m.final);
            if (fin != null && fin.done) { finishTour(inst, fin); return; }
            if (fin == null && live.Count == 0)
            {
                var sides = Enumerable.Range(0, inst.blocks.Count).Select(bi => standings(inst, bi)).Where(s => s.Count > 0).Select(s => s[0].key.Split('+').ToList()).ToList();
                if (sides.Count < 2) { var s0 = standings(inst, 0); if (s0.Count > 1) sides.Add(s0[1].key.Split('+').ToList()); }
                if (sides.Count < 2) { finishTour(inst, new TMatch { sides = sides, winner = 0 }); return; }
                inst.matches.Add(new TMatch { id = "m" + (++inst.n), sides = sides, round = "Final", final = true });
            }
        }
        else if (live.Count == 0) finishTour(inst, inst.matches[0]);
    }
    public static List<Standing> standings(TInst inst, int bi)
    {
        var pts = inst.blocks[bi].ToDictionary(k => k, k => new Standing { key = k });
        foreach (var m in inst.matches.Where(m => m.block == bi && m.done))
        {
            string a = string.Join("+", m.sides[0]), b = string.Join("+", m.sides[1]);
            if (!pts.ContainsKey(a) || !pts.ContainsKey(b)) continue;
            if (m.winner < 0) { pts[a].p++; pts[b].p++; pts[a].d++; pts[b].d++; }
            else { string w = m.winner == 0 ? a : b, l = m.winner == 0 ? b : a; pts[w].p += 2; pts[w].w++; pts[l].l++; }
        }
        return pts.Values.OrderByDescending(x => x.p).ThenByDescending(x => tourScore(x.key.Split('+'), inst.co, inst)).ToList();
    }
    static void finishTour(TInst inst, TMatch m)
    {
        G.tdefs.TryGetValue(inst.def, out var def); var ws = m.sides[Math.Max(0, m.winner)]; var c = G.cos[inst.co];
        inst.status = "done"; inst.winner = ws;
        if (def != null) { def.hist.Add(new THist { y = inst.year, w = names(ws), ids = new(ws) }); if (def.hist.Count > 30) def.hist.RemoveAt(0); }
        var ev = new Ev { co = inst.co, region = c.home, lvl = maxLvl(c), sc = 1, kind = "PPV" };
        foreach (var i in ws) { var w = W(i); if (w == null) continue; popAdj(w, 2 + (def != null ? def.prestige / 30.0 : 1), ev); w.mom = clamp(w.mom + 12, -50, 50); w.hon.Add($"{inst.name} {inst.year}"); }
        string prize = "";
        if (!inst.tag && def != null && def.flag != "rookie" && def.flag != "junior" && W(ws[0]) is Wrestler w0)
        {
            var T = topTitle(inst.co, w0.g); var T2 = T != null && T.holder.Contains(w0.id) ? topTitle(inst.co, w0.g, T.id) : T;
            if (inst.kind == "ladder" && T2 != null) { w0.@case = T2.id; w0.caseDay = G.day; prize = $" and a guaranteed shot at the {T2.name} whenever they choose to cash in"; }
            else if (T2 != null && !T2.holder.Contains(w0.id)) { T2.contender = w0.id; prize = $" and a shot at the {T2.name}"; }
        }
        string msg = $"{names(ws)} won the {inst.year} {inst.name}{prize}.";
        if (c.pop >= 30 || inst.co == G.player) news(msg, inst.co);
        if (inst.co == G.player) mail("Head of Creative", $"{inst.name} {inst.year}: winner", msg + (m.offair ? "\n\nThe final was decided off-air because it wasn’t on the card." : ""), go: "tourneys");
        foreach (var old in G.tinst.Values.Where(t => t.def == inst.def && t.status == "done").OrderByDescending(t => t.finalDay).Skip(2).ToList()) G.tinst.Remove(old.id);
    }
    public static void tourDaily()
    {
        foreach (var inst in G.tinst.Values.ToList())
        {
            if (inst.status != "running") continue;
            if (G.day >= inst.finalDay) foreach (var m in inst.matches.Where(m => !m.done && !m.final).ToList()) { if (inst.status != "running") break; if (!m.done) autoSim(inst, m); }
            if (inst.status == "running" && G.day > inst.finalDay)
            {
                var f = inst.matches.FirstOrDefault(m => !m.done && m.final);
                if (f != null) autoSim(inst, f); else if (!inst.matches.Any(m => !m.done)) advanceTour(inst);
                if (inst.status == "running" && G.day > inst.finalDay + 1) { var f2 = inst.matches.FirstOrDefault(m => !m.done); if (f2 != null) autoSim(inst, f2); }
            }
        }
    }
    static void tourWeekly()
    {
        foreach (var def in G.tdefs.Values.ToList())
        {
            if (!G.cos.ContainsKey(def.co) || G.tinst.Values.Any(t => t.def == def.id && t.status == "running")) continue;
            var fin = findFinal(def, G.day + 1); if (fin == null || (def.skip >= 0 && def.skip >= fin.day)) continue;
            int yr = yearOf(fin.day);
            if (G.tinst.Values.Any(t => t.def == def.id && (t.finalId == fin.id || t.year == yr)) || def.hist.Any(h => h.y == yr)) continue;
            if (fin.day - G.day <= tourLead(def)) startTour(def, fin);
        }
    }
    public static TInst createTourney(string name, string kind, bool tag, string div, Ev final, bool repeat, int size)
    {
        var id = nid("td");
        G.tdefs[id] = new TDef { id = id, co = G.player, name = name, kind = kind, tag = tag, div = div, month = dateOf(final.day).Month, card = final.name, prestige = 30, finalId = repeat ? null : final.id, size = size, own = true };
        return startTour(G.tdefs[id], final);
    }
    public static void initTourneys(IEnumerable<TDef> list) { foreach (var t in list) { if (!G.cos.ContainsKey(t.co)) continue; t.id = nid("td"); G.tdefs[t.id] = t; } }

    /// <summary>AI cards: tournament matches due tonight (finals become main events).</summary>
    static void aiBookingExtras(Ev ev, List<Segment> segs, Func<Wrestler, bool> free, Action<IEnumerable<Wrestler>> take, Func<List<List<string>>, TInst, int> decide)
    {
        var due = tourDue(ev).OrderByDescending(d => d.m.final ? 1 : 0).ToList();
        int k = ev.kind == "PPV" ? 3 : 2;
        foreach (var (inst, m) in due)
        {
            if (!m.final && k-- <= 0) continue;
            if (m.sides.Count > 2) { var av = m.sides.Where(sd => sd.All(i => free(W(i)))).ToList(); if (av.Count >= Math.Max(3, (int)Math.Ceiling(m.sides.Count * 0.6))) m.sides = av; }
            var ws = m.sides.SelectMany(x => x).Select(W).ToList();
            if (!ws.All(free)) continue;
            var s = tourSeg(inst, m); take(ws); s.winner = decide(s.sides, inst); s.big = m.final; segs.Add(s);
        }
    }
}
