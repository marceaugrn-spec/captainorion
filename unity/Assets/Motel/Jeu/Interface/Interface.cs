using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>
    /// Interface du jeu : affichage pendant la partie, fenêtres, avis, joystick. Un point d'interface = un point d'iPhone.
    /// Les boutons de jeu passent par Entrees (plusieurs doigts à la fois) ; les fenêtres par les événements habituels.
    /// </summary>
    public class Interface
    {
        class BoutonActe { public Touche e; public Icone i; public Label t; public VisualElement plein; public Acte a; }
        readonly UIDocument doc; readonly VisualElement racine, sur, hud, chargement, barre; readonly Label etape; Partie P; public Menus menus; public Fiches fiches; public Telephone telephone; public PanneauDeco panneauDeco;
        readonly VisualElement bulles, couche, avis, noir, eclair, manche, tete, actes, objectif, chemin, fleche, jauge, essence, viseur, bas; readonly Label argent, heure, temp, objT, objH, cheminT, badge, vit, vitesse, etat, noirT, compteur; readonly Icone meteo; readonly Etoiles etoiles; readonly Touche bCourir, bAccroupi, bSauter, bVitesse;
        readonly BoutonActe[] ba = new BoutonActe[3]; List<Acte> liste = new List<Acte>(); readonly Dictionary<int, Touche> pris = new Dictionary<int, Touche>(); BoutonActe tenu; float tTenu, tempo, tEclair; string signature = "", mode = ""; Action fermeture; VisualElement voile; readonly List<(VisualElement e, Icone i)> bul = new List<(VisualElement, Icone)>(); Rect zone; Vector2Int ecran;
        static readonly Dictionary<string, string> IconeMeteo = new Dictionary<string, string> { ["clair"] = "sun", ["nuages"] = "cloud", ["neige"] = "snow", ["forte"] = "flake", ["vent"] = "wind", ["brume"] = "haze", ["tempete"] = "storm" }, IconeBulle = new Dictionary<string, string> { ["serviettes"] = "bag", ["chocolat"] = "mug", ["eau"] = "drop", ["attente"] = "bell", ["content"] = "star", ["fache"] = "angry" };
        public static string Meteo(string k) => IconeMeteo.TryGetValue(k, out var i) ? i : "cloud"; public bool Ouverte => voile != null; public string ModeActuel => mode;

        public Interface(UIDocument d, Catalogue c)
        {
            doc = d; texte = c.texte; gras = c.texteGras; titre = c.titre; if (d.panelSettings != c.panneau) d.panelSettings = c.panneau; racine = d.rootVisualElement; racine.Clear(); racine.styleSheets.Add(c.style); racine.Classe("racine"); racine.pickingMode = PickingMode.Ignore; racine.style.unityFontDefinition = FontDefinition.FromFont(texte);
            Touche Rond(string icone, Action f, string cl = "") { var b = new Touche { appui = () => { P.sons.Jouer("clic"); f(); } }.Classe("rond " + cl); b.Add(new Icone(icone)); return b; }
            argent = G("", "argent"); etoiles = new Etoiles(2); meteo = new Icone("sun", 18); temp = T("", "temp"); heure = T("", "heure"); vit = G("×1", "vit"); bVitesse = new Touche { appui = () => { P.Vitesse(); P.sons.Jouer("clic"); tempo = 0; } }.Classe("b-vit").Avec(vit); objT = G("", "obj-t"); objH = T("", "obj-h"); objectif = new Touche { appui = () => Ouvrir("objectifs") }.Classe("objectif").Avec(new Icone("target", 18), B("obj-c", objT, objH)); fleche = B("fleche", new Icone("back", 16)); cheminT = T("", "chemin-t"); chemin = B("chemin", fleche, cheminT);
            badge = G("", "badge"); var tel = Rond("phone", () => Ouvrir(null)); tel.Add(badge); bCourir = Rond("run", () => { P.entrees.courseBouton = !P.entrees.courseBouton; bCourir.EnableInClassList("on", P.entrees.courseBouton); }, "geste courir"); bAccroupi = Rond("crouch", () => { P.adam.accroupi = !P.adam.accroupi; bAccroupi.EnableInClassList("on", P.adam.accroupi); }, "geste"); bSauter = Rond("jump", () => P.adam.Sauter(), "geste");
            vitesse = G("", "jauge-v"); etat = T("", "jauge-t"); essence = B("barre-i"); jauge = B("jauge", vitesse, etat, B("barre", essence)); viseur = B("viseur"); actes = B("actes"); for (int i = 2; i >= 0; i--) { var b = ba[i] = new BoutonActe { e = new Touche().Classe(i == 0 ? "acte principal" : "acte"), i = new Icone("door", i == 0 ? 26 : 20), t = G("", "acte-t"), plein = B("plein") }; b.e.Avec(b.plein, b.i, b.t); b.e.appui = () => Presser(b); b.e.relache = Lacher; b.e.style.display = DisplayStyle.None; actes.Add(b.e); }
            bas = B("bas-droite", actes, B("mouvements", bAccroupi, bSauter)); tete = B("manche-t"); manche = B("manche", tete); hud = B("hud", B("haut-gauche", B("plaque", B("pl", argent, etoiles), B("pl", meteo, temp, heure, bVitesse)), objectif, chemin), B("haut-droite", tel, Rond("bag", () => Ouvrir("reserve")), Rond("eye", () => P.Vue()), Rond("pause", () => menus.Pause())), bCourir, bas, jauge, viseur);
            bulles = B("plein-ecran"); sur = B("sur", hud); couche = B("plein-ecran"); avis = B("avis"); noirT = Titre("", "noir-t"); noir = B("noir", noirT); eclair = B("eclair"); etape = T("", "etape"); barre = B("barre-i"); compteur = T("", "compteur"); compteur.style.display = DisplayStyle.None; chargement = B("chargement", Titre("Le Motel d’Adam", "grand-titre"), etape, B("barre charge", barre)); chargement.pickingMode = PickingMode.Position; noir.style.display = DisplayStyle.None; eclair.style.display = DisplayStyle.None; racine.Avec(bulles, manche, sur, couche, avis, compteur, noir, eclair, chargement); hud.style.display = manche.style.display = DisplayStyle.None; Marges();
        }
        public void Relier(Partie p)
        {
            P = p; clic = () => P.sons.Jouer("clic"); menus = new Menus(this, p); racine.Insert(racine.IndexOf(couche), menus.ecran); fiches = new Fiches(this, p); telephone = new Telephone(this, p); panneauDeco = new PanneauDeco(p); sur.Add(panneauDeco.ecran); p.entrees.interfaceTouche = Toucher; p.entrees.touche = Clavier;
        }
        public void Chargement(float v, string t) { barre.style.width = Length.Percent(v * 100); etape.text = t; }
        public void FinChargement() { chargement.AddToClassList("fini"); chargement.pickingMode = PickingMode.Ignore; chargement.schedule.Execute(() => chargement.RemoveFromHierarchy()).StartingIn(700); }

        // ---------- écran ----------
        /// <summary>Marges de l'iPhone : Dynamic Island, coins arrondis, barre du bas.</summary>
        void Marges()
        {
            var s = Screen.safeArea; if (s == zone && ecran.x == Screen.width && ecran.y == Screen.height) return; zone = s; ecran = new Vector2Int(Screen.width, Screen.height); float e = Entrees.Echelle; foreach (var v in new[] { sur, couche, menus?.interieur }) if (v != null) { v.style.paddingLeft = s.xMin / e; v.style.paddingRight = (Screen.width - s.xMax) / e; v.style.paddingTop = (Screen.height - s.yMax) / e; v.style.paddingBottom = s.yMin / e; } avis.style.top = (Screen.height - s.yMax) / e + 12;
        }
        Vector2 Panneau(Vector2 e) => racine.panel == null ? e : RuntimePanelUtils.ScreenToPanel(racine.panel, new Vector2(e.x, Screen.height - e.y));
        public void Mode(string m) { mode = m; signature = ""; Lacher(); liste.Clear(); bool jeu = m == "pied" || m == "volant"; hud.style.display = jeu ? DisplayStyle.Flex : DisplayStyle.None; foreach (var b in ba) b.e.style.display = DisplayStyle.None; hud.EnableInClassList("volant", m == "volant"); panneauDeco?.Dessiner(); tempo = 0; }

        // ---------- doigts et clavier ----------
        bool Toucher(int id, Phase f, Vector2 e)
        {
            if (f == Phase.Debut) { if (racine.panel == null) return false; var v = racine.panel.Pick(Panneau(e)); if (v == null || v == racine) return false; for (var q = v; q != null; q = q.parent) if (q is Touche t) { if (!t.enabledInHierarchy) return true; pris[id] = t; t.AddToClassList("appui"); t.appui?.Invoke(); return true; } return true; }
            if (f == Phase.Fin && pris.TryGetValue(id, out var k)) { pris.Remove(id); k.RemoveFromClassList("appui"); k.relache?.Invoke(); } return true;
        }
        public void Relacher() { foreach (var t in pris.Values) t.RemoveFromClassList("appui"); pris.Clear(); Lacher(); }
        void Clavier(Key k, bool bas)
        {
            if (P.mode != "jeu") return; int i = k == Key.E || k == Key.Enter ? 0 : k == Key.F ? 1 : k == Key.G ? 2 : -1; if (Ouverte) { if (bas && k == Key.Escape) Fermer(); return; } if (P.deco.active) { if (!bas) return; if (k == Key.R) P.deco.Tourner(); else if (k == Key.Enter) P.deco.Valider(); else if (k == Key.Escape) { if (P.deco.EnMain) P.deco.Annuler(); else P.deco.Sortir(); } return; }
            if (i >= 0) { if (bas) Presser(ba[i]); else Lacher(); return; } if (!bas) return; if (k == Key.T) Ouvrir(null); else if (k == Key.V) P.Vue(); else if (k == Key.C) { P.adam.accroupi = !P.adam.accroupi; bAccroupi.EnableInClassList("on", P.adam.accroupi); } else if (k == Key.Space) P.adam.Sauter(); else if (k == Key.Escape) menus.Pause();
        }

        // ---------- actions ----------
        public void Actes(List<Acte> l)
        {
            if (tenu != null) return; liste = l; string s = ""; foreach (var a in l) s += a.nom + "|" + a.icone + "|"; for (int i = 0; i < 3; i++) ba[i].a = i < l.Count ? l[i] : null; if (s == signature) return; signature = s; for (int i = 0; i < 3; i++) { var b = ba[i]; b.e.style.display = b.a != null ? DisplayStyle.Flex : DisplayStyle.None; if (b.a == null) continue; b.t.text = b.a.nom; b.i.Nom = b.a.icone; }
        }
        void Presser(BoutonActe b)
        {
            var a = b.a; if (a == null || tenu != null || Ouverte || P.Dort) return; if (a.duree <= 0) { P.sons.Jouer("clic"); a.faire(); signature = ""; return; } tenu = b; tTenu = 0; b.e.AddToClassList("appui"); double? f = a.face ?? (U.Hypot(a.x - P.adam.x, a.z - P.adam.z) > .05 ? Math.Atan2(a.x - P.adam.x, a.z - P.adam.z) : (double?)null); P.adam.geste = new Geste { pose = a.pose, objet = a.objet, face = P.adam.vehicule != null ? null : f, duree = 1e9f, nom = a.nom };
        }
        public void Lacher() { if (tenu == null) return; tenu.e.RemoveFromClassList("appui"); tenu.plein.style.width = 0; tenu = null; if (P.adam != null && !P.activites.EnPeche) P.adam.geste = null; signature = ""; }
        void Tenir(float dt) { if (tenu == null) return; var a = tenu.a; tTenu += dt; tenu.plein.style.width = Length.Percent(Mathf.Min(1, tTenu / a.duree) * 100); if (tTenu < a.duree) return; a.faire(); if (tenu == null) return; if (a.repete) tTenu = 0; else Lacher(); }

        // ---------- fenêtres et avis ----------
        /// <summary>Ouvre une fenêtre. verrou : toucher à côté ne ferme pas.</summary>
        public void Montrer(VisualElement e, Action fin = null, string classes = "", bool verrou = false)
        {
            if (voile != null) Retirer(); Lacher(); fermeture = fin; voile = B("voile " + classes); voile.pickingMode = PickingMode.Position; var v = voile; if (!verrou) v.RegisterCallback<PointerDownEvent>(x => { if (x.target == v) Fermer(); }); e.pickingMode = PickingMode.Position; v.Add(e); couche.Add(v); foreach (var q in new[] { hud, manche }) q.style.visibility = Visibility.Hidden; P.Pauser(true); v.AddToClassList("entre"); v.schedule.Execute(() => v.RemoveFromClassList("entre")).StartingIn(16);
        }
        void Retirer() { var v = voile; var f = fermeture; voile = null; fermeture = null; v.RemoveFromHierarchy(); f?.Invoke(); }
        public void Fermer() { if (voile == null) return; Retirer(); if (voile != null) return; hud.style.visibility = manche.style.visibility = Visibility.Visible; P.Pauser(false); tempo = 0; }
        public void Ouvrir(string app) => telephone.Ouvrir(app); public void Comptoir(Guest g) => fiches.Comptoir(g); public void Chauffage(string id) => fiches.Chauffage(id); public void Deco() => panneauDeco.Dessiner(); public void EtatDeco(string raison) => panneauDeco.Etat(raison);
        public void Avis(string t, string icone = null) { var e = B("un-avis entre", new Icone(icone ?? "bell", 18), T(t, "avis-t")); avis.Add(e); while (avis.childCount > 3) avis.RemoveAt(0); e.schedule.Execute(() => e.RemoveFromClassList("entre")).StartingIn(16); e.schedule.Execute(() => e.AddToClassList("sort")).StartingIn(2600 + t.Length * 38); e.schedule.Execute(() => e.RemoveFromHierarchy()).StartingIn(2950 + t.Length * 38); }
        public void Noir(string t) { if (t == null) { noir.RemoveFromClassList("on"); noir.pickingMode = PickingMode.Ignore; noir.schedule.Execute(() => { if (!noir.ClassListContains("on")) noir.style.display = DisplayStyle.None; }).StartingIn(450); return; } Lacher(); noirT.text = t; noir.style.display = DisplayStyle.Flex; noir.pickingMode = PickingMode.Position; noir.schedule.Execute(() => noir.AddToClassList("on")).StartingIn(16); }
        public void Eclair() { tEclair = .4f; eclair.style.display = DisplayStyle.Flex; }

        // ---------- à chaque image ----------
        public void Avancer(float dt)
        {
            Marges(); Tenir(dt); if (tEclair > 0) { tEclair -= dt; eclair.style.opacity = Mathf.Max(0, tEclair / .4f * .9f); if (tEclair <= 0) eclair.style.display = DisplayStyle.None; } if (mode == "pied" && P.adam.vehicule != null) Mode("volant"); else if (mode == "volant" && P.adam.vehicule == null) Mode("pied"); Manche(); Bulles(); if ((tempo -= dt) > 0) return; tempo = .15f; if (hud.style.display == DisplayStyle.Flex) Plaque();
            bool c = P.reglages.compteur; compteur.style.display = c ? DisplayStyle.Flex : DisplayStyle.None; if (c) compteur.text = $"{1000 / Mathf.Max(1, P.qualite.Moyenne):0} images/s · rendu {P.qualite.Rendu * 100:0} % · qualité {P.qualite.Niveau + 1}/3";
        }
        void Manche()
        {
            bool v = (mode == "pied" || mode == "volant") && !Ouverte && !P.Dort && (Application.isMobilePlatform || P.entrees.mancheVisible); manche.style.display = v ? DisplayStyle.Flex : DisplayStyle.None; if (!v) return; bool on = P.entrees.mancheVisible; manche.EnableInClassList("on", on); Vector2 o, t; if (on) { o = Panneau(P.entrees.mancheOrigine); t = Panneau(P.entrees.mancheTete); } else { float e = Entrees.Echelle; o = t = new Vector2(zone.xMin / e + 86, racine.layout.height - zone.yMin / e - 84); }
            manche.style.left = o.x - 60; manche.style.top = o.y - 60; tete.style.left = t.x - o.x + 34; tete.style.top = t.y - o.y + 34;
        }
        void Bulles()
        {
            int n = 0; if ((mode == "pied" || mode == "volant") && !Ouverte) foreach (var b in P.acteurs.bulles)
            {
                var s = P.cam.WorldToScreenPoint(b.p); if (s.z < .5f || s.z > 34) continue; if (n >= bul.Count) { var i = new Icone("bell", 18); var e = B("bulle", i); bulles.Add(e); bul.Add((e, i)); } var q = bul[n++]; var p = Panneau(s); float k = Mathf.Clamp(6.5f / s.z, .5f, 1); q.i.Nom = IconeBulle.TryGetValue(b.k, out var ic) ? ic : "talk"; q.e.EnableInClassList("rouge", b.k == "fache" || b.k == "attente"); q.e.EnableInClassList("vert", b.k == "content"); q.e.style.display = DisplayStyle.Flex; q.e.style.translate = new Translate(p.x - 17, p.y - 34); q.e.style.scale = new Scale(new Vector3(k, k, 1)); if (n >= 14) break;
            }
            for (int i = n; i < bul.Count; i++) bul[i].e.style.display = DisplayStyle.None;
        }
        static void Texte(Label l, string t) { if (l.text != t) l.text = t; }
        void Plaque()
        {
            var S = P.G.S; Texte(argent, Kr(S.money)); argent.EnableInClassList("neg", S.money < 0); etoiles.Note = S.rep; Texte(heure, $"{Temps.Clock(S.t)} · {Temps.DayName(Temps.Day(S.t))}"); meteo.Nom = Temps.Aurora(S) > .2 ? "aurora" : S.weather.k == "clair" && P.ambiance.nuit > .5f ? "moon" : Meteo(S.weather.k); Texte(temp, $"{Math.Round(Temps.OutTemp(S))}°"); Texte(vit, "×" + P.vitesse);
            if (S.story < Jeu.Story.Length) { var s = Jeu.Story[S.story]; string q = ""; if (s.p != null) { var (a, b) = s.p(P.G); q = $" ({Math.Floor(a).ToString("0", U.Fr)}/{b.ToString("0.#", U.Fr)})"; if (b < 6 && b != Math.Floor(b)) q = $" ({Virg(a)}/{Virg(b)})"; } Texte(objT, s.t + q); Texte(objH, s.h ?? ""); objH.style.display = string.IsNullOrEmpty(s.h) ? DisplayStyle.None : DisplayStyle.Flex; } else { Texte(objT, "Tous les objectifs sont atteints"); objH.style.display = DisplayStyle.None; }
            int n = 0; foreach (var m in S.msgs) if (!m.read) n++; badge.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None; Texte(badge, n.ToString()); Guide(); var v = P.adam.vehicule; jauge.style.display = v != null ? DisplayStyle.Flex : DisplayStyle.None; if (v != null) { Texte(vitesse, $"{Mathf.Abs(v.vitesse) * 3.6f:0} km/h"); Texte(etat, $"{Math.Ceiling(v.v.fuel)} L · état {Math.Round(v.v.hp)} %"); essence.style.width = Length.Percent((float)(v.v.fuel / v.D.tank) * 100); jauge.EnableInClassList("faible", v.v.fuel < v.D.tank * .15); } viseur.style.display = P.adam.premiere && v == null ? DisplayStyle.Flex : DisplayStyle.None;
        }
        /// <summary>Flèche vers le lieu choisi sur la carte, ou vers le prochain objectif au début du jeu.</summary>
        void Guide()
        {
            var S = P.G.S; var g = P.guide; if (g == null) { var i = Plan.Rooms["102"].inside; g = S.story == 0 || S.story == 1 ? (i.x, i.z, null) : S.story == 2 ? (Plan.Clerk.x, Plan.Clerk.z, null) : S.story == 3 ? (Plan.Rack.x, Plan.Rack.z, null) : S.story == 8 ? (Db.Places["lac"].x, Db.Places["lac"].z, null) : ((double, double, string)?)null; } double d = g == null ? 0 : U.Hypot(g.Value.x - P.adam.x, g.Value.z - P.adam.z); chemin.style.display = d > 3 ? DisplayStyle.Flex : DisplayStyle.None; if (g == null) return;
            double a = U.Wrap(Math.Atan2(g.Value.x - P.adam.x, g.Value.z - P.adam.z) - P.adam.lacet); fleche.style.rotate = new Rotate(new Angle((float)(-a * 180 / Math.PI) + 90)); Texte(cheminT, (g.Value.nom != null ? g.Value.nom + " : " : "") + $"{Math.Round(d)} m"); if (P.guide != null && d < 14) P.guide = null;
        }
    }
}
