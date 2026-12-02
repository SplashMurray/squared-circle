// Match commentary (key moments of each segment), crowd reaction, and the post-show dirt-sheet review and fan reaction.
using static SquaredCircle.U;
using static SquaredCircle.D;

namespace SquaredCircle;

public static partial class Sim
{
    static readonly Dictionary<string, string[]> SPOTS = new()
    {
        ["B"] = new[] { "{a} and {b} brawled up the ramp and into the crowd", "{a} rocked {b} with a flurry of right hands in the corner", "{a} sent {b} hard into the steel steps", "{a} and {b} slugged it out in the middle of the ring" },
        ["H"] = new[] { "{a} wiped out {b} with a springboard moonsault to the floor", "{a} hit a picture-perfect shooting star press for a near fall", "{a} flew over the top rope with a suicide dive", "{a} countered with a hurricanrana off the top" },
        ["T"] = new[] { "{a} and {b} traded holds in a crisp chain-wrestling sequence", "{a} worked over {b}'s arm methodically", "{a} reversed a cradle into a bridging suplex for two", "{a} locked {b} in a tight submission, but {b} reached the ropes" },
        ["P"] = new[] { "{a} hoisted {b} up for a stalling vertical suplex", "{a} flattened {b} with a running powerslam", "{a} threw {b} clean across the ring", "{a} planted {b} with a sit-out powerbomb for a near fall" },
        ["A"] = new[] { "{a} hit a sharp dropkick and a running knee", "{a} and {b} countered each other's finishers back and forth", "{a} went up top for a crossbody", "{a} rolled through into a quick roll-up for two" },
        ["E"] = new[] { "{a} played to the crowd before a cheap shot on {b}", "{a} posed on the turnbuckle and the crowd ate it up", "{a} mocked {b}'s taunt and paid for it", "{a} took a big bump that had the fans on their feet" },
        ["L"] = new[] { "{a} flew with a tope con hilo over the top rope", "{a} spun {b} into a tilt-a-whirl headscissors", "{a} hit a springboard arm drag that popped the crowd", "{a} came off the top with a corkscrew senton" },
        ["S"] = new[] { "{a} and {b} traded stiff forearms in the centre of the ring", "{a} drilled {b} with a brainbuster on the apron", "{a} kicked {b} hard in the chest", "{a} and {b} exchanged headbutts as the crowd chanted along" }
    };
    static readonly Dictionary<string, string[]> STIP_SPOTS = new()
    {
        ["ladder"] = new[] { "{a} sent {b} crashing through a ladder bridged between the ring and the barricade", "{a} and {b} fought at the top of the ladder with the prize inches away" },
        ["cage"] = new[] { "{a} rammed {b}'s face into the steel", "{b} nearly climbed out over the top of the cage before {a} dragged them back down" },
        ["street"] = new[] { "{a} broke a kendo stick over {b}'s back", "{a} and {b} fought through the crowd with whatever they could grab" },
        ["hardcore"] = new[] { "{a} brought a table and a bag of thumbtacks into the ring", "{a} cracked {b} with a steel chair" },
        ["tables"] = new[] { "{a} set up a table, but {b} fought out of the powerbomb", "{a} nearly put {b} through the announce table" },
        ["lms"] = new[] { "{b} beat the referee's count at nine", "{a} drove {b} through the timekeeper's area and {b} only just answered the count" },
        ["iquit"] = new[] { "{a} wrenched on a submission and screamed at {b} to say it", "{b} refused to quit despite a chair to the injured arm" },
        ["sub"] = new[] { "{a} trapped {b} in a submission in the centre of the ring", "{b} reached the ropes just in time" },
        ["iron"] = new[] { "{a} went up a fall early before {b} levelled the score", "with five minutes left the falls were tied" },
        ["lumberjack"] = new[] { "the lumberjacks threw {b} back in the ring after a dive", "a brawl broke out among the lumberjacks on the outside" }
    };
    static readonly Dictionary<string, string[]> FINISHERS = new()
    {
        ["B"] = new[] { "a lariat", "a running knee", "a piledriver" }, ["H"] = new[] { "a 450 splash", "a shooting star press", "a frog splash" },
        ["T"] = new[] { "a bridging German suplex", "a crossface", "a crucifix bomb" }, ["P"] = new[] { "a powerbomb", "a spinebuster", "a chokeslam" },
        ["A"] = new[] { "a running knee", "a jumping cutter", "a superkick" }, ["E"] = new[] { "their signature finisher", "a stunner", "a running neckbreaker" },
        ["L"] = new[] { "a springboard cutter", "a la mística", "a top-rope senton" }, ["S"] = new[] { "a brainbuster", "a lariat", "a GTS" }
    };
    static string Fill(string t, string a, string b) => t.Replace("{a}", a).Replace("{b}", b);
    static string StyleOf(Wrestler w) => w != null && SPOTS.ContainsKey(w.style) ? w.style : "A";

