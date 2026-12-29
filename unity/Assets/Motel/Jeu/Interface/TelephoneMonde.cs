using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>Applications tournées vers l'extérieur : carte, météo, statistiques, objectifs.</summary>
    public partial class Telephone
    {
        IEnumerable<object> Plan_()
        {
            yield return new CarteDuMonde(P); yield return H3("Se faire guider"); Button Aller_(string t, double x, double z, string nom) => Bouton(t, () => { P.guide = (x, z, nom); I.Fermer(); }, "fantome plein-l"); yield return Aller_("Motel d’Adam", 0, 16, "Motel d’Adam"); foreach (var q in Db.Places.Values) { bool vu = S.found.Contains(q.k); yield return Aller_(vu ? q.name : $"Lieu inconnu, {Math.Round(U.Hypot(q.x - P.adam.x, q.z - P.adam.z))} m", q.x, q.z, vu ? q.name : "Lieu inconnu"); } yield return Note("Les carrés sont tes véhicules, la flèche bleue est Adam.");
        }
        IEnumerable<object> Meteo()
        {
            var w = S.weather; var W = Db.Weather[w.k]; yield return B("gros", new Icone(Interface.Meteo(w.k), 44), UIx.G($"{Math.Round(Temps.OutTemp(S))}°", "gros-n"), T($"{W.name}, {Temps.Season(S.t).name.ToLowerInvariant()}", "petit")); if (w.k == "clair") yield return Note("Ciel dégagé : une aurore boréale est possible cette nuit."); double t = w.until; yield return H3("Prévisions");
            foreach (var n in w.next.Take(5)) { yield return Ligne(B("meteo-l", new Icone(Interface.Meteo(n.k), 20), T(Db.Weather[n.k].name)), $"dès {(Temps.Day(t) == Temps.Day(S.t) ? "" : Court(Temps.Day(t)) + " ")}{Temps.Clock(t)}"); t += n.h * 60; } yield return H3("Neige et énergie"); double q = G.SnowAvg(); yield return Ligne("Neige sur le parking", Barre(q, q > .5 ? "mauvais" : q > .25 ? "moyen" : "bon")); yield return Ligne("Courant", S.power.cut > 0 ? G.elec ? "Coupure, groupe en marche" : "Coupure en cours" : "Normal"); yield return Ligne("Consommation électrique", Virg(G.kw) + " kW"); yield return Ligne("Bûches pour la chaudière", U.Nb(S.Stock("bois")), S.Stock("bois") < 8 ? "bas" : "");
            if (S.Built("eolienne")) yield return Ligne("Éolienne", Virg(G.WindPower()) + " kW"); if (S.Built("groupe")) { yield return Bascule(S.power.gen, "Groupe électrogène prêt", v => S.power.gen = v); yield return Ligne("Gasoil du groupe", $"{Math.Round(S.power.tank)} L"); } if (S.ev != null) { yield return H3("Événement"); yield return T(S.ev.t + ".", "para"); }
        }
        IEnumerable<object> Statistiques()
        {
            yield return B("gros", new Etoiles(S.rep, 24), UIx.G(Virg(S.rep), "gros-n"), T($"{U.Nb(S.St("guests"))} client{s_(S.St("guests"))} accueilli{s_(S.St("guests"))}", "petit")); yield return H3("Excursions"); int f = S.found.Count; if (f >= 2) { yield return Bascule(S.excOn, "Proposer des excursions aux clients", v => S.excOn = v); yield return Ligne("Prix par personne", Pas(S.excPrice, Kr, v => S.excPrice = (int)v, 20, 60, 600)); } else yield return Note($"Découvre au moins 2 lieux avec le pick-up pour vendre des excursions ({f}/2).");
            yield return H3("Carnet d’animaux"); foreach (var a in Db.Animals.Values) yield return Ligne(a.name, S.journal.TryGetValue(a.k, out var n) ? $"{n} photo{s_(n)}" : "Pas encore vu"); yield return H3("Chiffres"); yield return Ligne("Chiffre d’affaires", Kr(S.St("earn"))); yield return Ligne("Kilomètres", Virg(S.St("km"))); yield return Ligne("Neige déblayée", U.Nb(S.St("snow")) + " m³"); yield return Ligne("Poissons", U.Nb(S.St("fish"))); yield return Ligne("Réparations", U.Nb(S.St("repairs")));
            yield return H3("Avis des clients"); if (S.reviews.Count == 0) yield return T("Les avis arrivent après les premiers départs.", "vide"); foreach (var r in S.reviews.Take(20)) yield return Carte(Ligne(UIx.G(r.name), new Etoiles(r.stars)), T(r.txt, "para"), T($"{Db.Profiles[r.prof].name}, {Jour(r.t)}", "petit"));
        }
        IEnumerable<object> Objectifs()
        {
            var H = Jeu.Story; var s = S.story < H.Length ? H[S.story] : null; yield return H3($"Histoire du motel ({S.story}/{H.Length})"); if (s == null) yield return T("Tous les objectifs sont atteints. Le palace est à toi.", "para"); else { var c = Carte(Ligne(UIx.G(s.t), T("+" + Kr(s.r), "petit")), string.IsNullOrEmpty(s.h) ? null : T(s.h, "para")); if (s.p != null) { var (a, b) = s.p(G); c.Add(Note($"{(b == Math.Floor(b) ? Math.Floor(a).ToString("0", U.Fr) : Virg(a))} sur {b.ToString("0.#", U.Fr)}")); } yield return c; }
            foreach (var (o, t) in new[] { (S.daily, "Objectif du jour"), (S.weekly, "Objectif de la semaine") }) if (o != null) { yield return H3(t); yield return Carte(Ligne(UIx.G(o.t), T(o.done ? "Réussi" : "+" + Kr(o.r), "petit")), Barre(o.done ? 1 : (S.St(o.k) - o.s) / o.n, "bon")).Classe(o.done ? "ok" : ""); } yield return H3($"Succès ({S.ach.Count}/{Jeu.Ach.Length})"); foreach (var a in Jeu.Ach) yield return B("succes" + (S.ach.ContainsKey(a.k) ? " ok" : ""), new Icone("star", 20), Double(a.name, a.desc, true));
        }
    }

    /// <summary>Carte de la vallée, dessinée à partir des vraies positions du monde.</summary>
    public class CarteDuMonde : VisualElement
    {
        readonly Partie P; const float L = 380, H = 338, K = .9f; static Vector2 V(double x, double z) => new Vector2((float)(L / 2 + (x - 15) * K), (float)(158 + (z - 8) * K)); static readonly Color Eau = Repere.Hex("#a5bdd4"), Bleu = Repere.Hex("#17315a");
        public CarteDuMonde(Partie p)
        {
            P = p; this.Classe("carte-monde"); pickingMode = PickingMode.Ignore; style.width = L; style.height = H; generateVisualContent += Dessiner; void Nom(string t, Vector2 q, string cl = "") { var l = UIx.G(t, "lieu " + cl); l.style.left = q.x - 70; l.style.top = q.y; Add(l); } Nom("Motel d’Adam", V(0, -24) - new Vector2(0, 17)); foreach (var q in Db.Places.Values) { bool vu = p.G.S.found.Contains(q.k); if (!vu) Nom("?", V(q.x, q.z) - new Vector2(0, 8), "blanc"); Nom(vu ? q.name : "Lieu inconnu", V(q.x, q.z) + new Vector2(0, 9)); }
        }
        static void Rond(Painter2D p, Vector2 c, float r, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(c, r, 0, 360); p.Fill(); }
        static void Carre(Painter2D p, Vector2 a, Vector2 b, Color col, Color? bord = null) { p.fillColor = col; p.BeginPath(); p.MoveTo(a); p.LineTo(new Vector2(b.x, a.y)); p.LineTo(b); p.LineTo(new Vector2(a.x, b.y)); p.ClosePath(); p.Fill(); if (bord != null) { p.strokeColor = bord.Value; p.lineWidth = 1.6f; p.Stroke(); } }
        void Dessiner(MeshGenerationContext c)
        {
            var p = c.painter2D; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.strokeColor = Repere.Hex("#c5d5e4"); p.lineWidth = 1.5f; for (int i = 0; i < 26; i++) { var a = new Vector2(i * 83 % L, i * 51 % H); p.BeginPath(); p.MoveTo(a); p.QuadraticCurveTo(a + new Vector2(18, -7), a + new Vector2(39, 0)); p.Stroke(); }
            foreach (var f in Relief.Forets) Rond(p, V(f[0], f[1]), (float)f[2] * K, new Color(.56f, .68f, .62f, .4f)); void Trait(Vector2 a, Vector2 b, float w, string col) { p.strokeColor = Repere.Hex(col); p.lineWidth = w; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); } Trait(V(-196, 40), V(224, 40), 8, "#5d6b7c"); for (int i = 0; i < 28; i++) Trait(V(-190 + i * 15, 40), V(-183 + i * 15, 40), 1, "#ffffff"); foreach (var t in Relief.Pistes) for (int i = 2; i < t.Length; i += 2) { var a = V(t[i - 2], t[i - 1]); var b = V(t[i], t[i + 1]); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 7)); for (int k = 0; k < n; k++) Rond(p, Vector2.Lerp(a, b, (k + .5f) / n), 1.7f, Repere.Hex("#8ea3b8")); }
            var S = P.G.S; Rond(p, V(Db.Places["lac"].x, Db.Places["lac"].z), 30 * K, Eau); Carre(p, V(-18, -24), V(18, 12), Repere.Hex("#a63a2e")); Carre(p, V(-7, -13), V(7, 1), Repere.Hex("#f2f6fa")); foreach (var q in Db.Places.Values) Rond(p, V(q.x, q.z), 8, Repere.Hex(!S.found.Contains(q.k) ? "#8b9bb0" : q.k == "lac" ? "#2c6f9e" : q.k == "station" ? "#b3322b" : q.k == "village" ? "#a3601f" : "#4a5c78")); foreach (var v in S.veh) { var o = V(v.x, v.z); Carre(p, o - Vector2.one * 3.4f, o + Vector2.one * 3.4f, Repere.Hex(Db.Vehicles[v.k].col), Repere.Hex("#1d2b45")); }
            var m = V(P.adam.x, P.adam.z); float g = (float)P.adam.lacet, cs = Mathf.Cos(Mathf.PI - g), sn = Mathf.Sin(Mathf.PI - g); Vector2 R(float x, float y) => m + new Vector2(x * cs - y * sn, x * sn + y * cs); p.BeginPath(); p.MoveTo(R(0, -11)); p.LineTo(R(7, 7)); p.LineTo(R(0, 4)); p.LineTo(R(-7, 7)); p.ClosePath(); p.fillColor = Bleu; p.strokeColor = Color.white; p.lineWidth = 2; p.Stroke(); p.Fill();
        }
    }
}
