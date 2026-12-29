using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>Téléphone d'Adam : toutes les applications de gestion. Chaque application rend la liste de ses éléments.</summary>
    public partial class Telephone
    {
        static readonly (string k, string nom, string icone)[] Applis = { ("resa", "Réservations", "cal"), ("messages", "Messages", "msg"), ("banque", "Banque", "bank"), ("commandes", "Commandes", "cart"), ("personnel", "Personnel", "team"), ("chambres", "Chambres", "bed"), ("travaux", "Travaux", "hammer"), ("restaurant", "Restaurant", "pot"), ("carte", "Carte", "map"), ("meteo", "Météo", "sun"), ("stats", "Statistiques", "chart"), ("objectifs", "Objectifs", "target"), ("reserve", "Réserve", "box"), ("garage", "Véhicules", "car") };
        readonly Interface I; readonly Partie P; Jeu G => P.G; Etat S => P.G.S; string appli; ScrollView corps; Label titre; Button retour; public string Appli => appli;
        public Telephone(Interface i, Partie p) { I = i; P = p; }
        public void Ouvrir(string app)
        {
            corps = new ScrollView(ScrollViewMode.Vertical).Classe("tel-corps"); corps.horizontalScrollerVisibility = corps.verticalScrollerVisibility = ScrollerVisibility.Hidden; titre = Titre("", "t3"); retour = Zone("croix", () => Aller(null), new Icone("back", 20)); appli = null; chambre = null; I.Montrer(B("telephone", B("entete tel-e", retour, titre, Zone("croix", I.Fermer, new Icone("x", 20))), corps), () => appli = null, "cote"); Aller(app);
        }
        public void Aller(string app)
        {
            bool meme = appli == app; var y = corps.scrollOffset; appli = app; string nom = null; foreach (var a in Applis) if (a.k == app) nom = a.nom; titre.text = app == "magasin" ? "Magasin du village" : nom ?? $"{Temps.Clock(S.t)}, {Temps.DayName(Temps.Day(S.t))}"; retour.style.visibility = app != null && app != "magasin" ? Visibility.Visible : Visibility.Hidden; corps.contentContainer.Clear(); corps.Avec(Contenu(app)); var c = corps; if (meme) c.schedule.Execute(() => c.scrollOffset = y).StartingIn(20); else c.scrollOffset = Vector2.zero;
        }
        IEnumerable<object> Contenu(string a)
        {
            switch (a)
            {
                case "resa": return Reservations(); case "messages": return Messages(); case "banque": return Banque(); case "commandes": return Commandes(); case "personnel": return Personnel(); case "chambres": return Chambres(); case "travaux": return Travaux(); case "restaurant": return Restaurant();
                case "carte": return Plan_(); case "meteo": return Meteo(); case "stats": return Statistiques(); case "objectifs": return Objectifs(); case "reserve": return Reserve(); case "garage": return Garage(); case "magasin": return Magasin(); default: return Accueil();
            }
        }
        void Refaire() => Aller(appli); void Refus(string t) { I.Avis(t, "angry"); P.sons.Jouer("mal"); } static string s_(double n) => n > 1 ? "s" : ""; static string Maj(string t) => char.ToUpper(t[0]) + t.Substring(1); static string Jour(double t) => Temps.DayName(Temps.Day(t)); static string Bas(string t) => char.ToLower(t[0]) + t.Substring(1); static string Court(int d) => Temps.DayName(d).Split(' ')[0];

        IEnumerable<object> Accueil()
        {
            var n = new Dictionary<string, int> { ["messages"] = S.msgs.Count(m => !m.read), ["resa"] = S.res.Count(b => b.st == "demande"), ["chambres"] = Plan.RoomIds.Count(id => G.Status(id) == "sale" || G.Status(id) == "panne") }; var g = B("grille"); int i = 0;
            foreach (var a in Applis) { string k = a.k; int q = n.TryGetValue(k, out var v) ? v : 0; g.Add(Zone("appli", () => Aller(k), B("tuile c" + i++ % 3, new Icone(a.icone, 25), q > 0 ? UIx.G(q.ToString(), "badge") : null), T(a.nom, "appli-t"))); } yield return g;
        }

        // ---------- réservations ----------
        int deplace;
        IEnumerable<object> Reservations()
        {
            int d = Temps.Day(S.t); var dem = S.res.Where(b => b.st == "demande").ToList(); if (dem.Count > 0) { yield return H3("Demandes"); foreach (var b in dem) yield return Carte(Ligne(UIx.G(b.name), T(b.src == "web" ? "Site internet" : "Téléphone", "petit")), T($"{Db.Profiles[b.prof].name}, {b.party} pers. {Maj(Temps.DayName(b.d0))}, {b.nights} nuit{s_(b.nights)}, {Kr(b.price * b.nights)}.", "para"), Reponse(b)); }
            yield return H3("Calendrier"); yield return Calendrier(d); var sel = S.res.Find(b => b.id == deplace); if (sel != null) yield return Carte(Ligne(UIx.G(sel.name), T(Db.Profiles[sel.prof].name, "petit")), T($"Du {Temps.DayName(sel.d0)} au {Temps.DayName(sel.d1)}, {sel.party} pers., {Kr(sel.price)} la nuit, {(sel.paid ? "payé" : "à encaisser à l’arrivée")}.", "para"), Note(sel.st == "prevu" || sel.st == "demande" ? "Touche une case libre pour changer de chambre." : "Client sur place.")); else yield return Note("Touche une réservation pour voir le détail ou la déplacer.");
            yield return H3("Prix par nuit"); foreach (var t in Db.TypeKeys) { var ids = Plan.RoomIds.Where(id => S.rooms[id].open && Plan.Rooms[id].type == t).ToList(); if (ids.Count == 0) continue; double w = Math.Round(ids.Average(id => G.Worth(id)) / 10) * 10; yield return Ligne(Double(Db.Types[t], "Valeur estimée " + Kr(w)), Pas(S.prices[t], Kr, v => S.prices[t] = (int)v, 10, 80, 3000)); }
            yield return Bascule(S.auto, "Accepter seul les demandes du site", v => S.auto = v);
        }
        VisualElement Reponse(Resa b) => Boutons(Bouton("Refuser", () => { G.Answer(b.id, false); Refaire(); }, "fantome"), Bouton("Accepter", () => { if (G.Answer(b.id, true)) P.sons.Jouer("bien"); else Refus("Plus de chambre libre à ces dates."); Refaire(); }));
        VisualElement Calendrier(int d)
        {
            const int N = 7; var o = B("cal"); var tete = B("cal-l", B("cal-n")); for (int i = 0; i < N; i++) tete.Add(B("cal-j" + (i == 0 ? " ici" : ""), T(Court(d + i), "petit"), UIx.G(((d + i) % Db.DaysPerSeason + 1).ToString()))); o.Add(tete); var sel = S.res.Find(b => b.id == deplace);
            foreach (var id in Plan.RoomIds) { if (!S.rooms[id].open) continue; var l = B("cal-l", UIx.G(id, "cal-n")); for (int i = 0; i < N; i++) { var b = S.res.Find(q => q.room == id && q.st != "fini" && q.st != "annule" && q.d0 <= d + i && q.d1 > d + i); if (b != null) { bool debut = b.d0 == d + i || i == 0; l.Add(Zone($"case prise r-{b.st}" + (b.id == deplace ? " sel" : ""), () => { deplace = deplace == b.id ? 0 : b.id; Refaire(); }, debut ? T(b.name.Split(' ')[0], "case-t") : null)); } else l.Add(Zone("case", () => { if (sel == null || sel.st != "prevu" && sel.st != "demande") return; if (G.Assign(sel, id)) { deplace = 0; P.sons.Jouer("pose"); } else Refus("Chambre prise sur ces dates."); Refaire(); })); } o.Add(l); } return o;
        }

        // ---------- messages ----------
        IEnumerable<object> Messages()
        {
            if (S.msgs.Count == 0) { yield return T("Aucun message.", "vide"); yield break; } foreach (var m in S.msgs.ToList())
            {
                var b = m.res != 0 ? S.res.Find(q => q.id == m.res) : null; var g = m.req != 0 ? S.guests.Find(q => q.id == m.req && q.req != null) : null; var pl = m.compl != 0 ? S.guests.Find(q => q.id == m.compl && q.st == "act") : null; int d = Temps.Day(m.t); bool neuf = !m.read; m.read = true; VisualElement geste = null; if (pl != null && S.Flag("geste" + m.id) == 0) { int moitie = (int)Math.Round(G.ResOf(pl).price * .5); void Offrir(bool r) { if (G.Compensate(pl.id, r)) { S.flags["geste" + m.id] = 1; P.sons.Jouer("bien"); I.Avis(r ? $"{pl.name} apprécie le geste." : $"{pl.name} accepte tes excuses.", "star"); } else Refus("Fonds insuffisants."); Refaire(); } geste = Boutons(Bouton("S’excuser", () => Offrir(false), "fantome"), Bouton($"Rembourser {Kr(moitie)}", () => Offrir(true))); }
                yield return Carte(Ligne(UIx.G(m.from), T((d == Temps.Day(S.t) ? "" : Temps.DayName(d) + " ") + Temps.Clock(m.t), "petit")), T(m.text, "para"), b != null && b.st == "demande" ? Reponse(b) : null, geste, g != null ? Note(g.req.k == "chocolat" ? "Prépare le chocolat à la réception, puis apporte-le." : "Prends l’article dans la réserve, puis apporte-le.") : null).Classe(neuf ? "neuf" : "");
            }
        }

        // ---------- banque ----------
        int pret = 5000;
        IEnumerable<object> Banque()
        {
            yield return B("gros", T("Compte du motel", "petit"), UIx.G(Kr(S.money), "gros-n" + (S.money < 0 ? " rouge" : ""))); yield return H3("Aujourd’hui"); yield return Ligne("Recettes", "+" + Kr(S.today.Values.Where(v => v > 0).Sum()), "plus"); yield return Ligne("Dépenses", Kr(S.today.Values.Where(v => v < 0).Sum())); yield return Ligne("Salaires à minuit", Kr(-S.staff.Sum(q => q.wage))); yield return Ligne("Énergie et eau à minuit", Kr(-(S.power.kwh * 1.6 + S.power.water * .06)));
            if (S.days.Count > 0) { var l = S.days.Skip(Math.Max(0, S.days.Count - 10)).ToList(); double m = Math.Max(1, l.Max(q => Math.Abs(q.inc + q.outc))); var g = B("histo"); foreach (var q in l) { double v = q.inc + q.outc; var haut = B("h-haut"); var bas = B("h-bas"); var b = B("h-b " + (v > 0 ? "vert" : "rouge")); b.style.height = Length.Percent((float)(Math.Abs(v) / m * 100)); (v > 0 ? haut : bas).Add(b); g.Add(B("h-c", haut, bas, T((q.d % Db.DaysPerSeason + 1).ToString(), "petit"))); } yield return H3("Résultat des 10 derniers jours"); yield return g; var h = l[l.Count - 1]; yield return Ligne("Hier", Kr(h.inc + h.outc)); yield return Ligne("Remplissage hier", Math.Round(h.occ * 100) + " %"); }
            if (S.months.Count > 0) { yield return H3("Bilans mensuels"); foreach (var m in S.months.AsEnumerable().Reverse().Take(6)) yield return Ligne($"{Db.Seasons[m.m % 4].name}, année {m.m / 4 + 1}", Kr(m.inc + m.outc)); } yield return H3("Prêt");
            if (S.loan != null) { yield return Ligne("Reste à rembourser", Kr(S.loan.left)); yield return Ligne("Échéance par jour", Kr(S.loan.day)); yield return Bouton("Tout rembourser", () => { G.Repay(); Refaire(); }, "cta", null, G.Can(S.loan.left)); }
            else { int max = G.LoanMax(); pret = Math.Min(pret, max); var n = Note(""); void Dit() => n.text = $"Remboursé en 20 jours, {Kr(pret * 1.12 / 20)} par jour. Coût du prêt : {Kr(pret * .12)}."; Dit(); yield return Ligne("Montant", Pas(pret, Kr, v => { pret = (int)v; Dit(); }, 1000, 1000, max)); yield return n; yield return Bouton("Emprunter", () => { G.Borrow(pret); P.sons.Jouer("caisse"); Refaire(); }); }
            yield return H3("Historique"); foreach (var t in S.tx.Take(40)) yield return Ligne(Double(t.label, $"{Jour(t.t)}, {Temps.Clock(t.t)} · {t.cat}"), (t.n > 0 ? "+" : "") + Kr(t.n), t.n > 0 ? "plus" : "");
        }

        // ---------- stocks ----------
        readonly Dictionary<string, int> panier = new Dictionary<string, int>(); static IEnumerable<string> Rayons => Db.Products.Values.Select(p => p.cat).Distinct();
        IEnumerable<object> Commandes()
        {
            foreach (var q in S.orders) yield return Carte(Ligne(UIx.G("Livraison en cours"), T(q.st == "route" ? "vers " + Temps.Clock(q.eta) : q.st == "decharge" ? "au quai" : "en vue", "petit")), T(string.Join(", ", q.cart.Select(e => $"{e.Value} × {Db.Products[e.Key].name}")), "para"), q.late ? Note("Retardée par la neige ou le blizzard.") : null); if (S.crates.Count > 0) yield return Note($"{S.crates.Count} caisse{s_(S.crates.Count)} à ranger devant la réserve.");
            Button b = null; void Total() { var c = G.OrderCost(panier); b.Q<Label>().text = c.n > 0 ? $"Commander {c.n} caisse{s_(c.n)} : {Kr(c.goods + c.fee)}" : "Choisis des caisses"; b.SetEnabled(c.n > 0 && G.Can(c.goods + c.fee)); } b = Bouton("", () => { if (!G.PlaceOrder(panier)) return; panier.Clear(); P.sons.Jouer("caisse"); I.Avis("Commande envoyée. Le camion est en route.", "cart"); Refaire(); }, "cta plein-l"); Total();
            yield return b; yield return Note("Transport compris. Au magasin du village, c’est 12 % moins cher."); foreach (var r in Rayons) { yield return H3(r); foreach (var p in Db.Products.Values.Where(p => p.cat == r)) yield return Ligne(Double(p.name, $"Stock {U.Nb(S.Stock(p.k))} · caisse de {p.unit} : {Kr(p.price * p.unit)}"), Pas(panier.TryGetValue(p.k, out var n) ? n : 0, v => v.ToString("0", U.Fr), v => { if (v > 0) panier[p.k] = (int)v; else panier.Remove(p.k); Total(); }, 1, 0, 20)); }
        }
        IEnumerable<object> Magasin()
        {
            int n = P.activites.PlacesLibres; yield return Note(n > 0 ? $"Place pour {n} caisse{s_(n)} (véhicule garé à côté ou dans tes bras)." : "Plus de place : gare un véhicule près du magasin ou vide-le."); foreach (var p in Db.Products.Values) { int prix = G.DirectPrice(p.k); yield return Ligne(Double(p.name, $"Stock {U.Nb(S.Stock(p.k))} · caisse de {p.unit}"), Bouton(Kr(prix), () => { P.activites.Acheter(p.k); Refaire(); }, "cta mini", null, n > 0 && S.money >= prix)); }
        }
        IEnumerable<object> Reserve()
        {
            var c = S.player.carry; yield return Ligne("Dans les bras d’Adam", c == null ? "Rien" : c.t == "pelle" ? "Pelle" : c.t == "crate" ? "Caisse : " + Db.Products[c.k].name : c.t == "plate" ? "Un plat à servir" : Db.Products[c.k].name); yield return Bouton("Commander", () => Aller("commandes"), "cta plein-l"); foreach (var r in Rayons) { yield return H3(r); foreach (var p in Db.Products.Values.Where(p => p.cat == r)) yield return Ligne(p.name, U.Nb(S.Stock(p.k)), S.Stock(p.k) < p.unit * .15 ? "bas" : ""); }
        }
    }
}
