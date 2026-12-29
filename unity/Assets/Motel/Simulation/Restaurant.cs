using System;
using System.Linq;

namespace Motel
{
    /// <summary>La Table d'Adam : commandes, cuisine et service.</summary>
    public partial class Jeu
    {
        static Need[] Scaled(string k, int q) => Db.Recipes[k].needs.Select(n => new Need(n.k, n.n * q)).ToArray();
        string MenuFor(Guest g) { double h = Temps.Hour(S.t); var o = Db.Recipes.Values.Where(r => S.menu[r.k].on && h >= r.h0 && h < r.h1 && r.time > 3 && Missing(Scaled(r.k, g.party)) == null && S.menu[r.k].price < g.budget * .42).ToList(); return o.Count > 0 ? U.WPick(o, r => r.q * U.Clamp(2 - (double)S.menu[r.k].price / r.price, .1, 1.6)).k : null; }
        Table FreeTable() => Plan.Tables.FirstOrDefault(t => !S.guests.Any(g => g.act != null && g.act.k == "eat" && g.act.table == t.i));
        void AddFood(Guest g, string k, int table) => S.food.Add(new Food { id = S.nextId++, g = g.id, k = k, q = g.party, table = table, st = "todo", t = S.t });
        public bool CookDone(Food f) { if (!Use(Scaled(f.k, f.q))) { f.st = "annule"; Note($"Plus d’ingrédients : {Db.Recipes[f.k].name}.", "pot"); return false; } f.st = "pret"; return true; }
        public void Serve(Food f, string by)
        {
            var g = S.guests.Find(x => x.id == f.g); f.st = "servi"; f.end = S.t + 16; S.Add("meals", f.q); if (g == null || g.act == null || g.act.k != "eat") { f.st = "fini"; return; }
            double w = S.t - f.t; var r = Db.Recipes[f.k]; int pr = S.menu[f.k].price; g.act.ok = true; Mood(g, U.Clamp(3 + r.q * 5 - w * .09 - ((double)pr / r.price - 1) * 9, -7, 9), "repas"); Pay(pr * f.q, "Restaurant", $"{f.q} × {r.name}"); OnServed?.Invoke(g);
        }
        void StepFood()
        {
            foreach (var f in S.food) { var g = S.guests.Find(x => x.id == f.g); if (g == null || g.act == null || g.act.k != "eat") { f.st = "fini"; continue; } if (f.st == "servi" && S.t > f.end || f.st == "annule" || f.st != "servi" && S.t - f.t > 80 * Db.Profiles[g.prof].pat) { g.act.done = true; f.st = "fini"; } }
            S.food.RemoveAll(f => f.st == "fini");
        }
    }
}
