// World editor: wrestlers, promotions (and their shows), titles, tag teams and stables, and saving as a database.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static SquaredCircle.App.Ui;
using static SquaredCircle.Sim;
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle.App;

/// <summary>Builds an edit form: each field registers how to write its value back; Commit() applies them all.</summary>
public class EditForm
{
    public readonly StackPanel Panel = new();
    readonly List<Func<string>> commits = new();
    static double Num(string s, double def) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.TryParse(s, out v) ? v : def;
    Grid Row(string label, UIElement el) { var g = KV(label, el); Panel.Children.Add(g); return g; }
    public TextBox Text(string label, string value, Action<string> set, double width = 220)
    {
        var tb = new TextBox { Text = value ?? "", Width = width }; Row(label, tb);
        commits.Add(() => { set(tb.Text.Trim()); return null; }); return tb;
    }
    public TextBox Number(string label, double value, double min, double max, Action<double> set, double width = 80)
    {
        var tb = new TextBox { Text = value.ToString("0.##", CultureInfo.InvariantCulture), Width = width, TextAlignment = TextAlignment.Right }; Row(label, tb);
        commits.Add(() => { double v = Num(tb.Text, double.NaN); if (double.IsNaN(v)) return $"{label}: enter a number"; set(Math.Clamp(v, min, max)); return null; }); return tb;
    }
    public ComboBox Pick<T>(string label, IEnumerable<T> items, Func<T, string> text, T selected, Action<T> set)
    {
        var cb = Combo(items, text, selected); cb.MinWidth = 200; Row(label, cb);
        commits.Add(() => { set(cb.Sel<T>()); return null; }); return cb;
    }
    public CheckBox Check(string label, bool value, Action<bool> set)
    {
        var c = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) }; Panel.Children.Add(c);
        commits.Add(() => { set(c.IsChecked == true); return null; }); return c;
    }
    /// <summary>A compact grid of numeric fields (e.g. attributes or regional popularity).</summary>
    public void Grid(string title, IEnumerable<(string key, string label)> fields, Func<string, double> get, double min, double max, Action<string, double> set, int cols = 3)
    {
        Panel.Children.Add(Muted(title.ToUpperInvariant(), 11.5).M(0, 10, 0, 4));
        var wrap = new UniformGrid { Columns = cols };
        foreach (var (k, l) in fields)
        {
            var tb = new TextBox { Text = get(k).ToString("0.#", CultureInfo.InvariantCulture), Width = 52, TextAlignment = TextAlignment.Right };
            wrap.Children.Add(Cols(new double[] { -1, 0 }, Muted(l, 12.5), tb).M(0, 2, 14, 2));
            var key = k; commits.Add(() => { double v = Num(tb.Text, double.NaN); if (double.IsNaN(v)) return $"{l}: enter a number"; set(key, Math.Clamp(v, min, max)); return null; });
        }
        Panel.Children.Add(wrap);
    }
    public void Add(UIElement e) => Panel.Children.Add(e);
    public void OnCommit(Action a) => commits.Add(() => { a(); return null; });
    public string Commit() { foreach (var c in commits) { var err = c(); if (err != null) return err; } return null; }
}

public partial class MainWindow
{
    string edTab = "w", edSel, edFilter = "";
    static readonly Dictionary<string, string> RSHORT = new() { ["NA"] = "N. America", ["UK"] = "UK & Ireland", ["EU"] = "Europe", ["JP"] = "Japan", ["MX"] = "Mexico", ["OZ"] = "Aus & NZ" };

