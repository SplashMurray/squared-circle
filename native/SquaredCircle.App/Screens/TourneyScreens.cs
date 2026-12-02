// Tournaments screen, tournament matches in the planner, TV-deal negotiation, tours.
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
    static string SideName(List<string> sd) => names(sd);

    // ---------- tournaments ----------
    FrameworkElement TourneysScreen(string id)
    {
        var mine = G.tinst.Values.Where(t => t.co == G.player).OrderByDescending(t => t.status == "running").ThenByDescending(t => t.finalDay).ToList();
        var defs = G.tdefs.Values.Where(d => d.co == G.player).OrderBy(d => d.month).ToList();
        var sel = (id != null && G.tinst.TryGetValue(id, out var x) ? x : null) ?? mine.FirstOrDefault();
        Header("Tournaments", $"{mine.Count(t => t.status == "running")} running · {defs.Count} on your calendar");

        var list = Table(mine, t => Go("tourneys", t.id, false),
            new Col<TInst>("Tournament", -1, t => $"{t.name} {t.year}", Bold: true),
            new Col<TInst>("Type", 120, t => TKIND[t.kind]),
            new Col<TInst>("Final", 100, t => fmtDate(t.finalDay, false), t => t.finalDay),
            new Col<TInst>("Status", 110, t => t.status == "running" ? "Running" : "Won by " + names(t.winner ?? new()), Color: t => t.status == "running" ? B("Warn") : B("Muted")));
        UIElement detail = Muted("No tournaments yet. Annual tournaments start a few weeks before their final.", 13, true);
        if (sel != null)
        {
            var v = V(Head($"{sel.name} {sel.year}", 20), Muted($"{TKIND[sel.kind]} · {sel.entrants.Count} {(sel.tag ? "teams" : "entrants")} · final at {sel.finalName} ({fmtDate(sel.finalDay)})", 12.5).M(0, 0, 0, 10));
            if (sel.winner != null) v.Children.Add(T("Winner: " + names(sel.winner), 15, B("Warn"), bold: true).M(0, 0, 0, 10));
            if (sel.kind == "league" && sel.blocks != null)
            {
                for (int bi = 0; bi < sel.blocks.Count; bi++)
                {
                    var st = standings(sel, bi);
                    v.Children.Add(Muted("BLOCK " + "AB"[bi], 11.5).M(0, 6, 0, 2));
                    foreach (var s in st) v.Children.Add(Cols(new double[] { -1, 40, 70 }, T(names(s.key.Split('+')), 13), T(s.p + " pts", 13, bold: true), Muted($"{s.w}-{s.l}-{s.d}", 12)).M(0, 1, 0, 1));
                }
            }
            if (sel.kind is "rumble" or "ladder" or "gauntlet")
                v.Children.Add(V(Muted("ENTRANTS", 11.5).M(0, 6, 0, 2), T(string.Join(" · ", sel.entrants.Select(SideName)), 12.5, wrap: true)));
            var rounds = sel.matches.GroupBy(m => m.round).ToList();
            foreach (var g in rounds)
            {
                v.Children.Add(Muted(g.Key.ToUpperInvariant(), 11.5).M(0, 10, 0, 2));
                foreach (var m in g)
                {
                    string txt = m.sides.Count > 2 ? $"{m.sides.Count} entrants" : string.Join(" vs ", m.sides.Select(SideName));
                    string res = !m.done ? "To be booked" : m.winner < 0 ? "Draw" : "Winner: " + names(m.sides[m.winner]) + (m.offair ? " (off-air)" : $" · {f0(m.r)}");
                    v.Children.Add(Cols(new double[] { -1, -1 }, T(txt, 13), T(res, 12.5, m.done ? B("Text") : B("Muted"))).M(0, 2, 0, 2));
                }
            }
            detail = v;
        }
        var cal = V(defs.Select(d => (UIElement)V(T(d.name, 13.5, bold: true), Muted($"{TKIND[d.kind]} · {MONS[d.month - 1]}{(d.tag ? " · tag teams" : "")}{(d.div == "F" ? " · women" : "")} · prestige {d.prestige}" + (d.hist.Count > 0 ? $" · last won by {d.hist[^1].w} ({d.hist[^1].y})" : ""), 12, true)).M(0, 3, 0, 5)).ToArray());
        if (defs.Count == 0) cal.Children.Add(Muted("None yet.", 12.5));
        return Cols(new double[] { -1, -1.2, -1 }, Rows(new double[] { -1, 0 }, Panel("Your tournaments", list, pad: false), Panel("Create a tournament", CreateTourneyForm())),
            Panel("Tournament", Scroll(detail)), Panel("Annual calendar", Scroll(cal)));
    }

    UIElement CreateTourneyForm()
    {
        var name = new TextBox { Text = G.cos[G.player].shortName + " Cup", Width = 200 };
        var kind = Combo(TKIND.Keys.ToList(), k => TKIND[k], "bracket");
        var div = Combo(new[] { "M", "F" }, d => d == "M" ? "Men" : "Women", "M");
        var tag = new CheckBox { Content = "Tag teams" };
        var finals = upcoming(G.player, G.day + 14, 120).ToList();
        var fin = Combo(finals, e => $"{e.name} ({fmtDate(e.day, false)})", finals.FirstOrDefault(e => e.kind == "PPV"));
        var size = Combo(new[] { 0, 4, 8, 16 }, s => s == 0 ? "Automatic" : s + " entrants", 0);
        var repeat = new CheckBox { Content = "Hold it every year" };
        var msg = Muted("", 12.5, true);
        return V(KV("Name", name), KV("Format", kind), KV("Division", div), tag.M(0, 4, 0, 4), KV("Final at", fin), KV("Size (knockout)", size), repeat.M(0, 4, 0, 4),
            Btn("Announce tournament", () =>
            {
                var f = fin.Sel<Ev>(); if (f == null) { msg.Text = "You need an event at least two weeks away for the final."; return; }
                var t = createTourney(name.Text.Trim() == "" ? "Tournament" : name.Text.Trim(), kind.Sel<string>(), tag.IsChecked == true, div.Sel<string>(), f, repeat.IsChecked == true, size.Sel<int>());
                if (t == null) { msg.Text = "There aren't enough eligible wrestlers for that tournament."; return; }
                Toast($"The {t.name} is on."); Go("tourneys", t.id, false);
            }, "Primary").M(0, 6, 0, 0), msg);
    }

    /// <summary>Tournament matches that can go on this event's card.</summary>
    UIElement TourneyDuePanel(Ev ev, List<Segment> card)
    {
        var due = tourDue(ev).Where(d => !card.Any(s => s.tref != null && s.tref.mid == d.m.id && s.tref.tid == d.inst.id)).ToList();
        if (due.Count == 0) return null;
        var v = V();
        foreach (var (inst, m) in due)
        {
            var seg = tourSeg(inst, m);
            string label = m.sides.Count > 2 ? $"{inst.name} {m.round} ({m.sides.Count} entrants)" : $"{inst.name} {m.round}: {string.Join(" vs ", m.sides.Select(SideName))}";
            var win = Combo(Enumerable.Range(0, m.sides.Count).ToList(), i => names(m.sides[i]), 0);
            if (inst.kind == "league" && m.sides.Count == 2) { win.Items.Add(new ComboBoxItem { Content = "Draw", Tag = -1 }); }
            v.Children.Add(V(T(label, 13, bold: true), H(Muted("Winner", 12).M(0, 4, 8, 0), win, Btn("Add to card", () =>
            {
                var s = tourSeg(inst, m); s.winner = win.Sel<int>(); if (s.winner < 0) s.finish = "nc";
                card.Add(s); G.cards[ev.id] = card; Refresh();
            }).M(8, 0, 0, 0)).M(0, 4, 0, 0)).M(0, 4, 0, 8));
        }
        return Panel("Tournament matches", v);
    }

    // ---------- TV negotiation (inbox) ----------
    UIElement TvNegotiation(Mail m)
    {
        var c = G.cos[G.player]; int lvl = m.tvrenew > 0 ? m.tvrenew : m.offer;
        m.noise ??= Math.Round(rnd(-0.4, 0.4), 2);
        var ask = Combo(new[] { 1.0, 1.05, 1.1, 1.15, 1.2, 1.25, 1.3, 1.35, 1.4, 1.45, 1.5 }, a => $"{Math.Round(a * 100)}% of the standard fee ({money(FEE[lvl] * MARKET[c.home] / MARKET["NA"] * Math.Pow(c.rp[c.home] / 60, 2) * (c.home == "NA" ? 1 : 0.8) * a)} now)", 1.15);
        var years = Combo(new[] { 1, 2, 3, 4, 5 }, y => y + (y == 1 ? " year" : " years"), 2);
        var clause = new CheckBox { Content = $"Accept a quality clause (keep shows above about {Math.Max(45, OFFER_RATING[lvl] - 3)})" };
        var msg = Muted($"Attempts left: {3 - m.tries}", 12.5, true);
        return V(T("Negotiate the deal", 14, bold: true).M(0, 6, 0, 4),
            Muted("Your leverage is your popularity at home and your recent show ratings. Longer deals and a quality clause make the network more generous.", 12, true),
            KV("Rights fee", ask).M(0, 6, 0, 0), KV("Length", years), clause.M(0, 4, 0, 4),
            Btn("Propose", () =>
            {
                var r = negotiateTV(c, lvl, ask.Sel<double>(), years.Sel<int>(), clause.IsChecked == true, m.noise ?? 0);
                if (r.ok)
                {
                    signDeal(c, lvl, ask.Sel<double>(), years.Sel<int>(), clause.IsChecked == true);
                    if (m.tvrenew == 0) acceptOffer(c, lvl);
                    m.done = "accepted"; Toast($"Deal signed: {Math.Round(ask.Sel<double>() * 100)}% for {years.Sel<int>()} year(s)."); Refresh(); return;
                }
                m.tries++;
                if (m.tries >= 3) { m.done = "declined"; if (m.tvrenew == 0) G.offers.Remove(m.offer.ToString()); Toast("The network walked away. They may come back later.", true); Refresh(); return; }
                msg.Text = (r.max > 1 ? $"They won't go that high. Their best is about {Math.Round(r.max * 100)}% on these terms." : "They'll only pay the standard rate on these terms. A longer deal or a quality clause might move them.") + $" Attempts left: {3 - m.tries}.";
            }, "Primary").M(0, 6, 0, 0), msg);
    }

    // ---------- tours (schedule) ----------
    UIElement TourForm()
    {
        var c = G.cos[G.player];
        var name = new TextBox { Text = c.shortName + " Tour", Width = 200 };
        var region = Combo(RK, r => REGIONS[r], RK.First(r => r != c.home));
        var n = Combo(new[] { 3, 4, 5, 6, 8, 10 }, x => x + " dates", 5);
        var gap = Combo(new[] { 1, 2, 3, 7 }, x => x == 1 ? "Every day" : x == 7 ? "Weekly" : $"Every {x} days", 2);
        int guess = (int)Math.Min(20000, Math.Max(300, demand(new Ev { co = c.id, region = c.home }, null) * 0.6));
        var cap = Combo(new[] { 300, 800, 1500, 3000, 6000, 12000, 20000 }, x => $"About {x:N0} seats", new[] { 300, 800, 1500, 3000, 6000, 12000, 20000 }.OrderBy(x => Math.Abs(x - guess)).First());
        var start = Combo(Enumerable.Range(7, 60).Select(d => G.day + d).ToList(), d => fmtDate(d), G.day + 14);
        var finale = new CheckBox { Content = "Make the last date a major event" };
        return V(Muted("A run of live events in one region, in real venues. Travel is cheaper than one-off trips and fans there grow faster.", 12, true),
            KV("Tour name", name).M(0, 6, 0, 0), KV("Region", region), KV("Dates", n), KV("Spacing", gap), KV("Venue size", cap), KV("Starts", start), finale.M(0, 4, 0, 4),
            Btn("Book tour", () =>
            {
                int made = bookTour(c, name.Text.Trim() == "" ? c.shortName + " Tour" : name.Text.Trim(), region.Sel<string>(), n.Sel<int>(), gap.Sel<int>(), cap.Sel<int>(), start.Sel<int>(), finale.IsChecked == true);
                Toast($"{made} tour date{(made == 1 ? "" : "s")} booked."); Refresh();
            }, "Primary").M(0, 6, 0, 0));
    }
}
