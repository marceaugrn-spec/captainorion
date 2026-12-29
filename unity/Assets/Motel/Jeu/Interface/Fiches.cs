using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>Fenêtres ouvertes depuis le monde : comptoir de réception et chauffage d'une chambre.</summary>
    public class Fiches
    {
        readonly Interface I; readonly Partie P; public Fiches(Interface i, Partie p) { I = i; P = p; }
        public static VisualElement Fiche(string titre, IEnumerable<object> corps, IEnumerable<object> pied = null, Action ferme = null, string sous = null)
        {
            var d = new ScrollView(ScrollViewMode.Vertical).Classe("corps"); d.horizontalScrollerVisibility = ScrollerVisibility.Hidden; d.verticalScrollerVisibility = ScrollerVisibility.Hidden; d.Avec(corps); return B("fiche", B("entete", B("entete-t", Titre(titre, "t2"), sous != null ? T(sous, "sous") : null), ferme != null ? Zone("croix", ferme, new Icone("x", 20)) : null), d, pied != null ? B("pied", pied) : null);
        }
        static string S(int n) => n > 1 ? "s" : "";

        public void Comptoir(Guest g)
        {
            var G = P.G; var b = G.ResOf(g); void Fin() => G.deskBusy = 0; if (b == null) { Fin(); return; } string qui = $"{Db.Profiles[g.prof].name}, {g.party} personne{S(g.party)}"; void Saluer(float t) { P.adam.emote = Pose.Salue; P.adam.emoteT = t; } if (g.q == "out") Depart(g, b, qui, Fin, Saluer); else Arrivee(g, b, qui, Fin, Saluer);
        }
        void Depart(Guest g, Resa b, string qui, Action fin, Action<float> saluer)
        {
            var G = P.G; int n = Math.Max(0, g.extra); I.Montrer(Fiche("Départ de " + g.name, new object[] { Ligne(G.Label(g.room), T($"{b.nights} nuit{S(b.nights)}, déjà réglé")), Ligne("Extras (restaurant, services)", Kr(n)), Ligne("Satisfaction", Barre(g.sat / 100, g.sat > 60 ? "bon" : g.sat > 35 ? "moyen" : "mauvais")) }, new object[] { Bouton(n > 0 ? "Encaisser " + Kr(n) : "Rendre la caution", () => { int e = G.CheckOut(g, "adam"); P.sons.Jouer("caisse"); I.Fermer(); I.Avis($"{g.name} a laissé {e} étoile{S(e)}.", "star"); saluer(1.6f); }) }, I.Fermer, qui), fin);
        }
        void Arrivee(Guest g, Resa b, string qui, Action fin, Action<float> saluer)
        {
            var G = P.G; var l = G.RoomsFor(g).OrderByDescending(id => id == b.room).ThenBy(id => G.Dirt(id)).ToList(); string sel = l.Find(id => id == b.room && G.Dirt(id) < .06) ?? l.Find(id => G.Dirt(id) < .06) ?? l.FirstOrDefault(); var choix = B("chambres"); Button ok = null; ok = Bouton("", () =>
            {
                bool paye = !b.paid; G.CheckIn(g, sel, "adam"); I.Fermer(); if (g.st == "tocar") I.Avis($"{g.name} trouve la chambre trop chère et repart.", "angry"); else { P.sons.Jouer(paye ? "caisse" : "bien"); I.Avis($"{g.name} : {G.Label(sel)}.", "key"); } saluer(1.8f);
            });
            void Dessiner()
            {
                choix.Clear(); foreach (var id in l) { var r = G.S.rooms[id]; bool sale = G.Dirt(id) > .06; choix.Add(Zone("chambre" + (id == sel ? " sel" : ""), () => { sel = id; Dessiner(); }, G_(G.Label(id)), T($"{Kr(b.paid ? b.price : G.Price(id))} la nuit"), T($"Confort {Math.Round(G.Comfort(id))} · {Math.Round(r.temp)}°", "petit"), sale ? UIx.G("À nettoyer", "etat rouge") : id == b.room ? UIx.G("Réservée", "etat") : null, !r.radOk ? UIx.G("Radiateur en panne", "etat rouge") : null, !r.plumb ? UIx.G("Canalisation gelée", "etat rouge") : null)); }
                if (sel != null) ok.Q<Label>().text = b.paid ? "Donner la clé" : $"Encaisser {Kr(G.Price(sel) * b.nights)} et donner la clé";
            }
            Dessiner(); I.Montrer(Fiche("Arrivée de " + g.name, new object[] { Ligne(b.src == "direct" ? "Sans réservation" : "Réservé : " + (b.room != null ? G.Label(b.room) : Db.Types[b.type]), T($"{b.nights} nuit{S(b.nights)}")), Ligne("Paiement", b.paid ? "Déjà réglé en ligne" : $"Budget d’environ {Kr(Math.Round(g.budget / 50.0) * 50)} la nuit"), l.Count > 0 ? choix : (object)T("Aucune chambre libre à ces dates. Rénove une chambre ou attends un départ.", "vide") }, new object[] { Bouton("Refuser", () => { G.Refuse(g); I.Fermer(); }, "fantome"), l.Count > 0 ? ok : null }, I.Fermer, qui), fin, "large");
        }
        static Label G_(string t) => UIx.G(t);
        public void Chauffage(string id)
        {
            var r = P.G.S.rooms[id]; I.Montrer(Fiche("Chauffage, " + P.G.Label(id).ToLowerInvariant(), new object[] { Ligne("Température actuelle", Virg(r.temp) + "°"), Ligne("Consigne", Pas(r.set, v => v.ToString("0", U.Fr) + "°", v => r.set = v, 1, 12, 26)), Bascule(r.rad, "Chauffage en marche", v => r.rad = v), Note("Les clients dorment bien entre 19° et 24°. La chaudière brûle des bûches ; sans bûches, tout passe à l’électricité, plus chère.") }, null, I.Fermer));
        }
    }
}
