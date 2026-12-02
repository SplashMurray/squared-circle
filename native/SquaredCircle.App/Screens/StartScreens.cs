// Start screen (new game / load), home dashboard and save/load.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static SquaredCircle.App.Ui;
using static SquaredCircle.Sim;
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle.App;

public partial class MainWindow
{
    string startPick = "WWE";
    FrameworkElement StartScreen()
    {
        var cos = World.Companies();
        var name = new TextBox { Text = "You", Width = 220 };
        var detail = new Border();
        void ShowDetail(CompanyInfo c)
        {
            startPick = c.id;
            detail.Child = V(
                H(Pics.Get("l", c.logo, 240) is { } lg ? new Border { Height = 56, Width = 100, Background = Brushes.White, CornerRadius = new CornerRadius(4), Padding = new Thickness(3), Child = new Image { Source = lg } } : Crest(c.shortName, c.color, 56), V(Head(c.name, 20), Muted($"{REGIONS[c.home]} · {c.@base}", 13)).M(12, 4, 0, 0)),
                V(KV("Size", SIZES[c.size]), KV("Popularity (best region)", f0(c.pop)), KV("Broadcast", LVLS[Math.Min(5, c.dist)]), KV("Bank balance", money(c.money)), KV("Contracts", c.ppa ? "Pay-per-appearance" : "Written (salaried)")).M(0, 14, 0, 0),
                Muted(c.size >= 5 ? "A global giant. The board expects great shows week after week." : c.size >= 3 ? "An established promotion with room to grow." : "A small company. Every fan counts.", 12.5, true).M(0, 12, 0, 0),
                Btn("Start as Head Booker", () => { World.NewGame(c.id, name.Text); back.Clear(); Go("home"); }, "Primary").M(0, 18, 0, 0),
                Btn("Edit this database", () => { World.NewGame(c.id, name.Text); G.editorSession = true; back.Clear(); Go("editor", "w"); }, tip: "Open the world editor on this database, then save it as a new database").M(0, 8, 0, 0)
            );
        }
        var table = Table(cos, c => ShowDetail(c),
            new Col<CompanyInfo>("", 40, _ => "", Img: c => Pics.Get("l", c.logo, 64)),
            new Col<CompanyInfo>("Company", -2.4, c => c.name, Bold: true),
            new Col<CompanyInfo>("Short", 80, c => c.shortName),
            new Col<CompanyInfo>("Region", 120, c => REGIONS[c.home]),
            new Col<CompanyInfo>("Size", 110, c => SIZES[c.size], c => c.size),
            new Col<CompanyInfo>("Pop", 60, c => f0(c.pop), c => c.pop, c => Scale(c.pop), true),
            new Col<CompanyInfo>("TV", 150, c => LVLS[Math.Min(5, c.dist)], c => c.dist),
            new Col<CompanyInfo>("Bank", 90, c => money(c.money), c => c.money, Right: true));
        ShowDetail(cos.FirstOrDefault(c => c.id == startPick) ?? cos.FirstOrDefault(c => c.id == "WWE") ?? cos[0]);

        // custom company
        var cn = new TextBox { Text = "Thunder Pro Wrestling", Width = 240 }; var cs = new TextBox { Text = "TPW", Width = 80 };
        var cr = Combo(RK, r => REGIONS[r], "NA");
        var cm = Combo(new[] { 15.0, 40, 100, 250 }, m => money(m), 40.0);
        var custom = V(
            Muted("Start from nothing: no roster, no TV, a few thousand fans at most.", 12.5, true),
            KV("Name", cn).M(0, 8, 0, 0), KV("Short name", cs), KV("Home region", cr), KV("Starting money", cm),
            Btn("Create my promotion", () =>
            {
                World.NewGame("", name.Text, new World.CustomCo { name = cn.Text, shortName = cs.Text, region = cr.Sel<string>(), money = cm.Sel<double>(), color = "#e4572e" });
                back.Clear(); Go("home");
            }).M(0, 10, 0, 0));

        var saves = SaveGame.List();
        var load = saves.Count == 0 ? (UIElement)Muted("No saved games yet.") : Table(saves, s => LoadSave(s.path),
            new Col<SaveGame.Slot>("Save", -1, s => s.name, Bold: true), new Col<SaveGame.Slot>("Saved", 150, s => s.when.ToString("d MMM yyyy HH:mm"), s => s.when));

        var left = Rows(new double[] { 0, -1 },
            V(T("THE SQUARED CIRCLE", 30, bold: true), Muted($"World: {World.Source}. {World.Credit}", 12.5, true).M(0, 4, 0, 14),
              DatabaseRow().M(0, 0, 0, 10),
              H(Muted("Your name", 13).M(0, 4, 10, 0), name).M(0, 0, 0, 14)),
            Panel("Choose a promotion", table, pad: false));
        var right = Scroll(V(Panel("Selected", detail), PackPanel(), Panel("Or create your own promotion", custom), Panel("Load game", load is DataGrid dg ? new Border { Height = 220, Child = dg } : load, pad: load is not DataGrid)));
        var g = Cols(new double[] { -1.7, -1 }, left, right);
        return new Border { Padding = new Thickness(28, 22, 18, 8), Background = B("Bg"), Child = g };
    }

