// Fixed tables: regions, business model, styles, push levels, match formats, stipulations, gimmicks, name pools.
namespace SquaredCircle;

public static class D
{
    public static readonly string[] RK = { "NA", "UK", "EU", "JP", "MX", "OZ" };
    public static readonly Dictionary<string, string> REGIONS = new()
    {
        ["NA"] = "North America", ["UK"] = "UK & Ireland", ["EU"] = "Europe", ["JP"] = "Japan", ["MX"] = "Mexico & Latin America", ["OZ"] = "Australia & NZ"
    };
    public static readonly Dictionary<string, double> MARKET = new() { ["NA"] = 1, ["UK"] = 0.32, ["EU"] = 0.35, ["JP"] = 0.45, ["MX"] = 0.28, ["OZ"] = 0.12 };
    public static readonly Dictionary<string, double> REGPRICE = new() { ["NA"] = 1, ["UK"] = 0.9, ["EU"] = 0.85, ["JP"] = 1, ["MX"] = 0.45, ["OZ"] = 0.9 };
    public static readonly Dictionary<string, double> REGATT = new() { ["NA"] = 1, ["UK"] = 0.75, ["EU"] = 0.65, ["JP"] = 0.55, ["MX"] = 0.8, ["OZ"] = 0.6 };
    // What broadcasters pay per viewer, relative to North America. Japanese and Mexican TV money is a small fraction of US rights fees.
    public static readonly Dictionary<string, double> TVMKT = new() { ["NA"] = 1, ["UK"] = 0.22, ["EU"] = 0.2, ["JP"] = 0.075, ["MX"] = 0.065, ["OZ"] = 0.07 };
    // Merchandise spending and wrestler wages relative to North America.
    public static readonly Dictionary<string, double> REGMERCH = new() { ["NA"] = 1, ["UK"] = 0.6, ["EU"] = 0.5, ["JP"] = 0.7, ["MX"] = 0.25, ["OZ"] = 0.5 };
    public static readonly Dictionary<string, double> REGWAGE = new() { ["NA"] = 1, ["UK"] = 0.55, ["EU"] = 0.5, ["JP"] = 0.8, ["MX"] = 0.35, ["OZ"] = 0.5 };
    // Big-show crowd multiplier: Japanese promotions run small halls week to week but draw huge crowds for their biggest nights.
    public static readonly Dictionary<string, double> MAJX = new() { ["NA"] = 2.2, ["UK"] = 2.2, ["EU"] = 2.2, ["JP"] = 3.5, ["MX"] = 2.4, ["OZ"] = 2.2 };

    // Venues: name, capacity, rent ($K)
    public static readonly (string name, int cap, double rent)[] VENUES =
    {
        ("Pub back room", 150, 0.15), ("Social club", 300, 0.4), ("Leisure centre", 600, 1.2), ("Town hall", 1200, 3.5), ("Concert venue", 2500, 9),
        ("Small arena", 5000, 25), ("Arena", 10000, 70), ("Large arena", 17000, 160), ("Stadium", 45000, 650), ("Mega stadium", 80000, 1400)
    };
    public static readonly double[] VPRICE = { 0.012, 0.015, 0.018, 0.022, 0.03, 0.045, 0.06, 0.075, 0.09, 0.11 };
    public static readonly string[] LVLS = { "None", "Own stream", "Streaming / regional", "National TV", "Major network", "Global streaming" };
    public static readonly string[] LVL = { "No broadcast", "Own streaming channel", "Streaming partner / regional TV", "National cable TV", "Major network", "Global streaming" };
    public static readonly double[] FEE = { 0, 0.25, 6, 700, 1250, 3000 };
    public static readonly double[] PROD = { 0.05, 0.2, 1.5, 25, 60, 120 }; // fixed part; bigger deals also cost 15% of the fee to produce
    public static readonly double[][] CEIL = { new double[] { 0, 0 }, new double[] { 38, 20 }, new double[] { 52, 30 }, new double[] { 74, 42 }, new double[] { 92, 56 }, new double[] { 100, 86 } };
    public static readonly double[][] CEIL_NONUS = { new double[] { 0, 0 }, new double[] { 42, 18 }, new double[] { 62, 26 }, new double[] { 86, 38 }, new double[] { 96, 56 }, new double[] { 100, 82 } };
    public static readonly double[] THRESH = { 0, 0, 20, 42, 66, 85 };
    public static readonly double[] OFFER_RATING = { 0, 0, 45, 58, 63, 67 };
    public static readonly string[] SIZES = { "Backyard", "Local", "Regional", "Cult", "National", "International", "Global" };
    public static readonly int[] SIZE_ROSTER = { 10, 14, 18, 22, 30, 50, 75 };

