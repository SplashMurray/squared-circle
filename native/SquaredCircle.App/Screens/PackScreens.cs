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
        var msg = Muted(Pics.Count > 0 ? $"{Pics.Count:N0} pictures ready." : "No pictures yet. Wrestler photos, logos, belts and event art come from your own TEW picture pack (for example SAMPP).", 12.5, true);
        var found = Pics.Count == 0 ? Pics.FindPack() : null;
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
        if (Pics.Count > 0) row.Children.Add(Btn("Remove pictures", () => { Pics.Clear(); Refresh(); }).M(0, 0, 6, 6));
        return Panel("Picture pack", V(msg, row.M(0, 8, 0, 0),
            Muted("Only the pictures this world uses are copied (about 45 MB). Your pack stays where it is.", 11.5, true).M(0, 2, 0, 0)));
    }
}
