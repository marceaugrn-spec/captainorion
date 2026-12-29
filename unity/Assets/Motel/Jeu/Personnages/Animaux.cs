using System;
using System.Collections.Generic;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Faune polaire : chaque bête vit autour de son territoire, fuit si on arrive trop vite, et n'existe que près du joueur.</summary>
    public class Animaux
    {
        public class Bete { public string k; public double hx, hz, x, z, ry, cap; public string st = "calme"; public float t, phase, y, v; public GameObject o; public readonly List<Transform> pattes = new List<Transform>(), ailes = new List<Transform>(); }
        static readonly Dictionary<string, double[]> Territoires = new Dictionary<string, double[]> { ["renard"] = new double[] { 18, 120, -60, -70 }, ["lievre"] = new double[] { -40, 78, 50, -60 }, ["renne"] = new double[] { -30, -86, 106, 72 }, ["elan"] = new double[] { -96, 62, 110, -60 }, ["loup"] = new double[] { -110, -84, 140, -100 }, ["chouette"] = new double[] { 46, 66, -58, -44 } };
        readonly List<Bete> betes = new List<Bete>(); readonly Partie P; readonly Transform racine; readonly System.Random rnd = new System.Random(); public Bete proche; public double distance = 1e9; double H(double a = 1) => (rnd.NextDouble() - .5) * a;
        public Animaux(Partie p) { P = p; racine = p.F.Vide("Animaux", p.racine).transform; foreach (var a in Db.Animals.Values) for (int i = 0; i < a.n; i++) { var h = Territoires[a.k]; int j = i % 2 * 2; betes.Add(new Bete { k = a.k, hx = h[j], hz = h[j + 1], x = h[j] + H(26), z = h[j + 1] + H(26), ry = rnd.NextDouble() * 6, t = (float)rnd.NextDouble() * 6 }); } }
        public IReadOnlyList<Bete> Toutes => betes;
        void Creer(Bete a)
        {
            var L = P.F.C.betes; var o = a.o = P.F.Vide(a.k, racine); P.F.Objet(L, a.k, o.transform, true); var i = L.Info(a.k).patte; bool oiseau = a.k == "chouette"; a.pattes.Clear(); a.ailes.Clear();
            for (int n = 0; n < (oiseau ? 2 : 4); n++) { var r = P.F.Objet(L, a.k + "_patte", o.transform, true); r.transform.localPosition = Repere.P((n % 2 * 2 - 1) * i[2], i[0], oiseau ? 0 : (n < 2 ? 1 : -1) * i[3]); a.pattes.Add(r.transform); }
            if (oiseau) foreach (float s in new[] { -1f, 1f }) { var r = P.F.Objet(L, "chouette_aile", o.transform, true); r.transform.localPosition = Repere.P(s * .09, .32, 0); r.transform.localScale = new Vector3(s, 1, 1); a.ailes.Add(r.transform); } var om = P.F.OmbreDouce(o.transform, i[2] * 5, i[3] * 3.4f + .3f); om.transform.localPosition = new Vector3(0, .02f, 0);
        }
        public void Avancer(float dt, float vitesse)
        {
            var S = P.G.S; bool nuit = Temps.SunAlt(S.t) < .05, tempete = S.weather.k == "tempete"; proche = null; distance = 1e9; double px = P.adam.x, pz = P.adam.z;
            foreach (var a in betes)
            {
                var D = Db.Animals[a.k]; double d = U.Hypot(a.x - px, a.z - pz); if (d > 115 || D.night && !nuit || tempete) { if (a.o) { Repere.Detruire(a.o); a.o = null; } continue; } if (!a.o) Creer(a); a.t -= dt;
                if (D.shy > 0 && d < D.shy * (1 + vitesse * .14) && a.st != "fuite") { a.st = "fuite"; a.t = 2.6f + (float)rnd.NextDouble() * 2; a.ry = Math.Atan2(a.x - px, a.z - pz) + H(.7); }
                else if (a.t < 0) { if (a.st == "calme") { a.st = "marche"; a.t = 3 + (float)rnd.NextDouble() * 5; a.cap = U.Hypot(a.x - a.hx, a.z - a.hz) > 26 ? Math.Atan2(a.hx - a.x, a.hz - a.z) : a.ry + H(2.2); } else { a.st = "calme"; a.t = 2 + (float)rnd.NextDouble() * 6; } }
                bool fuit = a.st == "fuite"; float tv = fuit ? (float)D.speed : a.st == "marche" ? Mathf.Min(1.1f, (float)D.speed * .25f) : 0; a.v += (tv - a.v) * Mathf.Min(1, dt * 3); if (a.st == "marche") a.ry += U.Wrap(a.cap - a.ry) * Math.Min(1, dt * 2);
                double nx = a.x + Math.Sin(a.ry) * a.v * dt, nz = a.z + Math.Cos(a.ry) * a.v * dt; if (Math.Abs(nx) < Relief.Limite && Math.Abs(nz) < Relief.Limite && !(nx > -46 && nx < 50 && nz > -28 && nz < 38)) { a.x = nx; a.z = nz; } else a.ry += 2.4;
                bool vole = D.fly && (fuit || a.y > .3f), grand = a.k == "elan" || a.k == "renne"; a.y += ((fuit && D.fly ? 9 : 0) - a.y) * Mathf.Min(1, dt * (fuit ? .9f : .5f)); a.phase += dt * (3 + a.v * (grand ? 1.9f : 3.2f)); float sw = vole ? 0 : Mathf.Min(.75f, a.v * .3f), g = (float)Relief.H(a.x, a.z);
                a.o.transform.localPosition = Repere.P(a.x, g + a.y + (fuit && !vole ? Mathf.Abs(Mathf.Sin(a.phase)) * .16f : 0), a.z); a.o.transform.localRotation = Repere.R(a.ry); for (int i = 0; i < a.pattes.Count; i++) a.pattes[i].localRotation = Repere.Euler(Mathf.Sin(a.phase + (i == 0 || i == 3 ? 0 : Mathf.PI)) * sw + (vole ? 1.2f : 0), 0, 0);
                for (int i = 0; i < a.ailes.Count; i++) { float s = i * 2 - 1; a.ailes[i].localRotation = Repere.Euler(0, 0, s * (vole ? Mathf.Sin(a.phase * 1.7f) * .6f : -1.4f)); a.ailes[i].localScale = new Vector3(s * (vole ? 1 : .5f), 1, 1); } if (d < distance) { distance = d; proche = a; }
            }
        }
    }
}
