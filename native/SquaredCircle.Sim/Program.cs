// Headless simulation: starts a game, auto-books the player's shows, runs N years and prints a health report.
// Usage: SquaredCircle.Sim [years=2] [player=WWE] [seed=1]
using System.Diagnostics;
using SquaredCircle;
using static SquaredCircle.Sim;
using static SquaredCircle.U;

if (args.Length > 1 && args[0] == "import")
{
    // convert a TEW database with the C# importer and compare it with the built-in world
    var jdb = new Jet4(TewImport.ReadDatabase(args[1])); var jt = jdb.Tables();
    foreach (var tn in new[] { "tblFed", "tblFedOver", "tblWorkerOver" })
    {
        var rows = jdb.Rows(jt[tn]).ToList();
        Console.WriteLine($"  {tn} page {jt[tn]}: {rows.Count} rows; first: {string.Join(", ", rows.FirstOrDefault()?.Take(4).Select(kv => kv.Key + "=" + kv.Value) ?? new string[0])}");
    }
    var sw0 = Stopwatch.StartNew();
    var (json, summary) = TewImport.Convert(TewImport.ReadDatabase(args[1]));
    Console.WriteLine($"Imported in {sw0.ElapsedMilliseconds} ms: {summary}");
    var tmp = Path.Combine(Path.GetTempPath(), "imported-world.json"); File.WriteAllText(tmp, json);
    using (var a = System.Text.Json.JsonDocument.Parse(json))
    {
        var b = World.Root;
        foreach (var k in new[] { "cos", "w", "titles", "teams", "stables", "tourneys", "rels", "staff", "eoy", "hall", "legends", "schools" })
            Console.WriteLine($"  {k,-9} imported {a.RootElement.GetProperty(k).GetArrayLength(),5}   built-in {b.GetProperty(k).GetArrayLength(),5}");
        var w0 = a.RootElement.GetProperty("w")[0]; var w1 = b.GetProperty("w")[0];
        Console.WriteLine($"  first wrestler: {w0.GetProperty("n")} / {w1.GetProperty("n")}; {w0.GetProperty("a")} / {w1.GetProperty("a")}");
        Console.WriteLine($"  first wrestler rp: {w0.GetProperty("rp")} / {w1.GetProperty("rp")}");
        var c0 = a.RootElement.GetProperty("cos")[0]; var c1 = b.GetProperty("cos")[0];
        Console.WriteLine($"  first company: {c0.GetProperty("id")} {c0.GetProperty("rp")} / {c1.GetProperty("id")} {c1.GetProperty("rp")}");
    }
    World.Use(tmp); U.Seed(1); World.NewGame("WWE", "Sim");
    for (int d = 0; d < 182; d++) { foreach (var ev in playerPending()) { var card = buildCard(ev); if (card.Count >= 2) runShow(ev, card); } advanceDay(); }
    Console.WriteLine($"Half a year on the imported world: {fmtDate(G.day)}, WWE avg rating {f1(avg(G.cos["WWE"].ratings))}, {G.w.Count} wrestlers");
    return;
}
if (args.Length > 0 && args[0] == "balance")
{
    int yrs = args.Length > 1 ? int.Parse(args[1]) : 3; int seed = args.Length > 2 ? int.Parse(args[2]) : 1;
    U.Seed(seed); World.NewGame(args.Length > 3 ? args[3] : "WWE", "Sim");
    string pl = G.player; var watch = new[] { "WWE", "AEW", "NJPW", "CMLL", "TNA", "ROH", "STARDOM", "NOAH", "AAA", "NXT", "REVPRO", "PROGRESS", "GCW", "WXW" }.Where(G.cos.ContainsKey).ToList();
    var stat = new Dictionary<string, (int n, double r, double att, double cap, int nP, double attP, double capP)>();
    var led0 = G.cos.ToDictionary(kv => kv.Key, kv => new Dictionary<string, double>(kv.Value.led));
    int ret0 = G.ret.Count, titleCh = 0; var seen = new HashSet<string>();
    var wwet = titlesOf("WWE").OrderBy(t => t.tier).ThenByDescending(t => t.prestige).FirstOrDefault(); int reigns0 = wwet?.reigns.Count ?? 0;
    for (int d = 1; d <= yrs * 364; d++)
    {
        foreach (var ev in playerPending()) { var card = buildCard(ev); if (card.Count >= 2) runShow(ev, card); }
        foreach (var w in roster(pl)) if (w.co == pl && w.wk == 3 && w.pop >= 15) { w.wk = rint(52, 156); w.sal = w.ppa ? askPPA(w, pl) : askSalary(w, pl); }
        advanceDay();
        foreach (var r in G.results.Values) if (r.day >= G.day - 2 && seen.Add(r.id))
            {
                var x = stat.GetValueOrDefault(r.co);
                if (r.kind == "PPV") stat[r.co] = (x.n + 1, x.r + r.overall, x.att, x.cap, x.nP + 1, x.attP + r.att, x.capP + r.cap);
                else stat[r.co] = (x.n + 1, x.r + r.overall, x.att + r.att, x.cap + r.cap, x.nP, x.attP, x.capP);
            }
        if (G.day % 364 == 0)
        {
            int y = G.day / 364;
            Console.WriteLine($"===== YEAR {y} (seed {seed}) =====");
            Console.WriteLine($"{"co",-9}{"size",-14}{"power",6}{"home",6}{"rating",7}{"TV att",9}{"fill",6}{"PPV att",9}{"fill",6}{"income $M",10}{"costs $M",9}{"profit",8}{"bank $M",9}  biggest income / costs");
            foreach (var co in watch)
            {
                var c = G.cos[co]; var x = stat.GetValueOrDefault(co); int nT = x.n - x.nP;
                var delta = c.led.ToDictionary(kv => kv.Key, kv => kv.Value - led0[co].GetValueOrDefault(kv.Key));
                double inc = delta.Values.Where(v => v > 0).Sum() / 1000, cost = -delta.Values.Where(v => v < 0).Sum() / 1000;
                string top = string.Join(", ", delta.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).Take(3).Select(kv => $"{kv.Key} {kv.Value / 1000:0.#}")) + " | " + string.Join(", ", delta.Where(kv => kv.Value < 0).OrderBy(kv => kv.Value).Take(3).Select(kv => $"{kv.Key} {-kv.Value / 1000:0.#}"));
                Console.WriteLine($"{co,-9}{sizeOf(c),-14}{power(c),6:0.0}{c.rp[c.home],6:0}{(x.n > 0 ? x.r / x.n : 0),7:0.0}{(nT > 0 ? x.att / nT : 0),9:N0}{(x.cap > 0 ? x.att / x.cap * 100 : 0),5:0}%{(x.nP > 0 ? x.attP / x.nP : 0),9:N0}{(x.capP > 0 ? x.attP / x.capP * 100 : 0),5:0}%{inc,10:0.0}{cost,9:0.0}{inc - cost,8:0.0}{c.money / 1000,9:0.0}  {top}");
            }
            var act = G.w.Values.Where(w => !w.nw).ToList();
            Console.WriteLine($"people: active {G.w.Count}, contracted {act.Count(w => w.co != "FA")}, FA {act.Count(w => w.co == "FA")}, retired this year {G.ret.Count - ret0}, pop80+ {act.Count(w => w.pop >= 80)}, pop60+ {act.Count(w => w.pop >= 60)}, overall14+ {act.Count(w => overall(w) >= 14)}, avg age contracted {avg(act.Where(w => w.co != "FA").Select(w => (double)w.age)):0.0}");
            Console.WriteLine("rosters: " + string.Join(", ", new[] { "WWE", "AEW", "NJPW", "CMLL", "TNA", "NXT", "ROH", "STARDOM" }.Where(G.cos.ContainsKey).Select(id =>
            { var rs = G.w.Values.Where(w => w.co == id && !w.nw).ToList(); var cc = G.cos[id]; return $"{id} {rs.Count}/{Math.Round(Math.Max(cc.target, D.SIZE_ROSTER[sizeIdx(cc)]) * (isSplit(cc) ? 1.4 : 1))} age {(rs.Count > 0 ? rs.Average(w => w.age) : 0):0.0} u25 {rs.Count(w => w.age < 25)} pay/ask {(rs.Count > 0 ? rs.Average(w => w.sal / Math.Max(0.01, w.ppa ? askPPA(w, id) : askSalary(w, id))) : 0):0.00}"; })));
            if (wwet != null) Console.WriteLine($"WWE top title reigns this year: {wwet.reigns.Count - reigns0}; sizes: {string.Join(", ", Enumerable.Range(0, 7).Select(i => $"{D.SIZES[i]} {G.cos.Values.Count(c => sizeIdx(c) == i)}"))}");
            stat.Clear(); led0 = G.cos.ToDictionary(kv => kv.Key, kv => new Dictionary<string, double>(kv.Value.led)); ret0 = G.ret.Count; reigns0 = wwet?.reigns.Count ?? 0;
        }
    }
    return;
}
int years = args.Length > 0 ? int.Parse(args[0]) : 2;
string player = args.Length > 1 ? args[1] : "WWE";
U.Seed(args.Length > 2 ? int.Parse(args[2]) : 1);

