// Converts a TEW IX database (TEW9.mdb, e.g. Real World Chronicles or any custom mod) into a Squared Circle world.
// Port of scripts/convert_tew.py. The built-in world was made with the Python version; this lets players import their own.
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace SquaredCircle;

public static class TewImport
{
    static readonly string[] RK = { "NA", "UK", "EU", "JP", "MX", "OZ" };
    const double NONE = -85464;

    static double N(Dictionary<string, object> r, string k) => r != null && r.TryGetValue(k, out var v) ? v switch { double d => d, bool b => b ? 1 : 0, _ => 0 } : 0;
    static int I(Dictionary<string, object> r, string k) => (int)Math.Round(N(r, k));
    static string S(Dictionary<string, object> r, string k) => r != null && r.TryGetValue(k, out var v) && v is string s ? s : "";
    static bool B(Dictionary<string, object> r, string k) => N(r, k) != 0;

    static readonly Dictionary<int, (string g, double w)> GROUP = BuildGroups();
    static Dictionary<int, (string, double)> BuildGroups()
    {
        var G = new Dictionary<int, (string, double)>();
        for (int i = 1; i < 10; i++) G[i] = ("NA", 1.0);
        G[10] = ("NA", 0.2); G[11] = ("NA", 0.15);
        for (int i = 12; i < 19; i++) G[i] = ("NA", 0.35);
        for (int i = 19; i < 25; i++) G[i] = ("MX", 1.0);
        G[23] = ("MX", 1.6);
        double[] uk = { 1, 1.1, 0.6, 1.4, 0.5, 0.4 }; for (int i = 0; i < 6; i++) G[25 + i] = ("UK", uk[i]);
        double[] jp = { 0.6, 2.2, 1, 1.5, 0.5, 0.3, 0.8, 0.4 }; for (int i = 0; i < 8; i++) G[31 + i] = ("JP", jp[i]);
        double[] eu = { 1, 0.9, 0.9, 0.4, 1.3, 0.6, 0.8, 0.5 }; for (int i = 0; i < 8; i++) G[39 + i] = ("EU", eu[i]);
        double[] oz = { 1.3, 0.9, 0.5, 1.2, 0.6, 0.2, 0.6 }; for (int i = 0; i < 7; i++) G[47 + i] = ("OZ", oz[i]);
        return G;
    }
    static readonly string[] REGNAME_ARR = { "", "Great Lakes", "Mid-Atlantic", "Mid-South", "Midwest", "New England", "Pacific Northwest", "Southeast", "Southwest", "Tri-State", "Puerto Rico", "Hawaii", "Maritimes", "Québec", "Ontario", "Alberta", "Saskatchewan", "Manitoba", "British Columbia", "Northeast Mexico", "Northwest Mexico", "Southeast Mexico", "Southern Mexico", "Central Mexico", "Western Mexico", "Midlands", "Northern England", "Scotland", "Southern England", "Ireland", "Wales", "Tohoku", "Kanto", "Chubu", "Kansai", "Chugoku", "Shikoku", "Kyushu", "Hokkaido", "France & Benelux", "Iberia", "Southern Europe", "Balkans", "Germany & Alps", "Scandinavia", "Central Europe", "Eastern Europe", "New South Wales", "Queensland", "South Australia", "Victoria", "Western Australia", "Tasmania", "New Zealand", "India", "India", "India", "Middle East" };
    static string RegName(int i) => i >= 0 && i < REGNAME_ARR.Length ? REGNAME_ARR[i] : "";
    static readonly Dictionary<int, string> NAT = new() { [1] = "USA", [2] = "JPN", [3] = "CAN", [4] = "MEX", [5] = "ENG", [6] = "SCO", [7] = "WAL", [8] = "IRL", [9] = "CHN", [10] = "AUS", [11] = "NZL", [12] = "RSA", [13] = "BRA", [14] = "ESP", [16] = "GUM", [17] = "PUR", [18] = "PHI", [19] = "FRA", [20] = "ITA", [21] = "NED", [22] = "GER", [23] = "AUT", [24] = "SUI", [25] = "RUS", [26] = "ESP", [29] = "PHI", [31] = "KOR", [34] = "TUR", [35] = "NGA", [37] = "UKR", [39] = "BUL", [40] = "CHI", [48] = "NGA", [50] = "BLR", [54] = "HUN", [55] = "IND", [56] = "ISR", [69] = "TGA", [74] = "POR", [75] = "ITA", [81] = "DOM", [95] = "GHA", [112] = "SRB", [123] = "NIR", [167] = "SEN", [200] = "HKG", [60] = "CAN", [62] = "BEL", [61] = "CZE" };
    static readonly Dictionary<string, string> NATREG = new() { ["USA"] = "NA", ["CAN"] = "NA", ["PUR"] = "NA", ["GUM"] = "NA", ["DOM"] = "NA", ["GHA"] = "NA", ["NGA"] = "NA", ["SEN"] = "NA", ["JPN"] = "JP", ["CHN"] = "JP", ["KOR"] = "JP", ["HKG"] = "JP", ["PHI"] = "JP", ["MEX"] = "MX", ["CHI"] = "MX", ["BRA"] = "MX", ["ENG"] = "UK", ["SCO"] = "UK", ["WAL"] = "UK", ["IRL"] = "UK", ["NIR"] = "UK", ["AUS"] = "OZ", ["NZL"] = "OZ", ["TGA"] = "OZ", ["IND"] = "NA", ["RSA"] = "UK" };
    static string Nat(int n) => NAT.TryGetValue(n, out var s) ? s : "INT";
    static string NatReg(string n) => NATREG.TryGetValue(n, out var s) ? s : "EU";
    static readonly Dictionary<string, string> KNOWN = new() { ["WWE"] = "#c8102e", ["AEW"] = "#c9a227", ["NJPW"] = "#d4002a", ["CMLL"] = "#1f4fb4", ["NOAH"] = "#00a651", ["AJPW"] = "#d11f2f", ["TNA"] = "#1f6fd1", ["STARDOM"] = "#ff4fa3", ["AAA"] = "#e0115f", ["NXT"] = "#e5b80b", ["DRAGONGA"] = "#e8381b", ["DDT"] = "#e60033", ["TJPW"] = "#f472b6", ["ROH"] = "#b91c1c", ["WXW"] = "#e2001a", ["NWA"] = "#b8962e", ["MLW"] = "#b5121b", ["GCW"] = "#e5e5e5", ["PROGRESS"] = "#e4002b", ["REVPRO"] = "#c40000", ["EVE"] = "#9b1c8c", ["MARIGOLD"] = "#f2b705", ["BJW"] = "#1e3a8a", ["GLEAT"] = "#7c3aed", ["ZERO1"] = "#dc2626", ["SENDAIGI"] = "#ec4899", ["ICERIBBO"] = "#38bdf8", ["PWA"] = "#16a34a", ["MCW"] = "#0ea5e9" };