    FrameworkElement EditorScreen(string tab)
    {
        if (tab != null) { if (tab.Contains(':')) { edTab = tab.Split(':')[0]; edSel = tab[(tab.IndexOf(':') + 1)..]; } else { edTab = tab; } }
        void T2(string t) { edTab = t; edSel = null; Go("editor", null, false); }
        Header("World Editor", G.editorSession ? $"Editing the database “{World.Source}” — changes are saved with Save as database" : "Changes apply to this game straight away",
            ("Wrestlers", edTab == "w", () => T2("w")), ("Promotions", edTab == "c", () => T2("c")), ("Championships", edTab == "t", () => T2("t")),
            ("Tag teams & stables", edTab == "s", () => T2("s")), ("Save as database", edTab == "db", () => T2("db")));
        return edTab switch { "c" => EdCompanies(), "t" => EdTitles(), "s" => EdGroups(), "db" => EdDatabase(), _ => EdWrestlers() };
    }
    void EdGo(string sel) { edSel = sel; Go("editor", null, false); }
    UIElement SaveBar(EditForm f, Action after, params UIElement[] extra)
    {
        var msg = Muted("", 12.5, true);
        var bar = H(Btn("Save changes", () =>
        {
            var err = f.Commit(); if (err != null) { msg.Text = err; msg.Foreground = B("Bad"); return; }
            G.edited = true; touch(); after?.Invoke(); Toast("Changes saved."); Refresh();
        }, "Primary"));
        foreach (var e in extra) if (e != null) bar.Children.Add(e is FrameworkElement fe ? fe.M(6, 0, 0, 0) : e);
        return V(bar.M(0, 12, 0, 4), msg);
    }
    static List<string> CoIds(bool fa = true) => (fa ? new List<string> { "FA" } : new()).Concat(G.cos.Values.OrderBy(c => c.name).Select(c => c.id)).ToList();
    static string CoName(string id) => id == "FA" ? "— Free agent —" : G.cos.TryGetValue(id, out var c) ? c.name : id;