    // ---------- dirt-sheet star ratings (a view of the 0–100 rating in quarter stars) ----------
    public static double starsOf(double r) => Math.Round(clamp(r, 0, 100) / 20 * 4) / 4;
    public static string starStr(double s)
    {
        if (s < 0) return "";
        if (s < 0.25) return "DUD";
        int f = (int)Math.Floor(s); double fr = s - f;
        return new string('★', f) + (fr >= 0.74 ? "¾" : fr >= 0.49 ? "½" : fr >= 0.24 ? "¼" : "");
    }
    static bool bigDome(Ev ev) => ev.venueName == "Tokyo Dome" || (string.IsNullOrEmpty(ev.venueName) && ev.region == "JP" && ev.name.Contains("Wrestle Kingdom", StringComparison.OrdinalIgnoreCase));
    static void rateStars(Segment s, Ev ev, SegOut o)
    {
        if (s.type != "match") return;
        o.starsBase = o.stars = starsOf(o.r);
        if (o.starsBase >= 5 && bigDome(ev)) { o.stars = 6; o.starNote = "Tokyo Dome: +1 ★"; }
        else if (o.starsBase == 4.75 && !bigDome(ev) && rand() < 0.35) { o.starsBase = 5; o.starNote = "No Tokyo Dome: −¼ ★"; }
    }
    /// <summary>"★★★★¾", or with a note: "★★★★★ + Tokyo Dome: +1 ★ = ★★★★★★".</summary>
    public static string starLine(SegOut o) => o.stars < 0 ? "" : o.starNote == null ? starStr(o.stars) : $"{starStr(o.starsBase)} {(o.starNote.StartsWith("No") ? "−" : "+")} {o.starNote} = {starStr(o.stars)}";

    public static string crowdWord(double r) => r >= 85 ? "Electric" : r >= 72 ? "Hot" : r >= 58 ? "Warm" : r >= 45 ? "Mild" : r >= 32 ? "Quiet" : "Dead";

