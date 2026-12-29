using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>La partie en cours : relie la simulation, le monde 3D, Adam, l'interface et les sons.</summary>
    public class Partie
    {
        public static Partie Courante; public readonly Catalogue C; public readonly Camera cam; public readonly Transform monde; public readonly Fabrique F; public readonly Reglages reglages; public readonly Qualite qualite; public readonly Sons sons; public readonly Entrees entrees; public Interface ui; public Ambiance ambiance; readonly Lampes lampes = new Lampes(); public readonly Reflets reflets; public readonly Volumetrique volume; public readonly Etalonnage etalonnage; public Nature nature; int sapins;
        public Jeu G; public Transform racine; public VueMotel motel; public NappeNeige nappe; public Traces traces; public Effets effets; public Acteurs acteurs; public Animaux animaux; public Adam adam; public Contexte contexte; public Activites activites; public Decoration deco; public readonly Grille grille = new Grille();
        public string mode = "charge"; public int vitesse = 1, place = 1; public bool pause; public DateTime? enregistre; public (double x, double z, string nom)? guide; public double veillee; double sommeil, reste; float depuis, attente, titre; readonly List<Walker> marcheurs = new List<Walker>(); Texture portrait; public bool Dort => sommeil > 0;

        public Partie(Catalogue c, Camera cam, Light soleil, Transform monde, UnityEngine.Rendering.Volume image) { Courante = this; C = c; this.cam = cam; this.monde = monde; F = new Fabrique(c); reglages = Reglages.Charger(); qualite = new Qualite(reglages, cam); sons = new Sons(monde); entrees = new Entrees(); ambiance = new Ambiance(c, soleil, monde); reflets = new Reflets(monde); volume = new Volumetrique(cam, c.volume); etalonnage = new Etalonnage(image); AppliquerReglages(); }
        public void AppliquerReglages() { sons.musique = reglages.musique; sons.effets = reglages.effets; sons.ambiance = reglages.ambiance; entrees.sensibilite = reglages.sensibilite; entrees.courseAuto = reglages.courseAuto; qualite.Appliquer(); }
        public void ConstruireNature() { nature = new Nature(F, monde); sapins = nature.foret.Nombre; traces = new Traces(C); }
        public void Vibrer(int force) { if (reglages.vibrations && mode == "jeu") Natif.Vibrer(force); }

        /// <summary>(Re)construit tout ce qui dépend de la partie.</summary>
        public void Charger(Etat S)
        {
            if (racine) { acteurs.Fermer(); racine.gameObject.SetActive(false); Repere.Detruire(racine.gameObject); } racine = F.Vide("Partie", monde).transform; vitesse = 1; guide = null; sommeil = 0; reste = 0; veillee = 0; sons.Moteur(null); traces.Nettoyer(); var G = this.G = new Jeu(S);
            motel = new VueMotel(G, F, racine, nature.foret, sapins) { bruit = (p, o) => { if (mode == "jeu" && U.Hypot(p.x - adam.x, p.z - adam.z) < 14) sons.Porte(o); } }; nappe = new NappeNeige(G, F, racine); effets = new Effets(F, racine); Obstacles(); adam = new Adam(this); Couches.Mettre(adam.corps.o, Couches.Adam); reflets.Refaire(); acteurs = new Acteurs(this) { max = qualite.Monde }; animaux = new Animaux(this); contexte = new Contexte(this); activites = new Activites(this); deco = new Decoration(this); Accrocher(); nature.Rafraichir();
            G.OnLayout += () => { Obstacles(); if (!deco.active) motel.Construire(); }; G.OnRoom += id => motel.Salete(id); G.OnVeh += () => adam.Vehicules(); G.OnCrates += () => acteurs.caissesChangees = true; Action<T> Jeu<T>(Action<T> f) => a => { if (mode == "jeu") f(a); };
            G.OnNote += (t, i) => { if (mode == "jeu") ui.Avis(t, i); }; G.OnMsg += (f, t) => { if (mode == "jeu") ui.Avis($"{f} : {t}", "msg"); }; G.OnRing += () => { if (mode == "jeu") sons.Jouer("telephone", .5f); }; G.OnArrived += Jeu<Guest>(g => { if (adam.dedans || U.Hypot(adam.x, adam.z - 8) < 30) sons.Jouer("sonnette", .5f); }); G.OnGoal += (t, r) => { if (mode == "jeu") { ui.Avis($"Objectif réussi : {t}, +{U.Nb(r)} kr.", "target"); sons.Jouer("bien"); } }; G.OnAch += Jeu<string>(n => ui.Avis("Succès : " + n, "star")); G.OnVeillee += () => veillee = G.S.t + 180;
        }
        void Obstacles() { var l = new List<Box>(G.cols); l.AddRange(nature.obstacles); grille.Remplir(l); }

        /// <summary>Portrait d'Adam accroché à la réception : une vraie photo du personnage, prise une seule fois au démarrage.</summary>
        public IEnumerator Portraiturer()
        {
            var t = new RenderTexture(384, 480, 24, RenderTextureFormat.ARGB32) { name = "portrait", antiAliasing = 4 }; var o = F.Vide("studio", monde); o.transform.position = new Vector3(0, 40, 700); var p = new Pantin(F, "adam", o.transform, 1) { fixe = true }; p.Animer(1, Pose.Debout); var c = F.Vide("appareil", o.transform).AddComponent<Camera>(); c.transform.localPosition = Repere.P(.22, 1.68, 1.75); c.transform.rotation = Quaternion.LookRotation(o.transform.TransformPoint(new Vector3(0, 1.58f, 0)) - c.transform.position); c.fieldOfView = 24; c.nearClipPlane = .1f; c.farClipPlane = 8; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Repere.Hex("#22405f"); c.targetTexture = t; c.depth = -10;
            var jour = Vitrine(); jour.t = 11 * 60; jour.flags.Remove("aurora"); jour.weather.k = "nuages"; ambiance.Avancer(jour, 0, Vector3.zero, false, true, 0);   // lumière douce de fin de matinée, le temps de la pose
            yield return null; yield return new WaitForEndOfFrame(); var photo = new RenderTexture(384, 480, 0, RenderTextureFormat.ARGB32) { name = "portrait" }; Graphics.Blit(t, photo); portrait = photo; c.enabled = false; c.targetTexture = null; Repere.Detruire(o); t.Release(); Repere.Detruire(t);   // la photo seule, sans ce qui a servi à la prendre
            Accrocher(); ambiance.Avancer(G.S, 0, Vector3.zero, false, true, 1);
        }
        void Accrocher() { if (!portrait || motel == null) return; var q = motel.Portrait(); if (q == null) return; var r = F.Image(portrait, .68f, .85f, racine); r.transform.localRotation = q.Value.q; r.transform.localPosition = q.Value.p + q.Value.q * Vector3.forward * .03f; }

        public static Etat Vitrine() { var d = Etat.Nouveau(); d.t = 19 * 60; d.flags["aurora"] = 1; return d; }
        public void Titre(bool premiere = false)
        {
            mode = "titre"; ui.Fermer(); if (!premiere) Charger(Vitrine()); var S = G.S; S.weather.k = "clair"; S.weather.until = 1e9; adam.Replacer(1.15, 24.5, .22); adam.premiere = false; adam.corps.o.SetActive(true); adam.corps.o.transform.localPosition = Repere.P(1.15, .02, 24.5); adam.corps.o.transform.localRotation = Repere.R(.22); titre = 0; pause = false; ui.Mode("titre"); ui.menus.Titre(); ambiance.Avancer(S, 0, Vector3.zero, false, true, 1);
        }
        public void Commencer(Etat S, int place) { this.place = place; Charger(S ?? Etat.Nouveau()); mode = "jeu"; ui.Fermer(); ui.menus.Cacher(); ui.Mode("pied"); pause = false; Enregistrer(); if (S == null) adam.Replacer(Plan.Spawn.x, Plan.Spawn.z, Math.PI); ambiance.Avancer(G.S, 0, Vector3.zero, false, G.elec, 1); }
        public bool Enregistrer() { if (mode != "jeu") return false; depuis = 0; bool ok = Sauvegarde.Ecrire(place, G.S); if (ok) enregistre = DateTime.Now; return ok; }
        public void Pauser(bool b) { pause = b; qualite.Menu(b); if (b) { entrees.Relacher(); ui.Relacher(); } }
        public void Vitesse() { vitesse = vitesse == 1 ? 2 : vitesse == 2 ? 4 : 1; }
        public void Vue() { adam.premiere = !adam.premiere; adam.tangage = adam.premiere ? 0 : .16f; adam.corps.o.SetActive(true); }
        public void Dormir(double minutes) { sommeil = minutes; ui.Noir(minutes > 130 ? "Adam dort. Le motel continue de tourner." : "Adam se repose."); }

        public void Avancer(float dt)
        {
            var S = G.S; float allure = pause ? 0 : vitesse; bool jeu = mode == "jeu"; entrees.Lire(jeu && !pause && sommeil <= 0 && !deco.active);
            if (sommeil > 0) { float t0 = Time.realtimeSinceStartup; while (sommeil > 0 && Time.realtimeSinceStartup - t0 < .02f) { G.Step(.25); sommeil -= .25; } if (sommeil <= 0) { sommeil = 0; ui.Noir(null); G.snowDirty = true; motel.SansAttendre(); Enregistrer(); } }
            else if (!pause) { reste += dt * (mode == "titre" ? .25 : vitesse); int n = 0; while (reste >= .05 && n++ < 12) { G.Step(.05); reste -= .05; } if (reste > .5) reste = 0; if (jeu && (depuis += dt) > 45) Enregistrer(); }
            Pantin.Oeil = cam.transform.position; if (mode == "titre") CameraTitre(dt); else if (deco.active) deco.Cadrer(); else if (!pause) { adam.Avancer(dt, entrees, jeu && sommeil <= 0); activites.Avancer(dt); if ((attente -= dt) <= 0) { attente = .14f; ui.Actes(activites.EnPeche ? activites.ActesPeche() : contexte.Chercher()); } }

            double fx = deco.active ? deco.cx : adam.x, fz = deco.active ? deco.cz : adam.z; bool dedans = adam.dedans && !deco.active && mode == "jeu"; float vie = pause && !deco.active ? 0 : dt; var foyer = Repere.P(fx, adam.y, fz);
            marcheurs.Clear(); foreach (var g in S.guests) if (g.st != "drive" && g.st != "leave" && (g.act == null || !g.act.away)) marcheurs.Add(g); foreach (var s in S.staff) if (s.st != "off") marcheurs.Add(s); motel.Avancer(vie, fx, fz, marcheurs, deco.active ? 1e6 : adam.x, adam.z); nappe.Avancer(dt); acteurs.max = qualite.Monde; acteurs.Avancer(Mathf.Max(vie, .0001f), allure); animaux.Avancer(vie, adam.v);
            ambiance.Avancer(S, dt, foyer, dedans, G.elec, qualite.Neige); lampes.appoint = mode == "titre" ? projecteur : null; lampes.Choisir(motel.LampesActives(nature.lampes), foyer + Vector3.up, ambiance); traces.Avancer(vie, foyer, ambiance.chute); int palier = qualite.Niveau; Phares.Avancer(dt, mode == "jeu" ? adam.vehicule : null, ambiance); ambiance.volumes = palier > 0; volume.Avancer(dt, ambiance, pause ? Math.Min(palier, 1) : palier); reflets.Avancer(dt, foyer, dedans ? VueMotel.PieceDe(S, fx, fz) : null, S.t, qualite.Detail, palier > 0); etalonnage.Avancer(dt, ambiance, reglages.style, qualite.Halo); F.instances.Dessiner(cam, Mathf.Lerp(70, 130, qualite.Detail)); effets.Avancer(Mathf.Min(vie, .05f), G, adam, nature, ambiance.vent, cam, deco.active); nature.Avancer(dt, cam.transform.position.x * -1, cam.transform.position.z, S, cam, qualite.Detail);
            double feu = Math.Min(U.Hypot(fx, fz + 6), dedans && adam.chalet == null ? U.Hypot(fx - 5.2, fz - 10.2) : 99); if (adam.chalet != null) feu = Math.Min(feu, 3); sons.Avancer(dt, ambiance.vent, dedans, ambiance.nuit, (float)feu, ambiance.aurore, S.guests.Count, veillee > S.t, true); ui.Avancer(dt); qualite.Mesurer(dt);
        }
        public void Dispose() { entrees.Dispose(); traces?.Dispose(); nature?.Dispose(); reflets.Dispose(); volume.Dispose(); Courante = null; }
        /// <summary>Lumière douce posée devant Adam sur l'écran titre, pour qu'on voie son visage la nuit.</summary>
        readonly Lampes.Lampe projecteur = new Lampes.Lampe { p = Repere.P(2.5, 2.25, 26.3), min = new Vector3(-9, -5, 20), max = new Vector3(5, 60, 32), c = Repere.Hex("#ffd3a4").linear, i = 2.1f, portee = 5.5f, ext = true };
        void CameraTitre(float dt)
        {
            titre += dt; float a = Mathf.Sin(titre * .12f) * .1f; var h = adam.corps; h.Animer(dt, titre % 14 < 2.2f && titre > 1 ? Pose.Salue : Pose.Hanches, 0, regard: new Vector2(Mathf.Sin(titre * .3f) * .2f, 0)); var p = Repere.P(1.45 + a * 2, 1.5, 26.8); cam.transform.position = p; cam.transform.rotation = Quaternion.LookRotation(Repere.P(.15, 1.52, 24.5) - p);
        }
    }
}
