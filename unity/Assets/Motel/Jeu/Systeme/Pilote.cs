#if UNITY_STANDALONE || UNITY_EDITOR || UNITY_WEBGL
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Fas = UnityEngine.InputSystem.TouchPhase;

namespace Motel.Vue
{
    /// <summary>
    /// Joueur automatique, absent de la version iPhone : lancé avec « -essai dossier », ou dans le navigateur en ajoutant « #essai » à l'adresse
    /// (« #essai=travail,conduite » pour n'en faire qu'une partie), il joue avec de vrais doigts simulés,
    /// vérifie que chaque système répond et photographie le jeu.
    /// </summary>
    public class Pilote : MonoBehaviour
    {
        string dossier; Partie P; Touchscreen ecran; readonly List<string> bilan = new List<string>(); int echecs, photo; string erreur; float debut; string[] parties; bool prise;
        public static void Lancer(Demarrage d)
        {
            if (FindAnyObjectByType<Pilote>()) return; string ou; string[] choix = null;
#if UNITY_WEBGL && !UNITY_EDITOR
            var u = Application.absoluteURL; int i = u.IndexOf("#essai", StringComparison.Ordinal); if (i < 0) return; ou = Path.Combine(Application.temporaryCachePath, "photos"); if (u.Length > i + 7) choix = u.Substring(i + 7).Split(',');
#else
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-essai"); if (i < 0 || i + 1 >= a.Length) return; ou = a[i + 1];
#endif
            var p = d.gameObject.AddComponent<Pilote>(); p.dossier = ou; p.parties = choix; p.P = d.P; p.StartCoroutine(p.Surveiller(p.Jouer()));
        }
        /// <summary>Dans le navigateur, c'est la page d'essai qui photographie : elle prévient quand c'est fait.</summary>
        public void PhotoPrise() => prise = true;

        void Dit(string s) { bilan.Add(s); Debug.Log("MOTEL essai " + s); }
        void Verifie(bool ok, string quoi) { if (!ok) echecs++; Dit((ok ? "ok      " : "ÉCHEC   ") + quoi); }
        IEnumerator Surveiller(IEnumerator suite)
        {
            Directory.CreateDirectory(dossier); debut = Time.realtimeSinceStartup; Application.logMessageReceived += (m, pile, t) => { if (t == LogType.Exception || t == LogType.Error) { erreur ??= m; if (bilan.Count < 400) Dit("ERREUR  " + m + " | " + pile.Split('\n').FirstOrDefault()); } };
            var pile2 = new Stack<IEnumerator>(); pile2.Push(suite); while (pile2.Count > 0) { object c = null; bool fini = false; try { var e = pile2.Peek(); if (e.MoveNext()) c = e.Current; else fini = true; } catch (Exception e) { Verifie(false, "exception : " + e); break; } if (fini) { pile2.Pop(); continue; } if (c is IEnumerator q) { pile2.Push(q); continue; } yield return c; if (Time.realtimeSinceStartup - debut > 1500) { Verifie(false, "essai trop long, arrêté"); break; } }
            Verifie(erreur == null, "aucune erreur pendant la partie"); Dit($"{echecs} échec(s), {photo} image(s), {Time.realtimeSinceStartup - debut:0} s, carte graphique {SystemInfo.graphicsDeviceName}"); 
#if UNITY_WEBGL && !UNITY_EDITOR
            Debug.Log("MOTEL fin des essais");
#else
            File.WriteAllLines(Path.Combine(dossier, "essai.txt"), bilan); yield return null; Application.Quit(echecs > 0 ? 1 : 0);
#endif
        }