    static double Pop(double x) => x > 0 ? Math.Round(Math.Min(100, 100 * Math.Pow(Math.Max(0, x) / 95, 0.7)), 1) : 0.5;
    static Dictionary<string, double> GroupAvg(Dictionary<string, object> row)
    {
        var acc = RK.ToDictionary(g => g, _ => 0.0); var wt = RK.ToDictionary(g => g, _ => 0.0);
        for (int i = 1; i < 54; i++) { var (g, w) = GROUP[i]; acc[g] += N(row, "Over" + i) * w; wt[g] += w; }
        return RK.ToDictionary(g => g, g => Pop(acc[g] / wt[g]));
    }
    static int A20(double v) => (int)Math.Max(1, Math.Min(20, Math.Round(v / 5, MidpointRounding.ToEven)));
    static JsonArray Attrs(Dictionary<string, object> s) => new(new[] { "Brawl", "Technical", "Air", "Power", "Psych", "Safety", "Charisma", "Mic", "Act", "Looks", "Star", "Stamina", "Tough", "Athletic" }.Select(k => (JsonNode)A20(N(s, k))).ToArray());
    static string Style(Dictionary<string, object> s, string nat)
    {
        var vals = new Dictionary<string, double> { ["B"] = N(s, "Brawl"), ["H"] = N(s, "Air"), ["T"] = N(s, "Technical"), ["P"] = N(s, "Power") };
        var top = vals.OrderByDescending(x => x.Value).First().Key;
        if (N(s, "Charisma") + N(s, "Mic") > 2 * vals[top] + 25) return "E";
        if (top == "H" && nat is "MEX" or "PUR" or "CHI") return "L";
        if ((top is "T" or "B") && nat == "JPN" && N(s, "Puroresu") >= 60) return "S";
        var sv = vals.Values.OrderBy(x => x).ToList();
        if (sv[^2] >= vals[top] - 4 && sv[0] >= 45) return "A";
        return top;
    }
    static JsonArray RpArr(Dictionary<string, double> rp) => new(RK.Select(g => (JsonNode)rp[g]).ToArray());
    static int YearOfOle(double ole) => new DateTime(1899, 12, 30).AddDays((int)ole).Year;

