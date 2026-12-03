// Loading the imported TEW world (data/world.json, embedded in the assembly) and starting a new game.
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public class CompanyInfo { public string id = "", name = "", shortName = "", home = "", @base = "", color = "", logo = ""; public double money; public double pop; public int size; public bool ppa; public int dist; }

public static class World
{
    static JsonDocument doc;
    /// <summary>The database in use: null = built in (RWC), otherwise a world .json imported by the player.</summary>
    public static string File { get; private set; }
    public static JsonElement Root { get { Load(); return doc.RootElement; } }
    public static void Load()
    {
        if (doc != null) return;
        if (File != null && System.IO.File.Exists(File)) { using var f = System.IO.File.OpenRead(File); doc = JsonDocument.Parse(f); return; }
        File = null;
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("world.json") ?? throw new InvalidOperationException("world.json is missing from the build");
        doc = JsonDocument.Parse(s);
    }
    /// <summary>Switch database (null = built in).</summary>
    public static void Use(string file) { if (file == File && doc != null) return; doc?.Dispose(); doc = null; File = file; Load(); }
    public static string WorldsDir { get { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SquaredCircle", "worlds"); Directory.CreateDirectory(d); return d; } }
    public record DbInfo(string file, string name, int cos, int wrestlers);
    /// <summary>The built-in database plus any the player has imported.</summary>
    public static List<DbInfo> Databases()
    {
        var l = new List<DbInfo> { new(null, "Real World Chronicles, August 2026 (built in)", 0, 0) };
        foreach (var f in Directory.GetFiles(WorldsDir, "*.json").OrderBy(x => x))
        {
            try
            {
                using var s = System.IO.File.OpenRead(f); using var d = JsonDocument.Parse(s);
                l.Add(new(f, d.RootElement.TryGetProperty("source", out var v) ? v.GetString() : Path.GetFileNameWithoutExtension(f), d.RootElement.GetProperty("cos").GetArrayLength(), d.RootElement.GetProperty("w").GetArrayLength()));
            }
            catch { }
        }
        return l;
    }
    public static string Source => Root.TryGetProperty("source", out var v) ? v.GetString() : "";
    public static string Credit => Root.TryGetProperty("credit", out var v) ? v.GetString() : "";

    static string Str(JsonElement e, string k, string def = "") => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : def;
    static double Num(JsonElement e, string k, double def = 0) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : def;
    static int Int(JsonElement e, string k, int def = 0) => (int)Math.Round(Num(e, k, def));
    static bool Bool(JsonElement e, string k) => e.TryGetProperty(k, out var v) && (v.ValueKind == JsonValueKind.True || (v.ValueKind == JsonValueKind.Number && v.GetDouble() != 0));

    public static Company ParseCompany(JsonElement c0)
    {
        var c = new Company
        {
            id = Str(c0, "id"), name = Str(c0, "name"), shortName = Str(c0, "short"), home = Str(c0, "home", "NA"), @base = Str(c0, "base"), region = Str(c0, "region"),
            money = Num(c0, "money"), prestige = Int(c0, "prestige"), dist = Int(c0, "dist"), logo = Str(c0, "logo"), ppa = Bool(c0, "ppa"), target = Int(c0, "target", 12),
            color = Str(c0, "color"), color2 = "#141414"
        };
        if (c.color == "") c.color = PALETTE[hash(c.id) % (uint)PALETTE.Length];
        if (c0.TryGetProperty("rp", out var rp)) foreach (var r in RK) c.rp[r] = Math.Max(0.5, rp.TryGetProperty(r, out var v) ? v.GetDouble() : 0.5);
        if (c0.TryGetProperty("shows", out var sh)) foreach (var s in sh.EnumerateArray())
                c.shows.Add(new Show { name = Str(s, "name"), dow = Int(s, "dow"), every = Math.Max(1, Int(s, "every", 1)), off = Int(s, "off"), lvl = Int(s, "lvl"), cap = Int(s, "cap", 500), len = Int(s, "len", 120), brand = Int(s, "brand") });
        if (c0.TryGetProperty("ppv", out var p) && p.ValueKind == JsonValueKind.Object)
        {
            c.ppv = new Ppv { dow = Int(p, "dow"), every = Math.Max(1, Int(p, "every", 4)), off = Int(p, "off"), lvl = Int(p, "lvl"), cap = Int(p, "cap", 1000), len = Int(p, "len", 180) };
            if (p.TryGetProperty("names", out var nm)) foreach (var n in nm.EnumerateArray()) c.ppv.names.Add(n.GetString());
            if (p.TryGetProperty("a", out var at) && at.ValueKind == JsonValueKind.Array) foreach (var n in at.EnumerateArray()) c.ppv.a.Add(n.GetString());
            if (p.TryGetProperty("byMonth", out var bm) && bm.ValueKind == JsonValueKind.Object) foreach (var kv in bm.EnumerateObject()) c.ppv.byMonth[kv.Name] = kv.Value.EnumerateArray().Select(x => x.GetString()).ToList();
        }
        if (c0.TryGetProperty("intl", out var it) && it.ValueKind == JsonValueKind.Object) foreach (var kv in it.EnumerateObject()) c.intl[kv.Name] = (int)kv.Value.GetDouble();
        if (c0.TryGetProperty("dojo", out var dj) && dj.ValueKind == JsonValueKind.Object)
            c.dojo = new Dojo { name = Str(dj, "name"), q = Int(dj, "q", 50), fac = Int(dj, "fac", 50), logo = Str(dj, "logo"), g = Str(dj, "g", "X") };
        if (c0.TryGetProperty("brands", out var br) && br.ValueKind == JsonValueKind.Object)
        {
            c.brands = new(); foreach (var kv in br.EnumerateObject()) c.brands[kv.Name] = new Brand { n = Str(kv.Value, "n"), logo = Str(kv.Value, "logo") };
        }
        return c;
    }
    static readonly string[] PALETTE = { "#e4572e", "#29a0b1", "#7c3aed", "#16a34a", "#db2777", "#2563eb", "#ca8a04", "#0d9488", "#dc2626", "#9333ea" };

    /// <summary>Companies available to pick at the start screen, biggest first.</summary>
    public static List<CompanyInfo> Companies()
    {
        var l = new List<CompanyInfo>();
        foreach (var c0 in Root.GetProperty("cos").EnumerateArray())
        {
            var c = ParseCompany(c0); c.pop = RK.Max(r => c.rp[r]);
            l.Add(new CompanyInfo { logo = c.logo, id = c.id, name = c.name, shortName = c.shortName, home = c.home, @base = c.@base, color = c.color, money = c.money, pop = c.pop, ppa = c.ppa, dist = Math.Max(c.dist, c.shows.Count > 0 ? c.shows.Max(s => s.lvl) : 0) });
        }
        // size needs a game state for sizeIdx; compute it with a throwaway company
        foreach (var ci in l) { var cc = new Company(); foreach (var c0 in Root.GetProperty("cos").EnumerateArray()) if (Str(c0, "id") == ci.id) cc = ParseCompany(c0); ci.size = Sim.sizeIdx(cc); }
        return l.OrderByDescending(x => x.pop).ToList();
    }

    /// <summary>Read-only reference data that saves don't carry (school list, historic awards).</summary>
    public static void LoadReference()
    {
        Sim.Venues = new();
        Sim.VenueData = new();
        if (Root.TryGetProperty("venues", out var vn)) foreach (var kv in vn.EnumerateObject())
            {
                Sim.Venues[kv.Name] = kv.Value.EnumerateArray().Select(v => (v[0].GetString(), (int)v[1].GetDouble())).ToList();
                Sim.VenueData[kv.Name] = kv.Value.EnumerateArray().Select(v => (v[0].GetString(), (int)v[1].GetDouble(), v.GetArrayLength() > 2 ? v[2].GetDouble() : 50, v.GetArrayLength() > 3 ? v[3].GetString() ?? "" : "")).ToList();
            }
            Sim.Schools = Root.TryGetProperty("schools", out var sch) ? sch.EnumerateArray().Select(x => new Sim.School(Str(x, "n"), Str(x, "r", "NA"), Int(x, "q", 40), Str(x, "g", "X"))).ToList() : new();
            Sim.HistEoy = Root.TryGetProperty("eoy", out var eoy) ? eoy.EnumerateArray().Select(x => new Sim.EoyRow(Int(x, "y"), Str(x, "wotym"), Str(x, "wotyf"))).ToList() : new();
    }

    public class CustomCo { public string name = "", shortName = "", color = "#e4572e", color2 = "#141414", region = "NA", @base = ""; public double money = 40; }

    public static GameState NewGame(string player, string booker, CustomCo custom = null)
    {
        U.SetStart(Str(Root, "start"));
        var G = Sim.G = new GameState { world = Source, worldName = Source, worldFile = File, start = U.START_DATE.ToString("yyyy-MM-dd"), player = player, booker = string.IsNullOrWhiteSpace(booker) ? "You" : booker };
        Sim.touch();
        foreach (var c0 in Root.GetProperty("cos").EnumerateArray()) Sim.setupCompany(ParseCompany(c0));
        var ids = new List<string>();
        var raw = Root.GetProperty("w").EnumerateArray().ToList();
        foreach (var r in raw)
        {
            var w = new Wrestler
            {
                id = Sim.nid("w"), name = Str(r, "n"), g = Str(r, "g", "M"), age = Int(r, "age", 30), nat = Str(r, "nat"), style = Str(r, "st", "A"), align = Str(r, "al", "F"),
                pic = Str(r, "pic"), occ = Bool(r, "occ"), nw = Bool(r, "nw"), rsp = Int(r, "rsp", 10), deb = Int(r, "deb"), br = Int(r, "br"), ra = Int(r, "ra")
            };
            string home = Str(r, "home"); w.home = RK.Contains(home) ? home : "EU";
            var a = r.GetProperty("a").EnumerateArray().ToList(); for (int j = 0; j < WA.Length; j++) w.a[WA[j]] = j < a.Count ? (int)a[j].GetDouble() : 10;
            var rp = r.GetProperty("rp").EnumerateArray().ToList(); for (int j = 0; j < RK.Length; j++) w.rp[RK[j]] = Math.Max(1, j < rp.Count && rp[j].ValueKind == JsonValueKind.Number ? rp[j].GetDouble() : 1);
            string co = Str(r, "co", "FA"); w.co = G.cos.ContainsKey(co) ? co : "FA";
            if (r.TryGetProperty("alt", out var alt)) foreach (var x in alt.EnumerateArray()) { var s = x.GetString(); if (G.cos.ContainsKey(s) && s != co && !w.alt.Contains(s)) w.alt.Add(s); }
            if (r.TryGetProperty("gim", out var gim) && gim.ValueKind == JsonValueKind.Array && gim.GetArrayLength() >= 2 && !string.IsNullOrEmpty(gim[0].GetString()))
                w.gim = new Gimmick { name = gim[0].GetString(), r = gim[1].GetDouble() };
            Sim.syncW(w);
            if (w.co == "FA" && w.alt.Count > 0) { w.co = w.alt[0]; w.alt.RemoveAt(0); }
            if (w.co != "FA")
            {
                w.ppa = w.co == co ? Bool(r, "ppa") : true; w.sal = w.ppa ? Sim.askPPA(w, w.co) : Sim.askSalary(w, w.co);
                int wk = Int(r, "wk", -1); w.wk = wk > 0 ? wk : rint(26, 104);
            }
            G.w[w.id] = w; ids.Add(w.id);
        }
        Sim.touch();
        for (int i = 0; i < raw.Count; i++) if (raw[i].TryGetProperty("mgr", out var m) && m.ValueKind == JsonValueKind.Number) { int k = (int)m.GetDouble(); if (k >= 0 && k < ids.Count) G.w[ids[i]].mgr = ids[k]; }
        foreach (var id in ids) { var w = G.w[id]; if (w.gim != null) w.gim.fit = Sim.gimFit(w, w.gim.name) ?? w.gim.r; }
        foreach (var t in Root.GetProperty("teams").EnumerateArray())
        {
            var id = Sim.nid("t"); G.teams[id] = new Team { id = id, co = t[0].GetString(), name = t[1].GetString(), m = t[2].EnumerateArray().Select(x => ids[(int)x.GetDouble()]).ToList() };
        }
        foreach (var t in Root.GetProperty("stables").EnumerateArray())
        {
            var id = Sim.nid("s"); G.stables[id] = new Stable { id = id, co = t[0].GetString(), name = t[1].GetString(), m = t[2].EnumerateArray().Select(x => ids[(int)x.GetDouble()]).ToList(), logo = t.GetArrayLength() > 3 && t[3].ValueKind == JsonValueKind.String ? t[3].GetString() : "" };
        }
        foreach (var t in Root.GetProperty("titles").EnumerateArray())
        {
            var id = Sim.nid("c"); string co = Str(t, "co");
            var holder = t.GetProperty("holder").EnumerateArray().Select(x => ids[(int)x.GetDouble()]).Where(h => G.w.ContainsKey(h) && Sim.inRoster(G.w[h], co)).ToList();
            bool tag = Bool(t, "tag"); int since = -Int(t, "since");
            var T = new Title { id = id, co = co, name = Str(t, "name"), div = Str(t, "div", "M"), tag = tag, size = Int(t, "size", tag ? 2 : 1), tier = Int(t, "tier", 1), prestige = Num(t, "prestige", 50), holder = holder, since = since, pic = Str(t, "pic") };
            if (T.size < 1) T.size = tag ? 2 : 1;
            if (holder.Count > 0) T.reigns.Add(new Reign { h = new(holder), n = Sim.names(holder), from = since, to = null });
            if (t.TryGetProperty("lin", out var lin) && lin.ValueKind == JsonValueKind.Array)
                T.lin = lin.EnumerateArray().Select(row => new LinRow { n = row[0].GetString(), from = (int)row[1].GetDouble(), to = (int)row[2].GetDouble(), def = row.GetArrayLength() > 3 ? (int)row[3].GetDouble() : 0 }).ToList();
            if (G.cos.ContainsKey(co)) G.titles[id] = T;
        }
        // relationships, road agents, legends, history
        if (Root.TryGetProperty("rels", out var rels)) foreach (var r in rels.EnumerateArray())
            {
                int i = (int)r[0].GetDouble(), j = (int)r[1].GetDouble(); if (i >= ids.Count || j >= ids.Count) continue;
                G.rel.Add(new Rel { a = ids[i], b = ids[j], s = (int)r[2].GetDouble(), l = r[3].GetString(), m = r.GetArrayLength() > 4 && r[4].ValueKind == JsonValueKind.Number && r[4].GetDouble() != 0 });
            }
        if (Root.TryGetProperty("staff", out var staff)) foreach (var s in staff.EnumerateArray())
            {
                var id = Sim.nid("st"); string sco = Str(s, "co"); var st = new Staff { id = id, name = Str(s, "n"), age = Int(s, "age", 50), nat = Str(s, "nat"), q = Int(s, "q", 50), co = G.cos.ContainsKey(sco) ? sco : "FA", pic = Str(s, "pic"), wk = rint(30, 150) };
                st.sal = st.co == "FA" ? 0 : Sim.agentAsk(st, st.co); G.staff[id] = st;
            }
        if (Root.TryGetProperty("hall", out var hall)) foreach (var h in hall.EnumerateArray()) G.hof.Add(new Hof { n = Str(h, "n"), y = Int(h, "y"), icon = Bool(h, "icon") });
        LoadReference();
        if (Root.TryGetProperty("tourneys", out var tl))
            Sim.initTourneys(tl.EnumerateArray().Select(t => new TDef { co = Str(t, "co"), name = Str(t, "name"), kind = Str(t, "kind", "bracket"), tag = Bool(t, "tag"), div = Str(t, "div", "M"), month = Int(t, "month", 1), card = Str(t, "card"), flag = Str(t, "flag"), prestige = Int(t, "prestige", 40), pic = Str(t, "pic") }).ToList());
        if (Root.TryGetProperty("legends", out var legs))
        {
            var have = G.w.Values.Select(x => x.name).ToHashSet();
            foreach (var l in legs.EnumerateArray())
            {
                string n = Str(l, "n"); if (have.Contains(n)) continue;
                var lrp = l.GetProperty("rp").EnumerateArray().Select(x => x.GetDouble()).ToList();
                var w = Sim.makeWrestler(n, Str(l, "g", "M"), Int(l, "age", 50), Str(l, "nat"), Str(l, "st", "A"), lrp.Max(), 50, "F", "FA");
                var la = l.GetProperty("a").EnumerateArray().ToList(); for (int j = 0; j < WA.Length && j < la.Count; j++) w.a[WA[j]] = (int)la[j].GetDouble();
                for (int j = 0; j < RK.Length && j < lrp.Count; j++) w.rp[RK[j]] = Math.Max(1, lrp[j]);
                w.pic = Str(l, "pic"); w.deb = Int(l, "deb"); Sim.syncW(w);
                w.ret = new RetInfo { day = -1, age = w.age, why = "age", peak = lrp.Max() }; w.co = "RET";
                G.ret[w.id] = w; G.w.Remove(w.id);
            }
            Sim.touch();
        }
        if (custom != null) player = CreateCustomCompany(custom);
        foreach (var r in RK) for (int i = 0; i < 6; i++) Sim.genProspect(r);
        // AI promotions aim to keep the roster size they start with, not shrink to a generic size
        foreach (var c in G.cos.Values) if (c.id != player) c.target = Math.Max(c.target, G.w.Values.Count(w => w.co == c.id && !w.nw));
        foreach (var co in G.cos.Keys.ToList()) Sim.aiFeuds(co, Sim.roster(co).Count > 30 ? 4 : 2);
        Sim.bookingInit();
        Sim.backstageInit();
        Sim.venuesInit();
        Sim.legacyInit();
        var pc = G.cos[player];
        if (G.owner) Sim.mail("Your accountant", $"{pc.name} is open for business", $"Congratulations — you now own and book {pc.name}, based in {pc.@base}.\n\nYou start with {money(pc.money)}, no roster, no TV and almost no fans. Here's how promotions grow:\n\n1. Sign wrestlers from Talent Search. Local prospects are cheap; established names cost far more to a tiny company. Many indie wrestlers will work for you on a non-exclusive, per-appearance basis while keeping their other bookings.\n2. Book events from the Schedule screen. Start small: a pub back room or social club. Empty seats hurt the atmosphere.\n3. As you grow, streaming partners and TV networks will come calling.\n4. Tour other regions to build fans there. Global status needs strong popularity across several regions.\n5. You have no championships yet. Create as many as you like, whenever you like, from the Championships screen.\n\nIf the balance falls below {money(-25 - pc.money * 0.25)} you're bankrupt.", go: "schedule");
        else Sim.mail("Board of Directors", $"Welcome to {pc.shortName}", $"Welcome aboard, {G.booker}.\n\nThe board has appointed you Head Booker of {pc.name}. Put on great shows, grow the company's popularity across its regions, and keep the finances healthy.\n\nThe board expects an average show rating of at least {Sim.boardTarget(pc)} and will review confidence every four weeks.\n\nThis world comes from {Source}: rosters, champions, tag teams and stables are as the mod had them at its release.", go: "home");
        var ros = Sim.roster(player); int non = ros.Count(w => w.co != player);
        Sim.mail("Talent Relations", "Roster report", $"Your roster has {ros.Count} wrestlers{(non > 0 ? $", {non} of them on non-exclusive deals who also work elsewhere" : "")}. Anyone under 8 weeks remaining on their deal can walk at expiry.", go: "roster");
        return G;
    }

    static string CreateCustomCompany(CustomCo cu)
    {
        var G = Sim.G;
        string id = new string((cu.shortName ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray()); if (id == "") id = "NEW"; if (id.Length > 6) id = id[..6];
        while (G.cos.ContainsKey(id)) id += "X";
        var c = new Company { id = id, name = cu.name, shortName = cu.shortName, color = cu.color, color2 = cu.color2, home = cu.region, @base = string.IsNullOrEmpty(cu.@base) ? REGIONS[cu.region] : cu.@base, money = cu.money, target = 12, ppa = true, own = true };
        foreach (var r in RK) c.rp[r] = r == cu.region ? 4 : 0.5;
        Sim.setupCompany(c);
        // no titles: the owner creates whatever championships they want from the Championships screen
        G.player = id; G.owner = true; G.startMoney = cu.money;
        return id;
    }
}

public static class SaveGame
{
    static readonly JsonSerializerOptions Opt = new() { IncludeFields = true, WriteIndented = false };
    public static string Dir
    {
        get { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SquaredCircle", "saves"); Directory.CreateDirectory(d); return d; }
    }
    public static void Save(GameState g, string path)
    {
        using var f = File.Create(path); using var z = new GZipStream(f, CompressionLevel.Fastest);
        JsonSerializer.Serialize(z, g, Opt);
    }
    public static GameState Load(string path)
    {
        using var f = File.OpenRead(path); using var z = new GZipStream(f, CompressionMode.Decompress);
        var g = JsonSerializer.Deserialize<GameState>(z, Opt);
        World.Use(g.worldFile != null && File.Exists(g.worldFile) ? g.worldFile : null);
        U.SetStart(g.start);
        World.LoadReference();
        Sim.G = g; Sim.touch(); return g;
    }
    public record Slot(string path, string name, DateTime when);
    public static List<Slot> List() => Directory.GetFiles(Dir, "*.scsave").Select(p => new Slot(p, Path.GetFileNameWithoutExtension(p), File.GetLastWriteTime(p))).OrderByDescending(s => s.when).ToList();
}
