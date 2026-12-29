using System;
using System.Collections.Generic;

namespace Motel
{
    [Serializable] public class Loan { public int left, day; }
    [Serializable] public class Tx { public double t; public int n; public string cat, label; }
    [Serializable] public class DayRec { public int d, inc, outc, money; public double occ, rep; public Dictionary<string, int> cats; }
    [Serializable] public class MonthRec { public int m, inc, outc; public double occ; }
    [Serializable] public class Review { public double t; public string name, prof, txt; public int stars; }
    [Serializable]
    public class Room
    {
        public string id, type, floor = "plancher", wall = "blanc"; public bool open, rad = true, radOk = true, plumb = true, light; public Dictionary<string, double> d = new Dictionary<string, double>();
        public List<FurnItem> furn = new List<FurnItem>(); public double temp = 20, set = 21, wear; public int guest;
    }
    [Serializable] public class Project { public string k; public double end; public bool done; }
    [Serializable]
    public class Resa
    {
        public int id, party, nights, budget, look, d0, d1, price; public string name, sex, prof, room, type, src, st; public bool paid; public double at, exp;
    }
    [Serializable] public class MoodLog { public string w; public double v; }
    [Serializable] public class Req { public string k; public double exp; }
    [Serializable] public class Act { public string k, recipe, sid; public double until, dur; public Pt at; public bool hasAt, inroom, arr, away, ok, done; public int table = -1; }
    [Serializable] public class CarPath { public double[] xs, zs, seg; public double len; }
    [Serializable] public class Car { public double u, x, z, ry = double.NaN; public CarPath path; public string st; public int col; }
    /// <summary>Tout ce qui marche dans le motel : clients et employés.</summary>
    [Serializable]
    public class Walker { public int id; public string name, sex; public int look; public double x, z, ry, gx, gz; public bool goal, mv; [NonSerialized] public List<Pt> path; [NonSerialized] public int pi; }
    [Serializable]
    public class Guest : Walker
    {
        public int res, party, budget, spot, side, extra, qi = -1, mug = -1, chat = -1; public string prof, room, st, q, why; public double sat = 68, faim, fun, wait, nreq, qt, @out, tacc; public bool compl, first, ext, exc; public List<MoodLog> log = new List<MoodLog>(); public Req req; public Act act; public Car car;
    }
    [Serializable] public class Job { public string key, k, room, c; public int g, v, crate, food; public double x, z, t; }
    [Serializable] public class Cand { public string role, name, sex; public int lv, look, wage; }
    [Serializable] public class Staff : Walker { public string role, st = "off", hold, plate; public int lv, wage, shift; public double xp, fat, p; public bool on = true; public Job job; }
    [Serializable] public class Order { public int id; public Dictionary<string, int> cart; public double eta, u, w; public string st; public bool late, done; }
    [Serializable] public class Crate { public int id; public string k; public double x, y, z; }
    [Serializable] public class Veh { public int id; public string k; public double x, z, ry, fuel, hp = 100; public Dictionary<string, int> cargo = new Dictionary<string, int>(); }
    [Serializable] public class NextW { public string k; public double h; }
    [Serializable] public class WeatherS { public string k; public double until; public List<NextW> next = new List<NextW>(); }
    [Serializable] public class MenuItem { public bool on = true; public int price; }
    [Serializable] public class Food { public int id, g, q, table, by, by2; public string k, st; public double t, end; }
    [Serializable] public class PowerS { public bool gen; public double cut, kwh, water, tank = 20, wood; }
    [Serializable] public class Msg { public int id, res, compl, req; public double t; public string from, text; public bool read; }
    [Serializable] public class EventS { public string k, t; public double dem = 1, at; public int d0, d1; public bool fired; }
    [Serializable] public class Goal { public string k, t; public double n, s; public int r, end; public bool done; }
    [Serializable] public class Carry { public string t, k; public int food; }
    [Serializable] public class PlayerS { public double x, z, ry; public Carry carry; public bool fp; }

    /// <summary>État complet d'une partie. Aucune référence à Unity : il s'enregistre tel quel en JSON.</summary>
    [Serializable]
    public class Etat
    {
        public const int Version = 1;
        public int v = Version, seed, nextId = 10, story, tut; public double t = 8 * 60, rep = 2; public int money = 8500; public Loan loan; public string gid;
        public List<Tx> tx = new List<Tx>(); public Dictionary<string, int> today = new Dictionary<string, int>(); public List<DayRec> days = new List<DayRec>(); public List<MonthRec> months = new List<MonthRec>(); public List<Review> reviews = new List<Review>();
        public Dictionary<string, int> prices = new Dictionary<string, int>(Db.Prices0); public bool auto = true; public Dictionary<string, Room> rooms = new Dictionary<string, Room>(); public List<FurnItem> furn = new List<FurnItem>(); public HashSet<string> built = new HashSet<string>(); public List<Project> projects = new List<Project>();
        public List<Resa> res = new List<Resa>(); public List<Guest> guests = new List<Guest>(); public List<Staff> staff = new List<Staff>(); public List<Cand> pool = new List<Cand>(); public Dictionary<string, int> stock = new Dictionary<string, int>(); public List<Order> orders = new List<Order>(); public List<Crate> crates = new List<Crate>(); public List<Veh> veh = new List<Veh>();
        public WeatherS weather = new WeatherS { k = "clair", until = 26 * 60 }; public double[] snow = new double[Plan.SnowNx * Plan.SnowNz]; public Dictionary<string, MenuItem> menu = new Dictionary<string, MenuItem>(); public List<Food> food = new List<Food>(); public PowerS power = new PowerS(); public List<Msg> msgs = new List<Msg>(); public EventS ev;
        public Goal daily, weekly; public Dictionary<string, double> ach = new Dictionary<string, double>(), st = new Dictionary<string, double>(), flags = new Dictionary<string, double>(); public HashSet<string> found = new HashSet<string>(); public Dictionary<string, int> journal = new Dictionary<string, int>(); public bool excOn; public int excPrice = 180;
        public PlayerS player = new PlayerS { x = Plan.Spawn.x, z = Plan.Spawn.z, ry = Math.PI };

