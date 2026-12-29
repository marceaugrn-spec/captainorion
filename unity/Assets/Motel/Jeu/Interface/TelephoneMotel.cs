using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>Applications du motel : équipe, chambres, travaux, restaurant, véhicules.</summary>
    public partial class Telephone
    {
        static readonly Dictionary<string, string> Etats = new Dictionary<string, string> { ["libre"] = "Libre", ["reservee"] = "Réservée", ["occupee"] = "Occupée", ["sale"] = "À nettoyer", ["nettoyage"] = "En nettoyage", ["panne"] = "En panne", ["ruine"] = "À rénover" }; string chambre; int licencie;

        // ---------- personnel ----------
        IEnumerable<object> Personnel()
        {
            yield return H3($"Équipe ({S.staff.Count})"); if (S.staff.Count == 0) yield return T("Tu travailles seul pour l’instant.", "vide");
            foreach (var s in S.staff.ToList())
            {
                yield return Carte(Ligne(UIx.G(s.name), T($"{Db.Roles[s.role].name}, niveau {s.lv}", "petit")), T(Occupation(s), "para"), Ligne("Fatigue", Barre(s.fat, s.fat > .7 ? "mauvais" : s.fat > .4 ? "moyen" : "bon")), Ligne("Efficacité", Math.Round(G.Eff(s) * 100) + " %"), Ligne("Salaire", Kr(s.wage) + " par jour"), T("Horaire", "petit"), Segments(s.shift, v => s.shift = v, Jeu.Shifts.Select((q, i) => (i, q.n)).ToArray()), Bascule(s.on, "En service", v => s.on = v),
                    licencie == s.id ? Bouton($"Confirmer le licenciement ({Kr(s.wage * 2)})", () => { licencie = 0; G.Fire(s.id); Refaire(); }, "cta") : Bouton("Licencier", () => { licencie = s.id; Refaire(); }, "fantome"));
            }
            yield return H3("Candidatures"); foreach (var c in S.pool.ToList()) { var r = Db.Roles[c.role]; bool non = !S.Built(r.req); yield return Carte(Ligne(UIx.G(c.name), T($"{r.name}, niveau {c.lv}", "petit")), T(r.desc, "para"), Boutons(T(Kr(c.wage) + " par jour"), Bouton(non ? "Il faut : " + Bas(Db.Builds[r.req].name) : "Embaucher", () => { G.Hire(c); P.sons.Jouer("bien"); Refaire(); }, "cta mini", null, !non))); } yield return Note("De nouveaux candidats se présentent chaque matin.");
        }
        static string Occupation(Staff s)
        {
            var j = s.job; if (s.st == "off") return s.on ? "Hors service" : "En congé"; if (s.st == "leave") return "Termine sa journée"; if (j == null) return "Attend une tâche"; switch (j.k) { case "desk": return "S’occupe d’un client à la réception"; case "clean": return "Nettoie la chambre " + j.room; case "req": return "Répond à une demande"; case "cut": return "Répare le tableau électrique"; case "fix": return "Répare la chambre " + j.room; case "veh": return "Répare un véhicule"; case "crate": case "store": return "Range les livraisons"; case "snow": return "Déneige les accès"; case "cook": return "Cuisine"; default: return "Sert en salle"; }
        }

        // ---------- chambres ----------
        IEnumerable<object> Chambres()
        {
            if (chambre != null) { foreach (var o in Chambre(chambre)) yield return o; yield break; } var l = B("chambres"); foreach (var id in Plan.RoomIds) { string st = G.Status(id); l.Add(Zone("chambre s-" + st, () => { if (st == "ruine") { Aller("travaux"); return; } chambre = id; appli = ""; Aller("chambres"); }, UIx.G(G.Label(id)), UIx.G(Etats[st], "etat"), st == "ruine" ? null : T($"Confort {Math.Round(G.Comfort(id))} · propreté {Proprete(id)} %", "petit"))); } yield return l;
            yield return H3("Espaces communs"); foreach (var (k, t) in new[] { ("cour", "la cour"), ("accueil", "la réception"), ("abords", "les abords") }) yield return Bouton("Décorer " + t, () => Decorer(k), "fantome plein-l", "brush");
        }
        double Proprete(string id) => Math.Round((1 - G.Dirt(id)) * 100);
        IEnumerable<object> Chambre(string id)
        {
            var r = S.rooms[id]; var g = S.guests.Find(q => q.id == r.guest); yield return Bouton("Toutes les chambres", () => { chambre = null; Refaire(); }, "lien"); yield return H3(G.Label(id)); yield return Ligne("État", Etats[G.Status(id)]); if (g != null) yield return Ligne("Client", $"{g.name}, satisfaction {Math.Round(g.sat)} %"); yield return Ligne("Confort", Barre(G.Comfort(id) / 100)); yield return Ligne("Propreté", Barre(Proprete(id) / 100, Proprete(id) > 90 ? "bon" : "moyen")); yield return Ligne("Température", $"{Virg(r.temp)}° (consigne {r.set:0}°)"); yield return Ligne("Valeur estimée", Kr(G.Worth(id)) + " la nuit"); yield return Bouton("Meubler et décorer", () => Decorer(id), "cta plein-l", "brush"); yield return H3("Sol"); yield return Finitions(Db.Floors, r.floor, v => r.floor = v, id); yield return H3("Murs"); yield return Finitions(Db.Walls, r.wall, v => r.wall = v, id);
        }
        VisualElement Finitions(Dictionary<string, FinishD> l, string actuel, Action<string> regle, string id)
        {
            var o = B("finitions"); foreach (var f in l.Values) { VisualElement e = null; if (f.col != null) { e = B("teinte"); e.style.backgroundColor = Repere.Hex(f.col); } o.Add(Zone("finition" + (f.k == actuel ? " on" : ""), () => { if (f.k == actuel) return; if (!G.Can(f.price)) { Refus("Fonds insuffisants."); return; } if (f.price > 0) G.Pay(-f.price, "Travaux", $"{f.name}, {id}"); regle(f.k); P.motel.Refaire(id); P.sons.Jouer("pose"); Refaire(); }, e, T(f.name), T(f.k == actuel ? "En place" : f.price > 0 ? Kr(f.price) : "Gratuit", "petit"))); } return o;
        }
        void Decorer(string id) { I.Fermer(); if (P.adam.vehicule != null && !P.adam.Descendre()) { I.Avis("Arrête-toi d’abord.", "car"); return; } P.deco.Entrer(id); }

        // ---------- travaux ----------
        IEnumerable<object> Travaux()
        {
            yield return Ligne("Matériaux en réserve", U.Nb(S.Stock("materiaux"))); foreach (var p in S.projects) yield return Carte(Ligne(UIx.G(Db.Builds[p.k].name), T($"fin {Jour(p.end)}, {Temps.Clock(p.end)}", "petit")), Barre(1 - (p.end - S.t) / (Db.Builds[p.k].days * 1440)));
            foreach (var c in Db.Builds.Values.Select(b => b.cat).Distinct()) { var l = Db.Builds.Values.Where(b => b.cat == c && !S.built.Contains(b.k) && !S.projects.Exists(p => p.k == b.k)).ToList(); if (l.Count == 0) continue; yield return H3(c); foreach (var b in l) { string w = G.CanBuild(b.k); yield return Carte(Ligne(UIx.G(b.name), T($"{b.days} jour{s_(b.days)}", "petit")), T($"{Kr(b.price)} et {b.mat} matériaux.", "para"), Boutons(T(w ?? "", "refus"), Bouton("Lancer", () => { if (G.Build(b.k)) { P.sons.Jouer("bien"); I.Avis($"Chantier lancé : {b.name}.", "hammer"); } Refaire(); }, "cta mini", null, w == null))); } }
            yield return Bouton("Changer les sols, les murs et les meubles", () => { chambre = null; Aller("chambres"); }, "lien");
        }

        // ---------- restaurant ----------
        IEnumerable<object> Restaurant()
        {
            if (!S.Built("restaurant")) { yield return T("La Table d’Adam n’est pas encore ouverte.", "vide"); yield return Bouton("Voir les travaux", () => Aller("travaux")); yield break; } bool cu = S.staff.Exists(s => s.role == "cuisine"), se = S.staff.Exists(s => s.role == "service"); yield return Ligne("Commandes en cours", S.food.Count.ToString()); yield return Ligne("Repas servis", U.Nb(S.St("meals"))); if (!cu || !se) yield return Note((!cu ? "Sans cuisinier, c’est toi qui cuisines. " : "") + (!se ? "Sans serveur, c’est toi qui portes les plats." : "")); yield return H3("Carte");
            foreach (var r in Db.Recipes.Values) { var m = S.menu[r.k]; string manque = G.Missing(r.needs); yield return Carte(Bascule(m.on, r.name, v => m.on = v), T(string.Join(", ", r.needs.Select(n => $"{n.n} × {Bas(Db.Products[n.k].name)}")) + $". Servi de {r.h0:0} h à {r.h1:0} h.", "para"), manque != null ? T("Rupture : " + Bas(Db.Products[manque].name), "refus") : null, Ligne("Prix", Pas(m.price, Kr, v => m.price = (int)v, 5, 5, 400))); }
        }

        // ---------- véhicules ----------
        IEnumerable<object> Garage()
        {
            yield return H3("Tes véhicules"); foreach (var v in S.veh.ToList()) { var d = Db.Vehicles[v.k]; yield return Carte(Ligne(UIx.G(d.name), T($"{Math.Ceiling(v.fuel)}/{d.tank:0} L · état {Math.Round(v.hp)} %", "petit")), Boutons(Bouton("Y aller", () => { P.guide = (v.x, v.z, d.name); I.Fermer(); }, "fantome"), S.veh.Count > 1 ? Bouton("Vendre " + Kr(d.price * .5 * (.5 + v.hp / 200)), () => { if (G.SellVehicle(v.id)) P.sons.Jouer("caisse"); else Refus("Vide-le et descends-en d’abord."); Refaire(); }, "fantome") : null)); }
            yield return H3("À vendre"); foreach (var d in Db.Vehicles.Values.Where(d => !S.veh.Exists(v => v.k == d.k))) yield return Carte(Ligne(UIx.G(d.name), T($"{Math.Round(d.vmax * 3.6)} km/h · {d.cargo} caisse{s_(d.cargo)}", "petit")), Boutons(T(d.plow > 0 ? "Dégage le parking en quelques passages." : "", "petit"), Bouton(Kr(d.price), () => { if (G.BuyVehicle(d.k)) { P.sons.Jouer("caisse"); I.Avis($"{d.name} livré au motel.", "car"); } else Refus("Plus de place pour garer."); Refaire(); }, "cta mini", null, S.money >= d.price)));
        }
    }
}
