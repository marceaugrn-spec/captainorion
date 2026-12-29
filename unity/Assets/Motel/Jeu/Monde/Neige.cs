using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Motel.Vue
{
    /// <summary>Neige qui s'accumule sur le parking : une seule nappe déformée par la simulation, retaillée seulement quand elle change.</summary>
    public class NappeNeige
    {
        const int Div = 3; readonly Jeu G; readonly Mesh mesh; readonly Vector3[] v; float attente; static readonly int NX = Plan.SnowNx * Div, NZ = Plan.SnowNz * Div;
        public NappeNeige(Jeu g, Fabrique f, Transform parent)
        {
            G = g; int w = NX + 1, h = NZ + 1; v = new Vector3[w * h]; var uv = new Vector2[w * h]; var c = new Color32[w * h]; var t = new int[NX * NZ * 6]; int q = 0;
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { double x = Plan.SnowX0 + i * Plan.SnowS / Div, z = Plan.SnowZ0 + j * Plan.SnowS / Div; v[j * w + i] = Repere.P(x, 0, z); uv[j * w + i] = new Vector2((float)x, (float)z); c[j * w + i] = new Color32(0, 0, 0, 255); if (i > 0 && j > 0) { int b = j * w + i, a = b - w; t[q++] = a - 1; t[q++] = a; t[q++] = b; t[q++] = a - 1; t[q++] = b; t[q++] = b - 1; } }
            mesh = new Mesh { name = "neige du parking" }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.colors32 = c; mesh.triangles = t; var o = f.Vide("Neige du parking", parent); o.AddComponent<MeshFilter>().sharedMesh = mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = f.C.terrain; Fabrique.Regler(r, false); Dessiner();
        }
        /// <summary>Épaisseur de neige en un point (0 à 1), adoucie entre les cases.</summary>
        public double H(double x, double z)
        {
            const int nx = Plan.SnowNx, nz = Plan.SnowNz; const double s = Plan.SnowS, x0 = Plan.SnowX0, z0 = Plan.SnowZ0; if (x < x0 || z < z0 || x > x0 + nx * s || z > z0 + nz * s) return 0; var a = G.S.snow; double u = (x - x0) / s - .5, w = (z - z0) / s - .5; int i = (int)U.Clamp(Math.Floor(u), 0, nx - 1), j = (int)U.Clamp(Math.Floor(w), 0, nz - 1), i1 = Math.Min(nx - 1, i + 1), j1 = Math.Min(nz - 1, j + 1); double f = U.Clamp(u - i), g = U.Clamp(w - j), e = Math.Min(Math.Min(Math.Min(1, (x - x0) / 1.5), (x0 + nx * s - x) / 1.5), Math.Min((z - z0) / 1.2, (z0 + nz * s - z) / 1.5));
            return Math.Max(0, ((a[j * nx + i] * (1 - f) + a[j * nx + i1] * f) * (1 - g) + (a[j1 * nx + i] * (1 - f) + a[j1 * nx + i1] * f) * g) * e);
        }
        void Dessiner() { for (int i = 0; i < v.Length; i++) { double x = -v[i].x, z = v[i].z, d = H(x, z); v[i].y = (float)(d * .46 - .05 + (d > .15 ? .035 * Math.Sin(x * 2.1 + z * 1.3) * d + .02 * Math.Sin(x * 5.3 - z * 4.1) * d : 0)); } mesh.vertices = v; mesh.RecalculateNormals(); mesh.RecalculateBounds(); G.snowDirty = false; }
        public void Avancer(float dt) { if (attente > 0) attente -= dt; if (!G.snowDirty || attente > 0) return; attente = .12f; Dessiner(); }
    }

    /// <summary>Empreintes et traces de roues : une petite image de profondeur qui suit le joueur, lue par le matériau de la neige.</summary>
    public class Traces : IDisposable
    {
        const int Pixels = 1024; const float Taille = 36, Pas = 1; readonly Material mat; readonly RenderTexture image; readonly CommandBuffer cmd = new CommandBuffer { name = "Traces dans la neige" }; readonly Mesh mesh = new Mesh { name = "traces" }; readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>(), effacer = new List<int>(); Vector2 centre; bool pret; float usure; int cote = 1;
        public Traces(Catalogue cat)
        {
            mat = cat.trace; mesh.MarkDynamic(); image = new RenderTexture(Pixels, Pixels, 0, SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "traces", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, useMipMap = false }; image.Create(); Nettoyer(); Shader.SetGlobalTexture("_MotelTraces", image);
        }
        public void Nettoyer() { var a = RenderTexture.active; RenderTexture.active = image; GL.Clear(false, true, Color.clear); RenderTexture.active = a; pret = false; }
        /// <summary>Rectangle tourné, en mètres, replié sur l'image (l'adressage est circulaire).</summary>
        void Tampon(Vector2 p, Vector2 demi, float angle, Color couleur, List<int> liste)
        {
            Vector2 a = p / Taille; a.x -= Mathf.Floor(a.x); a.y -= Mathf.Floor(a.y); float r = demi.magnitude / Taille, s = Mathf.Sin(angle), k = Mathf.Cos(angle);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    float x = a.x + i, y = a.y + j; if (x + r < 0 || x - r > 1 || y + r < 0 || y - r > 1) continue; int n = v.Count; for (int q = 0; q < 4; q++) { float u = (q & 1) * 2 - 1, w = (q >> 1) * 2 - 1, dx = u * demi.x, dy = w * demi.y; v.Add(new Vector3(x + (dx * k + dy * s) / Taille, y + (-dx * s + dy * k) / Taille, 0)); uv.Add(new Vector2((u + 1) / 2, (w + 1) / 2)); c.Add(couleur); }
                    liste.Add(n); liste.Add(n + 2); liste.Add(n + 3); liste.Add(n); liste.Add(n + 3); liste.Add(n + 1);
                }
        }
        static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
        public void Pas2(double x, double z, double ry) { cote = -cote; var p = Repere.P(x + Math.Cos(ry) * .11 * cote, 0, z - Math.Sin(ry) * .11 * cote); Tampon(XZ(p), new Vector2(.075f, .17f), -(float)ry, new Color(1, 0, 0, 1), t); }
        public void Roue(double x, double z, double ry, double demiVoie, float largeur, float longueur) { foreach (int s in new[] { -1, 1 }) Tampon(XZ(Repere.P(x + Math.Cos(ry) * demiVoie * s, 0, z - Math.Sin(ry) * demiVoie * s)), new Vector2(largeur, longueur), -(float)ry, new Color(.85f, 1, 0, 1), t); }
        /// <summary>Déplace la fenêtre avec le joueur, dessine les nouvelles traces et comble les anciennes quand il neige.</summary>
        public void Avancer(float dt, Vector3 joueur, float chute)
        {
            var c2 = new Vector2(Mathf.Round(joueur.x / Pas) * Pas, Mathf.Round(joueur.z / Pas) * Pas); if (!pret) { centre = c2; pret = true; }
            var d = c2 - centre; if (Mathf.Abs(d.x) >= Taille || Mathf.Abs(d.y) >= Taille) Tampon(Vector2.zero, Vector2.one * Taille * .5f, 0, Color.white, effacer);
            else { float h = Taille / 2; if (d.x != 0) Tampon(new Vector2(c2.x + Mathf.Sign(d.x) * (h - Mathf.Abs(d.x) / 2), c2.y), new Vector2(Mathf.Abs(d.x) / 2 + .05f, h), 0, Color.white, effacer); if (d.y != 0) Tampon(new Vector2(c2.x, c2.y + Mathf.Sign(d.y) * (h - Mathf.Abs(d.y) / 2)), new Vector2(h, Mathf.Abs(d.y) / 2 + .05f), 0, Color.white, effacer); }
            centre = c2; usure += dt * (.0006f + chute * .012f); if (usure > 1 / 255f * 1.5f) { Tampon(Vector2.one * Taille * .5f, Vector2.one * Taille * .5f, 0, new Color(usure, 0, 0, 1), effacer); usure = 0; }
            Shader.SetGlobalVector("_MotelTracesP", new Vector4(c2.x, c2.y, 1 / Taille, 1f / Pixels)); if (v.Count == 0) return;
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.subMeshCount = 2; mesh.SetTriangles(effacer, 0, false); mesh.SetTriangles(t, 1, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
            cmd.Clear(); cmd.SetRenderTarget(image); if (effacer.Count > 0) cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 1); if (t.Count > 0) cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 1, 0); Graphics.ExecuteCommandBuffer(cmd); v.Clear(); uv.Clear(); c.Clear(); t.Clear(); effacer.Clear();
        }
        public void Dispose() { cmd.Release(); image.Release(); Repere.Detruire(image); Repere.Detruire(mesh); }
    }
}