var sw = Stopwatch.StartNew();
World.NewGame(player, "Sim");
Console.WriteLine($"World: {World.Source} — {G.cos.Count} companies, {G.w.Count} wrestlers, {G.titles.Count} titles. Loaded in {sw.ElapsedMilliseconds} ms");
var pc = G.cos[player];
Console.WriteLine($"Player: {pc.name} ({sizeOf(pc)}), roster {roster(player).Count}, money {money(pc.money)}");

Console.WriteLine($"Venues: {G.venues.Count}, bookings {G.vbook.Count}; exclusives: {string.Join(", ", G.venues.Values.Where(v => v.excl != null).Select(v => $"{v.name} → {v.excl}"))}; owned: {string.Join(", ", G.venues.Values.Where(v => v.owner != null).Select(v => $"{v.name} ({v.owner})"))}");
foreach (var co in new[] { "WWE", "NJPW", "AEW", "PROGRESS" })
{
    if (!G.cos.ContainsKey(co)) continue;
    var evs = upcoming(co, 0, 240).Where(e => e.kind == "PPV" || e.day < 21).Take(10);
    Console.WriteLine($"  {co}: " + string.Join(" | ", evs.Select(e => $"{fmtDate(e.day, false)} {e.name}{(e.aTier ? " [A]" : "")} @ {(e.venueName != "" ? $"{e.venueName} ({e.cap:N0})" : "TBA")}")));
}
var ratings = new List<double>(); sw.Restart();
for (int d = 0; d < years * 364; d++)
{
    foreach (var ev in playerPending()) { var card = buildCard(ev); if (card.Count >= 2) ratings.Add(runShow(ev, card).overall); }
    // a human booker re-signs the people they want to keep
    foreach (var w in roster(player)) if (w.co == player && w.wk == 3 && w.pop >= 25) { w.wk = rint(52, 156); w.sal = w.ppa ? askPPA(w, player) : askSalary(w, player); }
    advanceDay();
    if (G.day % 182 == 0)
    {
        Console.WriteLine($"-- {fmtDate(G.day)}: {player} pop {f1(pc.pop)} ({sizeOf(pc)}), avg rating {f1(avg(ratings.Skip(Math.Max(0, ratings.Count - 26))))}, money {money(pc.money)}, board {G.board}, roster {roster(player).Count}");
    }
}
Console.WriteLine($"Simulated {years} year(s) in {sw.ElapsedMilliseconds} ms ({sw.ElapsedMilliseconds / Math.Max(1, years * 364.0):0.0} ms/day)");
Console.WriteLine($"Active wrestlers: {G.w.Count}, free agents {G.w.Values.Count(w => w.co == "FA")}, elite (pop>=80) {G.w.Values.Count(w => w.pop >= 80)}");
Console.WriteLine("Top companies:");
foreach (var c in G.cos.Values.OrderByDescending(power).Take(12))
    Console.WriteLine($"  {c.shortName,-10} {sizeOf(c),-13} power {f1(power(c)),5}  NA {f0(c.rp["NA"]),3} UK {f0(c.rp["UK"]),3} JP {f0(c.rp["JP"]),3} MX {f0(c.rp["MX"]),3}  avg {f1(avg(c.ratings)),5}  roster {roster(c.id).Count,3}  {money(c.money)}");
