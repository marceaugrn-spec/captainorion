using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Motel.Vue.Fiches;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>
    /// Continuer une partie commencée ailleurs. L'iPhone sépare les données de chaque icône et de Safari :
    /// si l'ancienne partie est visible d'ici, elle est proposée directement ; sinon elle voyage par copier-coller.
    /// </summary>
    public class Reprises
    {
        readonly Interface I; readonly Partie P; List<Sauvegarde.Resume> anciennes; public Reprises(Interface i, Partie p) { I = i; P = p; }
        static string Quand(Sauvegarde.Resume r) => $"{Temps.DayName(Temps.Day(r.t))} à {Temps.Clock(r.t)}, {Kr(r.argent)}";

        /// <summary>Parties de la première version du jeu gardées par ce navigateur, la plus récente d'abord.</summary>
        List<Sauvegarde.Resume> Anciennes => anciennes ??= Enumerable.Range(1, 3).Select(i => Sauvegarde.Comprendre(Natif.Ancienne(i))).Where(r => r != null).OrderByDescending(r => r.quand).ToList();
        /// <summary>L'ancienne partie à proposer sur l'écran titre, tant qu'elle n'a pas été reprise.</summary>
        public Sauvegarde.Resume AProposer() { if (Anciennes.Count == 0) return null; var ici = Sauvegarde.Lister().Where(r => r != null).Select(r => r.etat.gid).ToHashSet(); return Anciennes.Find(r => !ici.Contains(r.etat.gid)); }
        public IEnumerable<object> Liste()
        {
            if (Anciennes.Count > 0) { yield return H3("Parties de l’ancienne version"); foreach (var r in Anciennes) yield return Zone("emplacement", () => Proposer(r), G("Reprendre ici"), T(Quand(r)), T("Enregistré le " + r.quand.ToString("d MMMM à HH:mm", U.Fr), "petit")); }
            yield return H3("Partie d’une autre icône ou de Safari"); yield return Bouton("Copier ou coller une partie", Transferer, "fantome plein-l");
        }
        public void Proposer(Sauvegarde.Resume r)
        {
            I.Montrer(Fiche("Reprendre cette partie ?", new object[] { Ligne("Jour", T(Temps.DayName(Temps.Day(r.t)))), Ligne("Caisse", Kr(r.argent)), Ligne("Réputation", T($"{Math.Round(r.rep, 1).ToString(U.Fr)} étoiles sur 5")), Ligne("Travaux terminés", T(r.etat.built.Count.ToString())), Ligne("Équipe", T(r.etat.staff.Count.ToString())), Note("L’autre version garde sa propre copie : rien n’y est effacé.") }, new object[] { Bouton("Annuler", I.Fermer, "fantome"), Bouton("Reprendre", () => Placer(r)) }, I.Fermer));
        }
        void Placer(Sauvegarde.Resume r)
        {
            if (P.mode == "jeu") P.Enregistrer(); var l = Sauvegarde.Lister(); int i = Array.FindIndex(l, q => q == null); if (i >= 0) { P.Commencer(r.etat, i + 1); return; }
            I.Montrer(Fiche("Quel emplacement remplacer ?", Enumerable.Range(1, 3).Select(k => (object)Zone("emplacement", () => P.Commencer(r.etat, k), G("Emplacement " + k), T(Quand(l[k - 1])))), new object[] { Bouton("Annuler", I.Fermer, "fantome") }));
        }

        /// <summary>Partie à emporter : celle en cours, sinon la dernière jouée.</summary>
        string AEmporter() { if (P.mode == "jeu") { P.Enregistrer(); return Sauvegarde.Emballer(P.G.S); } int d = Sauvegarde.Derniere; var r = d > 0 ? Sauvegarde.Lire(d) : null; return r == null ? "" : Sauvegarde.Emballer(r.etat); }
        public void Transferer()
        {
            string b = AEmporter(); if (Natif.Web) { Natif.Transfert(b); I.menus.ecran.schedule.Execute(Attendre).Every(200).Until(() => Natif.TransfertEtat == 0); return; }
            var n = Note("La partie copiée peut être collée dans une autre version du jeu."); I.Montrer(Fiche("Copier ou coller une partie", new object[] { Bouton("Coller la partie copiée", () => Recu(GUIUtility.systemCopyBuffer), "cta plein-l"), b == "" ? null : Bouton("Copier ma partie", () => { GUIUtility.systemCopyBuffer = Sauvegarde.Code(b); n.text = "Partie copiée."; }, "fantome plein-l"), n }, null, I.Fermer));
        }
        void Attendre() { if (Natif.TransfertEtat == 2) Recu(Natif.Colle()); }
        void Recu(string t) { var r = Sauvegarde.Comprendre(t); if (r != null) Proposer(r); else I.Montrer(Fiche("Partie introuvable", new object[] { T("Ce texte n’est pas une partie du Motel d’Adam, ou il en manque un morceau. Retourne la copier, puis colle-la ici.", "para") }, new object[] { Bouton("D’accord", I.Fermer) }, I.Fermer)); }
    }
}
