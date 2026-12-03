// A small window for choosing a picture: browse the built-in and imported images of one kind, or bring one in from the PC.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static SquaredCircle.App.Ui;

namespace SquaredCircle.App;

public static class PicturePicker
{
    const int MaxShown = 120;

    /// <summary>Returns the chosen picture name, "" for no picture, or null if the player cancelled.</summary>
    public static string Pick(Window owner, string kind, string current, string what, string search = "")
    {
        string result = null;
        var all = Pics.Names(kind);
        var win = new Window
        {
            Title = $"Choose a picture for {what}", Owner = owner, Width = 900, Height = 640, Background = B("Bg"),
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false
        };
        var box = new TextBox { Text = search ?? "", Width = 260 };
        var count = Muted("", 12);
        var grid = new WrapPanel { Margin = new Thickness(8) };
        void Choose(string name) { result = name; win.DialogResult = true; }
        void Fill()
        {
            grid.Children.Clear();
            var q = box.Text.Trim();
            var hits = all.Where(n => q == "" || n.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            // the current picture first, then the rest alphabetically
            if (!string.IsNullOrEmpty(current) && hits.Remove(current)) hits.Insert(0, current);
            count.Text = hits.Count > MaxShown ? $"Showing {MaxShown} of {hits.Count}. Type to narrow it down." : $"{hits.Count} picture{(hits.Count == 1 ? "" : "s")}";
            foreach (var n in hits.Take(MaxShown))
            {
                var img = Pics.Get(kind, n, 200);
                var cell = new StackPanel { Width = 190, Margin = new Thickness(4) };
                cell.Children.Add(new Border
                {
                    Height = 90, Background = B("Panel"), CornerRadius = new CornerRadius(3),
                    BorderBrush = string.Equals(n, current, StringComparison.OrdinalIgnoreCase) ? B("Accent") : B("Line"), BorderThickness = new Thickness(2),
                    Child = img != null ? new Image { Source = img, Stretch = Stretch.Uniform, Margin = new Thickness(4) } : Muted("(can't load)", 11)
                });
                cell.Children.Add(new TextBlock { Text = n, FontSize = 11, Foreground = B("Muted"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(2, 3, 2, 0) });
                var nm = n; var b = LinkBtn(cell, () => Choose(nm)); b.ToolTip = n; grid.Children.Add(b);
            }
        }
        box.TextChanged += (_, _) => Fill();
        var fromPc = Btn("From my PC…", () =>
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = "Pictures (*.png, *.jpg, *.gif, *.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp", Title = $"Choose a picture for {what}" };
            if (d.ShowDialog(win) != true) return;
            try { Choose(Pics.ImportFile(kind, d.FileName)); }
            catch (Exception ex) { MessageBox.Show(win, "Couldn't use that picture: " + ex.Message, "Picture", MessageBoxButton.OK); }
        }, "Primary");
        var none = Btn("No picture", () => Choose(""));
        var cancel = Btn("Cancel", () => win.DialogResult = false);
        var top = H(Muted("Search", 12.5).M(0, 4, 8, 0), box, count.M(12, 4, 0, 0));
        var bottom = H(fromPc, none.M(8, 0, 0, 0), cancel.M(8, 0, 0, 0));
        var dock = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(top, Dock.Top); DockPanel.SetDock(bottom, Dock.Bottom);
        dock.Children.Add(top); dock.Children.Add(bottom.M(0, 10, 0, 0));
        dock.Children.Add(Scroll(grid).M(0, 10, 0, 0));
        win.Content = dock;
        Fill();
        return win.ShowDialog() == true ? result : null;
    }
}
