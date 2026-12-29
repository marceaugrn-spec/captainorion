using System;
using System.Collections.Generic;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Fumée des cheminées, vapeur du bain, buée, étincelles et neige soulevée. 200 bouffées recyclées, un seul appel de dessin.</summary>
    public class Effets
    {
        const int N = 200; struct Bouffee { public Vector3 p, v; public float l, L, s, g, a, w, f, graine; }
        readonly Bouffee[] b = new Bouffee[N]; readonly Vector3[] v = new Vector3[N * 4]; readonly Vector4[] uv = new Vector4[N * 4]; readonly Color[] c = new Color[N * 4]; readonly Mesh mesh; int i; readonly Dictionary<string, float> cumul = new Dictionary<string, float>(); readonly System.Random rnd = new System.Random();
        public Effets(Fabrique f, Transform parent)
        {
            var t = new int[N * 6]; for (int k = 0; k < N; k++) { int a = k * 4, q = k * 6; t[q] = a; t[q + 1] = a + 2; t[q + 2] = a + 3; t[q + 3] = a; t[q + 4] = a + 3; t[q + 5] = a + 1; } mesh = new Mesh { name = "fumée" }; mesh.MarkDynamic(); mesh.vertices = v; mesh.SetUVs(0, uv); mesh.colors = c; mesh.triangles = t; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            var o = f.Vide("Fumée et vapeur", parent); o.AddComponent<MeshFilter>().sharedMesh = mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = f.C.fumee; Fabrique.Regler(r, false, false);
        }
        float R(float a) => ((float)rnd.NextDouble() - .5f) * a; float R01 => (float)rnd.NextDouble();
        /// <summary>Position dans le repère de la simulation.</summary>
        public void Souffler(double x, double y, double z, float vy = .3f, float l = 2, float s = .2f, float g = .3f, float a = .2f, float r = .1f, float w = 1, float feu = 0, float vx = 0, float vz = 0) { i = (i + 1) % N; b[i] = new Bouffee { p = Repere.P(x, y, z), v = new Vector3(-vx + R(r), vy, vz + R(r)), l = l, L = l, s = s, g = g, a = a, w = w, f = feu, graine = R01 * 50 }; }
        void Tous(string k, float dt, float parSeconde, Action f) { cumul.TryGetValue(k, out var q); q = Mathf.Min(3, q + dt * parSeconde); while (q >= 1) { q--; f(); } cumul[k] = q; }
        public void Neige(double x, double y, double z, float vx, float vz, int n = 1) { for (int k = 0; k < n; k++) Souffler(x + R(.8f), y + .15, z + R(.8f), .8f, .8f, .35f, 1, .3f, .9f, .3f, 0, vx, vz); }

        public void Avancer(float dt, Jeu G, Adam p, Nature nature, float vent, Camera cam, bool deco)
        {
            var S = G.S; double T = Temps.OutTemp(S); bool Pres(double x, double z, double r = 70) => U.Hypot(p.x - x, p.z - z) < r; bool dehors = !p.dedans || deco;
            if (dt > 0)
            {
                if (Pres(5.4, 10.2) && S.Stock("bois") > 0) Tous("cheminee", dt, 3, () => Souffler(5.4, 8.7, 10.2, .9f, 5, .55f, .42f, .3f, .25f)); var f = Plan.Fire; if (Pres(f.x, f.z, 40)) { Tous("feu", dt, 2, () => Souffler(f.x, 1.7, f.z, .8f, 3, .35f, .4f, .12f, .25f)); Tous("etincelles", dt, 3, () => Souffler(f.x + R(.5f), .8, f.z + R(.5f), 1.5f + R01, 1.1f, .05f, -.02f, .95f, .8f, 1, 1)); }
                if (S.Built("nordique") && Pres(Plan.Pool.x, Plan.Pool.z)) Tous("bain", dt, 9, () => Souffler(26.4 + R01 * 9.2, .35, 17.4 + R01 * 4.8, .32f, 3.2f, .8f, .45f, .2f, .15f)); foreach (var id in new[] { "C1", "C2", "C3", "C4" }) if (S.Built(id) && S.rooms[id].radOk && S.rooms[id].rad) { var h = Plan.Rooms[id].heat; if (Pres(h.x, h.z)) Tous(id, dt, 1.4f, () => Souffler(h.x, 5.7, h.z, .8f, 3.5f, .34f, .34f, .26f, .2f)); }
                foreach (var k in nature.fumees) for (int q = 0; q < k.Value.Count; q++) { var m = k.Value[q]; if (Pres(m.x, m.z, 95)) Tous(k.Key + q, dt, 1.3f, () => Souffler(m.x, m.y, m.z, .8f, 4, .42f, .4f, .26f, .2f)); }
                if (dehors && p.vehicule == null && T < 3) Tous("buee", dt, .38f + Mathf.Min(.6f, p.v * .1f), () => { float sx = Mathf.Sin((float)p.ry), sz = Mathf.Cos((float)p.ry); for (int q = 0; q < 3; q++) Souffler(p.x + sx * (.2 + q * .03), p.y + 1.5, p.z + sz * (.2 + q * .03), .08f, 1.1f + q * .15f, .07f, .22f, .22f, .08f, .4f, 0, sx * .35f, sz * .35f); });
                if (T < 3) { int n = 0; foreach (var g in S.guests) if (n < 4 && g.st != "drive" && !Plan.InMotel(g.x, g.z) && Pres(g.x, g.z, 11)) { n++; Tous("g" + g.id, dt, .3f, () => Souffler(g.x, 1.48, g.z, .1f, 1.1f, .09f, .22f, .18f, .25f, .4f)); } }
                if (p.vehicule != null) { var w = p.vehicule.v; double s = Math.Sin(w.ry), k = Math.Cos(w.ry); if (w.fuel > 0) Tous("gaz", dt, 6, () => Souffler(w.x - s * 2.3 + k * .5, p.y + .35, w.z - k * 2.3 - s * .5, .2f, 1.2f, .16f, .4f, .2f, .3f)); float vm = p.vehicule.vitesse; if (Mathf.Abs(vm) > 4) Tous("poudre", dt, Mathf.Min(16, Mathf.Abs(vm)), () => Neige(w.x - s * 1.6, p.y, w.z - k * 1.6, (float)s * vm * .25f, (float)k * vm * .25f)); }
            }
            Vector3 dr = cam.transform.right, ha = cam.transform.up; for (int k = 0; k < N; k++)
            {
                ref var q = ref b[k]; int j = k * 4; if (q.l <= 0) { if (c[j].a != 0 || v[j] != v[j + 3]) for (int e = 0; e < 4; e++) { v[j + e] = Vector3.zero; c[j + e] = Color.clear; } continue; }
                q.l -= dt; q.p += new Vector3(q.v.x - vent * 2.4f * q.w, q.v.y, q.v.z + vent * .7f * q.w) * dt; q.v.y *= 1 - dt * .25f; q.s += q.g * dt; float f = Mathf.Max(0, q.l / q.L), t = Mathf.Max(.02f, q.s) * .6f, al = q.a * Mathf.Min(1, (1 - f) * 6) * f; for (int e = 0; e < 4; e++) { float x = (e & 1) * 2 - 1, y = (e >> 1) * 2 - 1; v[j + e] = q.p + (dr * x + ha * y) * t; uv[j + e] = new Vector4((x + 1) / 2, (y + 1) / 2, q.f, q.graine); c[j + e] = new Color(1, 1, 1, al); }
            }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c);
        }
    }
}
