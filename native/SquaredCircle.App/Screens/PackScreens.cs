// Picture pack import (choose a SAMPP folder or .zip, or use one found in Downloads/Documents/Desktop).
using System.Windows;
using System.Windows.Controls;
using static SquaredCircle.App.Ui;

namespace SquaredCircle.App;

public partial class MainWindow
{
    bool importing;
    UIElement PackPanel()
    {
        var msg = Muted((Pics.BundledCount > 0 ? $"Built-in pictures: {Pics.BundledCount:N0} (from SAMPP, May 2026). " : "") + (Pics.Count > 0 ? $"Imported pictures: {Pics.Count:N0} — these take priority." : "You can import another TEW picture pack to add or replace pictures."), 12.5, true);
        string found = null;
        var row = new WrapPanel();
        void Run(string path)
        {
            if (importing) return; importing = true;
            msg.Text = "Reading the picture pack… this can take a minute for a big zip.";
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    int n = Directory.Exists(path) ? Pics.ImportFolder(path, t => Dispatcher.Invoke(() => msg.Text = t)) : Pics.ImportZip(path, t => Dispatcher.Invoke(() => msg.Text = t));
                    Dispatcher.Invoke(() => { importing = false; Toast($"{n:N0} pictures imported ({Pics.Count:N0} in total)."); Refresh(); });
                }
                catch (Exception ex) { App.Log(ex.ToString()); Dispatcher.Invoke(() => { importing = false; msg.Text = "That couldn't be read as a picture pack: " + ex.Message; }); }
            });
        }
        if (found != null) row.Children.Add(Btn($"Use {Path.GetFileName(found)}", () => Run(found), "Primary").M(0, 0, 6, 6));
        row.Children.Add(Btn("Choose .zip…", () =>
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = "Picture pack (*.zip)|*.zip", Title = "Choose your TEW picture pack" };
            if (d.ShowDialog(this) == true) Run(d.FileName);
        }).M(0, 0, 6, 6));
        row.Children.Add(Btn("Choose folder…", () =>
        {
            var d = new Microsoft.Win32.OpenFolderDialog { Title = "Choose your TEW picture pack folder" };
            if (d.ShowDialog(this) == true) Run(d.FolderName);
        }).M(0, 0, 6, 6));
        if (Pics.Count > 0) row.Children.Add(Btn("Remove imported pictures", () => { Pics.Clear(); Refresh(); }).M(0, 0, 6, 6));
        return Panel("Picture pack", V(msg, row.M(0, 8, 0, 0),
            Muted("Importing copies only the pictures the current database uses. Your pack stays where it is.", 11.5, true).M(0, 2, 0, 0)));
    }

    FrameworkElement DatabaseRow()
    {
        var dbs = World.Databases();
        var cur = dbs.FirstOrDefault(d => d.file == World.File) ?? dbs[0];
        var pickDb = Combo(dbs, d => d.file == null ? d.name : $"{d.name} ({d.cos} promotions, {d.wrestlers:N0} wrestlers)", cur);
        pickDb.MinWidth = 360;
        pickDb.SelectionChanged += (_, _) => { var d = pickDb.Sel<World.DbInfo>(); if (d == null || d.file == World.File) return; try { World.Use(d.file); Pics.Reload(); } catch (Exception ex) { MessageBox.Show(this, "That database couldn't be opened: " + ex.Message); World.Use(null); } startPick = null; Refresh(); };
        var msg = Muted("", 12, true);
        var row = H(Muted("Database", 13).M(0, 4, 10, 0), pickDb,
            Btn("Import TEW database…", () =>
            {
                if (importing) return;
                var d = new Microsoft.Win32.OpenFileDialog { Filter = "TEW database (*.mdb, *.zip, *.json)|*.mdb;*.zip;*.json", Title = "Choose a TEW IX database (TEW9.mdb), a zip containing one, or a Squared Circle world .json" };
                if (d.ShowDialog(this) != true) return;
                importing = true; msg.Text = "Importing… this takes a few seconds.";
                var path = d.FileName;
                System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        var (file, summary) = TewImport.ImportToWorlds(path, t => Dispatcher.Invoke(() => msg.Text = t));
                        Dispatcher.Invoke(() => { importing = false; World.Use(file); startPick = null; Toast("Imported " + summary + "."); Refresh(); });
                    }
                    catch (Exception ex) { App.Log(ex.ToString()); Dispatcher.Invoke(() => { importing = false; msg.Text = "That database couldn't be imported: " + ex.Message; }); }
                });
            }).M(8, 0, 0, 0),
            World.File != null ? Btn("Remove", () =>
            {
                if (MessageBox.Show(this, $"Remove the imported database \"{World.Source}\"? Saved games that use it won't load their history.", "Remove database", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
                var f = World.File; World.Use(null); try { File.Delete(f); } catch { } startPick = null; Refresh();
            }).M(6, 0, 0, 0) : null);
        return V(row, msg);
    }
}
