using System;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Petit synthétiseur : tous les bruits du jeu sont calculés au démarrage, aucun fichier son à charger.</summary>
    public class Synthe
    {
        public const int Freq = 32000; public enum Onde { Sinus, Triangle, Carre, Scie } public enum Filtre { Bas, Bande, Haut }
        readonly float[] d; static readonly System.Random R = new System.Random(7); public static float Alea => (float)R.NextDouble();
        public Synthe(float duree) { d = new float[Mathf.CeilToInt(duree * Freq)]; }
        static float Env(float t, float duree, float attaque) => t < attaque ? t / attaque : Mathf.Pow(.0015f, (t - attaque) / Mathf.Max(.001f, duree - attaque));

        /// <summary>Bruit filtré (souffle, neige, frottement).</summary>
        public Synthe Bruit(float f, float q, float duree, float v, Filtre k = Filtre.Bande, float a = 0)
        {
            float w = 2 * Mathf.PI * Mathf.Min(f, Freq * .45f) / Freq, al = Mathf.Sin(w) / (2 * q), c = Mathf.Cos(w), a0 = 1 + al, b0, b1, b2; if (k == Filtre.Bas) { b1 = 1 - c; b0 = b2 = b1 / 2; } else if (k == Filtre.Haut) { b1 = -(1 + c); b0 = b2 = -b1 / 2; } else { b0 = al; b1 = 0; b2 = -al; }
            float x1 = 0, x2 = 0, y1 = 0, y2 = 0; int i0 = (int)(a * Freq), n = (int)(duree * Freq); for (int i = 0; i < n && i0 + i < d.Length; i++) { float x = Alea * 2 - 1, y = (b0 * x + b1 * x1 + b2 * x2 + 2 * c * y1 - (1 - al) * y2) / a0; x2 = x1; x1 = x; y2 = y1; y1 = y; d[i0 + i] += y * v * Env(i / (float)Freq, duree, .008f); } return this;
        }
        public Synthe Ton(float f, float duree, float v, Onde o = Onde.Sinus, float a = 0, float f2 = 0)
        {
            double p = 0; int i0 = (int)(a * Freq), n = (int)(duree * Freq); for (int i = 0; i < n && i0 + i < d.Length; i++) { float t = i / (float)n; p += (f2 > 0 ? f * Mathf.Pow(f2 / f, t) : f) / Freq; float x = (float)(p - Math.Floor(p)), y = o == Onde.Sinus ? Mathf.Sin(x * 2 * Mathf.PI) : o == Onde.Triangle ? 1 - 4 * Mathf.Abs(x - .5f) : o == Onde.Carre ? (x < .5f ? .7f : -.7f) : (2 * x - 1) * .7f; d[i0 + i] += y * v * Env(i / (float)Freq, duree, .01f); } return this;
        }
        /// <summary>Corde pincée (Karplus-Strong), pour la guitare.</summary>
        public Synthe Corde(float f, float v)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(Freq / f)); for (int i = 0; i < n && i < d.Length; i++) d[i] = (Alea * 2 - 1) * (i < n / 2 ? 1 : .4f) * v; for (int i = n; i < d.Length; i++) d[i] = d[i - n] * .52f + d[i - n + 1] * .476f; return this;
        }
        /// <summary>Hurlement de loup au loin.</summary>
        public Synthe Loup() { double p = 0; float f0 = 320; for (int i = 0; i < d.Length; i++) { float t = i / (float)Freq, f = f0 * (t < .7f ? Mathf.Lerp(1, 1.62f, t / .7f) : t < 1.5f ? 1.62f : Mathf.Lerp(1.62f, 1.15f, (t - 1.5f) / 1.3f)), e = Mathf.Clamp01(t / .6f) * Mathf.Clamp01((2.9f - t) / 1.2f); p += f * (1 + .006f * Mathf.Sin(t * 32)) / Freq; float x = (float)(p - Math.Floor(p)); d[i] += (1 - 4 * Mathf.Abs(x - .5f)) * e * .3f; } return this; }
        /// <summary>Moteur : trois harmoniques et un peu de souffle, bouclés sur un nombre entier de périodes.</summary>
        public Synthe Moteur(float f) { float b = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)Freq, x = t * f % 1, y = t * f * 2 % 1, z = t * f * .5f % 1; float s = (2 * x - 1) * .5f + (y < .5f ? .3f : -.3f) + (z < .5f ? .3f : -.3f); b += (s - b) * .12f; d[i] = b * .8f; } return this; }
        /// <summary>Boucle de souffle continue, raccordée à elle-même.</summary>
        public Synthe Souffle(float f, float q, Filtre k)
        {
            int n = d.Length, m = Freq / 4; var s = new Synthe((n + m) / (float)Freq); s.BruitPlat(f, q, k); float max = 0; for (int i = 0; i < n; i++) { float w = i < m ? i / (float)m : 1; d[i] = s.d[i] * w + (i < m ? s.d[n + i] * (1 - w) : 0); max = Mathf.Max(max, Mathf.Abs(d[i])); } for (int i = 0; i < n; i++) d[i] *= .8f / Mathf.Max(.001f, max); return this;
        }
        void BruitPlat(float f, float q, Filtre k) { float w = 2 * Mathf.PI * f / Freq, al = Mathf.Sin(w) / (2 * q), c = Mathf.Cos(w), a0 = 1 + al, b0 = k == Filtre.Bas ? (1 - c) / 2 : al, b1 = k == Filtre.Bas ? 1 - c : 0, b2 = k == Filtre.Bas ? b0 : -al, x1 = 0, x2 = 0, y1 = 0, y2 = 0; for (int i = 0; i < d.Length; i++) { float x = Alea * 2 - 1, y = (b0 * x + b1 * x1 + b2 * x2 + 2 * c * y1 - (1 - al) * y2) / a0; x2 = x1; x1 = x; y2 = y1; y1 = y; d[i] = y; } }
        public float[] Donnees => d;
        public AudioClip Clip(string nom) { for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1, 1); var c = AudioClip.Create(nom, d.Length, 1, Freq, false); c.SetData(d, 0); return c; }
    }
}