    public static readonly Dictionary<string, Dictionary<string, double>> AFF = new()
    {
        ["NA"] = new() { ["UK"] = 1, ["EU"] = 0.92, ["JP"] = 0.78, ["MX"] = 0.88, ["OZ"] = 0.95 },
        ["UK"] = new() { ["NA"] = 0.85, ["EU"] = 1, ["JP"] = 0.7, ["MX"] = 0.55, ["OZ"] = 0.9 },
        ["EU"] = new() { ["UK"] = 1, ["NA"] = 0.75, ["JP"] = 0.65, ["MX"] = 0.55, ["OZ"] = 0.7 },
        ["JP"] = new() { ["NA"] = 0.85, ["UK"] = 0.8, ["EU"] = 0.72, ["MX"] = 0.6, ["OZ"] = 0.65 },
        ["MX"] = new() { ["NA"] = 1, ["UK"] = 0.55, ["EU"] = 0.62, ["JP"] = 0.75, ["OZ"] = 0.5 },
        ["OZ"] = new() { ["NA"] = 0.8, ["UK"] = 0.85, ["EU"] = 0.6, ["JP"] = 0.55, ["MX"] = 0.45 }
    };

    // ----- attributes -----
    public static readonly (string key, string label)[] INRING = { ("brawl", "Brawling"), ("tech", "Technical"), ("aerial", "Aerial"), ("power", "Power"), ("psych", "Psychology"), ("safety", "Safety") };
    public static readonly (string key, string label)[] ENT = { ("char", "Charisma"), ("mic", "Microphone"), ("acting", "Acting"), ("look", "Look"), ("star", "Star Quality") };
    public static readonly (string key, string label)[] PHYS = { ("stamina", "Stamina"), ("tough", "Toughness"), ("athl", "Athleticism") };
    public static readonly string[] ALLATTR = INRING.Concat(ENT).Concat(PHYS).Select(x => x.key).ToArray();
    /// <summary>Attribute order used by world.json records.</summary>
    public static readonly string[] WA = { "brawl", "tech", "aerial", "power", "psych", "safety", "char", "mic", "acting", "look", "star", "stamina", "tough", "athl" };

    public static readonly Dictionary<string, (string name, Dictionary<string, int> bias)> STYLE = new()
    {
        ["B"] = ("Brawler", new() { ["brawl"] = 4, ["power"] = 1, ["tough"] = 2, ["aerial"] = -3, ["tech"] = -1 }),
        ["T"] = ("Technician", new() { ["tech"] = 5, ["psych"] = 2, ["aerial"] = -1, ["power"] = -2 }),
        ["H"] = ("High Flyer", new() { ["aerial"] = 6, ["athl"] = 3, ["tech"] = 1, ["power"] = -4, ["tough"] = -1 }),
        ["P"] = ("Powerhouse", new() { ["power"] = 6, ["brawl"] = 2, ["aerial"] = -5, ["tech"] = -2, ["tough"] = 2 }),
        ["E"] = ("Entertainer", new() { ["char"] = 4, ["mic"] = 4, ["acting"] = 3, ["tech"] = -3, ["aerial"] = -2 }),
        ["A"] = ("All-Rounder", new() { ["brawl"] = 1, ["tech"] = 1, ["aerial"] = 1, ["power"] = 1, ["psych"] = 1, ["athl"] = 1 }),
        ["L"] = ("Luchador", new() { ["aerial"] = 5, ["athl"] = 2, ["tech"] = 2, ["power"] = -3, ["mic"] = -2 }),
        ["S"] = ("Strong Style", new() { ["brawl"] = 3, ["tech"] = 3, ["tough"] = 3, ["psych"] = 1, ["aerial"] = -2 })
    };
    public static readonly Dictionary<string, string> ALIGN = new() { ["F"] = "Face", ["H"] = "Heel", ["T"] = "Tweener" };

    // ----- push (card position) -----
    public record PushDef(string label, double gain, double loss, double cap, double win);
    public static readonly Dictionary<string, PushDef> PUSH = new()
    {
        ["ME"] = new("Main Event", 1.3, 1.25, 30, 20),
        ["UM"] = new("Upper Midcard", 1.1, 1.05, 18, 10),
        ["MC"] = new("Midcard", 0.9, 0.85, 8, 0),
        ["LC"] = new("Lower Card", 0.65, 0.55, 0, -10),
        ["JB"] = new("Enhancement", 0.35, 0.25, -10, -25)
    };
    public static readonly string[] PUSHK = { "ME", "UM", "MC", "LC", "JB" };

