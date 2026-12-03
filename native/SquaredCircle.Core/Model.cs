// Game state. Field names deliberately match the JavaScript engine so behaviour can be compared directly.
namespace SquaredCircle;

public class Show
{
    public string name = ""; public int dow; public int every = 1; public int off; public int lvl; public int cap; public int len = 120;
    public int brand; public bool own;
}
public class Ppv
{
    public int dow; public int every = 4; public int off; public int lvl; public int cap; public int len = 180;
    public List<string> names = new();
    public List<string> a = new(); // A-tier events (booked 6+ months ahead)
    public Dictionary<string, List<string>> byMonth = new();
}
public class Company
{
    public string id = "", name = "", shortName = "", color = "#888888", color2 = "#141414", home = "NA", @base = "", region = "", logo = "";
    public double money; public int prestige; public int target = 12; public bool ppa; public bool own;
    public Dictionary<string, double> rp = new(); public double pop;
    public List<Show> shows = new(); public Ppv ppv; public int dist;
    public Dictionary<string, int> intl = new();
    public List<double> ratings = new(); public double weekRev, weekCost;
    public Dictionary<string, Brand> brands; // brand split (key = brand number)
    // backstage & business (filled in as later systems are ported)
    public int trainer, creative, merch = 2; public double agentB, merchWk;
    public Dojo dojo; public string leader; public TvDeal deal; public double pop0 = -1;
    public Dictionary<string, double> led = new(); // running ledger by category ($K, + income, − costs)
}
public class Dojo { public string name = "", logo = "", g = "X"; public int q, fac, last; public List<DojoClass> hist = new(); }
public class DojoClass { public int y; public List<string> ids = new(), names = new(); }
public class TvDeal { public int lvl; public double mult = 1; public int until, minR, strikes, signed; public bool renewMail; }
public class RetInfo { public int day; public string co; public int age; public string why = "age"; public double peak; }
public class YStat { public int m, w, l, seg; public double rs, best, p0; }
public class Rel { public string a = "", b = "", l = ""; public int s; public bool m; }
public class Staff { public string id = "", name = "", nat = "", co = "FA", pic = ""; public int age, q, wk; public double sal; }
public class Sponsor { public string name = "", kind = "none", star; public double wk; public int len, minR, until, strikes, warnWk; }
public class Moty { public double r; public string t = "", ev = "", co = "", mt = ""; public int day, y; public List<List<string>> ids = new(); }
public class Award { public List<string> ids; public string n = "", co, detail; public bool player; }
public class Hof { public string n = "", id; public int y; public bool game, dead, icon; public int score; }
public class Dirt { public int day; public string kind = "", text = "", co; }
public class Brand { public string n = ""; public string logo = ""; }

public class Gimmick { public string name = ""; public double r = 45; public double fit; }
public class Record { public int w, l, d; }
public class Hist { public int d; public string e = "", t = ""; public double r; public string res = ""; }

public class Wrestler
{
    public string id = "", name = "", g = "M", nat = "", home = "NA", style = "A", align = "F", co = "FA", pic = "";
    public int age = 30;
    public List<string> alt = new();
    public Dictionary<string, int> a = new();
    public Dictionary<string, double> rp = new();
    public double pop;
    public bool occ, nw, gen, ppa;
    public Gimmick gim;
    public double mom, mor = 70, cond = 100; public int inj;
    public Record rec = new();
    public List<Hist> hist = new();
    public int last = -99;
    public double sal; public int wk;
    public string push = "MC";
    public string mgr;
    public int br; // brand
    public int rsp; // respect (locker-room leadership)
    public string @case; public int caseDay; // money-in-the-bank briefcase (title id)
    public int deb; // debut year
    public List<string> hon = new(); // tournament wins
    // careers
    public int ra; public int? retiring; public string retWhy; public RetInfo ret; public int? dead; public int comeback; public double peak;
    public YStat ys; public int dev, devY; public List<string> awards = new(); public string school, dojo; public int rookie; public int injNews = -999;
    // backstage
    public Dictionary<string, int> moc; public int lowWk; public double ms, msY;
    public int pot = -1; // potential overall, rolled on first development tick
}

public class Reign { public List<string> h = new(); public string n = ""; public int from; public int? to; public int def; }
public class Title
{
    public string id = "", co = "", name = "", div = "M", pic = "";
    public bool tag; public int size = 1; public int tier = 1; public double prestige = 50;
    public List<string> holder = new(); public int since; public List<Reign> reigns = new();
    public string contender; public int brand; public bool retired;
    public int designs = 1; public int? designDay; public double replicaWk; // belt designs: number launched, when the current one launched, replica sales this week ($K)
    public List<LinRow> lin; // historic lineage before the game started
}
public class LinRow { public string n = ""; public int from, to, def; }
public class Team { public string id = "", co = "", name = ""; public List<string> m = new(); }
public class Stable { public string id = "", co = "", name = "", logo = ""; public List<string> m = new(); }
public class Feud
{
    public string id = "", co = "", a = "", b = "";
    public double heat; public int start;
    public string payoff, payName, stip = "none", title, status; public int? payDay;
    public int spoil; public int? ended;
    public List<Beat> beats = new();
}
public class Beat { public int d; public string t = ""; public double r; }
public class FeudOfYear { public int y; public string a = "", b = "", an = "", bn = "", co = ""; public double s; }
public class Mail
{
    public string id = "", from = "", subj = "", body = ""; public int day; public bool read;
    public string go, wid; public int offer; public string region; public string done;
    public Sponsor spon; public string stay;
    public int tvrenew; public double? noise; public int tries; public List<string> pitch; public string payoff;
}
public class NewsItem { public int day; public string text = ""; public string co; }

