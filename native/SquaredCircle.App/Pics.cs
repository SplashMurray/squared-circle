// Pictures. The game ships with a built-in pack (trimmed from SAMPP, embedded as pics.zip) for the default world.
// Players can import their own TEW picture pack too: only the images the current world uses are copied into
// %APPDATA%\SquaredCircle\pics, and those take priority over the built-in ones.
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SquaredCircle.App;

public static class Pics
{
    // pack folder name → our kind letter
    static readonly Dictionary<string, string> FOLDERS = new() { ["people"] = "p", ["logos"] = "l", ["belts"] = "b", ["stables"] = "s", ["banners"] = "n", ["events"] = "e", ["tv"] = "e" };
    static readonly string[] KINDS = { "p", "l", "b", "s", "n", "e" };
    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SquaredCircle", "pics");
    static Dictionary<string, string> index; // "p:name.gif" → file path
    static readonly Dictionary<string, ImageSource> cache = new();
    static ZipArchive bundled; static Dictionary<string, ZipArchiveEntry> bidx;
    static void LoadBundled()
    {
        if (bidx != null) return; bidx = new();
        try
        {
            var s = typeof(Pics).Assembly.GetManifestResourceStream("pics.zip"); if (s == null) return;
            bundled = new ZipArchive(s, ZipArchiveMode.Read);
            foreach (var e in bundled.Entries) { var parts = e.FullName.Split('/'); if (parts.Length == 2 && parts[1] != "") bidx[parts[0] + ":" + parts[1].ToLowerInvariant()] = e; }
        }
        catch (Exception ex) { App.Log("built-in pictures: " + ex.Message); }
    }
    public static int BundledCount { get { LoadBundled(); return bidx.Count; } }

