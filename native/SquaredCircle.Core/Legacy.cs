// A living world: yearly stats, match of the year, retirements, legends, comebacks, school classes,
// end-of-year awards, the Hall of Fame and the dirt sheet. Ported from src/legacy.js.
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static partial class Sim
{
    // ---------- yearly stats ----------
    public static void yStat(Wrestler w, double r, string res, Segment s)
    {
        var y = w.ys ??= new YStat { p0 = w.pop };
        if (s.type != "match") { y.seg++; return; }
        y.m++; y.rs += r; if (res == "W") y.w++; else if (res == "L") y.l++;
        if (r > y.best) y.best = r;
    }
    public static void recordMatch(Segment s, double r, Ev ev, string text)
    {
        if (s.type != "match" || r < 70) return;
        int yr = yearOf(G.day);
        G.moty.Add(new Moty { r = Math.Round(r), t = text, ev = ev.name, co = ev.co, day = G.day, ids = s.sides.Select(sd => new List<string>(sd)).ToList(), y = yr, mt = s.mt });
        var L = G.moty.OrderByDescending(m => m.r).ToList();
        G.moty = L.Where(m => m.y == yr).Take(15).Concat(L.Where(m => m.y != yr && m.y >= yr - 10)).Take(60).ToList();
    }

    // ---------- retirements ----------
    public static int retAgeOf(Wrestler w) { if (w.ra == 0) w.ra = w.g == "F" ? rint(34, 44) : rint(38, 50); return w.ra; }
    public static double retireChance(Wrestler w)
    {
        int ra = retAgeOf(w), a = w.age;
        double p = a >= ra ? 0.3 + 0.12 * (a - ra) : a >= ra - 3 ? 0.05 : a >= 33 ? 0.006 : 0.001;
        if (w.pop >= 70) p *= 0.6; if (overall(w) < 8) p *= 1.5; if (w.mor < 25) p *= 1.4; if (w.occ) p *= 0.7;
        return Math.Min(0.95, p);
    }
    public static void announceRetirement(Wrestler w, string why = "age")
    {
        if (w.retiring.HasValue) return;
        int weeks = w.pop >= 60 && w.co != "FA" ? rint(8, 30) : w.co != "FA" ? rint(2, 8) : 0;
        w.retiring = G.day + weeks * 7; w.retWhy = why;
        if (weeks == 0) { retire(w); return; }
        G.cos.TryGetValue(w.co, out var c);
        if (w.pop >= 45 || w.co == G.player) news($"{w.name} has announced {(w.g == "F" ? "her" : "his")} retirement — {(weeks >= 8 ? "a farewell run begins now" : "the last match is coming soon")}{(c != null ? $" ({c.shortName})" : "")}.", w.co);
        if (w.co == G.player)
        {
            G.inbox.Insert(0, new Mail { id = nid("m"), day = G.day, from = w.name, subj = "I’m going to retire", wid = w.id, stay = w.id,
                body = $"I've thought about it a lot. My body is telling me it's time — I'd like my last match to be in about {weeks} week{(weeks == 1 ? "" : "s")}.\n\nGive me a send-off worth remembering. If you really want me to stay, we can talk — but it would take a better deal." });
        }
    }
    public static void retire(Wrestler w)
    {
        if (!G.w.ContainsKey(w.id)) return;
        foreach (var t in G.titles.Values) if (t.holder.Contains(w.id)) vacate(t);
        foreach (var k in G.teams.Where(kv => kv.Value.m.Contains(w.id)).Select(kv => kv.Key).ToList()) G.teams.Remove(k);
        G.feuds = G.feuds.Where(f => f.a != w.id && f.b != w.id).ToList();
        foreach (var st in G.stables.Values) st.m.Remove(w.id);
        foreach (var k in G.cards.Keys.ToList()) G.cards[k] = G.cards[k].Where(sg => !segIds(sg).Contains(w.id)).ToList();
        foreach (var x in G.w.Values) if (x.mgr == w.id) x.mgr = null;
        w.ret = new RetInfo { day = G.day, co = w.co, age = w.age, why = w.retWhy ?? "age", peak = Math.Max(w.peak, w.pop) };
        if (w.co == G.player) mail("Talent Relations", $"{w.name} has retired", $"{w.name} has wrestled their last match and retired{(w.retWhy == "injury" ? " after a career-ending injury" : "")}. They'll be remembered in the Hall of Fame discussions for years to come.", go: "history");
        if (w.pop >= 40 || w.co == G.player) news($"{w.name} has retired from in-ring competition{(w.retWhy == "injury" ? " due to injury" : "")}.", w.co == "FA" ? null : w.co);
        w.co = "RET"; w.alt = new(); w.retiring = null; w.br = 0;
        G.ret[w.id] = w; G.w.Remove(w.id); touch();
    }
    public static void careerInjury(Wrestler w, int days)
    {
        if (days >= 180 && w.age >= 33 && rand() < 0.25 + (w.age - 33) * 0.03) { w.retWhy = "injury"; announceRetirement(w, "injury"); if (w.retiring.HasValue) w.retiring = G.day + 7; }
    }
    static void retirementWeekly() { foreach (var w in G.w.Values.ToList()) if (w.retiring.HasValue && G.day >= w.retiring) retire(w); }
    static void retirementYearly() { foreach (var w in G.w.Values.ToList()) { if (w.retiring.HasValue || w.nw || w.gen) continue; if (w.age >= 30 && rand() < retireChance(w)) announceRetirement(w, "age"); } }

    // ---------- legends ----------
    public static bool isHof(string n) => G.hof.Any(h => h.n == n);
    static void legendsYearly()
    {
        foreach (var w in G.ret.Values)
        {
            w.age++;
            if (w.dead.HasValue || !G.deaths) continue;
            if (w.age >= 68 && rand() < (w.age - 65) * 0.008)
            {
                w.dead = G.day;
                if ((w.ret != null && w.ret.peak >= 55) || isHof(w.name)) news($"In memoriam: {w.name} has passed away at the age of {w.age}. Tributes are pouring in from across the industry.", null);
            }
        }
        foreach (var w in G.ret.Values.ToList())
        {
            if (w.dead.HasValue || w.age > 52 || w.ret == null || G.day - w.ret.day < 300 || w.ret.peak < 45 || w.ret.why == "injury") continue;
            if (rand() < 0.06) comeback(w, null, 0);
        }
    }
    public static void comeback(Wrestler w, string co, double sal)
    {
        G.ret.Remove(w.id); G.w[w.id] = w; w.co = "FA"; w.alt = new(); w.occ = true; w.inj = 0; w.cond = 100; w.mor = 80; w.last = G.day; w.ra = w.age + rint(2, 5); w.comeback = G.day;
        foreach (var r in RK) w.rp[r] = Math.Max(w.rp[r], Math.Min(100, w.rp[r] * 1.1));
        syncW(w); touch();
        if (co != null) sign(w, co, sal, 52, true);
        news($"{w.name} is coming out of retirement{(co != null ? $" to work for {G.cos[co].shortName}" : "")}!", co);
    }
    public static double comebackChance(Wrestler w, Company c)
    {
        if (w.dead.HasValue || w.age > 62 || (w.ret != null && w.ret.why == "injury" && G.day - w.ret.day < 700)) return 0;
        return clamp(0.55 - Math.Max(0, w.age - 45) * 0.03 + (sizeIdx(c) - 3) * 0.06 + ((w.ret != null && G.day - w.ret.day > 365) ? 0.1 : -0.1), 0.02, 0.85);
    }

    // ---------- school classes ----------
    public record School(string n, string r, int q, string g);
    public static List<School> Schools = new();
    static void schoolClass()
    {
        int yr = yearOf(G.day); var all = new List<Wrestler>();
        var LOCAL = new Dictionary<string, int> { ["NA"] = 10, ["UK"] = 7, ["EU"] = 10, ["JP"] = 12, ["MX"] = 12, ["OZ"] = 5 };
        var bySchool = Schools.Select(sc => (sc, n0: (int)clamp(Math.Round(rnd(0, 2) + sc.q / 35.0), 1, 4)))
            .Concat(RK.Select(r => (sc: new School($"{REGIONS[r]} local schools", r, 38, "X"), n0: (int)Math.Round(LOCAL[r] * rnd(0.7, 1.3))))).ToList();
        foreach (var (sc, n) in bySchool)
        {
            int got = 0;
            for (int i = 0; i < n * 3 && got < n; i++)
            {
                var w = genProspect(sc.r); if (w == null) continue;
                if (sc.g != "X" && w.g != sc.g) { G.w.Remove(w.id); continue; }
                w.age = rint(19, 25); w.school = sc.n; w.deb = yr; w.rookie = yr;
                double bse = 4 + sc.q / 18.0;
                foreach (var k in ALLATTR) w.a[k] = (int)clamp(Math.Round(bse + rnd(-2.5, 3)), 1, 14);
                w.pot = (int)clamp(Math.Round(overall(w) + rnd(3, 9) + sc.q / 50.0), 7, 19); syncW(w);
                all.Add(w); got++;
            }
        }
        touch();
        var best = all.OrderByDescending(w => w.pot - overall(w)).FirstOrDefault();
        if (all.Count > 0)
        {
            news($"The class of {yr}: {all.Count} new wrestlers have graduated from schools around the world.{(best != null ? $" Scouts are excited about {best.name} ({best.school})." : "")}", null);
            var home = G.cos.TryGetValue(G.player, out var pc) ? pc.home : "NA";
            var mine = all.Where(w => w.home == home).Take(10).Select(w => $"• {w.name}, {w.age} — {w.school}").ToList();
            mail("Scouting Department", $"The class of {yr}", $"{all.Count} trainees have graduated from wrestling schools and are looking for their first bookings.\n\n{(mine.Count > 0 ? string.Join("\n", mine) : "None from your region this year.")}\n\nFind them in Talent Search → Prospects.", go: "talent");
        }
    }

    // ---------- awards ----------
    public static readonly (string k, string label)[] AWARD_CATS = { ("wotym", "Wrestler of the Year"), ("wotyf", "Women's Wrestler of the Year"), ("tag", "Tag Team of the Year"), ("rook", "Rookie of the Year"), ("imp", "Most Improved"), ("match", "Match of the Year"), ("feud", "Feud of the Year"), ("show", "Show of the Year"), ("promo", "Promotion of the Year"), ("booker", "Booker of the Year") };
    static double wScore(Wrestler w)
    {
        var y = w.ys; if (y == null || y.m < 10) return -1;
        int tt = heldBy(w.id).Count(t => t.tier == 1); G.cos.TryGetValue(w.co, out var c);
        return y.rs / y.m + (w.pop - y.p0) * 1.2 + tt * 6 + (y.w - y.l) * 0.3 + (c != null ? power(c) * 0.08 : 0) + w.pop * 0.15;
    }
    static (T x, double s)? best<T>(IEnumerable<T> list, Func<T, double> f)
    {
        (T, double)? b = null; foreach (var x in list) { double s = f(x); if (s > -1 && (b == null || s > b.Value.Item2)) b = (x, s); }
        return b;
    }
    static void giveAwards()
    {
        int yr = yearOf(G.day); if (G.awards.ContainsKey(yr.ToString()) || G.day < G.awStart) return;
        var A = new Dictionary<string, Award>(); var act = G.w.Values.Where(w => w.co != "FA" && !w.nw).ToList();
        Award One(Wrestler w) => new() { ids = new() { w.id }, n = w.name, co = w.co };
        if (best(act.Where(w => w.g == "M"), wScore) is { } w1) A["wotym"] = One(w1.x);
        if (best(act.Where(w => w.g == "F"), wScore) is { } w2) A["wotyf"] = One(w2.x);
        var T = best(G.teams.Values.Where(t => t.m.All(i => G.w.ContainsKey(i))), t =>
        {
            var ws = t.m.Select(i => G.w[i]).ToList(); if (ws.Any(w => w.ys == null || w.ys.m < 8)) return -1;
            return avg(ws.Select(w => w.ys.rs / w.ys.m)) + avg(ws.Select(w => w.pop)) * 0.2 + (G.titles.Values.Any(x => x.tag && x.holder.Count > 0 && x.holder.All(h => t.m.Contains(h))) ? 8 : 0);
        });
        if (T is { } tt) A["tag"] = new Award { ids = new(tt.x.m), n = tt.x.name, co = tt.x.co };
        if (best(act.Where(w => w.rookie >= yr - 1 || w.deb >= yr - 1), w => w.ys != null && w.ys.m >= 6 ? w.ys.rs / w.ys.m + (w.pop - w.ys.p0) * 2 : -1) is { } rk) A["rook"] = One(rk.x);
        if (best(act, w => w.devY > 0 ? w.devY * 3 + (w.pop - (w.ys?.p0 ?? w.pop)) : -1) is { } im) A["imp"] = One(im.x);
        var M = G.moty.FirstOrDefault(m => m.y == yr);
        if (M != null) A["match"] = M.ids.Count > 4 || M.ids.Sum(x => x.Count) > 6 ? new Award { n = $"{(MT.TryGetValue(M.mt ?? "", out var mt) ? mt.label : "Multi-man match")} — {M.ev}", co = M.co, detail = $"rated {M.r}" }
            : new Award { ids = M.ids.SelectMany(x => x).ToList(), n = string.Join(" vs ", M.ids.Select(names)), co = M.co, detail = $"{M.ev} · rated {M.r}" };
        var F = G.fotY.Where(f => f.y == yr).OrderByDescending(f => f.s).FirstOrDefault(); if (F != null) A["feud"] = new Award { ids = new() { F.a, F.b }, n = $"{F.an} vs {F.bn}", co = F.co };
        var S2 = G.results.Values.Where(r => r.day >= G.day - 364 && r.overall > 0).OrderByDescending(r => r.overall).FirstOrDefault(); if (S2 != null) A["show"] = new Award { n = S2.name, co = S2.co, detail = f0(S2.overall) };
        if (best(G.cos.Values, c => c.ratings.Count >= 6 ? avg(c.ratings) + (c.pop - (c.pop0 < 0 ? c.pop : c.pop0)) * 2 + power(c) * 0.1 : -1) is { } pr) A["promo"] = new Award { n = pr.x.name, co = pr.x.id };
        if (best(G.cos.Values, c => c.ratings.Count >= 8 ? avg(c.ratings) + Math.Min(10, power(c) / 10) : -1) is { } bk) A["booker"] = new Award { n = bk.x.id == G.player ? G.booker : $"{bk.x.shortName} creative team", co = bk.x.id, player = bk.x.id == G.player };
        G.awards[yr.ToString()] = A;
        foreach (var (k, label) in AWARD_CATS)
        {
            if (!A.TryGetValue(k, out var a) || a.ids == null) continue;
            foreach (var i in a.ids) { var w = W(i); if (w == null) continue; popAdj(w, 2.5, new Ev { region = G.cos.TryGetValue(w.co, out var wc) ? wc.home : w.home, co = w.co, kind = "PPV" }); w.mor = clamp(w.mor + 10, 0, 100); w.awards.Add($"{yr} {label}"); }
        }
        string N(string k) => A.TryGetValue(k, out var a) ? a.n : "—";
        news($"{yr} awards: Wrestler of the Year {N("wotym")}; Women's Wrestler of the Year {N("wotyf")}; Match of the Year {N("match")}; Promotion of the Year {N("promo")}.", null);
        var lines = string.Join("\n", AWARD_CATS.Select(x => $"{x.label}: {(A.TryGetValue(x.k, out var a) ? a.n + (a.co != null && G.cos.ContainsKey(a.co) ? $" ({G.cos[a.co].shortName})" : "") : "—")}"));
        mail("Awards Committee", $"The {yr} end-of-year awards", $"{lines}\n\n{(A.Values.Any(a => a.co == G.player) ? "Congratulations — your promotion is among this year’s winners." : "Better luck next year.")}", go: "history");
        foreach (var w in G.w.Values) { w.ys = new YStat { p0 = w.pop }; w.devY = 0; }
        foreach (var c in G.cos.Values) c.pop0 = c.pop;
    }

    // ---------- Hall of Fame ----------
    public record EoyRow(int y, string wotym, string wotyf);
    public static List<EoyRow> HistEoy = new();
    public static (int n, int top) titleReignsByName(string name)
    {
        int n = 0, top = 0;
        foreach (var t in G.titles.Values)
        {
            int cnt = (t.lin?.Count(r => r.n.Split(" & ").Contains(name)) ?? 0) + t.reigns.Count(r => (r.n != "" ? r.n : names(r.h)).Split(" & ").Contains(name));
            n += cnt; if (t.tier == 1) top += cnt;
        }
        return (n, top);
    }
    public static double legacyScore(Wrestler w)
    {
        var tr = titleReignsByName(w.name);
        int aw = w.awards.Count + HistEoy.Count(a => a.wotym == w.name || a.wotyf == w.name) * 2;
        double peak = new[] { w.ret?.peak ?? 0, w.pop }.Concat(w.rp.Values).Max();
        int career = w.deb > 0 ? Math.Min(30, yearOf(G.day) - w.deb) : 12;
        return peak * 0.9 + tr.top * 5 + tr.n * 1.2 + aw * 8 + career * 0.6;
    }
    static void hofInduct()
    {
        int yr = yearOf(G.day); if (G.hof.Any(h => h.y == yr && h.game)) return;
        var cands = G.ret.Values.Where(w => !isHof(w.name) && (w.ret == null || G.day - w.ret.day > 300 || w.ret.day < 0)).Select(w => (w, s: legacyScore(w))).OrderByDescending(x => x.s).ToList();
        var pk = cands.Where(x => x.s >= 70).Take(rint(3, 5)).ToList();
        if (pk.Count == 0) return;
        foreach (var (w, sc) in pk) G.hof.Add(new Hof { n = w.name, id = w.id, y = yr, game = true, score = (int)Math.Round(sc), dead = w.dead.HasValue });
        news($"Hall of Fame class of {yr}: {string.Join(", ", pk.Select(x => x.w.name + (x.w.dead.HasValue ? " (posthumous)" : "")))}.", null);
        mail("Hall of Fame", $"Class of {yr} announced", $"This year's inductees:\n\n{string.Join("\n", pk.Select(x => $"• {x.w.name}{(x.w.dead.HasValue ? " (posthumous)" : "")}"))}", go: "history");
    }

    // ---------- dirt sheet ----------
    static void dirt(string kind, string text, string co) { G.dirt.Insert(0, new Dirt { day = G.day, kind = kind, text = text, co = co }); if (G.dirt.Count > 300) G.dirt.RemoveRange(300, G.dirt.Count - 300); }
    static void dirtWeekly()
    {
        var wk = G.results.Values.Where(r => r.day > G.day - 7 && r.overall > 0 && G.cos.ContainsKey(r.co)).OrderByDescending(r => r.overall).ToList();
        var big = wk.Where(r => power(G.cos[r.co]) >= 25).Take(5).ToList();
        if (big.Count > 0) dirt("ratings", $"Ratings round-up: {string.Join(" · ", big.Select(r => $"{evLabel(G.cos[r.co], r.name)} {f0(r.overall)}"))}.", null);
        var others = G.w.Values.Where(w => w.co != "FA" && w.co != G.player && !w.nw && G.cos.ContainsKey(w.co)).ToList();
        foreach (var w in others.Where(w => w.wk > 0 && w.wk <= 8 && w.pop >= 45 && !w.ppa && rand() < 0.35).OrderByDescending(w => w.pop).Take(2).ToList())
        {
            var sl = G.cos.Values.Where(c => c.id != w.co && c.money > 50 && power(c) >= power(G.cos[w.co]) * 0.85 && power(c) >= w.pop * 0.5).OrderByDescending(power).ToList();
            var suitor = sl.Count > 0 ? sl[Math.Min(sl.Count - 1, rint(0, 1))] : null;
            dirt("contract", $"{w.name}'s deal with {G.cos[w.co].shortName} runs out in {w.wk} weeks.{(suitor != null ? $" {suitor.shortName} is said to be interested." : " No word yet on a new contract.")}", w.co);
        }
        foreach (var w in others.Where(w => w.mor < 30 && w.pop >= 40 && rand() < 0.25).OrderByDescending(w => w.pop).Take(1).ToList())
        {
            var worst = w.moc?.OrderBy(x => x.Value).FirstOrDefault();
            dirt("backstage", $"Sources say {w.name} is frustrated in {G.cos[w.co].shortName}{(worst.HasValue && worst.Value.Key != null ? $", mostly over {MORC[worst.Value.Key].ToLower()}" : "")}.", w.co);
        }
        foreach (var w in others.Where(w => !w.retiring.HasValue && w.age >= retAgeOf(w) - 1 && w.pop >= 45 && rand() < 0.08).Take(1).ToList())
            dirt("rumour", $"There's talk that {w.name} ({w.age}) is thinking about hanging up the boots.", w.co);
        foreach (var w in others.Where(w => w.inj >= 28 && w.pop >= 45 && !(w.injNews > G.day - 90) && rand() < 0.5).Take(2).ToList())
        { w.injNews = G.day; dirt("injury", $"{w.name} ({G.cos[w.co].shortName}) is expected to be out for around {Math.Round(w.inj / 7.0)} weeks.", w.co); }
        var co = pick(G.cos.Values.Where(c => c.id != G.player && power(c) >= 20).ToList());
        if (co != null && rand() < 0.3)
        {
            var ros = roster(co.id).Where(w => w.co == co.id).ToList(); double m = ros.Count > 0 ? avg(ros.Select(w => w.mor)) : 60;
            dirt("backstage", m < 50 ? $"Morale in the {co.shortName} locker room is said to be low right now." : m > 68 ? $"Word is the {co.shortName} locker room is in a good place — people are happy with the direction." : $"Things are steady backstage in {co.shortName}.", co.id);
        }
    }

    // ---------- hooks ----------
    static void legacyWeekly()
    {
        int wk = G.day / 7; var d = dateOf(G.day); int mo = d.Month, dd = d.Day;
        retirementWeekly(); dirtWeekly();
        foreach (var w in G.w.Values) if (w.pop > w.peak) w.peak = w.pop;
        if (wk % 52 == 4) { retirementYearly(); legendsYearly(); }
        if (mo == 6 && dd <= 7) schoolClass();
        if (mo == 12 && dd >= 22 && dd <= 28) giveAwards();
        if (mo == 3 && dd >= 22 && dd <= 28) hofInduct();
    }
    public static void legacyInit()
    {
        G.awStart = G.day + 200;
        foreach (var c in G.cos.Values) c.pop0 = c.pop;
        foreach (var w in G.w.Values)
        {
            w.ys ??= new YStat { p0 = w.pop }; if (w.peak <= 0) w.peak = w.pop;
            // veterans already past their retirement age wind down over the next few years, not all at once
            if (!w.nw && w.age >= retAgeOf(w)) w.ra = w.age + rint(1, 6);
        }
        touch();
    }
}