/// <summary>A scheduled event (TV show, major event or live event).</summary>
public class Ev
{
    public string id = "", co = "", name = "", kind = "LIVE", region = "NA";
    public int day, cap, len, lvl, brand; public bool major;
    public string tour; // multi-city tour id
    public string venue; public string venueName = ""; public bool aTier;
    public double sc = 1;
    public Dictionary<string, int> stipsUsed = new();
}
public class CustomEvent
{
    public string id = "", co = "", name = "", kind = "LIVE", region = "NA", tour, tourName;
    public int day, cap, len = 120; public bool major, special;
    public string venue;
}

/// <summary>One segment of a show card: a match, promo or angle.</summary>
public class Segment
{
    public string type = "match"; // match | promo | angle
    public string mt = "singles", stip = "none", finish = "clean", title = "", kind, contender;
    public List<List<string>> sides = new();
    public int winner; public int time = 10;
    public string a = "", b = "";
    public bool big;
    public TRef tref; // tournament match
}
public class TRef { public string tid = "", mid = ""; public bool final; }
public class SegOut { public string desc = "", text = "", type = ""; public double r; public bool main, titleChange; public List<string> pbp = new(); public string crowd = ""; public List<string> ids = new(); public double stars = -1, starsBase = -1; public string starNote; }
public class Revenue { public double tv, gate, ppv, merch; }
public class Costs { public double prod, venue, talent, travel; }
public class ShowResult
{
    public string id = "", co = "", name = "", kind = "", region = "";
    public int day, lvl, cap, att; public double overall, fill, viewers, cost, profit;
    public List<SegOut> segs = new();
    public Dictionary<string, double> movers = new();
    public Revenue rev = new(); public Costs costs = new();
    public Dictionary<string, double> popBefore, popAfter;
    public List<string> sheet = new(), fans = new(); // dirt-sheet review and fan reaction
    public string verdict = "";
    public string venue = "";
}
public class FinRow { public int wk; public double rev, cost, bal, pay; }

public class GameState
{
    public int v = 10; public string world = ""; public int day; public string player = "", booker = "You";
    public Dictionary<string, Company> cos = new();
    public Dictionary<string, Wrestler> w = new();
    public Dictionary<string, Team> teams = new();
    public Dictionary<string, Title> titles = new();
    public Dictionary<string, Stable> stables = new();
    public List<Feud> feuds = new();
    public List<Mail> inbox = new();
    public List<NewsItem> news = new();
    public Dictionary<string, ShowResult> results = new();
    public Dictionary<string, List<Segment>> cards = new();
    public List<CustomEvent> custom = new();
    public List<FinRow> fin = new();
    public int nid = 1; public double board = 70; public bool over, owner; public double startMoney;
    public Dictionary<string, bool> offers = new();
    public Dictionary<string, Wrestler> ret = new(); // retired wrestlers (history)
    public List<FeudOfYear> fotY = new();
    public Dictionary<string, TDef> tdefs = new();
    public Dictionary<string, TInst> tinst = new();
    public Dictionary<string, int> pitched = new();
    public Dictionary<string, TourInfo> tours2 = new();
    public List<Rel> rel = new();
    public Dictionary<string, Staff> staff = new();
    public List<Sponsor> spons = new();
    public List<Moty> moty = new();
    public Dictionary<string, Dictionary<string, Award>> awards = new(); // year -> category -> winner
    public List<Hof> hof = new();
    public List<Dirt> dirt = new();
    public int awStart; public bool deaths = true;
    public string worldName = "";
    public string worldFile; // null = the built-in database
    public string start; // day 0 as yyyy-MM-dd
    public bool edited; // the world editor has been used in this game
    public Dictionary<string, Venue> venues = new();
    public Dictionary<string, string> vbook = new(); // event id → venue id
    public bool editorSession; // started from the start screen just to edit the database
}

/// <summary>A tournament definition (annual or one-off).</summary>
public class TDef
{
    public string id = "", co = "", name = "", kind = "bracket", div = "M", card = "", flag = "", pic = "", finalId;
    public bool tag, own; public int month = 1, prestige = 40, size, skip = -1;
    public List<THist> hist = new();
}
public class THist { public int y; public string w = ""; public List<string> ids = new(); }
/// <summary>A running (or finished) tournament.</summary>
public class TInst
{
    public string id = "", def = "", co = "", name = "", kind = "", finalId = "", finalName = "", status = "running";
    public bool tag; public int year, finalDay, start, n;
    public List<List<string>> entrants = new();
    public List<TMatch> matches = new();
    public List<List<string>> blocks; // league blocks: entrant keys ("id+id")
    public List<string> winner;
}
public class TMatch { public string id = "", round = ""; public List<List<string>> sides = new(); public bool done, final, offair; public int winner = -2; public int block = -1; public double r; }
public class Standing { public string key = ""; public int p, w, l, d; }
public class TourInfo { public string id = "", co = "", name = "", region = ""; public int start, n; }

/// <summary>A building shows can be held in. Rented per show unless the promotion owns it.</summary>
public class Venue
{
    public string id = "", name = "", region = "NA";
    public int cap; public double imp;
    public string owner;                 // promotion that owns it (no hire fee, weekly upkeep instead)
    public string excl; public int exclUntil; public double exclFee; // exclusive booking contract
    public int ready = int.MinValue;     // day construction finishes (venues being built)
    public bool generic, built;
}
