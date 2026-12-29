using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Motel.Vue
{
    /// <summary>
    /// Instances : tout ce qui existe en plusieurs exemplaires (lits, chaises, portes, rochers, caisses…) est dessiné d'un seul coup par modèle.
    /// Les objets restent de vrais objets du jeu ; seul leur dessin est regroupé.
    /// </summary>
    public class Instances
    {
        class Suivi { public MeshRenderer r; public Transform t; public Matrix4x4 m; public Vector3 c; public float ray; }
        class Groupe { public Mesh mesh; public Material[] mats; public bool ombre; public readonly List<Suivi> tous = new List<Suivi>(); public readonly List<Matrix4x4> pres = new List<Matrix4x4>(), loin = new List<Matrix4x4>(); }
        readonly Dictionary<(Mesh, Material), Groupe> groupes = new Dictionary<(Mesh, Material), Groupe>(); readonly Plane[] cone = new Plane[6]; static readonly Bounds Monde = new Bounds(Vector3.zero, Vector3.one * 1400); public int Objets { get; private set; } public int Appels { get; private set; }

        public void Suivre(MeshRenderer r)
        {
            if (!r || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) return; var l = r.sharedMaterials; foreach (var m in l) if (!m || !m.enableInstancing) return; var cle = (f.sharedMesh, l[0]); if (!groupes.TryGetValue(cle, out var g)) groupes[cle] = g = new Groupe { mesh = f.sharedMesh, mats = l, ombre = r.shadowCastingMode != ShadowCastingMode.Off };
            var s = new Suivi { r = r, t = r.transform }; Placer(g, s); g.tous.Add(s);
        }
        static void Placer(Groupe g, Suivi s) { s.m = s.t.localToWorldMatrix; var b = g.mesh.bounds; s.c = s.m.MultiplyPoint3x4(b.center); s.ray = b.extents.magnitude * Mathf.Max(.01f, s.m.lossyScale.x); s.t.hasChanged = false; }

        /// <summary>portee : distance maximale, en mètres. Ce qui est tout près est toujours dessiné, pour les ombres et les reflets.</summary>
        public void Dessiner(Camera cam, float portee)
        {
            GeometryUtility.CalculateFrustumPlanes(cam, cone); var o = cam.transform.position; Objets = Appels = 0;
            foreach (var g in groupes.Values)
            {
                g.pres.Clear(); g.loin.Clear(); for (int i = g.tous.Count - 1; i >= 0; i--) if (!g.tous[i].r) { g.tous[i] = g.tous[g.tous.Count - 1]; g.tous.RemoveAt(g.tous.Count - 1); }
                bool ensemble = g.tous.Count > 1; foreach (var s in g.tous)
                {
                    if (s.r.forceRenderingOff != ensemble) s.r.forceRenderingOff = ensemble; if (!ensemble || !s.r.enabled || !s.r.gameObject.activeInHierarchy) continue; if (s.t.hasChanged) Placer(g, s);
                    float d = (s.c - o).magnitude - s.ray; if (d > portee) continue; if (d > 9) { bool vu = true; for (int i = 0; i < 6; i++) if (cone[i].GetDistanceToPoint(s.c) < -s.ray) { vu = false; break; } if (!vu) continue; }
                    (d < 45 ? g.pres : g.loin).Add(s.m);
                }
                Appels += Tracer(g.mesh, g.mats, g.pres, g.ombre) + Tracer(g.mesh, g.mats, g.loin, false); Objets += g.pres.Count + g.loin.Count;
            }
        }
        /// <summary>Dessine une liste d'exemplaires par paquets de 500. Rend le nombre d'appels.</summary>
        public static int Tracer(Mesh mesh, Material[] mats, List<Matrix4x4> l, bool ombre, Camera cam = null)
        {
            int n = 0; if (l.Count == 0) return 0; for (int i = 0; i < mats.Length; i++) { var rp = new RenderParams(mats[i]) { worldBounds = Monde, shadowCastingMode = ombre ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, camera = cam }; for (int k = 0; k < l.Count; k += 500, n++) Graphics.RenderMeshInstanced(rp, mesh, i, l, Mathf.Min(500, l.Count - k), k); } return n;
        }
    }

    /// <summary>
    /// Végétation basse prise dans la neige : herbes givrées, arbustes nus, jeunes sapins, cailloux et roseaux au bord du lac.
    /// Des centaines de touffes autour d'Adam, semées toujours au même endroit, dessinées en quelques appels.
    /// </summary>
    public class Sousbois
    {
        const float Case = 9; const int Rayon = 5; class Lopin { public readonly List<(int e, Matrix4x4 m, Vector3 p)> l = new List<(int, Matrix4x4, Vector3)>(); }
        static readonly string[] Noms = { "herbe_0", "herbe_1", "arbuste_0", "arbuste_1", "caillou_0", "caillou_1", "roseau", "pousse" };
        readonly Mesh[] mesh = new Mesh[Noms.Length]; readonly Material[][] mats = new Material[Noms.Length][]; readonly List<Matrix4x4>[] listes = new List<Matrix4x4>[Noms.Length]; readonly Dictionary<(int, int), Lopin> lopins = new Dictionary<(int, int), Lopin>(); readonly Plane[] cone = new Plane[6]; readonly List<(int, int)> vieux = new List<(int, int)>(); public int Nombre { get; private set; } public static bool Est(string nom) => System.Array.IndexOf(Noms, nom) >= 0;
        public Sousbois(Catalogue c) { for (int i = 0; i < Noms.Length; i++) { listes[i] = new List<Matrix4x4>(); var m = c.nature[Noms[i]]; if (m == null) { Debug.LogWarning("MOTEL modèle absent : " + Noms[i]); continue; } mesh[i] = m.mesh; mats[i] = new Material[m.groupes.Length]; for (int k = 0; k < mats[i].Length; k++) mats[i][k] = m.groupes[k] == "feuillage" ? c.sapin : i < 4 || i == 6 ? c.herbe : c.tronc; } }

        static uint Melange(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177); h = (h ^ h >> 13) * 1274126177; return h ^ h >> 16; }
        /// <summary>Endroits où rien ne pousse : bâtiments, route, pistes, glace.</summary>
        public static bool Libre(double x, double z) { if (x > -52 && x < 56 && z > -36 && z < 33 || System.Math.Abs(z - 40) < 8.5 || Relief.DistPiste(x, z) < 2.4 || U.Hypot(x, z) > Relief.Limite - 6) return false; foreach (var L in Db.Places.Values) if (L.k != "lac" && U.Hypot(x - L.x, z - L.z) < L.r * .8) return false; return true; }
        Lopin Semer(int i, int j)
        {
            var o = new Lopin(); float x0 = i * Case, z0 = j * Case; double lac = Relief.Lac(x0 + Case / 2, z0 + Case / 2); if (lac < Relief.RayonLac - 8) return o; double foret = 1e9; foreach (var f in Relief.Forets) foret = System.Math.Min(foret, U.Hypot(x0 - f[0], z0 - f[1]) - f[2]); float dens = Mathf.Lerp(.95f, .35f, Mathf.Clamp01((float)foret / 40)); bool rive = lac < Relief.RayonLac + 9;
            for (int k = 0; k < 22; k++)
            {
                uint h = Melange(i, j, k); float a = (h & 1023) / 1023f, b = (h >> 10 & 1023) / 1023f, c = (h >> 20 & 1023) / 1023f; if (c > dens) continue; double x = x0 + a * Case, z = z0 + b * Case, r = Relief.Lac(x, z); if (r < Relief.RayonLac - .3 || !Libre(x, z)) continue; var (dx, dz) = Relief.Pente(x, z); if (dx * dx + dz * dz > .5) continue; uint g = Melange(k, i, j); float q = (g & 1023) / 1023f, s = Mathf.Lerp(.7f, 1.35f, (g >> 10 & 1023) / 1023f);
                int e = rive && r < Relief.RayonLac + 3.5 ? 6 : q < .3f ? 0 : q < .56f ? 1 : q < .7f ? 2 : q < .8f ? 3 : q < .88f ? 4 : q < .95f ? 5 : 7; if (!mesh[e]) continue; var p = Repere.P(x, Relief.H(x, z) - .03, z); var n = Relief.Normale(x, z); o.l.Add((e, Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, e == 6 || e == 7 ? Vector3.up : n) * Quaternion.Euler(0, g % 360, 0), Vector3.one * s), p));
            }
            return o;
        }
        public void Dessiner(Camera cam, float qualite)
        {
            foreach (var l in listes) l.Clear(); Nombre = 0; if (qualite <= .1f) return; var o = cam.transform.position; int ci = Mathf.FloorToInt(-o.x / Case), cj = Mathf.FloorToInt(o.z / Case), semis = 0; GeometryUtility.CalculateFrustumPlanes(cam, cone); float portee = Mathf.Lerp(26, 46, qualite);
            for (int j = -Rayon; j <= Rayon; j++) for (int i = -Rayon; i <= Rayon; i++)
                {
                    var cle = (ci + i, cj + j); if (!lopins.TryGetValue(cle, out var L)) { if (++semis > 3 && lopins.Count > 40) continue; lopins[cle] = L = Semer(ci + i, cj + j); } if (L.l.Count == 0) continue; var m = new Vector3(-(ci + i + .5f) * Case, L.l[0].p.y, (cj + j + .5f) * Case); bool vu = true; for (int k = 0; k < 6; k++) if (cone[k].GetDistanceToPoint(m) < -9) { vu = false; break; } if (!vu) continue;
                    foreach (var (e, t, p) in L.l) { float d = (p - o).magnitude; if (d > portee) continue; float s = Mathf.Clamp01((portee - d) / 7); if (s >= 1) listes[e].Add(t); else listes[e].Add(t * Matrix4x4.Scale(new Vector3(s, s, s))); Nombre++; }
                }
            for (int e = 0; e < Noms.Length; e++) if (mesh[e]) Instances.Tracer(mesh[e], mats[e], listes[e], false);
            if (lopins.Count > 420) { vieux.Clear(); foreach (var k in lopins.Keys) if (Mathf.Abs(k.Item1 - ci) > Rayon + 3 || Mathf.Abs(k.Item2 - cj) > Rayon + 3) vieux.Add(k); foreach (var k in vieux) lopins.Remove(k); }
        }
    }
}
