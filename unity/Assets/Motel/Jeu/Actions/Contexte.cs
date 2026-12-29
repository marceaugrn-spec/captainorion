using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel.Vue
{
    /// <summary>Une action possible ici et maintenant. duree > 0 : il faut garder le doigt appuyé.</summary>
    public class Acte { public string nom, icone, objet; public double score, x, z; public float duree; public bool repete; public Pose pose = Pose.Travaille; public double? face; public Action faire; }

    /// <summary>Interactions contextuelles : seuls les boutons utiles à l'endroit où se trouve Adam apparaissent, trois au plus.</summary>
    public partial class Contexte
    {
        readonly Partie P; Jeu G => P.G; Etat S => P.G.S; Adam p => P.adam; readonly List<Acte> l = new List<Acte>(); double fx, fz;
        static readonly Dictionary<string, string[]> Paroles = new Dictionary<string, string[]> { ["bon"] = new[] { "« La cour avec son feu est magnifique, bravo Adam. »", "« On reviendra, c’est promis. »", "« On dort si bien ici. »" }, ["moyen"] = new[] { "« C’est agréable, merci. »", "« Quel froid dehors ! »", "« Quels lieux visiter dans le coin ? »" }, ["bas"] = new[] { "« J’espérais un peu mieux… »", "« Il y a des choses à revoir. »" } };
        static readonly Dictionary<string, string> Demandes = new Dictionary<string, string> { ["serviettes"] = "« Je voudrais des serviettes propres, s’il vous plaît. »", ["chocolat"] = "« J’aimerais un chocolat chaud, s’il vous plaît. »", ["eau"] = "« Il me faudrait une bouteille d’eau, s’il vous plaît. »" };
        public Contexte(Partie p) { P = p; }

        double D(double x, double z) => U.Hypot(x - p.x, z - p.z); static string Prenom(string n) => n.Split(' ')[0]; void Dire(string t, string icone = null) => P.ui.Avis(t, icone); void Porter(Carry c) => S.player.carry = c; void Son(string s) => P.sons.Jouer(s);
        Acte Ajouter(double x, double z, double r, string nom, string icone, Action faire, float duree = 0, double pri = 0, Pose pose = Pose.Travaille, double? face = null, string objet = null)
        {
            double d = D(x, z); if (d > r) return null; double f = d > .3 ? ((x - p.x) * fx + (z - p.z) * fz) / d : 1; var a = new Acte { nom = nom, icone = icone, faire = faire, duree = duree, pose = pose, face = face, objet = objet, x = x, z = z, score = d - f * .7 - pri }; l.Add(a); return a;
        }
        void Direct(double score, string nom, string icone, Action faire, float duree = 0) => l.Add(new Acte { score = score, nom = nom, icone = icone, faire = faire, duree = duree, x = p.x, z = p.z });

        public List<Acte> Chercher()
        {
            l.Clear(); double a = p.premiere ? p.lacet : p.ry; fx = Math.Sin(a); fz = Math.Cos(a); if (p.vehicule != null) AuVolant(); else { var c = S.player.carry; Portes(); Chambres(c); Reception(c); Reserve(c); Clients(c); Energie(); Restaurant(c); Vehicules(c); Dehors(c); }
            l.Sort((u, v) => u.score.CompareTo(v.score)); var o = new List<Acte>(3); foreach (var q in l) if (o.Count < 3 && !o.Exists(z => z.nom == q.nom)) o.Add(q); return o;
        }

        void AuVolant()
        {
            var m = p.vehicule; var v = m.v; var q = m.D; Direct(3, "Descendre", "exit", () => { if (!p.Descendre()) Dire("Arrête-toi d’abord."); }); if (v.k == "chasseneige") Direct(1, m.lameBasse ? "Lever la lame" : "Baisser la lame", "plow", () => { m.lameBasse = !m.lameBasse; Son("clic"); });
            var s = Db.Places["station"]; foreach (int a in new[] { -1, 1 }) if (D(s.x - 2 + a * 2, s.z + 4) < 5.5 && v.fuel < q.tank - 1) { int n = (int)Math.Ceiling(q.tank - v.fuel), prix = n * 11; Direct(0, $"Faire le plein ({U.Nb(prix)} kr)", "fuel", () => { if (!G.Can(prix)) { Dire("Fonds insuffisants."); return; } G.Pay(-prix, "Carburant", $"{n} L de gasoil"); v.fuel = q.tank; }, 1.4f); break; }
        }
        void Portes()
        {
            foreach (var d in P.motel.portes.Values)
            {
                if (d.absente || D(d.x, d.z) > 1.9) continue; string r = d.plan.room; if (r != null && !S.rooms[r].open) Ajouter(d.x, d.z, 1.9, "À rénover", "hammer", () => P.ui.Ouvrir("travaux")); else Ajouter(d.x, d.z, 1.75, d.ouverte ? "Fermer" : "Ouvrir", "door", () => d.ouverte = !d.ouverte, pri: d.ouverte ? -1.1 : .5);
            }
        }
        void Chambres(Carry c)
        {
            if (!Plan.InMotel(p.x, p.z) && !(p.x > 27 && p.x < 47 && p.z < 5)) return; foreach (var id in Plan.RoomIds)
            {
                var r = Plan.Rooms[id]; var q = S.rooms[id]; if (!q.open || !r.Contains(p.x, p.z, .2)) continue; string piece() => "Il faut 1 pièce détachée.";
                Ajouter(r.inside.x, r.inside.z, 1.5, q.light ? "Éteindre" : "Allumer", "bulb", () => { q.light = !q.light; Son("clic"); }, pri: -.5);
                if (q.guest == 0 && c == null) foreach (var k in Db.CleanKeys) if (q.d[k] > .02) { var s = Plan.CleanSpot(id, k, q.furn); var K = Db.Clean[k]; Ajouter(s.x, s.z, k == "floor" ? 2.6 : 1.7, K.name, "clean", () => { var m = G.CleanTask(id, k, "adam"); if (m != null && m != "propre") Dire($"Il manque : {Db.Products[m].name.ToLowerInvariant()}. Commande sur le téléphone."); else { Son("propre"); P.Vibrer(1); } }, .7f + (float)K.time * .09f, .5, face: Math.Atan2(s.x - p.x, s.z - p.z)); }
                if (!q.radOk) Ajouter(r.heatAt.x, r.heatAt.z, 2.3, "Réparer " + (r.type == "chalet" ? "le poêle" : "le radiateur"), "wrench", () => { if (G.Fix(id, true)) Son("bien"); else Dire(piece()); }, 2.2f, 1.1); else Ajouter(r.heatAt.x, r.heatAt.z, 1.4, "Régler le chauffage", "temp", () => P.ui.Chauffage(id), pri: -.4);
                if (!q.plumb) { var s = r.At(r.bath.sink); Ajouter(s.x, s.z, 2, "Dégeler la canalisation", "wrench", () => { if (G.Fix(id, false)) Son("bien"); else Dire(piece()); }, 2.2f, 1.1); }
            }
        }
        void Reception(Carry c)
        {
            var g = G.Front(); if (D(Plan.Clerk.x, Plan.Clerk.z) < 1.9) { if (g != null) Ajouter(Plan.Clerk.x, Plan.Clerk.z, 1.9, (g.q == "out" ? "Encaisser " : "Accueillir ") + Prenom(g.name), "bell", () => { G.deskBusy = g.id; P.ui.Comptoir(g); }, pri: 2, face: Math.PI / 2); Ajouter(Plan.Clerk.x, Plan.Clerk.z, 1.9, "Utiliser l’ordinateur", "screen", () => P.ui.Ouvrir("resa")); }
            if (c == null) Ajouter(4.9, 5.3, 1.6, "Préparer un chocolat", "mug", () => { if (G.Use("chocolat")) { Porter(new Carry { t = "item", k = "chocolat" }); Son("verse"); } else Dire("Plus de cacao en réserve."); }, 1.4f);
            double h = Temps.Hour(S.t); bool nuit = h > 19.5 || h < 6; if (c == null) Ajouter(-15.5, 9.8, 2.2, nuit ? "Dormir jusqu’à 7 h" : "Se reposer 2 h", "bed", () => P.Dormir(nuit ? ((h < 7 ? 7 : 31) - h) * 60 : 120));
        }
        void Reserve(Carry c)
        {
            if (c != null && c.t == "crate") Ajouter(-11.8, 5.6, 3.2, "Ranger la caisse", "box", () => { G.StoreCrate(c.k); Porter(null); Son("pose"); var q = Db.Products[c.k]; Dire($"{q.name} : +{q.unit} en réserve."); }, pri: 1.5); if (c != null) return;
            foreach (var k in new[] { "serviettes", "eau" }) if (S.Stock(k) > 0 && S.guests.Exists(g => g.req != null && g.req.k == k)) Ajouter(-11.8, 5.6, 2.6, k == "eau" ? "Prendre : eau" : "Prendre : serviettes", "box", () => { if (G.Use(k)) Porter(new Carry { t = "item", k = k }); }, pri: .6);
            foreach (var q in S.crates) Ajouter(q.x, q.z, 1.7, "Prendre : " + Db.Products[q.k].name, "box", () => { if (!S.crates.Remove(q)) return; P.acteurs.caissesChangees = true; Porter(new Carry { t = "crate", k = q.k }); Son("pose"); }, pri: .3); Ajouter(Plan.Rack.x, Plan.Rack.z, 1.7, "Prendre la pelle", "shovel", () => Porter(new Carry { t = "pelle" }));
        }
        void Clients(Carry c)
        {
            int j = Temps.Day(S.t); foreach (var g in S.guests)
            {
                if (g.act != null && g.act.away || g.st == "drive" || g.st == "leave" || D(g.x, g.z) > 2.1) continue; string n = Prenom(g.name); void Saluer(float t) { p.emote = Pose.Salue; p.emoteT = t; }
                if (c != null && c.t == "item") { if (g.req != null && g.req.k == c.k) Ajouter(g.x, g.z, 2.1, "Donner à " + n, "give", () => { G.DoReq(g, "adam"); Porter(null); Son("bien"); Saluer(1.6f); }, pri: 2); else if (c.k == "chocolat" && g.mug != j) Ajouter(g.x, g.z, 2.1, $"Offrir un chocolat à {n}", "mug", () => { g.mug = j; S.Add("mug"); g.wait = Math.Max(0, g.wait - 25); G.Mood(g, 4, "accueil"); Porter(null); Son("bien"); Saluer(1.6f); }, pri: 1.6); }
                else if (c == null) Ajouter(g.x, g.z, 1.9, "Parler à " + n, "talk", () => { Saluer(1.4f); Son(g.sex == "f" ? "voixf" : "voixm"); Dire($"{g.name} : {(g.req != null ? Demandes[g.req.k] : U.Pick(Paroles[g.sat > 74 ? "bon" : g.sat > 48 ? "moyen" : "bas"]))}"); if (g.chat != j) { g.chat = j; G.Mood(g, 1.6, "service"); } }, pri: -.6);
            }
        }
        void Energie()
        {
            if (S.power.cut > 0) Ajouter(Plan.Fuse.x, Plan.Fuse.z, 2.4, "Réarmer le tableau", "bolt", () => { S.power.cut = 0; Son("bien"); G.Note("Le courant est rétabli.", "bolt"); }, 3, 1); if (!S.Built("groupe")) return;
            Ajouter(-20.3, 8.6, 2.2, S.power.gen ? "Arrêter le groupe" : "Démarrer le groupe", "bolt", () => { S.power.gen = !S.power.gen; Son("clic"); }); if (S.power.tank < 60) Ajouter(-20.3, 8.6, 2.2, "Verser 10 L de gasoil", "fuel", () => { if (G.Use("gasoil", 10)) S.power.tank += 10; else Dire("Pas assez de gasoil en réserve."); }, 1.2f, -.3);
        }
        void Restaurant(Carry c)
        {
            if (!S.Built("restaurant")) return; var f = S.food.Find(q => q.st == "todo" && q.by == 0); if (f != null && c == null) { var R = Db.Recipes[f.k]; Ajouter(Plan.Stove.x, Plan.Stove.z, 1.9, "Cuisiner : " + R.name, "pot", () => { if (f.st == "todo") { G.CookDone(f); Son("cuit"); } }, 1.2f + (float)R.time * .09f, 1, face: Math.PI / 2); }
            var r = S.food.Find(q => q.st == "pret" && q.by2 == 0); if (r != null && c == null) foreach (double x in new[] { 13.3, 15.2 }) Ajouter(x, 8, 1.9, "Prendre : " + Db.Recipes[r.k].name, "plate", () => { r.st = "porte"; r.by2 = -1; Porter(new Carry { t = "plate", food = r.id }); }, pri: 1.3);
            if (c == null || c.t != "plate") return; var s = S.food.Find(q => q.id == c.food); if (s == null || s.st != "porte") { Porter(null); return; } var t = Plan.Tables[s.table]; Ajouter(t.x, t.z, 2.1, "Servir", "plate", () => { G.Serve(s, "adam"); Porter(null); Son("bien"); }, pri: 2);
        }
        void Vehicules(Carry c)
        {
            foreach (var v in S.veh)
            {
                var q = Db.Vehicles[v.k]; double L = q.l / 2; if (D(v.x, v.z) > L + 1.4) continue; int n = v.cargo.Values.Sum(); var e = p.Engin(v.id);
                if (c == null) Ajouter(v.x, v.z, L + 1.4, "Conduire : " + q.name, "car", () => p.Monter(e), pri: 1); if (n > 0 && c == null) Ajouter(v.x, v.z, L + 1.3, $"Décharger ({n})", "box", () => { string k = v.cargo.First(o => o.Value > 0).Key; if (--v.cargo[k] <= 0) v.cargo.Remove(k); e.Charger(); Porter(new Carry { t = "crate", k = k }); }, pri: D(-14, 16) < 14 ? 1.6 : .2);
                if (c != null && c.t == "crate" && n < q.cargo) Ajouter(v.x, v.z, L + 1.3, "Charger la caisse", "box", () => { v.cargo[c.k] = (v.cargo.TryGetValue(c.k, out var o) ? o : 0) + 1; e.Charger(); Porter(null); Son("pose"); }, pri: .8);
                if (v.hp < 90 && c == null) Ajouter(v.x, v.z, L + 1.2, $"Réparer (état {Math.Round(v.hp)} %)", "wrench", () => { if (G.Use("pieces")) { v.hp = 100; S.Add("repairs"); Son("bien"); } else Dire("Il faut 1 pièce détachée."); }, 2.4f, -.2);
            }
        }
        void Dehors(Carry c)
        {
            if (c != null && c.t == "pelle") { double sx = p.x + fx * 1.1, sz = p.z + fz * 1.1; if (Math.Max(G.SnowAt(sx, sz), G.SnowAt(p.x, p.z)) > .03) l.Add(new Acte { score = -2, nom = "Déneiger", icone = "shovel", duree = .85f, repete = true, pose = Pose.Pelle, objet = "objet_pelle", x = sx, z = sz, faire = () => { double ax = p.x + Math.Sin(p.ry) * 1.1, az = p.z + Math.Cos(p.ry) * 1.1; G.Sweep(ax, az, 2.1, .6); P.effets.Neige(ax, p.y, az, 0, 0, 4); Son("pelle"); } }); }
            if (c != null) Direct(4, c.t == "pelle" ? "Poser la pelle" : "Poser", "drop", () => { if (c.t == "crate") { S.crates.Add(new Crate { id = S.nextId++, k = c.k, x = p.x + fx * .8, z = p.z + fz * .8 }); P.acteurs.caissesChangees = true; } else if (c.t == "item") S.stock[c.k] = S.Stock(c.k) + 1; else if (c.t == "plate") { var q = S.food.Find(f => f.id == c.food); if (q != null) { q.st = "pret"; q.by2 = 0; } } Porter(null); Son("pose"); });
            Lieux(c);
        }
    }
}
