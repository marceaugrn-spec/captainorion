using System;
using System.Collections.Generic;
using UnityEngine;
using static Motel.Vue.Synthe;

namespace Motel.Vue
{
    /// <summary>Vent, feu, pas dans la neige, moteurs, musique au coin du feu. Trois volumes indépendants : musique, effets, ambiance.</summary>
    public class Sons
    {
        readonly Transform racine; readonly AudioSource[] voix = new AudioSource[14], notes = new AudioSource[18]; int iv, ino; AudioSource vent, siffle, feu, aurore, moteur; readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly Dictionary<int, AudioClip> cordes = new Dictionary<int, AudioClip>(), celesta = new Dictionary<int, AudioClip>(); readonly System.Random rnd = new System.Random();
        public float musique = .45f, effets = .8f, ambiance = .6f; float cibleMoteur, hauteurMoteur = 1; double prochaine; int mesure, melodie = 5;
        static readonly int[][] Accords = { new[] { 0, 7, 16, 14 }, new[] { -5, 7, 14, 11 }, new[] { -3, 7, 16, 12 }, new[] { -7, 9, 16, 12 } }, Valse = { new[] { -3, 9, 12, 16 }, new[] { -5, 7, 11, 14 }, new[] { -7, 9, 12, 17 }, new[] { -8, 8, 11, 16 } }; static readonly int[] Gamme = { 9, 11, 12, 14, 16, 17, 19, 21, 23, 24 }, Haut = { 24, 26, 28, 31, 33, 36 }; static readonly float[] Chance = { 1, .8f, .9f, .5f, .85f, .7f, .8f, .35f }; static readonly int[] Rang = { 0, 0, 1, 2, 0, 1, 2, 1 };

