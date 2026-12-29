using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Motel.Vue
{
    /// <summary>Couches d'objets, pour choisir ce que chaque caméra de reflet voit.</summary>
    public static class Couches
    {
        public const int Flocons = 28, Adam = 29, Miroir = 30;
        public static void Mettre(GameObject o, int couche) { foreach (var t in o.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = couche; }
    }

    /// <summary>
    /// Reflets réels : une capture à 360° du dehors, une autre de la pièce où se trouve Adam, recalée sur ses murs.
    /// Une seule face est dessinée par image, en 128 pixels : presque rien pour l'iPhone.
    /// </summary>
    public class Reflets : IDisposable
    {
        class Sonde
        {
            public readonly ReflectionProbe p; int id = -1; public bool Occupee => id >= 0;
            public Sonde(string nom, Transform parent, float loin)
            {
                var o = new GameObject(nom); o.transform.SetParent(parent, false); p = o.AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Realtime; p.refreshMode = ReflectionProbeRefreshMode.ViaScripting; p.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; p.resolution = 128; p.hdr = true; p.shadowDistance = 0; p.nearClipPlane = .1f; p.farClipPlane = loin; p.clearFlags = ReflectionProbeClearFlags.Skybox; p.importance = 0; p.size = Vector3.one * .01f; p.cullingMask = ~(1 << Couches.Adam | 1 << Couches.Flocons);
            }
            public void Capturer(Vector3 ou) { p.transform.position = ou; id = p.RenderProbe(); }
            /// <summary>Vrai une seule fois, quand la capture vient de se terminer.</summary>
            public bool Finie() { if (id < 0 || !p.IsFinishedRendering(id)) return false; id = -1; return p.texture; }
        }
        static int Id(string n) => Shader.PropertyToID(n);
        static readonly int A = Id("_MotelRefletA"), B = Id("_MotelRefletB"), Pi = Id("_MotelRefletPiece"), E = Id("_MotelRefletE"), P = Id("_MotelRefletP"), Min = Id("_MotelRefletMin"), Max = Id("_MotelRefletMax");
        readonly Sonde[] dehors; readonly Sonde piece; readonly Cubemap vide; int montre = -1; float fondu, attente, presence, but, attentePiece; string cle, cleCapture; const float Niveaux = 6; Vector3 dernier, min, max; double heure = -1; public int Captures { get; private set; }
        readonly Texture[] posees = new Texture[3]; static readonly int[] Noms = { A, B, Pi };
        void Poser(int i, Texture t) { posees[i] = t; Shader.SetGlobalTexture(Noms[i], t); }
        // pendant une capture, rien ne doit lire les reflets en train de se faire (les navigateurs refusent alors de dessiner)
        void Debut(ScriptableRenderContext x, Camera q) { if (q.cameraType == CameraType.Reflection) foreach (var n in Noms) Shader.SetGlobalTexture(n, vide); }
        void Fin(ScriptableRenderContext x, Camera q) { if (q.cameraType == CameraType.Reflection) for (int i = 0; i < 3; i++) Shader.SetGlobalTexture(Noms[i], posees[i]); }

        public Reflets(Transform parent)
        {
            QualitySettings.realtimeReflectionProbes = true; dehors = new[] { new Sonde("reflets dehors A", parent, 340), new Sonde("reflets dehors B", parent, 340) }; piece = new Sonde("reflets pièce", parent, 60); vide = new Cubemap(1, TextureFormat.RGBA32, false) { name = "reflet vide" }; for (int f = 0; f < 6; f++) vide.SetPixel((CubemapFace)f, 0, 0, Color.black); vide.Apply(); for (int i = 0; i < 3; i++) Poser(i, vide); Shader.SetGlobalVector(E, Vector4.zero); RenderPipelineManager.beginCameraRendering += Debut; RenderPipelineManager.endCameraRendering += Fin;
        }
        /// <summary>Oublie tout : nouvelle partie, téléportation ou changement d'heure brutal.</summary>
        public void Refaire() { attente = attentePiece = 0; cle = null; heure = -1; }

        /// <summary>boite : murs de la pièce occupée (x0, z0, x1, z1 de la simulation), ou null dehors.</summary>
        public void Avancer(float dt, Vector3 joueur, (string cle, double x0, double z0, double x1, double z1)? boite, double t, float qualite, bool actif)
        {
            if (!actif) { Shader.SetGlobalVector(E, Vector4.zero); montre = -1; presence = 0; cle = null; return; }
            // dehors : nouvelle capture quand on a bougé, quand l'heure a tourné, puis de temps en temps
            int libre = montre == 0 ? 1 : 0; attente -= dt; bool enCours = dehors[0].Occupee || dehors[1].Occupee || piece.Occupee;
            for (int i = 0; i < 2; i++) if (dehors[i].Finie()) { Captures++; Poser(i, dehors[i].p.texture); if (montre < 0) { montre = i; fondu = i; } else montre = i; }
            if (montre >= 0) fondu = Mathf.MoveTowards(fondu, montre, dt * 1.4f);
            bool pose = montre < 0 || Mathf.Abs(fondu - montre) < .001f; if (!enCours && pose && attente <= 0 && (montre < 0 || boite == null && ((joueur - dernier).sqrMagnitude > 36 || Math.Abs(t - heure) > 4) || Math.Abs(t - heure) > 25)) { dernier = joueur; heure = t; attente = Mathf.Lerp(5, 1.6f, qualite); dehors[libre].Capturer(joueur + Vector3.up * 2.4f); enCours = true; }
            // pièce : dès qu'on entre, puis de temps en temps pour suivre les lampes
            attentePiece -= dt; if (boite?.cle != cle) { cle = boite?.cle; presence = but = 0; attentePiece = 0; if (boite != null) { var b = boite.Value; min = new Vector3(-(float)b.x1, 0, (float)b.z0); max = new Vector3(-(float)b.x0, 3.2f, (float)b.z1); } }
            if (piece.Finie()) { Captures++; if (cle != null && cle == cleCapture) { Poser(2, piece.p.texture); Shader.SetGlobalVector(P, piece.p.transform.position); Shader.SetGlobalVector(Min, min); Shader.SetGlobalVector(Max, max); but = 1; } }
            if (cle != null && !enCours && attentePiece <= 0) { attentePiece = Mathf.Lerp(8, 3, qualite); cleCapture = cle; var c = (min + max) / 2; c.y = 1.5f; piece.Capturer(c); }
            presence = Mathf.MoveTowards(presence, but, dt * 3); Shader.SetGlobalVector(E, new Vector4(montre < 0 ? 0 : 1, fondu, Niveaux, presence));
        }
        public void Dispose() { RenderPipelineManager.beginCameraRendering -= Debut; RenderPipelineManager.endCameraRendering -= Fin; Repere.Detruire(vide); }
    }

    /// <summary>
    /// Lac gelé : une deuxième caméra, placée sous la glace en symétrie, filme les sapins, les montagnes et l'aurore.
    /// Elle ne tourne que si le lac est visible et proche.
    /// </summary>
    public class Miroir : IDisposable
    {
        static readonly int T = Shader.PropertyToID("_MotelMiroir"), VP = Shader.PropertyToID("_MotelMiroirVP"), Pr = Shader.PropertyToID("_MotelMiroirP"); const float Y = (float)Relief.GlaceY; static readonly Bounds Lac = new Bounds(new Vector3(-78, Y, -78), new Vector3(60, 1, 60));
        readonly Camera c; RenderTexture image; readonly Plane[] cone = new Plane[6]; float force; public bool Actif => c.enabled;
        public Miroir(Transform parent)
        {
            var o = new GameObject("Miroir du lac"); o.transform.SetParent(parent, false); c = o.AddComponent<Camera>(); c.enabled = false; c.depth = -20; c.clearFlags = CameraClearFlags.Skybox; c.farClipPlane = 420; c.nearClipPlane = .2f; c.allowMSAA = false; c.allowHDR = true; c.cullingMask = ~(1 << Couches.Miroir | 1 << Couches.Flocons); var u = c.GetUniversalAdditionalCameraData(); u.renderShadows = false; u.renderPostProcessing = false; u.requiresDepthTexture = false; u.requiresColorTexture = false; u.antialiasing = AntialiasingMode.None;
            Shader.SetGlobalTexture(T, Texture2D.blackTexture); Shader.SetGlobalVector(Pr, Vector4.zero); RenderPipelineManager.beginCameraRendering += Debut; RenderPipelineManager.endCameraRendering += Fin;
        }
        // pendant la capture, aucune surface ne doit lire l'image en train de se faire (les navigateurs refusent alors de dessiner)
        void Debut(ScriptableRenderContext x, Camera q) { if (q == c) Shader.SetGlobalTexture(T, Texture2D.blackTexture); }
        void Fin(ScriptableRenderContext x, Camera q) { if (q != c || !image) return; image.GenerateMips(); Shader.SetGlobalTexture(T, image); }
        public bool Est(Camera q) => q == c;
        public void Avancer(float dt, Camera cam, float qualite)
        {
            var p = cam.transform.position; bool vu = false; float d = Mathf.Sqrt(Lac.SqrDistance(p)); if (qualite > .3f && d < 70 && p.y > Y + .2f) { GeometryUtility.CalculateFrustumPlanes(cam, cone); vu = GeometryUtility.TestPlanesAABB(cone, Lac); }
            force = vu ? Mathf.MoveTowards(force, Mathf.Clamp01((70 - d) / 20), dt * 2) : 0; c.enabled = vu; if (!vu) { Shader.SetGlobalVector(Pr, Vector4.zero); return; }
            int h = Mathf.RoundToInt(Mathf.Lerp(256, 400, qualite)), w = Mathf.RoundToInt(h * cam.aspect); if (!image || image.width != w || image.height != h) { if (image) image.Release(); image = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "miroir du lac", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; c.targetTexture = image; Shader.SetGlobalTexture(T, image); }
            var f = cam.transform.forward; f.y = -f.y; p.y = 2 * Y - p.y; c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f, Vector3.up)); c.fieldOfView = cam.fieldOfView; c.aspect = cam.aspect; Shader.SetGlobalMatrix(VP, c.projectionMatrix * c.worldToCameraMatrix); Shader.SetGlobalVector(Pr, new Vector4(Y, force, 5, 0));
        }
        public void Dispose() { RenderPipelineManager.beginCameraRendering -= Debut; RenderPipelineManager.endCameraRendering -= Fin; if (image) image.Release(); }
    }
}
