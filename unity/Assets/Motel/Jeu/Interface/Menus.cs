using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Motel.Vue.Fiches;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>Écran titre, choix de l'emplacement, pause, paramètres, crédits.</summary>
    public class Menus
    {
        readonly Interface I; readonly Partie P; public readonly VisualElement ecran, interieur; readonly Reprises reprises; bool depuisPause; static Texture2D degrade;
        public Menus(Interface i, Partie p)
        {
            I = i; P = p; reprises = new Reprises(i, p); if (!degrade) { degrade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; for (int x = 0; x < 128; x++) { float k = x / 127f; degrade.SetPixel(x, 0, new Color(.043f, .102f, .18f, .9f * (1 - Mathf.SmoothStep(.1f, .64f, k)))); } degrade.Apply(); }
            interieur = B("titre-i"); ecran = B("titre", interieur); ecran.style.backgroundImage = Background.FromTexture2D(degrade); ecran.style.display = DisplayStyle.None;
        }
        public void Cacher() => ecran.style.display = DisplayStyle.None; static string Quand(double t) => Temps.DayName(Temps.Day(t));
        public void Titre()
        {
            depuisPause = false; ecran.style.display = DisplayStyle.Flex; interieur.Clear(); int d = Sauvegarde.Derniere; var o = d > 0 ? Sauvegarde.Lire(d) : null; var v = o == null ? reprises.AProposer() : null; Button L(string t, Action f, string c = "t-b", string petit = null) => Zone(c, f, G(t, "t-bt"), petit != null ? T(petit, "t-bp") : null);
            interieur.Avec(UIx.Titre("Le Motel d’Adam", "marque"), T("Un vieux motel perdu dans la neige. À toi d’en faire un palace.", "slogan"), o != null ? L("Continuer", () => P.Commencer(o.etat, d), "t-b t-cta", $"{Quand(o.t)}, {Kr(o.argent)}") : v != null ? L("Reprendre ma partie", () => reprises.Proposer(v), "t-b t-cta", $"{Quand(v.t)}, {Kr(v.argent)}") : L("Nouvelle partie", Nouvelle, "t-b t-cta"), B("t-l", o != null || v != null ? L("Nouvelle partie", Nouvelle) : null, L("Charger", Charger)), B("t-l", L("Paramètres", Parametres), L("Crédits", Credits)));
        }
        void Nouvelle()
        {
            var l = Sauvegarde.Lister(); int i = Array.FindIndex(l, q => q == null); if (i >= 0) { Intro(i + 1); return; } var o = new List<object>(); for (int j = 0; j < 3; j++) { int k = j + 1; o.Add(Zone("emplacement", () => Intro(k), G("Emplacement " + k), T($"{Quand(l[j].t)}, {Kr(l[j].argent)}"))); } I.Montrer(Fiche("Quel emplacement remplacer ?", o, new object[] { Bouton("Annuler", I.Fermer, "fantome") }));
        }
        void Intro(int place)
        {
            VisualElement L(string icone, string t, string d) => B("conseil", new Icone(icone, 22), B("conseil-t", G(t), T(d))); I.Montrer(Fiche("Bienvenue au motel, Adam", new object[] { T("Tu as deux chambres ouvertes, un radiateur en panne et de la neige jusqu’à la porte. Le premier client arrive à 9 h 15.", "para"), B("conseils", L("run", "À gauche", "Pose le pouce et glisse pour marcher."), L("eye", "À droite", "Glisse pour regarder autour de toi."), L("give", "En bas à droite", "Les actions possibles apparaissent quand tu t’approches."), L("phone", "Le téléphone", "Réservations, banque, commandes, personnel et travaux.")) }, new object[] { Bouton("Ouvrir le motel", () => P.Commencer(null, place)) }, I.Fermer), null, "large");
        }
        void Charger()
        {
            var l = Sauvegarde.Lister(); var o = new List<object>(); for (int j = 0; j < 3; j++) { int k = j + 1; var q = l[j]; o.Add(q == null ? B("emplacement libre", G("Emplacement " + k), T("Vide")) : (object)Zone("emplacement", () => P.Commencer(q.etat, k), G("Emplacement " + k), T($"{Quand(q.t)} à {Temps.Clock(q.t)}, {Kr(q.argent)}"), T("Enregistré le " + q.quand.ToString("d MMMM à HH:mm", U.Fr), "petit"))); } o.Add(Note("Les parties sont gardées sur cet iPhone.")); o.AddRange(reprises.Liste()); I.Montrer(Fiche("Charger une partie", o, null, I.Fermer));
        }
        void Retour() { I.Fermer(); if (depuisPause && P.mode == "jeu") Pause(); }
        void Parametres()
        {
            var r = P.reglages; void Garder() { P.AppliquerReglages(); r.Garder(); }
            I.Montrer(Fiche("Paramètres", new object[] { H3("Image"), Ligne("Fluidité", Segments(r.ips, v => { r.ips = v; Garder(); }, (60, "60 images/s"), (30, "30, économe"))), Ligne("Qualité", Segments(r.qualite, v => { r.qualite = v; Garder(); }, (-1, "Auto"), (0, "Basse"), (1, "Moyenne"), (2, "Haute"))), Ligne("Couleurs", Segments(r.style, v => { r.style = v; Garder(); }, (0, "Naturelles"), (1, "Cinéma"), (2, "Éclatantes"))), Bascule(r.eco, "Mode économie d’énergie", v => { r.eco = v; Garder(); }), H3("Son"), Glissiere("Musique", r.musique, 0, 1, v => { r.musique = v; Garder(); }), Glissiere("Effets", r.effets, 0, 1, v => { r.effets = v; Garder(); }), Glissiere("Ambiance", r.ambiance, 0, 1, v => { r.ambiance = v; Garder(); }), H3("Commandes"), Glissiere("Sensibilité du regard", r.sensibilite, .4f, 2.2f, v => { r.sensibilite = v; Garder(); }), Bascule(r.courseAuto, "Courir en poussant le joystick à fond", v => { r.courseAuto = v; Garder(); }), Natif.PeutVibrer ? Bascule(r.vibrations, "Vibrations", v => { r.vibrations = v; Garder(); }) : null, Bascule(r.compteur, "Afficher les images par seconde", v => { r.compteur = v; Garder(); }) }, null, Retour), null, "large", true);
        }
        void Credits() => I.Montrer(Fiche("Crédits", new object[] { T("Le Motel d’Adam : conception, code, modèles 3D, sons et musique créés pour ce jeu.", "para"), T("Bois, pierres et enduits : matières photographiées de Poly Haven (domaine public, CC0).", "para"), T("Personnages sculptés à partir du corps de base de MakeHuman (domaine public, CC0).", "para"), T("Moteur : Unity 6. Polices : Oleo Script et Readex Pro (licence OFL).", "para"), T("Les clients, les employés et les lieux sont imaginaires.", "para") }, null, Retour), null, "", true);
        public void Pause()
        {
            depuisPause = true; var n = Note(P.enregistre != null ? $"Dernière sauvegarde à {P.enregistre.Value:HH:mm}. Elle se fait aussi toute seule." : "La partie se sauvegarde toute seule.");
            I.Montrer(Fiche("Pause", new object[] { Bouton("Reprendre", I.Fermer, "cta plein-l"), Bouton("Sauvegarder", () => n.text = P.Enregistrer() ? "Partie sauvegardée." : "Impossible d’écrire : vérifie l’espace libre de l’iPhone.", "fantome plein-l"), Bouton("Copier ma partie", reprises.Transferer, "fantome plein-l"), Bouton("Paramètres", Parametres, "fantome plein-l"), Bouton("Crédits", Credits, "fantome plein-l"), Bouton("Retour au titre", () => { P.Enregistrer(); depuisPause = false; P.Titre(); }, "fantome plein-l"), n }, null, I.Fermer));
        }
    }
}
