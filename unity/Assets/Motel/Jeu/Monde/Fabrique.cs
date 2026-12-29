using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Motel.Vue
{
    /// <summary>Transforme les modèles de l'atelier en objets affichés, avec le bon matériau pour chaque partie.</summary>
    public class Fabrique
    {
        public readonly Catalogue C; public readonly Instances instances = new Instances(); readonly Dictionary<string, Material> enseignes = new Dictionary<string, Material>(); Mesh _perle, _carre, _flamme, _panneau;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), Teinte = Shader.PropertyToID("_Teinte"), Force = Shader.PropertyToID("_Force"), Phase = Shader.PropertyToID("_Phase"), Repos = Shader.PropertyToID("_Repos"), Rond = Shader.PropertyToID("_Rond");
        public Fabrique(Catalogue c) { C = c; }

        public Material Matiere(string groupe, bool mobile)
        {
            switch (groupe)
            {
                case "neige": return mobile ? C.mobile : C.neige; case "terrain": return C.terrain; case "glace": return C.glace; case "glacier": case "glacon": return C.glacon; case "eau": return C.eau;
                case "lampe": return C.lampe; case "fenetre": return C.fenetre; case "verre": return C.verre; case "feuillage": case "sapin": return C.sapin; default: return mobile ? C.mobile : C.decor;
            }
        }
        static bool Ombre(string[] groupes) { foreach (var g in groupes) if (g != "lampe" && g != "verre" && g != "eau" && g != "fenetre") return true; return false; }

        public GameObject Vide(string nom, Transform parent) { var o = new GameObject(nom); o.transform.SetParent(parent, false); return o; }
        public MeshRenderer Objet(LotDePieces lot, string nom, Transform parent, bool mobile = false, bool ombre = true, bool recoit = true)
        {
            var m = lot ? lot[nom] : null; if (m == null || !m.mesh) { Debug.LogWarning($"MOTEL modèle absent : {nom}"); return null; }
            var o = Vide(nom, parent); o.AddComponent<MeshFilter>().sharedMesh = m.mesh; var r = o.AddComponent<MeshRenderer>(); var l = new Material[m.groupes.Length]; for (int i = 0; i < l.Length; i++) l[i] = Matiere(m.groupes[i], mobile);
            r.sharedMaterials = l; Regler(r, ombre && Ombre(m.groupes), recoit); return r;
        }
        public static void Regler(Renderer r, bool ombre, bool recoit = true) { r.shadowCastingMode = ombre ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = recoit; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; r.allowOcclusionWhenDynamic = true; }
        MeshRenderer Simple(string nom, Transform parent, Mesh m, Material mat) { var o = Vide(nom, parent); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Regler(r, false, false); return r; }

        public MeshRenderer Meuble(FurnItem f, Transform parent)
        {
            var r = Objet(C.meubles, f.k, parent, true, true); if (!r) return null; r.transform.localPosition = Repere.P(f.x, .024, f.z); r.transform.localRotation = Repere.R(f.r * Mathf.PI / 2);
            var d = Db.Furn[f.k]; if (!d.rug) { var o = OmbreDouce(r.transform, (float)d.w * 1.25f, (float)d.d * 1.25f, false); o.transform.localPosition = new Vector3(0, .012f, 0); } instances.Suivre(r); return r;
        }
        /// <summary>Ombre de contact : un carré sombre sous l'objet, bien moins cher qu'une vraie ombre.</summary>
        public MeshRenderer OmbreDouce(Transform parent, float w, float d, bool rond = true)
        {
            var r = Simple("ombre", parent, Carre, C.ombre); r.transform.localScale = new Vector3(w, 1, d); var b = new MaterialPropertyBlock(); b.SetFloat(Rond, rond ? 1 : 0); r.SetPropertyBlock(b); return r;   // valeur par exemplaire : toutes les ombres partent en un seul appel
        }
        public MeshRenderer Perle(Transform parent, Vector3 p, float r) { var m = Simple("voyant", parent, PerleMesh, C.lampe); m.transform.localPosition = p; m.transform.localScale = Vector3.one * r; return m; }
        public static void Couleur(Renderer r, Color c, MaterialPropertyBlock b) { b.Clear(); b.SetColor(Teinte, c.linear * 2.2f); b.SetFloat(Repos, 1); r.SetPropertyBlock(b); }

        public MeshRenderer Enseigne(string texte, float w, float h, Transform parent, Vector3 p, Quaternion q, float eclat)
        {
            string cle = texte + eclat; if (!enseignes.TryGetValue(cle, out var m)) { enseignes[cle] = m = new Material(C.enseigne) { name = "Enseigne " + texte }; m.SetTexture(BaseMap, C.Enseigne(texte)); m.SetColor(Teinte, Color.white); m.SetFloat(Repos, eclat * 1.6f); }
            var r = Simple("enseigne " + texte, parent, Panneau, m); r.transform.localPosition = p; r.transform.localRotation = q; r.transform.localScale = new Vector3(w, h, 1); r.receiveShadows = true; return r;
        }
        public MeshRenderer Image(Texture t, float w, float h, Transform parent) { var m = new Material(C.enseigne); m.SetTexture(BaseMap, t); m.SetFloat(Repos, 0); var r = Simple("image", parent, Panneau, m); r.transform.localScale = new Vector3(w, h, 1); return r; }
        public MeshRenderer Flamme(Transform parent, Vector3 p, float s, int i = 0) { var r = Simple("flamme", parent, FlammeMesh, C.flamme); r.transform.localPosition = p; r.transform.localScale = Vector3.one * s; var b = new MaterialPropertyBlock(); b.SetFloat(Phase, i * 1.7f); b.SetFloat(Force, 1); r.SetPropertyBlock(b); return r; }

        /// <summary>Rassemble tout ce qui accompagne une pièce : enseignes, flammes.</summary>
        public void Accessoires(InfoPiece p, Transform parent)
        {
            if (p == null) return; if (p.panneaux != null) foreach (var q in p.panneaux) Enseigne(q.panneau.txt, q.w, q.h, parent, Repere.P(q.x, q.y, q.z), Repere.R(q.ry), q.em); int i = 0; if (p.flammes != null) foreach (var f in p.flammes) Flamme(parent, Repere.P(f[0], f[1], f[2]), f[3], i++);
        }

        static void Plein(Mesh m, Color32 c, Vector4 info) { int n = m.vertexCount; var a = new Color32[n]; var u = new Vector4[n]; for (int i = 0; i < n; i++) { a[i] = c; u[i] = info; } m.colors32 = a; m.SetUVs(1, u); m.UploadMeshData(false); }
        static readonly Color32 Blanc = new Color32(128, 128, 128, 255);
        Mesh Carre { get { if (_carre) return _carre; _carre = new Mesh { name = "carré", vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; _carre.RecalculateBounds(); return _carre; } }
        /// <summary>Panneau vertical d'un mètre, lisible depuis +z.</summary>
        Mesh Panneau { get { if (_panneau) return _panneau; _panneau = new Mesh { name = "panneau", vertices = new[] { new Vector3(.5f, -.5f), new Vector3(-.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 3, 0, 3, 1 } }; Plein(_panneau, Blanc, new Vector4(0, 1, 0, .5f)); return _panneau; } }
        Mesh FlammeMesh { get { if (_flamme) return _flamme; _flamme = new Mesh { name = "flamme", vertices = new[] { new Vector3(-.5f, 0), new Vector3(.5f, 0), new Vector3(-.5f, 1.25f), new Vector3(.5f, 1.25f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 3, 0, 3, 1 }, bounds = new Bounds(new Vector3(0, .6f, 0), Vector3.one * 1.6f) }; return _flamme; } }
        Mesh PerleMesh
        {
            get
            {
                if (_perle) return _perle; var v = new List<Vector3>(); var t = new List<int>(); const int A = 10, B = 6; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float y = Mathf.PI * j / B, x = 2 * Mathf.PI * i / A; v.Add(new Vector3(Mathf.Sin(y) * Mathf.Cos(x), Mathf.Cos(y), Mathf.Sin(y) * Mathf.Sin(x))); if (i > 0 && j > 0) { int q = v.Count - 1, p = q - A - 1; t.Add(p - 1); t.Add(p); t.Add(q); t.Add(p - 1); t.Add(q); t.Add(q - 1); } }
                _perle = new Mesh { name = "perle", vertices = v.ToArray(), normals = v.ToArray(), uv = new Vector2[v.Count], triangles = t.ToArray() }; Plein(_perle, Blanc, new Vector4(0, 1, 0, .5f)); return _perle;
            }
        }
    }
}