    // ----- formats & stipulations -----
    public static readonly Dictionary<string, (string label, int[] shape)> MT = new()
    {
        ["singles"] = ("Singles", new[] { 1, 1 }), ["tag"] = ("Tag Team", new[] { 2, 2 }), ["triple"] = ("Triple Threat", new[] { 1, 1, 1 }),
        ["four"] = ("Fatal 4-Way", new[] { 1, 1, 1, 1 }), ["trios"] = ("Trios / Six-Man Tag", new[] { 3, 3 }), ["multi"] = ("Multi-Man", null),
        ["br"] = ("Battle Royal", null), ["rumble"] = ("Rumble", null), ["cashin"] = ("Briefcase Cash-in", new[] { 1, 1 })
    };
    public static readonly string[] MULTI = { "multi", "br", "rumble" };
    public record StipDef(string label, double bonus, double inj, string attr, bool noDQ);
    public static readonly Dictionary<string, StipDef> STIPS = new()
    {
        ["none"] = new("No stipulation", 0, 1, null, false), ["street"] = new("Street Fight", 3, 1.6, "brawl", true),
        ["hardcore"] = new("Hardcore / Deathmatch", 3, 1.9, "tough", true), ["ladder"] = new("Ladder Match", 4, 1.8, "aerial", true),
        ["cage"] = new("Steel Cage", 4, 1.5, "brawl", true), ["tables"] = new("Tables Match", 2, 1.4, "power", true),
        ["lms"] = new("Last Man Standing", 3, 1.5, "tough", true), ["iquit"] = new("I Quit", 3, 1.3, "psych", true),
        ["sub"] = new("Submission Match", 2, 1.1, "tech", true), ["iron"] = new("Iron Man / 2 out of 3 Falls", 2, 1.2, "stamina", false),
        ["lumber"] = new("Lumberjack", 1, 1.1, null, false)
    };
    public static readonly Dictionary<string, (string label, double mod)> FINISH = new()
    {
        ["clean"] = ("Clean finish", 0), ["sub"] = ("Submission", 1), ["cheat"] = ("Cheating heel win", -1), ["dq"] = ("Disqualification", -7),
        ["co"] = ("Count-out", -8), ["int"] = ("Interference", -3), ["dusty"] = ("Dusty finish (decision reversed)", -4), ["nc"] = ("No contest", -10)
    };
    public static readonly Dictionary<string, string> ANGLES = new() { ["attack"] = "Attack", ["betrayal"] = "Betrayal (turn)", ["challenge"] = "Challenge for the next big show", ["contract"] = "Contract signing" };

    // ----- gimmicks: attributes that make it work, alignment it suits -----
    public static readonly Dictionary<string, (string[] attrs, string align)> GIMMICKS = new()
    {
        ["Monster"] = (new[] { "power", "brawl", "look" }, "H"), ["Fighting Champion"] = (new[] { "tech", "psych", "star" }, "F"),
        ["Underdog"] = (new[] { "aerial", "char", "stamina" }, "F"), ["Cocky Heel"] = (new[] { "mic", "char", "acting" }, "H"),
        ["Comedy Act"] = (new[] { "acting", "char", "mic" }, null), ["Bad Ass"] = (new[] { "brawl", "char", "tough" }, null),
        ["Legitimate Athlete"] = (new[] { "tech", "power", "athl" }, null), ["Daredevil"] = (new[] { "aerial", "athl", "tough" }, "F"),
        ["Técnico"] = (new[] { "aerial", "char", "athl" }, "F"), ["Rudo"] = (new[] { "brawl", "mic", "acting" }, "H"),
        ["Strong Style Warrior"] = (new[] { "brawl", "tech", "tough" }, null), ["Legend"] = (new[] { "psych", "star", "char" }, null),
        ["Rock Star"] = (new[] { "char", "look", "mic" }, null), ["Authority Figure"] = (new[] { "mic", "acting", "star" }, "H"),
        ["Cult Leader"] = (new[] { "acting", "mic", "char" }, "H"), ["Hardcore Extremist"] = (new[] { "tough", "brawl", "char" }, null),
        ["Showoff"] = (new[] { "athl", "char", "look" }, "H"), ["Enforcer"] = (new[] { "power", "tough", "brawl" }, null),
        ["Young Lion"] = (new[] { "tech", "stamina", "tough" }, "F"), ["Idol"] = (new[] { "look", "char", "star" }, "F"),
        ["Manager"] = (new[] { "mic", "char", "acting" }, null)
    };
    public static readonly (string pattern, string gim)[] GIM_ALIAS =
    {
        ("rudo", "Rudo"), ("t[ée]cnico", "Técnico"), ("monster|beast|giant", "Monster"), ("comed|clown|fun ", "Comedy Act"), ("cocky|arrogant|scoundrel", "Cocky Heel"),
        ("legend|veteran", "Legend"), ("martial|shoot|legitimate", "Legitimate Athlete"), ("extrem|hardcore|deathmatch|crazy", "Hardcore Extremist"),
        ("underdog", "Underdog"), ("young lion|rookie", "Young Lion"), ("idol", "Idol"), ("bad ass", "Bad Ass"), ("daredevil|thrill|highlight", "Daredevil"),
        ("evil|cult|dark", "Cult Leader"), ("rock|punk", "Rock Star")
    };

