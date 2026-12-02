// UI building blocks: panels, tables, bars, buttons. Screens are composed from these in code.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace SquaredCircle.App;

public record Col<T>(string Head, double Width, Func<T, string> Text, Func<T, IComparable> Sort = null, Func<T, Brush> Color = null, bool Right = false, bool Bold = false, Func<T, ImageSource> Img = null);

public class TRow
{
    public string[] C { get; set; }
    public Brush[] F { get; set; }
    public FontWeight[] W { get; set; }
    public IComparable[] S { get; set; }
    public object Tag { get; set; }
}

public static class Ui
{
    public static Brush B(string key) => (Brush)Application.Current.Resources[key];
    public static Brush Hex(string hex)
    {
        try { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; } catch { return Brushes.Gray; }
    }
    public static Brush Mix(string hex, double alpha)
    {
        try { var c = (Color)ColorConverter.ConvertFromString(hex); c.A = (byte)(alpha * 255); var b = new SolidColorBrush(c); b.Freeze(); return b; } catch { return Brushes.Gray; }
    }

    public static TextBlock T(string text, double size = 13, Brush fg = null, bool bold = false, bool wrap = false, double op = 1)
    {
        var t = new TextBlock { Text = text ?? "", FontSize = size, Opacity = op };
        if (fg != null) t.Foreground = fg;
        if (bold) t.FontWeight = FontWeights.SemiBold;
        if (wrap) t.TextWrapping = TextWrapping.Wrap; else t.TextTrimming = TextTrimming.CharacterEllipsis;
        return t;
    }
    public static TextBlock Muted(string text, double size = 12, bool wrap = false) => T(text, size, B("Muted"), wrap: wrap);
    public static TextBlock Head(string text, double size = 22) => T(text, size, bold: true);

