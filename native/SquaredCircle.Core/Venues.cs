// Venues: every event is held at a real venue booked ahead of time — regular shows by the first week of the
// month before, B-tier major events 3+ months ahead, A-tier ones 6+ months ahead. Promotions can own venues
// (no hire fee, weekly upkeep), build new ones (slow, cheaper), buy existing ones (fast, dearer) and hold
// exclusive booking contracts.
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static partial class Sim
{
    static readonly string[] GENERIC_KIND = { "Social Club", "Community Hall", "Leisure Centre", "Town Hall", "Theatre", "Exhibition Hall", "Arena", "Coliseum", "Stadium", "Super Stadium" };

    // ---------- money ----------
    public static double venueRent(Venue v) => r2(rentFor(v.cap) * (0.7 + v.imp / 150));
    public static double venueUpkeep(Venue v) => r2(rentFor(v.cap) * 0.15);
    public static double buildCost(int cap) => Math.Round(rentFor(cap) * 400 + 20);
    public static int buildDays(int cap) => (int)Math.Round(150 + cap * 0.02);
    public static double buyPrice(Venue v) => Math.Round(buildCost(v.cap) * 1.6 * (0.8 + v.imp / 250));
    public static double exclBase(Venue v) => Math.Round(venueRent(v) * 12);
    public static bool underConstruction(Venue v, int day) => v.ready > day;

    // ---------- registry ----------
    public static void venuesInit()
    {
        G.venues = new(); G.vbook = new();
        foreach (var (r, list) in VenueData)
            foreach (var v in list)
            {
                var id = nid("v"); string own = v.own != "" && G.cos.ContainsKey(v.own) ? v.own : null;
                G.venues[id] = new Venue { id = id, name = v.name, region = r, cap = v.cap, imp = v.imp, owner = own };
            }
        // generic halls and arenas so every promotion, from a pub back room up, always has somewhere to run
        foreach (var r in RK)
        {
            var cities = TOUR_FALLBACK[r];
            for (int t = 0; t < VENUES.Length; t++)
                for (int k = 0; k < (t < 5 ? 4 : 2); k++)
                {
                    var id = nid("v"); string city = cities[(t * 3 + k) % cities.Length];
                    G.venues[id] = new Venue { id = id, name = $"{city} {GENERIC_KIND[t]}", region = r, cap = VENUES[t].cap, imp = t * 4, generic = true };
                }
        }
        // the famous exclusive deal
        var msg = G.venues.Values.FirstOrDefault(v => v.name == "Madison Square Garden");
        if (msg != null && G.cos.ContainsKey("WWE")) { msg.excl = "WWE"; msg.exclUntil = G.day + 3 * 364; msg.exclFee = exclBase(msg); }
        aiExclusives(1.0);
        bookAhead();
    }
    /// <summary>World venue data: region → (name, capacity, importance, owner id).</summary>
    public static Dictionary<string, List<(string name, int cap, double imp, string own)>> VenueData = new();

    // ---------- bookings ----------
    static GameState busyG; static int busyN = -1; static HashSet<string> busy;
    static HashSet<string> Busy()
    {
        if (busy != null && busyG == G && busyN == G.vbook.Count) return busy;
        busy = new(); foreach (var kv in G.vbook) { var p = kv.Key.Split('-'); if (p.Length >= 2) busy.Add(kv.Value + ":" + p[1]); }
        busyG = G; busyN = G.vbook.Count; return busy;
    }
    public static bool venueFree(Venue v, int day, string co, string exceptEvent = null)
    {
        if (underConstruction(v, day)) return false;
        if (v.owner != null && v.owner != co) return false;
        if (v.excl != null && v.excl != co && v.exclUntil > day) return false;
        if (!Busy().Contains(v.id + ":" + day)) return true;
        return exceptEvent != null && G.vbook.TryGetValue(exceptEvent, out var cur) && cur == v.id;
    }
    public static bool isATier(Company c, string name) => c.ppv != null && c.ppv.a.Contains(name);
    /// <summary>How many fans the promotion expects for this event — what venue choice is based on.</summary>
    public static double expectedCrowd(Ev ev) => demand(new Ev { co = ev.co, region = ev.region, major = ev.major, kind = ev.kind }, null) * (ev.aTier ? 1.3 : 1);
    /// <summary>Venues in the event's region that are free that day, best first for this promotion.</summary>
    public static List<Venue> venueOptions(Ev ev, bool forAi = true)
    {
        var c = G.cos[ev.co]; double target = Math.Max(100, expectedCrowd(ev) * (ev.kind == "PPV" ? 1.05 : 0.95));
        // promotions tour: the same rented building isn't used week after week
        var recent = new Dictionary<string, int>(); string pre = ev.co + "-";
        foreach (var kv in G.vbook)
        {
            if (kv.Key == ev.id || !kv.Key.StartsWith(pre)) continue;
            var p = kv.Key.Split('-'); if (p.Length >= 2 && int.TryParse(p[1], out var dd) && Math.Abs(dd - ev.day) <= 42) recent[kv.Value] = recent.GetValueOrDefault(kv.Value) + 1;
        }
        double score(Venue v)
        {
            double fit = -Math.Abs(Math.Log(v.cap / target)) * 3;
            if (v.cap > target * 1.6) fit -= 2; // empty seats hurt the atmosphere
            if (ev.kind != "PPV" && v.cap > 25000) fit -= 3; // stadiums are for the biggest nights
            double s = fit + v.imp / (ev.kind == "PPV" ? 35 : 120);
            if (!v.generic && (ev.name.Contains(v.name, StringComparison.OrdinalIgnoreCase) || (v.name == "Tokyo Dome" && ev.name.Contains("Wrestle Kingdom", StringComparison.OrdinalIgnoreCase)))) s += 8; // traditional home
            if (v.owner == c.id) s += 3;
            else if (recent.TryGetValue(v.id, out var n)) s -= n * (ev.kind == "PPV" ? 3 : 1.4);
            if (v.excl == c.id) s += 1.5;
            if (v.owner != c.id && venueRent(v) > Math.Max(c.money, 1) * 0.08) s -= 4; // can't really afford it
            return s;
        }
        return G.venues.Values.Where(v => v.region == ev.region && venueFree(v, ev.day, ev.co, ev.id)).OrderByDescending(score).ToList();
    }
    public static Venue bookVenue(Ev ev, Venue v)
    {
        if (v == null) return null;
        G.vbook[ev.id] = v.id; return v;
    }
    public static Venue autoVenue(Ev ev) => bookVenue(ev, venueOptions(ev).FirstOrDefault());
    public static Venue venueFor(string evId) => evId != null && G.vbook.TryGetValue(evId, out var id) && G.venues.TryGetValue(id, out var v) ? v : null;

    /// <summary>Books venues ahead: regular shows up to the end of next month, B-tier majors 4 months out, A-tier 7 months out.</summary>
    public static void bookAhead(string onlyCo = null)
    {
        if (G.venues.Count == 0) return;
        var t = dateOf(G.day); var endNext = new DateTime(t.Year, t.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(2).AddDays(-1);
        int regH = (int)(endNext - START_DATE).TotalDays, bH = G.day + 122, aH = G.day + 213;
        foreach (var co in G.cos.Keys.ToList())
        {
            if (onlyCo != null && co != onlyCo) continue;
            for (int d = G.day; d <= aH; d++)
                foreach (var ev in eventsOn(co, d))
                {
                    if (ev.venue != null) continue;
                    int h = ev.kind == "PPV" ? (ev.aTier ? aH : bH) : regH;
                    if (d <= h) autoVenue(ev);
                }
        }
    }

    // ---------- weekly ----------
    static void venueWeekly()
    {
        if (G.venues.Count == 0) { venuesInit(); return; }
        int wk = G.day / 7;
        foreach (var k in G.vbook.Keys.ToList()) { var p = k.Split('-'); if (p.Length >= 2 && int.TryParse(p[1], out var d) && d < G.day - 1) G.vbook.Remove(k); }
        foreach (var v in G.venues.Values)
        {
            if (v.owner != null && G.cos.TryGetValue(v.owner, out var oc) && !underConstruction(v, G.day)) { double u = venueUpkeep(v); oc.money -= u; oc.weekCost += u; led(oc, "venue upkeep", -u); }
            if (v.ready > G.day - 7 && v.ready <= G.day && v.owner != null && G.cos.TryGetValue(v.owner, out var bc))
            {
                news($"{bc.shortName} has opened its new venue, {v.name} ({v.cap:N0} seats).", bc.id);
                if (bc.id == G.player) mail("Venue manager", $"{v.name} is open", $"Construction is finished. {v.name} ({v.cap:N0} seats) is ready for shows — no hire fee, just {money(venueUpkeep(v))} a week in upkeep. Your events team will use it whenever it suits the crowd you expect.", go: "venues");
            }
            if (v.excl != null)
            {
                if (v.exclUntil <= G.day) { if (v.excl == G.player) mail("Venue manager", $"Exclusive deal with {v.name} has ended", $"Your exclusive contract with {v.name} has expired. Other promotions can book it again — you can bid for a new deal from the Venues screen.", go: "venues"); v.excl = null; v.exclFee = 0; }
                else if (G.cos.TryGetValue(v.excl, out var ec)) { double f = v.exclFee / 52; ec.money -= f; ec.weekCost += f; led(ec, "exclusive deals", -f); }
            }
        }
        if (wk % 52 == 10) aiExclusives(0.3);
        bookAhead();
    }
    /// <summary>Big promotions lock up an iconic arena in their home region.</summary>
    static void aiExclusives(double chance)
    {
        foreach (var c in G.cos.Values.Where(c => c.id != G.player && power(c) >= 60 && c.ppv != null))
        {
            if (G.venues.Values.Any(v => v.excl == c.id && v.exclUntil > G.day) || rand() > chance) continue;
            var pickV = G.venues.Values.Where(v => v.region == c.home && !v.generic && v.owner == null && (v.excl == null || v.exclUntil <= G.day) && v.imp >= 75 && v.cap >= c.ppv.cap * 0.25 && v.cap <= c.ppv.cap * 0.6)
                .OrderByDescending(v => v.imp).ThenByDescending(v => v.cap).FirstOrDefault();
            if (pickV == null) continue;
            pickV.excl = c.id; pickV.exclUntil = G.day + 3 * 364; pickV.exclFee = exclBase(pickV);
            foreach (var kv in G.vbook.Where(kv => kv.Value == pickV.id && !kv.Key.StartsWith(c.id + "-")).ToList()) G.vbook.Remove(kv.Key); // others must re-book
            if (c.pop >= 40) news($"{c.shortName} has signed an exclusive deal with {pickV.name}.", c.id);
        }
    }

    // ---------- player actions ----------
    public record VenueResult(bool ok, string msg);
    public static VenueResult buildVenue(Company c, string name, string region, int cap)
    {
        double cost = buildCost(cap);
        if (c.money < cost) return new(false, $"Building a {cap:N0}-seat venue costs {money(cost)}. You have {money(c.money)}.");
        c.money -= cost; c.weekCost += cost;
        var id = nid("v"); G.venues[id] = new Venue { id = id, name = name, region = region, cap = cap, imp = 20, owner = c.id, ready = G.day + buildDays(cap), built = true };
        news($"{c.shortName} has started building a new {cap:N0}-seat venue: {name}.", c.id);
        return new(true, $"Construction has started. {name} will be ready on {fmtDate(G.day + buildDays(cap))}.");
    }
    public static VenueResult buyVenue(Company c, Venue v)
    {
        if (v.owner != null) return new(false, $"{v.name} is owned by {(G.cos.TryGetValue(v.owner, out var o) ? o.name : "another promotion")} and isn't for sale.");
        double price = buyPrice(v);
        if (c.money < price) return new(false, $"{v.name} costs {money(price)}. You have {money(c.money)}.");
        c.money -= price; c.weekCost += price; v.owner = c.id; if (v.excl != null && v.excl != c.id) { v.excl = null; v.exclFee = 0; }
        foreach (var kv in G.vbook.Where(kv => kv.Value == v.id && !kv.Key.StartsWith(c.id + "-")).ToList()) G.vbook.Remove(kv.Key);
        news($"{c.shortName} has bought {v.name}.", c.id);
        return new(true, $"{v.name} is yours. No more hire fees there — just {money(venueUpkeep(v))} a week in upkeep.");
    }
    /// <summary>Bid for an exclusive booking contract. Rival promotions that would use the venue bid too.</summary>
    public static VenueResult bidExclusive(Company c, Venue v, double perYear, int years)
    {
        if (v.owner != null && v.owner != c.id) return new(false, "That venue is owned by another promotion.");
        if (v.excl != null && v.excl != c.id && v.exclUntil > G.day) return new(false, $"{G.cos[v.excl].shortName} has it locked up until {fmtDate(v.exclUntil, false)}.");
        if (perYear < exclBase(v)) return new(false, $"The venue won't consider less than {money(exclBase(v))} a year.");
        var rival = G.cos.Values.Where(o => o.id != c.id && o.home == v.region && power(o) >= 45 && o.money > exclBase(v) * 2)
            .Select(o => (o, bid: exclBase(v) * (0.6 + power(o) / 100) * rnd(0.9, 1.1))).OrderByDescending(x => x.bid).FirstOrDefault();
        if (rival.o != null && rival.bid > perYear) return new(false, $"{rival.o.shortName} outbid you (about {money(rival.bid)} a year).");
        v.excl = c.id; v.exclUntil = G.day + years * 364; v.exclFee = perYear;
        foreach (var kv in G.vbook.Where(kv => kv.Value == v.id && !kv.Key.StartsWith(c.id + "-")).ToList()) G.vbook.Remove(kv.Key);
        if (c.pop >= 20) news($"{c.shortName} has signed an exclusive deal with {v.name}.", c.id);
        return new(true, $"Done: only {c.shortName} can run {v.name} until {fmtDate(v.exclUntil, false)}. {money(perYear)} a year.");
    }
}