        public bool Built(string k) => k == null || built.Contains(k);
        public double St(string k) => st.TryGetValue(k, out var v) ? v : 0;
        public void Add(string k, double n = 1) => st[k] = St(k) + n;
        public double Flag(string k, double d = 0) => flags.TryGetValue(k, out var v) ? v : d;
        public int Stock(string k) => stock.TryGetValue(k, out var n) ? n : 0;

        public static Etat Nouveau()
        {
            var S = new Etat { seed = U.IRnd(1, 1000000), gid = Guid.NewGuid().ToString("N").Substring(0, 12) };
            foreach (var id in Plan.RoomIds)
            {
                bool ok = Plan.Rooms[id].req == null, sale = id == "102"; var r = new Room { id = id, type = Plan.Rooms[id].type, open = ok, temp = sale ? 9 : 20, radOk = !sale };
                foreach (var k in Db.CleanKeys) r.d[k] = sale ? 1 : 0; if (ok) r.furn = Plan.DefaultFurniture(id); S.rooms[id] = r;
            }
            foreach (var k in Db.Products.Keys) S.stock[k] = 0;
            foreach (var (k, n) in new[] { ("draps", 6), ("serviettes", 14), ("menage", 16), ("savon", 18), ("chocolat", 24), ("cafe", 10), ("eau", 24), ("materiaux", 10), ("pieces", 2), ("gasoil", 20), ("bois", 40) }) S.stock[k] = n;
            foreach (var r in Db.Recipes.Values) S.menu[r.k] = new MenuItem { price = r.price };
            for (int i = 0; i < S.snow.Length; i++) S.snow[i] = U.Rnd(.25, .5);
            S.veh.Add(new Veh { id = 1, k = "pickup", x = -18, z = 21, fuel = 38, hp = 72 });
            return S;
        }
    }

    /// <summary>Calendrier, soleil, aurores et température extérieure.</summary>
    public static class Temps
    {
        static readonly string[] Wd = { "lun.", "mar.", "mer.", "jeu.", "ven.", "sam.", "dim." };
        public static int Day(double t) => (int)Math.Floor(t / 1440);
        public static double Hour(double t) => (t % 1440) / 60;
        public static int SeasonI(double t) => Day(t) / Db.DaysPerSeason % 4;
        public static SeasonD Season(double t) => Db.Seasons[SeasonI(t)];
        public static string Clock(double t) => $"{(int)(t % 1440 / 60):00}:{(int)(t % 60):00}";
        public static string DayName(int d) => $"{Wd[(d % 7 + 7) % 7]} {d % Db.DaysPerSeason + 1} {Db.Seasons[d / Db.DaysPerSeason % 4].name.ToLowerInvariant()}";
        /// <summary>Hauteur du soleil : -1 nuit noire, 0 horizon. Le soleil polaire reste bas et la durée du jour suit la saison.</summary>
        public static double SunAlt(double t) { double c = Math.Cos((Hour(t) - 12.4) / 12 * Math.PI), c0 = Math.Cos(Season(t).sun / 24 * Math.PI); return U.Clamp((c - c0) * .62, -1, 1); }
        public static int Night(double t) => Day(t - 720);
        /// <summary>Force de l'aurore boréale, de 0 à 1 : ciel dégagé, nuit noire, et pas toutes les nuits.</summary>
        public static double Aurora(Etat S)
        {
            if (S.Flag("aurora") > 0) return 1; var k = S.weather.k; if (k != "clair" && k != "nuages") return 0;
            int d = Night(S.t); double q = d < 1 ? 1 : Math.Abs(Math.Sin(S.seed % 997 * 1.7 + d * 2.399)); return q < .35 ? 0 : U.Clamp((-SunAlt(S.t) - .14) / .2) * (k == "clair" ? 1 : .35) * (.45 + .55 * q);
        }
        public static double OutTemp(Etat S) { var s = Season(S.t); double k = .5 + .5 * Math.Cos((Hour(S.t) - 15) / 24 * Math.PI * 2); return U.Lerp(s.night, s.day, k) + Db.Weather[S.weather.k].temp; }
    }
}