Console.WriteLine("Top wrestlers:");
foreach (var w in G.w.Values.OrderByDescending(w => w.pop).Take(10)) Console.WriteLine($"  {w.name,-24} {w.co,-8} pop {f1(w.pop),5} ovr {f1(overall(w)),5} age {w.age}");
Console.WriteLine("Champions:");
foreach (var t in titlesOf(player)) Console.WriteLine($"  {t.name}: {(t.holder.Count > 0 ? names(t.holder) : "vacant")} ({t.reigns.Count} reigns)");
var last = G.results.Values.Where(r => r.co == player).OrderByDescending(r => r.day).FirstOrDefault();
if (last != null)
{
    Console.WriteLine($"Last show: {last.name} {fmtDate(last.day)} — {last.overall} ({grade(last.overall)}), att {last.att}/{last.cap}, profit {money(last.profit)}");
    foreach (var s in last.segs) Console.WriteLine($"  [{s.r,3}] {s.desc}\n        {s.text}");
}
Console.WriteLine($"Venue bookings now: {G.vbook.Count}; last WWE results venues: {string.Join(", ", G.results.Values.Where(r => r.co == "WWE").OrderByDescending(r => r.day).Take(5).Select(r => $"{r.name} @ {r.venue} {r.att:N0}/{r.cap:N0}"))}");
Console.WriteLine($"NJPW recent: {string.Join(", ", G.results.Values.Where(r => r.co == "NJPW").OrderByDescending(r => r.day).Take(4).Select(r => $"{r.name} @ {r.venue} {r.att:N0}/{r.cap:N0}"))}");
Console.WriteLine("Tournament winners:");
foreach (var d in G.tdefs.Values.Where(d => d.hist.Count > 0).OrderBy(d => d.co).Take(25)) Console.WriteLine($"  {d.co,-8} {d.name}: {string.Join(", ", d.hist.Select(h => $"{h.y} {h.w}"))}");
Console.WriteLine($"Retired: {G.ret.Count}, Hall of Fame: {G.hof.Count}, awards years: {string.Join(",", G.awards.Keys)}");
Console.WriteLine("Recent news:");
foreach (var n in G.news.Take(8)) Console.WriteLine($"  {fmtDate(n.day)}  {n.text}");

