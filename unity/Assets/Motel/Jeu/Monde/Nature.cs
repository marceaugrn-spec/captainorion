using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Motel.Vue
{
    /// <summary>Terrain, route, lac, montagnes et lieux à explorer. Chaque secteur ne s'affiche que lorsqu'on s'en approche.</summary>
    public class Nature
    {
        class Secteur { public GameObject o; public double x, z, r; public bool vu = true; }
        readonly List<Secteur> secteurs = new List<Secteur>(); readonly Fabrique F; readonly Transform racine; readonly MeshRenderer[] bois; public readonly List<Box> obstacles = new List<Box>(); public readonly List<Lampes.Lampe> lampes = new List<Lampes.Lampe>(); public readonly Dictionary<string, List<Vector3>> fumees = new Dictionary<string, List<Vector3>>();
        public readonly List<InfoPassant> passants = new List<InfoPassant>(); public readonly InfoBois[] coupes; public InfoPeche peche; public readonly Foret foret; public readonly Sousbois sousbois; public readonly Miroir miroir; float attente;

        public Nature(Fabrique f, Transform parent)
        {
            F = f; racine = f.Vide("Nature", parent).transform; var n = f.C.nature; var inf = n.Infos;
            foreach (var m in n.maillages)
            {
                if (m.nom.StartsWith("sapin") || m.nom.StartsWith("tronc") || m.nom.StartsWith("rocher") || m.nom == "bois_mort" || Sousbois.Est(m.nom)) continue; bool sol = m.nom.StartsWith("sol_"); var r = f.Objet(n, m.nom, racine, false, !sol && m.nom != "montagnes" && m.nom != "lac"); if (m.nom == "lac") r.gameObject.layer = Couches.Miroir; var b = m.mesh.bounds; if (sol) secteurs.Add(new Secteur { o = r.gameObject, x = -b.center.x, z = b.center.z, r = 60 });
            }
            var ro = f.Vide("Rochers", racine).transform; int k = 0; if (inf.rochers != null) foreach (var p in inf.rochers) { var r = f.Objet(n, "rocher_" + k++ % 3, ro, true); r.transform.localPosition = Repere.P(p[0], p[1], p[2]); r.transform.localRotation = Repere.R(p[3]); r.transform.localScale = Vector3.one * p[4]; f.instances.Suivre(r); secteurs.Add(new Secteur { o = r.gameObject, x = p[0], z = p[2], r = -90 }); if (p[4] > .8f) obstacles.Add(Carre(p[0], p[2], p[4] * 1.1, 1.2)); }
            coupes = inf.bois ?? new InfoBois[0]; bois = new MeshRenderer[coupes.Length]; for (int i = 0; i < coupes.Length; i++) { var r = bois[i] = f.Objet(n, "bois_mort", racine, true); r.transform.localPosition = Repere.P(coupes[i].x, Relief.H(coupes[i].x, coupes[i].z), coupes[i].z); r.transform.localRotation = Repere.R(i * 1.3); f.instances.Suivre(r); }
            foret = new Foret(f.C); sousbois = new Sousbois(f.C); miroir = new Miroir(racine); RenderPipelineManager.beginCameraRendering += Reflechir; if (inf.arbres != null) foreach (var a in inf.arbres) { foret.Ajouter(a[0], a[1], a[2], a[3], a[4]); double c = .55 * a[4]; obstacles.Add(Carre(a[0], a[2], c, 9)); }
            foreach (var L in Db.Places.Values)
            {
                var p = f.C.lieux.Info(L.k); var o = f.Vide(L.name, racine); var r = f.Objet(f.C.lieux, L.k, o.transform); f.Accessoires(p, o.transform); secteurs.Add(new Secteur { o = o, x = L.x, z = L.z, r = L.r }); if (p == null) continue;
                if (p.collisions != null) foreach (var c in p.collisions) obstacles.Add(new Box { x0 = c.x0, x1 = c.x1, z0 = c.z0, z1 = c.z1, h = c.h > 0 ? c.h : 3.4 }); if (p.lampes != null) foreach (var l in p.lampes) lampes.Add(Lampes.Creer(l, L.k)); if (p.sapins != null) foreach (var s in p.sapins) foret.Ajouter(s);
                if (p.fumees != null) { var l = fumees[L.k] = new List<Vector3>(); foreach (var q in p.fumees) l.Add(new Vector3(q[0], q[1], q[2])); } if (p.passants != null) passants.AddRange(p.passants); if (p.peche != null) peche = p.peche;
            }
        }
        /// <summary>Les sapins sont dessinés caméra par caméra : il faut aussi les montrer aux caméras de reflet.</summary>
        void Reflechir(ScriptableRenderContext x, Camera c) { if (c.cameraType == CameraType.Reflection) foret.Refleter(c, 90); else if (miroir.Est(c)) foret.Refleter(c, 170); }
        public void Dispose() { RenderPipelineManager.beginCameraRendering -= Reflechir; miroir.Dispose(); }
        static Box Carre(double x, double z, double c, double h) => new Box { x0 = x - c / 2, x1 = x + c / 2, z0 = z - c / 2, z1 = z + c / 2, h = h };
        public void Avancer(float dt, double x, double z, Etat S, Camera cam, float qualite)
        {
            foret.Dessiner(cam, qualite); sousbois.Dessiner(cam, qualite); miroir.Avancer(dt, cam, qualite); if ((attente -= dt) > 0) return; attente = .3f; double loin = Mathf.Lerp(190, 330, qualite); foreach (var s in secteurs) { bool v = U.Hypot(x - s.x, z - s.z) - s.r < loin; if (v != s.vu) s.o.SetActive(s.vu = v); }
            for (int i = 0; i < bois.Length; i++) { bool v = S.Flag("b" + coupes[i].i) < S.t; if (bois[i].enabled != v) bois[i].enabled = v; }
        }
        public void Rafraichir() => attente = 0;
    }

    /// <summary>
    /// Sapins enneigés : trois espèces et trois niveaux de détail, dessinés par paquets (instances).
    /// 400 arbres ne coûtent ainsi que quelques appels de dessin.
    /// </summary>
    public class Foret
    {
        class Arbre { public Matrix4x4 m; public Vector3 p; public float r, h; public int e; }
        class Paquet { public Mesh mesh; public Material[] mats; public readonly List<Matrix4x4> pres = new List<Matrix4x4>(), loin = new List<Matrix4x4>(); }
        readonly List<Arbre> arbres = new List<Arbre>(); readonly Paquet[,] paquets = new Paquet[3, 3], troncs = new Paquet[3, 3]; readonly Plane[] cone = new Plane[6]; static readonly Bounds Monde = new Bounds(Vector3.zero, Vector3.one * 1400);
        public Foret(Catalogue c)
        {
            Paquet P(string nom) { var m = c.nature[nom]; if (m == null) return null; var l = new Material[m.groupes.Length]; for (int i = 0; i < l.Length; i++) l[i] = m.groupes[i] == "feuillage" ? c.sapin : c.tronc; return new Paquet { mesh = m.mesh, mats = l }; }
            for (int e = 0; e < 3; e++) for (int l = 0; l < 3; l++) { paquets[e, l] = P($"sapin_{e}_{l}"); troncs[e, l] = P($"tronc_{e}_{l}"); }
        }
        public void Ajouter(float[] s) => Ajouter(s[0], s[1], s[2], s.Length > 3 ? s[3] : 0, s.Length > 4 ? s[4] : 1);
        public void Ajouter(float x, float y, float z, float ry, float s) => arbres.Add(new Arbre { p = Repere.P(x, y, z), m = Matrix4x4.TRS(Repere.P(x, y, z), Repere.R(ry), Vector3.one * s), r = 5.2f * s, h = 4.2f * s, e = (int)(Mathf.Abs(x * 7 + z * 3)) % 3 });
        /// <summary>Retire les sapins ajoutés après les n premiers (décor refait).</summary>
        public int Nombre => arbres.Count; public void Garder(int n) { if (n < arbres.Count) arbres.RemoveRange(n, arbres.Count - n); }

        public void Dessiner(Camera cam, float qualite)
        {
            GeometryUtility.CalculateFrustumPlanes(cam, cone); var c = cam.transform.position; float a = Mathf.Lerp(18, 36, qualite), b = Mathf.Lerp(48, 95, qualite), ombre = 42; a *= a; b *= b; ombre *= ombre; for (int e = 0; e < 3; e++) for (int l = 0; l < 3; l++) { Vider(paquets[e, l]); Vider(troncs[e, l]); }
            foreach (var t in arbres)
            {
                float d = (t.p - c).sqrMagnitude; var q = t.p; q.y += t.h; bool vu = true; for (int i = 0; i < 6; i++) if (cone[i].GetDistanceToPoint(q) < -t.r) { vu = false; break; }
                if (!vu && d > ombre) continue; int l = d < a ? 0 : d < b ? 1 : 2; Mettre(paquets[t.e, l], t.m, d < ombre); Mettre(troncs[t.e, l], t.m, d < ombre);
            }
            for (int e = 0; e < 3; e++) for (int l = 0; l < 3; l++) { Tracer(paquets[e, l], cam); Tracer(troncs[e, l], cam); }
        }
        static void Vider(Paquet p) { if (p != null) { p.pres.Clear(); p.loin.Clear(); } }
        static void Mettre(Paquet p, Matrix4x4 m, bool pres) { if (p != null) (pres ? p.pres : p.loin).Add(m); }
        static void Tracer(Paquet p, Camera cam) { if (p == null) return; Instances.Tracer(p.mesh, p.mats, p.pres, true, cam); Instances.Tracer(p.mesh, p.mats, p.loin, false, cam); }
        /// <summary>Silhouettes simples pour les reflets.</summary>
        public void Refleter(Camera cam, float portee)
        {
            var c = cam.transform.position; portee *= portee; for (int e = 0; e < 3; e++) Vider(paquets[e, 2]); foreach (var t in arbres) if ((t.p - c).sqrMagnitude < portee) Mettre(paquets[t.e, 2], t.m, false); for (int e = 0; e < 3; e++) if (paquets[e, 2] != null) Instances.Tracer(paquets[e, 2].mesh, paquets[e, 2].mats, paquets[e, 2].loin, false, cam);
        }
    }
}
