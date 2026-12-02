// Inbox, roster, wrestler profile, talent search.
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
    // ---------- inbox ----------
    FrameworkElement InboxScreen(string id)
    {
        Header("Inbox", $"{G.inbox.Count(m => !m.read)} unread");
        var m = G.inbox.FirstOrDefault(x => x.id == id) ?? G.inbox.FirstOrDefault(x => !x.read) ?? G.inbox.FirstOrDefault();
        if (m != null) m.read = true;
        var list = Table(G.inbox, x => Go("inbox", x.id, false),
            new Col<Mail>("", 14, x => x.read ? "" : "●", Color: _ => B("Accent")),
            new Col<Mail>("Subject", -1, x => x.subj, Bold: true),
            new Col<Mail>("From", 130, x => x.from, Color: _ => B("Muted")),
            new Col<Mail>("Date", 80, x => fmtDate(x.day, false), x => x.day, _ => B("Muted")));
        if (m != null) foreach (var r in (List<TRow>)list.ItemsSource) if (r.Tag == m) { list.SelectedItem = r; list.ScrollIntoView(r); }
        UIElement body = Muted("No messages.");
        if (m != null)
        {
            var actions = new WrapPanel();
            if (m.done == null && (m.tvrenew > 0 || (m.offer >= 3 && m.region == null)))
            {
                actions.Children.Add(TvNegotiation(m));
                actions.Children.Add(Btn("Decline", () => { m.done = "declined"; Refresh(); }).M(0, 8, 0, 0));
            }
            else if (m.pitch != null && m.done == null)
            {
                actions.Children.Add(Btn("Start this storyline", () =>
                {
                    var a = W(m.pitch[0]); var b = W(m.pitch[1]);
                    if (a == null || b == null || !inRoster(a, G.player) || !inRoster(b, G.player)) { Toast("That pitch is out of date.", true); return; }
                    var f = addFeud(G.player, a.id, b.id, 25); var pe = m.payoff != null ? findEvent(m.payoff) : null;
                    if (f != null && pe != null && !G.results.ContainsKey(pe.id)) planPayoff(f, pe);
                    m.done = "accepted"; Toast($"{a.name} vs {b.name} is under way."); Refresh();
                }, "Primary"));
                actions.Children.Add(Btn("Pass", () => { m.done = "declined"; Refresh(); }));
            }
            else if (m.offer > 0 && m.done == null)
            {
                actions.Children.Add(Btn("Accept offer", () =>
                {
                    var c = G.cos[G.player];
                    if (m.region != null) c.intl[m.region] = m.offer; else acceptOffer(c, m.offer);
                    m.done = "accepted"; Toast("Deal signed."); Refresh();
                }, "Primary"));
                actions.Children.Add(Btn("Decline", () => { m.done = "declined"; Refresh(); }));
            }
            else if (m.spon != null && m.done == null)
            {
                actions.Children.Add(Btn("Accept sponsorship", () =>
                {
                    if (G.spons.Count >= sponsorSlots(G.cos[G.player])) { Toast("All your sponsor slots are full.", true); return; }
                    acceptSponsor(m.spon); m.done = "accepted"; Toast($"{m.spon.name} is on board."); Refresh();
                }, "Primary"));
                actions.Children.Add(Btn("Decline", () => { m.done = "declined"; Refresh(); }));
            }
            else if (m.stay != null && m.done == null && W(m.stay) is Wrestler sw && sw.retiring.HasValue)
            {
                actions.Children.Add(Btn($"Ask {sw.name} to stay (30% raise)", () =>
                {
                    double ch = clamp(0.65 - Math.Max(0, sw.age - 40) * 0.05 - (sw.retWhy == "injury" ? 0.5 : 0), 0.05, 0.8);
                    if (rand() < ch) { sw.retiring = null; sw.ra = sw.age + rint(2, 4); sw.sal = r2(sw.sal * 1.3); sw.wk = Math.Max(sw.wk, 52); sw.mor = clamp(sw.mor + 10, 0, 100); m.done = "accepted"; Toast($"{sw.name} has agreed to keep going."); }
                    else { m.done = "declined"; Toast($"{sw.name} has made up their mind. The farewell run goes on.", true); }
                    Refresh();
                }, "Primary"));
            }
            else if (m.done != null) actions.Children.Add(Badge(m.done == "accepted" ? "Accepted" : "Declined", m.done == "accepted" ? B("Good") : B("Bad")));
            if (m.wid != null && WAny(m.wid) != null) actions.Children.Add(Btn("View " + wn(m.wid), () => Go("profile", m.wid)));
            if (m.go != null) actions.Children.Add(Btn(m.go switch { "schedule" => "Open schedule", "roster" => "Open roster", "company" => "Company & Board", "fin" => "Finances", "home" => "Home", "staff" => "Locker Room", "history" => "History", "talent" => "Talent Search", _ => "Open" },
                () => Go(m.go == "fin" ? "finances" : m.go)));
            body = V(H(m.wid != null && WAny(m.wid) is Wrestler mw ? Face(mw, 52).M(0, 0, 12, 0) : null, V(Head(m.subj, 20), Muted($"From {m.from} · {fmtDate(m.day)}", 12.5))).M(0, 0, 0, 14), T(m.body, 14, wrap: true), actions.M(0, 18, 0, 0));
        }
        return Cols(new double[] { -1, -1.2 }, Panel("Messages", list, pad: false), Panel("Message", Scroll(body)));
    }

    // ---------- roster ----------
    string rosterFilter = "";
    FrameworkElement RosterScreen(string tab)
    {
        tab ??= "all";
        var c = G.cos[G.player]; string R = c.home;
        var all = roster(G.player);
        Header("Roster", $"{all.Count} wrestlers · payroll {money(all.Where(w => w.co == G.player && !w.ppa).Sum(w => w.sal))}/yr",
            ("Everyone", tab == "all", () => Go("roster", "all", false)), ("Men", tab == "M", () => Go("roster", "M", false)), ("Women", tab == "F", () => Go("roster", "F", false)),
            ("Injured", tab == "inj", () => Go("roster", "inj", false)), ("Contracts", tab == "con", () => Go("roster", "con", false)));
        var ws = all.Where(w => tab == "all" || tab == "con" || (tab == "inj" ? w.inj > 0 : w.g == tab)).ToList();
        if (tab == "con") ws = ws.Where(w => w.co == G.player).OrderBy(w => w.wk).ToList(); else ws = ws.OrderByDescending(w => popIn(w, R)).ToList();
        var search = new TextBox { Width = 220, Text = rosterFilter };
        var host = new Border();
        void Fill()
        {
            var f = search.Text.Trim(); rosterFilter = f;
            var rows = f == "" ? ws : ws.Where(w => w.name.Contains(f, StringComparison.OrdinalIgnoreCase)).ToList();
            host.Child = WrestlerTable(rows, R, tab == "con");
        }
        search.TextChanged += (_, _) => Fill(); Fill();
        var tools = H(Muted("Search", 13).M(0, 4, 8, 0), search, Muted($"Popularity shown for {REGIONS[R]}. Click a wrestler for their profile.", 12).M(16, 5, 0, 0));
        return Rows(new double[] { 0, -1 }, tools.M(0, 0, 0, 10), Panel("Wrestlers", host, pad: false));
    }

    DataGrid WrestlerTable(List<Wrestler> ws, string R, bool contracts = false)
    {
        var cols = new List<Col<Wrestler>>
        {
            new("", 32, _ => "", Img: w => Pics.Face(w, 44)),
            new("Name", -2, w => w.name + (w.co != G.player && G.player != null && w.alt.Contains(G.player) ? "  (non-exclusive)" : ""), Bold: true),
            new("Push", 52, w => pushOf(w, G.player), w => -Array.IndexOf(PUSHK, pushOf(w, G.player))),
            new("G", 30, w => w.g),
            new("Age", 44, w => w.age.ToString(), w => w.age, Right: true),
            new("Style", 92, w => STYLE.TryGetValue(w.style, out var s) ? s.name : w.style),
            new("Role", 58, w => ALIGN.TryGetValue(w.align, out var a) ? a : w.align, Color: w => w.align == "H" ? B("Bad") : w.align == "F" ? B("Good") : B("Muted")),
            new("Pop", 50, w => f0(popIn(w, R)), w => popIn(w, R), w => Scale(popIn(w, R)), true, true),
            new("Ability", 76, w => Stars(stars(w)), w => overall(w), _ => B("Warn")),
            new("Gimmick", 120, w => w.gim != null ? $"{w.gim.name} ({gimR(w)})" : "—", w => gimR(w)),
            new("Mom", 46, w => w.mom > 0 ? "+" + f0(w.mom) : f0(w.mom), w => w.mom, w => Signed(w.mom), true),
            new("Morale", 60, w => f0(w.mor), w => w.mor, w => Scale(w.mor), true),
            new("Cond", 50, w => w.inj > 0 ? $"Inj {w.inj}d" : f0(w.cond) + "%", w => w.inj > 0 ? -w.inj : w.cond, w => w.inj > 0 ? B("Bad") : Scale(w.cond), true),
            new("Contract", 90, w => w.co == "FA" ? "Free agent" : $"{w.wk} wks", w => w.wk, w => w.wk <= 8 && w.co != "FA" ? B("Warn") : B("Text"), true),
            new("Pay", 100, w => payStr(w), w => annualCost(w), Right: true)
        };
        return Table(ws, w => Go("profile", w.id), cols.ToArray());
    }

    // ---------- profile ----------
    FrameworkElement ProfileScreen(string id)
    {
        var w = WAny(id); if (w == null) return Muted("Wrestler not found.");
        bool retired = !G.w.ContainsKey(id);
        bool mine = w.co == G.player || w.alt.Contains(G.player);
        var co = G.cos.TryGetValue(w.co, out var cc) ? cc : null;
        Header(w.name, retired ? "Retired" : co != null ? co.name : "Free agent");
        string R = G.cos[G.player].home;

        Grid AttrBlock((string key, string label)[] list)
        {
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            int i = 0;
            foreach (var (k, l) in list)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(24) });
                var lb = T(l, 13, B("Text")); Grid.SetRow(lb, i); g.Children.Add(lb);
                var v = T(w.a[k].ToString(), 14, AttrColor(w.a[k]), bold: true); v.HorizontalAlignment = HorizontalAlignment.Right; Grid.SetRow(v, i); Grid.SetColumn(v, 1); g.Children.Add(v);
                i++;
            }
            return g;
        }
        var attrs = Cols(new double[] { -1, 24, -1, 24, -1 },
            V(Muted("IN-RING", 11.5).M(0, 0, 0, 4), AttrBlock(INRING)), null,
            V(Muted("ENTERTAINMENT", 11.5).M(0, 0, 0, 4), AttrBlock(ENT)), null,
            V(Muted("PHYSICAL", 11.5).M(0, 0, 0, 4), AttrBlock(PHYS),
              Muted("OVERALL", 11.5).M(0, 14, 0, 4), T(Stars(stars(w)), 18, B("Warn")), Muted($"In-ring {f1(inRing(w))} · Entertainment {f1(entV(w))}", 11.5)));

        var info = V(
            KV("Age", w.age.ToString()), KV("Nationality", w.nat), KV("Gender", w.g == "F" ? "Female" : "Male"),
            KV("Style", STYLE.TryGetValue(w.style, out var st) ? st.name : w.style), KV("Role", ALIGN.TryGetValue(w.align, out var al) ? al : w.align),
            KV("Gimmick", w.gim != null ? $"{w.gim.name} ({gimR(w)})" : "—"),
            KV("Push", PUSH[pushOf(w, w.co)].label), KV("Record", $"{w.rec.w}-{w.rec.l}-{w.rec.d}"),
            w.mgr != null ? KV("Manager", wn(w.mgr)) : null,
            KV("Debut", w.deb > 0 ? w.deb.ToString() : "—"),
            KV("Potential", w.pot > 0 ? (w.pot - overall(w) >= 3 ? "High" : w.pot - overall(w) >= 1.5 ? "Some" : "Reached") : "—"),
            w.retiring.HasValue ? KV("Retiring", fmtDate(w.retiring.Value, false), B("Warn")) : null,
            w.school != null ? KV("Trained at", w.school) : null);
        var cond = V(
            BarRow("Condition", w.cond, 100, Scale(w.cond), f0(w.cond) + "%"), BarRow("Morale", w.mor, 100, Scale(w.mor)),
            BarRow("Momentum", w.mom + 50, 100, Signed(w.mom), (w.mom > 0 ? "+" : "") + f0(w.mom)),
            w.inj > 0 ? T($"Injured: out for about {Math.Ceiling(w.inj / 7.0)} week(s)", 13, B("Bad"), bold: true).M(0, 6, 0, 0) : null);
        if (w.moc != null) foreach (var kv in w.moc.Where(x => x.Value != 0).OrderBy(x => x.Value)) cond.Children.Add(KV("  " + MORC[kv.Key], (kv.Value > 0 ? "+" : "") + kv.Value, Signed(kv.Value)));
        var pop = V(); foreach (var r in RK) pop.Children.Add(BarRow(REGIONS[r], w.rp[r], 100, r == w.home ? B("Accent") : Hex("#5B6475")));
        var relBox = V(relsOf(w.id).Where(r => WAny(relOther(r, w.id)) != null).Select(r => (UIElement)LinkBtn(KV(wn(relOther(r, w.id)), r.l + (r.m ? (r.a == w.id ? " (mentor of)" : " (mentored by)") : ""), r.s > 0 ? B("Good") : r.s <= -2 ? B("Bad") : B("Text")), () => Go("profile", relOther(r, w.id)))).ToArray());
        var awardBox = V(w.awards.Select(a => (UIElement)T(a, 13, B("Warn"))).ToArray());
        if (isHof(w.name)) awardBox.Children.Insert(0, T("Hall of Fame", 14, B("Warn"), bold: true));
        var contract = V(
            KV("Company", co != null ? co.name : retired ? "Retired" : "Free agent"),
            w.alt.Count > 0 ? KV("Also works for", string.Join(", ", w.alt.Select(x => G.cos[x].shortName))) : null,
            co != null ? KV("Deal", w.ppa ? "Per appearance" : "Written contract") : null,
            co != null ? KV("Pay", payStr(w)) : null, co != null ? KV("Remaining", $"{w.wk} weeks") : null,
            !retired && !(w.co == G.player) ? KV("Asking (from you)", G.cos[G.player].ppa || w.co != "FA" && w.ppa ? money(askPPA(w, G.player)) + "/show" : money(askSalary(w, G.player)) + "/yr") : null);

        // actions
        var actions = V();
        if (!retired && w.co == G.player)
        {
            var push = Combo(PUSHK, k => PUSH[k].label, w.push ?? "MC");
            push.SelectionChanged += (_, _) => { w.push = push.Sel<string>(); Toast($"{w.name} is now booked as {PUSH[w.push].label.ToLower()}."); };
            var align = Combo(new[] { "F", "H", "T" }, a => ALIGN[a], w.align);
            align.SelectionChanged += (_, _) => { w.align = align.Sel<string>(); };
            var gims = GIMMICKS.Keys.OrderBy(x => x).ToList(); if (w.gim != null && !gims.Contains(w.gim.name)) gims.Insert(0, w.gim.name);
            var gim = Combo(gims, g => g + (gimFit(w, g) is int f ? $"  (fit {f})" : ""), w.gim?.name);
            var gimBtn = Btn("Change gimmick", () => { var g = gim.Sel<string>(); if (g == w.gim?.name) return; setGimmick(w, g, true); Toast($"{w.name} debuts a new gimmick: {g}. It starts cold and grows with use."); Refresh(); });
            actions.Children.Add(KV("Push", push)); actions.Children.Add(KV("Role", align));
            actions.Children.Add(KV("Gimmick", gim)); actions.Children.Add(gimBtn.M(0, 4, 0, 8));
            actions.Children.Add(H(Btn("Release", () =>
            {
                if (MessageBox.Show(this, $"Release {w.name}? Their titles will be vacated.", "Release", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
                leave(w, G.player); Toast($"{w.name} has been released."); Go("roster");
            })));
        }
        if (!retired && (w.co != G.player || w.wk <= 26)) actions.Children.Add(OfferForm(w));

        // titles & history
        var hist = Table(w.hist, null,
            new Col<Hist>("Date", 90, h => fmtDate(h.d, false), h => h.d, _ => B("Muted")),
            new Col<Hist>("Event", 170, h => h.e),
            new Col<Hist>("", 30, h => h.res, Color: h => h.res == "W" ? B("Good") : h.res == "L" ? B("Bad") : B("Muted"), Bold: true),
            new Col<Hist>("Segment", -1, h => h.t),
            new Col<Hist>("Rating", 56, h => f0(h.r), h => h.r, h => Scale(h.r), true));
        var held = heldBy(w.id);
        var titleBox = held.Count == 0 ? (UIElement)Muted("No championships.") : V(held.Select(t => (UIElement)T(t.name, 13.5, B("Warn"), bold: true)).ToArray());

        var headBand = new Border
        {
            Background = co != null ? Mix(co.color, 0.25) : Hex("#2A2E37"), CornerRadius = new CornerRadius(3), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 10, 10),
            Child = Cols(new double[] { -1, 0 },
                H(Face(w, 96).M(0, 0, 16, 0), V(T(w.name, 26, bold: true), Muted($"{(co != null ? co.name : "Free agent")} · {PUSH[pushOf(w, w.co)].label} · {(ALIGN.TryGetValue(w.align, out var aa) ? aa : "")} · Age {w.age}", 13), co != null ? CoCrest(co, 30).M(0, 10, 0, 0) : null)),
                H(V(Muted("POPULARITY", 11), T(f0(w.pop), 26, Scale(w.pop), bold: true)).M(0, 0, 24, 0), V(Muted("ABILITY", 11), T(Stars(stars(w)), 22, B("Warn")))))
        };
        var left = V(Panel("Attributes", attrs), Panel("Recent matches", new Border { Height = 300, Child = hist }, pad: false));
        var mid = V(Panel("Details", info), Panel("Condition & morale", cond), Panel("Championships", titleBox),
            relBox.Children.Count > 0 ? Panel("Relationships", relBox) : null, awardBox.Children.Count > 0 ? Panel("Honours", awardBox) : null);
        if (retired && !w.dead.HasValue && comebackChance(w, G.cos[G.player]) > 0)
            actions.Children.Add(V(Muted($"Retired {(w.ret != null && w.ret.day >= 0 ? fmtDate(w.ret.day, false) : "before the game began")}. Chance they'd return for you: about {f0(comebackChance(w, G.cos[G.player]) * 100)}%.", 12.5, true),
                Btn($"Offer a comeback ({money(askPPA(w, G.player) * 1.5)}/show)", () =>
                {
                    if (rand() < comebackChance(w, G.cos[G.player])) { comeback(w, G.player, r2(askPPA(w, G.player) * 1.5)); Toast($"{w.name} is coming out of retirement!"); Go("profile", w.id, false); }
                    else { w.ret.day = G.day; Toast($"{w.name} turned you down. Maybe in a year or so.", true); Refresh(); }
                }, "Primary").M(0, 8, 0, 0)));
        var right = V(Panel("Popularity", pop), Panel("Contract", contract), actions.Children.Count > 0 ? Panel(w.co == G.player ? "Management" : "Make an offer", actions) : null);
        return Scroll(V(headBand, Cols(new double[] { -1.6, -1, -1 }, left, mid, right)));
    }

    UIElement OfferForm(Wrestler w)
    {
        var c = G.cos[G.player];
        bool canPpa = true; bool ppaDefault = c.ppa || (w.co != "FA" && w.co != G.player && w.ppa);
        var ppa = new CheckBox { Content = "Per-appearance deal" + (w.co != "FA" && w.co != G.player && w.ppa ? " (non-exclusive)" : ""), IsChecked = ppaDefault, IsEnabled = canPpa };
        var amt = new TextBox { Width = 90 };
        void SetAsk() => amt.Text = r2(ppa.IsChecked == true ? askPPA(w, G.player) : askSalary(w, G.player)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        SetAsk(); ppa.Checked += (_, _) => SetAsk(); ppa.Unchecked += (_, _) => SetAsk();
        var weeks = Combo(new[] { 26, 52, 104, 156 }, x => $"{x} weeks", 52);
        var msg = Muted("", 12.5, true);
        return V(Muted("Amount in $K (per show for appearance deals, per year for written contracts).", 12, true),
            KV("Amount ($K)", amt).M(0, 6, 0, 0), KV("Length", weeks), ppa.M(0, 6, 0, 6),
            Btn("Make offer", () =>
            {
                if (!double.TryParse(amt.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var a)) { msg.Text = "Enter a number."; return; }
                bool p = ppa.IsChecked == true; var r = evalOffer(w, a, weeks.Sel<int>(), p);
                msg.Text = r.msg; msg.Foreground = r.ok ? B("Good") : B("Warn");
                if (r.ok) { sign(w, G.player, a, weeks.Sel<int>(), p); if (G.cos[G.player].pop >= 20) news($"{G.cos[G.player].shortName} has signed {w.name}.", G.player); Toast(r.msg); Refresh(); }
            }, "Primary"), msg.M(0, 6, 0, 0));
    }

    // ---------- talent search ----------
    FrameworkElement TalentScreen(string tab)
    {
        tab ??= "fa";
        var c = G.cos[G.player];
        Header("Talent Search", "Free agents and wrestlers whose contracts are running out",
            ("Free agents", tab == "fa", () => Go("talent", "fa", false)), ("Expiring elsewhere", tab == "exp", () => Go("talent", "exp", false)),
            ("Per-appearance workers", tab == "ppa", () => Go("talent", "ppa", false)), ("Prospects", tab == "pro", () => Go("talent", "pro", false)));
        string R = c.home;
        var ws = G.w.Values.Where(w => tab == "pro" ? w.co == "FA" && w.age <= 25 && w.pot > 0 && w.pot - overall(w) >= 2 : tab == "fa" ? w.co == "FA" : tab == "exp" ? w.co != "FA" && w.co != G.player && w.wk <= 8 : w.co != "FA" && w.co != G.player && w.ppa && !w.alt.Contains(G.player))
            .OrderByDescending(w => popIn(w, R)).Take(1500).ToList();
        var region = Combo(new[] { "ALL" }.Concat(RK), r => r == "ALL" ? "All regions" : REGIONS[r], "ALL");
        var gender = Combo(new[] { "ALL", "M", "F" }, g => g == "ALL" ? "Everyone" : g == "M" ? "Men" : "Women", "ALL");
        var host = new Border();
        void Fill()
        {
            var r = region.Sel<string>(); var g = gender.Sel<string>();
            var rows = ws.Where(w => (r == "ALL" || w.home == r) && (g == "ALL" || w.g == g)).ToList();
            host.Child = Table(rows, w => Go("profile", w.id),
                new Col<Wrestler>("", 32, _ => "", Img: w => Pics.Face(w, 44)),
                new Col<Wrestler>("Name", -2, w => w.name, Bold: true),
                new Col<Wrestler>("Company", 90, w => w.co == "FA" ? "—" : G.cos[w.co].shortName),
                new Col<Wrestler>("G", 30, w => w.g), new Col<Wrestler>("Age", 44, w => w.age.ToString(), w => w.age, Right: true),
                new Col<Wrestler>("From", 110, w => REGIONS[w.home]),
                new Col<Wrestler>("Style", 92, w => STYLE.TryGetValue(w.style, out var s) ? s.name : w.style),
                new Col<Wrestler>("Pop here", 70, w => f0(popIn(w, R)), w => popIn(w, R), w => Scale(popIn(w, R)), true, true),
                new Col<Wrestler>("Best pop", 70, w => f0(w.pop), w => w.pop, w => Scale(w.pop), true),
                new Col<Wrestler>("Ability", 76, w => Stars(stars(w)), w => overall(w), _ => B("Warn")),
                new Col<Wrestler>("Contract", 80, w => w.co == "FA" ? "Free" : $"{w.wk} wks", w => w.wk, Right: true),
                new Col<Wrestler>("Asking", 110, w => c.ppa || w.ppa && w.co != "FA" ? money(askPPA(w, G.player)) + "/show" : money(askSalary(w, G.player)) + "/yr", w => askSalary(w, G.player), Right: true));
        }
        region.SelectionChanged += (_, _) => Fill(); gender.SelectionChanged += (_, _) => Fill(); Fill();
        return Rows(new double[] { 0, -1 }, H(Muted("Region", 13).M(0, 4, 8, 0), region, Muted("Show", 13).M(16, 4, 8, 0), gender).M(0, 0, 0, 10), Panel($"{ws.Count} wrestlers", host, pad: false));
    }
}
