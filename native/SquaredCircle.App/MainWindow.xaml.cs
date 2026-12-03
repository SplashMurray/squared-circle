// The game shell: sidebar navigation, top bar with date and Continue, sub-tabs and the screen area.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static SquaredCircle.App.Ui;
using static SquaredCircle.Sim;
using static SquaredCircle.U;

namespace SquaredCircle.App;

public partial class MainWindow : Window
{
    readonly Grid root = new();
    readonly StackPanel nav = new(), foot = new();
    readonly Border top = new(), crest = new(), tabsBar = new(), screenHost = new();
    readonly Border sidebar = new();
    readonly TextBlock title = new(), subtitle = new(), dateText = new(), dayText = new(), moneyText = new();
    readonly Button contBtn;
    readonly Border toast = new();
    string cur = "start"; object curArg;
    readonly List<(string s, object a)> back = new();

    public static readonly (string key, string label, string icon)[] NAV =
    {
        ("home", "Home", ""), ("inbox", "Inbox", ""), ("roster", "Roster", ""), ("planner", "Show Planner", ""), ("live", "Tonight", ""),
        ("schedule", "Schedule", ""), ("venues", "Venues", ""), ("results", "Results", ""), ("titles", "Championships", ""), ("stories", "Storylines", ""), ("tourneys", "Tournaments", ""),
        ("talent", "Talent Search", ""), ("staff", "Locker Room", ""), ("history", "History", ""), ("world", "World", ""), ("news", "News", ""), ("finances", "Finances", ""), ("company", "Company & Board", ""), ("editor", "World Editor", "")
    };