    void LoadSave(string path)
    {
        try { SaveGame.Load(path); back.Clear(); Go("home"); Toast("Game loaded."); }
        catch (Exception ex) { MessageBox.Show(this, "That save could not be loaded:\n" + ex.Message); }
    }

    FrameworkElement SaveScreen()
    {
        Header("Save / Load", "Saves are stored in " + SaveGame.Dir);
        var c = G.cos[G.player];
        var name = new TextBox { Text = $"{c.shortName} {fmtDate(G.day, false)}", Width = 300 };
        var saves = SaveGame.List();
        var save = V(H(name, Btn("Save game", () =>
        {
            var safe = string.Concat(name.Text.Split(Path.GetInvalidFileNameChars())).Trim(); if (safe == "") safe = "save";
            SaveGame.Save(G, Path.Combine(SaveGame.Dir, safe + ".scsave")); Toast("Game saved."); Refresh();
        }, "Primary").M(8, 0, 0, 0)));
        var list = Table(saves, s => { if (MessageBox.Show(this, $"Load '{s.name}'? Unsaved progress will be lost.", "Load game", MessageBoxButton.OKCancel) == MessageBoxResult.OK) LoadSave(s.path); },
            new Col<SaveGame.Slot>("Save", -1, s => s.name, Bold: true), new Col<SaveGame.Slot>("Saved", 170, s => s.when.ToString("d MMM yyyy HH:mm"), s => s.when));
        return Rows(new double[] { 0, 0, -1 }, Panel("Save", save), PackPanel(), Panel("Load (click a save)", list, pad: false));
    }

    // ---------- home ----------
    FrameworkElement HomeScreen()
    {
        var c = G.cos[G.player];
        Header("Home", $"{c.name} · {sizeOf(c)} · {REGIONS[c.home]}");
        var pend = playerPending();
        var nextList = upcoming(G.player, G.day, 28).Take(6).ToList();
        var next = V();
        if (pend.Count > 0) next.Children.Add(V(T("EVENT TODAY", 11.5, B("Warn"), bold: true), Head(pend[0].name, 20), Muted(EvLine(pend[0])),
            Btn("Open Show Planner", () => Go("planner", pend[0].id), "Primary").M(0, 10, 0, 6)));
        foreach (var e in nextList.Where(e => e.day > G.day || !pend.Any(p => p.id == e.id)))
        {
            var row = Cols(new double[] { 112, -1, 0 }, Muted(fmtDate(e.day), 12.5), V(T(e.name, 13.5, bold: e.kind == "PPV"), Muted(EvLine(e), 11.5)),
                G.cards.ContainsKey(e.id) ? Badge("Card ready", B("AccentDark")) : null);
            next.Children.Add(LinkBtn(row, () => Go("planner", e.id)).M(0, 5, 0, 5));
        }
        if (next.Children.Count == 0) next.Children.Add(Muted("Nothing scheduled. Book an event from the Schedule screen.", 13, true));
        int others = TonightsShows().Count(e => e.co != G.player);
        if (others > 0) next.Children.Add(H(Muted($"{others} other show{(others == 1 ? "" : "s")} tonight", 12.5).M(0, 5, 10, 0), Btn("See tonight's shows", () => Go("live"))).M(0, 8, 0, 0));

        var inbox = V();
        foreach (var m in G.inbox.Take(7))
            inbox.Children.Add(LinkBtn(Cols(new double[] { 8, -1, 70 }, new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = m.read ? Brushes.Transparent : B("Accent"), VerticalAlignment = VerticalAlignment.Center },
                V(T(m.subj, 13, bold: !m.read), Muted(m.from, 11.5)).M(6, 0, 0, 0), Muted(fmtDate(m.day, false), 11.5)), () => Go("inbox", m.id)).M(0, 4, 0, 4));

