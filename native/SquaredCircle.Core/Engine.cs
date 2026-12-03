// Core simulation, ported from src/engine.js (plus the parts of src/booking.js it depends on).
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static partial class Sim
{
    public static GameState G;

    public static string nid(string p) => p + (G.nid++);
    public static void led(Company c, string k, double v) { if (v != 0) c.led[k] = c.led.GetValueOrDefault(k) + v; }

    // ---------- roster cache ----------
    static int rv; static GameState rcG; static int rcV = -1; static Dictionary<string, List<Wrestler>> rcM;
    public static void touch() => rv++;
    static Dictionary<string, List<Wrestler>> RosterIndex()
    {
        if (rcM != null && rcG == G && rcV == rv) return rcM;
        var m = new Dictionary<string, List<Wrestler>>();
        foreach (var w in G.w.Values)
        {
            if (!m.TryGetValue(w.co, out var l)) m[w.co] = l = new();
            l.Add(w);
            foreach (var x in w.alt) if (x != w.co) { if (!m.TryGetValue(x, out var l2)) m[x] = l2 = new(); l2.Add(w); }
        }
        rcG = G; rcV = rv; rcM = m; return m;
    }
    public static List<Wrestler> roster(string co) => RosterIndex().TryGetValue(co, out var l) ? new List<Wrestler>(l) : new();
    public static bool inRoster(Wrestler w, string co) => w.co == co || w.alt.Contains(co);
    public static List<Wrestler> active(string co) => roster(co).Where(w => w.inj <= 0).ToList();
    public static Wrestler W(string id) => id != null && G.w.TryGetValue(id, out var w) ? w : null;
    public static Wrestler WAny(string id) => W(id) ?? (id != null && G.ret.TryGetValue(id, out var r) ? r : null);
    public static string wn(string id) => WAny(id)?.name ?? "?";
    public static string names(IEnumerable<string> ids) => string.Join(" & ", ids.Select(wn));
    public static void mail(string from, string subj, string body, string go = null, string wid = null, int offer = 0, string region = null)
    {
        G.inbox.Insert(0, new Mail { id = nid("m"), day = G.day, from = from, subj = subj, body = body, go = go, wid = wid, offer = offer, region = region });
        if (G.inbox.Count > 150) G.inbox.RemoveRange(150, G.inbox.Count - 150);
    }
    public static void news(string text, string co) { G.news.Insert(0, new NewsItem { day = G.day, text = text, co = co }); if (G.news.Count > 250) G.news.RemoveRange(250, G.news.Count - 250); }
    /// <summary>"WWE" + "WWE RAW" reads as "WWE RAW", not "WWE WWE RAW".</summary>
    public static string evLabel(Company c, string name) => name.StartsWith(c.shortName + " ", StringComparison.OrdinalIgnoreCase) || name == c.shortName ? name : c.shortName + " " + name;
    public static List<Title> titlesOf(string co) => G.titles.Values.Where(t => t.co == co && !t.retired).ToList();
    /// <summary>Every title the promotion has ever had, retired ones included.</summary>
    public static List<Title> allTitlesOf(string co) => G.titles.Values.Where(t => t.co == co).ToList();
    /// <summary>A promotion introduces a new championship: vacant, or awarded straight to its first holders.</summary>
    public static Title createTitle(string co, string name, string div, int size, int tier, int brand, List<string> holders)
    {
        var c = G.cos[co]; var id = nid("c");
        var t = new Title { id = id, co = co, name = name, div = div, tag = size > 1, size = size, tier = tier, brand = brand,
            prestige = Math.Round(clamp(c.pop * 0.35 + (tier == 1 ? 10 : tier == 2 ? 3 : 0), 5, 45)) };
        G.titles[id] = t;
        holders = (holders ?? new()).Where(h => !string.IsNullOrEmpty(h)).Distinct().ToList();
        if (holders.Count > 0) { t.holder = holders; t.since = G.day; t.reigns.Add(new Reign { h = new(holders), n = names(holders), from = G.day }); }
        news(holders.Count > 0 ? $"{c.shortName} has introduced the {name}, awarded to {names(holders)}." : $"{c.shortName} has introduced the {name}. A first champion will be crowned soon.", co);
        return t;
    }
    /// <summary>Retires a title: it is vacated and taken off upcoming cards, but its history is kept and it can be brought back.</summary>
    public static void retireTitle(Title t)
    {
        if (t.holder.Count > 0) { var lastR = t.reigns.LastOrDefault(); if (lastR != null && lastR.to == null) lastR.to = G.day; t.holder = new(); }
        t.retired = true; t.contender = null;
        foreach (var card in G.cards.Values) foreach (var s in card) if (s.title == t.id) s.title = "";
        foreach (var f in G.feuds) if (f.title == t.id) f.title = null;
        news($"{G.cos[t.co].shortName} has retired the {t.name}.", t.co);
    }
    public static void reinstateTitle(Title t) { t.retired = false; news($"{G.cos[t.co].shortName} has brought back the {t.name}.", t.co); }
    public static List<Title> heldBy(string id) => G.titles.Values.Where(t => t.holder.Contains(id)).ToList();
    public static Team teamOf(string id) => G.teams.Values.FirstOrDefault(t => t.m.Contains(id));

    // ---------- business model ----------
    public static int venueIdx(double cap) { for (int i = 0; i < VENUES.Length; i++) if (VENUES[i].cap >= cap) return i; return VENUES.Length - 1; }
    public static double rentFor(double cap) { int i = venueIdx(cap); return VENUES[i].rent * cap / VENUES[i].cap; }
    public static double priceFor(double cap, string r, bool major) => VPRICE[venueIdx(cap)] * REGPRICE[r] * (major ? 1.5 : 1);
    public static int sizeIdx(Company c)
    {
        var v = RK.Select(r => c.rp[r]).OrderByDescending(x => x).ToArray();
        if (v[0] >= 82 && v[2] >= 62) return 6; if (v[0] >= 72 && v[1] >= 50) return 5; if (v[0] >= 55) return 4;
        if (v[0] >= 38) return 3; if (v[0] >= 22) return 2; if (v[0] >= 10) return 1; return 0;
    }
    public static string sizeOf(Company c) => SIZES[sizeIdx(c)];
    public static double power(Company c) => RK.Sum(r => c.rp[r] * MARKET[r]) / RK.Sum(r => MARKET[r]);
    public static double tierOf(Company c) => clamp(Math.Pow(power(c) / 85, 2), 0.02, 1.1);
    public static double coTier(string id) => G.cos.TryGetValue(id, out var c) ? tierOf(c) : 0.1;
    public static void syncCo(Company c) => c.pop = RK.Max(r => c.rp[r]);
    public static int maxLvl(Company c) => Math.Max(Math.Max(c.dist, c.shows.Count > 0 ? c.shows.Max(s => s.lvl) : 0), c.ppv?.lvl ?? 0);
    public static double ceilFor(int lvl, bool home, Company c, string r) => (c.home == "NA" ? CEIL : CEIL_NONUS)[lvl][home ? 0 : 1] * (home || r == null ? 1 : AFF[c.home][r]);
    public static double intlCeil(Company c, string r) => c.intl.TryGetValue(r, out var l) && l > 0 && r != c.home ? (r == "NA" ? CEIL : CEIL_NONUS)[l][0] * 0.75 : 0;
    /// <summary>How a broadcaster values a promotion's popularity. Television money is winner-takes-most: national deals rise steeply with popularity.</summary>
    public static double popFee(double p, int lvl) => lvl >= 3 ? Math.Max(0.08, Math.Exp((p - 76) / 12)) : Math.Pow(p / 60, 2);
    public static double regionFee(Company c, string r, int lvl) => FEE[lvl] * TVMKT[r] * popFee(c.rp[r], lvl);
    public static double intlFeeFor(Company c, string r, int lvl) => regionFee(c, r, lvl) * 0.5;
    public static double intlFee(Company c) => c.intl.Where(kv => kv.Key != c.home).Sum(kv => intlFeeFor(c, kv.Key, kv.Value));
    public static double baseTvFee(Company c, int lvl) => regionFee(c, c.home, lvl);
    public static double tvFee(Company c, int lvl) => baseTvFee(c, lvl) * (lvl >= 3 ? dealMult(c) : 1);
    public static double prodCost(Company c, int lvl) => PROD[lvl] + 0.15 * baseTvFee(c, lvl);
    /// <summary>Ticket prices rise with demand for the promotion.</summary>
    public static double pricePop(double p) => clamp(0.75 + (p - 70) / 40, 0.7, 1.4);
    public static int boardTarget(Company c) => (int)Math.Round(42 + c.pop * 0.28);

    // ---------- wrestlers ----------
    public static Dictionary<string, int> genAttrs(string name, string style, double pop, int age)
    {
        var r = rng(hash(name));
        double q = 4.5 + pop * 0.115;
        var bias = new Dictionary<string, int> { ["psych"] = 1, ["safety"] = 1, ["acting"] = -1, ["stamina"] = 1, ["tough"] = 1 };
        foreach (var kv in STYLE[STYLE.ContainsKey(style) ? style : "A"].bias) bias[kv.Key] = kv.Value;
        var a = new Dictionary<string, int>();
        foreach (var k in ALLATTR)
        {
            double v = q + (bias.TryGetValue(k, out var b) ? b : 0) + (r() * 5 - 2.5);
            if (k is "char" or "mic" or "acting" or "star" or "look") v += (pop - 55) * 0.05;
            if (k == "star") v = pop / 5.2 + r() * 2;
            if (k == "athl" && age > 33) v -= (age - 33) * 0.3;
            if (k == "stamina" && age > 40) v -= (age - 40) * 0.3;
            if (k == "psych") v += clamp((age - 27) * 0.18, -2, 3);
            a[k] = (int)clamp(Math.Round(v), 1, 20);
        }
        return a;
    }
    public static double inRing(Wrestler w)
    {
        var s = new[] { w.a["brawl"], w.a["tech"], w.a["aerial"], w.a["power"] }.OrderByDescending(x => x).ToArray();
        return s[0] * 0.35 + s[1] * 0.25 + w.a["psych"] * 0.25 + w.a["safety"] * 0.15;
    }
    public static double entV(Wrestler w) => w.a["char"] * 0.35 + w.a["mic"] * 0.3 + w.a["acting"] * 0.1 + w.a["star"] * 0.25;
    public static double overall(Wrestler w) => inRing(w) * 0.55 + entV(w) * 0.45;
    public static double stars(Wrestler w) => Math.Round(clamp((overall(w) - 4) / 3, 0.5, 5) * 2) / 2;
    public static double popIn(Wrestler w, string r) => w.rp.TryGetValue(r, out var v) ? v : w.pop;
    public static void syncW(Wrestler w) => w.pop = RK.Max(r => w.rp[r]);
    public static double willing(Wrestler w, Company c) => c != null ? 1 + Math.Max(0, w.pop - c.pop - 8) / 30 : 1;
    public static double askSalary(Wrestler w, string coId)
    {
        G.cos.TryGetValue(coId, out var c); double b = 42 + Math.Pow(w.pop / 100, 3) * 5600; // matches what the database's real contracts pay
        return Math.Round(b * wageF(c) * (0.3 + 0.7 * coTier(coId)) * (w.age > 45 ? 0.85 : 1) * (w.age < 23 ? 0.8 : 1) * willing(w, c));
    }
    static double wageF(Company c) => c != null && REGWAGE.TryGetValue(c.home, out var f) ? f : 1;
    public static double askPPA(Wrestler w, string coId)
    {
        G.cos.TryGetValue(coId, out var c);
        return r2((0.03 + Math.Pow(w.pop / 100, 3) * 8) * wageF(c) * (0.5 + 0.5 * coTier(coId)) * willing(w, c));
    }
    public static string payStr(Wrestler w) => w.co == "FA" ? "—" : w.ppa ? money(w.sal) + "/show" : money(w.sal) + "/yr";
    public static double annualCost(Wrestler w) => w.ppa ? w.sal * 26 : w.sal;

    public static void initRP(Wrestler w)
    {
        G.cos.TryGetValue(w.co, out var c); w.home = NatRegion(w.nat); w.rp = new();
        foreach (var r in RK)
        {
            double v = c != null ? w.pop * (0.3 + 0.7 * c.rp[r] / c.pop) : w.pop * 0.4;
            if (r == w.home) v = Math.Max(v, w.pop * 0.85);
            w.rp[r] = clamp(r1(v), 1, 100);
        }
        syncW(w);
    }
    public static Wrestler makeWrestler(string name, string g, int age, string nat, string style, double pop, double skill, string align, string co)
    {
        var w = new Wrestler { id = nid("w"), name = name, g = g, age = age, nat = nat, style = style, pop = pop, align = align, co = co };
        w.a = genAttrs(name, style, skill, age);
        initRP(w);
        if (w.co != "FA") { var c = G.cos[w.co]; w.ppa = c.ppa; w.sal = w.ppa ? askPPA(w, w.co) : askSalary(w, w.co); w.wk = rint(6, 150); } else { w.sal = 0; w.wk = 0; }
        G.w[w.id] = w; touch(); return w;
    }
    public static Wrestler genProspect(string region = null)
    {
        region ??= pick(RK);
        string g = rand() < 0.35 ? "F" : "M";
        NAMEPOOL.TryGetValue(region, out var P);
        string name = P != null ? pick(g == "F" ? P.f : P.m) + " " + pick(P.l) : pick(g == "F" ? FIRSTF : FIRST) + " " + pick(LAST);
        string nat = P != null ? pick(P.n) : pick(new[] { "USA", "USA", "USA", "CAN" });
        if (G.w.Values.Any(x => x.name == name)) return null;
        string style = region == "MX" ? pick(new[] { "L", "L", "H", "B" }) : region == "JP" ? pick(new[] { "S", "S", "T", "H", "P" }) : pick(STYLE.Keys.ToList());
        int age = rint(18, 30);
        var w = makeWrestler(name, g, age, nat, style, rint(4, 24), clamp(rint(18, 52) + (age - 18) * 1.5, 15, 72), pick(new[] { "F", "H" }), "FA");
        w.gen = true;
        foreach (var r in RK) if (r != w.home) w.rp[r] = clamp(w.rp[r] * 0.35, 1, 100);
        syncW(w); return w;
    }

    public static Company setupCompany(Company c)
    {
        foreach (var r in RK) if (!c.rp.ContainsKey(r)) c.rp[r] = 1;
        c.ratings = new(); c.weekRev = 0; c.weekCost = 0;
        foreach (var s in c.shows) { if (s.every < 1) s.every = 1; }
        syncCo(c); G.cos[c.id] = c; return c;
    }

    // ---------- schedule ----------
    static Ev evFrom(Company c, int d, string kind, string name, int cap, int len, int lvl, int brand)
        => new Ev { id = $"{c.id}-{d}-{name}", co = c.id, day = d, name = name, kind = kind, cap = cap, len = len, lvl = Math.Max(lvl, c.dist), region = c.home, major = kind == "PPV", brand = kind == "PPV" ? 0 : brand };
    static bool Hit(int sdow, int every, int off, int wd, int wk) { every = Math.Max(1, every); return sdow == wd && (((wk - off) % every) + every) % every == 0; }
    public static List<Ev> eventsOn(string co, int d)
    {
        var c = G.cos[co]; var outL = new List<Ev>(); int wd = dow(d), wk = (int)Math.Floor(d / 7.0);
        foreach (var s in c.shows) if (Hit(s.dow, s.every, s.off, wd, wk)) outL.Add(evFrom(c, d, s.lvl >= 3 ? "TV" : "LIVE", s.name, s.cap, s.len, s.lvl, s.brand));
        if (c.ppv != null && Hit(c.ppv.dow, c.ppv.every, c.ppv.off, wd, wk))
        {
            var t = dateOf(d); string nm;
            if (c.ppv.byMonth != null && c.ppv.byMonth.TryGetValue(t.Month.ToString(), out var bm) && bm.Count > 0) nm = bm[((t.Day - 1) / 7) % bm.Count];
            else nm = c.ppv.names.Count > 0 ? c.ppv.names[(wk / c.ppv.every) % c.ppv.names.Count] : c.shortName + " Special";
            outL.Add(evFrom(c, d, "PPV", nm, c.ppv.cap, c.ppv.len, c.ppv.lvl, 0));
        }
        foreach (var e in G.custom) if (e.co == co && e.day == d)
                outL.Add(new Ev { id = e.id, co = e.co, day = e.day, name = e.name, kind = e.kind, cap = e.cap, len = e.len, region = e.region, major = e.major, tour = e.tour, lvl = e.major ? maxLvl(c) : Math.Min(c.dist, maxLvl(c)) });
        foreach (var ev in outL)
        {
            ev.aTier = ev.kind == "PPV" && isATier(c, ev.name);
            var v = venueFor(ev.id);
            // nothing booked by the day of the show: the events team grabs whatever is free
            if (v == null && d == G.day && G.venues.Count > 0 && !G.results.ContainsKey(ev.id)) v = autoVenue(ev);
            if (v != null) { ev.venue = v.id; ev.venueName = v.name; ev.cap = v.cap; }
        }
        return outL;
    }
    public static List<Ev> upcoming(string co, int from, int days) { var o = new List<Ev>(); for (int d = from; d < from + days; d++) o.AddRange(eventsOn(co, d)); return o; }
    public static Ev findEvent(string id)
    {
        var p = id.Split('-'); if (p.Length < 3 || !G.cos.ContainsKey(p[0]) || !int.TryParse(p[1], out var d)) return null;
        return eventsOn(p[0], d).FirstOrDefault(e => e.id == id);
    }

    // ---------- feuds ----------
    public static Feud feudBetween(string a, string b) => G.feuds.FirstOrDefault(f => (f.a == a && f.b == b) || (f.a == b && f.b == a));
    public static Feud addFeud(string co, string a, string b, double heat = 25)
    {
        if (a == b) return null; var f = feudBetween(a, b); if (f != null) return f;
        f = new Feud { id = nid("f"), co = co, a = a, b = b, heat = heat, start = G.day }; G.feuds.Add(f); return f;
    }
    public static void aiFeuds(string co, int n)
    {
        var ros = active(co).Where(w => !w.nw).OrderByDescending(w => w.pop).ToList();
        bool split = isSplit(G.cos[co]); if (split) n *= 2;
        int tries = 0;
        while (G.feuds.Count(f => f.co == co) < n && tries++ < 30)
        {
            var top = ros.Take(Math.Max(6, ros.Count / 2)).ToList();
            var a = pick(top); if (a == null) break;
            var b = pick(top.Where(x => x.g == a.g && x.id != a.id && (!split || a.br == 0 || x.br == 0 || x.br == a.br) && (x.align != a.align || rand() < 0.2)).ToList());
            if (b != null && !G.feuds.Any(f => f.a == a.id || f.b == a.id || f.a == b.id || f.b == b.id)) addFeud(co, a.id, b.id, rint(15, 40));
        }
    }

    // ---------- simulation ----------
    public static string grade(double r) => r >= 92 ? "A*" : r >= 85 ? "A" : r >= 78 ? "B+" : r >= 70 ? "B" : r >= 62 ? "C+" : r >= 54 ? "C" : r >= 46 ? "D+" : r >= 38 ? "D" : r >= 28 ? "E" : "F";
    public static List<string> segIds(Segment s) => s.type == "match" ? s.sides.SelectMany(x => x).Where(x => !string.IsNullOrEmpty(x)).ToList() : new[] { s.a, s.b }.Where(x => !string.IsNullOrEmpty(x)).ToList();
    public static double maxHeat(List<string> ids)
    {
        double h = 0;
        for (int i = 0; i < ids.Count; i++) for (int j = i + 1; j < ids.Count; j++) { var f = feudBetween(ids[i], ids[j]); if (f != null) h = Math.Max(h, f.heat); }
        return h;
    }
    public static void popAdj(Wrestler w, double d, Ev ev)
    {
        Company c0 = ev != null && G.cos.TryGetValue(ev.co, out var cc) ? cc : null;
        double cap = c0 != null ? (w.co == ev.co ? PUSH[w.push ?? "MC"].cap : 8) + 10 : 30;
        double room(string r) => d > 0 ? Math.Min(1, (100 - w.rp[r]) / 35) * (c0 != null ? clamp((c0.rp[r] + cap - w.rp[r]) / 30, 0.05, 1) * ev.sc : 1) * (0.8 + gimR(w) / 250.0) : 1;
        string r0 = ev != null ? ev.region : w.home;
        w.rp[r0] = clamp(w.rp[r0] + d * room(r0), 1, 100);
        if (ev != null && ev.lvl > 0 && c0 != null) foreach (var r in RK) if (r != r0) w.rp[r] = clamp(w.rp[r] + d * ceilFor(ev.lvl, r == c0.home, c0, r) / 100 * 0.7 * room(r), 1, 100);
        syncW(w);
    }

    public static double rateSegment(Segment s, Ev ev, bool det = false)
    {
        string R = ev.region ?? "NA";
        var ids = segIds(s); var ws = ids.Select(W).Where(x => x != null).ToList();
        if (ws.Count == 0) return 0;
        double heat = s.type == "match" ? maxHeat(ids) : (!string.IsNullOrEmpty(s.b) ? maxHeat(new() { s.a, s.b }) : 0);
        double pop = avg(ws.Select(w => popIn(w, R))), mom = avg(ws.Select(w => w.mom));
        double r;
        if (s.type == "match") normSeg(s);
        if (s.type == "match" && MULTI.Contains(s.mt)) r = multiRating(s, ev, ws, R);
        else if (s.type == "match")
        {
            var irs = ws.Select(w => inRing(w) * 5).ToList();
            double work = avg(irs) * 0.6 + irs.Max() * 0.4;
            r = work * 0.62 + pop * 0.12 + heat * 0.12 + 8 + mom / 8;
            double ideal = 6 + pop / 6; int t = s.time;
            if (t < ideal * 0.5) r -= 10; else if (t > ideal * 1.7) r -= 6;
            foreach (var w in ws) if (t > w.a["stamina"] * 1.6) r -= 2;
            double cond = avg(ws.Select(w => w.cond)); if (cond < 65) r -= (65 - cond) / 4;
            var al = s.sides.Select(sd => sd.Select(W).Where(x => x != null).Select(w => w.align).ToList()).ToList();
            if (al.Count >= 2 && ((al[0].Contains("F") && al[1].Contains("H")) || (al[0].Contains("H") && al[1].Contains("F")))) r += 3;
            else if (al.Count == 2 && al[0].Count > 0 && al[1].Count > 0 && al[0][0] == al[1][0]) r -= 2;
            if (ids.Count >= 2) r += (int)(hash(string.Join(",", ids.OrderBy(x => x, StringComparer.Ordinal))) % 9) - 4;
            if (!string.IsNullOrEmpty(s.title) && G.titles.TryGetValue(s.title, out var T)) r += T.prestige / 18;
            r += (FINISH.TryGetValue(s.finish ?? "clean", out var fi) ? fi : FINISH["clean"]).mod;
            if (t <= 4) r = Math.Min(r, 42);
            if (s.mt is "tag" or "trios")
            {
                for (int k = 0; k < Math.Min(2, s.sides.Count); k++) { var tm = s.sides[k].Count > 0 ? teamOf(s.sides[k][0]) : null; if (tm != null && tm.m.All(m => s.sides[k].Contains(m))) r += 2; }
            }
        }
        else if (s.type == "promo")
        {
            var w = W(s.a); r = entV(w) * 5 * 0.62 + popIn(w, R) * 0.15 + heat * 0.12 + 7 + w.mom / 10;
            if (s.time < 3) r -= 8; else if (s.time > 12) r -= 7;
        }
        else
        {
            r = avg(ws.Select(entV)) * 5 * 0.4 + pop * 0.25 + heat * 0.18 + 8;
            if (s.time > 8) r -= 5;
        }
        r = bookingAdjust(s, ev, r, ws, det);
        r = backstageAdjust(s, ev, r, ws, det);
        return Math.Round(clamp(r + (det ? 0 : rnd(-6, 6)), 5, 100));
    }

    public static string describe(Segment s)
    {
        if (s.type == "promo") return $"{wn(s.a)} promo{(string.IsNullOrEmpty(s.b) ? "" : " targeting " + wn(s.b))}";
        if (s.type == "angle") return s.kind switch
        {
            "betrayal" => $"Betrayal: {wn(s.a)} turns on {wn(s.b)}", "challenge" => $"{wn(s.a)} challenges {wn(s.b)}",
            "contract" => $"Contract signing: {wn(s.a)} & {wn(s.b)}", _ => $"Angle: {wn(s.a)} attacks {wn(s.b)}"
        };
        normSeg(s);
        var trn = s.tref != null && G.tinst.TryGetValue(s.tref.tid, out var ti) ? ti : null; var tm = trn?.matches.FirstOrDefault(x => x.id == s.tref.mid);
        string pre = (trn != null ? $"{trn.name}{(tm != null ? " " + tm.round : "")} — " : "") + (!string.IsNullOrEmpty(s.title) && G.titles.TryGetValue(s.title, out var T) ? T.name + " — " : "")
                   + (!string.IsNullOrEmpty(s.contender) && G.titles.TryGetValue(s.contender, out var C) ? $"#1 contender ({C.name}) — " : "");
        string body = MULTI.Contains(s.mt) ? $"{MT[s.mt].label} ({s.sides.Count} entrants)" : string.Join(" vs. ", s.sides.Select(names));
        var tags = new[] { s.mt is "triple" or "four" or "trios" or "cashin" ? MT[s.mt].label : "", s.stip != "none" && STIPS.ContainsKey(s.stip) ? STIPS[s.stip].label : "" }.Where(x => x != "").ToList();
        return pre + body + (tags.Count > 0 ? $" ({string.Join(", ", tags)})" : "");
    }
    public static string narrate(Segment s, double r)
    {
        if (s.type == "promo") return r >= 75 ? $"{wn(s.a)} had the crowd hanging on every word." : r >= 55 ? $"{wn(s.a)} delivered a solid promo." : $"{wn(s.a)}'s promo fell flat with the audience.";
        if (s.type == "angle") return s.kind switch
        {
            "betrayal" => $"{wn(s.a)} turned on {wn(s.b)}{(r >= 70 ? " — the building was stunned." : ".")}",
            "challenge" => $"{wn(s.a)} laid down the challenge to {wn(s.b)}.",
            "contract" => $"{wn(s.a)} and {wn(s.b)} signed the contract{(r >= 65 ? ", and it ended in a brawl." : ".")}",
            _ => r >= 70 ? $"{wn(s.a)} blindsided {wn(s.b)}, and the crowd erupted." : $"{wn(s.a)} attacked {wn(s.b)} after the segment."
        };
        if (s.winner < 0) return $"The match ended without a winner after {s.time} minutes.";
        if (MULTI.Contains(s.mt))
        {
            string wnr = names(s.sides[s.winner]); string lastTwo = string.Join(" and ", s.sides.Where((_, i) => i != s.winner).Take(2).Select(names));
            return $"{wnr} won the {MT[s.mt].label.ToLower()}{(s.stip == "ladder" ? " by pulling down the prize" : "")}, outlasting {s.sides.Count - 1} others including {lastTwo}, after {s.time} minutes.{(r >= 80 ? " A memorable spectacle." : "")}";
        }
        string win = names(s.sides[s.winner]), los = string.Join(" and ", s.sides.Where((_, i) => i != s.winner).Select(names));
        string stipHow = s.stip switch { "ladder" => "by climbing the ladder", "cage" => "by escaping the cage", "lms" => "as the opponent failed to answer the ten count", "iquit" => "by forcing an \"I quit\"", "tables" => "by putting the opponent through a table", "sub" => "by submission", "iron" => "on falls", _ => null };
        string how = stipHow != null && s.finish == "clean" ? stipHow : s.finish switch { "dusty" => "after the referee reversed the original decision", "sub" => "by submission", "cheat" => "by pinfall with a handful of tights", "dq" => "by disqualification", "co" => "by count-out", "int" => "after outside interference", "nc" => "", _ => "by pinfall" };
        string crowd = r >= 85 ? " An instant classic." : r >= 72 ? " The crowd was hot throughout." : r < 45 ? " The audience never got into it." : "";
        return $"{win} defeated {los} {how} in {s.time} minutes.{crowd}";
    }

    public static double demand(Ev ev, List<Segment> segs)
    {
        var c = G.cos[ev.co]; string R = ev.region;
        var ids = (segs ?? new()).SelectMany(segIds).Distinct().ToList();
        var top = ids.Select(i => popIn(W(i), R)).OrderByDescending(x => x).Take(3).ToList();
        if (segs == null) top = roster(ev.co).Where(w => w.co == ev.co && w.inj <= 0).Select(w => popIn(w, R)).OrderByDescending(x => x).Take(3).ToList(); // planning: assume the top stars appear
        double starF = top.Count > 0 ? clamp(1 + (avg(top) - c.rp[R]) / 90, 0.7, 1.6) : 0.8;
        double hype = segs != null && segs.Count > 0 ? avg(segs.Select(s => maxHeat(segIds(s)))) : 30;
        double bigShow = ev.major ? MAJX[R] * (1 + Math.Max(0, c.rp[R] - 85) / 15) : 1; // the biggest promotions turn their major shows into stadium events
        return baseDemand(c.rp[R]) * REGATT[R] * bigShow * (ev.aTier ? 1.3 : 1) * starF * (1 + hype / 200);
    }
    /// <summary>Weekly-show crowd for a North American promotion of this popularity: about 1,000 at 53, 3,200 at 79, 11,000 at 91.</summary>
    public static double baseDemand(double p)
    {
        double top = Math.Max(0, p - 78);
        return 70 * Math.Exp(p / 20.6 + top * top / 250);
    }

    /// <summary>A show being run segment by segment (live viewing). Not saved.</summary>
    public class LiveShow { public Ev ev; public List<Segment> segs; public ShowResult res; public Dictionary<string, double> before; public int next; public bool done; public double fill; }
    public static LiveShow beginShow(Ev ev, List<Segment> segs)
    {
        var res = new ShowResult { id = ev.id, co = ev.co, name = ev.name, kind = ev.kind, day = ev.day, region = ev.region, lvl = ev.lvl, cap = ev.cap };
        var before = new Dictionary<string, double>(); foreach (var s in segs) foreach (var i in segIds(s)) before[i] = W(i).pop;
        res.att = (int)Math.Round(Math.Min(ev.cap, demand(ev, segs) * rnd(0.85, 1.12)));
        ev.sc = clamp(Math.Log10(Math.Max(res.att, 30)) / 4.6, 0.25, 1) * (ev.lvl >= 3 ? 1.15 : 1);
        ev.stipsUsed = new();
        res.popBefore = new(G.cos[ev.co].rp);
        return new LiveShow { ev = ev, segs = segs, res = res, before = before, fill = (double)res.att / ev.cap };
    }
    public static SegOut runNext(LiveShow L)
    {
        if (L.next >= L.segs.Count) return null;
        var ev = L.ev; int idx = L.next++; var s = L.segs[idx];
        if (s.type == "match") { normSeg(s); if (isNoDQ(s) && s.finish is "dq" or "co") s.finish = "clean"; }
        var ids = segIds(s); var injBefore = ids.Where(i => W(i)?.inj > 0).ToHashSet();
        var holders = !string.IsNullOrEmpty(s.title) && G.titles.TryGetValue(s.title, out var T0) ? new List<string>(T0.holder) : null;
        double r = rateSegment(s, ev);
        if (s.type == "match" && s.stip != "none") ev.stipsUsed[s.stip] = (ev.stipsUsed.TryGetValue(s.stip, out var n) ? n : 0) + 1;
        var o = new SegOut { desc = describe(s), text = narrate(s, r), r = r, type = s.type, main = idx == L.segs.Count - 1 };
        applySegment(s, r, ev, o, idx == L.segs.Count - 1);
        var injured = ids.Where(i => W(i)?.inj > 0 && !injBefore.Contains(i)).ToList();
        commentate(s, r, ev, o, holders, injured, idx, L.segs.Count, L.fill);
        rateStars(s, ev, o);
        L.res.segs.Add(o);
        return o;
    }
    public static ShowResult runShow(Ev ev, List<Segment> segs)
    {
        var L = beginShow(ev, segs);
        while (L.next < segs.Count) runNext(L);
        return finishShow(L);
    }
    public static ShowResult finishShow(LiveShow L)
    {
        while (L.next < L.segs.Count) runNext(L);
        L.done = true;
        var ev = L.ev; var segs = L.segs; var res = L.res; var before = L.before; double fill = L.fill;
        var c = G.cos[ev.co]; string R = ev.region;
        double wsum = 0, rs = 0;
        for (int i = 0; i < res.segs.Count; i++) { var o = res.segs[i]; double wt = o.main ? 2.2 : i == res.segs.Count - 2 ? 1.3 : o.type == "match" ? 1 : 0.8; wsum += wt; rs += o.r * wt; }
        double ov = wsum > 0 ? rs / wsum : 20;
        int used = segs.Sum(s => s.time);
        if (used < ev.len * 0.55) ov -= 6; if (used > ev.len + 10) ov -= 4;
        if (segs.Count < 3) ov -= 8;
        if (fill < 0.35) ov -= 5; else if (fill > 0.95) ov += 2;
        res.overall = Math.Round(clamp(ov, 5, 100)); res.fill = fill;
        res.viewers = ev.lvl >= 3 ? r2(Math.Pow(c.rp[c.home] / 100, 6) * 3 * MARKET[c.home] * (0.75 + res.overall / 250) * (ev.kind == "PPV" ? 0.6 : 1) * (ev.lvl == 5 ? 1.4 : 1)) : 0;
        var allIds = segs.SelectMany(segIds).Distinct().ToList();
        double fee = ev.lvl >= 1 ? tvFee(c, ev.lvl) : 0;
        res.rev = new Revenue
        {
            tv = ev.kind != "PPV" ? Math.Round((fee + (ev.kind == "TV" ? intlFee(c) : 0)) * 10) / 10 : 0,
            gate = r1(res.att * priceFor(ev.cap, R, ev.major) * pricePop(c.rp[R])),
            ppv = ev.kind == "PPV" && ev.lvl >= 1 ? r1(fee * (ev.lvl >= 3 ? 2.6 : 3) * (0.6 + res.overall / 150)) : 0,
            merch = r1(res.att * 0.004 * (1 + (allIds.Count > 0 ? avg(allIds.Select(i => popIn(W(i), R))) : 0) / 50))
        };
        double ppaCost = allIds.Sum(i => { var w = W(i); return w.co == ev.co ? (w.ppa ? w.sal : 0) : askPPA(w, ev.co); });
        double travel = (R != c.home ? rentFor(ev.cap) * 0.6 + allIds.Count * (0.15 + tierOf(c) * 3) : 0) * (ev.tour != null ? 0.45 : 1);
        res.costs = new Costs { prod = prodCost(c, ev.lvl) * (ev.kind == "PPV" ? 2 : 1), venue = venueFor(ev.id) is Venue vv ? (vv.owner == ev.co ? 0 : venueRent(vv)) : rentFor(ev.cap) * (ev.major ? 1.2 : 1), talent = ppaCost, travel = travel };
        res.cost = r1(res.costs.prod + res.costs.venue + res.costs.talent + res.costs.travel);
        double income = res.rev.tv + res.rev.gate + res.rev.ppv + res.rev.merch;
        sponsorShow(ev, segs, res);
        res.profit = r1(income - res.cost); c.money += res.profit; c.weekRev += income; c.weekCost += res.cost;
        led(c, "tv", res.rev.tv); led(c, "gate", res.rev.gate); led(c, "ppv", res.rev.ppv); led(c, "merch (shows)", res.rev.merch);
        led(c, "production", -res.costs.prod); led(c, "venue hire", -res.costs.venue); led(c, "talent (per show)", -res.costs.talent); led(c, "travel", -res.costs.travel);
        c.ratings.Add(res.overall); if (c.ratings.Count > 12) c.ratings.RemoveAt(0);
        exposure(c, ev, res);
        res.popAfter = new(c.rp);
        foreach (var i in allIds) { var w = W(i); if (w == null) continue; double dd = w.pop - before[i]; if (Math.Abs(dd) >= 0.05) res.movers[i] = r1(dd); }
        res.venue = ev.venueName ?? "";
        reviewShow(res, ev, segs);
        G.results[ev.id] = res;
        if (ev.co != G.player)
        {
            var top = res.segs.LastOrDefault();
            if (c.pop >= 30 || ev.kind == "PPV") news($"{evLabel(c, ev.name)}: rated {res.overall} ({grade(res.overall)}). Main event: {(top != null ? top.text : "—")}", ev.co);
            pruneResults(ev.co);
        }
        else pruneResults(ev.co, 40);
        return res;
    }
    static void exposure(Company c, Ev ev, ShowResult res)
    {
        double q = 0.45 + 0.55 * clamp((res.overall - 20) / 45, 0, 1.3);
        double sat(string r) => maxLvl(c) < 3 ? 1 : Math.Max(0.75, 1 - 0.08 * G.cos.Values.Count(o => o != c && o.rp[r] > c.rp[r] && o.rp[r] >= 40 && maxLvl(o) >= 3));
        void move(string r, double T, double k, bool soft) { double d = T - c.rp[r]; c.rp[r] = clamp(c.rp[r] + d * (d < 0 ? k * (soft ? 0 : 0.6) : k), 0.5, 100); }
        double liveCeil = clamp(6 * Math.Log(Math.Max(res.att, 20)) - 7, 0, 62);
        move(ev.region, liveCeil * q, (ev.major ? 0.03 : 0.015) * (ev.tour != null ? 1.6 : 1), true);
        if (ev.lvl > 0) foreach (var r in RK) move(r, Math.Max(ceilFor(ev.lvl, r == c.home, c, r), ev.kind != "LIVE" ? intlCeil(c, r) : 0) * q * sat(r), ev.kind == "PPV" ? 0.011 : ev.kind == "TV" ? 0.006 : 0.0045, false);
        syncCo(c);
    }
    static void pruneResults(string co, int keep = 8)
    {
        var ks = G.results.Where(kv => kv.Value.co == co).OrderBy(kv => kv.Value.day).Select(kv => kv.Key).ToList();
        for (int i = 0; i < ks.Count - keep; i++) G.results.Remove(ks[i]);
    }

    static void applySegment(Segment s, double r, Ev ev, SegOut o, bool main)
    {
        string R = ev.region; var ids = segIds(s); double mult = main ? 1.4 : 1, ppvM = ev.kind == "PPV" ? 1.3 : 1;
        string label = evLabel(G.cos[ev.co], ev.name);
        PushDef PF(Wrestler w) => PUSH[pushOf(w, ev.co)];
        bool multi = s.type == "match" && MULTI.Contains(s.mt);
        foreach (var i in ids)
        {
            var w = W(i); w.last = G.day; w.mor = clamp(w.mor + 2, 0, 100);
            double d = (r - (38 + popIn(w, R) * 0.4)) / 30 * mult * (multi ? 0.4 : 1);
            popAdj(w, d * (d > 0 ? PF(w).gain : PF(w).loss), ev);
            var m = mgrOf(w); if (m != null && d > 0) popAdj(m, d * 0.3, ev);
        }
        void H(Wrestler w, string res) { w.hist.Insert(0, new Hist { d = G.day, e = label, t = o.text, r = r, res = res }); if (w.hist.Count > 15) w.hist.RemoveAt(w.hist.Count - 1); yStat(w, r, res, s); }
        if (s.type == "match")
        {
            int t = s.time;
            foreach (var i in ids) { var w = W(i); w.cond = clamp(w.cond - t * 1.4 * (1.15 - w.a["stamina"] / 30.0), 5, 100); }
            if (s.winner >= 0)
            {
                for (int k = 0; k < s.sides.Count; k++) foreach (var i in s.sides[k])
                    {
                        var w = W(i); if (w == null) continue;
                        if (k == s.winner) { w.rec.w++; popAdj(w, (multi ? (s.mt == "rumble" ? 3 : 1.5) : 0.6) * mult * ppvM * PF(w).gain, ev); w.mom = clamp(w.mom + 6 * ppvM, -50, 50); }
                        else { w.rec.l++; if (!multi) popAdj(w, -(r >= 80 ? 0.15 : 0.5) * mult * PF(w).loss, ev); w.mom = clamp(w.mom - 5, -50, 50); w.mor = clamp(w.mor - 1, 0, 100); }
                        H(w, k == s.winner ? "W" : "L");
                    }
            }
            else foreach (var i in s.sides.SelectMany(x => x)) { var w = W(i); if (w == null) continue; w.rec.d++; H(w, "D"); }
            if (!string.IsNullOrEmpty(s.title) && G.titles.TryGetValue(s.title, out var T) && s.winner >= 0)
            {
                var ws = s.sides[s.winner];
                bool retained = T.holder.Count > 0 && T.holder.All(h => ws.Contains(h));
                if (!retained && s.finish is not ("dq" or "co" or "nc" or "dusty"))
                {
                    var newH = T.tag ? ws.Take(Math.Max(2, T.size)).ToList() : new List<string> { ws[0] };
                    var lastR = T.reigns.LastOrDefault(); if (lastR != null && lastR.to == null) lastR.to = G.day;
                    T.holder = newH; T.since = G.day; T.reigns.Add(new Reign { h = new(newH), n = names(newH), from = G.day, to = null, def = 0 });
                    foreach (var i in newH) { popAdj(W(i), 3, ev); W(i).mom = clamp(W(i).mom + 10, -50, 50); }
                    o.text += $" NEW {T.name.ToUpper()}!"; o.titleChange = true;
                    string msg = $"{names(newH)} won the {T.name} at {label}.";
                    news(msg, ev.co); if (ev.co != G.player && T.tier == 1 && G.cos[ev.co].pop >= 50) mail("News Desk", $"Title change in {G.cos[ev.co].shortName}", msg);
                }
                else { o.text += $" ({T.name} retained)"; var lr = T.reigns.LastOrDefault(); if (retained && lr != null && lr.to == null) lr.def++; }
                T.prestige = clamp(T.prestige + (r - 58) / 22, 5, 100);
            }
            if (!multi) for (int i = 0; i < ids.Count; i++) for (int j = i + 1; j < ids.Count; j++) { var f = feudBetween(ids[i], ids[j]); if (f != null) f.heat = clamp(f.heat + (f.payoff != null && !isPayoffEvent(f, ev) ? 3 : 6) + (r - 55) / 6, 0, 100); }
            foreach (var i in ids)
            {
                var w = W(i); double p = 0.0045 * t / 10 * (w.cond < 50 ? 2 : 1) * (w.a["tough"] < 9 ? 1.5 : 1) * (STIPS.TryGetValue(s.stip ?? "none", out var st) ? st.inj : 1) * (multi ? 0.5 : 1);
                if (rand() < p)
                {
                    w.inj = rand() < 0.05 ? rint(120, 300) : rint(7, 60); o.text += $" {w.name} was {(w.inj >= 120 ? "seriously " : "")}injured during the match."; careerInjury(w, w.inj);
                    if (w.co == G.player) mail("Medical Team", $"{w.name} injured", $"{w.name} picked up an injury during {ev.name} and is expected to miss around {Math.Ceiling(w.inj / 7.0)} week(s).\n\nAny titles they hold remain on them unless you vacate.", wid: w.id);
                }
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(s.b)) { var f = addFeud(ev.co, s.a, s.b, 20); f.heat = clamp(f.heat + (s.type == "angle" ? 14 : 9) + (r - 55) / 8, 0, 100); }
            if (s.type == "angle") { var a = W(s.a); if (a != null) a.mom = clamp(a.mom + 3, -50, 50); }
            foreach (var i in ids) H(W(i), "—");
        }
        storyHook(s, r, ev, o); titleHook(s, o, ev);
        if (s.tref != null) tourResult(s.tref.tid, s.tref.mid, s.winner, r);
        recordMatch(s, r, ev, o.text);
    }

    public static List<Segment> buildCard(Ev ev)
    {
        string co = ev.co, R = ev.region; bool ppv = ev.kind == "PPV";
        var pool = active(co).Where(w => w.cond > 35 && !w.nw && brandOK(w, ev)).Select(w => (w, k: popIn(w, R) + w.mom / 3 + rnd(-8, 8))).OrderByDescending(x => x.k).Select(x => x.w).ToList();
        var used = new HashSet<string>(); var segs = new List<Segment>();
        bool free(Wrestler w) => w != null && !used.Contains(w.id) && w.inj <= 0 && inRoster(w, co) && w.last != G.day && brandOK(w, ev);
        void take(IEnumerable<Wrestler> ws) { foreach (var w in ws) used.Add(w.id); }
        int matches() => segs.Count(s => s.type == "match");
        int nMatch = ppv ? (pool.Count >= 18 ? 7 : 6) : ev.kind == "TV" ? (ev.len >= 150 && pool.Count >= 24 ? 7 : ev.len >= 100 && pool.Count >= 16 ? 6 : 5) : (int)clamp(Math.Floor(pool.Count / 2.4), 3, 6);
        int decide(List<List<string>> sides, Title T = null, TInst inst = null)
        {
            var sc = sides.Select(sd => -repeatPen(sd, inst) + avg(sd.Select(i => popIn(W(i), R) + W(i).mom * 0.5 + PUSH[pushOf(W(i), co)].win * 0.6)) + rnd(0, 22) + (T != null && T.holder.Count > 0 && T.holder.All(h => sd.Contains(h)) ? (ppv ? 10 : 22) : 0)).ToList();
            return sc.IndexOf(sc.Max());
        }
        List<List<string>> S(params Wrestler[] ws) => ws.Select(w => new List<string> { w.id }).ToList();
        // promised blow-offs first
        foreach (var f in G.feuds.Where(f => f.co == co && f.status != "paid" && isPayoffEvent(f, ev)).ToList())
        {
            var a = W(f.a); var b = W(f.b); if (!free(a) || !free(b)) continue;
            take(new[] { a, b }); var sides = S(a, b);
            string T = f.title != null && G.titles.TryGetValue(f.title, out var ft) && ft.holder.Count > 0 && (ft.holder[0] == a.id || ft.holder[0] == b.id) ? f.title : "";
            segs.Add(new Segment { type = "match", mt = "singles", stip = f.stip ?? "none", sides = sides, title = T, time = rint(15, 22), finish = "clean", winner = decide(sides, T != "" ? G.titles[T] : null), big = true });
        }
        aiBookingExtras(ev, segs, free, take, (sides, inst) => decide(sides, null, inst));
        var ts = titlesOf(co).Where(T => T.holder.Count > 0 && T.holder.All(h => free(W(h)))).ToList();
        foreach (var T in ts)
        {
            if (!(ppv ? rand() < 0.8 : rand() < (ev.kind == "TV" ? 0.25 : 0.35))) continue;
            if (!T.holder.All(h => free(W(h)))) continue;
            var hs = T.holder.Select(W).ToList();
            if (T.tag && T.size == 3)
            {
                var ch = pool.Where(w => free(w) && w.g == T.div && !T.holder.Contains(w.id)).Take(3).ToList();
                if (ch.Count < 3) continue; take(hs); take(ch);
                var sides = new List<List<string>> { new(T.holder), ch.Select(w => w.id).ToList() };
                segs.Add(new Segment { type = "match", mt = "trios", sides = sides, title = T.id, time = rint(10, 15), winner = decide(sides, T) });
            }
            else if (T.tag)
            {
                var tm = G.teams.Values.FirstOrDefault(t => t.co == co && t.m.All(m => free(W(m))) && !t.m.Any(m => T.holder.Contains(m) || heldBy(m).Any(x => x.tag)) && W(t.m[0])?.g == T.div);
                if (tm == null) continue; take(hs); take(tm.m.Select(W));
                var sides = new List<List<string>> { new(T.holder), new(tm.m) };
                segs.Add(new Segment { type = "match", mt = "tag", sides = sides, title = T.id, time = rint(10, 16), winner = decide(sides, T) });
            }
            else
            {
                var h0 = hs[0]; var ch = W(T.contender); var f = G.feuds.FirstOrDefault(x => x.a == h0.id || x.b == h0.id);
                if (!free(ch) && f != null) ch = W(f.a == h0.id ? f.b : f.a);
                if (!free(ch) || ch.g != T.div || heldBy(ch.id).Count > 0) ch = pool.FirstOrDefault(w => free(w) && w.g == T.div && w.id != h0.id && heldBy(w.id).Count == 0 && (T.tier == 1 || w.pop < h0.pop + 10));
                if (ch == null) continue; take(new[] { h0, ch });
                var sides = S(h0, ch);
                string stip = ppv && rand() < 0.2 ? pick(new[] { "ladder", "street", "cage", "lms", "iquit" }) : (f != null && isPayoffEvent(f, ev) ? f.stip : "none");
                var tsg = new Segment { type = "match", mt = "singles", stip = stip ?? "none", sides = sides, title = T.id, time = T.tier == 1 ? rint(16, ppv ? 28 : 20) : rint(10, 16), winner = decide(sides, T) };
                if (tsg.winner == 0 && !ppv && (tsg.stip ?? "none") == "none" && rand() < 0.08) tsg.finish = "dusty";
                segs.Add(tsg);
            }
        }
        foreach (var T in titlesOf(co).Where(T => T.holder.Count == 0 && !T.tag))
        {
            var cands = pool.Where(w => free(w) && w.g == T.div && heldBy(w.id).Count == 0).Take(2).ToList();
            if (cands.Count == 2 && (ppv || rand() < 0.5)) { take(cands); var sides = S(cands[0], cands[1]); segs.Add(new Segment { type = "match", sides = sides, title = T.id, time = rint(12, 18), winner = decide(sides) }); }
        }
        foreach (var f in G.feuds.Where(f => f.co == co).ToList())
        {
            if (matches() >= nMatch) break;
            var a = W(f.a); var b = W(f.b); bool pay = isPayoffEvent(f, ev);
            if (free(a) && free(b) && (pay || (ppv && (f.payoff == null || rand() < 0.4)) || rand() < (f.payoff != null ? 0.15 : 0.45)))
            {
                take(new[] { a, b }); var sides = S(a, b);
                segs.Add(new Segment { type = "match", stip = pay ? (f.stip ?? "none") : "none", sides = sides, time = pay ? rint(15, 22) : rint(10, 16), finish = pay ? "clean" : rand() < 0.25 ? pick(new[] { "dq", "int", "cheat" }) : "clean", winner = decide(sides), big = pay });
            }
            else if (free(a) && free(b) && rand() < 0.75)
            {
                take(new[] { a, b }); bool ang = rand() < 0.5;
                segs.Add(new Segment { type = ang ? "angle" : "promo", kind = ang ? (f.payoff != null ? pick(new[] { "attack", "attack", "contract" }) : "challenge") : null, a = a.id, b = b.id, time = rint(4, 8) });
            }
        }
        var tms = G.teams.Values.Where(t => t.co == co && t.m.All(m => free(W(m)))).ToList();
        if (tms.Count >= 2 && matches() < nMatch)
        {
            var sh = tms.Shuffle(); var x = sh[0]; var y = sh[1];
            take(x.m.Concat(y.m).Select(W)); var sides = new List<List<string>> { new(x.m), new(y.m) };
            segs.Add(new Segment { type = "match", mt = "tag", sides = sides, time = rint(8, 13), winner = decide(sides) });
        }
        List<Wrestler> women() => pool.Where(w => free(w) && w.g == "F").ToList();
        int wm = segs.Count(s => s.type == "match" && W(s.sides[0][0])?.g == "F");
        while (wm < (ppv ? 2 : 1) && women().Count >= 2 && matches() < nMatch + 1)
        {
            var ww = women(); take(new[] { ww[0], ww[1] }); var sides = S(ww[0], ww[1]);
            segs.Add(new Segment { type = "match", sides = sides, time = rint(8, 14), winner = decide(sides) }); wm++;
        }
        int guard = 0;
        while (matches() < nMatch && guard++ < 20)
        {
            var fr = pool.Where(free).ToList(); if (fr.Count < 2) break;
            var a = fr[Math.Min(fr.Count - 1, rint(0, 4))]; var bs = fr.Where(x => x.id != a.id && x.g == a.g).ToList();
            int bi = rint(0, 3); var b = bi < bs.Count ? bs[bi] : null;
            if (b == null) { used.Add(a.id); continue; }
            take(new[] { a, b }); var sides = S(a, b);
            segs.Add(new Segment { type = "match", sides = sides, time = ev.len >= 150 ? rint(9, 15) : rint(6, 12), finish = rand() < 0.1 ? "cheat" : "clean", winner = decide(sides) });
        }
        var star = pool.FirstOrDefault(free); if (star != null && !ppv) { used.Add(star.id); segs.Insert(0, new Segment { type = "promo", a = star.id, b = "", time = rint(5, 9) }); }
        double score(Segment s) => s.type != "match" ? -1 : avg(segIds(s).Take(6).Select(i => popIn(W(i), R))) + (!string.IsNullOrEmpty(s.title) ? (G.titles[s.title].tier == 1 ? 30 : 6) : 0) + (s.big ? 40 : 0);
        var first = new List<Segment>();
        if (segs.Count > 0 && segs[0].type == "promo" && string.IsNullOrEmpty(segs[0].b)) { first.Add(segs[0]); segs.RemoveAt(0); }
        var rest = segs.Shuffle();
        if (rest.Count == 0) return first;
        int mainIdx = 0; for (int i = 1; i < rest.Count; i++) if (score(rest[i]) > score(rest[mainIdx])) mainIdx = i;
        var me = rest[mainIdx]; rest.RemoveAt(mainIdx);
        if (me.type == "match") me.time = Math.Max(me.time, ppv ? 22 : 16);
        var card = first.Concat(rest).Append(me).ToList();
        aiCashIns(card, co);
        int tot = card.Sum(s => s.time);
        while (tot > ev.len - 8 && card.Count > 3) { var s = card.FirstOrDefault(x => x.time > 6 && x != me); if (s == null) break; s.time--; tot--; }
        return card;
    }

    // ---------- time ----------
    public static List<Ev> playerPending() => eventsOn(G.player, G.day).Where(e => !G.results.ContainsKey(e.id)).ToList();
    public static void advanceDay()
    {
        foreach (var co in G.cos.Keys.ToList()) if (co != G.player) foreach (var ev in eventsOn(co, G.day)) if (!G.results.ContainsKey(ev.id)) { var card = buildCard(ev); if (card.Count >= 2) runShow(ev, card); }
        G.custom = G.custom.Where(e => e.day >= G.day - 1 || G.results.ContainsKey(e.id)).ToList();
        G.day++;
        tourDaily();
        foreach (var w in G.w.Values)
        {
            w.cond = clamp(w.cond + 6, 0, 100);
            if (w.inj > 0) { w.inj--; if (w.inj == 0 && w.co == G.player) mail("Medical Team", $"{w.name} cleared to compete", $"{w.name} has been medically cleared and is available for booking again.", wid: w.id); }
        }
        if (dow(G.day) == 1) weekly();
    }

    public static void weekly()
    {
        int wk = G.day / 7;
        businessWeekly();
        foreach (var c in G.cos.Values)
        {
            double pay = roster(c.id).Sum(w => w.co == c.id && !w.ppa ? w.sal : 0) / 52;
            // staff, offices, marketing: a fixed base plus a share of what the business turns over
            double overhead = 0.03 + Math.Pow(tierOf(c), 2) * 130 + (0.1 + 0.2 * Math.Min(1, tierOf(c) * 1.5)) * Math.Max(0, c.weekRev); // 10% for a small indie up to 30% for a giant
            c.money -= pay + overhead; c.weekCost += pay + overhead; led(c, "payroll", -pay); led(c, "overhead", -overhead);
            if (c.id == G.player) { G.fin.Add(new FinRow { wk = wk, rev = r1(c.weekRev), cost = r1(c.weekCost), bal = r1(c.money), pay = r1(pay) }); if (G.fin.Count > 104) G.fin.RemoveAt(0); }
            c.weekRev = 0; c.weekCost = 0;
            foreach (var r in RK) c.rp[r] = clamp(c.rp[r] * (0.999 - 0.0008 * Math.Max(0, c.rp[r] - 65) / 30), 0.5, 100); // staying on top takes work
            if (c.id != G.player && c.money < -50 - tierOf(c) * 20000) { c.money = 20 + tierOf(c) * 10000; if (c.pop > 25) news($"{c.shortName} has secured new investment to stay afloat.", c.id); }
            syncCo(c);
        }
        foreach (var w in G.w.Values.ToList())
        {
            w.mom = Math.Round(w.mom * 0.82);
            if (w.co == "FA") { foreach (var r in RK) w.rp[r] = clamp(w.rp[r] * 0.997, 1, 100); syncW(w); continue; }
            var c = G.cos[w.co];
            if (G.day - w.last > 14) { foreach (var r in RK) w.rp[r] = clamp(w.rp[r] * 0.995, 1, 100); }
            else
            {
                foreach (var r in RK) w.rp[r] = clamp(w.rp[r] * 0.998, 1, 100);
                int L = maxLvl(c); if (L >= 3) foreach (var r in RK) { double T = c.rp[r] * 0.8; /* regulars on TV become known to its audience */ if (w.rp[r] < T) w.rp[r] += 0.025 * (T - w.rp[r]) * (L - 2); }
            }
            syncW(w);
            w.wk--;
            if (w.co == G.player)
            {
                if (w.wk == 8 || w.wk == 3) mail("Talent Relations", $"{w.name}: contract expiring", $"{w.name}'s contract expires in {w.wk} weeks. Current deal: {payStr(w)}.\n\nOpen the profile to offer a renewal, or let them walk.", wid: w.id);
                if (w.mor < 30 && rand() < 0.25) mail(w.name, "Unhappy with my position", "I'm not happy with how I'm being used. I want to be on the shows and I want a real storyline. If nothing changes I won't be re-signing.", wid: w.id);
            }
            if (w.wk <= 0)
            {
                if (w.co != G.player && rand() < aiKeepChance(w, G.cos[w.co])) { w.wk = rint(52, 156); double ask = w.ppa ? askPPA(w, w.co) : askSalary(w, w.co); w.sal = w.ppa ? ask : Math.Round(ask * 0.6 + w.sal * 0.4); } // renewals move towards the market rate
                else
                {
                    string old = w.co; leave(w);
                    if (G.cos[old].pop > 35) news($"{w.name} has left {G.cos[old].shortName} after their contract expired.", old);
                    if (old == G.player) mail("Talent Relations", $"{w.name} has left", $"{w.name}'s contract expired and they are now a free agent.", wid: w.id);
                }
            }
        }
        foreach (var f in G.feuds) f.heat -= (3 - 0.4 * (G.cos.TryGetValue(f.co, out var fc) ? fc.creative : 0)) * (isSplit(fc) ? 0.5 : 1);
        G.feuds = G.feuds.Where(f => f.heat > 0 && W(f.a)?.co == f.co && W(f.b)?.co == f.co && (f.co == G.player || G.day - f.start < 84 || (f.payDay.HasValue && G.day <= f.payDay + 2))).ToList();
        foreach (var co in G.cos.Keys) if (co != G.player) aiFeuds(co, roster(co).Count > 30 ? 4 : 2);
        // AI signings
        foreach (var c in G.cos.Values)
        {
            if (c.id == G.player) continue;
            int target = aiTarget(c);
            int need = target - roster(c.id).Count, n = 0, perWeek = need > 10 ? 5 : 3;
            bool canAfford = c.money > -20 - tierOf(c) * 2000;
            while (need-- > 0 && n++ < perWeek && (canAfford || roster(c.id).Count < Math.Max(8, target * 0.7)))
            {
                var fa = G.w.Values.Where(w => w.co == "FA" && (c.ppa ? askPPA(w, c.id) * 30 : askSalary(w, c.id)) < Math.Max(c.money * 0.5, 15 + tierOf(c) * 500) && (c.pop < 45 ? w.home == c.home : true) && (c.id != "NXT" || (w.age <= 32 && w.pop < 66)) && willing(w, c) < 1.6)
                    .Select(w => (w, k: aiValue(w, c) + rnd(-10, 10))).OrderByDescending(x => x.k).Select(x => x.w).FirstOrDefault();
                if (fa == null) break;
                bool ppa = c.ppa; sign(fa, c.id, ppa ? askPPA(fa, c.id) : askSalary(fa, c.id), rint(52, 156), ppa);
                if (c.pop >= 35 || fa.pop >= 45) news($"{c.shortName} has signed {fa.name}.", c.id);
                if (fa.pop > 60) mail("News Desk", $"{fa.name} signs with {c.shortName}", $"Free agent {fa.name} has agreed a deal with {c.name}.", wid: fa.id);
            }
        }
        foreach (var r in RK) { int n = G.w.Values.Count(w => w.co == "FA" && w.gen && w.home == r); while (n++ < 6) genProspect(r); }
        if (wk % 52 == 4)
        {
            foreach (var w in G.w.Values) w.age++;
            foreach (var w in G.w.Values.ToList()) if (w.co == "FA" && w.alt.Count == 0 && (w.age > 52 || (w.gen && w.age > 34 && w.pop < 20))) G.w.Remove(w.id);
            touch();
        }
        venueWeekly();
        backstageWeekly();
        legacyWeekly();
        if (wk % 4 == 1) creativePitch();
        bookingWeekly();
        if (wk % 4 == 2) broadcastMarket();
        if (wk % 4 == 0 && wk > 0) boardReview();
    }

    /// <summary>How an AI promotion values a wrestler: drawing power, ability and youth.</summary>
    public static double aiValue(Wrestler w, Company c)
    {
        double youth = w.age <= 24 ? 10 : w.age <= 28 ? 6 : w.age <= 32 ? 2 : -(w.age - 32) * 1.5;
        return popIn(w, c.home) + overall(w) * 3 + youth + Math.Max(0, (w.pot - overall(w))) * 2;
    }
    static int aiTarget(Company c) => (int)Math.Round(Math.Max(c.target, SIZE_ROSTER[sizeIdx(c)]) * (isSplit(c) ? 1.4 : 1));
    /// <summary>Chance an AI promotion renews an expiring contract: keep valued wrestlers, let fringe veterans go when the roster is full.</summary>
    public static double aiKeepChance(Wrestler w, Company c)
    {
        if (w.age >= 52) return 0.15;
        var ros = roster(c.id).Where(x => x.co == c.id).ToList();
        int target = aiTarget(c);
        var vals = ros.Select(x => aiValue(x, c)).OrderBy(x => x).ToList();
        double rank = vals.Count > 1 ? vals.Count(v => v < aiValue(w, c)) / (double)(vals.Count - 1) : 1; // 0 = least valued, 1 = most
        bool broke = c.money < -20 - tierOf(c) * 2000;
        double p = ros.Count > target * 1.05 ? 0.25 + 0.7 * rank : ros.Count < target * 0.95 ? 0.9 : 0.55 + 0.4 * rank;
        if (w.age >= 45) p *= 0.75;
        if (broke) p *= 0.6;
        return clamp(p, 0.05, 0.97);
    }

    public static void broadcastMarket()
    {
        foreach (var c in G.cos.Values)
        {
            int L = maxLvl(c); double home = c.rp[c.home];
            if (L >= 2 && home < THRESH[L] - 14)
            {
                int nl = L - 1; foreach (var s in c.shows) if (s.lvl > nl) s.lvl = nl; if (c.ppv != null && c.ppv.lvl > nl) c.ppv.lvl = nl; c.dist = Math.Min(c.dist, nl);
                if (c.id == G.player) mail("Broadcast partner", "Your broadcast deal has been downgraded", $"With popularity falling to {f0(home)} in {REGIONS[c.home]}, your partner has moved you down to: {LVL[nl]}.", go: "company");
                continue;
            }
            if (L >= 3) foreach (var r in RK)
                {
                    if (r == c.home) continue; int cur = c.intl.TryGetValue(r, out var cv) ? cv : 0;
                    if (cur >= 2 && c.rp[r] < THRESH[cur] - 26) { c.intl[r] = cur - 1; if (c.id == G.player) mail("Broadcast partner", $"{REGIONS[r]} deal downgraded", $"Your {REGIONS[r]} partner has cut back to: {LVL[cur - 1]}.", go: "company"); continue; }
                    int il = Math.Max(2, cur + 1); if (il > 4 || il > L || sizeIdx(c) < 4 || c.rp[r] < THRESH[il] - 16 || avg(c.ratings) < OFFER_RATING[il]) continue;
                    if (c.id == G.player)
                    {
                        string key = r + il; if (G.offers.ContainsKey(key)) continue; G.offers[key] = true;
                        mail("Broadcast partner", $"Offer: {LVL[il]} in {REGIONS[r]}", $"A broadcaster in {REGIONS[r]} wants to air {c.shortName}'s television.\n\nEstimated fee: {money(intlFeeFor(c, r, il))} per weekly show at today's popularity there ({f0(c.rp[r])}).\n\nThis is how a promotion breaks into new countries without moving there.", offer: il, region: r);
                    }
                    else if (il <= 3 && sizeIdx(c) >= 4 && rand() < 0.02) { c.intl[r] = il; if (c.pop >= 40) news($"{c.shortName} lands a {LVL[il].ToLower()} deal in {REGIONS[r]}.", c.id); }
                }
            if (L >= 5 || L < 1) continue;
            int nl2 = L + 1;
            if (home < THRESH[nl2] || (nl2 == 5 && power(c) < 54) || avg(c.ratings) < OFFER_RATING[nl2]) continue;
            if (c.id == G.player)
            {
                if (G.offers.ContainsKey(nl2.ToString())) continue; G.offers[nl2.ToString()] = true;
                mail("Broadcast partner", $"Offer: {LVL[nl2]}", $"A {LVL[nl2].ToLower()} partner wants to carry {c.shortName}.\n\nEstimated fee: {money(tvFee(c, nl2))} per broadcast (rises and falls with your popularity).\nProduction costs at this level: about {money(prodCost(c, nl2))} per broadcast.\nReach: up to {CEIL[nl2][0]} popularity at home and {CEIL[nl2][1]} abroad from great shows.\n\n{(nl2 >= 3 ? "This needs a weekly television show. If you don’t have one, accepting will create it." : "All your events will stream on the partner platform.")}", offer: nl2);
            }
            else if (rand() < 0.12) acceptOffer(c, nl2);
        }
    }
    public static void acceptOffer(Company c, int nl)
    {
        if (nl <= 2) { c.dist = nl; foreach (var s in c.shows) s.lvl = Math.Max(s.lvl, nl); if (c.ppv != null) c.ppv.lvl = Math.Max(c.ppv.lvl, nl); }
        else
        {
            var weeklyShows = c.shows.Where(s => s.every == 1).ToList();
            if (weeklyShows.Count > 0) foreach (var s in weeklyShows) s.lvl = Math.Max(s.lvl, nl);
            else c.shows.Add(new Show { name = c.shortName + " Weekly", dow = 4, every = 1, off = 0, lvl = nl, cap = VENUES[Math.Max(2, venueIdx(demand(new Ev { co = c.id, region = c.home }, null) * 0.8))].cap, len = 120 });
            foreach (var s in c.shows) if (s.every != 1) s.lvl = Math.Max(s.lvl, Math.Min(nl, 2));
            if (c.ppv != null) c.ppv.lvl = Math.Max(c.ppv.lvl, nl);
            else c.ppv = new Ppv { dow = 0, every = 4, off = (G.day / 7 + 2) % 4, lvl = nl, cap = VENUES[Math.Min(9, venueIdx(demand(new Ev { co = c.id, region = c.home, major = true }, null)))].cap, len = 180, names = new() { c.shortName + " Uprising", c.shortName + " Breakthrough", c.shortName + " Summer Slaughter", c.shortName + " Final Chapter", c.shortName + " Homecoming", c.shortName + " Supershow" } };
            c.dist = Math.Max(c.dist, 2);
        }
        if (c.pop >= 25) news($"{c.shortName} has agreed a {LVL[nl].ToLower()} deal.", c.id);
    }

    public static void leave(Wrestler w, string co = null)
    {
        co ??= w.co; if (co == "FA") return;
        w.alt.Remove(co);
        if (w.co == co)
        {
            if (w.alt.Count > 0) { w.co = w.alt[0]; w.alt.RemoveAt(0); w.ppa = true; w.sal = askPPA(w, w.co); w.wk = rint(26, 104); }
            else { w.co = "FA"; w.sal = 0; w.wk = 0; w.ppa = false; }
        }
        foreach (var t in G.titles.Values) if (t.co == co && t.holder.Contains(w.id)) vacate(t);
        foreach (var t in G.teams.Values.ToList()) if (t.co == co && t.m.Contains(w.id)) G.teams.Remove(t.id);
        G.feuds = G.feuds.Where(f => !(f.co == co && (f.a == w.id || f.b == w.id))).ToList(); touch();
    }
    public static void vacate(Title t)
    {
        var lastR = t.reigns.LastOrDefault(); if (lastR != null && lastR.to == null) lastR.to = G.day; t.holder = new();
        if (G.cos[t.co].pop > 30) news($"The {t.name} has been vacated.", t.co);
    }
    public static string sign(Wrestler w, string co, double sal, int wk, bool ppa)
    {
        if (ppa && w.co != "FA" && w.co != co && w.ppa) { if (!w.alt.Contains(co)) w.alt.Add(co); w.mor = clamp(w.mor + 5, 0, 100); touch(); return "nonexclusive"; }
        if (w.co != "FA" && w.co != co) { string prev = w.co; leave(w, w.co); if (w.co != "FA" && w.co != co && !w.alt.Contains(w.co)) w.alt.Add(w.co); }
        w.alt.Remove(co);
        if (!ppa) foreach (var a in w.alt.ToList()) leave(w, a);
        w.co = co; w.ppa = ppa; w.sal = sal; w.wk = wk; w.mor = clamp(w.mor + 10, 0, 100); w.last = G.day - 1; w.br = 0; assignBrand(w, G.cos[co]); touch();
        return "signed";
    }

    public static void boardReview()
    {
        var c = G.cos[G.player]; double ar = avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 6)));
        double profit = G.fin.Skip(Math.Max(0, G.fin.Count - 4)).Sum(f => f.rev - f.cost);
        double broke = -25 - G.startMoney * 0.25;
        if (G.owner)
        {
            if (c.money < broke) { G.over = true; mail("Your accountant", "Bankrupt", $"{c.name} has run out of money and can't pay its debts. The promotion has closed."); }
            else if (c.money < 0) mail("Your accountant", "Cash warning", $"You're overdrawn at {money(c.money)}. If it falls below {money(broke)} the promotion goes under. Cut costs: smaller venues, fewer or cheaper talent.", go: "fin");
            return;
        }
        int tgt = boardTarget(c);
        double d = clamp((ar - tgt) * 0.9, -12, 10) + (profit >= 0 ? 3 : -4) + (c.money < 0 ? -10 : 0);
        G.board = Math.Round(clamp(G.board + d, 0, 100));
        string mood = G.board >= 75 ? "delighted with" : G.board >= 55 ? "satisfied with" : G.board >= 35 ? "concerned about" : "very unhappy with";
        mail("Board of Directors", "Monthly board review", $"The board is {mood} the direction of the company.\n\nAverage show rating (recent): {f1(ar)} (target {tgt})\nProfit over the last 4 weeks: {money(profit)}\nBank balance: {money(c.money)}\n\nBoard confidence: {G.board}%{(G.board < 25 ? "\n\nThis is a warning: if things do not improve quickly, the board will look for a new booker." : "")}", go: "company");
        if (G.board <= 8 || c.money < -tierOf(c) * 40000 - 50) { G.over = true; mail("Board of Directors", "You have been relieved of your duties", "The board has decided to part ways with you. Thank you for your service."); }
    }

    public record OfferResult(bool ok, string msg, double counter = 0);
    public static OfferResult evalOffer(Wrestler w, double amt, int wk, bool ppa)
    {
        double ask = ppa ? askPPA(w, G.player) : askSalary(w, G.player); var c = G.cos[G.player];
        if (w.co != "FA" && w.co != G.player && w.wk > 8) return new(false, $"{w.name} is under contract with {G.cos[w.co].shortName} for another {w.wk} weeks and won't negotiate until 8 weeks remain.");
        if (w.co == G.player && w.wk > 26) return new(false, $"{w.name} still has {w.wk} weeks on their deal and doesn't want to renegotiate yet.");
        double f = 1 - Math.Max(0, c.pop - 60) / 300;
        if (w.co == G.player) f += (60 - w.mor) / 150;
        if (wk >= 104 && w.age > 38) f -= 0.05; if (wk <= 26) f += 0.05;
        if (ppa && w.co != "FA" && w.co != G.player && G.cos.TryGetValue(w.co, out var oc) && !oc.ppa) f += 0.25;
        double need = r2(ask * f);
        string unit = ppa ? " per appearance" : "/yr";
        if (amt >= need) return new(true, $"{w.name} has accepted {money(amt)}{unit} for {wk} weeks.");
        if (amt >= need * 0.85) return new(false, $"{w.name}'s people say they're close, but want {money(need)}{unit}.", need);
        return new(false, $"{w.name} rejected the offer. They're looking for something nearer {money(need)}{unit}.");
    }
}