    // ----- names for generated prospects -----
    public record NamePool(string[] m, string[] f, string[] l, string[] n);
    public static readonly Dictionary<string, NamePool> NAMEPOOL = new()
    {
        ["UK"] = new(new[] { "Jack", "Harry", "Callum", "Rhys", "Connor", "Lewis", "Kieran", "Ollie", "Finn", "Declan", "Ewan", "Jamie", "Liam", "Tom" }, new[] { "Ellie", "Freya", "Chloe", "Amber", "Niamh", "Isla", "Megan", "Lily", "Erin", "Cara" }, new[] { "Walsh", "Hughes", "Kennedy", "Fletcher", "Murphy", "Bennett", "Doyle", "Shaw", "Barker", "Holt", "McKenzie", "Byrne", "Rowe", "Ashdown", "Kerr", "Lowe" }, new[] { "ENG", "ENG", "ENG", "SCO", "WAL", "IRL", "IRL" }),
        ["EU"] = new(new[] { "Lukas", "Jonas", "Matteo", "Hugo", "Mikael", "Stefan", "Lars", "Pavel", "Luca", "Emil" }, new[] { "Lena", "Clara", "Elin", "Sofia", "Nora", "Mila", "Ines" }, new[] { "Brandt", "Novak", "Keller", "Moreau", "Lindqvist", "Rossi", "Weber", "Kowalski", "Dumont", "Varga" }, new[] { "GER", "GER", "FRA", "ITA", "ESP", "NED", "SWE", "POL", "AUT" }),
        ["JP"] = new(new[] { "Daiki", "Ryota", "Shun", "Yuto", "Haruki", "Sota", "Takumi", "Kaito", "Ren", "Hayato" }, new[] { "Yuka", "Rin", "Mio", "Aoi", "Hina", "Saki", "Kana", "Natsu" }, new[] { "Mori", "Fujii", "Ishida", "Kondo", "Ogawa", "Sakamoto", "Murata", "Hayashi", "Kudo", "Endo" }, new[] { "JPN" }),
        ["MX"] = new(new[] { "Halcón", "Relámpago", "Cometa", "Jaguar", "Tiburón", "Espectro", "Centella", "Escorpión", "Lince", "Coyote", "Cuervo", "Trueno" }, new[] { "Estrella", "Luna", "Gema", "Pantera", "Aurora", "Brisa" }, new[] { "Negro", "Plateado", "Infernal", "Jr.", "de Oro", "Salvaje", "Azul", "Dorado", "Celestial" }, new[] { "MEX", "MEX", "MEX", "PUR", "CHI", "PER" }),
        ["OZ"] = new(new[] { "Lachlan", "Mitch", "Brodie", "Riley", "Hamish", "Cooper", "Tane", "Nikau", "Jordie", "Kale" }, new[] { "Tahlia", "Ruby", "Maia", "Jess", "Sienna", "Aroha" }, new[] { "Murray", "Kelly", "Walker", "Fraser", "Te Ao", "Parata", "Nguyen", "Bailey", "Hollis", "Ngata" }, new[] { "AUS", "AUS", "AUS", "NZL" }),
    };
    public static readonly string[] FIRST = { "Jake", "Marcus", "Ty", "Dante", "Rio", "Kai", "Brandon", "Cole", "Nico", "Ezra", "Malik", "Jordan", "Liam", "Tyson", "Hiro", "Kenta", "Diego", "Mateo", "Felix", "Owen", "Ash", "Viktor", "Cruz", "Remy" };
    public static readonly string[] FIRSTF = { "Nova", "Skyler", "Jade", "Mila", "Raven", "Lexi", "Aria", "Sasha", "Kira", "Zoe", "Luna", "Tia", "Maya", "Dahlia", "Rina", "Vera" };
    public static readonly string[] LAST = { "Steele", "Cross", "Vance", "Ryder", "Blaze", "Knox", "Hale", "Rivers", "Sterling", "Stone", "Wolfe", "Kane", "Drake", "Frost", "Reyes", "Nakamoto", "Price", "Valor", "Locke", "Mercer", "Graves", "Hunter", "Quinn", "Sato" };

    public static string NatRegion(string n) => n switch
    {
        "USA" or "CAN" or "PUR" or "IND" or "DOM" or "GUM" or "NGA" or "GHA" or "SEN" => "NA",
        "AUS" or "NZL" or "TGA" => "OZ",
        "RSA" or "ENG" or "SCO" or "WAL" or "IRL" or "NIR" => "UK",
        "BRA" or "MEX" or "CHI" or "PER" or "ARG" => "MX",
        "CHN" or "KOR" or "HKG" or "PHI" or "MAS" or "JPN" => "JP",
        _ => "EU"
    };
}