        public Sons(Transform parent)
        {
            racine = new GameObject("Sons").transform; racine.SetParent(parent, false); for (int i = 0; i < voix.Length; i++) voix[i] = Source("voix" + i); for (int i = 0; i < notes.Length; i++) notes[i] = Source("note" + i); Bruitages();
            vent = Boucle("vent", new Synthe(3).Souffle(420, .7f, Filtre.Bas)); siffle = Boucle("sifflement", new Synthe(3).Souffle(820, 14, Filtre.Bande)); feu = Boucle("feu", new Synthe(2).Souffle(260, .5f, Filtre.Bas)); aurore = Boucle("aurore", new Synthe(3).Souffle(5200, 9, Filtre.Bande)); moteur = Source("moteur"); moteur.loop = true;
        }
        AudioSource Source(string n) { var o = new GameObject(n); o.transform.SetParent(racine, false); var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.bypassReverbZones = true; return s; }
        AudioSource Boucle(string n, Synthe s) { var a = Source(n); a.clip = s.Clip(n); a.loop = true; a.volume = 0; a.Play(); return a; }
        void C(string nom, params Synthe[] l) { var a = new AudioClip[l.Length]; for (int i = 0; i < l.Length; i++) a[i] = l[i].Clip(nom + i); clips[nom] = a; }
        void Bruitages()
        {
            Synthe Neige() { var s = new Synthe(.2f); for (int i = 0; i < 5; i++) s.Bruit(1500 + Alea * 2100, 1.3f, .035f + Alea * .03f, .3f + Alea * .3f, Filtre.Bande, i * .021f); return s.Bruit(420, .7f, .1f, .3f, Filtre.Bas); } Synthe Voix(float b) { var s = new Synthe(.75f); for (int i = 0; i < 5; i++) s.Ton(b * (.9f + Alea * .35f), .1f, .16f, Onde.Scie, i * .12f); return s; } Synthe Crepite() => new Synthe(.06f).Bruit(1500 + Alea * 3200, 3, .012f + Alea * .03f, .9f);
            C("pas_neige", Neige(), Neige(), Neige(), Neige()); C("pas_bois", new Synthe(.1f).Bruit(900, .9f, .05f, .5f).Ton(135, .07f, .5f, Onde.Sinus, 0, 78), new Synthe(.1f).Bruit(780, .9f, .05f, .5f).Ton(122, .07f, .5f, Onde.Sinus, 0, 72)); C("pas_glace", new Synthe(.1f).Bruit(3400, 1.6f, .045f, .5f).Ton(1150, .05f, .14f, Onde.Sinus, 0, 760));
            C("clic", new Synthe(.05f).Bruit(2600, 3, .03f, .8f)); C("porte_ouvre", new Synthe(.35f).Bruit(420, 4, .26f, .7f).Ton(150, .16f, .3f, Onde.Triangle, 0, 70)); C("porte_ferme", new Synthe(.35f).Bruit(420, 4, .26f, .7f).Ton(95, .16f, .4f, Onde.Triangle, .12f, 70)); C("pose", new Synthe(.12f).Ton(220, .1f, .4f, Onde.Triangle, 0, 110).Bruit(900, 1, .07f, .4f)); { var s = new Synthe(.6f); for (int i = 0; i < 3; i++) s.Bruit(3000 + i * 500, 1.4f, .12f, .3f, Filtre.Bande, i * .1f); C("propre", s.Ton(1180, .3f, .14f, Onde.Sinus, .25f)); }
            C("bien", new Synthe(.5f).Ton(523, .3f, .2f, Onde.Triangle).Ton(659, .3f, .2f, Onde.Triangle, .08f).Ton(784, .3f, .2f, Onde.Triangle, .16f)); C("caisse", new Synthe(.4f).Ton(1320, .14f, .14f, Onde.Carre).Ton(1760, .28f, .12f, Onde.Carre, .07f)); C("mal", new Synthe(.35f).Ton(240, .3f, .3f, Onde.Scie, 0, 150)); C("sonnette", new Synthe(1).Ton(1560, .9f, .3f).Ton(3120, .5f, .1f)); { var s = new Synthe(.8f); for (int i = 0; i < 2; i++) s.Ton(880, .14f, .22f, Onde.Triangle, i * .32f).Ton(1100, .14f, .22f, Onde.Triangle, i * .32f + .15f); C("telephone", s); }
            C("pelle", new Synthe(.35f).Bruit(1100, .8f, .28f, .7f), new Synthe(.35f).Bruit(1300, .8f, .3f, .7f)); { var s = new Synthe(.65f); for (int i = 0; i < 9; i++) s.Ton(700 + Alea * 800, .07f, .12f, Onde.Sinus, i * .06f); C("verse", s); } C("cuit", new Synthe(.95f).Bruit(5200, .7f, .9f, .35f, Filtre.Haut)); C("choc", new Synthe(.3f).Bruit(260, .8f, .25f, 1.4f, Filtre.Bas)); C("photo", new Synthe(.16f).Bruit(3400, 2, .04f, .9f).Bruit(2100, 2, .05f, .7f, Filtre.Bande, .08f)); C("hache", new Synthe(.35f).Ton(190, .12f, .5f, Onde.Triangle, 0, 70).Bruit(1250, 1.2f, .07f, .9f).Bruit(700, .8f, .22f, .4f, Filtre.Bande, .09f)); C("voixm", Voix(125), Voix(118)); C("voixf", Voix(215), Voix(228));
            C("feu", Crepite(), Crepite(), Crepite(), Crepite(), Crepite()); { var s = new Synthe(.6f); for (int i = 0; i < 3; i++) s.Ton(i % 2 == 1 ? 2700 : 3350, .11f, .2f, Onde.Sinus, i * .15f, i % 2 == 1 ? 2150 : 3480); C("oiseau", s); } C("hibou", new Synthe(1.3f).Ton(355, .28f, .3f, Onde.Sinus, 0, 318).Ton(355, .12f, .3f, Onde.Sinus, .5f, 318).Ton(355, .5f, .3f, Onde.Sinus, .68f, 318)); C("loup", new Synthe(3).Loup());
        }
        AudioSource Emettre(AudioClip c, float v, float h = 1) { iv = (iv + 1) % voix.Length; var s = voix[iv]; s.Stop(); s.clip = c; s.volume = v; s.pitch = h; s.Play(); return s; }
        public void Jouer(string nom, float v = 1) { if (effets > .01f && clips.TryGetValue(nom, out var l)) Emettre(l[rnd.Next(l.Length)], v * effets, .96f + (float)rnd.NextDouble() * .08f); }
        void Fond(string nom, float v) { if (ambiance > .01f && clips.TryGetValue(nom, out var l)) Emettre(l[rnd.Next(l.Length)], v * ambiance, .92f + (float)rnd.NextDouble() * .16f); }
        public void Pas(float v, string sol) => Jouer("pas_" + sol, v * .45f); public void Porte(bool ouvre) => Jouer(ouvre ? "porte_ouvre" : "porte_ferme", .6f);
        public void Moteur(string k) { if (k == null) { cibleMoteur = 0; return; } float f = k == "motoneige" ? 74 : k == "camion" ? 34 : k == "tracteur" ? 38 : k == "chasseneige" ? 36 : 48; string n = "moteur" + f; if (!clips.ContainsKey(n)) C(n, new Synthe(Mathf.Round(f) / f * 2).Moteur(f)); moteur.clip = clips[n][0]; moteur.volume = 0; moteur.Play(); cibleMoteur = .28f; }
        public void Regime(float vitesse, float gaz) { hauteurMoteur = .85f + vitesse * 4 % 1 * .55f + vitesse * .7f; cibleMoteur = .28f + gaz * .24f; }
        public void Pause(bool b) => AudioListener.pause = b;

