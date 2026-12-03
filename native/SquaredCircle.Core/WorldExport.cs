// World editor support: editing helpers for the live game, and saving the current world as a new database
// (same format as data/world.json, so it can be picked on the start screen like any imported database).
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static class WorldEdit
{
    static GameState G => Sim.G;

    // ---------- creating and removing things in the live game ----------
    public static Wrestler NewWrestler(string name, string g, string co)
    {
        var w = Sim.makeWrestler(name, g, 25, "USA", "A", 20, 45, "F", "FA");
        w.pot = Sim.rollPot(w); w.ys = new YStat { p0 = w.pop }; w.peak = w.pop;
        Sim.setGimmick(w, w.align == "H" ? "Bad Ass" : "Underdog");
        if (co != "FA" && G.cos.ContainsKey(co)) Sim.sign(w, co, G.cos[co].ppa ? Sim.askPPA(w, co) : Sim.askSalary(w, co), 104, G.cos[co].ppa);
        G.edited = true; return w;
    }
    public static Company NewCompany(string name, string shortName, string region)
    {
        string id = new string((shortName ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray()); if (id == "") id = "NEW"; if (id.Length > 8) id = id[..8];
        while (G.cos.ContainsKey(id) || id == "FA" || id == "RET") id += "X";
        var c = new Company { id = id, name = name, shortName = shortName, home = region, @base = REGIONS[region], money = 50, target = 12, ppa = true, color = "#4a90d9" };
        foreach (var r in RK) c.rp[r] = r == region ? 10 : 1;
        c.shows.Add(new Show { name = shortName + " Live", dow = 6, every = 2, lvl = 0, cap = 300, len = 120 });
        Sim.setupCompany(c); G.edited = true; return c;
    }
    /// <summary>Closes a promotion: everyone becomes a free agent and its titles, teams, stables and storylines go.</summary>
    public static void CloseCompany(Company c)
    {
        if (c.id == G.player) return;
        foreach (var w in Sim.roster(c.id).ToList()) Sim.leave(w, c.id);
        foreach (var t in Sim.titlesOf(c.id)) G.titles.Remove(t.id);
        foreach (var k in G.teams.Where(x => x.Value.co == c.id).Select(x => x.Key).ToList()) G.teams.Remove(k);
        foreach (var k in G.stables.Where(x => x.Value.co == c.id).Select(x => x.Key).ToList()) G.stables.Remove(k);
        G.feuds.RemoveAll(f => f.co == c.id); G.custom.RemoveAll(e => e.co == c.id);
        foreach (var k in G.tdefs.Where(x => x.Value.co == c.id).Select(x => x.Key).ToList()) G.tdefs.Remove(k);
        foreach (var k in G.tinst.Where(x => x.Value.co == c.id).Select(x => x.Key).ToList()) G.tinst.Remove(k);
        foreach (var s in G.staff.Values) if (s.co == c.id) s.co = "FA";
        G.cos.Remove(c.id); Sim.touch(); G.edited = true;
        Sim.news($"{c.name} has closed its doors.", null);
    }
    public static Title NewTitle(string co, string name, string div, bool tag, int tier)
    {
        var id = Sim.nid("c"); var t = new Title { id = id, co = co, name = name, div = div, tag = tag, size = tag ? 2 : 1, tier = tier, prestige = 30 };
        G.titles[id] = t; G.edited = true; return t;
    }
    /// <summary>Puts the title on new holders (empty = vacant), keeping the lineage tidy.</summary>
    public static void SetHolders(Title t, List<string> ids)
    {
        ids = ids.Where(i => !string.IsNullOrEmpty(i)).Distinct().ToList();
        if (ids.SequenceEqual(t.holder)) return;
        var last = t.reigns.LastOrDefault(); if (last != null && last.to == null) last.to = G.day;
        t.holder = ids;
        if (ids.Count > 0) { t.since = G.day; t.reigns.Add(new Reign { h = new(ids), n = Sim.names(ids), from = G.day }); }
        G.edited = true;
    }
    public static void SetCompany(Wrestler w, string co, double sal, int wk, bool ppa)
    {
        if (co == w.co) { w.sal = sal; w.wk = wk; w.ppa = ppa; return; }
        if (co == "FA") { Sim.leave(w, w.co); foreach (var a in w.alt.ToList()) Sim.leave(w, a); }
        else Sim.sign(w, co, sal, wk, ppa);
        Sim.touch(); G.edited = true;
    }
    public static void Delete(Wrestler w) { Sim.retire(w); G.edited = true; }

    // ---------- saving the world as a database ----------
    /// <summary>Exports the current world (as it stands today) in the database format. Today becomes the new start date.</summary>
    public static string Export(string title)
    {
        int d0 = G.day; while (dow(d0) != 1) d0++; // databases start on a Monday
        var startDate = dateOf(d0);
        var ws = G.w.Values.Where(w => w.co != "RET").ToList();
        var idx = new Dictionary<string, int>(); for (int i = 0; i < ws.Count; i++) idx[ws[i].id] = i;
        JsonArray Ids(IEnumerable<string> l) => new(l.Where(idx.ContainsKey).Select(i => (JsonNode)idx[i]).ToArray());
        JsonArray Rp(Dictionary<string, double> rp) => new(RK.Select(r => (JsonNode)Math.Round(rp.TryGetValue(r, out var v) ? v : 1, 1)).ToArray());
        JsonArray Attrs(Wrestler w) => new(WA.Select(k => (JsonNode)w.a[k]).ToArray());

        var cos = new JsonArray();
        foreach (var c in G.cos.Values.OrderByDescending(Sim.power))
        {
            var rp = new JsonObject(); foreach (var r in RK) rp[r] = Math.Round(c.rp[r], 1);
            var shows = new JsonArray(c.shows.Select(s => { var o = new JsonObject { ["name"] = s.name, ["dow"] = s.dow, ["every"] = s.every, ["off"] = ((s.off - d0 / 7) % s.every + s.every) % s.every, ["lvl"] = s.lvl, ["cap"] = s.cap, ["len"] = s.len }; if (s.brand != 0) o["brand"] = s.brand; return (JsonNode)o; }).ToArray());
            JsonObject ppv = null;
            if (c.ppv != null)
            {
                var bm = new JsonObject(); if (c.ppv.byMonth != null) foreach (var kv in c.ppv.byMonth) bm[kv.Key] = new JsonArray(kv.Value.Select(x => (JsonNode)x).ToArray());
                ppv = new JsonObject { ["dow"] = c.ppv.dow, ["every"] = c.ppv.every, ["off"] = ((c.ppv.off - d0 / 7) % c.ppv.every + c.ppv.every) % c.ppv.every, ["lvl"] = c.ppv.lvl, ["cap"] = c.ppv.cap, ["len"] = c.ppv.len, ["names"] = new JsonArray(c.ppv.names.Select(x => (JsonNode)x).ToArray()), ["byMonth"] = bm };
            }
            var intl = new JsonObject(); foreach (var kv in c.intl) if (kv.Value > 0) intl[kv.Key] = kv.Value;
            var o = new JsonObject
            {
                ["id"] = c.id, ["name"] = c.name, ["short"] = c.shortName, ["home"] = c.home, ["base"] = c.@base, ["region"] = c.region, ["money"] = Math.Round(c.money, 1), ["prestige"] = c.prestige,
                ["rp"] = rp, ["shows"] = shows, ["ppv"] = ppv, ["dist"] = c.dist, ["intl"] = intl, ["logo"] = c.logo, ["ppa"] = c.ppa, ["target"] = c.target, ["color"] = c.color
            };
            if (c.brands != null && c.brands.Count >= 2) { var b = new JsonObject(); foreach (var kv in c.brands) b[kv.Key] = new JsonObject { ["n"] = kv.Value.n, ["logo"] = kv.Value.logo }; o["brands"] = b; }
            if (c.dojo != null) o["dojo"] = new JsonObject { ["name"] = c.dojo.name, ["q"] = c.dojo.q, ["fac"] = c.dojo.fac, ["logo"] = c.dojo.logo, ["g"] = c.dojo.g };
            cos.Add(o);
        }
        var wj = new JsonArray();
        foreach (var w in ws)
        {
            var o = new JsonObject
            {
                ["n"] = w.name, ["g"] = w.g, ["age"] = w.age, ["nat"] = w.nat, ["home"] = w.home, ["st"] = w.style, ["rp"] = Rp(w.rp), ["a"] = Attrs(w),
                ["co"] = w.co, ["alt"] = new JsonArray(w.alt.Select(x => (JsonNode)x).ToArray()), ["ppa"] = w.ppa, ["wk"] = w.co == "FA" ? -1 : w.wk, ["al"] = w.align,
                ["pic"] = w.pic, ["occ"] = w.occ, ["rsp"] = w.rsp
            };
            if (w.nw) o["nw"] = true; if (w.ra > 0) o["ra"] = w.ra; if (w.deb > 0) o["deb"] = w.deb; if (w.br != 0) o["br"] = w.br;
            o["gim"] = new JsonArray(w.gim?.name ?? "", Math.Round(w.gim?.r ?? 45));
            if (w.mgr != null && idx.TryGetValue(w.mgr, out var mi)) o["mgr"] = mi;
            wj.Add(o);
        }
        var titles = new JsonArray();
        foreach (var t in G.titles.Values.Where(t => G.cos.ContainsKey(t.co) && !t.retired))
        {
            var lin = new JsonArray();
            if (t.lin != null) foreach (var l in t.lin) lin.Add(new JsonArray(l.n, l.from - d0, l.to - d0, l.def));
            foreach (var r in t.reigns) if (r.to != null && (t.lin == null || r.from > 0 || r.to > 0)) lin.Add(new JsonArray(r.n != "" ? r.n : Sim.names(r.h), r.from - d0, r.to.Value - d0, r.def));
            var o = new JsonObject { ["co"] = t.co, ["name"] = t.name, ["div"] = t.div, ["tag"] = t.tag, ["size"] = t.size, ["tier"] = t.tier, ["prestige"] = Math.Round(t.prestige), ["holder"] = Ids(t.holder), ["since"] = t.holder.Count > 0 ? d0 - t.since : 0, ["pic"] = t.pic };
            if (lin.Count > 0) o["lin"] = lin;
            titles.Add(o);
        }
        var teams = new JsonArray(G.teams.Values.Where(t => t.m.All(idx.ContainsKey)).Select(t => (JsonNode)new JsonArray(t.co, t.name, Ids(t.m))).ToArray());
        var stables = new JsonArray(G.stables.Values.Where(s => s.m.Count(idx.ContainsKey) >= 2).Select(s => (JsonNode)new JsonArray(s.co, s.name, Ids(s.m), s.logo)).ToArray());
        var tourneys = new JsonArray(G.tdefs.Values.Where(d => G.cos.ContainsKey(d.co)).Select(d => (JsonNode)new JsonObject { ["co"] = d.co, ["name"] = d.name, ["kind"] = d.kind, ["tag"] = d.tag, ["div"] = d.div, ["month"] = d.month, ["card"] = d.card, ["flag"] = d.flag, ["prestige"] = d.prestige, ["pic"] = d.pic }).ToArray());
        var rels = new JsonArray(G.rel.Where(r => idx.ContainsKey(r.a) && idx.ContainsKey(r.b)).Select(r => (JsonNode)new JsonArray(idx[r.a], idx[r.b], r.s, r.l, r.m ? 1 : 0)).ToArray());
        var staff = new JsonArray(G.staff.Values.Select(s => (JsonNode)new JsonObject { ["n"] = s.name, ["age"] = s.age, ["nat"] = s.nat, ["q"] = s.q, ["co"] = G.cos.ContainsKey(s.co) ? s.co : "FA", ["pic"] = s.pic }).ToArray());
        var venues = new JsonObject();
        foreach (var r in RK)
        {
            var vs = G.venues.Values.Where(v => v.region == r && !v.generic && !Sim.underConstruction(v, d0)).OrderByDescending(v => v.imp).ThenByDescending(v => v.cap).ToList();
            if (vs.Count == 0 && Sim.Venues.TryGetValue(r, out var old)) venues[r] = new JsonArray(old.Select(v => (JsonNode)new JsonArray(v.name, v.cap)).ToArray());
            else if (vs.Count > 0) venues[r] = new JsonArray(vs.Select(v => (JsonNode)new JsonArray(v.name, v.cap, Math.Round(v.imp), v.owner != null && G.cos.ContainsKey(v.owner) ? v.owner : "")).ToArray());
        }
        var eoy = new JsonArray(Sim.HistEoy.Select(e => (JsonNode)new JsonObject { ["y"] = e.y, ["wotym"] = e.wotym, ["wotyf"] = e.wotyf }).ToArray());
        foreach (var kv in G.awards.OrderBy(k => k.Key))
            eoy.Add(new JsonObject { ["y"] = int.Parse(kv.Key), ["wotym"] = kv.Value.TryGetValue("wotym", out var a) ? a.n : "", ["wotyf"] = kv.Value.TryGetValue("wotyf", out var b2) ? b2.n : "" });
        var hall = new JsonArray(G.hof.Select(h => (JsonNode)new JsonObject { ["n"] = h.n, ["y"] = h.y, ["icon"] = h.icon }).ToArray());
        var legends = new JsonArray(G.ret.Values.Where(w => !w.dead.HasValue).Select(w =>
        {
            var o = new JsonObject { ["n"] = w.name, ["g"] = w.g, ["age"] = w.age, ["nat"] = w.nat, ["home"] = w.home, ["st"] = w.style, ["rp"] = Rp(w.rp), ["a"] = Attrs(w), ["pic"] = w.pic };
            if (w.deb > 0) o["deb"] = w.deb; return (JsonNode)o;
        }).ToArray());
        var schools = new JsonArray(Sim.Schools.Select(s => (JsonNode)new JsonObject { ["n"] = s.n, ["r"] = s.r, ["q"] = s.q, ["g"] = s.g }).ToArray());
        string baseCredit = World.Credit;
        var world = new JsonObject
        {
            ["source"] = title, ["credit"] = (baseCredit != "" ? baseCredit + " " : "") + $"Edited in The Squared Circle ({startDate:d MMM yyyy}).",
            ["picdir"] = World.Root.TryGetProperty("picdir", out var pd) ? pd.GetString() : "", ["start"] = startDate.ToString("yyyy-MM-dd"),
            ["cos"] = cos, ["w"] = wj, ["titles"] = titles, ["teams"] = teams, ["stables"] = stables, ["tourneys"] = tourneys, ["rels"] = rels, ["staff"] = staff,
            ["venues"] = venues, ["eoy"] = eoy, ["hall"] = hall, ["legends"] = legends, ["schools"] = schools
        };
        return world.ToJsonString(new JsonSerializerOptions(JsonSerializerOptions.Default) { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }
    public static string SaveAsDatabase(string title)
    {
        string json = Export(title);
        string safe = Regex.Replace(title, @"[^\w\- ]+", "").Trim(); if (safe == "") safe = "My world";
        string file = Path.Combine(World.WorldsDir, safe + ".json");
        File.WriteAllText(file, json);
        return file;
    }
}
