using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Motel.Vue
{
    /// <summary>
    /// Lumière volumétrique : rayons du soleil, halo des lampes et faisceau des phares.
    /// Trois passes au quart de la définition, ajoutées à la caméra du jeu seulement.
    /// </summary>
    public class Volumetrique : IDisposable
    {
        class Passe : ScriptableRenderPass
        {
            class Donnees { public Material m; public TextureHandle image; public Vector4 taille; public int passe; } static readonly int Image = Shader.PropertyToID("_MotelVolume"), Taille = Shader.PropertyToID("_MotelVolT"); readonly Material m; public int division = 4;
            public Passe(Material m) { this.m = m; renderPassEvent = RenderPassEvent.BeforeRenderingTransparents; ConfigureInput(ScriptableRenderPassInput.Depth); }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var r = f.Get<UniversalResourceData>(); var c = f.Get<UniversalCameraData>(); if (!r.cameraDepthTexture.IsValid() || !r.activeColorTexture.IsValid()) return; int w = Mathf.Max(8, c.cameraTargetDescriptor.width / division), h = Mathf.Max(8, c.cameraTargetDescriptor.height / division); var t = new Vector4(1f / w, 1f / h, w, h);
                var d = new TextureDesc(w, h) { colorFormat = GraphicsFormat.B10G11R11_UFloatPack32, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, clearBuffer = false, msaaSamples = MSAASamples.None, name = "Volume brut" }; var brut = g.CreateTexture(d); d.name = "Volume lissé"; var lisse = g.CreateTexture(d);
                Ajouter(g, r, "Motel volume : marche", 0, TextureHandle.nullHandle, brut, t); Ajouter(g, r, "Motel volume : lissage", 1, brut, lisse, t); Ajouter(g, r, "Motel volume : remontée", 2, lisse, r.activeColorTexture, t);
            }
            void Ajouter(RenderGraph g, UniversalResourceData r, string nom, int passe, TextureHandle entree, TextureHandle sortie, Vector4 t)
            {
                using (var b = g.AddRasterRenderPass<Donnees>(nom, out var d)) { d.m = m; d.passe = passe; d.taille = t; d.image = entree; if (entree.IsValid()) b.UseTexture(entree); b.UseTexture(r.cameraDepthTexture); b.UseAllGlobalTextures(true); b.SetRenderAttachment(sortie, 0, passe == 2 ? AccessFlags.ReadWrite : AccessFlags.WriteAll); b.AllowGlobalStateModification(true); b.SetRenderFunc(static (Donnees q, RasterGraphContext x) => { x.cmd.SetGlobalVector(Taille, q.taille); if (q.image.IsValid()) x.cmd.SetGlobalTexture(Image, q.image); x.cmd.DrawProcedural(Matrix4x4.identity, q.m, q.passe, MeshTopology.Triangles, 3, 1); }); }
            }
        }
        static readonly int Vol = Shader.PropertyToID("_MotelVol"), Q = Shader.PropertyToID("_MotelVolQ"); readonly Passe passe; readonly Camera cam; readonly UniversalAdditionalCameraData donnees; public bool actif = true; float force;
        public Volumetrique(Camera c, Material m) { cam = c; donnees = c.GetUniversalAdditionalCameraData(); passe = new Passe(m); RenderPipelineManager.beginCameraRendering += Debut; }
        void Debut(ScriptableRenderContext x, Camera c) { if (c == cam && force > .01f) donnees.scriptableRenderer.EnqueuePass(passe); }
        /// <summary>a : ambiance du moment. palier : 0 économe (éteint), 1 moyen, 2 beau.</summary>
        public void Avancer(float dt, Ambiance a, int palier)
        {
            force = Mathf.MoveTowards(force, actif && palier > 0 ? 1 : 0, dt * 2); passe.division = palier > 1 ? 4 : 6; Shader.SetGlobalVector(Vol, new Vector4(a.airSoleil, a.airLampes, .62f, a.volutes)); Shader.SetGlobalVector(Q, new Vector4(a.dedans > .5f ? 26 : 70, palier > 1 ? 14 : 9, force, 0));
        }
        public void Dispose() => RenderPipelineManager.beginCameraRendering -= Debut;
    }
}
