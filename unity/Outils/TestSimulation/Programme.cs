// Test de la simulation sans Unity : un « joueur automatique » gère le motel pendant N jours.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using Motel; using Newtonsoft.Json;
static class Programme
{
    static void Verifie(bool ok, string m) { if (!ok) throw new Exception("ÉCHEC : " + m); }
    static int Main(string[] a)
    {
        if (a.Length > 1 && a[0] == "reprise") return EssaiReprise.Lancer(System.IO.Directory.Exists(a[1]) ? System.IO.Directory.GetFiles(a[1], "*.json").OrderBy(x => x).ToArray() : new[] { a[1] }, a.Length > 2 ? int.Parse(a[2]) : 8);
        int days = a.Length > 0 ? int.Parse(a[0]) : 40, graine = a.Length > 1 ? int.Parse(a[1]) : 1; U.Seed(graine); var g = new Jeu(); var S = g.S; var stars = new int[6]; g.OnReview += s => stars[s]++; var bot = new Random(graine * 7 + 1); double maxStep = 0; var w = Stopwatch.StartNew(); double R() => bot.NextDouble();
        void Bot()
        {
            double h = Temps.Hour(S.t); if (h < 7 || h > 22) return; var f = g.Front();
            if (f != null && !S.staff.Any(s => s.role == "reception" && s.st != "off")) { if (f.q == "out") g.CheckOut(f, "adam"); else { var r = g.RoomsFor(f).OrderBy(g.Dirt).ToList(); if (r.Count > 0) g.CheckIn(f, r[0], "adam"); else g.Refuse(f); } }
            if (R() < .12) foreach (var r in S.rooms.Values) if (r.open && r.guest == 0) { var k = Db.CleanKeys.FirstOrDefault(x => r.d[x] > .02); if (k != null) { g.CleanTask(r.id, k, "adam"); break; } }
            foreach (var r in S.rooms.Values) if (r.open && R() < .01 && S.stock["pieces"] > 0) { if (!r.radOk) g.Fix(r.id, true); else if (!r.plumb) g.Fix(r.id, false); }
            foreach (var b in S.res.ToArray()) if (b.st == "demande") g.Answer(b.id, true);
            if (R() < .02 && S.crates.Count > 0) { var c = S.crates[S.crates.Count - 1]; S.crates.RemoveAt(S.crates.Count - 1); g.StoreCrate(c.k); } if (R() < .03) g.Sweep(R() * 40 - 20, 14 + R() * 24, 3, .6);
            if (S.orders.Count == 0 && R() < .02) { var c = new Dictionary<string, int>(); void Need(params (string, int)[] l) { foreach (var (k, m) in l) if (S.stock[k] < m) c[k] = 1; } Need(("draps", 5), ("serviettes", 14), ("menage", 14), ("savon", 10), ("pieces", 2), ("chocolat", 12), ("eau", 8), ("bois", 25)); if (S.Built("restaurant")) Need(("farine", 20), ("oeufs", 20), ("legumes", 25), ("viande", 14), ("baies", 8)); if (S.stock["materiaux"] < 35 && S.money > 5000) c["materiaux"] = 2; if (c.Count > 0) g.PlaceOrder(c); }
            if (R() < .01) foreach (var b in Db.Builds.Values) if (S.money > b.price * 1.35 + 1500 && g.CanBuild(b.k) == null) { g.Build(b.k); break; }
            if (R() < .01) foreach (var r in new[] { "menage", "reception", "entretien", "technique", "cuisine", "service", "menage", "mecano" }) { int n = S.staff.Count(s => s.role == r); if (n < (r == "menage" && S.Built("ch106") ? 2 : 1) && S.money > 4000 + S.staff.Count * 1500) { var c = S.pool.Find(x => x.role == r); if (c != null && g.Hire(c)) break; } }
            if (S.Built("groupe") && S.power.cut > 0 && !S.power.gen && S.stock["gasoil"] > 0) S.power.gen = true;
        }
        for (int d = 0; d < days; d++)
        {
            for (int i = 0; i < 1440 * 4; i++) { long t0 = Stopwatch.GetTimestamp(); g.Step(.25); maxStep = Math.Max(maxStep, (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency); if (i % 4 == 0) Bot(); }
            Verifie(!double.IsNaN(S.rep) && S.rep >= 1 && S.rep <= 5, "réputation"); foreach (var k in S.stock) Verifie(k.Value >= 0, "stock négatif " + k.Key);
            foreach (var r in S.rooms.Values) { Verifie(!double.IsNaN(r.temp), "température"); if (r.guest != 0) Verifie(S.guests.Any(x => x.id == r.guest && x.room == r.id), "chambre fantôme " + r.id); } foreach (var x in S.guests) Verifie(!double.IsNaN(x.x + x.z), "position client");
            if (d == 6) { S.found.Add("lac"); S.found.Add("village"); } if (d == 14) { S.excOn = true; foreach (var p in Db.Places.Keys) S.found.Add(p); } if (d == 20 && S.veh.Count < 2) S.veh.Add(new Veh { id = S.nextId++, k = "motoneige", x = -18, z = 30, fuel = 9, hp = 60 });
            if (d % 10 == 9 || d == days - 1) Console.WriteLine($"j{d + 1} {S.money} kr rep {S.rep:0.00} clients {S.St("guests")} repas {S.St("meals")} équipe {S.staff.Count} chantiers {S.built.Count} étape {S.story} neige {g.SnowAvg():0.00} présents {S.guests.Count} dem/j {g.Demand():0.0}");
            if (d == days / 2)
            {   // sauvegarde en pleine partie : on relit et on continue avec la copie, pour prouver que rien ne se perd
                var js = JsonConvert.SerializeObject(S, Newtonsoft.Json.Formatting.None, new JsonSerializerSettings { FloatFormatHandling = FloatFormatHandling.Symbol }); var c = JsonConvert.DeserializeObject<Etat>(js, new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace }); Verifie(c.money == S.money && c.guests.Count == S.guests.Count && c.rooms.Count == S.rooms.Count && c.snow.Length == S.snow.Length && c.stock.Count == S.stock.Count, "relecture de la sauvegarde");
                g = new Jeu(c); S = g.S; g.OnReview += s => stars[s]++; Console.WriteLine($"   sauvegarde relue : {js.Length / 1024} Ko");
            }
        }
        if (days >= 20) { Verifie(S.St("guests") > days, "trop peu de clients"); Verifie(S.story > 5, "l'histoire n'avance pas"); } Console.WriteLine($"avis {string.Join("/", stars.Skip(1))}  {w.ElapsedMilliseconds / days} ms par jour de jeu, pas le plus long {maxStep:0.0} ms"); return 0;
    }
}
