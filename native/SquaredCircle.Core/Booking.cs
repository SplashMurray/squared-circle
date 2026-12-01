// Booking depth: pushes, gimmicks, managers, stipulations, storylines, contenders, briefcases and brands.
// Ported from src/booking.js and the brand helpers in src/backstage.js.
using System.Text.RegularExpressions;
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static partial class Sim
{
    // ---------- push ----------
    public static string pushOf(Wrestler w, string co = null) => co == null || w.co == co ? (w.push ?? "MC") : "MC";
    public static Dictionary<string, string> pushRanks(string co)
    {
        var ros = roster(co).Where(w => w.co == co && !w.nw).OrderByDescending(w => w.pop).ToList(); var m = new Dictionary<string, string>();
        for (int i = 0; i < ros.Count; i++) { double f = (double)i / Math.Max(1, ros.Count); m[ros[i].id] = f < 0.08 ? "ME" : f < 0.25 ? "UM" : f < 0.6 ? "MC" : f < 0.85 ? "LC" : "JB"; }
        return m;
    }
    public static void autoPushes(string co) { foreach (var kv in pushRanks(co)) G.w[kv.Key].push = kv.Value; }

    // ---------- formats ----------
    public static Segment normSeg(Segment s)
    {
        if (s.type != "match") { s.kind ??= "attack"; return s; }
        if (s.mt is "ladder" or "street" or "cage") { s.stip = s.mt; s.mt = "singles"; }
        if (s.mt == "six") s.mt = "trios";
        if (s.mt == null || !MT.ContainsKey(s.mt)) s.mt = "singles";
        s.stip ??= "none"; if (!STIPS.ContainsKey(s.stip)) s.stip = "none";
        return s;
    }
    public static bool isNoDQ(Segment s) => s.type == "match" && STIPS.TryGetValue(s.stip ?? "none", out var st) && st.noDQ;

    // ---------- gimmicks ----------
    public static string gimBase(string name)
    {
        if (name != null && GIMMICKS.ContainsKey(name)) return name;
        foreach (var (re, k) in GIM_ALIAS) if (Regex.IsMatch(name ?? "", re, RegexOptions.IgnoreCase)) return k;
        return null;
    }
    public static int? gimFit(Wrestler w, string name)
    {
        var b = gimBase(name); if (b == null) return null; var g = GIMMICKS[b];
        double f = avg(g.attrs.Select(k => w.a[k])) * 5; if (g.align != null && w.align != "T" && g.align != w.align) f -= 12;
        return (int)clamp(Math.Round(f), 10, 98);
    }
    public static void setGimmick(Wrestler w, string name, bool fresh = false)
    {
        int fit = gimFit(w, name) ?? 50; w.gim = new Gimmick { name = name, r = Math.Round(fresh ? fit * 0.5 + 10 : fit * 0.8 + 8), fit = fit };
    }
    public static int gimR(Wrestler w) => w?.gim != null ? (int)Math.Round(w.gim.r) : 45;
    public static Wrestler mgrOf(Wrestler w) => w?.mgr != null && G.w.TryGetValue(w.mgr, out var m) && inRoster(m, w.co) ? m : null;

    // ---------- rating hooks ----------
    public static double multiRating(Segment s, Ev ev, List<Wrestler> ws, string R)
    {
        var irs = ws.Select(w => inRing(w) * 5).OrderByDescending(x => x).Take(6);
        var pops = ws.Select(w => popIn(w, R)).OrderByDescending(x => x).Take(6);
        double r = avg(irs) * 0.45 + avg(pops) * 0.3 + 14; int n = ws.Count, t = s.time;
        if (s.mt == "rumble") { r += ev.kind == "PPV" ? 8 : 2; if (n < 15) r -= 6; if (t < 35) r -= 6; }
        else if (s.mt == "br") { r += 3; if (t < 10) r -= 5; }
        else if (t < 12) r -= 5;
        return r;
    }
    public static double bookingAdjust(Segment s, Ev ev, double r, List<Wrestler> ws, bool det)
    {
        if (s.type == "match")
        {
            normSeg(s); var st = STIPS[s.stip];
            if (s.stip != "none")
            {
                r += st.bonus * (ev.kind == "PPV" ? 1 : 0.5);
                if (st.attr != null) { double v = avg(ws.Select(w => w.a[st.attr])); r += v >= 14 ? 2 : v <= 8 ? -3 : 0; }
                if (s.stip == "iron" && s.time < 25) r -= 4;
                if (!det && ev.stipsUsed.TryGetValue(s.stip, out var used)) r -= 3 * used;
            }
            r += (avg(ws.Select(w => (double)gimR(w))) - 50) / 20;
            if (ws.Any(w => mgrOf(w) != null) && s.finish is "cheat" or "int") r += 2;
            if (!string.IsNullOrEmpty(s.title) && G.titles.TryGetValue(s.title, out var T) && T.contender != null && segIds(s).Contains(T.contender)) r += 3;
            if (s.mt == "cashin") r = Math.Max(r, 58) + 6;
            var f = storyMatch(s, ev);
            if (f != null && isPayoffEvent(f, ev)) r += f.heat / 8 + (f.beats.Count >= 3 ? 3 : 0) + (f.stip != null && f.stip != "none" && s.stip == f.stip ? 3 : 0) - f.spoil * 3;
        }
        else
        {
            var w = W(s.a); var m = mgrOf(w);
            r += (gimR(w) - 50) / 6.0;
            if (m != null && s.type == "promo") r = Math.Max(r, r + (entV(m) - entV(w)) * 2.5 + 2);
            if (s.type == "angle" && s.kind == "betrayal" && !string.IsNullOrEmpty(s.b))
            {
                var tm = teamOf(s.a); bool st = G.stables.Values.Any(x => x.m.Contains(s.a) && x.m.Contains(s.b));
                if ((tm != null && tm.m.Contains(s.b)) || st) r += 8;
            }
        }
        return r;
    }
    public static double backstageAdjust(Segment s, Ev ev, double r, List<Wrestler> ws, bool det)
    {
        if (ws.Count == 0) return r;
        r += clamp((avg(ws.Select(w => w.mor)) - 55) / 12, -3, 1.5);
        if (s.type == "match") r += G.cos[ev.co].agentB;
        return r;
    }

    // ---------- storylines ----------
    public static Feud storyMatch(Segment s, Ev ev)
    {
        if (s.type != "match" || MULTI.Contains(s.mt)) return null;
        var ids = segIds(s);
        return G.feuds.FirstOrDefault(f => f.co == ev.co && ids.Contains(f.a) && ids.Contains(f.b) && s.sides.FindIndex(sd => sd.Contains(f.a)) != s.sides.FindIndex(sd => sd.Contains(f.b)));
    }
    public static bool isPayoffEvent(Feud f, Ev ev) => f.payoff != null && (f.payoff == ev.id || (f.payDay.HasValue && ev.day >= f.payDay && ev.kind == "PPV"));
    public static Ev nextMajor(string co, int from, int within = 75) => upcoming(co, from, within).FirstOrDefault(e => e.kind == "PPV");
    public static void planPayoff(Feud f, Ev ev, string stip = null, string title = null)
    {
        if (ev != null) { f.payoff = ev.id; f.payDay = ev.day; f.payName = ev.name; }
        f.stip = stip ?? f.stip ?? "none"; if (title != null) f.title = title; f.status = "build";
    }
    public static void storyHook(Segment s, double r, Ev ev, SegOut o)
    {
        var ids = segIds(s);
        foreach (var f in G.feuds)
        {
            if (f.co != ev.co || f.status == "paid" || !(ids.Contains(f.a) && ids.Contains(f.b))) continue;
            f.beats.Add(new Beat { d = G.day, t = o.desc, r = r }); if (f.beats.Count > 14) f.beats.RemoveAt(0);
            if (s.type == "match" && !MULTI.Contains(s.mt) && s.sides.FindIndex(sd => sd.Contains(f.a)) != s.sides.FindIndex(sd => sd.Contains(f.b)))
            {
                if (isPayoffEvent(f, ev))
                {
                    f.status = "paid"; f.ended = G.day;
                    G.fotY.Add(new FeudOfYear { y = yearOf(G.day), a = f.a, b = f.b, an = wn(f.a), bn = wn(f.b), co = f.co, s = f.heat + r + f.beats.Count * 2 }); if (G.fotY.Count > 60) G.fotY.RemoveAt(0);
                    if (s.winner >= 0) foreach (var i in s.sides[s.winner]) popAdj(W(i), 2 + f.heat / 40, ev);
                    o.text += $" The {wn(f.a)}–{wn(f.b)} storyline paid off{(f.heat >= 70 ? " in front of a red-hot crowd" : "")}.";
                    if (G.cos[ev.co].pop >= 35 || ev.co == G.player) news($"{wn(f.a)} vs {wn(f.b)} delivered its blow-off at {G.cos[ev.co].shortName} {ev.name}.", ev.co);
                }
                else if (f.payoff != null) f.spoil++;
            }
        }
        if (s.type == "angle" && !string.IsNullOrEmpty(s.b))
        {
            var a = W(s.a); var f = feudBetween(s.a, s.b);
            if (s.kind == "betrayal" && a != null)
            {
                var tm = G.teams.Values.FirstOrDefault(t => t.m.Contains(s.a) && t.m.Contains(s.b));
                if (tm != null) { G.teams.Remove(tm.id); o.text += $" {tm.name} are finished."; }
                foreach (var st in G.stables.Values) if (st.m.Contains(s.a) && st.m.Contains(s.b)) { st.m.Remove(s.a); o.text += $" {a.name} has been thrown out of {st.name}."; }
                a.align = a.align == "F" ? "H" : "F"; a.mom = clamp(a.mom + 10, -50, 50);
                o.text += $" {a.name} has turned {ALIGN[a.align].ToLower()}!";
                if (f != null) f.heat = clamp(f.heat + 18, 0, 100);
            }
            else if (s.kind == "challenge" && f != null && f.payoff == null) { planPayoff(f, nextMajor(ev.co, G.day + 1)); if (f.payName != null) o.text += $" The match is set for {f.payName}."; }
            else if (s.kind == "contract" && f != null) { f.heat = clamp(f.heat + 6, 0, 100); if (f.payoff == null) planPayoff(f, nextMajor(ev.co, G.day + 1)); }
        }
    }
    public static void storyWeekly()
    {
        foreach (var f in G.feuds.ToList())
        {
            if (f.status == "paid" && G.day - (f.ended ?? G.day) > 6) { G.feuds.Remove(f); continue; }
            if (f.status != "paid" && f.payDay.HasValue && G.day > f.payDay + 1 && f.payoff != null && G.results.ContainsKey(f.payoff))
            {
                var c = G.cos[f.co]; c.rp[c.home] = Math.Max(0.5, c.rp[c.home] - 0.4); syncCo(c);
                foreach (var i in new[] { f.a, f.b }) { var w = W(i); if (w != null) w.mor = clamp(w.mor - 5, 0, 100); }
                if (f.co == G.player) mail("Head of Creative", $"{wn(f.a)} vs {wn(f.b)} never happened", $"Fans were promised {wn(f.a)} vs {wn(f.b)} at {f.payName}, and it didn't happen. The storyline has collapsed and the crowd feels cheated.\n\nPopularity took a small hit and both wrestlers are unhappy.");
                G.feuds.Remove(f); continue;
            }
            if (f.co != G.player && f.payoff == null) planPayoff(f, nextMajor(f.co, G.day + 7), rand() < 0.3 ? pick(new[] { "street", "cage", "lms", "ladder", "iquit", "tables" }) : "none");
        }
    }

    // ---------- contenders & briefcases ----------
    public static Title topTitle(string co, string div, string not = null) => titlesOf(co).Where(t => !t.tag && t.div == div && t.tier == 1 && t.id != not).OrderByDescending(t => t.prestige).FirstOrDefault();
    public static void titleHook(Segment s, SegOut o, Ev ev)
    {
        if (s.type != "match" || s.winner < 0) return;
        var ws = s.sides[s.winner];
        if (!string.IsNullOrEmpty(s.contender) && G.titles.TryGetValue(s.contender, out var C) && ws.Count == 1 && !C.holder.Contains(ws[0])) { C.contender = ws[0]; o.text += $" {wn(ws[0])} is now #1 contender for the {C.name}."; }
        if (!string.IsNullOrEmpty(s.title) && G.titles.TryGetValue(s.title, out var T) && T.contender != null && segIds(s).Contains(T.contender)) T.contender = null;
        if (s.mt == "cashin") { var h = W(s.sides[0][0]); if (h != null) { h.@case = null; o.text = $"{h.name} CASHED IN! " + o.text; } }
    }
    public static void aiCashIns(List<Segment> card, string co)
    {
        for (int i = 0; i < card.Count; i++)
        {
            var s = card[i]; if (s.type != "match" || string.IsNullOrEmpty(s.title)) continue;
            var T = G.titles[s.title]; if (T.tier != 1 || T.tag) continue;
            var holder = G.w.Values.FirstOrDefault(w => w.@case == T.id && inRoster(w, co) && w.inj <= 0 && !card.Any(x => segIds(x).Contains(w.id)));
            if (holder == null || rand() > 0.22) continue;
            var champSide = s.winner >= 0 ? s.sides[s.winner] : s.sides[0];
            card.Insert(i + 1, new Segment { type = "match", mt = "cashin", sides = new() { new() { holder.id }, new() { champSide[0] } }, title = T.id, winner = rand() < 0.85 ? 0 : 1, time = rint(1, 4) });
            i++;
        }
    }

    // ---------- brands ----------
    public static bool isSplit(Company c) => c?.brands != null && c.shows.Select(s => s.brand).Where(b => b != 0).Distinct().Count() >= 2;
    public static string brandName(Company c, int b) => c?.brands != null && c.brands.TryGetValue(b.ToString(), out var x) ? x.n : "";
    public static bool brandOK(Wrestler w, Ev ev) { if (ev.brand == 0 || w.br == 0 || w.co != ev.co) return true; return w.br == ev.brand || !isSplit(G.cos[ev.co]); }
    public static void assignBrand(Wrestler w, Company c)
    {
        if (!isSplit(c) || w.co != c.id) return;
        var ks = c.brands.Keys.Select(int.Parse).ToList();
        w.br = ks.OrderBy(k => roster(c.id).Count(x => x.br == k && x.g == w.g)).First();
    }

    // ---------- weekly ----------
    public static void bookingWeekly()
    {
        int wk = G.day / 7;
        if (wk % 4 == 1) foreach (var co in G.cos.Keys) if (co != G.player) autoPushes(co);
        var ranks = pushRanks(G.player);
        foreach (var w in roster(G.player))
        {
            if (w.co != G.player || w.nw || !ranks.ContainsKey(w.id)) continue;
            int diff = Array.IndexOf(PUSHK, w.push ?? "MC") - Array.IndexOf(PUSHK, ranks[w.id]);
            if (diff >= 2 && w.mor < 40 && rand() < 0.15) mail(w.name, "I deserve a bigger push", $"I'm one of the most popular people on this roster and I'm being booked as {PUSH[w.push ?? "MC"].label.ToLower()}. The fans want to see me higher up the card.", wid: w.id);
        }
        foreach (var w in G.w.Values)
        {
            if (w.gim != null && G.day - w.last <= 7)
            {
                double fit = gimFit(w, w.gim.name) ?? (w.gim.fit > 0 ? w.gim.fit : w.gim.r);
                int cr = G.cos.TryGetValue(w.co, out var c) ? c.creative : 0;
                w.gim.r = clamp(w.gim.r + (fit - w.gim.r) * 0.06 * (1 + 0.25 * cr), 5, 100);
            }
            if (w.@case != null && G.day - w.caseDay > 365) { w.@case = null; if (w.co == G.player) mail("Head of Creative", $"{w.name}'s briefcase has expired", $"{w.name} never cashed in, and the contract has run out.", wid: w.id); }
        }
        storyWeekly();
    }
    public static void bookingInit()
    {
        foreach (var co in G.cos.Keys) autoPushes(co);
        foreach (var w in G.w.Values) if (w.gim == null)
                setGimmick(w, w.nw ? "Manager" : w.style == "L" ? (w.align == "H" ? "Rudo" : "Técnico") : w.style == "P" ? "Monster" : w.style == "E" ? (w.align == "H" ? "Cocky Heel" : "Rock Star") : w.align == "H" ? "Bad Ass" : "Underdog");
        foreach (var f in G.feuds) if (f.co != G.player) planPayoff(f, nextMajor(f.co, G.day + 7));
    }
}