    public static void Reload()
    {
        index = new(); cache.Clear();
        if (!Directory.Exists(Dir)) return;
        foreach (var k in KINDS)
        {
            var d = Path.Combine(Dir, k); if (!Directory.Exists(d)) continue;
            foreach (var f in Directory.EnumerateFiles(d)) index[k + ":" + Path.GetFileName(f).ToLowerInvariant()] = f;
        }
    }
    public static int Count { get { if (index == null) Reload(); return index.Count; } }
    /// <summary>Every picture of this kind available: imported ones and the built-in pack.</summary>
    public static List<string> Names(string kind)
    {
        if (index == null) Reload(); LoadBundled(); string pre = kind + ":";
        var set = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in index.Keys) if (k.StartsWith(pre)) set.Add(Path.GetFileName(index[k]));
        foreach (var kv in bidx) if (kv.Key.StartsWith(pre)) set.Add(Path.GetFileName(kv.Value.FullName));
        return set.ToList();
    }
    /// <summary>Copies one picture from the player's PC into the pictures folder and returns the name to use.</summary>
    public static string ImportFile(string kind, string src)
    {
        var d = Path.Combine(Dir, kind); Directory.CreateDirectory(d);
        string stem = Path.GetFileNameWithoutExtension(src), ext = Path.GetExtension(src).ToLowerInvariant(), name = stem + ext;
        for (int i = 2; File.Exists(Path.Combine(d, name)) || (bidx != null && bidx.ContainsKey(kind + ":" + name.ToLowerInvariant())); i++)
        {
            if (File.Exists(Path.Combine(d, name)) && new FileInfo(Path.Combine(d, name)).Length == new FileInfo(src).Length) return name; // same file imported before
            name = $"{stem} ({i}){ext}";
        }
        File.Copy(src, Path.Combine(d, name)); Reload(); return name;
    }
    public static bool Has(string kind, string name) { if (index == null) Reload(); LoadBundled(); if (string.IsNullOrEmpty(name)) return false; var k = kind + ":" + name.ToLowerInvariant(); return index.ContainsKey(k) || bidx.ContainsKey(k); }

    public static ImageSource Get(string kind, string name, int decodeWidth = 0)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (index == null) Reload();
        string key = kind + ":" + name.ToLowerInvariant();
        LoadBundled();
        bool user = index.TryGetValue(key, out var path);
        if (!user && !bidx.ContainsKey(key)) return null;
        string ck = key + "@" + decodeWidth;
        if (cache.TryGetValue(ck, out var img)) return img;
        try
        {
            var b = new BitmapImage();
            b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (user) b.UriSource = new Uri(path);
            else { var ms = new MemoryStream(); using (var es = bidx[key].Open()) es.CopyTo(ms); ms.Position = 0; b.StreamSource = ms; }
            if (decodeWidth > 0) b.DecodePixelWidth = decodeWidth;
            b.EndInit(); b.Freeze(); img = b;
        }
        catch { img = null; }
        cache[ck] = img; return img;
    }

    // ---------- what the world needs ----------
    static string EvKey(string s) => Regex.Replace(s.ToLowerInvariant(), @"\.(jpg|jpeg|gif|png)$", "");
    /// <summary>Every image the world (and the current game) can show, as "kind:filename" keys; event logos by name.</summary>
    static (HashSet<string> files, HashSet<string> events) Needed()
    {
        var s = new HashSet<string>(); var ev = new HashSet<string>();
        void Add(string k, string n) { if (!string.IsNullOrEmpty(n)) s.Add(k + ":" + n.ToLowerInvariant()); }
        var R = World.Root;
        foreach (var w in R.GetProperty("w").EnumerateArray()) Add("p", Str(w, "pic"));
        if (R.TryGetProperty("legends", out var lg)) foreach (var w in lg.EnumerateArray()) Add("p", Str(w, "pic"));
        if (R.TryGetProperty("staff", out var st)) foreach (var w in st.EnumerateArray()) Add("p", Str(w, "pic"));
        foreach (var c in R.GetProperty("cos").EnumerateArray())
        {
            Add("l", Str(c, "logo")); Add("n", Str(c, "logo"));
            if (c.TryGetProperty("dojo", out var dj) && dj.ValueKind == JsonValueKind.Object) Add("l", Str(dj, "logo"));
            string sh = Str(c, "short");
            void E(string name) { if (string.IsNullOrEmpty(name)) return; ev.Add(name.ToLowerInvariant()); ev.Add((sh + " " + name).ToLowerInvariant()); }
            if (c.TryGetProperty("shows", out var shows)) foreach (var x in shows.EnumerateArray()) E(Str(x, "name"));
            if (c.TryGetProperty("ppv", out var p) && p.ValueKind == JsonValueKind.Object)
            {
                if (p.TryGetProperty("names", out var nm)) foreach (var x in nm.EnumerateArray()) E(x.GetString());
                if (p.TryGetProperty("byMonth", out var bm) && bm.ValueKind == JsonValueKind.Object) foreach (var kv in bm.EnumerateObject()) foreach (var x in kv.Value.EnumerateArray()) E(x.GetString());
            }
        }
        foreach (var t in R.GetProperty("titles").EnumerateArray()) Add("b", Str(t, "pic"));
        if (R.TryGetProperty("tourneys", out var tl)) foreach (var t in tl.EnumerateArray()) { Add("b", Str(t, "pic")); ev.Add(Str(t, "card").ToLowerInvariant()); }
        foreach (var t in R.GetProperty("stables").EnumerateArray()) if (t.GetArrayLength() > 3 && t[3].ValueKind == JsonValueKind.String) Add("s", t[3].GetString());
        ev.Remove("");
        return (s, ev);
    }
    static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";

    // ---------- import ----------
    public record Entry(string path, Func<Stream> open);
    public static int Import(IEnumerable<Entry> entries, Action<string> progress)
    {
        var (need, evNeed) = Needed(); int done = 0, seen = 0;
        foreach (var k in KINDS) Directory.CreateDirectory(Path.Combine(Dir, k));
        foreach (var e in entries)
        {
            if (++seen % 500 == 0) progress?.Invoke($"Checked {seen:N0} files, copied {done:N0}…");
            var parts = e.path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries); if (parts.Length < 2) continue;
            if (!FOLDERS.TryGetValue(parts[^2].ToLowerInvariant(), out var kind)) continue;
            string file = parts[^1]; string key = kind + ":" + file.ToLowerInvariant();
            bool want = kind == "e" ? evNeed.Contains(EvKey(file)) : need.Contains(key);
            if (!want) continue;
            string dest = Path.Combine(Dir, kind, kind == "e" ? EvKey(file) + Path.GetExtension(file).ToLowerInvariant() : file);
            if (File.Exists(dest)) continue;
            try { using var src = e.open(); using var dst = File.Create(dest); src.CopyTo(dst); done++; } catch { }
        }
        Reload();
        return done;
    }
    public static int ImportFolder(string dir, Action<string> progress)
        => Import(Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Select(f => new Entry(Path.GetRelativePath(dir, f), () => File.OpenRead(f))), progress);
    public static int ImportZip(string zipPath, Action<string> progress)
    {
        using var z = ZipFile.OpenRead(zipPath);
        return Import(z.Entries.Where(x => x.Length > 0).Select(x => new Entry(x.FullName, () => x.Open())), progress);
    }
    public static void Clear() { try { if (Directory.Exists(Dir)) Directory.Delete(Dir, true); } catch { } Reload(); }

    /// <summary>Looks for a picture pack in Downloads, Documents and Desktop.</summary>
    public static string FindPack()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var d in new[] { Path.Combine(home, "Downloads"), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Environment.GetFolderPath(Environment.SpecialFolder.Desktop) })
        {
            try
            {
                if (!Directory.Exists(d)) continue;
                var hit = Directory.EnumerateFileSystemEntries(d).FirstOrDefault(p => Regex.IsMatch(Path.GetFileName(p), "sampp|picture ?pack", RegexOptions.IgnoreCase) && (Directory.Exists(p) || p.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)));
                if (hit != null) return hit;
            }
            catch { }
        }
        return null;
    }

    // ---------- lookups for game objects ----------
    public static ImageSource Face(Wrestler w, int px = 64) => w == null ? null : Get("p", w.pic, px);
    public static ImageSource Logo(Company c, int px = 160) => c == null ? null : Get("l", c.logo, px);
    public static ImageSource Banner(Company c) => c == null ? null : Get("n", c.logo, 900);
    public static ImageSource Belt(Title t, int px = 240) => t == null ? null : Get("b", t.pic, px);
    public static ImageSource EventLogo(Company c, string name, int px = 240)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (var n in new[] { name, c != null ? c.shortName + " " + name : null })
        {
            if (n == null) continue; var k = n.ToLowerInvariant();
            foreach (var ext in new[] { ".jpg", ".gif", ".png", ".jpeg" }) { var img = Get("e", k + ext, px); if (img != null) return img; }
        }
        return null;
    }

    /// <summary>For CI screenshots: a fake pack of generated images, so the import and display code is exercised without real photos.</summary>
    public static string MakeTestPack(string root, IEnumerable<Wrestler> ws, IEnumerable<Company> cos, IEnumerable<Title> ts)
    {
        var dir = Path.Combine(root, "TESTPACK"); foreach (var f in new[] { "People", "Logos", "Belts", "Banners" }) Directory.CreateDirectory(Path.Combine(dir, f));
        void Png(string folder, string name, string text, Color bg, int w, int h)
        {
            if (string.IsNullOrEmpty(name)) return;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(bg), null, new System.Windows.Rect(0, 0, w, h));
                var ft = new FormattedText(text, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight, new Typeface("Segoe UI"), h / 3.2, Brushes.White, 1);
                dc.DrawText(ft, new System.Windows.Point((w - ft.Width) / 2, (h - ft.Height) / 2));
            }
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); bmp.Render(dv);
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
            using var fs = File.Create(Path.Combine(dir, folder, name)); enc.Save(fs);
        }
        Color Hue(string s) { uint h = U.hash(s); return Color.FromRgb((byte)(60 + h % 140), (byte)(60 + (h >> 8) % 140), (byte)(60 + (h >> 16) % 140)); }
        foreach (var w in ws) Png("People", w.pic, string.Concat(w.name.Split(' ').Where(x => x.Length > 0).Take(2).Select(x => x[0])), Hue(w.name), 150, 150);
        foreach (var c in cos) { Png("Logos", c.logo, c.shortName, Hue(c.id), 240, 120); Png("Banners", c.logo, c.name, Hue(c.id + "b"), 900, 120); }
        foreach (var t in ts) Png("Belts", t.pic, "BELT", Color.FromRgb(150, 120, 40), 240, 100);
        return dir;
    }
}

/// <summary>Lets a table column compute its image lazily, only for rows on screen.</summary>
public class FuncConverter : IValueConverter
{
    readonly Func<object, object> f; public FuncConverter(Func<object, object> f) => this.f = f;
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value == null ? null : f(value);
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
