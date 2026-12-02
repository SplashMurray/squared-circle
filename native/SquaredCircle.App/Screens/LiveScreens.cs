// Tonight's shows (attend any promotion's show), live segment-by-segment running, and results with commentary,
// dirt-sheet review and fan reaction.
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
    LiveShow live;

    /// <summary>All events today, across every promotion, that haven't happened yet.</summary>
    static List<Ev> TonightsShows() => G.cos.Keys.SelectMany(co => eventsOn(co, G.day)).Where(e => !G.results.ContainsKey(e.id)).OrderByDescending(e => e.co == G.player).ThenByDescending(e => power(G.cos[e.co])).ToList();

    FrameworkElement LiveScreen()
    {
        if (live != null && !live.done) return LiveView();
        if (live != null && live.done) { var id = live.res.id; live = null; return ResultsScreen(id); }
        Header("Tonight", fmtDate(G.day));
        var mine = playerPending();
        var shows = TonightsShows();
        var donetoday = G.results.Values.Where(r => r.day == G.day).OrderByDescending(r => power(G.cos[r.co])).ToList();
        var list = V();
        if (mine.Count > 0) list.Children.Add(Muted($"You have {mine[0].name} tonight. Run your own show first — other promotions' shows can only be attended on nights you're not running one.", 12.5, true).M(0, 0, 0, 10));
        foreach (var e in shows)
        {
            var c = G.cos[e.co]; bool own = e.co == G.player;
            var btn = own ? Btn("Open Show Planner", () => Go("planner", e.id), "Primary")
                : Btn("Attend ▶", () => Attend(e), mine.Count > 0 ? null : "Primary", "Watch this show segment by segment");
            if (!own && mine.Count > 0) btn.IsEnabled = false;
            var row = new Border
            {
                Background = B("Row"), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 4),
                Child = Cols(new double[] { 0, -1, 0 }, CoCrest(c, 34).M(0, 0, 12, 0), V(T(e.name, 14, bold: true), Muted($"{c.name} · {EvLine(e)}", 12)), btn)
            };
            list.Children.Add(row);
        }
        if (shows.Count == 0) list.Children.Add(Muted("No other shows are left tonight.", 13));
        var done = V(donetoday.Select(r => (UIElement)LinkBtn(Cols(new double[] { -1, 50 }, V(T(evLabel(G.cos[r.co], r.name), 13, bold: true), Muted($"{G.cos[r.co].shortName} · {r.verdict}", 11.5)), T(grade(r.overall), 16, Scale(r.overall), bold: true)), () => Go("results", r.id)).M(0, 3, 0, 3)).ToArray());
        if (donetoday.Count == 0) done.Children.Add(Muted("Nothing has finished yet today. Other promotions' shows are simulated when you press Continue.", 12.5, true));
        return Cols(new double[] { -1.6, -1 }, Panel("Shows tonight", Scroll(list)), Panel("Finished today", Scroll(done)));
    }

    void Attend(Ev e)
    {
        if (playerPending().Count > 0) { Toast("Run your own show first.", true); return; }
        var card = buildCard(e);
        if (card.Count < 2) { Toast("That show doesn't have enough wrestlers available tonight.", true); return; }
        live = beginShow(e, card); Go("live");
    }

    FrameworkElement LiveView()
    {
        var ev = live.ev; var c = G.cos[ev.co];
        Header(evLabel(c, ev.name), $"{c.name} · {(ev.co == G.player ? "your show" : "attending")} · {live.res.att:N0} at {(ev.venueName != "" ? ev.venueName : "the building")} ({f0(live.fill * 100)}%)");
        // card list
        var card = new StackPanel();
        for (int i = 0; i < live.segs.Count; i++)
        {
            var s = live.segs[i]; bool done = i < live.res.segs.Count; bool next = i == live.res.segs.Count;
            var o = done ? live.res.segs[i] : null;
            card.Children.Add(new Border
            {
                Background = next ? Mix(c.color, 0.25) : i % 2 == 0 ? B("Row") : B("RowAlt"), Padding = new Thickness(10, 7, 10, 7),
                BorderBrush = next ? Hex(c.color) : Brushes.Transparent, BorderThickness = new Thickness(3, 0, 0, 0),
                Child = Cols(new double[] { 26, -1, 60, 64 },
                    T((i + 1).ToString(), 12.5, B("Muted")),
                    T(done ? o.desc : describe(s), 13, done ? B("Text") : B("Muted"), bold: next),
                    done ? T(o.crowd, 12, Scale(o.r)) : Muted(s.time + " min", 12),
                    done ? T(o.stars >= 0 ? starStr(o.stars) : f0(o.r), o.stars >= 0 ? 12 : 14, o.stars >= 0 ? B("Warn") : Scale(o.r), bold: o.stars < 0) : null)
            });
        }
        // commentary feed (latest first)
        var feed = new StackPanel();
        for (int i = live.res.segs.Count - 1; i >= 0; i--)
        {
            var o = live.res.segs[i];
            var faces = H(o.ids.Take(4).Select(id => (UIElement)Face(WAny(id), 34).M(0, 0, 4, 0)).ToArray());
            var lines = V(o.pbp.Select(l => (UIElement)T("• " + l, 13, wrap: true).M(0, 2, 0, 2)).ToArray());
            feed.Children.Add(new Border
            {
                Background = i == live.res.segs.Count - 1 ? B("PanelHead") : B("Row"), Padding = new Thickness(14, 10, 14, 12), Margin = new Thickness(0, 0, 0, 8), CornerRadius = new CornerRadius(3),
                Child = V(Cols(new double[] { 0, -1, 0 }, faces.M(0, 0, 10, 0), V(T(o.desc, 14.5, bold: true), Muted($"Segment {i + 1} · crowd: {o.crowd}", 12)), V(T(grade(o.r), 20, Scale(o.r), bold: true), o.stars >= 0 ? T(starStr(o.stars), 13, B("Warn")) : Muted(f0(o.r), 11.5))),
                    lines.M(0, 8, 0, 4), T(o.text, 13, B("Muted"), wrap: true), o.stars >= 0 ? T(starLine(o), 13.5, B("Warn"), bold: true).M(0, 6, 0, 0) : null)
            });
        }
        if (live.res.segs.Count == 0) feed.Children.Add(Muted($"The lights go down at {evLabel(c, ev.name)}. Press Next segment to start the show.", 13.5, true).M(4));
        int left = live.segs.Count - live.res.segs.Count;
        var buttons = H(
            Btn(left > 0 ? "Next segment ▶" : "Finish show", () => { if (left > 0) runNext(live); else { var r = finishShow(live); live = null; Go("results", r.id); return; } Refresh(); }, "ContinueBtn").M(0, 0, 8, 0),
            left > 1 ? Btn("Sim rest of show ⏭", () => { var r = finishShow(live); live = null; Go("results", r.id); }) : null,
            Muted(left > 0 ? $"{left} segment{(left == 1 ? "" : "s")} to go" : "That's the show.", 12.5).M(10, 6, 0, 0));
        var logo = Pic(Pics.EventLogo(c, ev.name), 54, 200);
        return Rows(new double[] { 0, -1 }, H(logo?.M(0, 0, 14, 0), buttons).M(0, 0, 0, 10), Cols(new double[] { -1, -1.4 }, Panel("Card", Scroll(card), pad: false), Panel("Commentary", Scroll(feed))));
    }

    // ---------- results ----------
    string resTab = "mine";
    FrameworkElement ResultsScreen(string id)
    {
        var sel0 = id != null && G.results.TryGetValue(id, out var x0) ? x0 : null;
        if (sel0 != null && sel0.co != G.player) resTab = "all";
        var list0 = G.results.Values.Where(r => resTab == "all" ? r.co != G.player : r.co == G.player).OrderByDescending(r => r.day).ThenByDescending(r => power(G.cos[r.co])).ToList();
        var res = sel0 ?? list0.FirstOrDefault();
        Header("Results", res != null ? $"{evLabel(G.cos[res.co], res.name)} · {fmtDate(res.day)}" : null,
            ("Your shows", resTab == "mine", () => { resTab = "mine"; Go("results", null, false); }), ("Other promotions", resTab == "all", () => { resTab = "all"; Go("results", null, false); }),
            ("Tonight", false, () => Go("live")));
        var list = Table(list0, r => Go("results", r.id, false),
            new Col<ShowResult>("", 40, _ => "", Img: r => Pics.Logo(G.cos[r.co], 64)),
            new Col<ShowResult>("Date", 92, r => fmtDate(r.day, false), r => r.day, _ => B("Muted")),
            new Col<ShowResult>("Show", -1, r => r.name, Bold: true),
            new Col<ShowResult>("Grade", 50, r => grade(r.overall), r => r.overall, r => Scale(r.overall), Bold: true));
        if (res == null) return Cols(new double[] { 320, -1 }, Panel(resTab == "all" ? "Other promotions' shows" : "Your shows", list, pad: false), Panel("Result", Muted("No shows yet.")));
        foreach (var r in (List<TRow>)list.ItemsSource) if (r.Tag == res) { list.SelectedItem = r; list.ScrollIntoView(r); }
        var c = G.cos[res.co];

        var head = Cols(new double[] { 0, 0, -1, 0 }, Pic(Pics.EventLogo(c, res.name), 70, 200)?.M(0, 0, 16, 0) ?? CoCrest(c, 54).M(0, 0, 16, 0),
            V(T(grade(res.overall), 44, Scale(res.overall), bold: true), Muted(res.verdict != "" ? res.verdict : "Rating " + f0(res.overall), 12)).M(0, 0, 20, 0),
            V(Head(evLabel(c, res.name), 22), Muted($"{c.name} · {fmtDate(res.day)} · {(res.venue != "" ? res.venue + ", " : "")}{REGIONS[res.region]}", 12.5),
              Muted($"{res.att:N0} fans ({f0(res.fill * 100)}% full){(res.viewers > 0 ? $" · {res.viewers:0.00}M viewers" : "")} · rating {f0(res.overall)}", 12.5)),
            res.co == G.player ? V(Muted("PROFIT", 11), T(money(res.profit), 22, res.profit >= 0 ? B("Good") : B("Bad"), bold: true)) : null);
        var segs = new StackPanel();
        for (int i = 0; i < res.segs.Count; i++)
        {
            var s = res.segs[i];
            var detail = V(s.pbp.Select(l => (UIElement)T("• " + l, 12.5, B("Muted"), wrap: true).M(0, 1, 0, 1)).ToArray());
            if (s.stars >= 0) detail.Children.Insert(0, T("Rating: " + starLine(s), 13, B("Warn"), bold: true).M(0, 0, 0, 4));
            detail.Visibility = Visibility.Collapsed;
            var toggle = s.pbp.Count > 0 ? Btn("Commentary", () => detail.Visibility = detail.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible) : null;
            if (toggle != null) { toggle.FontSize = 11.5; toggle.Padding = new Thickness(8, 2, 8, 3); toggle.VerticalAlignment = VerticalAlignment.Top; }
            segs.Children.Add(new Border
            {
                Background = i % 2 == 0 ? B("Row") : B("RowAlt"), Padding = new Thickness(12, 8, 12, 8),
                Child = V(Cols(new double[] { -1, 0, 70, 110, 40 },
                    V(T(s.desc, 13.5, bold: true), T(s.text, 13, B("Muted"), wrap: true)),
                    toggle?.M(8, 0, 8, 0),
                    T(s.crowd, 12, Scale(s.r)).M(4, 0, 0, 0),
                    s.stars >= 0 ? T(starStr(s.stars), 15, B("Warn")).M(10, 0, 10, 0) : Bar(s.r, 100, Scale(s.r), 7).M(10, 0, 10, 0),
                    T(f0(s.r), 15, Scale(s.r), bold: true)), detail.M(0, 6, 0, 0))
            });
        }
        var sheet = V(res.sheet.Select(l => (UIElement)T(l, 13, wrap: true).M(0, 2, 0, 4)).ToArray());
        var fans = V(res.fans.Select(l => (UIElement)T(l, 13, wrap: true).M(0, 2, 0, 4)).ToArray());
        if (res.sheet.Count == 0) sheet.Children.Add(Muted("No review for this show.", 12.5));
        var right = new List<UIElement> { Panel("Dirt sheet", sheet), Panel("Fan reaction", fans.Children.Count > 0 ? fans : Muted("—")) };
        if (res.co == G.player)
        {
            right.Add(Panel("Money", V(KV("Gate", money(res.rev.gate)), KV("Television", money(res.rev.tv)), KV("Pay-per-view", money(res.rev.ppv)), KV("Merchandise", money(res.rev.merch)),
                new Border { Height = 1, Background = B("Line"), Margin = new Thickness(0, 6, 0, 6) },
                KV("Production", money(-res.costs.prod)), KV("Venue", money(-res.costs.venue)), KV("Talent", money(-res.costs.talent)), KV("Travel", money(-res.costs.travel)))));
        }
        var movers = V();
        foreach (var kv in res.movers.OrderByDescending(k => k.Value).Take(6).Concat(res.movers.OrderBy(k => k.Value).Take(4).Where(k => k.Value < 0)).Distinct())
            movers.Children.Add(Cols(new double[] { 30, -1, 50 }, Face(WAny(kv.Key), 24), LinkBtn(T(wn(kv.Key), 13), () => Go("profile", kv.Key)).M(6, 3, 0, 0), T((kv.Value > 0 ? "+" : "") + f1(kv.Value), 13, Signed(kv.Value), bold: true)).M(0, 2, 0, 2));
        right.Add(Panel("Popularity movers", movers.Children.Count > 0 ? movers : Muted("—")));
        var main = Rows(new double[] { 0, -1 }, new Border { Background = B("Panel"), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 10, 10), Child = head }, Panel("Segments", Scroll(segs), pad: false));
        return Cols(new double[] { 300, -2, -1 }, Panel(resTab == "all" ? "Other promotions' shows" : "Your shows", list, pad: false), main, Scroll(V(right.ToArray())));
    }
}
