// Locker room (morale, relationships, staff), business (merch, sponsors, brand split) and history.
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
    // ---------- locker room ----------
    FrameworkElement LockerScreen(string tab)
    {
        tab ??= "morale";
        var c = G.cos[G.player];
        var ros = roster(G.player).Where(w => w.co == G.player).ToList();
        Header("Locker Room", $"Average morale {f0(ros.Count > 0 ? avg(ros.Select(w => w.mor)) : 0)}{(c.leader != null ? $" · locker-room leader: {wn(c.leader)}" : "")}",
            ("Morale", tab == "morale", () => Go("staff", "morale", false)), ("Relationships", tab == "rel", () => Go("staff", "rel", false)),
            ("Road agents & staff", tab == "staff", () => Go("staff", "staff", false)), ("Business", tab == "biz", () => Go("staff", "biz", false)));
        if (tab == "rel")
        {
            var ids = ros.Select(w => w.id).ToHashSet();
            var rels = G.rel.Where(r => ids.Contains(r.a) || ids.Contains(r.b)).Where(r => G.w.ContainsKey(r.a) && G.w.ContainsKey(r.b)).OrderBy(r => r.s).ToList();
            return Panel("Relationships involving your roster", Table(rels, r => Go("profile", ids.Contains(r.a) ? r.a : r.b),
                new Col<Rel>("Wrestler", -1, r => wn(r.a), Bold: true), new Col<Rel>("With", -1, r => wn(r.b)),
                new Col<Rel>("Relationship", -1, r => r.l + (r.m ? " (mentor)" : ""), r => r.s, r => r.s > 0 ? B("Good") : r.s <= -2 ? B("Bad") : B("Muted")),
                new Col<Rel>("Same company", 110, r => W(r.a)?.co == W(r.b)?.co ? "Yes" : "No"),
                new Col<Rel>("Effect", -1.6, r => r.s > 0 ? "Better tag/team chemistry, happier locker room" : r.s <= -2 ? "Tension backstage; matches between them get a stiff edge" : "")), pad: false);
        }
        if (tab == "staff")
        {
            var mine = staffOf(G.player).OrderByDescending(s => s.q).ToList();
            var fa = G.staff.Values.Where(s => s.co == "FA" && s.age < 78).OrderByDescending(s => s.q).ToList();
            var mineT = Table(mine, s => { if (MessageBox.Show(this, $"Let {s.name} go?", "Road agents", MessageBoxButton.OKCancel) == MessageBoxResult.OK) { s.co = "FA"; s.sal = 0; c.agentB = agentBonus(G.player); Refresh(); } },
                new Col<Staff>("Road agent", -1, s => s.name, Bold: true), new Col<Staff>("Age", 50, s => s.age.ToString(), s => s.age, Right: true),
                new Col<Staff>("Quality", 70, s => s.q.ToString(), s => s.q, s => Scale(s.q), true, true), new Col<Staff>("Salary", 100, s => money(s.sal) + "/yr", s => s.sal, Right: true),
                new Col<Staff>("Contract", 80, s => s.wk + " wks", s => s.wk, Right: true));
            var faT = Table(fa, s => { double ask = agentAsk(s, G.player); if (MessageBox.Show(this, $"Hire {s.name} (quality {s.q}) for {money(ask)} a year on a two-year deal?", "Hire road agent", MessageBoxButton.OKCancel) == MessageBoxResult.OK) { hireStaff(s, G.player, ask); c.agentB = agentBonus(G.player); Toast($"{s.name} has joined as a road agent."); Refresh(); } },
                new Col<Staff>("Available agent", -1, s => s.name, Bold: true), new Col<Staff>("Age", 50, s => s.age.ToString(), s => s.age, Right: true),
                new Col<Staff>("Quality", 70, s => s.q.ToString(), s => s.q, s => Scale(s.q), true, true), new Col<Staff>("Asking", 100, s => money(agentAsk(s, G.player)) + "/yr", s => agentAsk(s, G.player), Right: true));
            ComboBox Lvl(int cur) => Combo(Enumerable.Range(0, 5).ToList(), l => $"{STAFF_LVL[l]} ({money(lvlCost(c, l))}/wk)", cur);
            var tr = Lvl(c.trainer); tr.SelectionChanged += (_, _) => { c.trainer = tr.Sel<int>(); Toast($"Head trainer level: {STAFF_LVL[c.trainer]}."); };
            var cr = Lvl(c.creative); cr.SelectionChanged += (_, _) => { c.creative = cr.Sel<int>(); Toast($"Creative team level: {STAFF_LVL[c.creative]}."); };
            var levels = V(KV("Head trainer", tr), Muted("Better trainers develop young wrestlers faster and slow decline.", 12, true).M(0, 0, 0, 8),
                KV("Creative team", cr), Muted("A stronger creative team grows gimmicks faster and keeps feuds hot for longer.", 12, true).M(0, 0, 0, 8),
                KV("Agents needed", agentNeed(G.player).ToString()), KV("Match quality from agents", (c.agentB >= 0 ? "+" : "") + f1(c.agentB), Signed(c.agentB)));
            return Cols(new double[] { -1.3, -1 }, Rows(new double[] { -1, -1.3 }, Panel("Your road agents (click to release)", mineT, pad: false), Panel("Free-agent road agents (click to hire)", faT, pad: false)), Scroll(Panel("Staff levels", levels)));
        }
        if (tab == "biz") return BusinessTab(c);
        // morale
        var tbl = Table(ros.OrderBy(w => w.mor).ToList(), w => Go("profile", w.id),
            new Col<Wrestler>("Wrestler", -1.4, w => w.name, Bold: true),
            new Col<Wrestler>("Morale", 64, w => f0(w.mor), w => w.mor, w => Scale(w.mor), true, true),
            new Col<Wrestler>("Pay", 54, w => Mc(w, "pay"), w => McV(w, "pay"), w => Signed(McV(w, "pay")), true),
            new Col<Wrestler>("Push", 54, w => Mc(w, "push"), w => McV(w, "push"), w => Signed(McV(w, "push")), true),
            new Col<Wrestler>("Air time", 64, w => Mc(w, "use"), w => McV(w, "use"), w => Signed(McV(w, "use")), true),
            new Col<Wrestler>("Form", 54, w => Mc(w, "form"), w => McV(w, "form"), w => Signed(McV(w, "form")), true),
            new Col<Wrestler>("Title", 50, w => Mc(w, "title"), w => McV(w, "title"), w => Signed(McV(w, "title")), true),
            new Col<Wrestler>("Locker", 60, w => Mc(w, "locker"), w => McV(w, "locker"), w => Signed(McV(w, "locker")), true),
            new Col<Wrestler>("Story", 54, w => Mc(w, "story"), w => McV(w, "story"), w => Signed(McV(w, "story")), true),
            new Col<Wrestler>("Company", 70, w => Mc(w, "co"), w => McV(w, "co"), w => Signed(McV(w, "co")), true),
            new Col<Wrestler>("Merch", 54, w => Mc(w, "merch"), w => McV(w, "merch"), w => Signed(McV(w, "merch")), true),
            new Col<Wrestler>("Contract", 80, w => w.wk + " wks", w => w.wk, w => w.wk <= 8 ? B("Warn") : B("Text"), true));
        return Rows(new double[] { 0, -1 }, Muted("Morale drifts each week towards 58 plus the factors below. Unhappy wrestlers perform worse, and after six miserable weeks they ask for their release.", 12.5, true).M(0, 0, 0, 10), Panel("Morale by cause", tbl, pad: false));
    }
    static double McV(Wrestler w, string k) => w.moc != null && w.moc.TryGetValue(k, out var v) ? v : 0;
    static string Mc(Wrestler w, string k) { double v = McV(w, k); return v == 0 ? "·" : (v > 0 ? "+" : "") + f0(v); }

    FrameworkElement BusinessTab(Company c)
    {
        // merchandise
        var merch = V(KV("Merchandise operation", $"Level {c.merch} of 10"), KV("Merch income this week", money(c.merchWk)),
            c.merch < 10 ? Btn($"Upgrade (costs {money(merchUpCost(c))})", () =>
            {
                double cost = merchUpCost(c); if (c.money < cost) { Toast("You can't afford that.", true); return; }
                c.money -= cost; c.merch++; Toast("Merchandise operation upgraded."); Refresh();
            }).M(0, 8, 0, 0) : null,
            Muted("Top sellers:", 12).M(0, 10, 0, 4),
            V(roster(G.player).Where(w => w.co == G.player && w.ms > 0).OrderByDescending(w => w.ms).Take(6).Select(w => (UIElement)KV(w.name, money(w.ms) + "/wk")).ToArray()));
        // sponsors
        var sp = V(KV("Sponsor slots", $"{G.spons.Count} of {sponsorSlots(c)} used"));
        foreach (var s in G.spons) sp.Children.Add(V(T(s.name, 13.5, bold: true), Muted($"{money(s.wk)}/wk until {fmtDate(s.until, false)} · {SP_COND[s.kind].label}{(s.kind == "quality" ? $" ({s.minR}+)" : "")}{(s.star != null ? " — " + wn(s.star) : "")}{(s.strikes > 0 ? " · 1 warning" : "")}", 12, true)).M(0, 6, 0, 0));
        sp.Children.Add(Muted("Sponsors approach you through the inbox. Bigger companies attract more and bigger deals.", 12, true).M(0, 8, 0, 0));
        // dojo
        UIElement dojo;
        if (c.dojo != null)
            dojo = V(KV("Training school", c.dojo.name), KV("Coaching quality", c.dojo.q.ToString()), KV("Facilities", c.dojo.fac.ToString()), KV("Upkeep", money(dojoUpkeep(c)) + "/wk"),
                KV("Next class", $"{MONS[dojoMonth(c) - 1]} {(c.dojo.last >= yearOf(G.day) ? yearOf(G.day) + 1 : yearOf(G.day))}"),
                V(c.dojo.hist.Take(4).Select(h => (UIElement)Muted($"{h.y}: {string.Join(", ", h.names)}", 12, true)).ToArray()).M(0, 6, 0, 0));
        else dojo = V(Muted("You don't run a training school. A school produces a class of young wrestlers every year, signed straight to your roster.", 12.5, true),
            Btn($"Open a school ({money(dojoCost(c))})", () =>
            {
                double cost = dojoCost(c); if (c.money < cost) { Toast("You can't afford that.", true); return; }
                c.money -= cost; c.dojo = new Dojo { name = c.shortName + " Dojo", q = 40 + 10 * c.trainer, fac = 30, g = "X", last = yearOf(G.day) - (dateOf(G.day).Month > dojoMonth(c) ? 0 : 1) };
                Toast("Your school is open. The first class graduates next season."); Refresh();
            }).M(0, 8, 0, 0));
        return Scroll(Cols(new double[] { -1, -1, -1 }, V(Panel("Merchandise", merch)), V(Panel("Sponsors", sp)), V(Panel("Training school", dojo), Panel("Brand split", BrandSplitPanel(c)))));
    }

    UIElement BrandSplitPanel(Company c)
    {
        if (isSplit(c))
        {
            var p = V(Muted("Your roster is split between brands. Each show only uses its own brand's wrestlers.", 12.5, true));
            foreach (var kv in c.brands) p.Children.Add(KV(kv.Value.n, $"{roster(c.id).Count(w => w.co == c.id && w.br.ToString() == kv.Key)} wrestlers · {string.Join(", ", c.shows.Where(s => s.brand.ToString() == kv.Key).Select(s => s.name))}"));
            p.Children.Add(H(Btn("Re-draft rosters", () => { draftBrands(c); Toast("Rosters re-drafted."); Refresh(); }), Btn("End the split", () => { if (MessageBox.Show(this, "End the brand split?", "Brands", MessageBoxButton.OKCancel) == MessageBoxResult.OK) { endSplit(c); Refresh(); } })).M(0, 8, 0, 0));
            return p;
        }
        var n1 = new TextBox { Text = "Red", Width = 160 }; var n2 = new TextBox { Text = "Blue", Width = 160 };
        var form = V(Muted("Split your roster into two brands. Each needs at least one show. Rosters are drafted evenly by popularity; you can move people from their profile later.", 12.5, true), KV("Brand 1", n1), KV("Brand 2", n2));
        var assigns = new List<ComboBox>();
        foreach (var s in c.shows) { var cb = Combo(new[] { 0, 1, 2 }, b => b == 0 ? "Both / none" : "Brand " + b, 0); assigns.Add(cb); form.Children.Add(KV(s.name, cb)); }
        if (c.shows.Count >= 2) { assigns[0].SelectedIndex = 1; assigns[1].SelectedIndex = 2; }
        var msg = Muted("", 12.5, true);
        form.Children.Add(Btn("Create brand split", () =>
        {
            var a = assigns.Select(x => x.Sel<int>()).ToList();
            if (!a.Contains(1) || !a.Contains(2)) { msg.Text = "Each brand needs at least one show (add shows from the Schedule if you only have one)."; return; }
            createSplit(c, new() { n1.Text, n2.Text }, a); Toast("The brand split is in place."); Refresh();
        }, "Primary").M(0, 8, 0, 0));
        form.Children.Add(msg);
        return form;
    }

    // ---------- history ----------
    FrameworkElement HistoryScreen(string tab)
    {
        tab ??= "awards";
        Header("History", "Awards, the Hall of Fame, retirements and the dirt sheet",
            ("Awards", tab == "awards", () => Go("history", "awards", false)), ("Hall of Fame", tab == "hof", () => Go("history", "hof", false)),
            ("Retired", tab == "ret", () => Go("history", "ret", false)), ("Matches of the year", tab == "moty", () => Go("history", "moty", false)),
            ("Dirt sheet", tab == "dirt", () => Go("history", "dirt", false)));
        if (tab == "hof")
            return Panel("Hall of Fame", Table(G.hof.OrderByDescending(h => h.y).ToList(), h => { if (h.id != null) Go("profile", h.id); },
                new Col<Hof>("Inductee", -1, h => h.n + (h.dead ? " †" : ""), Bold: true), new Col<Hof>("Class", 80, h => h.y > 0 ? h.y.ToString() : "Before " + yearOf(0), h => h.y),
                new Col<Hof>("Legacy score", 110, h => h.score > 0 ? h.score.ToString() : "—", h => h.score, Right: true)), pad: false);
        if (tab == "ret")
            return Panel("Retired wrestlers", Table(G.ret.Values.OrderByDescending(w => w.ret?.day ?? -1).ThenByDescending(w => w.ret?.peak ?? 0).ToList(), w => Go("profile", w.id),
                new Col<Wrestler>("Name", -1, w => w.name + (w.dead.HasValue ? " †" : ""), Bold: true), new Col<Wrestler>("Age", 50, w => w.age.ToString(), w => w.age, Right: true),
                new Col<Wrestler>("Retired", 110, w => w.ret != null && w.ret.day >= 0 ? fmtDate(w.ret.day, false) : "Before " + yearOf(0), w => w.ret?.day ?? -1),
                new Col<Wrestler>("Last company", 110, w => w.ret?.co != null && G.cos.TryGetValue(w.ret.co, out var c) ? c.shortName : "—"),
                new Col<Wrestler>("Peak pop", 80, w => f0(w.ret?.peak ?? w.pop), w => w.ret?.peak ?? w.pop, w => Scale(w.ret?.peak ?? w.pop), true),
                new Col<Wrestler>("Hall of Fame", 100, w => isHof(w.name) ? "Yes" : "", Color: _ => B("Warn"))), pad: false);
        if (tab == "moty")
            return Panel("Best matches", Table(G.moty.ToList(), null,
                new Col<Moty>("Year", 60, m => m.y.ToString(), m => m.y), new Col<Moty>("Stars", 90, m => starStr(starsOf(m.r)), m => m.r, _ => B("Warn")), new Col<Moty>("Rating", 60, m => f0(m.r), m => m.r, m => Scale(m.r), true, true),
                new Col<Moty>("Match", -2, m => string.Join(" vs ", m.ids.Select(names)), Bold: true), new Col<Moty>("Event", -1, m => m.ev),
                new Col<Moty>("Company", 90, m => G.cos.TryGetValue(m.co, out var c) ? c.shortName : "")), pad: false);
        if (tab == "dirt")
            return Panel("The dirt sheet", Table(G.dirt, d => { if (d.co != null && G.cos.ContainsKey(d.co)) Go("co", d.co); },
                new Col<Dirt>("Date", 110, d => fmtDate(d.day), d => d.day, _ => B("Muted")), new Col<Dirt>("Type", 90, d => d.kind),
                new Col<Dirt>("Report", -1, d => d.text)), pad: false);
        // awards
        var years = G.awards.Keys.OrderByDescending(x => x).ToList();
        var body = V();
        if (years.Count == 0) body.Children.Add(Muted("The first end-of-year awards are handed out in late December after you've played most of a year.", 13, true));
        foreach (var y in years)
        {
            var A = G.awards[y]; var grid = V(T(y, 18, bold: true).M(0, 6, 0, 6));
            foreach (var (k, label) in AWARD_CATS) grid.Children.Add(KV(label, A.TryGetValue(k, out var a) ? a.n + (a.co != null && G.cos.TryGetValue(a.co, out var ac) ? $"  ({ac.shortName})" : "") : "—"));
            body.Children.Add(Panel($"{y} awards", grid));
        }
        var hist = V(Sim.HistEoy.OrderByDescending(e => e.y).Select(e => (UIElement)KV(e.y.ToString(), e.wotym + (string.IsNullOrEmpty(e.wotyf) ? "" : " / " + e.wotyf))).ToArray());
        return Scroll(Cols(new double[] { -1.4, -1 }, body, Panel("Wrestlers of the year, before the game began", hist)));
    }
}
