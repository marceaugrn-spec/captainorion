using System;
using System.Collections.Generic;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>
    /// Clients, accompagnants, employés, voitures, livraisons et caisses, d'après l'état de la simulation.
    /// Seuls les plus proches ont un corps ; les autres continuent à vivre dans la simulation, sans rien coûter à l'affichage.
    /// </summary>
    public class Acteurs
    {
        struct Vu { public string id, modele, objet, bulle; public double x, z, ry, d; public Pose pose; public float vitesse, siege, lit; public float echelle; }
        class Corps { public Pantin p; public double x, z, ry; public float acc; public bool vu; } class Compagnon { public double x, z, ry; public bool vu; }
        public class Bulle { public string k; public Vector3 p; } class Humeur { public string id, k; public float t; }
        readonly Partie P; readonly Transform racine; readonly Dictionary<string, Corps> corps = new Dictionary<string, Corps>(); readonly Dictionary<string, Stack<Pantin>> reserve = new Dictionary<string, Stack<Pantin>>(); readonly Dictionary<int, Voiture> voitures = new Dictionary<int, Voiture>(), camions = new Dictionary<int, Voiture>(); readonly Dictionary<int, GameObject> caisses = new Dictionary<int, GameObject>();
        readonly Dictionary<int, List<Vector3>> pistes = new Dictionary<int, List<Vector3>>(); readonly Dictionary<string, Compagnon> compagnons = new Dictionary<string, Compagnon>(); readonly List<Vu> vus = new List<Vu>(); readonly List<string> partis = new List<string>(); readonly List<int> partisI = new List<int>(); readonly List<Humeur> humeurs = new List<Humeur>(); public readonly List<Bulle> bulles = new List<Bulle>(); public int max = 16; public (double x, double z)? camion; public bool caissesChangees = true;
        static readonly double[][] Trajets = { new double[] { -190, 42, -4, 42, 0, 35, 0, 29, -5, 26, -11, 24, -12, 20.5 }, new double[] { -12, 20.5, -9, 26, -2, 28, 0, 35, 6, 38, 70, 38, 200, 38 } };

        public Acteurs(Partie p) { P = p; racine = p.F.Vide("Personnages", p.racine).transform; p.G.OnMood += Humeurs; }
        public void Fermer() => P.G.OnMood -= Humeurs; void Humeurs(Guest g, double v) => humeurs.Add(new Humeur { id = "g" + g.id, k = v > 0 ? "content" : "fache", t = 2.4f });
        Pantin Prendre(string modele) { if (reserve.TryGetValue(modele, out var s) && s.Count > 0) { var p = s.Pop(); p.o.SetActive(true); return p; } return new Pantin(P.F, modele, racine); }
        void Rendre(Pantin p) { p.Tenir(null); p.o.SetActive(false); if (!reserve.TryGetValue(p.o.name, out var s)) reserve[p.o.name] = s = new Stack<Pantin>(); if (s.Count < 3) s.Push(p); else p.Detruire(); }
        void Ajouter(string id, string modele, double x, double z, double ry, Pose pose, float vitesse, string objet = null, string bulle = null, float siege = .52f, float echelle = 1) => vus.Add(new Vu { id = id, modele = modele, x = x, z = z, ry = ry, d = U.Hypot(x - P.adam.x, z - P.adam.z), pose = pose, vitesse = vitesse, objet = objet, bulle = bulle, siege = siege, lit = .72f, echelle = echelle });

        public void Avancer(float dt, float allure)
        {
            var S = P.G.S; vus.Clear(); bulles.Clear(); foreach (var g in S.guests) Client(g, dt, allure);
            foreach (var s in S.staff) if (s.st != "off") { bool t = s.st == "work"; string j = s.job?.k; Ajouter("s" + s.id, Pantin.Modele(s.role, s.sex, s.look), s.x, s.z, s.ry, s.hold != null || s.plate != null ? Pose.Porte : t ? j == "snow" ? Pose.Pelle : j == "desk" ? Pose.Comptoir : Pose.Travaille : s.role == "reception" && !s.goal ? Pose.Comptoir : Pose.Debout, s.mv ? 1.75f : 0, s.hold != null ? Pantin.Caisse(s.hold) : s.plate != null ? "objet_plat" : j == "snow" ? "objet_pelle" : null); }
            foreach (var q in P.nature.passants) Ajouter("p" + q.x + q.z, Pantin.Modele(null, q.sexe, q.look), q.x, q.z, q.ry, Pose.Debout, 0);
            vus.Sort((a, b) => a.d.CompareTo(b.d)); foreach (var c in corps.Values) c.vu = false; int n = 0; foreach (var v in vus) { if (v.d > 85 || n >= max) break; n++; Montrer(v, dt, allure); }
            partis.Clear(); foreach (var c in corps) if (!c.Value.vu) partis.Add(c.Key); foreach (var k in partis) { Rendre(corps[k].p); corps.Remove(k); } for (int i = humeurs.Count - 1; i >= 0; i--) if ((humeurs[i].t -= dt) <= 0) humeurs.RemoveAt(i); Circulation(S); if (caissesChangees || caisses.Count != S.crates.Count) Caisses(S);
        }

        void Client(Guest g, float dt, float allure)
        {
            var S = P.G.S; double px = P.adam.x, pz = P.adam.z; if (g.car != null) { if (!voitures.TryGetValue(g.id, out var v)) voitures[g.id] = v = new Voiture(P.F, "client_" + g.car.col % 8, racine); bool vu = Math.Abs(g.car.x) < 185 && U.Hypot(g.car.x - px, g.car.z - pz) < 220; if (v.o.activeSelf != vu) v.o.SetActive(vu); if (vu) v.Poser(g.car.x, P.nappe.H(g.car.x, g.car.z) * .3, g.car.z, double.IsNaN(g.car.ry) ? 0 : g.car.ry); }
            if (g.st == "drive" || g.st == "leave" || g.act != null && g.act.away) { pistes.Remove(g.id); return; }
            var a = g.act; bool fixe = !g.goal; Pose pose = Pose.Debout; if (a != null && fixe && g.st == "act") { if (a.k == "sleep") pose = Pose.Dort; else if (a.k == "eat" || a.hasAt && a.at.r >= 0 && (a.k == "cour" || a.k == "nordique" || a.k == "sauna")) pose = Pose.Assis; else if (a.k == "bureau") pose = Pose.Comptoir; } if (g.st == "queue" && fixe && g.qi != 0 && g.wait > 35) pose = Pose.Hanches;
            Ajouter("g" + g.id, Pantin.Modele(null, g.sex, g.look), g.x, g.z, g.ry, pose, g.mv ? 1.45f : 0, null, g.req != null ? g.req.k : g.st == "queue" && fixe && g.wait > 6 ? "attente" : null); if (g.party < 2) return;
            // les accompagnants marchent dans les pas du premier
            if (!pistes.TryGetValue(g.id, out var tr)) pistes[g.id] = tr = new List<Vector3>(); if (g.mv || tr.Count == 0) if (tr.Count == 0 || U.Hypot(tr[tr.Count - 1].x - g.x, tr[tr.Count - 1].y - g.z) > .25) { tr.Add(new Vector3((float)g.x, (float)g.z, (float)g.ry)); if (tr.Count > 14) tr.RemoveAt(0); }
            for (int i = 1; i < Math.Min(g.party, 4); i++)
            {
                var t = tr[Math.Max(0, tr.Count - 1 - i * 4)]; bool enfant = g.prof == "famille" && i > 1, mange = a != null && a.k == "eat"; string id = "c" + g.id + "_" + i; if (!compagnons.TryGetValue(id, out var q)) compagnons[id] = q = new Compagnon { x = t.x, z = t.y }; double tx = t.x, tz = t.y; if (fixe && a != null) { if (a.inroom) tx = g.x + i * .7; else if (mange) { tx = g.x + 1.7 * Math.Sin(g.ry); tz = g.z + 1.7 * Math.Cos(g.ry); } }
                double dx = tx - q.x, dz = tz - q.z, l = U.Hypot(dx, dz), v = Math.Min(l, dt * allure * 1.6); if (l > .06) { q.x += dx / l * v; q.z += dz / l * v; q.ry = Math.Atan2(dx, dz); } if (a != null && a.k == "sleep" && fixe) continue; bool assis = mange && fixe && l < .1; if (assis) q.ry = g.ry + Math.PI;
                Ajouter(id, Pantin.Modele(null, i == 1 ? (g.sex == "f" ? "m" : "f") : i % 2 != 0 ? "f" : "m", g.look + i * 31), q.x, q.z, q.ry, assis ? Pose.Assis : Pose.Debout, l > .08 ? 1.45f : 0, echelle: enfant ? .66f : 1);
            }
        }
        void Montrer(in Vu v, float dt, float allure)
        {
            if (corps.TryGetValue(v.id, out var h) && h.p.o.name != v.modele) { Rendre(h.p); corps.Remove(v.id); h = null; } if (h == null) { h = corps[v.id] = new Corps { p = Prendre(v.modele), x = v.x, z = v.z, ry = v.ry }; var inf = P.F.C.humains.Info(v.modele); h.p.o.transform.localScale = Vector3.one * ((inf != null && inf.echelle > 0 ? inf.echelle : 1) * v.echelle); } h.vu = true;
            float k = Repere.Suivi(14, dt); h.x += (v.x - h.x) * k; h.z += (v.z - h.z) * k; if (U.Hypot(h.x - v.x, h.z - v.z) > 3) { h.x = v.x; h.z = v.z; } h.ry += U.Wrap(v.ry - h.ry) * Repere.Suivi(9, dt); float y = P.adam.Sol(h.x, h.z) + .0f; var t = h.p.o.transform; t.localPosition = Repere.P(h.x, y, h.z); t.localRotation = Repere.R(h.ry); h.p.Tenir(v.objet);
            h.acc += dt; if (h.acc >= (v.d < 14 ? 0 : v.d < 32 ? .05f : .12f)) { Vector2? r = null; if (v.d < 3.2 && v.vitesse == 0 && v.pose != Pose.Dort) r = new Vector2((float)U.Clamp(U.Wrap(Math.Atan2(P.adam.x - h.x, P.adam.z - h.z) - h.ry), -1, 1), 0); h.p.Animer(Mathf.Min(.12f, h.acc), v.pose, v.vitesse * Mathf.Min(2, allure > 0 ? allure : 1), v.siege, v.lit, r); h.acc = 0; }
            string b = v.bulle; foreach (var f in humeurs) if (f.id == v.id) b = f.k; if (b != null && v.d < 40) bulles.Add(new Bulle { k = b, p = Repere.P(h.x, y + (v.pose == Pose.Assis ? 1.65 : 2.1) * v.echelle, h.z) });
        }

        void Circulation(Etat S)
        {
            partisI.Clear(); foreach (var c in voitures) if (!S.guests.Exists(g => g.id == c.Key)) partisI.Add(c.Key); foreach (var id in partisI) { voitures[id].Detruire(); voitures.Remove(id); pistes.Remove(id); for (int i = 1; i < 4; i++) compagnons.Remove("c" + id + "_" + i); }
            camion = null; foreach (var o in S.orders) if (o.st != "route") { if (!camions.TryGetValue(o.id, out var t)) camions[o.id] = t = new Voiture(P.F, "livraison", racine); var (x, z, ry) = Sur(Trajets[o.st == "part" ? 1 : 0], o.st == "decharge" ? 1 : Math.Min(1, o.u / 260)); t.Poser(x, 0, z, ry); camion = (x, z); } partisI.Clear(); foreach (var c in camions) if (!S.orders.Exists(o => o.id == c.Key)) partisI.Add(c.Key); foreach (var id in partisI) { camions[id].Detruire(); camions.Remove(id); }
        }
        static (double, double, double) Sur(double[] p, double u)
        {
            double L = 0; for (int i = 2; i < p.Length; i += 2) L += U.Hypot(p[i] - p[i - 2], p[i + 1] - p[i - 1]); u *= L; int k = 2; double d = 0; double cap(int i) => Math.Atan2(p[i] - p[i - 2], p[i + 1] - p[i - 1]); for (; k < p.Length; k += 2) { d = U.Hypot(p[k] - p[k - 2], p[k + 1] - p[k - 1]); if (u <= d || k + 2 >= p.Length) break; u -= d; }
            double f = U.Clamp(u / d), r = cap(k), reste = d - u; if (reste < 2.5 && k + 2 < p.Length) r += U.Wrap(cap(k + 2) - r) * .5 * (1 - reste / 2.5); else if (u < 2.5 && k > 2) r += U.Wrap(cap(k - 2) - r) * .5 * (1 - u / 2.5); return (p[k - 2] + (p[k] - p[k - 2]) * f, p[k - 1] + (p[k + 1] - p[k - 1]) * f, r);
        }
        void Caisses(Etat S) { caissesChangees = false; partisI.Clear(); foreach (var c in caisses) if (!S.crates.Exists(q => q.id == c.Key)) partisI.Add(c.Key); foreach (var id in partisI) { caisses[id].SetActive(false); Repere.Detruire(caisses[id]); caisses.Remove(id); } foreach (var c in S.crates) if (!caisses.ContainsKey(c.id)) { var r = P.F.Objet(P.F.C.meubles, Pantin.Caisse(c.k), racine, true); if (!r) continue; r.transform.localPosition = Repere.P(c.x, Relief.H(c.x, c.z) + c.y, c.z); P.F.instances.Suivre(r); caisses[c.id] = r.gameObject; } }
    }
}