// world editor: save as a database, load it and play a couple of months
{
    var dbFile = Path.Combine(Path.GetTempPath(), "exported-world.json");
    File.WriteAllText(dbFile, WorldEdit.Export("Round trip test"));
    var keep = G; var c0 = G.cos.Count; var w0 = G.w.Count;
    World.Use(dbFile); World.NewGame("WWE", "Sim");
    for (int d = 0; d < 60; d++) { foreach (var ev in playerPending()) { var card = buildCard(ev); if (card.Count >= 2) runShow(ev, card); } advanceDay(); }
    Console.WriteLine($"Exported database round trip: {c0} → {G.cos.Count} promotions, {w0} → {G.w.Count} wrestlers after 60 days, starts {fmtDate(0)}, WWE avg {f1(avg(G.cos["WWE"].ratings))}, champions: {string.Join("; ", titlesOf("WWE").Take(3).Select(t => t.name + " = " + (t.holder.Count > 0 ? names(t.holder) : "vacant")))}");
    World.Use(null); U.SetStart(keep.start); Sim.G = keep; touch(); World.LoadReference();
}
// save/load round trip
var path = Path.Combine(Path.GetTempPath(), "sc-test.scsave");
SaveGame.Save(G, path); long size = new FileInfo(path).Length; var g2 = SaveGame.Load(path);
Console.WriteLine($"Save round trip: {size / 1024} KB, {g2.w.Count} wrestlers, day {g2.day} — {(g2.w.Count > 0 && g2.day == G.day ? "OK" : "FAILED")}");