        // ---------- outils ----------
        IEnumerator Images(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Photo(string nom)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            yield return Images(3); prise = false; Debug.Log($"MOTEL photo {++photo:00}_{nom}"); float t0 = Time.realtimeSinceStartup; while (!prise && Time.realtimeSinceStartup - t0 < 20) yield return null;
#else
            yield return Images(3); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dossier, $"{++photo:00}_{nom}.jpg"), t.EncodeToJPG(90)); Destroy(t);
#endif
        }
        void Doigt(int id, Fas f, Vector2 p) => InputSystem.QueueStateEvent(ecran, new TouchState { touchId = id, phase = f, position = p, pressure = 1 });
        Vector2 Point(float x, float y) => new Vector2(x * Entrees.Echelle, Ecran.H - y * Entrees.Echelle);
        IEnumerator Glisser(int id, Vector2 a, Vector2 b, int images, Action pendant = null) { Doigt(id, Fas.Began, a); yield return null; for (int i = 1; i <= images; i++) { Doigt(id, Fas.Moved, Vector2.Lerp(a, b, Mathf.Min(1, i / 6f))); pendant?.Invoke(); yield return null; } Doigt(id, Fas.Ended, b); yield return Images(2); }
        IEnumerator Toucher(VisualElement e, int images = 2) { var c = e.worldBound.center; var p = Point(c.x, c.y); Doigt(7, Fas.Began, p); yield return Images(Mathf.Max(1, images)); Doigt(7, Fas.Ended, p); yield return Images(3); }
        VisualElement Racine => FindAnyObjectByType<UIDocument>().rootVisualElement;
        VisualElement Texte(string t) => Racine.Query<Label>().ToList().FirstOrDefault(l => l.text == t && Visible(l)); static bool Visible(VisualElement e) { for (var q = e; q != null; q = q.parent) if (q.resolvedStyle.display == DisplayStyle.None || q.resolvedStyle.visibility == Visibility.Hidden) return false; return e.worldBound.width > 0; }
        /// <summary>Amène Adam quelque part et laisse le monde se mettre en place.</summary>
        IEnumerator Aller(double x, double z, double ry, float tangage = .12f, int images = 12) { P.adam.Replacer(x, z, ry); P.adam.tangage = tangage; P.motel.SansAttendre(); yield return Images(images); P.motel.SansAttendre(); P.ambiance.Avancer(P.G.S, 0, Repere.P(x, 0, z), P.adam.dedans, P.G.elec, 1); yield return Images(4); }
        void Heure(double h, string temps = "clair", bool aurore = false) { var S = P.G.S; S.t = Math.Floor(S.t / 1440) * 1440 + h * 60; S.weather.k = temps; S.weather.until = S.t + 6000; S.flags["aurora"] = aurore ? 1 : 0; P.ambiance.Avancer(S, 0, Vector3.zero, false, P.G.elec, 1); }

        // ---------- la partie ----------
        IEnumerator Jouer()
        {
            Demarrage.Pas = 1 / 30f; Ecran.Marges = new Vector4(59, 0, 59, 21); Sauvegarde.Dossier = Path.Combine(Application.temporaryCachePath, "essai"); for (int i = 1; i < 4; i++) Sauvegarde.Effacer(i); 
#if !UNITY_WEBGL || UNITY_EDITOR
            PlayerPrefs.DeleteAll();
#endif
            P.reglages.qualite = 2; P.AppliquerReglages(); P.ui.menus.Titre(); ecran = Touchscreen.current ?? InputSystem.AddDevice<Touchscreen>(); yield return Images(20);
            Dit($"écran {Ecran.L}x{Ecran.H}, {P.nature.foret.Nombre} arbres"); yield return Photo("titre"); var n = Texte("Nouvelle partie"); Verifie(n != null, "le menu titre propose Nouvelle partie"); if (n == null) yield break; yield return Toucher(n); yield return Photo("bienvenue"); var o = Texte("Ouvrir le motel"); Verifie(o != null, "la fenêtre de bienvenue s'ouvre au doigt"); if (o != null) yield return Toucher(o); if (P.mode != "jeu") P.Commencer(null, 1); yield return Images(20); Verifie(P.mode == "jeu" && P.ui.ModeActuel == "pied", "la partie commence"); yield return Photo("arrivee");
            foreach (var (nom, suite) in new (string, Func<IEnumerator>)[] { ("deplacements", Deplacements), ("travail", Travail), ("ecrans", Ecrans), ("decor", Decor), ("conduite", Conduite), ("paysages", Paysages), ("image", Image), ("fiabilite", Fiabilite) }) if (parties == null || parties.Contains(nom)) { Dit("— " + nom); yield return suite(); }
        }
        IEnumerator Deplacements()
        {
            double x = P.adam.x, z = P.adam.z; yield return Glisser(1, Point(150, 300), Point(150, 230), 40); double d = U.Hypot(P.adam.x - x, P.adam.z - z); Verifie(d > .8, $"le joystick fait marcher Adam ({d:0.0} m)"); double l = P.adam.lacet; yield return Glisser(2, Point(560, 180), Point(660, 180), 10); Verifie(Math.Abs(U.Wrap(P.adam.lacet - l)) > .2, "le pouce droit tourne la caméra");
            l = P.adam.lacet; x = P.adam.x; z = P.adam.z; Doigt(1, Fas.Began, Point(150, 300)); Doigt(2, Fas.Began, Point(560, 180)); yield return null; for (int i = 1; i < 25; i++) { Doigt(1, Fas.Moved, Point(150, 300 - Mathf.Min(70, i * 12))); Doigt(2, Fas.Moved, Point(560 - i * 4, 180)); yield return null; } Doigt(1, Fas.Ended, Point(150, 230)); Doigt(2, Fas.Ended, Point(460, 180)); yield return Images(3); Verifie(U.Hypot(P.adam.x - x, P.adam.z - z) > .4 && Math.Abs(U.Wrap(P.adam.lacet - l)) > .2, "marcher et regarder en même temps, à deux doigts"); P.adam.Sauter(); yield return Images(4); Verifie(P.adam.vy != 0, "Adam saute"); yield return Images(30);
            P.Vue(); yield return Images(6); yield return Photo("premiere_personne"); P.Vue();
        }
        IEnumerator Travail()
        {
            var G = P.G; var S = G.S; Heure(9.6); yield return Aller(Plan.Clerk.x, Plan.Clerk.z, Math.PI / 2, .14f); yield return Photo("reception"); for (int i = 0; i < 900 && G.Front() == null; i++) { G.Run(1); if (i % 60 == 0) yield return null; } var g = G.Front(); Verifie(g != null, "un client arrive à la réception"); if (g != null) { yield return Images(20); var a = P.contexte.Chercher().Find(q => q.icone == "bell"); Verifie(a != null, "le bouton Accueillir apparaît"); yield return Photo("client_attend"); P.ui.Comptoir(g); yield return Images(8); yield return Photo("arrivee_client"); int avant = S.money; string libre = G.RoomsFor(g).FirstOrDefault(); if (libre != null) G.CheckIn(g, libre, "adam"); P.ui.Fermer(); Verifie(g.room != null || g.st == "tocar", "le client reçoit sa chambre"); }
            var r = Plan.Rooms["102"]; yield return Aller(r.inside.x, r.inside.z, Math.Atan2((r.x0 + r.x1) / 2 - r.inside.x, (r.z0 + r.z1) / 2 - r.inside.z), .2f); S.rooms["102"].light = true; yield return Images(10); yield return Photo("chambre_102"); foreach (var k in Db.CleanKeys) S.rooms["102"].d[k] = 1; P.motel.Salete("102"); var s = Plan.CleanSpot("102", "bed", S.rooms["102"].furn); yield return Aller(s.x, s.z, 0, .3f); var m = P.contexte.Chercher().Find(q => q.icone == "clean"); Verifie(m != null || S.rooms["102"].guest != 0, "les actions de ménage apparaissent dans une chambre sale"); if (m != null) { double sale = G.Dirt("102"); m.faire(); Verifie(G.Dirt("102") < sale, "nettoyer rend la chambre plus propre"); yield return Photo("menage"); }
            foreach (var k in Db.CleanKeys) S.rooms["102"].d[k] = 0; P.motel.Salete("102"); yield return Aller(Plan.Rack.x, Plan.Rack.z, 0); S.player.carry = new Carry { t = "pelle" }; yield return Aller(2, 18, Math.PI); for (int i = 0; i < S.snow.Length; i++) S.snow[i] = Math.Max(S.snow[i], .7); G.snowDirty = true; yield return Images(6); double q0 = G.SnowAvg(); var p = P.contexte.Chercher().Find(q => q.nom == "Déneiger"); Verifie(p != null, "le bouton Déneiger apparaît avec la pelle"); if (p != null) { P.adam.geste = new Geste { pose = Pose.Pelle, objet = "objet_pelle", duree = 1 }; p.faire(); yield return Images(9); yield return Photo("deneigement"); Verifie(G.SnowAvg() < q0, "la pelle enlève de la neige"); } P.adam.geste = null; S.player.carry = null;
        }
        IEnumerator Ecrans()
        {
            foreach (var a in new[] { null, "resa", "messages", "banque", "commandes", "personnel", "chambres", "travaux", "restaurant", "carte", "meteo", "stats", "objectifs", "reserve", "garage", "magasin" }) { P.ui.Ouvrir(a); yield return Images(4); Verifie(P.ui.Ouverte, "téléphone : " + (a ?? "accueil")); if (a == null || a == "resa" || a == "carte" || a == "chambres" || a == "banque" || a == "travaux" || a == "personnel") { yield return Images(8); yield return Photo("telephone_" + (a ?? "accueil")); } P.ui.Fermer(); yield return null; }
            P.ui.menus.Pause(); yield return Images(8); yield return Photo("pause"); P.ui.Fermer(); var c = P.G.S.pool.FirstOrDefault(q => Db.Roles[q.role].req == null); if (c != null) { P.G.S.money += 60000; Verifie(P.G.Hire(c), "embaucher un employé"); } int b = P.G.S.projects.Count; string w = P.G.S.built.Contains("restaurant") ? null : P.G.CanBuild("restaurant"); Dit("restaurant : " + (w ?? "constructible") + $", {b} chantier(s)");
        }
        IEnumerator Decor()
        {
            var D = P.deco; Heure(20); yield return Aller(0, -2, Math.PI); D.Entrer("cour"); yield return Images(12); yield return Photo("decoration"); D.Prendre(Db.Furn.Values.First(f => f.cat == "Décorations").k); yield return Images(4); Verifie(D.EnMain, "prendre un meuble du catalogue"); int n = P.G.S.furn.Count; yield return Glisser(3, Point(426, 200), Point(520, 150), 14); yield return Images(3); yield return Photo("poser_meuble"); if (D.probleme == null) { D.Valider(); Verifie(P.G.S.furn.Count == n + 1, "poser le meuble"); } else Dit("emplacement refusé : " + D.probleme); D.Sortir(); yield return Images(6); Verifie(P.ui.ModeActuel == "pied", "sortir de la décoration");
        }
        IEnumerator Conduite()
        {
            var S = P.G.S; Heure(12.5); var v = S.veh.First(); var e = P.adam.Engin(v.id); yield return Aller(v.x + 2.5, v.z, -Math.PI / 2); yield return Photo("pickup"); P.adam.Monter(e); yield return Images(10); Verifie(P.adam.vehicule != null && P.ui.ModeActuel == "volant", "monter dans le véhicule"); double x = v.x, z = v.z; for (int i = 0; i < S.snow.Length; i++) S.snow[i] = 0; P.G.snowDirty = true; yield return Glisser(1, Point(150, 300), Point(150, 225), 70); double d = U.Hypot(v.x - x, v.z - z); Verifie(d > 2, $"conduire au joystick ({d:0.0} m)"); yield return Photo("conduite"); for (int i = 0; i < 90 && !P.adam.Descendre(); i++) yield return null; yield return Images(6); Verifie(P.adam.vehicule == null, "descendre du véhicule");
        }
        IEnumerator Paysages()
        {
            Heure(12.4); yield return Aller(9, 34, Math.PI + .25, .08f, 20); yield return Photo("motel_midi"); Heure(21.5, "clair", true); yield return Aller(9, 34, Math.PI + .25, .02f, 20); yield return Photo("motel_aurore"); yield return Aller(1.5, -1, Math.PI, .1f, 20); yield return Photo("cour_feu"); Heure(13, "tempete"); yield return Aller(4, 30, Math.PI, .1f, 25); yield return Photo("blizzard"); Heure(15.4); foreach (var k in new[] { "lac", "village", "station", "sommet" }) if (Db.Places.TryGetValue(k, out var q)) { yield return Aller(q.x - 14, q.z + 20, Math.Atan2(14, -20), .1f, 20); yield return Photo("lieu_" + k); }
            Heure(9.5, "neige"); yield return Aller(1.2, 21, .2, .06f); P.adam.lacet = .2 + Math.PI; yield return Images(12); yield return Photo("adam_portrait");
        }
        /// <summary>Instances, reflets, lumière volumétrique et étalonnage : on vérifie qu'ils agissent vraiment, puis on photographie avec et sans.</summary>
        IEnumerator Image()
        {
            Heure(12.4); int r0 = P.reflets.Captures; yield return Aller(9, 34, Math.PI + .25, .08f, 60); Verifie(P.F.instances.Objets > 20 && P.F.instances.Appels < P.F.instances.Objets, $"instances : {P.F.instances.Objets} objets en {P.F.instances.Appels} appels"); yield return Images(120); Verifie(P.reflets.Captures > r0, $"reflets du dehors capturés ({P.reflets.Captures - r0})");
            yield return Aller(62, 58, -.15, .05f, 40); Verifie(P.nature.sousbois.Nombre > 40, $"sous-bois : {P.nature.sousbois.Nombre} plantes autour d'Adam"); yield return Photo("rayons"); P.volume.actif = false; yield return Images(30); yield return Photo("rayons_sans"); P.volume.actif = true;
            var l = Db.Places["lac"]; Heure(15); yield return Aller(l.x, l.z + 31, Math.PI, .06f, 40); Verifie(P.nature.miroir.Actif, "le lac reflète le paysage"); yield return Photo("lac_miroir"); int r1 = P.reflets.Captures; Heure(20); yield return Aller(2, 9, Math.PI / 2, .12f, 60); Verifie(P.reflets.Captures > r1, "reflets de la pièce capturés"); yield return Photo("accueil_soir");
            for (int s = 0; s < 3; s++) { P.reglages.style = s; yield return Images(4); yield return Photo("couleurs_" + s); } P.reglages.style = 1; float a = P.etalonnage.Exposition; Heure(12.4); yield return Aller(9, 34, Math.PI + .25, .08f, 90); Verifie(Mathf.Abs(P.etalonnage.Exposition - a) > .02f, "l'étalonnage change entre l'intérieur et le dehors");
            var S = P.G.S; Heure(22); var e = P.adam.Engin(S.veh.First().id); yield return Aller(e.v.x + 2.5, e.v.z, -Math.PI / 2); P.adam.Monter(e); yield return Images(40); Verifie(Phares.Force > .9f, "les phares s'allument la nuit"); yield return Photo("phares"); for (int i = 0; i < 60 && !P.adam.Descendre(); i++) yield return null; yield return Images(6);
        }
        IEnumerator Fiabilite()
        {
            int muettes = 0; foreach (var k in Icone.Chemins.Keys) try { if (Icone.Traits(k).Count == 0) muettes++; } catch (Exception) { muettes++; } Verifie(muettes == 0, $"les {Icone.Chemins.Count} icônes se dessinent");
            Heure(10); var S = P.G.S; S.money = 43210; Verifie(P.Enregistrer(), "sauvegarder"); var l = Sauvegarde.Lire(P.place); Verifie(l != null && l.etat.money == 43210 && l.etat.rooms.Count == S.rooms.Count && l.etat.guests.Count == S.guests.Count, "relire la sauvegarde à l'identique"); P.Commencer(l.etat, P.place); yield return Images(15); Verifie(P.G.S.money == 43210, "reprendre la partie"); P.Dormir(600); for (int i = 0; i < 400 && P.Dort; i++) yield return null; Verifie(!P.Dort, "dormir puis se réveiller"); yield return Images(10); float t0 = Time.realtimeSinceStartup; yield return Images(20); Dit($"image moyenne {(Time.realtimeSinceStartup - t0) / 20 * 1000:0} ms sans carte graphique (rien à voir avec un iPhone)"); P.Titre(); yield return Images(10); Verifie(P.mode == "titre", "revenir au titre"); yield return Photo("titre_continuer");
        }
    }
}
#endif