    // ---------- wrestlers ----------
    FrameworkElement EdWrestlers()
    {
        var search = new TextBox { Width = 220, Text = edFilter };
        var host = new Border();
        void Fill()
        {
            edFilter = search.Text.Trim();
            var rows = G.w.Values.Where(w => edFilter == "" || w.name.Contains(edFilter, StringComparison.OrdinalIgnoreCase) || (G.cos.TryGetValue(w.co, out var c) && c.shortName.Equals(edFilter, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(w => w.pop).Take(800).ToList();
            host.Child = Table(rows, w => EdGo(w.id),
                new Col<Wrestler>("", 32, _ => "", Img: w => Pics.Face(w, 44)), new Col<Wrestler>("Name", -1, w => w.name, Bold: true),
                new Col<Wrestler>("Company", 80, w => w.co == "FA" ? "FA" : G.cos.TryGetValue(w.co, out var c) ? c.shortName : w.co),
                new Col<Wrestler>("Pop", 50, w => f0(w.pop), w => w.pop, Right: true));
        }
        search.TextChanged += (_, _) => Fill(); Fill();
        var left = Rows(new double[] { 0, -1, 0 }, H(Muted("Search", 13).M(0, 4, 8, 0), search).M(0, 0, 0, 8), Panel("Wrestlers (name or company short name)", host, pad: false),
            H(Btn("New wrestler", () => { var w = WorldEdit.NewWrestler("New Wrestler", "M", "FA"); EdGo(w.id); }), Btn("New for " + G.cos[G.player].shortName, () => { var w = WorldEdit.NewWrestler("New Wrestler", "M", G.player); EdGo(w.id); })).M(0, 6, 0, 0));
        var w0 = edSel != null ? W(edSel) : null;
        UIElement right = Muted("Pick a wrestler to edit, or create a new one.", 13, true).M(12);
        if (w0 != null)
        {
            var w = w0; var f = new EditForm();
            f.Add(H(Face(w, 64).M(0, 0, 12, 0), V(Head(w.name, 20), Muted(CoName(w.co), 12.5))).M(0, 0, 0, 10));
            f.Text("Name", w.name, v => { if (v != "") w.name = v; });
            f.Pick("Gender", new[] { "M", "F" }, g => g == "M" ? "Male" : "Female", w.g, v => w.g = v);
            f.Number("Age", w.age, 14, 80, v => w.age = (int)v);
            f.Text("Nationality (code)", w.nat, v => { if (v != "") { w.nat = v.ToUpperInvariant(); } }, 80);
            f.Pick("Home region", RK, r => REGIONS[r], w.home, v => w.home = v);
            f.Pick("Style", STYLE.Keys.ToList(), k => STYLE[k].name, w.style, v => w.style = v);
            f.Pick("Role", new[] { "F", "H", "T" }, a => ALIGN[a], w.align, v => w.align = v);
            f.Text("Gimmick", w.gim?.name ?? "", v => { if (v != "" && v != w.gim?.name) setGimmick(w, v); });
            f.Number("Gimmick rating", w.gim?.r ?? 45, 1, 100, v => { if (w.gim != null) w.gim.r = v; });
            f.Check("Non-wrestler (manager / valet)", w.nw, v => w.nw = v);
            f.Check("Part-time (occasional)", w.occ, v => w.occ = v);
            f.Text("Picture file", w.pic, v => w.pic = v);
            f.Grid("Attributes (1–20)", INRING.Concat(ENT).Concat(PHYS), k => w.a[k], 1, 20, (k, v) => w.a[k] = (int)Math.Round(v));
            f.Grid("Popularity by region (0–100)", RK.Select(r => (r, RSHORT[r])), r => w.rp[r], 1, 100, (r, v) => w.rp[r] = v);
            f.Number("Potential (overall, 1–20)", w.pot, 1, 20, v => w.pot = (int)v);
            f.Number("Retirement age", retAgeOf(w), 25, 80, v => w.ra = (int)v);
            f.Add(Muted("CONTRACT", 11.5).M(0, 10, 0, 4));
            string co = w.co; double sal = w.sal; int wk = w.wk; bool ppa = w.ppa;
            f.Pick("Company", CoIds(), CoName, w.co, v => co = v);
            f.Number("Pay ($K, per show or per year)", w.sal, 0, 100000, v => sal = v);
            f.Number("Weeks left", Math.Max(w.wk, 0), 0, 520, v => wk = (int)v);
            f.Check("Per-appearance deal", w.ppa, v => ppa = v);
            f.Pick("Push", PUSHK, k => PUSH[k].label, w.push ?? "MC", v => w.push = v);
            f.Number("Injury (days out)", w.inj, 0, 400, v => w.inj = (int)v);
            f.Number("Morale", w.mor, 0, 100, v => w.mor = v);
            var mgrs = new List<Wrestler> { null }.Concat(G.w.Values.Where(x => x.nw || x.style == "E").OrderBy(x => x.name)).ToList();
            f.Pick("Manager", mgrs, m => m == null ? "— none —" : m.name, W(w.mgr), v => w.mgr = v?.id);
            f.Add(SaveBar(f, () =>
            {
                syncW(w); if (co != w.co || sal != w.sal || wk != w.wk || ppa != w.ppa) WorldEdit.SetCompany(w, co, sal, wk, ppa);
            }, Btn("Retire / remove", () => { if (MessageBox.Show(this, $"Retire {w.name}? Their titles are vacated.", "World editor", MessageBoxButton.OKCancel) == MessageBoxResult.OK) { WorldEdit.Delete(w); edSel = null; Refresh(); } }),
               Btn("Profile", () => Go("profile", w.id))));
            right = Scroll(f.Panel.M(4, 0, 12, 12));
        }
        return Cols(new double[] { -1, -1.4 }, left, Panel(w0 != null ? "Edit wrestler" : "Wrestler", right));
    }

    // ---------- promotions ----------
    FrameworkElement EdCompanies()
    {
        var list = Table(G.cos.Values.OrderByDescending(power).ToList(), c => EdGo(c.id),
            new Col<Company>("", 40, _ => "", Img: c => Pics.Logo(c, 64)), new Col<Company>("Promotion", -1, c => c.name, Bold: true),
            new Col<Company>("Size", 90, c => sizeOf(c), c => sizeIdx(c)), new Col<Company>("Roster", 60, c => roster(c.id).Count.ToString(), c => roster(c.id).Count, Right: true));
        var region = Combo(RK, r => REGIONS[r], "NA");
        var left = Rows(new double[] { -1, 0 }, Panel("Promotions", list, pad: false),
            H(Btn("New promotion in", () => { var c = WorldEdit.NewCompany("New Promotion", "NEW", region.Sel<string>()); EdGo(c.id); }), region.M(6, 0, 0, 0)).M(0, 6, 0, 0));
        var c0 = edSel != null && G.cos.TryGetValue(edSel, out var cx) ? cx : null;
        UIElement right = Muted("Pick a promotion to edit, or create a new one.", 13, true).M(12);
        if (c0 != null)
        {
            var c = c0; var f = new EditForm();
            f.Add(H(CoCrest(c, 48).M(0, 0, 12, 0), V(Head(c.name, 20), Muted($"{sizeOf(c)} · {roster(c.id).Count} wrestlers", 12.5))).M(0, 0, 0, 10));
            f.Text("Name", c.name, v => { if (v != "") c.name = v; });
            f.Text("Short name", c.shortName, v => { if (v != "") c.shortName = v; }, 120);
            f.Text("Colour (#rrggbb)", c.color, v => { if (System.Text.RegularExpressions.Regex.IsMatch(v, "^#[0-9a-fA-F]{6}$")) c.color = v; }, 100);
            f.Text("Logo file", c.logo, v => c.logo = v);
            f.Pick("Home region", RK, r => REGIONS[r], c.home, v => c.home = v);
            f.Text("Based in", c.@base, v => c.@base = v);
            f.Number("Bank balance ($K)", c.money, -1e7, 1e8, v => c.money = v, 110);
            f.Check("Per-appearance contracts (indie style)", c.ppa, v => c.ppa = v);
            f.Number("Roster target", c.target, 4, 200, v => c.target = (int)v);
            f.Pick("Broadcast level (streaming/live)", Enumerable.Range(0, 3).ToList(), l => LVLS[l], Math.Min(2, c.dist), v => c.dist = v);
            f.Grid("Popularity by region (0–100)", RK.Select(r => (r, RSHORT[r])), r => c.rp[r], 0.5, 100, (r, v) => c.rp[r] = v);
            // shows
            f.Add(Muted("REGULAR SHOWS", 11.5).M(0, 12, 0, 4));
            foreach (var s0 in c.shows.ToList())
            {
                var s = s0;
                var nm = new TextBox { Text = s.name, Width = 170 };
                var day = Combo(Enumerable.Range(0, 7).ToList(), d => DOWS[d], s.dow);
                var ev = Combo(new[] { 1, 2, 4 }, e => e == 1 ? "Weekly" : $"Every {e} wks", s.every);
                var lvl = Combo(Enumerable.Range(0, 6).ToList(), l => LVLS[l], s.lvl);
                var cap = new TextBox { Text = s.cap.ToString(), Width = 64, TextAlignment = TextAlignment.Right };
                var len = new TextBox { Text = s.len.ToString(), Width = 44, TextAlignment = TextAlignment.Right };
                day.MinWidth = 70; ev.MinWidth = 100; lvl.MinWidth = 150;
                f.Add(new WrapPanel { Children = { nm.M(0, 2, 4, 2), day.M(0, 2, 4, 2), ev.M(0, 2, 4, 2), lvl.M(0, 2, 4, 2), Muted("seats", 12).M(2, 6, 4, 0), cap.M(0, 2, 4, 2), Muted("min", 12).M(2, 6, 4, 0), len.M(0, 2, 4, 2),
                    Btn("✕", () => { c.shows.Remove(s); Refresh(); }).M(0, 2, 0, 2) } });
                f.OnCommit(() =>
                {
                    if (nm.Text.Trim() != "") s.name = nm.Text.Trim(); s.dow = day.Sel<int>(); if (ev.Sel<int>() != s.every) { s.every = ev.Sel<int>(); s.off = (G.day / 7 + 1) % s.every; }
                    s.lvl = lvl.Sel<int>(); if (int.TryParse(cap.Text, out var cp)) s.cap = Math.Clamp(cp, 50, 100000); if (int.TryParse(len.Text, out var ln)) s.len = Math.Clamp(ln, 30, 300);
                });
            }
            f.Add(Btn("Add a show", () => { c.shows.Add(new Show { name = c.shortName + " Show", dow = 6, every = 1, off = 0, lvl = Math.Min(c.dist, 2), cap = 500, len = 120, own = true }); Refresh(); }).M(0, 4, 0, 0));
            // major events
            f.Add(Muted("MAJOR EVENTS", 11.5).M(0, 12, 0, 4));
            if (c.ppv != null)
            {
                var p = c.ppv;
                f.Number("Every (weeks)", p.every, 2, 26, v => { int e = (int)v; if (e != p.every) { p.every = e; p.off = (G.day / 7 + 2) % e; } });
                f.Pick("Day", Enumerable.Range(0, 7).ToList(), d => DOWS[d], p.dow, v => p.dow = v);
                f.Number("Seats", p.cap, 100, 100000, v => p.cap = (int)v);
                f.Pick("Broadcast level", Enumerable.Range(0, 6).ToList(), l => LVLS[l], p.lvl, v => p.lvl = v);
                f.Text("Event names (comma separated)", string.Join(", ", p.names), v => { var n = v.Split(',').Select(x => x.Trim()).Where(x => x != "").ToList(); if (n.Count > 0 && !n.SequenceEqual(p.names)) { p.names = n; p.byMonth = null; } }, 300);
                f.Add(Btn("Stop running major events", () => { c.ppv = null; Refresh(); }).M(0, 4, 0, 0));
            }
            else f.Add(Btn("Start running major events", () => { c.ppv = new Ppv { dow = 0, every = 8, off = (G.day / 7 + 2) % 8, lvl = c.dist, cap = 1000, len = 180, names = new() { c.shortName + " Supershow" } }; Refresh(); }));
            f.Add(SaveBar(f, () => syncCo(c),
                c.id != G.player ? Btn("Close promotion", () => { if (MessageBox.Show(this, $"Close {c.name}? Everyone becomes a free agent and its titles are retired.", "World editor", MessageBoxButton.OKCancel) == MessageBoxResult.OK) { WorldEdit.CloseCompany(c); edSel = null; Refresh(); } }) : null,
                Btn("Company page", () => Go("co", c.id))));
            right = Scroll(f.Panel.M(4, 0, 12, 12));
        }
        return Cols(new double[] { -1, -1.5 }, left, Panel(c0 != null ? "Edit promotion" : "Promotion", right));
    }

    // ---------- titles ----------
    FrameworkElement EdTitles()
    {
        var list = Table(G.titles.Values.Where(t => G.cos.ContainsKey(t.co)).OrderByDescending(t => power(G.cos[t.co])).ThenBy(t => t.tier).ToList(), t => EdGo(t.id),
            new Col<Title>("", 52, _ => "", Img: t => Pics.Belt(t, 80)), new Col<Title>("Co", 70, t => G.cos[t.co].shortName), new Col<Title>("Title", -1, t => t.name, Bold: true),
            new Col<Title>("Champion", -1, t => t.holder.Count > 0 ? names(t.holder) : "Vacant"));
        var co = Combo(CoIds(false), CoName, G.player);
        var left = Rows(new double[] { -1, 0 }, Panel("Championships", list, pad: false),
            H(Btn("New title for", () => { var t = WorldEdit.NewTitle(co.Sel<string>(), "New Championship", "M", false, 2); EdGo(t.id); }), co.M(6, 0, 0, 0)).M(0, 6, 0, 0));
        var t0 = edSel != null && G.titles.TryGetValue(edSel, out var tx) ? tx : null;
        UIElement right = Muted("Pick a title to edit, or create a new one.", 13, true).M(12);
        if (t0 != null)
        {
            var t = t0; var f = new EditForm();
            f.Add(V(Pic(Pics.Belt(t, 360), 90, 300), Head(t.name, 20)).M(0, 0, 0, 10));
            f.Text("Name", t.name, v => { if (v != "") t.name = v; }, 300);
            f.Pick("Promotion", CoIds(false), CoName, t.co, v => { if (v != t.co) { t.co = v; t.holder = t.holder.Where(h => W(h) != null && inRoster(W(h), v)).ToList(); } });
            f.Pick("Division", new[] { "M", "F" }, d => d == "M" ? "Men" : "Women", t.div, v => t.div = v);
            f.Pick("Type", new[] { 1, 2, 3 }, k => k == 1 ? "Singles" : k == 2 ? "Tag team" : "Trios", t.tag ? t.size : 1, v => { t.tag = v > 1; t.size = v; });
            f.Pick("Tier", new[] { 1, 2 }, k => k == 1 ? "World (top) title" : "Secondary title", t.tier, v => t.tier = v);
            f.Number("Prestige", t.prestige, 1, 100, v => t.prestige = v);
            f.Text("Picture file", t.pic, v => t.pic = v);
            f.Add(Muted("CHAMPION", 11.5).M(0, 10, 0, 4));
            var pool = new List<Wrestler> { null }.Concat(G.w.Values.Where(w => G.cos.ContainsKey(t.co) && inRoster(w, t.co)).OrderByDescending(w => w.pop)).ToList();
            var picks = new List<ComboBox>();
            for (int i = 0; i < Math.Max(1, t.tag ? t.size : 1); i++)
            {
                var cb = Combo(pool, w => w == null ? "— vacant —" : w.name, i < t.holder.Count ? W(t.holder[i]) : null); cb.MinWidth = 220;
                picks.Add(cb); f.Add(KV(t.tag ? $"Holder {i + 1}" : "Champion", cb));
            }
            f.Add(SaveBar(f, () => WorldEdit.SetHolders(t, picks.Select(p => p.Sel<Wrestler>()?.id).ToList()),
                Btn("Retire title", () => { if (MessageBox.Show(this, $"Retire the {t.name}?", "World editor", MessageBoxButton.OKCancel) == MessageBoxResult.OK) { G.titles.Remove(t.id); edSel = null; Refresh(); } })));
            right = Scroll(f.Panel.M(4, 0, 12, 12));
        }
        return Cols(new double[] { -1.2, -1 }, left, Panel(t0 != null ? "Edit championship" : "Championship", right));
    }

    // ---------- tag teams & stables ----------
    FrameworkElement EdGroups()
    {
        var groups = G.teams.Values.Select(t => (id: "t" + t.id, kind: "Tag team", co: t.co, name: t.name, m: t.m))
            .Concat(G.stables.Values.Select(s => (id: "s" + s.id, kind: "Stable", co: s.co, name: s.name, m: s.m))).Where(g => G.cos.ContainsKey(g.co)).OrderBy(g => g.co).ThenBy(g => g.name).ToList();
        var list = Table(groups, g => EdGo(g.id),
            new Col<(string id, string kind, string co, string name, List<string> m)>("Co", 70, g => G.cos[g.co].shortName),
            new Col<(string id, string kind, string co, string name, List<string> m)>("Name", -1, g => g.name, Bold: true),
            new Col<(string id, string kind, string co, string name, List<string> m)>("Type", 80, g => g.kind),
            new Col<(string id, string kind, string co, string name, List<string> m)>("Members", -1.4, g => names(g.m)));
        var co = Combo(CoIds(false), CoName, G.player);
        var left = Rows(new double[] { -1, 0 }, Panel("Tag teams and stables", list, pad: false),
            H(Btn("New tag team", () => { var id = nid("t"); G.teams[id] = new Team { id = id, co = co.Sel<string>(), name = "New Team" }; EdGo("t" + id); }),
              Btn("New stable", () => { var id = nid("s"); G.stables[id] = new Stable { id = id, co = co.Sel<string>(), name = "New Stable" }; EdGo("s" + id); }), Muted("in", 12.5).M(6, 5, 6, 0), co).M(0, 6, 0, 0));
        UIElement right = Muted("Pick a team or stable to edit, or create one.", 13, true).M(12);
        if (edSel != null && edSel.Length > 1)
        {
            bool isTeam = edSel[0] == 't'; string gid = edSel[1..];
            Team tm = isTeam && G.teams.TryGetValue(gid, out var tt) ? tt : null; Stable st = !isTeam && G.stables.TryGetValue(gid, out var ss) ? ss : null;
            if (tm != null || st != null)
            {
                string gco = tm?.co ?? st.co; var members = tm?.m ?? st.m;
                var f = new EditForm();
                f.Text("Name", tm?.name ?? st.name, v => { if (v == "") return; if (tm != null) tm.name = v; else st.name = v; }, 260);
                var pool = new List<Wrestler> { null }.Concat(G.w.Values.Where(w => inRoster(w, gco)).OrderBy(w => w.name)).ToList();
                var picks = new List<ComboBox>();
                for (int i = 0; i < (isTeam ? 2 : 6); i++)
                {
                    var cb = Combo(pool, w => w == null ? "— nobody —" : w.name, i < members.Count ? W(members[i]) : null); cb.MinWidth = 220;
                    picks.Add(cb); f.Add(KV($"Member {i + 1}", cb));
                }
                f.Add(SaveBar(f, () =>
                {
                    var m = picks.Select(p => p.Sel<Wrestler>()?.id).Where(x => x != null).Distinct().ToList();
                    if (tm != null) tm.m = m.Take(2).ToList(); else st.m = m;
                }, Btn("Disband", () => { if (tm != null) G.teams.Remove(tm.id); else G.stables.Remove(st.id); edSel = null; Refresh(); })));
                right = Scroll(f.Panel.M(4, 0, 12, 12));
            }
        }
        return Cols(new double[] { -1.3, -1 }, left, Panel("Edit", right));
    }

    // ---------- save as database ----------
    FrameworkElement EdDatabase()
    {
        var name = new TextBox { Text = World.Source.Contains("(edited") ? World.Source : World.Source + " (edited)", Width = 360 };
        var msg = Muted("", 12.5, true);
        var body = V(
            T("Save the world as a new database", 16, bold: true),
            Muted("Saves every promotion, wrestler, title, team, stable, tournament, relationship and the history so far as a database you can pick on the start screen, just like an imported TEW database. Today becomes the new start date. Your current game is not affected.", 13, true).M(0, 6, 0, 12),
            KV("Database name", name),
            Btn("Save as database", () =>
            {
                try { var f = WorldEdit.SaveAsDatabase(name.Text.Trim() == "" ? "My world" : name.Text.Trim()); msg.Text = "Saved. It's now in the Database list on the start screen."; msg.Foreground = B("Good"); App.Log("database saved: " + f); }
                catch (Exception ex) { msg.Text = "Couldn't save: " + ex.Message; msg.Foreground = B("Bad"); }
            }, "Primary").M(0, 10, 0, 0), msg.M(0, 8, 0, 0),
            G.editorSession ? Muted("You started this session to edit the database. When you're done, save it, then go back to the main menu and pick it from the Database list to play.", 12.5, true).M(0, 16, 0, 0) : null);
        return Scroll(Panel("Database", body));
    }
}