    public static StackPanel V(params UIElement[] items) { var s = new StackPanel(); foreach (var i in items) if (i != null) s.Children.Add(i); return s; }
    public static StackPanel H(params UIElement[] items) { var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var i in items) if (i != null) s.Children.Add(i); return s; }
    public static T M<T>(this T e, double l, double t, double r, double b) where T : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }
    public static T M<T>(this T e, double all) where T : FrameworkElement { e.Margin = new Thickness(all); return e; }

    /// <summary>A grid with the given column widths (positive = pixels, negative = star weight, 0 = auto).</summary>
    public static Grid Cols(double[] widths, params UIElement[] items)
    {
        var g = new Grid();
        foreach (var w in widths) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w > 0 ? new GridLength(w) : w < 0 ? new GridLength(-w, GridUnitType.Star) : GridLength.Auto });
        for (int i = 0; i < items.Length; i++) { if (items[i] == null) continue; Grid.SetColumn(items[i], i); g.Children.Add(items[i]); }
        return g;
    }
    /// <summary>A grid with the given row heights (positive = pixels, negative = star weight, 0 = auto).</summary>
    public static Grid Rows(double[] heights, params UIElement[] items)
    {
        var g = new Grid();
        foreach (var h in heights) g.RowDefinitions.Add(new RowDefinition { Height = h > 0 ? new GridLength(h) : h < 0 ? new GridLength(-h, GridUnitType.Star) : GridLength.Auto });
        for (int i = 0; i < items.Length; i++) { if (items[i] == null) continue; Grid.SetRow(items[i], i); g.Children.Add(items[i]); }
        return g;
    }
    public static ScrollViewer Scroll(UIElement content) => new() { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.VerticalOnly };

    /// <summary>FM-style panel: a dark card with a small capitalised header bar.</summary>
    public static Border Panel(string title, UIElement content, UIElement right = null, bool pad = true)
    {
        var head = new DockPanel { Background = B("PanelHead"), LastChildFill = true };
        if (right != null) { DockPanel.SetDock(right, Dock.Right); head.Children.Add(right); if (right is FrameworkElement fe) fe.Margin = new Thickness(0, 2, 6, 2); }
        head.Children.Add(T((title ?? "").ToUpperInvariant(), 11.5, B("Muted"), bold: true).M(10, 7, 10, 7));
        var body = new Border { Child = content, Padding = pad ? new Thickness(12, 10, 12, 12) : new Thickness(0) };
        var dp = new DockPanel(); DockPanel.SetDock(head, Dock.Top); dp.Children.Add(head); dp.Children.Add(body);
        return new Border { Background = B("Panel"), CornerRadius = new CornerRadius(3), Child = dp, Margin = new Thickness(0, 0, 10, 10), ClipToBounds = true };
    }

    public static Button Btn(string text, Action click, string style = null, string tip = null)
    {
        var b = new Button { Content = text };
        if (style != null) b.Style = (Style)Application.Current.Resources[style];
        if (tip != null) b.ToolTip = tip;
        b.Click += (_, _) => click?.Invoke();
        return b;
    }
    public static Button LinkBtn(UIElement content, Action click)
    {
        var b = new Button { Content = content, Style = (Style)Application.Current.Resources["Link"] };
        b.Click += (_, _) => click?.Invoke(); return b;
    }

    /// <summary>Label on the left, value on the right.</summary>
    public static Grid KV(string k, string v, Brush fg = null) => KV(k, T(v, 13, fg, bold: true));
    public static Grid KV(string k, UIElement v)
    {
        var g = Cols(new double[] { 0, -1 }, Muted(k, 13).M(0, 0, 12, 0), v); g.Margin = new Thickness(0, 2, 0, 2);
        if (v is FrameworkElement fe) fe.HorizontalAlignment = HorizontalAlignment.Right;
        if (v is TextBlock tb) tb.TextAlignment = TextAlignment.Right;
        return g;
    }

    /// <summary>Horizontal bar 0..max.</summary>
    public static FrameworkElement Bar(double v, double max, Brush fill, double height = 8)
    {
        var g = new Grid { Height = height, VerticalAlignment = VerticalAlignment.Center };
        double f = Math.Clamp(v / max, 0, 1);
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(f, 0.0001), GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1 - f, 0.0001), GridUnitType.Star) });
        var bg = new Border { Background = Hex("#15171C"), CornerRadius = new CornerRadius(2) }; Grid.SetColumnSpan(bg, 2); g.Children.Add(bg);
        g.Children.Add(new Border { Background = fill, CornerRadius = new CornerRadius(2) });
        return g;
    }
    public static Grid BarRow(string label, double v, double max, Brush fill, string text = null)
        => Cols(new double[] { 120, -1, 46 }, Muted(label, 12.5), Bar(v, max, fill), T(text ?? U.f0(v), 12.5, bold: true).M(8, 0, 0, 0)).M(0, 3, 0, 3);

    // ----- colour scales -----
    /// <summary>Attribute colour, 1–20 (FM style: dull to bright).</summary>
    public static Brush AttrColor(double v) => v >= 16 ? Hex("#5CD67A") : v >= 13 ? Hex("#B6E05A") : v >= 10 ? Hex("#E8EAED") : v >= 7 ? Hex("#E3A93B") : Hex("#E5534B");
    /// <summary>0–100 scale colour.</summary>
    public static Brush Scale(double v) => v >= 80 ? Hex("#5CD67A") : v >= 65 ? Hex("#B6E05A") : v >= 50 ? Hex("#E8EAED") : v >= 35 ? Hex("#E3A93B") : Hex("#E5534B");
    public static Brush Signed(double v) => v > 0.05 ? B("Good") : v < -0.05 ? B("Bad") : B("Muted");
    public static string Stars(double s) { int full = (int)Math.Floor(s); bool half = s - full >= 0.5; return new string('★', full) + (half ? "½" : ""); }

    /// <summary>Badge: small coloured rounded label.</summary>
    public static Border Badge(string text, Brush bg, Brush fg = null) => new()
    {
        Background = bg, CornerRadius = new CornerRadius(3), Padding = new Thickness(6, 1, 6, 2), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center,
        Child = T(text, 11.5, fg ?? Brushes.White, bold: true)
    };
    /// <summary>Square "logo" built from a company colour and short name (picture packs are not shipped).</summary>
    public static Border Crest(string shortName, string color, double size = 40)
    {
        var s = shortName ?? "?"; if (s.Length > 5) s = s[..5];
        return new Border
        {
            Width = size, Height = size, CornerRadius = new CornerRadius(4), Background = Hex(string.IsNullOrEmpty(color) ? "#555" : color),
            Child = new TextBlock { Text = s, Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = size * (s.Length > 3 ? 0.24 : 0.32), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
    }

    /// <summary>Round photo from the picture pack, or initials.</summary>
    public static FrameworkElement Face(Wrestler w, double size = 40)
    {
        var img = Pics.Face(w, (int)Math.Max(48, size * 1.5));
        if (img != null) return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill }, BorderBrush = B("Line"), BorderThickness = new Thickness(1) };
        string ini = w == null ? "?" : string.Concat(w.name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(x => x[0]));
        return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = Hex("#2E333D"), Child = new TextBlock { Text = ini, FontSize = size * 0.36, FontWeight = FontWeights.SemiBold, Foreground = B("Muted"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
    }
    /// <summary>Company logo from the picture pack, or a coloured crest.</summary>
    public static FrameworkElement CoCrest(Company c, double size = 40, double wide = 1.8)
    {
        var img = Pics.Logo(c, (int)(size * wide * 2));
        if (img != null) return new Border { Height = size, Width = size * wide, CornerRadius = new CornerRadius(4), Background = Brushes.White, Padding = new Thickness(2), Child = new Image { Source = img, Stretch = Stretch.Uniform } };
        return Crest(c?.shortName, c?.color, size);
    }
    /// <summary>A picture (belt, event logo, banner) or nothing.</summary>
    public static FrameworkElement Pic(ImageSource img, double maxH, double maxW = 600) => img == null ? null : new Image { Source = img, MaxHeight = maxH, MaxWidth = maxW, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>Sortable, virtualised table. Click a row to open it.</summary>
    public static DataGrid Table<T>(IEnumerable<T> items, Action<T> open, params Col<T>[] cols)
    {
        var dg = new DataGrid();
        var text = B("Text");
        for (int i = 0; i < cols.Length; i++)
        {
            var c = cols[i];
            if (c.Img != null)
            {
                var img = c.Img; var fi = new FrameworkElementFactory(typeof(Image));
                fi.SetBinding(Image.SourceProperty, new Binding("Tag") { Converter = new FuncConverter(o => img((T)o)) });
                fi.SetValue(FrameworkElement.WidthProperty, 22.0); fi.SetValue(FrameworkElement.HeightProperty, 22.0);
                fi.SetValue(Image.StretchProperty, Stretch.UniformToFill);
                fi.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
                dg.Columns.Add(new DataGridTemplateColumn { Header = c.Head, CellTemplate = new DataTemplate { VisualTree = fi }, Width = new DataGridLength(c.Width > 0 ? c.Width : 34), CanUserSort = false, SortMemberPath = "s" + i });
                continue;
            }
            var f = new FrameworkElementFactory(typeof(TextBlock));
            f.SetBinding(TextBlock.TextProperty, new Binding($"C[{i}]"));
            f.SetBinding(TextBlock.ForegroundProperty, new Binding($"F[{i}]"));
            f.SetBinding(TextBlock.FontWeightProperty, new Binding($"W[{i}]"));
            f.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            if (c.Right) f.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            var col = new DataGridTemplateColumn
            {
                Header = c.Head, CellTemplate = new DataTemplate { VisualTree = f }, SortMemberPath = "s" + i, CanUserSort = true,
                Width = c.Width > 0 ? new DataGridLength(c.Width) : c.Width < 0 ? new DataGridLength(-c.Width, DataGridLengthUnitType.Star) : DataGridLength.Auto,
                MinWidth = c.Width < 0 ? 150 * Math.Min(1.5, -c.Width) : 24
            };
            dg.Columns.Add(col);
        }
        var rows = items.Select(it => new TRow
        {
            Tag = it,
            C = cols.Select(c => c.Text(it) ?? "").ToArray(),
            F = cols.Select(c => c.Color?.Invoke(it) ?? text).ToArray(),
            W = cols.Select(c => c.Bold ? FontWeights.SemiBold : FontWeights.Normal).ToArray(),
            S = cols.Select(c => c.Sort != null ? c.Sort(it) : (IComparable)(c.Text(it) ?? "")).ToArray()
        }).ToList();
        dg.ItemsSource = rows;
        dg.Sorting += (_, e) =>
        {
            e.Handled = true; int i = int.Parse(e.Column.SortMemberPath[1..]);
            bool numeric = rows.Count > 0 && rows[0].S[i] is not string;
            var dir = e.Column.SortDirection == null ? (numeric ? ListSortDirection.Descending : ListSortDirection.Ascending)
                    : e.Column.SortDirection == ListSortDirection.Ascending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            foreach (var col in dg.Columns) col.SortDirection = null;
            e.Column.SortDirection = dir;
            var cmp = Comparer<IComparable>.Create((a, b) => a == null ? (b == null ? 0 : -1) : b == null ? 1 : a is string sa && b is string sb ? string.Compare(sa, sb, StringComparison.CurrentCultureIgnoreCase) : a.CompareTo(b));
            rows = dir == ListSortDirection.Ascending ? rows.OrderBy(r => r.S[i], cmp).ToList() : rows.OrderByDescending(r => r.S[i], cmp).ToList();
            dg.ItemsSource = rows;
        };
        if (open != null)
        {
            dg.Cursor = Cursors.Hand;
            dg.PreviewMouseLeftButtonUp += (_, e) =>
            {
                var dep = e.OriginalSource as DependencyObject;
                while (dep != null && dep is not DataGridRow && dep is not DataGridColumnHeader) dep = VisualTreeHelper.GetParent(dep);
                if (dep is DataGridRow row && row.Item is TRow tr) open((T)tr.Tag);
            };
        }
        return dg;
    }

    public static ComboBox Combo<T>(IEnumerable<T> items, Func<T, string> label, T selected = default)
    {
        var cb = new ComboBox();
        foreach (var it in items) { var ci = new ComboBoxItem { Content = label(it), Tag = it }; cb.Items.Add(ci); if (Equals(it, selected)) cb.SelectedItem = ci; }
        if (cb.SelectedItem == null && cb.Items.Count > 0) cb.SelectedIndex = 0;
        return cb;
    }
    public static T Sel<T>(this ComboBox cb) => cb.SelectedItem is ComboBoxItem ci && ci.Tag is T t ? t : default;
}