    /// <summary>Adds the key moments of a segment (o.pbp) and the crowd reaction (o.crowd). Runs after the segment has been applied.</summary>
    static void commentate(Segment s, double r, Ev ev, SegOut o, List<string> holdersBefore, List<string> injured, int idx, int count, double fill)
    {
        var L = o.pbp; o.ids = segIds(s);
        string chant = r >= 88 ? "“This is awesome!” chants rang out." : r >= 80 ? "The fans were on their feet at the end." : r < 30 ? "“Boring!” chants broke out." : r < 42 ? "The crowd sat on their hands." : null;
        if (s.type == "promo")
        {
            var w = W(s.a); var t = W(s.b);
            L.Add(w.pop >= 70 ? $"Huge reaction as {w.name} made their way out." : $"{w.name} came out to address the crowd.");
            L.Add(w.a["mic"] >= 15 ? $"{w.name} owned the microphone{(t != null ? $", cutting {t.name} down to size" : "")}." : w.a["mic"] <= 8 ? $"{w.name} stumbled over a few lines." : $"{w.name} laid out the plan{(t != null ? $" for {t.name}" : "")}.");
            if (t != null && rand() < 0.5) L.Add($"{t.name} interrupted, and the two had to be kept apart.");
            if (mgrOf(w) is Wrestler m) L.Add($"{m.name} did most of the talking.");
        }
        else if (s.type == "angle")
        {
            var a = W(s.a); var b = W(s.b);
            switch (s.kind)
            {
                case "betrayal": L.Add($"{a.name} and {b.name} looked united — until {a.name} struck."); L.Add($"{a.name} left {b.name} lying and stood over them as the boos rained down."); break;
                case "challenge": L.Add($"{a.name} called out {b.name}."); L.Add($"{b.name} accepted, face to face in the ring."); break;
                case "contract": L.Add($"The table was set up in the ring for {a.name} and {b.name}."); L.Add(r >= 65 ? "Both signed — and the table went flying as a brawl broke out." : "Both signed, with a few words exchanged."); break;
                default: L.Add($"{a.name} ambushed {b.name} from behind."); L.Add(r >= 70 ? $"Security had to pull {a.name} off." : $"{a.name} stood tall as {b.name} was helped to the back."); break;
            }
        }
        else if (MULTI.Contains(s.mt))
        {
            var all = s.sides.Select(names).ToList();
            L.Add($"{all.Count} {(s.mt == "rumble" ? "entrants in the rumble" : "competitors in the match")}{(s.stip == "ladder" ? " fighting to pull down the prize" : "")}.");
            var order = all.Where((_, i) => i != s.winner).OrderBy(_ => rand()).ToList();
            if (order.Count > 0) L.Add($"Early eliminations: {string.Join(", ", order.Take(Math.Min(3, order.Count)))}.");
            var big = order.Skip(3).OrderByDescending(n => n.Length % 7).Take(2).ToList();
            if (big.Count > 0 && s.winner >= 0) L.Add($"{big[0]} survived a long stretch before {names(s.sides[s.winner])} got rid of them.");
            if (s.winner >= 0)
            {
                var fin = order.LastOrDefault();
                L.Add(s.stip == "ladder" ? $"{names(s.sides[s.winner])} climbed the ladder and pulled down the prize." : $"Final two: {names(s.sides[s.winner])} and {fin}. {names(s.sides[s.winner])} came out on top.");
            }
        }
        else
        {
            var A = s.sides.Count > 0 ? s.sides[0] : new(); var Bs = s.sides.Count > 1 ? s.sides[1] : new();
            var a = W(A.FirstOrDefault()); var b = W(Bs.FirstOrDefault());
            string an = names(A), bn = names(Bs);
            var T = !string.IsNullOrEmpty(s.title) && G.titles.TryGetValue(s.title, out var tt) ? tt : null;
            // opening
            double hot = maxHeat(segIds(s));
            if (T != null) L.Add($"The {T.name} on the line{(holdersBefore != null && holdersBefore.Count > 0 ? $", with {names(holdersBefore)} defending" : "")}.");
            if (hot >= 60) L.Add($"No waiting: {an} and {bn} went at it before the bell.");
            else if ((a?.pop ?? 0) >= 75 && (b?.pop ?? 0) >= 75) L.Add(pick(new[] { "Big-match feel, with duelling chants from the start.", $"A huge ovation for {an} and a loud response for {bn} too.", "The crowd was split down the middle before the bell." }));
            else if (a != null && b != null && Math.Abs(a.pop - b.pop) >= 25) L.Add($"The crowd was firmly behind {(a.pop > b.pop ? an : bn)}.");
            else if (rand() < 0.4) L.Add(pick(new[] { "A feeling-out start, both looking for an opening.", $"{an} came out fast and took control early.", $"{bn} jumped {an} during the entrance." }));
            // the work
            int nSpots = r >= 80 ? 3 : r >= 60 ? 2 : 1;
            var used = new HashSet<string>();
            for (int k = 0; k < nSpots; k++)
            {
                bool fromA = k % 2 == 0; var w = fromA ? a : b; var other = fromA ? b : a;
                if (w == null || other == null) break;
                var pool = SPOTS[StyleOf(w)].Where(x => !used.Contains(x)).ToList(); if (pool.Count == 0) break;
                var line = pick(pool); used.Add(line); L.Add(Fill(line, w.name, other.name) + ".");
            }
            if (s.stip != "none" && STIP_SPOTS.TryGetValue(s.stip, out var ss) && a != null && b != null) L.Add(Fill(pick(ss), a.name, b.name) + ".");
            if (s.mt is "tag" or "trios" && A.Count > 1) L.Add(r >= 65 ? "A hot tag sparked a wild finishing stretch with everyone in the ring." : "Quick tags kept the pace up.");
            // near falls
            if (r >= 78 && a != null && b != null) L.Add($"{(rand() < 0.5 ? a.name : b.name)} kicked out at two and nine-tenths — the crowd couldn't believe it.");
            else if (r >= 64 && a != null) L.Add("A couple of convincing near falls down the stretch.");
            // finish
            var win = s.winner >= 0 && s.winner < s.sides.Count ? s.sides[s.winner] : null; var lose = win == null ? null : s.sides.Where((_, i) => i != s.winner).SelectMany(x => x).ToList();
            var ww = win != null ? W(win[0]) : null; var lw = lose != null && lose.Count > 0 ? W(lose[0]) : null;
            var mgr = ww != null ? mgrOf(ww) : null;
            string winName = win != null ? names(win) : "", loseName = lose != null ? names(lose) : "";
            switch (s.finish)
            {
                case "cheat": L.Add(mgr != null ? $"{mgr.name} distracted the referee, and {winName} took full advantage with feet on the ropes." : $"{winName} grabbed a handful of tights to steal the pin."); break;
                case "int":
                    var outsider = G.w.Values.Where(x => inRoster(x, ev.co) && !segIds(s).Contains(x.id) && x.align == ww?.align && x.inj <= 0).OrderByDescending(x => x.pop).Skip(rint(0, 6)).FirstOrDefault();
                    L.Add(outsider != null ? $"{outsider.name} ran in and blindsided {loseName}, leaving {winName} to finish the job." : $"A masked attacker hit the ring and cost {loseName} the match."); break;
                case "dq": L.Add($"{loseName} snapped and grabbed a chair — the referee called for the bell. {winName} wins by disqualification."); break;
                case "co": L.Add($"The fight spilled outside and {loseName} couldn't beat the count."); break;
                case "nc": L.Add("Both locker rooms emptied and the referee threw the match out. No contest."); break;
                case "dusty":
                    L.Add($"{loseName} hit {(lw != null ? pick(FINISHERS[StyleOf(lw)]) : "the finisher")} and got the three — {(T != null ? "new champion?" : "or so it seemed.")}");
                    L.Add($"A second referee ran down: the first had been knocked out earlier. The decision was reversed and {winName} {(T != null ? "keeps the title" : "is the winner")}. The fans were furious."); break;
                case "sub": L.Add($"{winName} locked in the submission and {loseName} tapped out."); break;
                default:
                    if (win != null) L.Add(s.stip == "ladder" ? $"{winName} climbed to the top and pulled it down." : s.stip == "lms" ? $"{winName} put {loseName} away and the ten count was academic." : s.stip == "iquit" ? $"{loseName} finally said “I quit”." : $"{winName} hit {(ww != null ? pick(FINISHERS[StyleOf(ww)]) : "the finisher")} for the three count.");
                    else L.Add("Time ran out with neither able to get the win."); break;
            }
            if (o.titleChange && T != null) L.Add($"NEW CHAMPION! {names(T.holder)} {(T.holder.Count > 1 ? "are" : "is")} the {T.name} holder{(T.holder.Count > 1 ? "s" : "")}.");
            if (s.mt == "cashin") L.Insert(0, $"{winName} cashed in the briefcase on the spot!");
            if (s.tref != null && G.tinst.TryGetValue(s.tref.tid, out var ti) && s.tref.final && ti.winner != null) L.Add($"{names(ti.winner)} wins the {ti.name}!");
        }
        foreach (var i in injured) L.Add($"Worrying moment: {wn(i)} was helped to the back by the medical team.");
        if (chant != null) L.Add(chant);
        o.crowd = crowdWord(r) + (fill < 0.4 && idx == 0 ? " (sparse house)" : "");
    }

