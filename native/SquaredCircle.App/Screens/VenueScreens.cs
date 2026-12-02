// Venues: your bookings (and changing them), finding venues (buy, exclusive deals), building your own.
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
    string venTab = "book", venRegion;

    static string VenueStatus(Venue v)
    {
        var bits = new List<string>();
        if (v.ready > G.day) bits.Add($"Being built — ready {fmtDate(v.ready, false)}");
        if (v.owner != null) bits.Add("Owned by " + (G.cos.TryGetValue(v.owner, out var o) ? o.shortName : v.owner));
        if (v.excl != null && v.exclUntil > G.day) bits.Add($"Exclusive to {(G.cos.TryGetValue(v.excl, out var e) ? e.shortName : v.excl)} until {fmtDate(v.exclUntil, false)}");
        return string.Join(" · ", bits);
    }

    FrameworkElement VenuesScreen(string arg)
    {
        if (arg != null && arg.StartsWith("pick:")) return VenuePicker(arg[5..]);
        if (arg != null) venTab = arg;
        var c = G.cos[G.player];
        Header("Venues", $"{G.venues.Values.Count(v => v.owner == G.player)} owned · {G.venues.Values.Count(v => v.excl == G.player && v.exclUntil > G.day)} exclusive deals",
            ("Your bookings", venTab == "book", () => Go("venues", "book", false)), ("Find venues", venTab == "find", () => Go("venues", "find", false)),
            ("Build a venue", venTab == "build", () => Go("venues", "build", false)));
        if (venTab == "find") return VenueFinder(c);
        if (venTab == "build") return VenueBuilder(c);
        // bookings
        var evs = upcoming(G.player, G.day, 220).Where(e => !G.results.ContainsKey(e.id)).ToList();
        var table = Table(evs, e => Go("venues", "pick:" + e.id),
            new Col<Ev>("Date", 110, e => fmtDate(e.day), e => e.day),
            new Col<Ev>("Event", -1.4, e => e.name, Bold: true),
            new Col<Ev>("Type", 110, e => e.kind == "PPV" ? (e.aTier ? "Major (A)" : "Major (B)") : e.kind == "TV" ? "Television" : "Live event", Color: e => e.aTier ? B("Warn") : B("Text")),
            new Col<Ev>("Venue", -1.4, e => e.venueName != "" ? e.venueName : "Not booked yet", Color: e => e.venueName != "" ? B("Text") : B("Muted")),
            new Col<Ev>("Seats", 80, e => e.venue != null ? e.cap.ToString("N0") : "—", e => e.cap, Right: true),
            new Col<Ev>("Hire", 90, e => venueFor(e.id) is Venue v ? (v.owner == G.player ? "Owned" : money(venueRent(v))) : "—", Right: true),
            new Col<Ev>("Expected crowd", 110, e => f0(Math.Min(e.cap, expectedCrowd(e))), e => expectedCrowd(e), Right: true));
        var info = V(Muted("Your events team books venues ahead: regular shows by the first week of the month before, B-tier major events at least three months ahead, A-tier events at least six months ahead. Click an event to change its venue.", 12.5, true),
            KV("Owned venues", string.Join(", ", G.venues.Values.Where(v => v.owner == G.player).Select(v => v.name + (v.ready > G.day ? " (being built)" : ""))) is var ow && ow != "" ? ow : "None").M(0, 10, 0, 0),
            KV("Exclusive deals", string.Join(", ", G.venues.Values.Where(v => v.excl == G.player && v.exclUntil > G.day).Select(v => v.name)) is var ex && ex != "" ? ex : "None"),
            KV("Weekly venue upkeep", money(G.venues.Values.Where(v => v.owner == G.player && v.ready <= G.day).Sum(venueUpkeep) + G.venues.Values.Where(v => v.excl == G.player && v.exclUntil > G.day).Sum(v => v.exclFee / 52))));
        return Cols(new double[] { -2.2, -1 }, Panel("Upcoming events and their venues", table, pad: false), Scroll(Panel("Your venues", info)));
    }

    FrameworkElement VenuePicker(string evId)
    {
        var ev = findEvent(evId); if (ev == null) return Muted("That event no longer exists.");
        Header("Choose a venue", $"{ev.name} · {fmtDate(ev.day)} · {REGIONS[ev.region]}", ("Back to bookings", false, () => Go("venues", "book", false)));
        double exp = expectedCrowd(ev);
        var opts = venueOptions(ev).Take(300).ToList();
        var table = Table(opts, v => { bookVenue(ev, v); Toast($"{ev.name} is now at {v.name}."); Go("venues", "book", false); },
            new Col<Venue>("Venue", -1.6, v => v.name, Bold: true),
            new Col<Venue>("Seats", 80, v => v.cap.ToString("N0"), v => v.cap, Right: true),
            new Col<Venue>("Prestige", 70, v => f0(v.imp), v => v.imp, Right: true),
            new Col<Venue>("Hire", 90, v => v.owner == G.player ? "Owned" : money(venueRent(v)), v => v.owner == G.player ? 0 : venueRent(v), Right: true),
            new Col<Venue>("Likely fill", 80, v => f0(Math.Min(100, exp / v.cap * 100)) + "%", v => exp / v.cap, v => Scale(Math.Min(100, exp / v.cap * 100)), true),
            new Col<Venue>("", -1, v => VenueStatus(v), Color: _ => B("Muted")));
        var cur = venueFor(ev.id);
        return Rows(new double[] { 0, -1 }, Muted($"Currently: {(cur != null ? $"{cur.name} ({cur.cap:N0} seats)" : "not booked")}. Your team expects around {exp:N0} fans. A half-empty building hurts the show and the gate; an oversized venue costs far more to hire. Click a venue to book it.", 12.5, true).M(0, 0, 0, 10),
            Panel("Free venues on that date (best fit first)", table, pad: false));
    }

    FrameworkElement VenueFinder(Company c)
    {
        venRegion ??= c.home;
        var region = Combo(RK, r => REGIONS[r], venRegion);
        region.SelectionChanged += (_, _) => { venRegion = region.Sel<string>(); Refresh(); };
        var search = new TextBox { Width = 200 };
        var host = new Border(); var detail = new Border { Child = Muted("Click a venue to buy it or bid for an exclusive contract.", 13, true).M(12) };
        void ShowDetail(Venue v)
        {
            var amt = new TextBox { Text = exclBase(v).ToString("0"), Width = 90, TextAlignment = TextAlignment.Right };
            var years = Combo(new[] { 1, 2, 3, 5 }, y => y + (y == 1 ? " year" : " years"), 3);
            var msg = Muted("", 12.5, true);
            var p = V(Head(v.name, 18), Muted($"{REGIONS[v.region]} · {v.cap:N0} seats · prestige {f0(v.imp)}", 12.5),
                Muted(VenueStatus(v), 12.5, true).M(0, 4, 0, 8),
                KV("Hire per show", money(venueRent(v))), KV("Upkeep if owned", money(venueUpkeep(v)) + "/wk"),
                KV("Price to buy", v.owner == null ? money(buyPrice(v)) : "Not for sale"),
                KV("Building one this size", $"{money(buildCost(v.cap))} and {buildDays(v.cap) / 30} months"));
            if (v.owner == null)
                p.Children.Add(Btn($"Buy {v.name} ({money(buyPrice(v))})", () =>
                {
                    if (MessageBox.Show(this, $"Buy {v.name} for {money(buyPrice(v))}?", "Buy venue", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
                    var r = buyVenue(c, v); Toast(r.msg, !r.ok); if (r.ok) Refresh();
                }, "Primary").M(0, 10, 0, 0));
            if (v.owner == null || v.owner == c.id)
            {
                p.Children.Add(Muted("EXCLUSIVE CONTRACT", 11.5).M(0, 14, 0, 4));
                p.Children.Add(Muted($"Only your promotion could run shows here. The venue's minimum is {money(exclBase(v))} a year; rival promotions in the region may bid too.", 12, true));
                p.Children.Add(KV("Your bid ($K per year)", amt)); p.Children.Add(KV("Length", years));
                p.Children.Add(Btn("Place bid", () =>
                {
                    if (!double.TryParse(amt.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var a)) { msg.Text = "Enter a number."; return; }
                    var r = bidExclusive(c, v, a, years.Sel<int>()); msg.Text = r.msg; msg.Foreground = r.ok ? B("Good") : B("Warn"); if (r.ok) Toast(r.msg);
                }).M(0, 6, 0, 0));
                p.Children.Add(msg);
            }
            detail.Child = Scroll(p.M(4, 0, 12, 12));
        }
        void Fill()
        {
            var f = search.Text.Trim();
            var rows = G.venues.Values.Where(v => v.region == venRegion && (f == "" || v.name.Contains(f, StringComparison.OrdinalIgnoreCase))).OrderByDescending(v => v.imp).ThenByDescending(v => v.cap).ToList();
            host.Child = Table(rows, ShowDetail,
                new Col<Venue>("Venue", -1.6, v => v.name, Bold: true),
                new Col<Venue>("Seats", 80, v => v.cap.ToString("N0"), v => v.cap, Right: true),
                new Col<Venue>("Prestige", 70, v => f0(v.imp), v => v.imp, Right: true),
                new Col<Venue>("Hire", 90, v => money(venueRent(v)), v => venueRent(v), Right: true),
                new Col<Venue>("", -1.2, v => VenueStatus(v), Color: v => v.owner == G.player || v.excl == G.player ? B("Good") : B("Muted")));
        }
        search.TextChanged += (_, _) => Fill(); Fill();
        return Rows(new double[] { 0, -1 }, H(Muted("Region", 13).M(0, 4, 8, 0), region, Muted("Search", 13).M(16, 4, 8, 0), search).M(0, 0, 0, 10),
            Cols(new double[] { -1.6, -1 }, Panel("Venues", host, pad: false), Panel("Venue", detail)));
    }

    FrameworkElement VenueBuilder(Company c)
    {
        var name = new TextBox { Text = c.shortName + " Arena", Width = 240 };
        var region = Combo(RK, r => REGIONS[r], c.home);
        var sizes = new[] { 300, 600, 1200, 2500, 5000, 10000, 17000, 25000, 45000, 80000 };
        var size = Combo(sizes, s => $"{s:N0} seats — {money(buildCost(s))}, about {Math.Round(buildDays(s) / 30.4)} months", 2500);
        var msg = Muted("", 12.5, true);
        var form = V(Muted("A venue you own has no hire fee — only weekly upkeep — and your events team will use it whenever it suits the crowd. Building is the cheapest way to own one, but big venues take years. Buying an existing venue (Find venues) is quicker but costs more.", 12.5, true),
            KV("Name", name).M(0, 10, 0, 0), KV("Region", region), KV("Capacity", size),
            Btn("Start construction", () =>
            {
                int cap = size.Sel<int>();
                if (MessageBox.Show(this, $"Build {name.Text} ({cap:N0} seats) for {money(buildCost(cap))}? It will be ready around {fmtDate(G.day + buildDays(cap), false)}.", "Build a venue", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
                var r = buildVenue(c, name.Text.Trim() == "" ? c.shortName + " Arena" : name.Text.Trim(), region.Sel<string>(), cap);
                msg.Text = r.msg; msg.Foreground = r.ok ? B("Good") : B("Bad"); if (r.ok) Toast(r.msg);
            }, "Primary").M(0, 10, 0, 0), msg.M(0, 8, 0, 0));
        var mine = V(G.venues.Values.Where(v => v.owner == G.player).Select(v => (UIElement)V(T(v.name, 13.5, bold: true), Muted($"{REGIONS[v.region]} · {v.cap:N0} seats · {(v.ready > G.day ? $"ready {fmtDate(v.ready, false)}" : $"open · upkeep {money(venueUpkeep(v))}/wk")}", 12)).M(0, 3, 0, 6)).ToArray());
        if (mine.Children.Count == 0) mine.Children.Add(Muted("You don't own any venues.", 12.5));
        return Scroll(Cols(new double[] { -1, -1 }, Panel("Build a new venue", form), Panel("Your venues", mine)));
    }
}
