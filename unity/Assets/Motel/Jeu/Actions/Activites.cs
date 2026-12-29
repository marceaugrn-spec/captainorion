using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Motel.Vue
{
    public partial class Contexte
    {
        void Lieux(Carry c)
        {
            var V = Db.Places["village"]; foreach (double x in new[] { -9, -3.5, 2, 7.5 }) Ajouter(V.x + x, V.z + 3.2, 2.1, "Acheter au magasin", "cart", () => P.ui.Ouvrir("magasin"), pri: 1); var T = Db.Places["station"]; Ajouter(T.x + 3, T.z - 1.6, 2.6, "Voir les véhicules", "car", () => P.ui.Ouvrir("garage"));
            if (c == null) foreach (var q in P.nature.coupes) if (S.Flag("b" + q.i) < S.t) Ajouter(q.x, q.z, 2.1, "Couper du bois", "axe", () => { S.flags["b" + q.i] = S.t + 1440; S.stock["bois"] = S.Stock("bois") + 10; S.Add("wood"); P.nature.Rafraichir(); Son("hache"); P.Vibrer(2); Dire("+10 bûches en réserve.", "fire"); }, 1.8f, pose: Pose.Pelle, objet: "objet_hache");
            var F = P.nature.peche; if (F != null && c == null) Ajouter(F.x, F.z, 2, "Pêcher sous la glace", "fish", () => P.activites.Pecher());
            if (c == null && !p.dedans && Temps.Aurora(S) > .4 && S.Flag("phSky", -1) != Temps.Night(S.t)) Direct(1.2, "Photographier l’aurore", "photo", () => P.activites.PhotoCiel());
            var M = Db.Places["meteo"]; if (S.Flag("coffre") == 0) Ajouter(M.x - 4, M.z - 6, 2, "Ouvrir la caisse", "key", () => { S.flags["coffre"] = 1; G.Pay(2500, "Objectifs", "Matériel d’expédition"); Son("bien"); Dire("Du matériel d’expédition oublié : revendu 2 500 kr !"); }, 2);
            var a = P.animaux.proche; if (a == null || !a.o || P.animaux.distance > 26 || c != null) return; double d = Math.Max(.1, P.animaux.distance), f = ((a.x - p.x) * Math.Sin(p.lacet) + (a.z - p.z) * Math.Cos(p.lacet)) / d; if (f > .8) Direct(.5, "Photographier : " + Db.Animals[a.k].name, "photo", () => P.activites.Photo(a));
        }
    }

    /// <summary>Activités extérieures : pêche sous la glace, photos d'animaux et d'aurores, découverte des lieux, magasin du village.</summary>
    public class Activites
    {
        readonly Partie P; Jeu G => P.G; Etat S => P.G.S; bool peche, mord; float t; Transform bouchon, poisson; readonly System.Random rnd = new System.Random(); float lieux; public bool EnPeche => peche;
        public Activites(Partie p) { P = p; }
        void Dire(string s, string i) => P.ui.Avis(s, i);

        // ---------- pêche ----------
        public void Pecher()
        {
            var F = P.nature.peche; peche = true; mord = false; t = 2.5f + (float)rnd.NextDouble() * 5; P.adam.geste = new Geste { pose = Pose.Peche, objet = "objet_canne", duree = 1e9f, face = Math.Atan2(F.hx - P.adam.x, F.hz - P.adam.z) }; if (!bouchon) { bouchon = P.F.Perle(P.racine, Vector3.zero, .055f).transform; Fabrique.Couleur(bouchon.GetComponent<Renderer>(), Repere.Hex("#d9442f"), new MaterialPropertyBlock()); } bouchon.gameObject.SetActive(true); bouchon.localPosition = Repere.P(F.hx, -.5, F.hz); P.sons.Jouer("pelle");
        }
        public void FinPeche() { peche = false; P.adam.geste = null; if (bouchon) bouchon.gameObject.SetActive(false); }
        public List<Acte> ActesPeche() => new List<Acte> { mord ? new Acte { nom = "Ferrer !", icone = "fish", faire = Ferrer } : new Acte { nom = "Attends que le bouchon plonge…", icone = "fish", faire = () => { t += 1.5f; Dire("Trop tôt.", "fish"); } }, new Acte { nom = "Ranger la canne", icone = "exit", faire = FinPeche } };
        void Ferrer()
        {
            double kg = Math.Round(.4 + Math.Pow(rnd.NextDouble(), 2) * 3.2, 1); int prix = (int)Math.Round(30 + kg * 42); string k = kg.ToString("0.0", U.Fr); S.Add("fish"); G.Pay(prix, "Activités", $"Omble de {k} kg"); P.sons.Jouer("bien"); P.Vibrer(2); Dire($"Omble de {k} kg, vendu {prix} kr.", "fish"); mord = false; t = 3 + (float)rnd.NextDouble() * 6;
        }
        void SuivrePeche(float dt)
        {
            t -= dt; var F = P.nature.peche; float y = -.5f + Mathf.Sin(Time.time * 2.4f) * .02f; if (!mord) { if (t <= 0) { mord = true; t = 1.5f; P.sons.Jouer("verse"); P.Vibrer(1); } } else { y -= .1f + .04f * Mathf.Sin(Time.time * 25); if (t <= 0) { mord = false; t = 3 + (float)rnd.NextDouble() * 5; Dire("Raté, il est reparti avec l’appât.", "fish"); } } bouchon.localPosition = Repere.P(F.hx, y, F.hz);
        }

        // ---------- photos ----------
        public void Photo(Animaux.Bete a)
        {
            int d = Temps.Day(S.t); var A = Db.Animals[a.k]; bool premiere = !S.journal.ContainsKey(a.k); Declic(); S.journal[a.k] = (premiere ? 0 : S.journal[a.k]) + 1; S.Add("photos"); if (S.Flag("ph" + a.k, -1) == d) { Dire($"{A.name} : déjà vendu une carte postale aujourd’hui.", "photo"); return; }
            S.flags["ph" + a.k] = d; int prix = A.pts * (premiere ? 3 : 1); G.Pay(prix, "Activités", "Photo : " + A.name); Dire(premiere ? $"Nouvel animal au carnet : {A.name}, +{prix} kr." : $"Belle photo : +{prix} kr.", "photo");
        }
        public void PhotoCiel() { Declic(); S.flags["phSky"] = Temps.Night(S.t); S.Add("photos"); G.Pay(150, "Activités", "Photo : aurore boréale"); Dire("Photo d’aurore boréale vendue : +150 kr.", "photo"); }
        void Declic() { P.ui.Eclair(); P.sons.Jouer("photo"); P.Vibrer(1); if (P.adam.geste == null) { P.adam.emote = Pose.Photo; P.adam.emoteT = .8f; } }

        // ---------- découverte et magasin ----------
        public void Avancer(float dt)
        {
            if (peche) SuivrePeche(dt); if ((lieux -= dt) > 0) return; lieux = .4f; foreach (var q in Db.Places.Values) if (!S.found.Contains(q.k) && U.Hypot(P.adam.x - q.x, P.adam.z - q.z) < q.r + 4) { S.found.Add(q.k); G.Pay(150, "Activités", "Découverte : " + q.name); P.sons.Jouer("bien"); Dire($"Lieu découvert : {q.name}.", "map"); }
        }
        IEnumerable<(Veh v, int libre)> Coffres() { var q = Db.Places["village"]; foreach (var v in S.veh) if (U.Hypot(v.x - q.x, v.z - q.z) < 46) { int n = Db.Vehicles[v.k].cargo - v.cargo.Values.Sum(); if (n > 0) yield return (v, n); } }
        public int PlacesLibres => Coffres().Sum(e => e.libre) + (S.player.carry == null ? 1 : 0);
        public void Acheter(string k)
        {
            var l = Coffres().ToList(); if (l.Count == 0 && S.player.carry != null) return; if (!G.BuyDirect(k, 1)) return; P.sons.Jouer("caisse"); string n = Db.Products[k].name; if (l.Count > 0) { var v = l[0].v; v.cargo[k] = (v.cargo.TryGetValue(k, out var o) ? o : 0) + 1; P.adam.Engin(v.id)?.Charger(); Dire($"{n} : chargé dans le véhicule.", "box"); } else { S.player.carry = new Carry { t = "crate", k = k }; Dire($"{n} : dans tes bras.", "box"); }
        }
    }
}
