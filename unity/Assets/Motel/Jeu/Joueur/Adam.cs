using System;
using System.Collections.Generic;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Un geste en cours : Adam ne bouge plus jusqu'à la fin.</summary>
    public class Geste { public Pose pose = Pose.Travaille; public float t, duree; public double? face; public string nom, objet; public Action fini; public Func<bool> tant; }

    /// <summary>Adam, le patron : marche, course, saut, accroupi, collisions, caméra d'épaule ou à la première personne, conduite.</summary>
    public class Adam
    {
        public const float Rayon = .27f; readonly Partie P; public readonly Pantin corps; public double x, z, ry, lacet; double dir; bool aDir; public float y, vy, v, tangage = .16f; public bool premiere, accroupi, dedans, glace; public RoomPlan chalet; public Engin vehicule; public Geste geste; public Pose? emote; public float emoteT; public float vue;
        float pas, distance = 3, trace, lamePas; Vector3 camPos; readonly Func<Box, bool> sauf; readonly Dictionary<int, Engin> engins = new Dictionary<int, Engin>(); string tenu;
        Etat S => P.G.S; public IEnumerable<Engin> Engins => engins.Values; public bool EnVol => vy != 0;

        public Adam(Partie p) { P = p; var s = p.G.S.player; x = s.x; z = s.z; ry = lacet = s.ry; premiere = s.fp; corps = new Pantin(p.F, "adam", p.racine, 1); sauf = c => c.door != null && P.motel.portes.TryGetValue(c.door, out var d) && d.a > .45f; Vehicules(); y = Sol(x, z); }
        public void Vehicules() { foreach (var v in S.veh) if (!engins.ContainsKey(v.id)) { var e = engins[v.id] = new Engin(P.F, v, P.racine); e.Poser(SolD, 1); } var l = new List<int>(engins.Keys); foreach (var id in l) if (!S.veh.Exists(v => v.id == id)) { if (vehicule == engins[id]) vehicule = null; engins[id].Detruire(); engins.Remove(id); } }
        public Engin Engin(int id) => engins.TryGetValue(id, out var e) ? e : null;
        public float Sol(double x, double z) => (float)SolD(x, z);
        double SolD(double x, double z) => Relief.H(x, z) + (Math.Abs(x) < 26 && z > 12 && z < 41 ? P.nappe.H(x, z) * .42 : 0) + (Plan.InMotel(x, z) || z > 12 && z < 36 && Math.Abs(x) < 24 ? .02 : 0);

        public void Avancer(float dt, Entrees e, bool actif)
        {
            if (actif) { lacet = U.Wrap(lacet - e.regard.x); tangage = Mathf.Clamp(tangage + e.regard.y, premiere && vehicule == null ? -1.3f : -.35f, 1.25f); }
            if (geste != null) { geste.t += dt; if (geste.tant != null && !geste.tant()) geste = null; else if (geste.t >= geste.duree) { var g = geste; geste = null; g.fini?.Invoke(); } }
            if (vehicule != null) Conduire(dt, e, actif); else Marcher(dt, e, actif); Camera(dt, e); S.player.x = x; S.player.z = z; S.player.ry = ry; S.player.fp = premiere;
        }

        void Marcher(float dt, Entrees e, bool actif)
        {
            bool libre = actif && geste == null; float ix = libre ? e.x : 0, iy = libre ? e.y : 0, m = Mathf.Min(1, Mathf.Sqrt(ix * ix + iy * iy)); bool course = e.course && !accroupi; var c = S.player.carry; double neige = P.nappe.H(x, z); glace = Relief.SurGlace(x, z);
            float vm = (accroupi ? 1.3f : course ? 5.3f : 2.75f) * (c != null && c.t == "crate" ? .82f : 1) * (float)(1 - neige * .42) * (S.weather.k == "tempete" && !dedans ? .8f : 1); v += (m * vm - v) * Mathf.Min(1, dt * (glace ? 2.1f : 11)); if (m > .05f) { dir = lacet + Math.Atan2(-ix, iy); aDir = true; if (!premiere) ry += U.Wrap(dir - ry) * Math.Min(1, dt * 12); }
            if (premiere) ry = lacet; if (geste?.face != null) ry += U.Wrap(geste.face.Value - ry) * Math.Min(1, dt * 9);
            if (v > .02f && aDir) { int n = Mathf.CeilToInt(v * dt / .16f); double d = v * dt / n; for (int i = 0; i < n; i++) { x += Math.Sin(dir) * d; z += Math.Cos(dir) * d; P.grille.Pousser(ref x, ref z, Rayon, sauf); foreach (var w in S.veh) { var D = Db.Vehicles[w.k]; Boite(w.x, w.z, w.ry, D.w / 2 + .1, D.l / 2 + .1); } foreach (var g in S.guests) if (g.car != null && g.car.st == "park") Boite(g.car.x, g.car.z, g.car.ry, .98, 2.25); } x = U.Clamp(x, -Relief.Limite, Relief.Limite); z = U.Clamp(z, -Relief.Limite, Relief.Limite); }
            float sol = Sol(x, z); if (vy != 0 || y > sol + .02f) { vy -= 17 * dt; y += vy * dt; if (y <= sol) { y = sol; vy = 0; P.sons.Pas(1, Matiere); } } else y += (sol - y) * Mathf.Min(1, dt * 18);
            chalet = Plan.ChaletAt(S, x, z); bool motel = Plan.InMotel(x, z); dedans = chalet != null || motel && !Plan.InCour(x, z); pas += v * dt; if (pas > (course ? 1.55f : .82f) && vy == 0) { pas = 0; P.sons.Pas(v > 3.4f ? .9f : .5f, Matiere); if (!dedans && !motel && !glace) { P.traces.Pas2(x, z, ry); if (v > 3.4f) P.effets.Neige(x, y, z, 0, 0, 2); } }
            Pose pose = geste != null ? geste.pose : c != null && c.t != "pelle" ? Pose.Porte : accroupi ? Pose.Accroupi : emote != null && (emoteT -= dt) > 0 ? emote.Value : Pose.Debout; if (emoteT <= 0) emote = null; Tenir(geste?.objet != null ? geste.objet : Objet(c)); corps.o.transform.localPosition = Repere.P(x, y, z); corps.o.transform.localRotation = Repere.R(ry); corps.Animer(dt, pose, v, lit: .72f);
        }
        string Matiere => dedans ? "bois" : glace ? "glace" : "neige";
        public static string Objet(Carry c) => c == null ? null : c.t == "crate" ? Pantin.Caisse(c.k) : c.t == "pelle" ? "objet_pelle" : c.t == "plate" ? "objet_plat" : "objet_" + c.k;
        void Tenir(string k) { if (k == tenu) return; tenu = k; corps.Tenir(k); }
        public void Sauter() { if (vy == 0 && vehicule == null && geste == null) { vy = 5.4f; y += .03f; } }
        void Boite(double bx, double bz, double br, double w, double l)
        {
            double dx = x - bx, dz = z - bz; if (dx * dx + dz * dz > 25) return; double s = Math.Sin(br), c = Math.Cos(br), a = dx * c - dz * s, b = dx * s + dz * c, r = .25; if (Math.Abs(a) >= w + r || Math.Abs(b) >= l + r) return;
            if (w + r - Math.Abs(a) < l + r - Math.Abs(b)) a = Math.Sign(a) * (w + r); else b = Math.Sign(b) * (l + r); x = bx + a * c + b * s; z = bz - a * s + b * c;
        }

        // ---------- conduite ----------
        public void Monter(Engin e) { vehicule = e; P.G.driving = e.v.id; accroupi = false; e.vitesse = 0; e.derive = (float)e.v.ry; lacet = e.v.ry; tangage = .2f; Tenir(null); P.sons.Moteur(e.v.k); }
        public bool Descendre()
        {
            var e = vehicule; if (e == null || Mathf.Abs(e.vitesse) > 2.2f) return false; var w = e.v; double s = e.D.w / 2 + .6; x = w.x + Math.Cos(w.ry) * s; z = w.z - Math.Sin(w.ry) * s; double ax = x, az = z; if (P.grille.Pousser(ref ax, ref az, .3, sauf) && U.Hypot(ax - x, az - z) > .4) { x = w.x - Math.Cos(w.ry) * s; z = w.z + Math.Sin(w.ry) * s; }
            y = Sol(x, z); ry = w.ry; v = 0; aDir = false; vehicule = null; P.G.driving = 0; e.vitesse = 0; P.sons.Moteur(null); return true;
        }
        void Conduire(float dt, Entrees e, bool actif)
        {
            var m = vehicule; var w = m.v; var D = m.D; bool ice = Relief.SurGlace(w.x, w.z); float gaz = actif ? e.y : 0, st = actif ? e.x : 0; if (Mathf.Abs(gaz) < .12f) gaz = 0; double neige = P.nappe.H(w.x, w.z); bool hors = Math.Abs(w.z - 40) > 5 && !(Math.Abs(w.x) < 24 && w.z > 12 && w.z < 36);
            float lent = (float)((1 - (hors ? .34 : 0) * (1.35 - D.grip)) * (1 - neige * .8 * (1.25 - D.grip) * (m.lameBasse ? .2 : 1)) * (S.weather.k == "tempete" ? .8 : 1) * (.55 + .45 * Math.Min(1, w.hp / 45))), gr = ice ? .42f + .12f * (float)D.grip : 1, vm = (float)D.vmax * lent * (m.lameBasse ? .4f : 1), acc = (float)D.acc; if (w.fuel <= 0) gaz = 0;
            if (gaz > 0) m.vitesse += (m.vitesse < 0 ? acc * 2 : acc * (1 - m.vitesse / vm)) * gaz * gr * dt; else if (gaz < 0) m.vitesse += (m.vitesse > .3f ? acc * 2.4f : acc * .55f * (1 + m.vitesse / (vm * .32f))) * gaz * gr * dt; else m.vitesse -= m.vitesse * dt * .75f + Mathf.Sign(m.vitesse) * Mathf.Min(Mathf.Abs(m.vitesse), dt * .9f); if (m.vitesse > vm) m.vitesse -= (m.vitesse - vm) * Mathf.Min(1, dt * 2);
            m.braquage += (st * (.62f - .36f * Mathf.Min(1, Mathf.Abs(m.vitesse) / 20)) - m.braquage) * Mathf.Min(1, dt * 6); w.ry = U.Wrap(w.ry - m.vitesse * Math.Tan(m.braquage) / (D.l * .62) * dt); double ox = w.x, oz = w.z; var pe = Relief.Normale(w.x, w.z); m.vitesse += (float)(-pe.x * Math.Sin(w.ry) + pe.z * Math.Cos(w.ry)) * 6.5f * dt; m.derive += (float)U.Wrap(w.ry - m.derive) * Mathf.Min(1, dt * (ice ? 1.5f : 14)); w.x += Math.Sin(m.derive) * m.vitesse * dt; w.z += Math.Cos(m.derive) * m.vitesse * dt;
            bool choc = false; double L = D.l / 2 - .5, r = D.w / 2; foreach (double q in new[] { L, 0, -L })
            {
                double cx = w.x + Math.Sin(w.ry) * q, cz = w.z + Math.Cos(w.ry) * q, a = cx, b = cz; if (P.grille.Pousser(ref cx, ref cz, r, sauf)) { choc = true; w.x += cx - a; w.z += cz - b; }
                void Contre(double vx, double vz, double k) { double d = U.Hypot(cx - vx, cz - vz); if (d >= r + k) return; if (d < .01) d = 1; w.x += (cx - vx) / d * (r + k - d); w.z += (cz - vz) / d * (r + k - d); choc = true; } foreach (var g in S.guests) if (g.car != null) Contre(g.car.x, g.car.z, 1.1); foreach (var o in S.veh) if (o != w) Contre(o.x, o.z, 1.2);
            }
            if (Math.Abs(w.x) > Relief.Limite || Math.Abs(w.z) > Relief.Limite) { w.x = ox; w.z = oz; m.vitesse *= -.2f; } if (choc) { float s = Mathf.Abs(m.vitesse); if (s > 4) { w.hp = Math.Max(5, w.hp - s * .9); P.sons.Jouer("choc"); P.Vibrer(2); } m.vitesse *= Mathf.Max(0, 1 - dt * 9) * .8f; }
            float dd = Mathf.Abs(m.vitesse) * dt; S.Add("km", dd / 1000); w.fuel = Math.Max(0, w.fuel - dd * D.use * (1 + neige) - dt * .002); w.hp = Math.Max(5, w.hp - dd * .0016 * (hors ? 1.8 : 1)); if (w.k == "chasseneige" && m.lameBasse && Mathf.Abs(m.vitesse) > .4f && (lamePas += dd) > .5f) { lamePas = 0; P.G.Sweep(w.x + Math.Sin(w.ry) * 2.8, w.z + Math.Cos(w.ry) * 2.8, 2.7, 1); P.effets.Neige(w.x + Math.Sin(w.ry) * 3, 0, w.z + Math.Cos(w.ry) * 3, 0, 0, 3); }
            m.Poser(SolD, dt); if ((trace += dd) > .55f) { trace = 0; if (!ice) { double b = D.l * .3; P.traces.Roue(w.x - Math.Sin(w.ry) * b, w.z - Math.Cos(w.ry) * b, w.ry, w.k == "motoneige" ? .14 : D.w * .42, w.k == "motoneige" ? .2f : .13f, .32f); } } P.sons.Regime(Mathf.Abs(m.vitesse) / (float)D.vmax, Mathf.Abs(gaz));
            x = w.x; z = w.z; ry = w.ry; y = m.o.transform.localPosition.y; dedans = false; chalet = null; v = 0; glace = ice; var t = corps.o.transform; t.localPosition = m.o.transform.TransformPoint(m.siege + new Vector3(0, -.47f, 0)); t.localRotation = m.o.transform.localRotation; corps.Animer(dt, Pose.Conduit, 0, .5f, volant: m.braquage * 2);
        }

        // ---------- caméra ----------
        void Camera(float dt, Entrees e)
        {
            var cam = P.cam.transform; float cp = Mathf.Cos(tangage); double fx = Math.Sin(lacet) * cp, fy = -Mathf.Sin(tangage), fz = Math.Cos(lacet) * cp;
            if (vehicule != null)
            {
                var m = vehicule; if (!e.regarde) lacet += U.Wrap(m.v.ry - lacet) * Math.Min(1, dt * (Mathf.Abs(m.vitesse) > 1 ? 2.4 : .4)); corps.o.SetActive(m.ouvert && !premiere);
                if (premiere) { var s = m.siege; var q = m.o.transform.TransformPoint(new Vector3(s.x * .9f, s.y + .75f, s.z + .25f)); cam.position = q; cam.rotation = Quaternion.LookRotation(Repere.P(Math.Sin(lacet), -Math.Sin(tangage - .16f), Math.Cos(lacet))); return; }
                float R = (float)D(m) * .85f + 3.4f, cy = y + 1.9f; double cx = m.v.x - Math.Sin(lacet) * R * cp, cz = m.v.z - Math.Cos(lacet) * R * cp; var but = Repere.P(cx, Math.Max(Relief.H(cx, cz) + .8, cy + Mathf.Sin(tangage) * R), cz); if ((camPos - but).sqrMagnitude > 196) camPos = but; else camPos = Vector3.Lerp(camPos, but, Repere.Suivi(9, dt)); cam.position = camPos; cam.rotation = Quaternion.LookRotation(Repere.P(m.v.x + Math.Sin(lacet) * 2, cy, m.v.z + Math.Cos(lacet) * 2) - camPos); return;
            }
            float oeil = y + (accroupi ? 1.12f : 1.6f); if (premiere) { corps.o.SetActive(false); float b = Mathf.Sin(corps.phase * 2) * Mathf.Min(1, v / 4) * .02f; camPos = cam.position = Repere.P(x + Math.Sin(lacet) * .12, oeil + .06f + b, z + Math.Cos(lacet) * .12); cam.rotation = Quaternion.LookRotation(Repere.P(fx, fy, fz)); return; }
            bool motel = Plan.InMotel(x, z), cour = Plan.InCour(x, z); float voulu = dedans ? 2.35f : motel ? 3 : 3.7f, d = .3f; double rx = -Math.Cos(lacet), rz = Math.Sin(lacet); const double Ep = .34;
            for (; d < voulu; d += .12f) { double o = Ep * Math.Min(1, d), px = x - fx * d + rx * o, pz = z - fz * d + rz * o, py = oeil - fy * d; if (P.grille.Occupe(px, pz, py, sauf) || py < Relief.H(px, pz) + .25 || Plan.InMotel(px, pz) && !Plan.InCour(px, pz) && py > 3.05 || chalet != null && py > 2.5) break; }
            d -= .1f; distance += (d - distance) * (d < distance ? 1 : Mathf.Min(1, dt * 4)); d = distance; double k = Ep * Math.Min(1, d); camPos = cam.position = Repere.P(x - fx * d + rx * k, oeil - fy * d + .06, z - fz * d + rz * k); cam.rotation = Quaternion.LookRotation(Repere.P(x + rx * k + fx * 4, oeil + fy * 4, z + rz * k + fz * 4) - camPos); corps.o.SetActive(d > .7f);
        }
        static double D(Engin m) => m.D.l;
        /// <summary>Recolle tout de suite la caméra derrière Adam (chargement, réveil).</summary>
        public void Replacer(double nx, double nz, double nry) { x = nx; z = nz; ry = lacet = nry; y = Sol(x, z); v = 0; vy = 0; distance = 2; tangage = .16f; }
    }
}