        /// <summary>feuA : distance du feu le plus proche.</summary>
        public void Avancer(float dt, float force, bool dedans, float nuit, float feuA, float auroreF, int monde, bool veillee, bool joue)
        {
            float t = Time.unscaledTime, k = 1 - Mathf.Exp(-dt * 2), pres = Mathf.Max(0, 1 - feuA / 9), dehors = dedans ? 0 : 1; void V(AudioSource s, float v) => s.volume += (v * ambiance - s.volume) * k; V(vent, (.09f + force * .75f) * (dedans ? .24f : 1)); vent.pitch = .75f + force * .8f + Mathf.Sin(t * .7f) * .08f; V(siffle, force * force * (dedans ? .22f : .42f) * (.6f + .4f * Mathf.Sin(t * .53f) * Mathf.Sin(t * .31f))); siffle.pitch = .8f + force * .45f + .16f * Mathf.Sin(t * .37f) + .07f * Mathf.Sin(t * 1.3f); V(feu, pres * .5f * (.85f + .15f * Mathf.Sin(t * 9))); V(aurore, dehors * auroreF * .06f * (1 + Mathf.Sin(t * .9f)));
            moteur.volume += (cibleMoteur * effets - moteur.volume) * (1 - Mathf.Exp(-dt * 8)); moteur.pitch += (hauteurMoteur - moteur.pitch) * (1 - Mathf.Exp(-dt * 12)); if (cibleMoteur == 0 && moteur.volume < .01f && moteur.isPlaying) moteur.Stop(); bool Tire(float parSeconde) => rnd.NextDouble() < parSeconde * dt;
            if (pres > .05f && Tire(8 * pres)) Fond("feu", (.2f + (float)rnd.NextDouble() * .5f) * pres); if (dehors > 0 && force < .6f) { if (nuit < .3f && Tire(.1f)) Fond("oiseau", .12f); if (nuit > .6f && Tire(.036f)) Fond("hibou", .16f); if (nuit > .6f && Tire(.012f)) Fond("loup", .16f); } if (monde > 1 && dedans && Tire(.35f)) Fond(rnd.Next(2) == 0 ? "voixm" : "voixf", .05f); if (joue) Musique(veillee);
        }
        AudioClip Note(int n, bool cel) { var d = cel ? celesta : cordes; if (d.TryGetValue(n, out var c)) return c; float f = 130.81f * Mathf.Pow(2, n / 12f); return d[n] = (cel ? new Synthe(1.6f).Ton(f, 1.5f, .5f).Ton(f * 3.01f, .5f, .11f) : new Synthe(1.8f).Corde(f, .8f)).Clip((cel ? "cel" : "corde") + n); }
        void Jouer(int n, float v, double a, bool cel = false) { ino = (ino + 1) % notes.Length; var s = notes[ino]; s.Stop(); s.clip = Note(n, cel); s.volume = v * musique; s.PlayScheduled(a); }
        void Musique(bool valse)
        {
            double t = AudioSettings.dspTime; if (musique < .01f) return; if (prochaine < t) prochaine = t + .15; double b = valse ? 60.0 / 152 : 60.0 / 76 / 2; int L = valse ? 6 : 8; double R() => rnd.NextDouble();
            for (int g = 0; prochaine < t + .6 && g < 8; g++)
            {
                int i = mesure % L, m = mesure / L, sec = m % 14; double a = prochaine; if (valse)
                {
                    var c = Valse[m % 4]; if (i == 0) Jouer(c[0], .5f, a); if (i == 2 || i == 4) for (int q = 1; q < 4; q++) Jouer(c[q], .2f, a + q * .008); if (i % 2 == 0 || R() < .4) { melodie = Mathf.Clamp(melodie + (R() < .5 ? -1 : 1) * (R() < .3 ? 2 : 1), 0, 9); Jouer(12 + (i == 0 ? c[1 + m % 3] : Gamme[melodie]), .42f, a); }
                }
                else { var c = Accords[m / 2 % 4]; if (sec < 10) { if (i == 0) Jouer(c[0], .45f, a); else if (i == 4) Jouer(c[0] + 7, .24f, a); if (Chance[i] > R()) Jouer(c[1 + Rang[i]], .24f + (float)R() * .08f, a); } if (sec > 3 && (i == 0 || i == 3 || i == 6) && R() < .42) Jouer(Haut[rnd.Next(6)], .09f, a, true); }
                prochaine += b * (valse ? 1 : mesure % 2 == 1 ? .95 : 1.05); mesure++;
            }
        }
    }
}