    public MainWindow()
    {
        InitializeComponent();
        Background = B("Bg"); FontFamily = new FontFamily("Segoe UI");
        MinWidth = 1100; MinHeight = 700;
        contBtn = Btn("Continue", Continue, "ContinueBtn");
        BuildShell();
        Content = root;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Space && cur != "start" && Keyboard.FocusedElement is not TextBox) { Continue(); e.Handled = true; } if (e.Key == Key.Back && Keyboard.FocusedElement is not TextBox) { GoBack(); e.Handled = true; } };
        Go("start");
    }

    void BuildShell()
    {
        root.Background = B("Bg");
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(212) });
        root.ColumnDefinitions.Add(new ColumnDefinition());
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(64) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition());

        // sidebar
        sidebar.Background = B("Side");
        var sideStack = new DockPanel();
        var brand = V(T("THE SQUARED CIRCLE", 12, B("Muted"), bold: true).M(16, 16, 0, 2), Muted("Wrestling booking sim", 11).M(16, 0, 0, 12));
        DockPanel.SetDock(brand, Dock.Top); sideStack.Children.Add(brand);
        foot.Margin = new Thickness(0, 6, 0, 10);
        DockPanel.SetDock(foot, Dock.Bottom); sideStack.Children.Add(foot);
        sideStack.Children.Add(Scroll(nav));
        sidebar.Child = sideStack;
        Grid.SetRowSpan(sidebar, 3); root.Children.Add(sidebar);

        // top bar
        top.Background = B("Panel"); top.BorderBrush = B("Line"); top.BorderThickness = new Thickness(0, 0, 0, 1);
        title.FontSize = 20; title.FontWeight = FontWeights.SemiBold; subtitle.FontSize = 12; subtitle.Foreground = B("Muted");
        dateText.FontSize = 16; dateText.FontWeight = FontWeights.SemiBold; dateText.HorizontalAlignment = HorizontalAlignment.Right;
        dayText.FontSize = 12; dayText.Foreground = B("Muted"); dayText.HorizontalAlignment = HorizontalAlignment.Right;
        moneyText.FontSize = 12; moneyText.HorizontalAlignment = HorizontalAlignment.Right;
        var backBtn = Btn("‹", GoBack, tip: "Back (Backspace)"); backBtn.FontSize = 18; backBtn.Padding = new Thickness(10, 0, 10, 2); backBtn.Margin = new Thickness(12, 14, 10, 14);
        crest.Margin = new Thickness(0, 12, 12, 12);
        var titles = V(title, subtitle); titles.VerticalAlignment = VerticalAlignment.Center;
        var dateBox = V(dateText, H(moneyText.M(0, 0, 10, 0), dayText)); dateBox.VerticalAlignment = VerticalAlignment.Center; dateBox.Margin = new Thickness(0, 0, 16, 0);
        contBtn.Margin = new Thickness(0, 12, 14, 12); contBtn.ToolTip = "Continue to the next event or message (Space)";
        top.Child = Cols(new double[] { 0, 0, -1, 0, 0 }, backBtn, crest, titles, dateBox, contBtn);
        Grid.SetColumn(top, 1); root.Children.Add(top);

        tabsBar.Background = B("Bg"); tabsBar.BorderBrush = B("Line"); tabsBar.BorderThickness = new Thickness(0, 0, 0, 1); tabsBar.Padding = new Thickness(14, 0, 0, 0);
        Grid.SetColumn(tabsBar, 1); Grid.SetRow(tabsBar, 1); root.Children.Add(tabsBar);

        screenHost.Padding = new Thickness(16, 14, 6, 4);
        Grid.SetColumn(screenHost, 1); Grid.SetRow(screenHost, 2); root.Children.Add(screenHost);

        toast.Background = B("AccentDark"); toast.CornerRadius = new CornerRadius(4); toast.Padding = new Thickness(16, 10, 16, 10);
        toast.HorizontalAlignment = HorizontalAlignment.Right; toast.VerticalAlignment = VerticalAlignment.Bottom; toast.Margin = new Thickness(0, 0, 24, 24); toast.Visibility = Visibility.Collapsed;
        Grid.SetColumn(toast, 1); Grid.SetRow(toast, 2); root.Children.Add(toast);
    }

    Button NavBtn(string key, string label, string icon, int badge = 0)
    {
        bool on = key == cur || (key == "roster" && cur == "profile") || (key == "world" && cur == "co");
        var content = Cols(new double[] { 28, -1, 0 },
            new TextBlock { Text = icon, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 14, Foreground = on ? Brushes.White : B("Muted"), VerticalAlignment = VerticalAlignment.Center },
            T(label, 13.5, on ? Brushes.White : Hex("#C5CAD3"), bold: on),
            badge > 0 ? Badge(badge.ToString(), B("Accent")) : null);
        content.Width = 170;
        var b = new Button { Content = content, Style = (Style)FindResource("Nav"), Background = on ? Hex("#1E2128") : Brushes.Transparent, BorderBrush = on ? AccentBrush() : Brushes.Transparent };
        b.Click += (_, _) => { if (key == "start" && G != null && !G.over) { if (MessageBox.Show(this, "Return to the main menu? Unsaved progress will be lost.", "The Squared Circle", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return; } Go(key); };
        return b;
    }
    public Brush AccentBrush() => G != null && G.cos.TryGetValue(G.player, out var c) ? Hex(c.color) : B("Accent");

    // ---------- navigation ----------
    public void Go(string screen, object arg = null, bool record = true)
    {
        if (record && cur != "start" && (cur != screen || !Equals(curArg, arg))) { back.Add((cur, curArg)); if (back.Count > 40) back.RemoveAt(0); }
        cur = screen; curArg = arg; Render();
    }
    void GoBack() { if (back.Count == 0 || G == null) return; var (s, a) = back[^1]; back.RemoveAt(back.Count - 1); cur = s; curArg = a; Render(); }
    public void Refresh() => Render();

    void Render()
    {
        bool inGame = G != null && cur != "start";
        sidebar.Visibility = top.Visibility = tabsBar.Visibility = inGame ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetColumn(screenHost, inGame ? 1 : 0); Grid.SetColumnSpan(screenHost, inGame ? 1 : 2);
        Grid.SetRow(screenHost, inGame ? 2 : 0); Grid.SetRowSpan(screenHost, inGame ? 1 : 3);
        screenHost.Padding = inGame ? new Thickness(16, 14, 6, 4) : new Thickness(0);
        tabsBar.Child = null; subtitle.Text = "";
        if (inGame) UpdateChrome();
        FrameworkElement view;
        try { view = BuildScreen(cur, curArg); }
        catch (Exception ex) { view = V(Head("Something went wrong"), T(ex.ToString(), 12, wrap: true).M(0, 10, 0, 0)); App.Log(ex.ToString()); }
        screenHost.Child = view;
    }

    void UpdateChrome()
    {
        var c = G.cos[G.player];
        nav.Children.Clear();
        foreach (var (k, l, i) in NAV) nav.Children.Add(NavBtn(k, l, i, k == "inbox" ? G.inbox.Count(m => !m.read) : k == "planner" ? playerPending().Count : 0));
        foot.Children.Clear(); foot.Children.Add(NavBtn("save", "Save / Load", "")); foot.Children.Add(NavBtn("start", "Main menu", ""));
        crest.Child = CoCrest(c, 40);
        dateText.Text = fmtDate(G.day);
        dayText.Text = playerPending().Count > 0 ? "Event today" : NextEventText();
        moneyText.Text = money(c.money); moneyText.Foreground = c.money < 0 ? B("Bad") : B("Good");
        contBtn.IsEnabled = !G.over;
        contBtn.Content = playerPending().Count > 0 ? "Go to event" : "Continue";
    }
    string NextEventText()
    {
        var n = upcoming(G.player, G.day + 1, 30).FirstOrDefault();
        return n == null ? "No events booked" : $"Next: {n.name} in {n.day - G.day}d";
    }

    /// <summary>Sets the screen title and the row of sub-tabs.</summary>
    public void Header(string t, string sub = null, params (string label, bool on, Action go)[] tabs)
    {
        title.Text = t; subtitle.Text = sub ?? (G != null ? G.cos[G.player].name : "");
        if (tabs.Length == 0) { tabsBar.Child = null; return; }
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (label, on, go) in tabs)
        {
            var b = new Button { Content = T(label, 13, on ? Brushes.White : B("Muted"), bold: on), Style = (Style)FindResource("Tab"), BorderBrush = on ? AccentBrush() : Brushes.Transparent };
            b.Click += (_, _) => go(); p.Children.Add(b);
        }
        tabsBar.Child = p;
    }

    public void Toast(string msg, bool bad = false)
    {
        toast.Child = T(msg, 13.5, Brushes.White, wrap: true); toast.MaxWidth = 460;
        toast.Background = bad ? Hex("#8E2B26") : B("AccentDark");
        toast.Visibility = Visibility.Visible;
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        t.Tick += (_, _) => { toast.Visibility = Visibility.Collapsed; t.Stop(); }; t.Start();
    }

    // ---------- time ----------
    public void Continue()
    {
        if (G == null || G.over) return;
        if (live != null && !live.done) { Go("live"); Toast("Finish the show first (or sim the rest of it)."); return; }
        var pend = playerPending();
        if (pend.Count > 0) { Go("planner", pend[0].id); Toast("You have an event to run today."); return; }
        int unread = G.inbox.Count(m => !m.read);
        for (int i = 0; i < 7; i++)
        {
            advanceDay();
            if (G.over || playerPending().Count > 0 || G.inbox.Count(m => !m.read) > unread) break;
        }
        if (G.over) { Go("inbox"); return; }
        if (playerPending().Count > 0) { Go("planner", playerPending()[0].id); return; }
        var newest = G.inbox.FirstOrDefault(m => !m.read);
        if (G.inbox.Count(m => !m.read) > unread && newest != null) { Go("inbox", newest.id); return; }
        Render();
    }

    FrameworkElement BuildScreen(string s, object a) => s switch
    {
        "start" => StartScreen(),
        "home" => HomeScreen(),
        "inbox" => InboxScreen(a as string),
        "roster" => RosterScreen(a as string),
        "profile" => ProfileScreen(a as string),
        "planner" => PlannerScreen(a as string),
        "schedule" => ScheduleScreen(),
        "results" => ResultsScreen(a as string),
        "titles" => TitlesScreen(a as string),
        "stories" => StoriesScreen(),
        "talent" => TalentScreen(a as string),
        "world" => WorldScreen(a as string),
        "co" => CompanyView(a as string),
        "news" => NewsScreen(a as string),
        "finances" => FinancesScreen(),
        "company" => CompanyScreen(),
        "save" => SaveScreen(),
        "staff" => LockerScreen(a as string),
        "live" => LiveScreen(),
        "venues" => VenuesScreen(a as string),
        "editor" => EditorScreen(a as string),
        "tourneys" => TourneysScreen(a as string),
        "history" => HistoryScreen(a as string),
        _ => HomeScreen()
    };

    // ---------- screenshot mode (used by CI to check the layout) ----------
    public void Shots(string dir)
    {
        Directory.CreateDirectory(dir);
        void Snap(string name)
        {
            DoEvents();
            var fe = (FrameworkElement)Content;
            fe.Measure(new Size(1440, 900)); fe.Arrange(new Rect(0, 0, 1440, 900)); fe.UpdateLayout(); DoEvents();
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(1440, 900, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(fe);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder(); enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using var f = File.Create(Path.Combine(dir, name + ".png")); enc.Save(f);
            App.Log("shot " + name);
        }
        U.Seed(7);
        App.Log("built-in pictures: " + Pics.BundledCount);
        Go("start"); Snap("01-start");
        U.Seed(7); World.NewGame("WWE", "Test Booker"); back.Clear();
        Go("home"); Snap("02-home-day0");
        // play three weeks, auto-booking our own shows
        for (int d = 0; d < 45; d++) { foreach (var ev in playerPending()) { var card = buildCard(ev); G.cards[ev.id] = card; runShow(ev, card); G.cards.Remove(ev.id); } advanceDay(); }
        var next = upcoming(G.player, G.day, 14).FirstOrDefault();
        if (next != null) G.cards[next.id] = buildCard(next);
        Go("home"); Snap("03-home");
        Go("inbox"); Snap("04-inbox");
        Go("roster"); Snap("05-roster");
        var star = roster(G.player).OrderByDescending(w => w.pop).First();
        Go("profile", star.id); Snap("06-profile");
        if (next != null) { Go("planner", next.id); Snap("07-planner"); }
        Go("schedule"); Snap("08-schedule");
        Go("results"); Snap("09-results");
        Go("titles"); Snap("10-titles"); Go("titles", "new"); Snap("10b-titles-new");
        Go("stories"); Snap("11-storylines");
        Go("talent"); Snap("12-talent");
        Go("world"); Snap("13-world");
        Go("co", "AEW"); Snap("14-company-view");
        Go("news"); Snap("15-news");
        Go("finances"); Snap("16-finances");
        Go("company"); Snap("17-company");
        Go("tourneys"); Snap("17b-tourneys");
        Go("staff"); Snap("18-locker");
        Go("staff", "staff"); Snap("19-staff");
        Go("staff", "biz"); Snap("20-business");
        Go("history", "ret"); Snap("21-history");
        Go("venues", "book"); Snap("31-venues-bookings");
        Go("venues", "find"); Snap("32-venues-find");
        Go("venues", "build"); Snap("33-venues-build");
        Go("live"); Snap("23-tonight");
        var ev2 = upcoming(G.player, G.day, 14).FirstOrDefault();
        if (ev2 != null)
        {
            live = beginShow(ev2, buildCard(ev2)); runNext(live); runNext(live); runNext(live);
            Go("live"); Snap("24-live");
            var res2 = finishShow(live); live = null;
            Go("results", res2.id); Snap("25-results-commentary");
        }
        resTab = "all"; Go("results"); Snap("26-results-other");
        Go("editor", "w:" + star.id); Snap("27-editor-wrestler");
        Go("editor", "c:WWE"); Snap("28-editor-promotion");
        Go("editor", "t"); Snap("29-editor-titles");
        Go("editor", "db"); Snap("30-editor-database");
        App.Log("export: " + WorldEdit.Export("Shot test").Length + " chars");
        Go("save"); Snap("22-save");
    }
    public static void DoEvents()
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => frame.Continue = false));
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }
}
