// Championships, storylines, the wider world, news, finances and the company/board screen.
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
    // ---------- championships ----------
    FrameworkElement TitlesScreen(string id)
    {
        var ts = titlesOf(G.player).OrderBy(t => t.tier).ThenByDescending(t => t.prestige).ToList();
        var T0 = (id != null && G.titles.TryGetValue(id, out var x) ? x : null) ?? ts.FirstOrDefault();
        Header("Championships", $"{ts.Count} titles");
        var list = Table(ts, t => Go("titles", t.id, false),
            new Col<Title>("", 52, _ => "", Img: t => Pics.Belt(t, 80)),
            new Col<Title>("Title", -2, t => t.name, Bold: true),
            new Col<Title>("", 32, _ => "", Img: t => t.holder.Count > 0 ? Pics.Face(W(t.holder[0]), 44) : null),
            new Col<Title>("Champion", -2, t => t.holder.Count > 0 ? names(t.holder) : "Vacant", Color: t => t.holder.Count > 0 ? B("Text") : B("Muted")),
            new Col<Title>("Div", 50, t => t.div == "F" ? "Women" : "Men"),
            new Col<Title>("Days", 60, t => t.holder.Count > 0 ? (G.day - t.since).ToString() : "—", t => t.holder.Count > 0 ? G.day - t.since : -1, Right: true),
            new Col<Title>("Prestige", 70, t => f0(t.prestige), t => t.prestige, t => Scale(t.prestige), true));
        if (T0 == null) return Panel("Titles", Muted("No championships."));
        foreach (var r in (List<TRow>)list.ItemsSource) if (r.Tag == T0) list.SelectedItem = r;
        // full lineage: historic rows then reigns since the game began
        var rows = new List<(string n, int from, int? to, int def, bool hist)>();
        if (T0.lin != null) foreach (var l in T0.lin) rows.Add((l.n, l.from, l.to, l.def, true));
        foreach (var r in T0.reigns) if (!(T0.lin != null && T0.lin.Count > 0 && r.from <= 0 && rows.Count > 0 && rows[^1].n == r.n)) rows.Add((r.n != "" ? r.n : names(r.h), r.from, r.to, r.def, false));
        rows.Reverse();
        var lin = Table(rows, null,
            new Col<(string n, int from, int? to, int def, bool hist)>("Champion", -2, r => r.n, Bold: true),
            new Col<(string n, int from, int? to, int def, bool hist)>("Won", 110, r => fmtDate(r.from, false), r => r.from),
            new Col<(string n, int from, int? to, int def, bool hist)>("Lost", 110, r => r.to.HasValue ? fmtDate(r.to.Value, false) : "Current", r => r.to ?? int.MaxValue),
            new Col<(string n, int from, int? to, int def, bool hist)>("Days", 60, r => ((r.to ?? G.day) - r.from).ToString(), r => (r.to ?? G.day) - r.from, Right: true),
            new Col<(string n, int from, int? to, int def, bool hist)>("Defences", 70, r => r.def.ToString(), r => r.def, Right: true));
        var info = V(Pic(Pics.Belt(T0, 400), 110, 360)?.M(0, 0, 0, 8), Head(T0.name, 20), Muted($"{(T0.tag ? "Tag team" : "Singles")} · {(T0.div == "F" ? "Women's" : "Men's")} division · Tier {T0.tier}", 12.5),
            KV("Champion", T0.holder.Count > 0 ? names(T0.holder) : "Vacant").M(0, 10, 0, 0), KV("Prestige", f0(T0.prestige), Scale(T0.prestige)),
            KV("#1 contender", T0.contender != null ? wn(T0.contender) : "—"),
            T0.holder.Count > 0 ? Btn("Vacate title", () => { if (MessageBox.Show(this, $"Vacate the {T0.name}?", "Vacate", MessageBoxButton.OKCancel) == MessageBoxResult.OK) { vacate(T0); Refresh(); } }).M(0, 10, 0, 0) : null);
        return Cols(new double[] { -1.3, -1 }, Panel("Your titles", list, pad: false), Rows(new double[] { 0, -1 }, Panel("Title", info), Panel("Title history", lin, pad: false)));
    }

    // ---------- storylines ----------
    FrameworkElement StoriesScreen()
    {
        Header("Storylines", "Feuds build heat each time the two meet in the ring or on the mic");
        var fs = G.feuds.Where(f => f.co == G.player).OrderByDescending(f => f.heat).ToList();
        var table = Table(fs, f => { },
            new Col<Feud>("Feud", -2, f => $"{wn(f.a)} vs {wn(f.b)}", Bold: true),
            new Col<Feud>("Heat", 60, f => f0(f.heat), f => f.heat, f => Scale(f.heat), true, true),
            new Col<Feud>("Started", 100, f => fmtDate(f.start, false), f => f.start),
            new Col<Feud>("Beats", 60, f => f.beats.Count.ToString(), f => f.beats.Count, Right: true),
            new Col<Feud>("Blow-off", -1.4, f => f.status == "paid" ? "Paid off" : f.payName != null ? $"{f.payName} ({fmtDate(f.payDay ?? 0, false)})" : "Not set", Color: f => f.payName != null ? B("Warn") : B("Muted")),
            new Col<Feud>("Stipulation", 120, f => f.stip != null && f.stip != "none" ? STIPS[f.stip].label : "—"));
        var pool = roster(G.player).Where(w => !w.nw).OrderByDescending(w => w.pop).ToList();
        var a = Combo(pool, w => w.name); var b = Combo(pool, w => w.name); if (pool.Count > 1) b.SelectedIndex = 1;
        var nextBig = nextMajor(G.player, G.day + 1);
        var stip = Combo(STIPS.Keys.ToList(), k => STIPS[k].label, "none");
        var form = V(KV("Wrestler", a), KV("Rival", b), KV("Blow-off stipulation", stip),
            Btn("Start feud", () =>
            {
                var wa = a.Sel<Wrestler>(); var wb = b.Sel<Wrestler>(); if (wa == null || wb == null || wa == wb) return;
                var f = addFeud(G.player, wa.id, wb.id, 20); if (nextBig != null && f.payoff == null) planPayoff(f, nextBig, stip.Sel<string>());
                Toast($"{wa.name} vs {wb.name} is on{(f.payName != null ? $", heading to {f.payName}" : "")}."); Refresh();
            }, "Primary").M(0, 10, 0, 0),
            Muted(nextBig != null ? $"The blow-off will be promised for {nextBig.name} ({fmtDate(nextBig.day)}). Book them against each other there: if it doesn't happen, the fans feel cheated." : "You have no major event coming up to promise a blow-off at.", 12, true).M(0, 8, 0, 0));
        return Cols(new double[] { -2, -1 }, Panel("Your storylines", fs.Count > 0 ? table : Muted("No storylines. Start one, or book angles and promos between two wrestlers.").M(12), pad: fs.Count == 0), Scroll(Panel("Start a storyline", form)));
    }

    // ---------- world ----------
    FrameworkElement WorldScreen(string tab)
    {
        tab ??= "cos";
        Header("World", "Every promotion in the database",
            ("Promotions", tab == "cos", () => Go("world", "cos", false)), ("Top wrestlers", tab == "top", () => Go("world", "top", false)),
            ("Champions", tab == "champs", () => Go("world", "champs", false)));
        if (tab == "top")
        {
            var ws = G.w.Values.OrderByDescending(w => w.pop).Take(500).ToList();
            return Panel("Most popular wrestlers", Table(ws, w => Go("profile", w.id),
                new Col<Wrestler>("", 32, _ => "", Img: w => Pics.Face(w, 44)), new Col<Wrestler>("Name", -2, w => w.name, Bold: true), new Col<Wrestler>("Company", 100, w => w.co == "FA" ? "Free agent" : G.cos[w.co].shortName),
                new Col<Wrestler>("G", 30, w => w.g), new Col<Wrestler>("Age", 44, w => w.age.ToString(), w => w.age, Right: true),
                new Col<Wrestler>("From", 110, w => REGIONS[w.home]),
                new Col<Wrestler>("Pop", 50, w => f0(w.pop), w => w.pop, w => Scale(w.pop), true, true),
                new Col<Wrestler>("NA", 40, w => f0(w.rp["NA"]), w => w.rp["NA"], Right: true), new Col<Wrestler>("UK", 40, w => f0(w.rp["UK"]), w => w.rp["UK"], Right: true),
                new Col<Wrestler>("EU", 40, w => f0(w.rp["EU"]), w => w.rp["EU"], Right: true), new Col<Wrestler>("JP", 40, w => f0(w.rp["JP"]), w => w.rp["JP"], Right: true),
                new Col<Wrestler>("MX", 40, w => f0(w.rp["MX"]), w => w.rp["MX"], Right: true), new Col<Wrestler>("OZ", 40, w => f0(w.rp["OZ"]), w => w.rp["OZ"], Right: true),
                new Col<Wrestler>("Ability", 76, w => Stars(stars(w)), w => overall(w), _ => B("Warn"))), pad: false);
        }
        if (tab == "champs")
        {
            var ts = G.titles.Values.Where(t => t.tier == 1 || G.cos[t.co].pop >= 40).OrderByDescending(t => power(G.cos[t.co])).ThenBy(t => t.tier).ToList();
            return Panel("Champions", Table(ts, t => Go("co", t.co),
                new Col<Title>("Company", 90, t => G.cos[t.co].shortName), new Col<Title>("Title", -2, t => t.name, Bold: true),
                new Col<Title>("Champion", -2, t => t.holder.Count > 0 ? names(t.holder) : "Vacant"),
                new Col<Title>("Days", 60, t => t.holder.Count > 0 ? (G.day - t.since).ToString() : "—", t => G.day - t.since, Right: true),
                new Col<Title>("Prestige", 70, t => f0(t.prestige), t => t.prestige, t => Scale(t.prestige), true)), pad: false);
        }
        var cos = G.cos.Values.OrderByDescending(power).ToList();
        return Panel("Promotions (click for details)", Table(cos, c => Go("co", c.id),
            new Col<Company>("", 10, c => "■", Color: c => Hex(c.color)), new Col<Company>("", 40, _ => "", Img: c => Pics.Logo(c, 64)),
            new Col<Company>("Promotion", -2, c => c.name, Bold: true), new Col<Company>("Short", 80, c => c.shortName),
            new Col<Company>("Home", 110, c => REGIONS[c.home]), new Col<Company>("Size", 100, c => sizeOf(c), c => sizeIdx(c)),
            new Col<Company>("Power", 60, c => f1(power(c)), c => power(c), c => Scale(power(c)), true, true),
            new Col<Company>("NA", 40, c => f0(c.rp["NA"]), c => c.rp["NA"], Right: true), new Col<Company>("UK", 40, c => f0(c.rp["UK"]), c => c.rp["UK"], Right: true),
            new Col<Company>("EU", 40, c => f0(c.rp["EU"]), c => c.rp["EU"], Right: true), new Col<Company>("JP", 40, c => f0(c.rp["JP"]), c => c.rp["JP"], Right: true),
            new Col<Company>("MX", 40, c => f0(c.rp["MX"]), c => c.rp["MX"], Right: true), new Col<Company>("OZ", 40, c => f0(c.rp["OZ"]), c => c.rp["OZ"], Right: true),
            new Col<Company>("Broadcast", 150, c => LVLS[maxLvl(c)], c => maxLvl(c)),
            new Col<Company>("Rating", 56, c => c.ratings.Count > 0 ? f0(avg(c.ratings)) : "—", c => avg(c.ratings), c => Scale(avg(c.ratings)), true),
            new Col<Company>("Roster", 56, c => roster(c.id).Count.ToString(), c => roster(c.id).Count, Right: true),
            new Col<Company>("Bank", 90, c => money(c.money), c => c.money, Right: true)), pad: false);
    }

    FrameworkElement CompanyView(string id)
    {
        if (id == null || !G.cos.TryGetValue(id, out var c)) return Muted("Unknown company.");
        Header(c.name, $"{sizeOf(c)} · {REGIONS[c.home]} · {c.@base}");
        var pop = V(); foreach (var r in RK) pop.Children.Add(BarRow(REGIONS[r], c.rp[r], 100, r == c.home ? Hex(c.color) : Hex("#5B6475")));
        var info = V(KV("Size", sizeOf(c)), KV("Power", f1(power(c))), KV("Broadcast", LVLS[maxLvl(c)]), KV("Bank", money(c.money)), KV("Roster", roster(c.id).Count.ToString()),
            KV("Contracts", c.ppa ? "Per appearance" : "Written"), KV("Average rating", c.ratings.Count > 0 ? f1(avg(c.ratings)) : "—"),
            c.brands != null ? KV("Brands", string.Join(", ", c.brands.Values.Select(b => b.n))) : null);
        var shows = V(c.shows.Select(s => (UIElement)KV(s.name, $"{DOWS[s.dow]}{(s.every > 1 ? $" every {s.every} wks" : "")} · {LVLS[s.lvl]}")).ToArray());
        if (c.ppv != null) shows.Children.Add(KV("Major events", $"every {c.ppv.every} weeks · {LVLS[c.ppv.lvl]}"));
        var champs = V(titlesOf(c.id).OrderBy(t => t.tier).Select(t => (UIElement)KV(t.name, t.holder.Count > 0 ? names(t.holder) : "Vacant")).ToArray());
        var ros = WrestlerTable(roster(c.id).OrderByDescending(w => w.pop).ToList(), c.home);
        var results = G.results.Values.Where(r => r.co == c.id).OrderByDescending(r => r.day).ToList();
        var recent = V(results.Take(6).Select(r => (UIElement)LinkBtn(Cols(new double[] { -1, 40 }, V(T(r.name, 13, bold: true), Muted(fmtDate(r.day), 11.5)), T(grade(r.overall), 15, Scale(r.overall), bold: true)), () => Go("results", r.id)).M(0, 3, 0, 3)).ToArray());
        FrameworkElement band = new Border
        {
            Background = Mix(c.color, 0.3), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(3),
            Child = H(CoCrest(c, 54), V(T(c.name, 24, bold: true), Muted($"{sizeOf(c)} · based in {c.@base}", 13)).M(14, 2, 0, 0))
        };
        if (Pics.Banner(c) is { } bn) band = new Border { Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(3), ClipToBounds = true, MaxHeight = 140, Child = new Image { Source = bn, Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Center } };
        var side = Scroll(V(Panel("Overview", info), Panel("Popularity", pop), Panel("Shows", shows), Panel("Champions", champs), Panel("Recent shows", recent.Children.Count > 0 ? recent : Muted("None yet."))));
        return Rows(new double[] { 0, -1 }, band, Cols(new double[] { -2, -1 }, Panel("Roster", ros, pad: false), side));
    }

    // ---------- news ----------
    FrameworkElement NewsScreen(string tab)
    {
        tab ??= "all";
        Header("News", "The wrestling world this season",
            ("All news", tab == "all", () => Go("news", "all", false)), ("Your company", tab == "mine", () => Go("news", "mine", false)), ("Title changes", tab == "titles", () => Go("news", "titles", false)));
        var items = G.news.Where(n => tab == "all" || (tab == "mine" ? n.co == G.player : n.text.Contains(" won the "))).ToList();
        return Panel("Headlines", Table(items, n => { if (n.co != null && G.cos.ContainsKey(n.co)) Go("co", n.co); },
            new Col<NewsItem>("Date", 110, n => fmtDate(n.day), n => n.day, _ => B("Muted")),
            new Col<NewsItem>("Company", 90, n => n.co != null && G.cos.TryGetValue(n.co, out var c) ? c.shortName : ""),
            new Col<NewsItem>("Story", -1, n => n.text)), pad: false);
    }

    // ---------- finances ----------
    FrameworkElement FinancesScreen()
    {
        var c = G.cos[G.player];
        Header("Finances", $"Bank balance {money(c.money)}");
        var weeks = Enumerable.Reverse(G.fin).ToList();
        var table = Table(weeks, null,
            new Col<FinRow>("Week ending", 130, f => fmtDate(f.wk * 7 - 1, false), f => f.wk),
            new Col<FinRow>("Revenue", 110, f => money(f.rev), f => f.rev, _ => B("Good"), true),
            new Col<FinRow>("Costs", 110, f => money(f.cost), f => f.cost, _ => B("Bad"), true),
            new Col<FinRow>("of which payroll", 120, f => money(f.pay), f => f.pay, _ => B("Muted"), true),
            new Col<FinRow>("Profit", 110, f => money(f.rev - f.cost), f => f.rev - f.cost, f => Signed(f.rev - f.cost), true, true),
            new Col<FinRow>("Balance", -1, f => money(f.bal), f => f.bal, Right: true));
        var last4 = G.fin.Skip(Math.Max(0, G.fin.Count - 4)).ToList();
        var ros = roster(G.player);
        var sum = V(KV("Balance", money(c.money), c.money < 0 ? B("Bad") : B("Good")),
            KV("Profit, last 4 weeks", money(last4.Sum(f => f.rev - f.cost)), Signed(last4.Sum(f => f.rev - f.cost))),
            KV("Annual payroll (written deals)", money(ros.Where(w => w.co == G.player && !w.ppa).Sum(w => w.sal))),
            KV("Per-appearance workers", ros.Count(w => w.ppa || w.co != G.player).ToString()),
            KV("Weekly overhead", money(0.03 + Math.Pow(tierOf(c), 2) * 130)),
            KV("TV fee per broadcast", maxLvl(c) >= 1 ? money(tvFee(c, maxLvl(c))) : "—"));
        var chart = FinanceChart(G.fin.Skip(Math.Max(0, G.fin.Count - 52)).ToList());
        return Cols(new double[] { -2, -1 }, Rows(new double[] { 220, -1 }, Panel("Balance, last year", chart, pad: true), Panel("Weekly accounts", table, pad: false)), Scroll(Panel("Summary", sum)));
    }

    static FrameworkElement FinanceChart(List<FinRow> rows)
    {
        var canvas = new Canvas { ClipToBounds = true };
        canvas.SizeChanged += (_, _) => Draw();
        void Draw()
        {
            canvas.Children.Clear(); double W = canvas.ActualWidth, H = canvas.ActualHeight; if (rows.Count < 2 || W < 10) return;
            double lo = rows.Min(r => r.bal), hi = rows.Max(r => r.bal); if (hi - lo < 1e-6) { hi += 1; lo -= 1; }
            var pl = new System.Windows.Shapes.Polyline { Stroke = Ui.B("Accent"), StrokeThickness = 2 };
            for (int i = 0; i < rows.Count; i++) pl.Points.Add(new Point(i * W / (rows.Count - 1), H - 8 - (rows[i].bal - lo) / (hi - lo) * (H - 24)));
            canvas.Children.Add(pl);
            var t1 = Ui.Muted(U.money(hi), 11); Canvas.SetLeft(t1, 4); Canvas.SetTop(t1, 0); canvas.Children.Add(t1);
            var t2 = Ui.Muted(U.money(lo), 11); Canvas.SetLeft(t2, 4); Canvas.SetTop(t2, H - 18); canvas.Children.Add(t2);
        }
        return rows.Count < 2 ? Muted("Not enough history yet.") : (FrameworkElement)canvas;
    }

    // ---------- company & board ----------
    FrameworkElement CompanyScreen()
    {
        var c = G.cos[G.player];
        Header("Company & Board", c.name);
        var pop = V(); foreach (var r in RK) pop.Children.Add(BarRow(REGIONS[r], c.rp[r], 100, r == c.home ? AccentBrush() : Hex("#5B6475")));
        int L = maxLvl(c);
        var tv = V(KV("Broadcast level", LVLS[L]), KV("Home popularity", f0(c.rp[c.home])),
            c.deal != null && c.deal.until > G.day ? KV("TV deal", $"{Math.Round(c.deal.mult * 100)}% of standard until {fmtDate(c.deal.until, false)}{(c.deal.minR > 0 ? $" · quality clause {c.deal.minR}" : "")}") : null,
            L >= 1 ? KV("Fee per broadcast now", money(tvFee(c, L))) : null,
            L < 5 ? KV("Next level needs", $"{THRESH[L + 1]} popularity at home and {OFFER_RATING[L + 1]}+ average ratings") : null,
            V(c.intl.Where(kv => kv.Value > 0).Select(kv => (UIElement)KV("Abroad: " + REGIONS[kv.Key], LVLS[kv.Value])).ToArray()),
            Muted("Broadcasters approach you through the inbox when you qualify. Falling popularity can lose you a deal.", 12, true).M(0, 8, 0, 0));
        var board = G.owner ? V(T("You own this company.", 14, bold: true), Muted($"There is no board, but if the balance falls below {money(-25 - G.startMoney * 0.25)} the company goes bankrupt.", 12.5, true))
            : V(BarRow("Confidence", G.board, 100, Scale(G.board), G.board + "%"), KV("Target average rating", boardTarget(c).ToString()),
                KV("Recent average", c.ratings.Count > 0 ? f1(avg(c.ratings.Skip(Math.Max(0, c.ratings.Count - 6)))) : "—"),
                Muted("The board reviews the company every four weeks: show quality against target, profit, and the bank balance.", 12, true).M(0, 8, 0, 0));
        var shows = V(c.shows.Select(s => (UIElement)KV(s.name, $"{DOWS[s.dow]}{(s.every > 1 ? $" every {s.every} wks" : " weekly")} · {s.cap:N0} seats · {s.len} min · {LVLS[s.lvl]}")).ToArray());
        if (c.ppv != null) shows.Children.Add(KV("Major events", $"{DOWS[c.ppv.dow]} every {c.ppv.every} weeks · {c.ppv.cap:N0} seats · {LVLS[c.ppv.lvl]}"));
        if (shows.Children.Count == 0) shows.Children.Add(Muted("No regular shows. Book events from the Schedule screen."));
        var info = V(KV("Size", sizeOf(c)), KV("Power", f1(power(c))), KV("Based in", c.@base), KV("Bank", money(c.money)),
            KV("Contracts", c.ppa ? "Per appearance" : "Written"), c.brands != null ? KV("Brands", string.Join(", ", c.brands.Values.Select(b => b.n)) + (isSplit(c) ? " (split)" : "")) : null);
        return Scroll(Cols(new double[] { -1, -1 }, V(Panel("Company", info), Panel("Board", board), Panel("Regular shows", shows)), V(Panel("Popularity by region", pop), Panel("Television", tv))));
    }
}