    /// <summary>Reads a .mdb, or a .zip that contains one.</summary>
    public static byte[] ReadDatabase(string path)
    {
        if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            using var z = ZipFile.OpenRead(path);
            var e = z.Entries.Where(x => x.Name.EndsWith(".mdb", StringComparison.OrdinalIgnoreCase)).OrderByDescending(x => x.Name.Equals("TEW9.mdb", StringComparison.OrdinalIgnoreCase)).ThenByDescending(x => x.Length).FirstOrDefault()
                ?? throw new InvalidDataException("There is no .mdb database in that zip.");
            using var s = e.Open(); var ms = new MemoryStream(); s.CopyTo(ms); return ms.ToArray();
        }
        return File.ReadAllBytes(path);
    }

    /// <summary>Converts a TEW database to world JSON. Returns the JSON text and a one-line summary.</summary>
    public static (string json, string summary) Convert(byte[] mdb, Action<string> progress = null)
    {
        var db = new Jet4(mdb); var T = db.Tables();
        List<Dictionary<string, object>> R(string t) { progress?.Invoke("Reading " + t + "…"); return T.TryGetValue(t, out var pg) ? db.Rows(pg).ToList() : new(); }
        var info = R("tblInfo").FirstOrDefault() ?? new();
        int sy = I(info, "StartYear"), sm = I(info, "StartMonth");
        var dbMonth = sy >= 1900 ? new DateTime(sy, Math.Clamp(sm, 1, 12), 1) : new DateTime(2026, 8, 1);
        var feds = R("tblFed").ToDictionary(f => I(f, "UID"));
        bool rwc = feds.TryGetValue(29, out var f29) && S(f29, "Initials") == "ICW" && feds.TryGetValue(41, out var f41) && S(f41, "Initials") == "OTT" && S(info, "Title").Contains("RWC");
        // the game starts on the first Monday of the database's start month (the built-in RWC world starts on 7 Dec 2026)
        var start = rwc ? new DateTime(2026, 12, 7) : dbMonth;
        while (start.DayOfWeek != DayOfWeek.Monday) start = start.AddDays(1);
        double OLE(DateTime d) => (d - new DateTime(1899, 12, 30)).TotalDays;
        double GAME_DAY = OLE(start);
        double OPEN_BY = OLE(dbMonth);

        // ---------------- promotions ----------------
        var fover = new Dictionary<int, Dictionary<string, object>>(); foreach (var r in R("tblFedOver")) fover[I(r, "FedUID")] = r;
        var contracts = R("tblContract");
        var cnt = new Dictionary<int, int>();
        foreach (var c in contracts) if (B(c, "Position_Wrestler") || B(c, "Position_Occasional")) { int u = I(c, "FedUID"); cnt[u] = cnt.GetValueOrDefault(u) + 1; }
        // Two closed Scottish/Irish promotions are revived in the built-in world (RWC only)
        var REVIVE = new Dictionary<int, (string[] nat, int every, string[] majors, string[] names, (string, string, bool, int)[] titles)>();
        if (rwc)
        {
            REVIVE[29] = (new[] { "SCO" }, 2, new[] { "ICW Square Go!", "ICW Shug's Hoose Party", "ICW Barramania", "ICW Fear & Loathing" },
                new[] { "Mark Coffey", "Wolfgang", "BT Gunn", "Kez Evans", "Jason Reed", "Stevie Boy", "Myles Kayman", "Colton Davis", "Brody Turnbull", "Jake Lawless", "Angel Hayze", "Molly Spartan", "Lewis Girvan", "Leyton Buzzard", "Kasey Owens" },
                new[] { ("ICW World Heavyweight Championship", "M", false, 1), ("ICW Zero-G Championship", "M", false, 2), ("ICW Women's World Championship", "F", false, 1), ("ICW Tag Team Championships", "M", true, 2) });
            REVIVE[41] = (new[] { "IRL", "NIR" }, 4, new[] { "OTT ScrapperMania", "OTT Anniversary Supershow", "OTT WrestleRama" },
                new[] { "LJ Cleary", "Charlie Sterling", "Big Damo", "Session Moth Martina", "Jordan Devlin", "Sean Guinness", "Debbie Keitel", "Rory Coyle" },
                new[] { ("OTT World Championship", "M", false, 1), ("OTT Women's Championship", "F", false, 1), ("OTT Tag Team Championships", "M", true, 2) });
            foreach (var u in REVIVE.Keys) cnt[u] = Math.Max(cnt.GetValueOrDefault(u), 12);
        }
        var active = feds.Where(kv => (REVIVE.ContainsKey(kv.Key) || (N(kv.Value, "CompanyOpening") <= OPEN_BY && (N(kv.Value, "CompanyClosing") is NONE or 0 || N(kv.Value, "CompanyClosing") > GAME_DAY)))
                                     && cnt.GetValueOrDefault(kv.Key) >= 4 && I(kv.Value, "Based_In") >= 1 && I(kv.Value, "Based_In") <= 53).ToDictionary(kv => kv.Key, kv => kv.Value);
        if (active.Count == 0) throw new InvalidDataException("No active promotions were found in that database.");
        var usedIds = new HashSet<string>(); var FID = new Dictionary<int, string>();
        foreach (var (u, f) in active.OrderByDescending(kv => N(kv.Value, "Prestige")).Select(kv => (kv.Key, kv.Value)))
        {
            string bse = new string(S(f, "Initials").ToUpperInvariant().Where(char.IsLetterOrDigit).Take(8).ToArray()); if (bse == "") bse = "FED" + u;
            string id = bse; int k = 2; while (usedIds.Contains(id)) id = bse + k++;
            usedIds.Add(id); FID[u] = id;
        }

        var bc = R("tblBroadcaster").ToDictionary(b => I(b, "UID"));
        var tvs = R("tblTV");
        var GRP_IDX = RK.ToDictionary(g => g, g => Enumerable.Range(1, 53).Where(i => GROUP[i].g == g).ToList());
        int SlotLevel(Dictionary<string, object> b, string g)
        {
            var idx = GRP_IDX[g]; var shown = idx.Select(i => N(b, "Shown" + i)).ToList();
            double cover = (double)shown.Count(s => s > 0) / idx.Count; if (cover < 0.5) return 0;
            double s = shown.Max(); int t = I(b, "BroadcastType"); int size = I(b, "BroadcasterSize");
            if (t == 11) return 1;
            if (t is 9 or 10 or 12) return size >= 7 ? 5 : size >= 5 ? 3 : s >= 2 ? 2 : 1;
            return (s >= 5 || size >= 5) ? 4 : (s >= 3 || size >= 4) ? 3 : s >= 2 ? 2 : 1;
        }
        var fedSlots = new Dictionary<int, List<Dictionary<string, object>>>();
        foreach (var s in R("tblBroadcasterSlot"))
        {
            int fu = I(s, "FedUID"); if (!active.ContainsKey(fu) || !bc.TryGetValue(I(s, "BroadcasterUID"), out var b) || !B(b, "Active")) continue;
            if (!fedSlots.TryGetValue(fu, out var l)) fedSlots[fu] = l = new(); l.Add(s);
        }
        var cardRows = R("tblCard");
        var cards = new Dictionary<int, List<Dictionary<string, object>>>();
        foreach (var c in cardRows) { int fu = I(c, "Fed"); if (active.ContainsKey(fu) && !B(c, "Dormant") && I(c, "Schedule") is 3 or 4) { if (!cards.TryGetValue(fu, out var l)) cards[fu] = l = new(); l.Add(c); } }
        double Demand(double rp, double mult = 1) => 60 * Math.Exp(rp / 14.5) * mult;
        int[] VEN = { 150, 300, 600, 1200, 2500, 5000, 10000, 17000, 45000, 80000 };
        int Venue(double d) => VEN.FirstOrDefault(v => v >= d, VEN[^1]);

        var BRANDS = new Dictionary<int, Dictionary<int, JsonObject>>();
        foreach (var b in R("tblFedBrand")) { int fu = I(b, "FedUID"); if (!active.ContainsKey(fu)) continue; if (!BRANDS.TryGetValue(fu, out var m)) BRANDS[fu] = m = new(); m[I(b, "Brand")] = new JsonObject { ["n"] = S(b, "Name"), ["logo"] = S(b, "Logo") }; }
        Dictionary<int, JsonObject> Brands(int fu) => BRANDS.TryGetValue(fu, out var m) ? m : new();
        var dojoRows = R("tblDojo");
        var DOJOS = new Dictionary<int, (string name, double q, double fac, string logo, string g)>();
        foreach (var d in dojoRows)
        {
            int ow = I(d, "Owner");
            if (B(d, "Active") && active.ContainsKey(ow) && (N(d, "DojoClosing") is NONE or 0 || N(d, "DojoClosing") > GAME_DAY))
                if (!DOJOS.TryGetValue(ow, out var o) || N(d, "Training") > o.q) DOJOS[ow] = (S(d, "Name"), N(d, "Training"), N(d, "Facilities"), S(d, "Logo"), I(d, "Gender") == 1 ? "M" : I(d, "Gender") == 5 ? "F" : "X");
        }
        progress?.Invoke("Building promotions…");
        var cos = new List<(double prestige, JsonObject o)>();
        foreach (var (u, f) in active.Select(kv => (kv.Key, kv.Value)))
        {
            string home = GROUP[I(f, "Based_In")].g;
            var rp = fover.TryGetValue(u, out var fo) ? GroupAvg(fo) : RK.ToDictionary(g => g, _ => 0.5);
            rp[home] = Math.Max(rp[home], 3);
            var lv = RK.ToDictionary(g => g, _ => 0);
            foreach (var s in fedSlots.GetValueOrDefault(u) ?? new()) foreach (var g in RK) lv[g] = Math.Max(lv[g], SlotLevel(bc[I(s, "BroadcasterUID")], g));
            int homeL = lv[home];
            int dist = homeL > 0 ? Math.Min(2, homeL) : (N(f, "Prestige") >= 15 ? 1 : 0);
            var shows = new JsonArray();
            foreach (var t in tvs)
            {
                if (I(t, "Fed") != u || B(t, "Dormant") || B(t, "B_Show")) continue;
                int L = 0;
                foreach (var s in fedSlots.GetValueOrDefault(u) ?? new()) if (I(s, "TVShow") == I(t, "UID")) L = Math.Max(L, SlotLevel(bc[I(s, "BroadcasterUID")], home));
                if (L == 0) L = Math.Max(1, Math.Min(homeL, 2));
                var so = new JsonObject { ["name"] = S(t, "Name"), ["dow"] = I(t, "Showday") % 7, ["every"] = 1, ["off"] = 0, ["lvl"] = L, ["cap"] = Venue(Demand(rp[home]) * 0.9), ["len"] = Math.Max(60, I(t, "Length") * 30) };
                if (Brands(u).ContainsKey(I(t, "Brand"))) so["brand"] = I(t, "Brand");
                shows.Add(so);
            }
            var cl = cards.GetValueOrDefault(u) ?? new();
            var majors = cl.Where(c => N(c, "Importance") >= 40).ToList(); if (majors.Count == 0) majors = cl.OrderByDescending(c => N(c, "Importance")).Take(4).ToList();
            var minors = cl.Where(c => !majors.Contains(c)).ToList();
            var byMonth = new SortedDictionary<string, List<string>>();
            void AddMonth(string m, string n) { if (!byMonth.TryGetValue(m, out var l)) byMonth[m] = l = new(); l.Add(n); }
            foreach (var c in majors.OrderBy(c => N(c, "EventLockMonth")).ThenBy(c => N(c, "NextEventDate"))) AddMonth(Math.Max(1, Math.Min(12, I(c, "EventLockMonth"))).ToString(), S(c, "Name"));
            List<(string name, int month, int len)> mj = majors.Select(c => (S(c, "Name"), I(c, "EventLockMonth"), I(c, "Length"))).ToList();
            var aTier = majors.Where(c => N(c, "Importance") >= 70).Select(c => (JsonNode)S(c, "Name")).ToArray();
            if (REVIVE.TryGetValue(u, out var rv))
            {
                mj = rv.majors.Select((n, i) => (n, 3 * i + 2, 6)).ToList();
                byMonth = new(); foreach (var m in mj) AddMonth(m.month.ToString(), m.name);
                rp[home] = Math.Max(rp[home], 30);
            }
            JsonObject ppv = null;
            if (mj.Count > 0)
            {
                int every = Math.Max(4, Math.Min(13, (int)Math.Round(52.0 / Math.Max(1, mj.Count), MidpointRounding.ToEven)));
                var bm = new JsonObject(); foreach (var kv in byMonth) bm[kv.Key] = new JsonArray(kv.Value.Select(x => (JsonNode)x).ToArray());
                ppv = new JsonObject { ["a"] = new JsonArray(aTier.Select(x => (JsonNode)(string)x).ToArray()), ["dow"] = home != "MX" ? 0 : 5, ["every"] = every, ["off"] = cos.Count % every, ["lvl"] = Math.Max(homeL, dist), ["cap"] = Venue(Demand(rp[home], 2.2)), ["len"] = Math.Max(120, mj.Max(m => m.len) * 30),
                    ["names"] = new JsonArray(mj.OrderBy(m => m.month).Select(m => (JsonNode)m.name).ToArray()), ["byMonth"] = bm };
            }
            if (shows.Count == 0)
            {
                int n = minors.Count + mj.Count;
                int every = REVIVE.TryGetValue(u, out var rv2) ? rv2.every : n >= 40 ? 1 : n >= 18 ? 2 : 4;
                var nm = S(f, "Initials") + " Live"; if (nm.Length > 40) nm = nm[..40];
                shows.Add(new JsonObject { ["name"] = nm, ["dow"] = 6, ["every"] = every, ["off"] = 0, ["lvl"] = Math.Max(dist, homeL), ["cap"] = Venue(Demand(rp[home]) * 0.9), ["len"] = 120 });
            }
            var intl = new JsonObject(); foreach (var g in RK) if (g != home && lv[g] >= 2) intl[g] = Math.Min(lv[g], 4);
            var rpo = new JsonObject(); foreach (var g in RK) rpo[g] = rp[g];
            string shortN = S(f, "Initials"); if (shortN.Length > 10) shortN = shortN[..10];
            string geog = S(f, "GeogTag1");
            var co = new JsonObject
            {
                ["id"] = FID[u], ["uid"] = u, ["name"] = S(f, "Name"), ["short"] = shortN, ["home"] = home, ["base"] = geog != "" ? geog : RegName(I(f, "Based_In")), ["region"] = RegName(I(f, "Based_In")),
                ["money"] = Math.Round(N(f, "Money") / 1000, 1), ["prestige"] = N(f, "Prestige"), ["rp"] = rpo, ["shows"] = shows, ["ppv"] = ppv, ["dist"] = dist, ["intl"] = intl, ["logo"] = S(f, "Logo"), ["ppa"] = homeL < 3,
                ["target"] = Math.Max(10, Math.Min(80, cnt.GetValueOrDefault(u)))
            };
            if (KNOWN.TryGetValue(FID[u], out var col)) co["color"] = col;
            if (Brands(u).Count >= 2) { var bo = new JsonObject(); foreach (var kv in Brands(u)) bo[kv.Key.ToString()] = kv.Value.DeepClone(); co["brands"] = bo; }
            if (DOJOS.TryGetValue(u, out var dj)) co["dojo"] = new JsonObject { ["name"] = dj.name, ["q"] = dj.q, ["fac"] = dj.fac, ["logo"] = dj.logo, ["g"] = dj.g };
            cos.Add((N(f, "Prestige"), co));
        }

        // ---------------- wrestlers ----------------
        progress?.Invoke("Building wrestlers…");
        var W = R("tblWorker").ToDictionary(w => I(w, "UID"));
        var Sk = new Dictionary<int, Dictionary<string, object>>(); foreach (var s in R("tblWorkerSkill")) Sk[I(s, "WorkerUID")] = s;
        var O = new Dictionary<int, Dictionary<string, object>>(); foreach (var o in R("tblWorkerOver")) O[I(o, "WorkerUID")] = o;
        var byw = new Dictionary<int, List<Dictionary<string, object>>>();
        foreach (var c in contracts) if (active.ContainsKey(I(c, "FedUID")) && (B(c, "Position_Wrestler") || B(c, "Position_Occasional"))) { int wu = I(c, "WorkerUID"); if (!byw.TryGetValue(wu, out var l)) byw[wu] = l = new(); l.Add(c); }
        int AgeOf(Dictionary<string, object> w, int def) { double bd = N(w, "Birthday"); return bd > 0 ? (int)((GAME_DAY - bd) / 365.25) : def; }
        var wout = new List<JsonObject>(); var WIDX = new Dictionary<int, int>(); var mgrOf = new Dictionary<int, int>();
        foreach (var (u, w) in W.Select(kv => (kv.Key, kv.Value)))
        {
            if (B(w, "Dead") || B(w, "Retired") || !B(w, "Active")) continue;
            var cs = byw.GetValueOrDefault(u) ?? new();
            if (!(B(w, "Position_Wrestler") || B(w, "Position_Occasional") || cs.Count > 0)) continue;
            if (!Sk.TryGetValue(u, out var s) || !O.ContainsKey(u)) continue;
            string nat = Nat(I(w, "Nationality"));
            cs = cs.OrderByDescending(c => B(c, "WrittenContract")).ThenByDescending(c => B(c, "ExclusiveContract")).ThenByDescending(c => N(active[I(c, "FedUID")], "Prestige")).ToList();
            var prim = cs.FirstOrDefault();
            int age = AgeOf(w, 30); if (age < 16 || age > 75) age = 30;
            var rp = GroupAvg(O[u]);
            int wk = prim != null && B(prim, "WrittenContract") && N(prim, "Daysleft") > 0 ? (int)Math.Round(N(prim, "Daysleft") * 4.33, MidpointRounding.ToEven) : -1;
            string name = prim != null && S(prim, "Name") != "" ? S(prim, "Name") : S(w, "Name");
            if (name == "") continue;
            string primCo = prim != null ? FID[I(prim, "FedUID")] : "FA";
            var alt = new JsonArray(cs.Skip(1).Select(c => FID[I(c, "FedUID")]).Where(x => x != (prim != null ? primCo : null)).Select(x => (JsonNode)x).ToArray());
            var rec = new JsonObject
            {
                ["n"] = name, ["g"] = I(w, "Gender") == 5 ? "F" : "M", ["age"] = age, ["nat"] = nat, ["home"] = NatReg(nat), ["st"] = Style(s, nat), ["rp"] = RpArr(rp), ["a"] = Attrs(s),
                ["co"] = primCo, ["alt"] = alt, ["ppa"] = !(prim != null && B(prim, "WrittenContract")), ["wk"] = wk, ["al"] = (prim == null || B(prim, "Face")) ? "F" : "H",
                ["pic"] = prim != null && S(prim, "Picture") != "" ? S(prim, "Picture") : S(w, "Picture"), ["occ"] = !B(w, "Position_Wrestler") && B(w, "Position_Occasional"), ["rsp"] = A20(N(s, "Respect"))
            };
            if (N(w, "Age_Retires") > 0) rec["ra"] = I(w, "Age_Retires");
            if (N(w, "DebutDate") > 0) rec["deb"] = YearOfOle(N(w, "DebutDate"));
            if (prim != null && Brands(I(prim, "FedUID")).Count >= 2 && Brands(I(prim, "FedUID")).ContainsKey(I(prim, "Brand"))) rec["br"] = I(prim, "Brand");
            rec["gim"] = new JsonArray(prim != null ? S(prim, "PlasterCaster_Gimmick") : "", prim != null && N(prim, "PlasterCaster_Rating") > 0 ? N(prim, "PlasterCaster_Rating") * 16 : 45);
            if (prim != null && I(prim, "Manager") != 0) mgrOf[wout.Count] = I(prim, "Manager");
            WIDX[u] = wout.Count; wout.Add(rec);
        }
        // managers
        var allc = new Dictionary<int, List<Dictionary<string, object>>>();
        foreach (var c in contracts) if (active.ContainsKey(I(c, "FedUID"))) { int wu = I(c, "WorkerUID"); if (!allc.TryGetValue(wu, out var l)) allc[wu] = l = new(); l.Add(c); }
        foreach (var (ri, mu) in mgrOf.ToList())
        {
            var r = wout[ri];
            if (!W.TryGetValue(mu, out var mw) || B(mw, "Dead") || B(mw, "Retired")) continue;
            if (!WIDX.ContainsKey(mu) && Sk.TryGetValue(mu, out var ms) && O.ContainsKey(mu))
            {
                string nat = Nat(I(mw, "Nationality")); var rp = GroupAvg(O[mu]);
                var mc = (allc.GetValueOrDefault(mu) ?? new()).FirstOrDefault(c => FID.GetValueOrDefault(I(c, "FedUID")) == (string)r["co"]);
                int age = AgeOf(mw, 35);
                WIDX[mu] = wout.Count;
                wout.Add(new JsonObject
                {
                    ["n"] = mc != null && S(mc, "Name") != "" ? S(mc, "Name") : S(mw, "Name"), ["g"] = I(mw, "Gender") == 5 ? "F" : "M", ["age"] = age >= 16 && age <= 85 ? age : 35, ["nat"] = nat, ["home"] = NatReg(nat), ["st"] = "E",
                    ["rp"] = RpArr(rp), ["a"] = Attrs(ms), ["co"] = (string)r["co"], ["alt"] = new JsonArray(), ["ppa"] = true, ["wk"] = -1, ["al"] = (string)r["al"],
                    ["pic"] = mc != null && S(mc, "Picture") != "" ? S(mc, "Picture") : S(mw, "Picture"), ["occ"] = true, ["nw"] = true, ["gim"] = new JsonArray("Manager", 60)
                });
            }
            if (WIDX.TryGetValue(mu, out var mi)) r["mgr"] = mi;
        }
        // revived promotions (RWC only)
        var byname = new Dictionary<string, int>(); for (int i = 0; i < wout.Count; i++) byname.TryAdd((string)wout[i]["n"], i);
        foreach (var (u, rv) in REVIVE.Select(kv => (kv.Key, kv.Value)))
        {
            string fid = FID[u]; var picked = new List<int>();
            foreach (var nm in rv.names) if (byname.TryGetValue(nm, out var i)) picked.Add(i);
            var natpool = Enumerable.Range(0, wout.Count).Where(i => rv.nat.Contains((string)wout[i]["nat"]) && (string)wout[i]["co"] == "FA" && !(bool)wout[i]["occ"] && (int)wout[i]["age"] >= 18 && (int)wout[i]["age"] <= 45)
                .OrderByDescending(i => (double)wout[i]["rp"][1]).ToList();
            foreach (var i in natpool) { if (picked.Count >= 20) break; if (!picked.Contains(i)) picked.Add(i); }
            foreach (var i in picked)
            {
                var r = wout[i];
                if ((string)r["co"] == "FA") { r["co"] = fid; r["ppa"] = true; r["wk"] = -1; }
                else if (!r["alt"].AsArray().Any(x => (string)x == fid) && (string)r["co"] != fid && (bool)r["ppa"]) r["alt"].AsArray().Add(fid);
            }
        }

        // ---------------- titles ----------------
        progress?.Invoke("Building titles and history…");
        var beltRows = R("tblBelt");
        var titles = new List<(int buid, JsonObject o)>();
        foreach (var grp in beltRows.Where(b => B(b, "Active") && active.ContainsKey(I(b, "Fed")) && !B(b, "Achievement") && !B(b, "AnnualTitle") && I(b, "Style") is 1 or 2 or 3).GroupBy(b => I(b, "Fed")))
        {
            var bl = grp.ToList();
            foreach (var g in new[] { 1, 2, 0 })
            {
                var sing = bl.Where(b => I(b, "BeltGender") == g && I(b, "Style") == 1).OrderByDescending(b => N(b, "Prestige")).ToList();
                var all = sing.Concat(bl.Where(b => I(b, "BeltGender") == g && I(b, "Style") is 2 or 3)).ToList();
                for (int k = 0; k < all.Count; k++)
                {
                    var b = all[k]; int st = I(b, "Style");
                    var hs = new[] { 1, 2, 3 }.Select(i => I(b, "Holder" + i)).Where(WIDX.ContainsKey).Select(x => WIDX[x]).Take(st).ToList();
                    if (st == 1) hs = hs.Take(1).ToList();
                    string nm = S(b, "Name"); if (!nm.Contains("Champion")) nm += st == 1 ? " Championship" : " Championships";
                    titles.Add((I(b, "UID"), new JsonObject
                    {
                        ["co"] = FID[grp.Key], ["name"] = nm, ["div"] = g == 2 ? "F" : "M", ["tag"] = st >= 2, ["size"] = st,
                        ["tier"] = st == 1 && (k == 0 || N(b, "Prestige") >= 0.85 * N(sing[0], "Prestige")) ? 1 : 2, ["prestige"] = Math.Max(10, N(b, "Prestige")),
                        ["holder"] = new JsonArray(hs.Select(x => (JsonNode)x).ToArray()), ["since"] = N(b, "BeltCaptured") > 0 ? (int)(GAME_DAY - N(b, "BeltCaptured")) : 60, ["pic"] = S(b, "Picture")
                    }));
                }
            }
        }
        foreach (var (u, rv) in REVIVE.Select(kv => (kv.Key, kv.Value)))
            foreach (var (nm, div, tag, tier) in rv.titles)
                titles.Add((0, new JsonObject { ["co"] = FID[u], ["name"] = nm, ["div"] = div, ["tag"] = tag, ["tier"] = tier, ["prestige"] = tier == 1 ? 35 : 25, ["holder"] = new JsonArray(), ["since"] = 0, ["pic"] = "" }));

        // ---------------- tournaments ----------------
        var cardsAll = new Dictionary<int, Dictionary<string, object>>(); foreach (var c in cardRows) cardsAll[I(c, "UID")] = c;
        string[] LEAGUE = { "G1", "Carnival", "N-1", "Continental Classic", "5STAR", "DREAM STAR", "League", "Super Juniors", "Fire Festival", "D-Ou", "Ikkitousen", "Grand Prix", "Royal Road", "King of DDT" };
        var tourneys = new JsonArray();
        foreach (var b in beltRows)
        {
            if (!B(b, "Active") || !active.ContainsKey(I(b, "Fed")) || !(B(b, "Achievement") || B(b, "AnnualTitle"))) continue;
            if (!cardsAll.TryGetValue(I(b, "CardUID"), out var card) || I(card, "EventLockMonth") == 0) continue;
            string nm = S(b, "Name"); int at = I(b, "AnnualType");
            string kind = at is 16 or 13 ? "rumble" : at == 8 ? "ladder" : at == 17 ? "gauntlet" : I(b, "Style") == 1 && LEAGUE.Any(k => nm.Contains(k, StringComparison.OrdinalIgnoreCase)) && !nm.Contains("Tag") ? "league" : "bracket";
            bool tag = I(b, "Style") >= 2; if (tag && kind is "rumble" or "ladder" or "gauntlet") continue;
            string flag = I(b, "Function") switch { 3 => "junior", 4 => "deathmatch", 5 => "rookie", _ => "" };
            tourneys.Add(new JsonObject { ["co"] = FID[I(b, "Fed")], ["name"] = nm, ["kind"] = kind, ["tag"] = tag, ["div"] = I(b, "BeltGender") == 2 ? "F" : "M", ["month"] = I(card, "EventLockMonth"), ["card"] = S(card, "Name"), ["flag"] = flag, ["prestige"] = N(b, "Prestige"), ["pic"] = S(b, "Picture") });
        }

        // ---------------- teams & stables ----------------
        var teams = new JsonArray(); var seen = new List<(string co, HashSet<int> ids)>();
        foreach (var t in R("tblTeam"))
        {
            int fu = I(t, "Fed"); if (!active.ContainsKey(fu) || !WIDX.ContainsKey(I(t, "Worker1")) || !WIDX.ContainsKey(I(t, "Worker2"))) continue;
            var ids = new[] { WIDX[I(t, "Worker1")], WIDX[I(t, "Worker2")] }; string co = FID[fu];
            if (!ids.All(i => (string)wout[i]["co"] == co || wout[i]["alt"].AsArray().Any(x => (string)x == co))) continue;
            if (seen.Any(k => k.co == co && k.ids.Overlaps(ids))) continue;
            seen.Add((co, ids.ToHashSet())); teams.Add(new JsonArray(co, S(t, "Name"), new JsonArray(ids.Select(i => (JsonNode)i).ToArray())));
        }
        var stables = new JsonArray();
        foreach (var s in R("tblStable"))
        {
            int fu = I(s, "Fed"); if (!B(s, "Active") || !active.ContainsKey(fu)) continue;
            var ids = Enumerable.Range(1, 18).Select(i => I(s, "Member" + i)).Where(WIDX.ContainsKey).Select(x => WIDX[x]).ToList();
            if (ids.Count >= 2) stables.Add(new JsonArray(FID[fu], S(s, "Name"), new JsonArray(ids.Select(i => (JsonNode)i).ToArray()), S(s, "Logo")));
        }

        // ---------------- relationships ----------------
        var PREL = new Dictionary<int, (int, string)> { [1] = (2, "Trust"), [2] = (1, "Respect"), [3] = (2, "Friends"), [4] = (3, "Close friends"), [5] = (-1, "Dislike"), [6] = (-2, "Strong dislike"), [7] = (-3, "Hatred"), [8] = (-1, "Uneasy") };
        var RREL = new Dictionary<int, (int, string)> { [1] = (3, "Married"), [2] = (2, "Together"), [3] = (2, "Together"), [4] = (-1, "Exes"), [5] = (-1, "Exes"), [6] = (2, "Together") };
        var rels = new JsonArray();
        foreach (var r in R("tblRelation"))
        {
            int a = I(r, "Worker1"), b = I(r, "Worker2"); if (!WIDX.ContainsKey(a) || !WIDX.ContainsKey(b) || a == b) continue;
            var opts = new List<(int s, string l)>();
            if (B(r, "F_Rel")) opts.Add((2, "Family"));
            if (RREL.TryGetValue(I(r, "R_Rel"), out var rr)) opts.Add(rr);
            if (PREL.TryGetValue(I(r, "P_Rel"), out var pr)) opts.Add(pr);
            if (B(r, "Mentor")) opts.Add((2, "Mentor"));
            if (opts.Count == 0) continue;
            var pick = opts.Any(o => o.s < 0) ? opts.OrderBy(o => o.s).First() : opts.OrderByDescending(o => o.s).First();
            rels.Add(new JsonArray(WIDX[a], WIDX[b], pick.s, pick.l, B(r, "Mentor") ? 1 : 0));
        }

        // ---------------- road agents ----------------
        var staff = new JsonArray(); var fedc = new Dictionary<int, int>();
        foreach (var c in contracts) if (B(c, "Position_Roadagent") && active.ContainsKey(I(c, "FedUID"))) fedc.TryAdd(I(c, "WorkerUID"), I(c, "FedUID"));
        foreach (var (u, w) in W.Select(kv => (kv.Key, kv.Value)))
        {
            if (B(w, "Dead") || !Sk.TryGetValue(u, out var s)) continue;
            int age = AgeOf(w, 50);
            int q = (int)Math.Round(N(s, "Psych") * 0.55 + N(s, "Experience") * 0.3 + N(s, "Respect") * 0.15, MidpointRounding.ToEven);
            string co;
            if (fedc.TryGetValue(u, out var fu)) co = FID[fu];
            else if (B(w, "Retired") && q >= 72 && age >= 38 && age <= 75 && !B(w, "LeftBusiness")) co = "FA";
            else continue;
            staff.Add(new JsonObject { ["n"] = S(w, "Name"), ["age"] = age, ["nat"] = Nat(I(w, "Nationality")), ["q"] = q, ["co"] = co, ["pic"] = S(w, "Picture") });
        }

        // ---------------- venues ----------------
        var venues = new JsonObject(); var vl = RK.ToDictionary(g => g, _ => new List<(string n, int cap, double imp, string own)>());
        foreach (var l in R("tblLocation"))
        {
            if (!B(l, "Active") || !B(l, "Venue") || !GROUP.ContainsKey(I(l, "Region")) || N(l, "Capacity") < 100) continue;
            if (N(l, "LocationClosing") is not (NONE or 0) && N(l, "LocationClosing") < GAME_DAY) continue;
            vl[GROUP[I(l, "Region")].g].Add((S(l, "Name"), I(l, "Capacity"), N(l, "Importance"), FID.GetValueOrDefault(I(l, "Owned")) ?? ""));
        }
        foreach (var g in RK) if (vl[g].Count > 0) venues[g] = new JsonArray(vl[g].OrderByDescending(v => v.imp).ThenByDescending(v => v.cap).Select(v => (JsonNode)new JsonArray(v.n, v.cap, v.imp, v.own)).ToArray());

        // ---------------- history ----------------
        var WN = W.ToDictionary(kv => kv.Key, kv => S(kv.Value, "Name"));
        string Wn(int u) => WN.GetValueOrDefault(u) ?? "";
        var pre = new Dictionary<int, List<(double order, string n, int from, int to, int def)>>();
        foreach (var h in R("tblBeltPreHistory"))
        {
            if (N(h, "BeltLost") <= 0 || N(h, "BeltCaptured") <= 0) continue;
            string nm = string.Join(" & ", new[] { S(h, "Holder_Name1") != "" ? S(h, "Holder_Name1") : Wn(I(h, "Holder1")), S(h, "Holder_Name2") != "" ? S(h, "Holder_Name2") : Wn(I(h, "Holder2")), S(h, "Holder_Name3") != "" ? S(h, "Holder_Name3") : Wn(I(h, "Holder3")) }.Where(x => x != ""));
            int bu = I(h, "BeltUID"); if (!pre.TryGetValue(bu, out var l)) pre[bu] = l = new();
            l.Add((N(h, "BeltOrder"), nm, (int)(N(h, "BeltCaptured") - GAME_DAY), (int)(N(h, "BeltLost") - GAME_DAY), I(h, "Defences")));
        }
        foreach (var (bu, o) in titles) if (pre.TryGetValue(bu, out var l)) o["lin"] = new JsonArray(l.OrderBy(x => x.order).ThenBy(x => x.n, StringComparer.Ordinal).Select(x => (JsonNode)new JsonArray(x.n, x.from, x.to, x.def)).ToArray());
        var FEDN = feds.ToDictionary(kv => kv.Key, kv => S(kv.Value, "Name"));
        var eoy = new JsonArray();
        foreach (var a in R("tblEOYAward"))
            eoy.Add(new JsonObject
            {
                ["y"] = I(a, "Year"), ["wotym"] = Wn(I(a, "MaleOverall")), ["wotyf"] = Wn(I(a, "FemaleOverall")), ["rook"] = Wn(I(a, "MaleYoung")),
                ["tag"] = string.Join(" & ", new[] { Wn(I(a, "MaleTag1")), Wn(I(a, "MaleTag2")) }.Where(x => x != "")), ["imp"] = Wn(I(a, "Improved")),
                ["match"] = S(a, "Match"), ["at"] = S(a, "Match_At"), ["show"] = S(a, "Card"), ["promo"] = FEDN.GetValueOrDefault(I(a, "Fed")) ?? ""
            });
        var hall = new JsonArray();
        foreach (var h in R("tblHall"))
        {
            string nm = string.Join(" & ", new[] { Wn(I(h, "Worker1UID")), Wn(I(h, "Worker2UID")) }.Where(x => x != "")); if (nm == "") nm = S(h, "RecordName");
            hall.Add(new JsonObject { ["n"] = nm, ["y"] = N(h, "InductedDate") > 0 ? YearOfOle(N(h, "InductedDate")) : 0, ["icon"] = B(h, "Icon") });
        }
        var legends = new List<(double pk, JsonObject o)>();
        foreach (var (u, w) in W.Select(kv => (kv.Key, kv.Value)))
        {
            if (!B(w, "Retired") || B(w, "Dead") || !O.ContainsKey(u) || !Sk.TryGetValue(u, out var s)) continue;
            var rp = GroupAvg(O[u]); double pk = rp.Values.Max(); if (pk < 25) continue;
            int age = AgeOf(w, 55); if (age < 25 || age > 95) continue;
            string nat = Nat(I(w, "Nationality"));
            var lo = new JsonObject { ["n"] = S(w, "Name"), ["g"] = I(w, "Gender") == 5 ? "F" : "M", ["age"] = age, ["nat"] = nat, ["home"] = NatReg(nat), ["st"] = Style(s, nat), ["rp"] = RpArr(rp), ["a"] = Attrs(s), ["pic"] = S(w, "Picture") };
            if (N(w, "DebutDate") > 0) lo["deb"] = YearOfOle(N(w, "DebutDate"));
            legends.Add((pk, lo));
        }
        var owned = DOJOS.Values.Select(d => d.name).ToHashSet();
        var schools = new JsonArray();
        foreach (var d in dojoRows)
        {
            if (!B(d, "Active") || owned.Contains(S(d, "Name")) || !GROUP.ContainsKey(I(d, "Based_In")) || (N(d, "DojoClosing") is not (NONE or 0) && N(d, "DojoClosing") < GAME_DAY)) continue;
            schools.Add(new JsonObject { ["n"] = S(d, "Name"), ["r"] = GROUP[I(d, "Based_In")].g, ["q"] = N(d, "Training"), ["g"] = I(d, "Gender") == 1 ? "M" : I(d, "Gender") == 5 ? "F" : "X" });
        }

        string title = S(info, "Title"); if (title == "") title = "Imported database";
        var world = new JsonObject
        {
            ["source"] = title,
            ["credit"] = $"World data converted from {title}{(S(info, "Author") != "" ? " by " + S(info, "Author") : "")}.",
            ["picdir"] = S(info, "Picdir"), ["start"] = start.ToString("yyyy-MM-dd"),
            ["cos"] = new JsonArray(cos.OrderByDescending(c => c.prestige).Select(c => (JsonNode)c.o).ToArray()),
            ["w"] = new JsonArray(wout.Select(x => (JsonNode)x).ToArray()),
            ["titles"] = new JsonArray(titles.Select(t => (JsonNode)t.o).ToArray()), ["teams"] = teams, ["stables"] = stables, ["tourneys"] = tourneys, ["rels"] = rels, ["staff"] = staff,
            ["venues"] = venues, ["eoy"] = eoy, ["hall"] = hall,
            ["legends"] = new JsonArray(legends.OrderByDescending(l => l.pk).Take(450).Select(l => (JsonNode)l.o).ToArray()), ["schools"] = schools
        };
        string summary = $"{title}: {cos.Count} promotions, {wout.Count} wrestlers, {titles.Count} titles, {tourneys.Count} tournaments, {teams.Count} tag teams, {stables.Count} stables";
        return (world.ToJsonString(new JsonSerializerOptions(JsonSerializerOptions.Default) { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), summary);
    }

    /// <summary>Imports a database (.mdb, a .zip holding one, or a world .json) into the worlds folder. Returns the saved file and a summary.</summary>
    public static (string file, string summary) ImportToWorlds(string path, Action<string> progress = null)
    {
        string json, summary;
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            json = File.ReadAllText(path);
            using var d = JsonDocument.Parse(json);
            summary = $"{(d.RootElement.TryGetProperty("source", out var s) ? s.GetString() : Path.GetFileNameWithoutExtension(path))}: {d.RootElement.GetProperty("cos").GetArrayLength()} promotions, {d.RootElement.GetProperty("w").GetArrayLength()} wrestlers";
        }
        else (json, summary) = Convert(ReadDatabase(path), progress);
        string name;
        using (var d = JsonDocument.Parse(json)) name = d.RootElement.TryGetProperty("source", out var s) ? s.GetString() : "Imported";
        string safe = Regex.Replace(name, @"[^\w\- ]+", "").Trim(); if (safe == "") safe = "Imported";
        string file = Path.Combine(World.WorldsDir, safe + ".json");
        File.WriteAllText(file, json);
        return (file, summary);
    }
}