        var recent = G.results.Values.Where(r => r.co == G.player).OrderByDescending(r => r.day).Take(6).ToList();
        var res = V();
        foreach (var r in recent)
            res.Children.Add(LinkBtn(Cols(new double[] { -1, 50, 40 }, V(T(r.name, 13, bold: true), Muted($"{fmtDate(r.day)} · {r.att:N0} fans · {money(r.profit)}", 11.5)),
                T(grade(r.overall), 16, Scale(r.overall), bold: true), T(f0(r.overall), 13, Scale(r.overall))), () => Go("results", r.id)).M(0, 4, 0, 4));
        if (recent.Count == 0) res.Children.Add(Muted("No shows yet."));

        var pop = V(); foreach (var r in RK) pop.Children.Add(BarRow(REGIONS[r], c.rp[r], 100, r == c.home ? AccentBrush() : Hex("#5B6475")));
        var status = V(
            KV("Size", sizeOf(c)), KV("Power", f1(power(c))), KV("Broadcast", LVLS[maxLvl(c)]), KV("Bank balance", money(c.money), c.money < 0 ? B("Bad") : B("Good")),
            G.owner ? KV("Owner", "You") : KV("Board confidence", $"{G.board}%", Scale(G.board)),
            KV("Average rating (last 6)", c.ratings.Count > 0 ? f1(avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 6)))) : "—"),
            G.owner ? null : KV("Board target", boardTarget(c).ToString()),
            KV("Roster", roster(G.player).Count.ToString()));

        var champs = V();
        foreach (var t in titlesOf(G.player).OrderBy(t => t.tier).ThenByDescending(t => t.prestige).Take(8))
            champs.Children.Add(LinkBtn(V(Muted(t.name, 11.5), T(t.holder.Count > 0 ? names(t.holder) : "Vacant", 13.5, bold: true)), () => Go("titles", t.id)).M(0, 3, 0, 5));

        var news = V();
        foreach (var n in G.news.Take(6)) news.Children.Add(V(T(n.text, 12.5, wrap: true), Muted(fmtDate(n.day), 11)).M(0, 3, 0, 5));

        var col1 = V(Panel("Upcoming", next), Panel("Recent shows", res));
        var col2 = V(Panel("Inbox", inbox, Btn("All", () => Go("inbox"))), Panel("Champions", champs));
        var col3 = V(Panel("Company", status), Panel("Popularity by region", pop), Panel("Around the world", news));
        return Scroll(Cols(new double[] { -1, -1, -1 }, col1, col2, col3));
    }

    public static string EvLine(Ev e) => $"{(e.kind == "PPV" ? "Major event" : e.kind == "TV" ? "Television" : "Live event")} · {(e.venueName != "" ? e.venueName + ", " : "")}{REGIONS[e.region]} · {e.cap:N0} seats · {e.len} min{(e.lvl > 0 ? " · " + LVLS[e.lvl] : "")}";
}
