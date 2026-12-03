// Backstage & business: relationships, road agents, development, morale causes, locker-room events,
// dojos, merchandise, sponsors, TV deal multiplier, brand splits. Ported from src/backstage.js.
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static partial class Sim
{
    // ---------- relationships ----------
    static GameState relG; static int relN = -1; static Dictionary<string, List<Rel>> relM;
    public static List<Rel> relsOf(string id)
    {
        if (relG != G || relN != G.rel.Count || relM == null)
        {
            relM = new(); foreach (var r in G.rel) { Add(r.a, r); Add(r.b, r); }
            relG = G; relN = G.rel.Count;
            void Add(string k, Rel r) { if (!relM.TryGetValue(k, out var l)) relM[k] = l = new(); l.Add(r); }
        }
        return relM.TryGetValue(id, out var x) ? x : new();
    }
    public static string relOther(Rel r, string id) => r.a == id ? r.b : r.a;
    public static Rel relBetween(string a, string b) => relsOf(a).FirstOrDefault(r => relOther(r, a) == b);
    public static Rel addRel(string a, string b, int s, string l)
    {
        var r = relBetween(a, b); if (r != null) { r.s = s; r.l = l; return r; }
        var n = new Rel { a = a, b = b, s = s, l = l }; G.rel.Add(n); relM = null; return n;
    }

    // ---------- staff ----------
    public static readonly string[] STAFF_LVL = { "None", "Basic", "Solid", "Excellent", "World-class" };
    static readonly double[] LVL_COST = { 0, 0.4, 1.5, 5, 12 };
    static readonly int[] STAFF_BY_SIZE = { 0, 0, 1, 1, 2, 3, 4 };
    public static double lvlCost(Company c, int l) => r2(LVL_COST[l] * (0.15 + tierOf(c)));
    public static double agentAsk(Staff s, string co) => Math.Max(1, Math.Round((8 + Math.Max(0, s.q - 50) * 3) * (0.08 + 0.92 * coTier(co))));
    public static List<Staff> staffOf(string co) => G.staff.Values.Where(s => s.co == co).ToList();
    public static int agentNeed(string co) => Math.Max(1, (int)Math.Ceiling(roster(co).Count(w => w.co == co) / 12.0));
    public static double agentBonus(string co)
    {
        var ag = staffOf(co).OrderByDescending(s => s.q).ToList(); int need = agentNeed(co);
        bool big = sizeIdx(G.cos[co]) >= 4;
        if (ag.Count == 0) return big ? -1 : 0;
        var top = ag.Take(need).ToList(); double cov = Math.Min(1, (double)ag.Count / need);
        return r2(cov * (avg(top.Select(s => (double)s.q)) - 50) / 20 - (1 - cov) * (big ? 1 : 0.4));
    }
    public static void hireStaff(Staff s, string co, double sal) { s.co = co; s.sal = sal; s.wk = 104; }

    // ---------- potential & development ----------
    public static int rollPot(Wrestler w)
    {
        double o = overall(w); int a = w.age;
        return (int)clamp(Math.Round(o + (a <= 22 ? rnd(3, 8) : a <= 26 ? rnd(2, 6) : a <= 30 ? rnd(0, 3) : 0)), Math.Round(o), 19);
    }
    static readonly Dictionary<string, string[]> DEV_ATTR = new()
    {
        ["B"] = new[] { "brawl", "tough", "power" }, ["H"] = new[] { "aerial", "athl", "stamina" }, ["T"] = new[] { "tech", "psych", "safety" }, ["P"] = new[] { "power", "tough", "brawl" },
        ["A"] = new[] { "athl", "tech", "aerial" }, ["E"] = new[] { "char", "mic", "acting" }, ["L"] = new[] { "aerial", "athl", "char" }, ["S"] = new[] { "brawl", "tech", "tough" }
    };
    public static void develop(Wrestler w, Company c)
    {
        if (w.nw) return;
        if (w.pot < 0) w.pot = rollPot(w);
        int a = w.age;
        double p = a <= 24 ? 0.12 : a <= 28 ? 0.08 : a <= 32 ? 0.03 : 0.01;
        if (c == null) p *= 0.5; // free agents work the indie circuit: slower, but they still improve
        else p *= 0.6 + 0.15 * c.trainer;
        if (c?.dojo != null && a <= 26) p += Math.Max(c.dojo.q, 30 + 15 * c.trainer) / 1000.0;
        if (c != null && relsOf(w.id).Any(r => r.m && r.b == w.id && G.w.TryGetValue(r.a, out var mt) && inRoster(mt, w.co))) p += 0.03;
        if (G.day - w.last <= 14) p *= 1.2;
        if (overall(w) < w.pot && rand() < p)
        {
            var pref = DEV_ATTR.TryGetValue(w.style, out var pp) ? pp : Array.Empty<string>();
            var cand = pref.Concat(pref).Concat(new[] { "psych", "safety", "char", "mic", "stamina" }).Concat(ALLATTR).Where(k => w.a[k] < 20).ToList();
            var k = pick(cand); if (k != null) { w.a[k]++; w.dev++; w.devY++; }
        }
        if (a >= 35 && rand() < (a - 34) * 0.012 * (c != null && c.trainer >= 3 ? 0.7 : 1)) { var k = pick(new[] { "stamina", "athl", "aerial", "power", "look" }); w.a[k] = (int)clamp(w.a[k] - 1, 1, 20); }
    }

    // ---------- morale ----------
    public static readonly Dictionary<string, string> MORC = new() { ["pay"] = "Pay", ["push"] = "Push", ["use"] = "Air time", ["form"] = "Wins & losses", ["title"] = "Champion", ["locker"] = "Locker room", ["story"] = "Storyline", ["co"] = "Company", ["merch"] = "Merch sales" };
    record MorCtx(string leader, HashSet<string> feud, HashSet<string> topMerch);
    static Dictionary<string, int> moraleCauses(Wrestler w, Dictionary<string, string> ranks, MorCtx ctx)
    {
        string co = w.co; var c = G.cos[co]; var m = new Dictionary<string, int>();
        double ask = w.ppa ? askPPA(w, co) : askSalary(w, co);
        m["pay"] = (int)clamp(Math.Round((w.sal / Math.Max(0.01, ask) - 1) * 25), -12, 6);
        if (!w.nw && ranks.TryGetValue(w.id, out var rk)) { int d = Array.IndexOf(PUSHK, w.push ?? "MC") - Array.IndexOf(PUSHK, rk); m["push"] = d >= 2 ? -12 : d == 1 ? -5 : d <= -1 ? 4 : 0; } else m["push"] = 0;
        int apps = w.hist.Count(h => h.d >= G.day - 28);
        int expect = w.nw || w.occ ? 0 : w.pop >= 60 ? 3 : w.pop >= 30 ? 2 : 1;
        m["use"] = apps == 0 ? (expect > 0 ? (w.pop >= 25 ? -10 : -4) : 0) : apps < expect ? -4 : apps > expect ? 3 : 1;
        if (w.cond < 45) m["use"] -= 3;
        var res = w.hist.Where(h => h.res is "W" or "L").Take(6);
        m["form"] = (int)clamp(Math.Round(res.Sum(h => h.res == "W" ? 1.5 : -1.5)), -8, 8);
        m["title"] = heldBy(w.id).Count > 0 ? 5 : 0;
        double lk = 0; foreach (var r in relsOf(w.id)) { var o = W(relOther(r, w.id)); if (o != null && inRoster(o, co)) lk += r.s > 0 ? r.s * 0.8 : r.s * 1.5; }
        if (ctx.leader != null && ctx.leader != w.id) lk += 2;
        m["locker"] = (int)clamp(Math.Round(lk), -8, 6);
        m["story"] = ctx.feud.Contains(w.id) ? 3 : 0;
        m["co"] = (c.money < 0 ? -5 : 0) + (c.ratings.Count > 0 && avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 6))) >= 68 ? 2 : 0) + (w.pop > c.pop + 25 ? -3 : 0) + (G.owner || co != G.player ? 0 : G.board < 30 ? -2 : 0);
        m["merch"] = ctx.topMerch.Contains(w.id) ? 3 : 0;
        return m;
    }
    public static int morTotal(Dictionary<string, int> m) => m?.Values.Sum() ?? 0;
    static void moraleWeekly()
    {
        foreach (var c in G.cos.Values)
        {
            var ros = roster(c.id).Where(w => w.co == c.id).ToList(); var ranks = pushRanks(c.id);
            var ldr = ros.Where(w => w.rsp >= 15 && w.age >= 30).OrderByDescending(w => w.rsp).ThenByDescending(w => w.pop).FirstOrDefault();
            c.leader = ldr?.id;
            var ctx = new MorCtx(c.leader, G.feuds.Where(f => f.co == c.id).SelectMany(f => new[] { f.a, f.b }).ToHashSet(), ros.Where(w => w.ms > 0).OrderByDescending(w => w.ms).Take(3).Select(w => w.id).ToHashSet());
            foreach (var w in ros)
            {
                var m = moraleCauses(w, ranks, ctx); w.moc = m;
                double target = clamp(58 + morTotal(m), 5, 100);
                w.mor = clamp(w.mor + (target - w.mor) * 0.25, 0, 100);
                w.lowWk = w.mor < 20 ? w.lowWk + 1 : 0;
                if (c.id == G.player && w.lowWk == 6)
                {
                    var worst = m.OrderBy(x => x.Value).First();
                    mail(w.name, "I want my release", $"Things aren't working for me here. The biggest problem is {MORC[worst.Key].ToLower()}. If you can't fix it I'd rather be released — and I won't be signing another deal with you.", wid: w.id);
                }
            }
        }
    }

    // ---------- locker-room events ----------
    static void lockerEvents()
    {
        foreach (var c in G.cos.Values)
        {
            if (rand() > 0.06) continue; string co = c.id;
            var ros = roster(co).Where(w => w.co == co && !w.nw).ToList();
            var hot = G.rel.Where(r => r.s <= -2 && W(r.a)?.co == co && W(r.b)?.co == co).ToList();
            if (hot.Count > 0 && rand() < 0.5)
            {
                var r = pick(hot); var a = W(r.a); var b = W(r.b);
                a.mor = clamp(a.mor - 6, 0, 100); b.mor = clamp(b.mor - 6, 0, 100);
                if (c.pop >= 35 || co == G.player) news($"Backstage: reports of a confrontation between {a.name} and {b.name} at {c.shortName}.", co);
                if (co == G.player) mail("Talent Relations", $"Backstage incident: {a.name} and {b.name}", $"{a.name} and {b.name} had to be separated backstage. There's real heat between them ({r.l.ToLower()}).\n\nBoth are unhappy. Putting them in the ring together can make for a gripping, stiff match — but it keeps the locker room tense.", wid: a.id);
                continue;
            }
            var tm = G.teams.Values.Where(t => t.co == co && t.m.All(i => W(i)?.co == co)).ToList();
            if (tm.Count > 0 && rand() < 0.5) { var t = pick(tm); var r = relBetween(t.m[0], t.m[1]); if (r == null || r.s < 2) addRel(t.m[0], t.m[1], 2, "Friends"); continue; }
            var sad = ros.Where(w => w.mor < 25 && w.pop >= 30).ToList(); var top = ros.Where(w => w.push == "ME").ToList();
            if (sad.Count > 0 && top.Count > 0)
            {
                var a = pick(sad); var b = pick(top);
                if (a.id != b.id && relBetween(a.id, b.id) == null)
                {
                    addRel(a.id, b.id, -2, "Strong dislike");
                    if (co == G.player) mail("Talent Relations", $"Tension: {a.name} and {b.name}", $"{a.name} has been complaining that {b.name} gets everything handed to them. There's real resentment now.", wid: a.id);
                }
            }
        }
    }

    // ---------- match effects ----------
    public static double backstageAdjust(Segment s, Ev ev, double r, List<Wrestler> ws, bool det)
    {
        if (ws.Count == 0) return r;
        r += clamp((avg(ws.Select(w => w.mor)) - 55) / 12, -3, 1.5);
        var c = G.cos[ev.co];
        if (s.type == "match")
        {
            r += c.agentB;
            foreach (var sd in s.sides)
            {
                bool found = false;
                for (int i = 0; i < sd.Count && !found; i++) for (int j = i + 1; j < sd.Count; j++) { var x = relBetween(sd[i], sd[j]); if (x != null && x.s > 0) { r += 1.5; found = true; break; } }
            }
            if (s.sides.Count == 2) foreach (var a in s.sides[0]) foreach (var b in s.sides[1]) { var x = relBetween(a, b); if (x != null && x.s <= -2) r += 1; }
        }
        else if (!string.IsNullOrEmpty(s.b)) { var x = relBetween(s.a, s.b); if (x != null && x.s <= -2) r += 2; }
        return r;
    }

    // ---------- dojos ----------
    public static int dojoMonth(Company c) => c.home == "JP" ? 4 : c.home == "MX" ? 3 : 7;
    public static double dojoCost(Company c) => Math.Round(10 + 220 * tierOf(c));
    public static double dojoUpkeep(Company c) => c.dojo != null ? r2((0.1 + c.dojo.fac / 50.0) * (0.2 + tierOf(c))) : 0;
    public static void graduate(Company c)
    {
        var d = c.dojo; int n = (int)clamp(Math.Round(1 + d.q / 35.0 + d.fac / 60.0 + rnd(-0.6, 0.6)), 1, 6);
        var outL = new List<Wrestler>();
        for (int i = 0; i < n * 3 && outL.Count < n; i++)
        {
            var w = genProspect(c.home); if (w == null) continue;
            if (d.g != "X" && w.g != d.g) { G.w.Remove(w.id); touch(); continue; }
            w.age = rint(19, 23); w.gen = false; w.dojo = c.id;
            double bse = 4 + d.q / 22.0 + c.trainer * 0.4;
            foreach (var k in ALLATTR) w.a[k] = (int)clamp(Math.Round(bse + rnd(-2, 2.5)), 1, 14);
            w.pot = (int)clamp(Math.Round(overall(w) + rnd(4, 9) + d.q / 40.0), 8, 19);
            foreach (var r in RK) w.rp[r] = clamp(r == c.home ? rnd(3, 9) : 1, 1, 100); syncW(w);
            bool ppa = c.ppa; sign(w, c.id, r2((ppa ? askPPA(w, c.id) : askSalary(w, c.id)) * 0.6), 104, ppa);
            w.push = "JB"; if (c.home == "JP") setGimmick(w, "Young Lion"); else setGimmick(w, w.align == "H" ? "Bad Ass" : "Underdog", true);
            outL.Add(w);
        }
        d.last = yearOf(G.day); d.hist.Insert(0, new DojoClass { y = d.last, ids = outL.Select(w => w.id).ToList(), names = outL.Select(w => w.name).ToList() }); if (d.hist.Count > 8) d.hist.RemoveAt(8);
        if (outL.Count > 0 && (c.pop >= 40 || c.id == G.player)) news($"{c.shortName}: {outL.Count} graduate{(outL.Count == 1 ? "" : "s")} of the {d.name} make their debut — {string.Join(", ", outL.Select(w => w.name))}.", c.id);
        if (c.id == G.player) mail("Head Trainer", $"Graduation day at the {d.name}", $"{outL.Count} trainee{(outL.Count == 1 ? " has" : "s have")} graduated and joined your roster on two-year developmental deals:\n\n{string.Join("\n", outL.Select(w => $"• {w.name}, {w.age} ({STYLE[w.style].name})"))}\n\nThey're raw, but they have room to grow. Book them in openers and give them time — a good head trainer and ring time speed things up.", go: "roster");
    }
    static void dojoWeekly()
    {
        int yr = yearOf(G.day), mo = dateOf(G.day).Month;
        foreach (var c in G.cos.Values) if (c.dojo != null && c.dojo.last != yr && mo == dojoMonth(c) && (c.id == G.player || roster(c.id).Count < Math.Max(c.target, 20) * 1.3)) graduate(c);
    }

    // ---------- belt designs ----------
    /// <summary>When the current design was unveiled. Titles from the database are assumed to have worn theirs for three years.</summary>
    public static int designSince(Title t) => t.designDay ?? (t.reigns.Count > 0 && t.reigns[0].from > 0 ? t.reigns[0].from : -3 * 365);
    public record DesignPlan(double sales, double cost, double prestigeLoss, double yearsOld, bool tooSoon);
    /// <summary>What launching a new belt design would do: replica sales (total, $K), design and tooling cost, and the prestige lost to fans who miss the old one.</summary>
    public static DesignPlan designPlan(Title t)
    {
        var c = G.cos[t.co];
        double yrs = Math.Max(0, (G.day - designSince(t)) / 365.0);
        double baseMerch = Math.Max(c.merchWk, 0.05); // a week of the company's retail merch
        double champ = t.holder.Count > 0 ? avg(t.holder.Select(h => W(h)?.pop ?? 40)) : 40;
        double tierF = t.tier == 1 ? 1 : t.tier == 2 ? 0.5 : 0.25;
        double fresh = clamp(yrs / 1.5, 0.25, 1); // fans won't rebuy a belt they bought last year
        double sales = baseMerch * 4 * Math.Pow(t.prestige / 90, 1.5) * tierF * (0.8 + champ / 250) * (t.tag ? 1.3 : 1) * fresh;
        double cost = Math.Max(0.5, sales * 0.12);
        double loss = 2 + Math.Min(4, yrs) * 0.75 + (yrs < 1 ? 2 : 0); // the longer the old design lasted, the more it's missed
        return new DesignPlan(r1(sales), r1(cost), r1(Math.Min(loss, t.prestige - 1)), yrs, yrs < 1);
    }
    /// <summary>Unveils a new belt design: replica sales spike then fade over a few months, and the title loses a little prestige.</summary>
    public static DesignPlan launchDesign(Title t)
    {
        var c = G.cos[t.co]; var p = designPlan(t);
        c.money -= p.cost; c.weekCost += p.cost; led(c, "belt design", -p.cost);
        t.replicaWk += p.sales * 0.2; // 20% in week one, fading 20% a week (about five times week one in total)
        t.prestige = Math.Max(1, t.prestige - p.prestigeLoss);
        t.designs++; t.designDay = G.day;
        news($"{c.shortName} has unveiled a new design for the {t.name}.{(p.yearsOld >= 3 ? " Some fans are already missing the old one." : "")}", c.id);
        return p;
    }
    static double replicaWeekly(Company c)
    {
        double tot = 0;
        foreach (var t in allTitlesOf(c.id)) { if (t.replicaWk < 0.005) { t.replicaWk = 0; continue; } tot += t.replicaWk; t.replicaWk *= 0.8; }
        return r2(tot);
    }
    static void aiDesigns(Company c)
    {
        if (c.id == G.player || c.pop < 45) return;
        foreach (var t in titlesOf(c.id)) if (t.tier == 1 && (G.day - designSince(t)) > 4 * 365 && rand() < 0.003) launchDesign(t);
    }

    // ---------- merchandise ----------
    static readonly double[] MERCHK = { 0.05, 0.3, 1.5, 5, 16, 35 };
    public static double merchUnit(Wrestler w, Company c) => Math.Pow(popIn(w, c.home) / 100, 3) * (0.6 + gimR(w) / 125.0 + (w.a["char"] + w.a["look"]) / 50.0);
    public static double merchMult(Company c) => 0.5 + 0.12 * c.merch;
    public static double merchUpCost(Company c) => Math.Round(Math.Pow(c.merch + 1, 2) * (1 + 120 * tierOf(c)));
    static double merchWeekly(Company c)
    {
        double tot = 0, k = MERCHK[maxLvl(c)] * merchMult(c) * REGMERCH[c.home];
        foreach (var w in roster(c.id)) { if (w.co != c.id || w.nw) continue; double v = Math.Round(merchUnit(w, c) * k, 3); w.ms = v; w.msY += v; tot += v; }
        return tot;
    }

    // ---------- TV deals ----------
    public static double dealMult(Company c) => c.deal != null && c.deal.until > G.day ? c.deal.mult : 1;
    public static double tvLeverage(Company c, int lvl) => (c.rp[c.home] - THRESH[lvl]) / 15 + ((c.ratings.Count > 0 ? avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 8))) : 50) - OFFER_RATING[lvl]) / 10;
    public record NegResult(bool ok, double max);
    public static NegResult negotiateTV(Company c, int lvl, double ask, int years, bool clause, double noise)
    {
        double lev = tvLeverage(c, lvl) + (clause ? 0.6 : 0) + (years - 1) * 0.25 + noise;
        double max = Math.Round(1 + clamp(lev, 0, 3) / 6, 2);
        return ask <= max + 1e-9 ? new(true, max) : new(false, Math.Floor(max * 20) / 20);
    }
    public static void signDeal(Company c, int lvl, double mult, int years, bool clause) => c.deal = new TvDeal { lvl = lvl, mult = mult, until = G.day + years * 364, minR = clause ? (int)Math.Max(45, Math.Round(OFFER_RATING[lvl] - 3.0)) : 0, strikes = 0, signed = G.day };
    static void dealWeekly(Company c)
    {
        var d = c.deal; if (d == null) return;
        double rec = c.ratings.Count > 0 ? avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 6))) : 0;
        if (d.minR > 0 && c.ratings.Count >= 4 && rec < d.minR)
        {
            d.strikes++;
            if (d.strikes == 2) mail("Broadcast partner", "Quality clause warning", $"Your recent shows have averaged {f0(rec)}, below the {d.minR} your deal requires. One more month like this and we'll cut the rights fee.", go: "company");
            if (d.strikes >= 6) { d.mult = Math.Min(d.mult, 0.85); d.minR = 0; mail("Broadcast partner", "Rights fee cut", $"Show quality stayed below the level in your contract, so the rights fee has been cut to {Math.Round(d.mult * 100)}% of standard for the rest of the deal.", go: "company"); }
        }
        else if (d.strikes > 0) d.strikes--;
        if (d.until <= G.day && !d.renewMail)
        {
            d.renewMail = true;
            G.inbox.Insert(0, new Mail { id = nid("m"), day = G.day, from = "Broadcast partner", subj = "Your TV deal is up for renewal", tvrenew = Math.Max(3, maxLvl(c)), noise = Math.Round(rnd(-0.4, 0.4), 2),
                body = $"Your {LVL[d.lvl].ToLower()} deal has run its course. Until a new one is signed you're paid the standard rate.\n\nNegotiate the next contract below." });
        }
    }

    // ---------- tours ----------
    static readonly Dictionary<string, string[]> TOUR_FALLBACK = new()
    {
        ["NA"] = new[] { "Chicago", "Philadelphia", "Dallas", "Atlanta", "Toronto", "Las Vegas", "Orlando", "Boston", "Detroit", "Seattle" },
        ["UK"] = new[] { "London", "Manchester", "Glasgow", "Birmingham", "Cardiff", "Leeds", "Newcastle", "Dublin", "Bristol", "Belfast" },
        ["EU"] = new[] { "Berlin", "Paris", "Madrid", "Milan", "Vienna", "Oberhausen", "Stockholm", "Warsaw", "Brussels", "Amsterdam" },
        ["JP"] = new[] { "Tokyo", "Osaka", "Nagoya", "Sapporo", "Fukuoka", "Sendai", "Hiroshima", "Kobe", "Yokohama", "Niigata" },
        ["MX"] = new[] { "Mexico City", "Guadalajara", "Monterrey", "Puebla", "Tijuana", "Acapulco", "León", "Querétaro", "Mérida", "Cancún" },
        ["OZ"] = new[] { "Melbourne", "Sydney", "Brisbane", "Perth", "Adelaide", "Auckland", "Wellington", "Hobart", "Gold Coast", "Canberra" }
    };
    public static Dictionary<string, List<(string name, int cap)>> Venues = new();
    static List<(string name, int cap)> tourVenues(string region, int cap, int n)
    {
        var list = Venues.TryGetValue(region, out var l) ? l.Where(v => v.cap >= cap * 0.5 && v.cap <= cap * 2.5).ToList() : new();
        var outL = list.Shuffle().Take(n).Select(v => (v.name, Math.Min(v.cap, cap))).ToList();
        var fb = TOUR_FALLBACK[region].ToList().Shuffle();
        while (outL.Count < n) outL.Add((fb[outL.Count % fb.Count], cap));
        return outL;
    }
    public static int bookTour(Company c, string name, string region, int n, int gap, int cap, int start, bool finale)
    {
        var id = nid("tour"); int d = start, made = 0; var usedV = new HashSet<string>();
        for (int k = 0; k < n; k++)
        {
            while (eventsOn(c.id, d).Count > 0 && d < start + n * (gap + 3)) d++;
            if (eventsOn(c.id, d).Count > 0) continue;
            var probe = new Ev { id = $"{c.id}-{d}-probe", co = c.id, day = d, region = region, kind = "LIVE", cap = cap };
            var opts = G.venues.Values.Where(v => v.region == region && !usedV.Contains(v.id) && v.cap >= cap * 0.5 && v.cap <= cap * 2.5 && venueFree(v, d, c.id)).OrderByDescending(v => v.imp + rnd(0, 30)).Take(6).ToList();
            var ven = opts.Count > 0 ? pick(opts) : venueOptions(probe).FirstOrDefault();
            string vname = ven?.name ?? TOUR_FALLBACK[region][k % 10];
            string nm = $"{name} — {vname}"; if (nm.Length > 60) nm = nm[..60];
            string eid = $"{c.id}-{d}-{System.Text.RegularExpressions.Regex.Replace(nm, "[^A-Za-z0-9 ]", "")}";
            G.custom.Add(new CustomEvent { id = eid, co = c.id, day = d, name = nm, kind = "LIVE", cap = ven?.cap ?? cap, len = 120, region = region, major = k == n - 1 && finale, tour = id, tourName = name, venue = ven?.id });
            if (ven != null) { G.vbook[eid] = ven.id; usedV.Add(ven.id); }
            made++; d += gap;
        }
        G.tours2[id] = new TourInfo { id = id, co = c.id, name = name, region = region, start = start, n = made };
        return made;
    }

    // ---------- creative pitches ----------
    static void creativePitch()
    {
        if (!G.cos.TryGetValue(G.player, out var c) || c.creative < 1) return;
        var busy = G.feuds.Where(f => f.co == G.player).SelectMany(f => new[] { f.a, f.b }).ToHashSet();
        var ros = roster(G.player).Where(w => w.co == G.player && !w.nw && !busy.Contains(w.id) && w.inj <= 0).ToList();
        var ideas = new List<(Wrestler a, Wrestler b, double sc, Rel r)>();
        foreach (var a in ros) foreach (var b in ros)
            {
                if (string.CompareOrdinal(a.id, b.id) >= 0 || a.g != b.g || a.align == b.align || (isSplit(c) && a.br != 0 && b.br != 0 && a.br != b.br) || (G.pitched.TryGetValue(a.id + b.id, out var pd) && pd > G.day - 180)) continue;
                int pa = Array.IndexOf(PUSHK, a.push ?? "MC"), pb = Array.IndexOf(PUSHK, b.push ?? "MC"); if (Math.Abs(pa - pb) > 1 || Math.Max(pa, pb) > 2) continue;
                var r = relBetween(a.id, b.id); var tm = teamOf(a.id);
                ideas.Add((a, b, a.pop + b.pop + (r != null && r.s <= -2 ? 25 : 0) + (r != null && r.s > 0 && tm != null && tm.m.Contains(b.id) ? 20 : 0) - rnd(0, 30 - c.creative * 5) + rnd(0, 20), r));
            }
        var top = ideas.OrderByDescending(x => x.sc).Take(c.creative >= 3 ? 2 : 1).ToList();
        if (top.Count == 0) return;
        var p = top[0]; G.pitched[p.a.id + p.b.id] = G.day;
        string why = p.r != null && p.r.s <= -2 ? $"There's genuine heat between them backstage ({p.r.l.ToLower()}) — it'll come through on screen." : $"{p.a.name} ({ALIGN[p.a.align].ToLower()}) and {p.b.name} ({ALIGN[p.b.align].ToLower()}) are at a similar level and neither has a storyline.";
        var nm = nextMajor(G.player, G.day + 21);
        G.inbox.Insert(0, new Mail { id = nid("m"), day = G.day, from = "Creative Team", subj = $"Pitch: {p.a.name} vs {p.b.name}", wid = p.a.id, pitch = new() { p.a.id, p.b.id }, payoff = nm?.id,
            body = $"{why}\n\n{(nm != null ? $"Build it on TV and blow it off at {nm.name} ({fmtDate(nm.day, false)})." : "Build it on TV and pay it off at your next big show.")}{(top.Count > 1 ? $"\n\nAlso worth a look: {top[1].a.name} vs {top[1].b.name}." : "")}" });
    }


    // ---------- sponsors ----------
    static readonly string[] SP_A = { "Apex", "Ironclad", "Redline", "Northstar", "Volt", "Summit", "Blackrock", "Crimson", "Harbor", "Falcon", "Granite", "Nova", "Riverside", "Sakura", "Dragonfly", "Southern Cross", "Thistle", "Kingsway", "Lone Star", "Maple Leaf", "Rising Sun", "Sierra", "Copperhead", "Bulldog" };
    static readonly string[] SP_B = { "Energy Drinks", "Motors", "Gaming", "Gyms", "Burgers", "Mobile", "Insurance", "Supplements", "Tools", "Credit Union", "Brewing", "Logistics", "Pizza", "Sportswear", "Car Wash", "Ramen", "Taco Co.", "Barbers" };
    public static readonly Dictionary<string, (string label, double mult)> SP_COND = new()
    {
        ["none"] = ("No conditions", 1), ["family"] = ("Family friendly: no street fights, hardcore, tables, last man standing or I Quit matches", 1.4),
        ["quality"] = ("Keep the average show rating at or above the agreed level", 1.3), ["crowds"] = ("Every show at least 60% full", 1.25),
        ["star"] = ("Their chosen star must appear on every TV show and major event", 1.35)
    };
    public static int sponsorSlots(Company c) => 1 + sizeIdx(c) / 2;
    static Sponsor sponsorOffer(Company c)
    {
        var kind = pick(new[] { "none", "none", "family", "quality", "crowds", "star" });
        var star = kind == "star" ? roster(c.id).Where(w => w.co == c.id && !w.nw && w.inj <= 0).OrderByDescending(w => w.pop).FirstOrDefault() : null;
        if (kind == "star" && star == null) return null;
        double wk = r2((0.05 + Math.Pow(power(c) / 100, 2.2) * 120) * rnd(0.7, 1.3) * SP_COND[kind].mult);
        return new Sponsor { name = pick(SP_A) + " " + pick(SP_B), kind = kind, wk = wk, len = pick(new[] { 26, 52, 52 }), minR = kind == "quality" ? (int)Math.Max(45, Math.Round((c.ratings.Count > 0 ? avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 6))) : 50) - 3)) : 0, star = star?.id };
    }
    static void sponsorBreach(Sponsor sp, string why)
    {
        sp.strikes++;
        if (sp.strikes >= 2) { G.spons.Remove(sp); mail(sp.name, "We are ending our sponsorship", $"{why}\n\nThat breaks our agreement for the second time, so we're pulling out.", go: "company"); }
        else mail(sp.name, "Sponsorship warning", $"{why}\n\nThat's not what we signed up for. Do it again and we walk.", go: "company");
    }
    public static void sponsorShow(Ev ev, List<Segment> segs, ShowResult res)
    {
        if (ev.co != G.player) return;
        foreach (var sp in G.spons.ToList())
        {
            if (sp.kind == "family" && segs.Any(s => s.type == "match" && s.stip is "street" or "hardcore" or "tables" or "lms" or "iquit")) sponsorBreach(sp, $"{ev.name} featured exactly the kind of violent match we asked you not to run.");
            else if (sp.kind == "crowds" && res.fill < 0.6) sponsorBreach(sp, $"{ev.name} was only {Math.Round(res.fill * 100)}% full.");
            else if (sp.kind == "star" && ev.kind != "LIVE" && W(sp.star) is Wrestler st && st.inj <= 0 && inRoster(st, G.player) && !segs.Any(s => segIds(s).Contains(sp.star))) sponsorBreach(sp, $"{st.name} wasn't on {ev.name}.");
        }
    }
    static double sponsorWeekly(Company c)
    {
        double inc = 0;
        foreach (var sp in G.spons.ToList())
        {
            if (sp.until <= G.day) { G.spons.Remove(sp); mail(sp.name, "Sponsorship complete", "Our deal has ended. Thanks for having us — we may be back."); continue; }
            double recent = c.ratings.Count > 0 ? avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 6))) : 0;
            if (sp.kind == "quality" && c.ratings.Count >= 3 && recent < sp.minR && sp.warnWk == 0) { sp.warnWk = 4; sponsorBreach(sp, $"Your shows are averaging {f0(recent)}, below the {sp.minR} we agreed."); }
            if (sp.warnWk > 0) sp.warnWk--;
            if (sp.kind == "star" && (W(sp.star) == null || !inRoster(W(sp.star), G.player))) { G.spons.Remove(sp); mail(sp.name, "We are ending our sponsorship", $"Our deal was built around {wn(sp.star)}, who is no longer with you."); continue; }
            if (G.spons.Contains(sp)) inc += sp.wk;
        }
        bool pending = G.inbox.Any(m => m.spon != null && m.done == null && G.day - m.day < 21);
        if (!pending && G.spons.Count < sponsorSlots(c) && rand() < 0.12)
        {
            var o = sponsorOffer(c);
            if (o != null) G.inbox.Insert(0, new Mail
            {
                id = nid("m"), day = G.day, from = o.name, subj = $"Sponsorship offer: {money(o.wk)} a week", spon = o,
                body = $"{o.name} would like to sponsor {c.shortName}.\n\nPayment: {money(o.wk)} per week for {o.len} weeks ({money(o.wk * o.len)} in total).\nCondition: {SP_COND[o.kind].label}{(o.kind == "quality" ? $" — at least {o.minR}" : "")}{(o.star != null ? $" — {wn(o.star)}" : "")}.\n\nBreak the condition twice and they pull out."
            });
        }
        return inc;
    }
    public static void acceptSponsor(Sponsor o) { o.until = G.day + o.len * 7; G.spons.Add(o); }

    // ---------- brand splits ----------
    public static int brandOfTitle(Title t)
    {
        var c = G.cos[t.co]; if (!isSplit(c) || t.holder.Count == 0) return t.brand;
        var bs = t.holder.Select(h => W(h)?.br ?? 0).Where(b => b != 0).Distinct().ToList();
        return bs.Count == 1 ? bs[0] : t.brand;
    }
    public static void draftBrands(Company c)
    {
        var ks = c.brands.Keys.Select(int.Parse).ToList();
        var cnt = ks.ToDictionary(k => k, k => new double[3]); // M, F, pop
        foreach (var w in roster(c.id).Where(w => w.co == c.id && !w.occ).OrderByDescending(w => w.pop))
        {
            int gi = w.g == "F" ? 1 : 0;
            var k = ks.OrderBy(k => cnt[k][gi]).ThenBy(k => cnt[k][2]).First();
            w.br = k; cnt[k][gi]++; cnt[k][2] += w.pop;
        }
        foreach (var t in titlesOf(c.id)) t.brand = brandOfTitle(t);
    }
    public static void addBrandShow(Company c, string name, int dowv, int every, int cap, int len, int brand)
    {
        int lvl = Math.Min(c.dist, 2);
        c.shows.Add(new Show { name = name.Length > 40 ? name[..40] : name, dow = dowv, every = Math.Max(1, every), off = (G.day / 7 + 1) % Math.Max(1, every), lvl = lvl, cap = cap, len = len, brand = brand, own = true });
    }
    public static void createSplit(Company c, List<string> names, List<int> assign)
    {
        c.brands = new(); for (int i = 0; i < names.Count; i++) c.brands[(i + 1).ToString()] = new Brand { n = string.IsNullOrWhiteSpace(names[i]) ? "Brand " + (i + 1) : names[i] };
        for (int i = 0; i < c.shows.Count; i++) c.shows[i].brand = i < assign.Count ? assign[i] : 0;
        draftBrands(c);
        if (c.pop >= 25 || c.id == G.player) news($"{c.shortName} has split its roster into brands: {string.Join(" and ", names)}.", c.id);
    }
    public static void endSplit(Company c)
    {
        foreach (var s in c.shows) s.brand = 0; foreach (var w in roster(c.id)) if (w.co == c.id) w.br = 0; foreach (var t in titlesOf(c.id)) t.brand = 0;
        if (c.pop >= 25 || c.id == G.player) news($"{c.shortName} has ended its brand split.", c.id);
    }
    static void aiBrandSplit(Company c)
    {
        var weekly = c.shows.Where(s => s.every == 1).ToList();
        int ros = roster(c.id).Count(w => w.co == c.id && !w.nw);
        if (!isSplit(c) && weekly.Count >= 2 && ros >= 90 && power(c) >= 60 && rand() < 0.2)
        {
            var nm = weekly.Take(2).Select(s => { var x = System.Text.RegularExpressions.Regex.Replace(s.name, "^" + System.Text.RegularExpressions.Regex.Escape(c.shortName) + "\\s*", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase); return x == "" ? s.name : x; }).ToList();
            createSplit(c, nm, c.shows.Select(s => { int k = weekly.IndexOf(s); return k >= 0 && k < 2 ? k + 1 : 0; }).ToList());
        }
        else if (isSplit(c) && ros < 40 && rand() < 0.5) endSplit(c);
    }

    static void aiStaff(Company c)
    {
        int need = agentNeed(c.id), have = staffOf(c.id).Count;
        if (have < need && c.money > 0)
        {
            var fa = G.staff.Values.Where(s => s.co == "FA" && s.age < 76).OrderByDescending(s => s.q).FirstOrDefault(s => agentAsk(s, c.id) < c.money * 0.2 + 20);
            if (fa != null) hireStaff(fa, c.id, agentAsk(fa, c.id));
        }
        int tgt = STAFF_BY_SIZE[sizeIdx(c)]; c.trainer = tgt; c.creative = tgt;
    }

    // ---------- weekly business for every company ----------
    static void businessWeekly()
    {
        int wk = G.day / 7;
        foreach (var c in G.cos.Values)
        {
            double rev = merchWeekly(c), cost = 0;
            c.merchWk = r2(rev); led(c, "merch (retail)", rev);
            double reps = replicaWeekly(c); if (reps > 0) { led(c, "merch (replica belts)", reps); rev += reps; }
            aiDesigns(c);
            foreach (var s in staffOf(c.id)) cost += s.sal / 52;
            led(c, "road agents", -cost);
            led(c, "trainer & creative", -(lvlCost(c, c.trainer) + lvlCost(c, c.creative))); led(c, "dojo", -dojoUpkeep(c));
            cost += lvlCost(c, c.trainer) + lvlCost(c, c.creative) + dojoUpkeep(c);
            if (c.id == G.player) { double sp = sponsorWeekly(c); led(c, "sponsors", sp); rev += sp; dealWeekly(c); }
            c.money += rev - cost; c.weekRev += rev; c.weekCost += cost;
            c.agentB = agentBonus(c.id);
            if (c.id != G.player && wk % 4 == 3) aiStaff(c);
            if (c.id != G.player && wk % 52 == 20) aiBrandSplit(c);
        }
        foreach (var s in G.staff.Values)
        {
            if (s.co == "FA") continue;
            s.wk--;
            if (s.wk <= 0)
            {
                if (s.co != G.player && rand() < 0.7) s.wk = 104;
                else { if (s.co == G.player) mail("Talent Relations", $"{s.name} has left", $"Road agent {s.name}'s contract expired.", go: "staff"); s.co = "FA"; }
            }
            else if (s.co == G.player && s.wk == 6) mail("Talent Relations", $"{s.name}: contract expiring", $"Road agent {s.name}'s deal ends in 6 weeks. Renew from the Staff screen.", go: "staff");
        }
    }

    static void backstageWeekly()
    {
        int wk = G.day / 7;
        moraleWeekly(); lockerEvents(); dojoWeekly();
        foreach (var w in G.w.Values.ToList()) if (w.co != "FA" && G.cos.TryGetValue(w.co, out var c)) develop(w, c); else if (w.co == "FA" && w.age <= 30) develop(w, null);
        if (wk % 52 == 4) { foreach (var s in G.staff.Values.ToList()) { s.age++; if (s.age > 78 && s.co == "FA") G.staff.Remove(s.id); } foreach (var w in G.w.Values) w.msY = 0; }
    }

    public static void backstageInit()
    {
        relM = null;
        foreach (var c in G.cos.Values)
        {
            int t = STAFF_BY_SIZE[sizeIdx(c)];
            c.trainer = t; c.creative = t; c.merch = Math.Min(10, (int)Math.Round(1 + sizeIdx(c) * 1.5));
            if (c.dojo != null) c.dojo.last = yearOf(G.day) - (dateOf(G.day).Month > dojoMonth(c) ? 0 : 1);
            if (isSplit(c)) foreach (var T in titlesOf(c.id)) T.brand = brandOfTitle(T);
            if (c.id != G.player && staffOf(c.id).Count == 0) aiStaff(c);
            c.agentB = agentBonus(c.id);
        }
        foreach (var w in G.w.Values) if (w.pot < 0 && !w.nw) w.pot = rollPot(w);
        var pc = G.cos[G.player];
        if (staffOf(G.player).Count < agentNeed(G.player) && roster(G.player).Count >= 6)
            mail("Talent Relations", "You need road agents", $"{pc.shortName} has {staffOf(G.player).Count} road agent{(staffOf(G.player).Count == 1 ? "" : "s")} for a roster that needs about {agentNeed(G.player)}. Agents lay out the matches — without enough of them, match quality suffers.\n\nHire experienced agents from the Staff screen.", go: "staff");
    }
}