    /// <summary>After the show: a dirt-sheet style review and a fan reaction round-up.</summary>
    static void reviewShow(ShowResult res, Ev ev, List<Segment> segs)
    {
        var c = G.cos[res.co]; var S = res.sheet; var F = res.fans;
        double ov = res.overall;
        res.verdict = ov >= 85 ? "Must-see" : ov >= 75 ? "Thumbs up" : ov >= 62 ? "Solid" : ov >= 48 ? "Mixed" : ov >= 35 ? "Thumbs down" : "Disaster";
        var matches = res.segs.Where(x => x.type == "match").ToList();
        var best = res.segs.OrderByDescending(x => x.r).FirstOrDefault(); var worst = res.segs.OrderBy(x => x.r).FirstOrDefault();
        string sheetName = pick(new[] { "The Observer", "PWInsider", "Fightful Select", "The Torch", "Cageside", "Voices of Wrestling" });
        S.Add($"{sheetName}: “{res.verdict}.” {evLabel(c, res.name)} scored {f0(ov)} ({grade(ov)}).");
        if (best != null) S.Add($"Best of the night: {best.desc} ({(best.stars >= 0 ? starStr(best.stars) : f0(best.r))}){(best.r >= 88 ? " — a match of the year contender" : "")}.");
        if (worst != null && res.segs.Count >= 3 && worst.r < ov - 15) S.Add($"Low point: {worst.desc} ({(worst.stars >= 0 ? starStr(worst.stars) : f0(worst.r))}).");
        var rated = res.segs.Where(x => x.stars >= 0).ToList();
        if (rated.Count > 0) { S.Add("Star ratings:"); foreach (var x in rated) S.Add($"   {x.desc} — {starLine(x)}"); }
        var main = res.segs.LastOrDefault();
        if (main != null && main.r < ov - 8) S.Add("The main event didn't live up to its spot on the card.");
        else if (main != null && main.r >= 80) S.Add("The main event delivered.");
        int used = segs.Sum(x => x.time);
        if (used < ev.len * 0.55) S.Add("The show felt thin — barely enough on the card to fill the time.");
        if (matches.Any(x => x.text.Contains("disqualification") || x.text.Contains("count-out") || x.text.Contains("reversed"))) S.Add("Some grumbling backstage about too many non-finishes.");
        if (res.segs.Any(x => x.titleChange)) S.Add($"Title change{(res.segs.Count(x => x.titleChange) > 1 ? "s" : "")} made news: {string.Join("; ", res.segs.Where(x => x.titleChange).Select(x => x.desc))}.");
        string at = res.venue != "" ? res.venue : "the building";
        if (res.fill >= 0.98) S.Add($"A sell-out: {res.att:N0} packed into {at}.");
        else if (res.fill < 0.45) S.Add($"Only {res.att:N0} fans in {(res.venue != "" ? res.venue + ", " : "")}a {res.cap:N0}-seat venue. The empty seats were noticeable.");
        else S.Add($"{res.att:N0} fans at {at} ({f0(res.fill * 100)}% full).");
        if (res.viewers > 0) S.Add($"Viewership estimated around {res.viewers:0.00} million.");
        var rumour = G.dirt.FirstOrDefault(d => d.co == res.co && G.day - d.day <= 14 && d.kind is "backstage" or "contract");
        if (rumour != null) S.Add("Also: " + rumour.text);

        // fans
        string mood = ov >= 80 ? "loved it" : ov >= 65 ? "were happy" : ov >= 50 ? "were split" : "weren't impressed";
        F.Add($"Fans {mood}: {(ov >= 65 ? "positive" : ov >= 50 ? "mixed" : "negative")} reaction online.");
        var star = res.movers.OrderByDescending(m => m.Value).FirstOrDefault();
        if (star.Key != null && star.Value > 0.2) F.Add($"{wn(star.Key)} was trending afterwards.");
        if (best != null && best.r >= 80) F.Add($"“{best.desc}” is the clip everyone's sharing.");
        if (res.segs.Any(x => x.text.Contains("reversed"))) F.Add("The reversed decision has fans furious — and talking.");
        if (res.segs.Any(x => x.text.Contains("turned on"))) F.Add("Shock at the betrayal is all over social media.");
        if (worst != null && worst.r < 35) F.Add($"Plenty of complaints about {worst.desc}.");
        if (res.fill < 0.45) F.Add("Some fans asked why the company is running such a big building.");
    }
}
