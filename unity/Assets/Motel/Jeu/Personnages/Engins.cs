using System;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Véhicule affiché : caisse, roues qui tournent et braquent, lame, chargement. Suit la pente du terrain.</summary>
    public class Engin
    {
        public readonly GameObject o; public readonly Veh v; public readonly VehicleD D; public readonly Vector3 siege; public readonly bool ouvert; public float vitesse, braquage, derive, tangage, roulis; public bool lameBasse; readonly Transform[] roues = new Transform[4]; readonly bool ski; readonly float rayon; Transform lame; readonly Transform chargement; readonly Fabrique F; float lameY = .55f, angle;
        public Engin(Fabrique f, Veh v, Transform parent)
        {
            F = f; this.v = v; D = Db.Vehicles[v.k]; var i = f.C.vehicules.Info(v.k); o = f.Vide(D.name, parent); f.Objet(f.C.vehicules, v.k, o.transform, true); siege = Repere.P(i.siege[0], i.siege[1], i.siege[2]); ouvert = v.k == "motoneige" || v.k == "tracteur"; ski = v.k == "motoneige"; rayon = i.roue[0]; derive = (float)v.ry;
            if (ski) for (int k = 0; k < 2; k++) { var r = f.Objet(f.C.vehicules, "ski", o.transform, true); r.transform.localPosition = Repere.P((k * 2 - 1) * .52, 0, .92); roues[k] = r.transform; } else Roues(f, o.transform, i.roue, v.k == "tracteur", roues);
            if (v.k == "chasseneige") { lame = f.Objet(f.C.vehicules, "lame", o.transform, true).transform; lame.localPosition = Repere.P(0, lameY, 2.3); }
            var s = f.OmbreDouce(o.transform, (float)D.w * 1.35f, (float)D.l * 1.2f, false); s.transform.localPosition = new Vector3(0, .03f, 0); chargement = f.Vide("chargement", o.transform).transform; Charger();
        }
        /// <summary>Quatre roues à partir des trois tailles du catalogue, mises à l'échelle du véhicule.</summary>
        public static void Roues(Fabrique f, Transform parent, float[] r, bool tracteur, Transform[] roues)
        {
            for (int k = 0; k < 4; k++)
            {
                bool ar = k > 1; float R = tracteur && ar ? .62f : r[0], l = tracteur && ar ? .42f : r[1], x = tracteur && ar ? .72f : r[2]; string n = tracteur && ar ? "roue_tracteur" : R < .36f ? "roue_petite" : R < .45f ? "roue_moyenne" : "roue_grande"; float R0 = n == "roue_tracteur" ? .62f : n == "roue_petite" ? .33f : n == "roue_moyenne" ? .4f : .5f, l0 = n == "roue_tracteur" ? .42f : n == "roue_petite" ? .24f : n == "roue_moyenne" ? .27f : .36f;
                var o = f.Objet(f.C.vehicules, n, parent, true); if (!o) continue; o.transform.localPosition = Repere.P(((k & 1) * 2 - 1) * x, R, ar ? r[4] : r[3]); o.transform.localScale = new Vector3(l / l0, R / R0, R / R0); if ((k & 1) == 0) o.transform.localScale = new Vector3(-l / l0, R / R0, R / R0); roues[k] = o.transform;
            }
        }
        public void Charger() { for (int n = chargement.childCount - 1; n >= 0; n--) { var c = chargement.GetChild(n).gameObject; c.SetActive(false); Repere.Detruire(c); } int i = 0; bool b = v.k == "pickup"; if (!b && v.k != "motoneige") return; foreach (var q in v.cargo) for (int n = 0; n < q.Value; n++, i++) { if (!b && i > 0) return; var r = F.Objet(F.C.meubles, Pantin.Caisse(q.Key), chargement, true); if (r) r.transform.localPosition = Repere.P(b ? -.5 + i % 2 : 0, b ? 1.02 + i / 6 * .46 : .8, b ? -.95 - i % 6 / 2 * .62 : -1.36); } }
        public void Poser(Func<double, double, double> sol, float dt)
        {
            double L = D.l * .32, W = D.w * .4, s = Math.Sin(v.ry), c = Math.Cos(v.ry); double G(double a, double b) => sol(v.x + c * a + s * b, v.z - s * a + c * b); double ag = G(-W, L), ad = G(W, L), rg = G(-W, -L), rd = G(W, -L), f = (ag + ad) / 2, r = (rg + rd) / 2, g = (ag + rg) / 2, d = (ad + rd) / 2; float k = dt >= 1 ? 1 : Repere.Suivi(11, dt), y = o.transform.localPosition.y; y += ((float)(f + r) / 2 - y) * k;
            tangage += (-(float)Math.Atan2(f - r, 2 * L) - tangage) * k; roulis += ((float)Math.Atan2(d - g, 2 * W) + vitesse * braquage * .012f - roulis) * k; o.transform.localPosition = Repere.P(v.x, y, v.z); o.transform.localRotation = Repere.R(v.ry) * Repere.Euler(tangage, 0, roulis);
            if (dt < 1) angle += vitesse * dt / rayon; for (int i = 0; i < 4; i++) if (roues[i]) roues[i].localRotation = Repere.R(i < 2 ? -braquage : 0) * Quaternion.Euler(ski ? 0 : angle * Mathf.Rad2Deg * (v.k == "tracteur" && i > 1 ? rayon / .62f : 1), 0, 0);
            if (lame) { lameY += ((lameBasse ? .02f : .55f) - lameY) * Mathf.Min(1, dt * 5); lame.localPosition = Repere.P(0, lameY, 2.3); }
        }
        public void Detruire() { o.SetActive(false); Repere.Detruire(o); }
    }

    /// <summary>Phares du véhicule conduit : s'allument seuls à la nuit et dans la neige, éclairent la route et percent l'air glacé.</summary>
    public static class Phares
    {
        static readonly int P = Shader.PropertyToID("_MotelPhareP"), D = Shader.PropertyToID("_MotelPhareD"), C = Shader.PropertyToID("_MotelPhareC"); static float force; public static float Force => force; static readonly Color Teinte = new Color(1, .87f, .66f) * 3.4f;
        public static void Avancer(float dt, Engin e, Ambiance a)
        {
            float but = e != null && e.v.fuel > 0 ? Mathf.Clamp01(Mathf.Max((.75f - a.jour) * 2, a.PoudreActuelle * 1.6f - .3f)) : 0; force = Mathf.MoveTowards(force, but, dt * 4); if (e == null) force = 0; Shader.SetGlobalColor(C, new Color(Teinte.r * force, Teinte.g * force, Teinte.b * force, force)); if (force <= 0) return;
            var t = e.o.transform; var p = t.TransformPoint(new Vector3(0, .85f, (float)e.D.l * .5f + .1f)); var d = t.TransformDirection(new Vector3(0, -.075f, 1)).normalized; Shader.SetGlobalVector(P, new Vector4(p.x, p.y, p.z, 1f / (46 * 46))); Shader.SetGlobalVector(D, new Vector4(d.x, d.y, d.z, .885f));
        }
    }

    /// <summary>Voiture de client ou camion de livraison : simple décor mobile.</summary>
    public class Voiture
    {
        public readonly GameObject o; readonly Transform[] roues = new Transform[4]; readonly float rayon; double px, pz; float angle;
        public Voiture(Fabrique f, string modele, Transform parent) { var i = f.C.vehicules.Info(modele); o = f.Vide(modele, parent); f.Objet(f.C.vehicules, modele, o.transform, true); rayon = i.roue[0]; Engin.Roues(f, o.transform, i.roue, false, roues); var s = f.OmbreDouce(o.transform, 2.5f, modele == "livraison" ? 7.5f : 5.2f, false); s.transform.localPosition = new Vector3(0, .03f, 0); }
        public void Poser(double x, double y, double z, double ry) { double d = U.Hypot(x - px, z - pz); if (d < 5) angle += (float)d / rayon * Mathf.Rad2Deg; px = x; pz = z; o.transform.localPosition = Repere.P(x, y, z); o.transform.localRotation = Repere.R(ry); if (d > 0) foreach (var r in roues) if (r) r.localRotation = Quaternion.Euler(angle, 0, 0); }
        public void Detruire() { o.SetActive(false); Repere.Detruire(o); }
    }
}
