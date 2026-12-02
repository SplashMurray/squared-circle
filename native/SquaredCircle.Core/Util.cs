// Small helpers shared by the whole engine. Names mirror the original JavaScript engine (src/*.js)
// so the two can be compared line by line while the port is completed.
using System.Globalization;

namespace SquaredCircle;

public static class U
{
    public static Random R = new Random();
    public static void Seed(int seed) => R = new Random(seed);

    public static double clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
    public static int clampi(int v, int a, int b) => Math.Max(a, Math.Min(b, v));
    public static double rnd(double a, double b) => a + R.NextDouble() * (b - a);
    public static int rint(int a, int b) => (int)Math.Floor(rnd(a, b + 1));
    public static double rand() => R.NextDouble();
    public static T pick<T>(IList<T> a) => a.Count == 0 ? default : a[(int)Math.Floor(R.NextDouble() * a.Count)];
    public static double avg(IEnumerable<double> a) { var l = a as IList<double> ?? a.ToList(); return l.Count == 0 ? 0 : l.Sum() / l.Count; }
    public static double avg(IEnumerable<int> a) => avg(a.Select(x => (double)x));

    public static uint hash(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) { h ^= ch; h = unchecked(h * 16777619); }
        return h;
    }
    /// <summary>Deterministic generator seeded from a hash (used so generated attributes are stable per name).</summary>
    public static Func<double> rng(uint seed)
    {
        uint s = seed == 0 ? 1 : seed;
        return () => { s = unchecked(s * 1664525 + 1013904223); return s / 4294967296.0; };
    }

    public static readonly DateTime DEFAULT_START = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc); // Monday 7 Dec 2026
    public static DateTime START_DATE = DEFAULT_START; // day 0 of the game (always a Monday); imported databases can start elsewhere
    public static void SetStart(string iso) { START_DATE = DateTime.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var d) && d.DayOfWeek == DayOfWeek.Monday ? DateTime.SpecifyKind(d.Date, DateTimeKind.Utc) : DEFAULT_START; }
    public static DateTime dateOf(int d) => START_DATE.AddDays(d);
    public static int dow(int d) => (1 + d) % 7; // 0 = Sunday
    public static readonly string[] DOWS = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
    public static readonly string[] MONS = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
    public static string fmtDate(int d, bool withDow = true)
    {
        var t = dateOf(d);
        return (withDow ? DOWS[(int)t.DayOfWeek] + " " : "") + t.Day + " " + MONS[t.Month - 1] + " " + t.Year;
    }
    public static int yearOf(int d) => dateOf(d).Year;

    /// <summary>Money is stored in $K throughout the engine.</summary>
    public static string money(double k)
    {
        bool neg = k < 0; k = Math.Abs(k); string s;
        if (k >= 1000) s = "$" + (k / 1000).ToString(k >= 100000 ? "0" : "0.0", CultureInfo.InvariantCulture) + "M";
        else if (k >= 10) s = "$" + Math.Round(k).ToString(CultureInfo.InvariantCulture) + "K";
        else s = "$" + Math.Round(k * 1000).ToString("#,0", CultureInfo.InvariantCulture);
        return neg ? "-" + s : s;
    }
    public static string f0(double v) => Math.Round(v).ToString(CultureInfo.InvariantCulture);
    public static string f1(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
    public static double r1(double v) => Math.Round(v * 10) / 10;
    public static double r2(double v) => Math.Round(v * 100) / 100;

    public static List<T> Shuffle<T>(this IEnumerable<T> src) { var l = src.ToList(); for (int i = l.Count - 1; i > 0; i--) { int j = R.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); } return l; }
}
