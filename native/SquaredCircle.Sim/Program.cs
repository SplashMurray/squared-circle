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
