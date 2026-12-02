// Show planner (card building), schedule and results.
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
    // ---------- show planner ----------
    FrameworkElement PlannerScreen(string evId)
    {
        var ev = (evId != null ? findEvent(evId) : null) ?? playerPending().FirstOrDefault() ?? upcoming(G.player, G.day, 60).FirstOrDefault();
        if (ev == null) { Header("Show Planner"); return V(Muted("No events scheduled in the next two months. Book one from the Schedule screen.", 14, true), Btn("Open schedule", () => Go("schedule")).M(0, 12, 0, 0)); }
        bool today = ev.day == G.day && !G.results.ContainsKey(ev.id);
        var c = G.cos[G.player];
        var evs = upcoming(G.player, G.day, 42).Where(e => !G.results.ContainsKey(e.id)).Take(6).ToList();
        if (!evs.Any(e => e.id == ev.id)) evs.Insert(0, ev);
        Header("Show Planner", $"{ev.name} · {fmtDate(ev.day)}", evs.Select(e => (e.name.Length > 26 ? e.name[..26] + "…" : e.name, e.id == ev.id, (Action)(() => Go("planner", e.id, false)))).ToArray());
        if (!G.cards.TryGetValue(ev.id, out var card)) { card = new(); }
        int used = card.Sum(s => s.time);

        // card list
        var list = new StackPanel();
        for (int i = 0; i < card.Count; i++)
        {
            int idx = i; var s = card[i];
            double est = SafeEstimate(s, ev);
            var ids = segIds(s);
            var row = new Border
            {
                Background = i % 2 == 0 ? B("Row") : B("RowAlt"), Padding = new Thickness(10, 7, 8, 7),
                Child = Cols(new double[] { 30, -1, 60, 62, 0 },
                    T((i + 1).ToString(), 13, B("Muted")),
                    V(T(describe(s), 13.5, bold: idx == card.Count - 1), Muted(SegDetail(s), 11.5)),
                    T(s.time + " min", 12.5, B("Muted")),
                    T("~" + f0(est), 13, Scale(est), bold: true),
                    H(Btn("▲", () => { if (idx > 0) { (card[idx - 1], card[idx]) = (card[idx], card[idx - 1]); Refresh(); } }), Btn("▼", () => { if (idx < card.Count - 1) { (card[idx + 1], card[idx]) = (card[idx], card[idx + 1]); Refresh(); } }),
                      Btn("✕", () => { card.RemoveAt(idx); Refresh(); })))
            };
            list.Children.Add(row);
        }
        if (card.Count == 0) list.Children.Add(Muted("The card is empty. Auto-book a full card, or add segments on the right.", 13, true).M(12));
        var top = H(
            Btn("Auto-book card", () => { G.cards[ev.id] = buildCard(ev); Refresh(); }, tip: "Let your creative team fill the card"),
            Btn("Clear", () => { G.cards.Remove(ev.id); Refresh(); }),
            today ? Btn("Run show ▶", () => RunPlayerShow(ev), "ContinueBtn") : Muted($"This event is in {ev.day - G.day} day(s). You can plan the card now.", 12.5).M(10, 6, 0, 0));
        var summary = Cols(new double[] { -1, -1, -1, -1 },
            V(Muted("RUNNING TIME", 11), T($"{used} / {ev.len} min", 15, used > ev.len + 10 || used < ev.len * 0.55 ? B("Warn") : B("Text"), bold: true)),
            V(Muted("SEGMENTS", 11), T(card.Count.ToString(), 15, bold: true)),
            V(Muted("EXPECTED CROWD", 11), T($"{Math.Min(ev.cap, demand(ev, card)):N0} / {ev.cap:N0}", 15, bold: true)),
            V(Muted("BROADCAST", 11), T(LVLS[ev.lvl], 15, bold: true)));
        var evLogo = Pic(Pics.EventLogo(c, ev.name), 60, 220);
        if (evLogo != null) top.Children.Insert(0, evLogo.M(0, 0, 14, 0));
        var cardPanel = Panel(ev.name + " — card", Rows(new double[] { 0, 0, -1 }, top.M(12, 10, 12, 10), summary.M(12, 0, 12, 10), Scroll(list)), pad: false);

        var add = Scroll(V(TourneyDuePanel(ev, card), AddMatchForm(ev, card), AddTalkForm(ev, card)));
        return Cols(new double[] { -1.5, -1 }, cardPanel, Panel("Add to the card", add));
    }

    double SafeEstimate(Segment s, Ev ev) { try { return rateSegment(s, ev, true); } catch { return 0; } }
    static string SegDetail(Segment s)
    {
        if (s.type != "match") return s.type == "promo" ? "Promo" : "Angle: " + (ANGLES.TryGetValue(s.kind ?? "attack", out var a) ? a : s.kind);
        var parts = new List<string> { MT[s.mt].label };
        if (s.stip != "none" && STIPS.ContainsKey(s.stip)) parts.Add(STIPS[s.stip].label);
        if (s.winner >= 0 && s.winner < s.sides.Count) parts.Add("Winner: " + names(s.sides[s.winner])); else parts.Add("No winner");
        if (s.finish != "clean" && FINISH.ContainsKey(s.finish)) parts.Add(FINISH[s.finish].label);
        return string.Join(" · ", parts);
    }

    List<Wrestler> Bookable(Ev ev) => roster(G.player).Where(w => w.inj <= 0 && w.last != G.day | ev.day != G.day && brandOK(w, ev)).OrderByDescending(w => popIn(w, ev.region)).ToList();

    UIElement AddMatchForm(Ev ev, List<Segment> card)
    {
        var pool = Bookable(ev);
        var onCard = card.SelectMany(segIds).ToHashSet();
        string Label(Wrestler w) => $"{w.name}  ({f0(popIn(w, ev.region))}{(onCard.Contains(w.id) ? ", booked" : "")}{(w.cond < 50 ? ", tired" : "")})";
        var fmt = Combo(new[] { "singles", "tag", "triple", "four", "trios", "multi", "br", "rumble" }, k => MT[k].label, "singles");
        var stip = Combo(STIPS.Keys.ToList(), k => STIPS[k].label, "none");
        var titles = new List<Title> { null }.Concat(titlesOf(G.player)).ToList();
        var title = Combo(titles, t => t == null ? "No title" : t.name + (t.holder.Count > 0 ? $" ({names(t.holder)})" : " (vacant)"));
        var finish = Combo(FINISH.Keys.ToList(), k => FINISH[k].label, "clean");
        var time = Combo(new[] { 3, 5, 8, 10, 12, 15, 18, 20, 25, 30, 40, 60 }, x => x + " min", 12);
        var sidesHost = new StackPanel();
        var winner = new ComboBox();
        var pickers = new List<List<ComboBox>>();
        int multiN = 8;
        void BuildSides()
        {
            sidesHost.Children.Clear(); pickers.Clear();
            var k = fmt.Sel<string>(); var shape = MT[k].shape ?? Enumerable.Repeat(1, k == "rumble" ? 20 : k == "br" ? 12 : multiN).ToArray();
            int auto = 0;
            for (int si = 0; si < shape.Length; si++)
            {
                var row = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) }; var ps = new List<ComboBox>();
                row.Children.Add(Muted(shape.Length > 4 ? $"{si + 1}." : $"Side {si + 1}", 12).M(0, 4, 8, 0));
                for (int j = 0; j < shape[si]; j++)
                {
                    var cb = Combo(new Wrestler[] { null }.Concat(pool), w => w == null ? "— choose —" : Label(w));
                    var free = pool.Where(w => !onCard.Contains(w.id)).ToList();
                    if (auto < free.Count) cb.SelectedIndex = pool.IndexOf(free[auto]) + 1; auto++;
                    cb.Width = 230; cb.Margin = new Thickness(0, 0, 6, 0); cb.SelectionChanged += (_, _) => BuildWinner();
                    ps.Add(cb); row.Children.Add(cb);
                }
                pickers.Add(ps); sidesHost.Children.Add(row);
            }
            BuildWinner();
        }
        void BuildWinner()
        {
            winner.Items.Clear();
            for (int i = 0; i < pickers.Count; i++) { var n = string.Join(" & ", pickers[i].Select(p => p.Sel<Wrestler>()?.name ?? "?")); winner.Items.Add(new ComboBoxItem { Content = n, Tag = i }); }
            winner.Items.Add(new ComboBoxItem { Content = "No winner (draw / no contest)", Tag = -1 });
            winner.SelectedIndex = 0;
        }
        fmt.SelectionChanged += (_, _) => BuildSides(); BuildSides();
        var msg = Muted("", 12.5, true);
        var addBtn = Btn("Add match", () =>
        {
            var sides = pickers.Select(ps => ps.Select(p => p.Sel<Wrestler>()?.id).Where(x => x != null).ToList()).Where(sd => sd.Count > 0).ToList();
            var all = sides.SelectMany(x => x).ToList();
            if (sides.Count < 2) { msg.Text = "Pick at least two sides."; return; }
            if (all.Count != all.Distinct().Count()) { msg.Text = "Someone is on the card twice in this match."; return; }
            int win = winner.SelectedItem is ComboBoxItem ci ? (int)ci.Tag : 0; if (win >= sides.Count) win = 0;
            var t = title.Sel<Title>();
            card.Add(new Segment { type = "match", mt = fmt.Sel<string>(), stip = stip.Sel<string>(), sides = sides, title = t?.id ?? "", winner = win, time = time.Sel<int>(), finish = win < 0 ? "nc" : finish.Sel<string>() });
            G.cards[ev.id] = card; Refresh();
        }, "Primary");
        return Panel("Match", V(KV("Format", fmt), KV("Stipulation", stip), KV("Championship", title), sidesHost.M(0, 8, 0, 8), KV("Winner", winner), KV("Finish", finish), KV("Length", time), addBtn.M(0, 10, 0, 0), msg));
    }

    UIElement AddTalkForm(Ev ev, List<Segment> card)
    {
        var pool = Bookable(ev);
        var type = Combo(new[] { "promo", "attack", "challenge", "contract", "betrayal" }, k => k == "promo" ? "Promo" : "Angle: " + ANGLES[k], "promo");
        var a = Combo(pool, w => w.name); var b = Combo(new Wrestler[] { null }.Concat(pool), w => w == null ? "— nobody —" : w.name);
        var time = Combo(new[] { 2, 3, 5, 7, 10 }, x => x + " min", 5);
        var msg = Muted("", 12.5, true);
        var btn = Btn("Add segment", () =>
        {
            var k = type.Sel<string>(); var wa = a.Sel<Wrestler>(); var wb = b.Sel<Wrestler>();
            if (wa == null) return;
            if (k != "promo" && wb == null) { msg.Text = "An angle needs a target."; return; }
            if (wb != null && wb.id == wa.id) { msg.Text = "Pick two different people."; return; }
            card.Add(new Segment { type = k == "promo" ? "promo" : "angle", kind = k == "promo" ? null : k, a = wa.id, b = wb?.id ?? "", time = time.Sel<int>() });
            G.cards[ev.id] = card; Refresh();
        }, "Primary");
        return Panel("Promo or angle", V(KV("Type", type), KV("Wrestler", a), KV("Target", b), KV("Length", time), btn.M(0, 10, 0, 0), msg,
            Muted("Angles between two wrestlers start or heat up a feud. A challenge or contract signing sets the blow-off for your next major event.", 12, true).M(0, 8, 0, 0)));
    }

    void RunPlayerShow(Ev ev)
    {
        if (!G.cards.TryGetValue(ev.id, out var card) || card.Count < 2) { Toast("Book at least two segments first (or use Auto-book).", true); return; }
        foreach (var s in card) foreach (var id in segIds(s)) { var w = W(id); if (w == null || w.inj > 0) { Toast($"{wn(id)} can't appear (injured or gone). Remove them first.", true); return; } }
        var res = runShow(ev, card); G.cards.Remove(ev.id);
        Go("results", res.id);
    }

    // ---------- schedule ----------
    FrameworkElement ScheduleScreen()
    {
        var c = G.cos[G.player];
        Header("Schedule", "Your next eight weeks");
        var evs = upcoming(G.player, G.day, 56);
        var table = Table(evs, e => Go("planner", e.id),
            new Col<Ev>("Date", 110, e => fmtDate(e.day), e => e.day),
            new Col<Ev>("Event", -2, e => e.name, Bold: true),
            new Col<Ev>("Type", 110, e => e.kind == "PPV" ? "Major event" : e.kind == "TV" ? "Television" : "Live event", Color: e => e.kind == "PPV" ? B("Warn") : B("Text")),
            new Col<Ev>("Brand", 100, e => brandName(c, e.brand)),
            new Col<Ev>("Region", 110, e => REGIONS[e.region]),
            new Col<Ev>("Seats", 80, e => e.cap.ToString("N0"), e => e.cap, Right: true),
            new Col<Ev>("Length", 70, e => e.len + " min", e => e.len, Right: true),
            new Col<Ev>("Broadcast", 160, e => LVLS[e.lvl], e => e.lvl),
            new Col<Ev>("Card", 90, e => G.results.ContainsKey(e.id) ? "Done" : G.cards.TryGetValue(e.id, out var cd) && cd.Count > 0 ? $"{cd.Count} segs" : "Not booked", Color: e => G.cards.ContainsKey(e.id) ? B("Good") : B("Muted")));

        // book a one-off event
        var name = new TextBox { Text = c.shortName + " Live", Width = 220 };
        var day = Combo(Enumerable.Range(3, 60).Select(d => G.day + d).ToList(), d => fmtDate(d), G.day + 7);
        var region = Combo(RK, r => REGIONS[r], c.home);
        var venue = Combo(Enumerable.Range(0, VENUES.Length).ToList(), i => $"{VENUES[i].name} ({VENUES[i].cap:N0} seats, rent {money(VENUES[i].rent)})", Math.Min(VENUES.Length - 1, venueIdx(demand(new Ev { co = c.id, region = c.home }, null))));
        var major = new CheckBox { Content = "Major event (bigger gate, needs a bigger card)" };
        var form = V(KV("Name", name), KV("Date", day), KV("Region", region), KV("Venue", venue), major.M(0, 6, 0, 6),
            Btn("Book event", () =>
            {
                int d = day.Sel<int>(); var v = VENUES[venue.Sel<int>()]; bool mj = major.IsChecked == true;
                G.custom.Add(new CustomEvent { id = $"{c.id}-{d}-{name.Text}", co = c.id, day = d, name = name.Text, kind = mj ? "PPV" : "LIVE", cap = v.cap, len = mj ? 180 : 120, region = region.Sel<string>(), major = mj });
                Toast($"{name.Text} booked for {fmtDate(d)}."); Refresh();
            }, "Primary"),
            Muted("Running outside your home region costs extra travel but builds fans there.", 12, true).M(0, 8, 0, 0));
        return Cols(new double[] { -2, -1 }, Panel("Upcoming events (click to plan)", table, pad: false), Scroll(V(Panel("Book a one-off event", form), Panel("Book a tour", TourForm()))));
    }

    // ---------- results ----------
    FrameworkElement ResultsScreen(string id)
    {
        var mine = G.results.Values.Where(r => r.co == G.player).OrderByDescending(r => r.day).ToList();
        var res = (id != null && G.results.TryGetValue(id, out var x) ? x : null) ?? mine.FirstOrDefault();
        Header("Results", res != null ? $"{res.name} · {fmtDate(res.day)}" : null);
        var list = Table(mine, r => Go("results", r.id, false),
            new Col<ShowResult>("Date", 90, r => fmtDate(r.day, false), r => r.day, _ => B("Muted")),
            new Col<ShowResult>("Show", -1, r => r.name, Bold: true),
            new Col<ShowResult>("Grade", 50, r => grade(r.overall), r => r.overall, r => Scale(r.overall), Bold: true));
        if (res == null) return Cols(new double[] { 300, -1 }, Panel("Your shows", list, pad: false), Panel("Result", Muted("No shows yet.")));
        foreach (var r in (List<TRow>)list.ItemsSource) if (r.Tag == res) list.SelectedItem = r;

        var resLogo = Pic(Pics.EventLogo(G.cos[res.co], res.name), 70, 200);
        var head = Cols(new double[] { 0, 0, -1, 0 }, resLogo?.M(0, 0, 16, 0),
            V(T(grade(res.overall), 44, Scale(res.overall), bold: true), Muted("Rating " + f0(res.overall), 12)).M(0, 0, 20, 0),
            V(Head(res.name, 22), Muted($"{G.cos[res.co].name} · {fmtDate(res.day)} · {REGIONS[res.region]}", 12.5),
              Muted($"{res.att:N0} fans ({f0(res.fill * 100)}% full){(res.viewers > 0 ? $" · {res.viewers:0.00}M viewers" : "")}", 12.5)),
            V(Muted("PROFIT", 11), T(money(res.profit), 22, res.profit >= 0 ? B("Good") : B("Bad"), bold: true)));
        var segs = new StackPanel();
        for (int i = 0; i < res.segs.Count; i++)
        {
            var s = res.segs[i];
            segs.Children.Add(new Border
            {
                Background = i % 2 == 0 ? B("Row") : B("RowAlt"), Padding = new Thickness(12, 8, 12, 8),
                Child = Cols(new double[] { -1, 120, 40 },
                    V(T(s.desc, 13.5, bold: true), T(s.text, 13, B("Muted"), wrap: true)),
                    Bar(s.r, 100, Scale(s.r), 7).M(10, 0, 10, 0),
                    T(f0(s.r), 15, Scale(s.r), bold: true))
            });
        }
        var money2 = V(KV("Gate", money(res.rev.gate)), KV("Television", money(res.rev.tv)), KV("Pay-per-view", money(res.rev.ppv)), KV("Merchandise", money(res.rev.merch)),
            new Border { Height = 1, Background = B("Line"), Margin = new Thickness(0, 6, 0, 6) },
            KV("Production", money(-res.costs.prod)), KV("Venue", money(-res.costs.venue)), KV("Talent", money(-res.costs.talent)), KV("Travel", money(-res.costs.travel)));
        var movers = V();
        foreach (var kv in res.movers.OrderByDescending(k => k.Value).Take(6).Concat(res.movers.OrderBy(k => k.Value).Take(4).Where(k => k.Value < 0)).Distinct())
            movers.Children.Add(Cols(new double[] { -1, 50 }, LinkBtn(T(wn(kv.Key), 13), () => Go("profile", kv.Key)), T((kv.Value > 0 ? "+" : "") + f1(kv.Value), 13, Signed(kv.Value), bold: true)).M(0, 2, 0, 2));
        var popCh = V();
        if (res.popBefore != null) foreach (var r in RK) { double d = res.popAfter[r] - res.popBefore[r]; if (Math.Abs(d) >= 0.01) popCh.Children.Add(KV(REGIONS[r], (d > 0 ? "+" : "") + d.ToString("0.00"), Signed(d))); }
        var right = Scroll(V(Panel("Money", money2), Panel("Popularity movers", movers), Panel("Company popularity", popCh.Children.Count > 0 ? popCh : Muted("No change."))));
        var main = Rows(new double[] { 0, -1 }, new Border { Background = B("Panel"), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 10, 10), Child = head }, Panel("Segments", Scroll(segs), pad: false));
        return Cols(new double[] { 280, -2, -1 }, Panel("Your shows", list, pad: false), main, right);
    }
}
