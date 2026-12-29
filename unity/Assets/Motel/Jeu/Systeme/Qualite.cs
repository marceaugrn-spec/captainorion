using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Motel.Vue
{
    /// <summary>Fonctions de l'iPhone. Sans effet ailleurs.</summary>
    public static class Natif
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void MotelVibrer(int force); [DllImport("__Internal")] static extern int MotelChauffe();
        public static void Vibrer(int f) => MotelVibrer(f); public static int Chauffe => MotelChauffe(); public static bool Econome => UnityEngine.iOS.Device.lowPowerModeEnabled;
#else
        public static void Vibrer(int f) { } public static int Chauffe => 0; public static bool Econome => false;
#endif
    }

    /// <summary>
    /// Vise 60 images par seconde : baisse d'abord la résolution, puis le palier de qualité.
    /// Ralentit aussi dans les menus, en mode économie et quand le téléphone chauffe.
    /// </summary>
    public class Qualite
    {
        class Palier { public float rendu, ombres, detail, neige; public int cascades, carte, monde, msaa; public bool halo; }
        static readonly Palier[] Paliers = { new Palier { rendu = .6f, ombres = 28, cascades = 1, carte = 1024, detail = 0, neige = .4f, monde = 9, msaa = 1 }, new Palier { rendu = .78f, ombres = 45, cascades = 2, carte = 2048, detail = .5f, neige = .7f, monde = 12, msaa = 2, halo = true }, new Palier { rendu = .92f, ombres = 70, cascades = 2, carte = 2048, detail = 1, neige = 1, monde = 16, msaa = 4, halo = true } };
        readonly Reglages R; readonly UniversalAdditionalCameraData cam; UniversalRenderPipelineAsset urp; int niveau = 2, mesure, chauffe; float echelle = 1, moyenne = 16, attente, eco; public bool menu; public float Detail => P.detail; public float Neige => P.neige; public int Monde => P.monde; Palier P => Paliers[niveau]; public float Moyenne => moyenne; public int Niveau => niveau; public float Rendu => urp ? urp.renderScale : 1;
        public Qualite(Reglages r, Camera c)
        {
            R = r; cam = c.GetUniversalAdditionalCameraData(); if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { urp = a;
#if UNITY_EDITOR
                urp = Object.Instantiate(a); QualitySettings.renderPipeline = urp;   // ne pas modifier le fichier du projet
#endif
            }
            QualitySettings.vSyncCount = 0; QualitySettings.realtimeReflectionProbes = true; Appliquer();
        }
        public void Appliquer()
        {
            niveau = R.qualite >= 0 ? R.qualite : niveau; if (R.eco || Natif.Econome || chauffe > 1) niveau = Mathf.Min(niveau, 1); if (chauffe > 2) niveau = 0; if (urp) { urp.shadowDistance = P.ombres; urp.shadowCascadeCount = P.cascades; urp.mainLightShadowmapResolution = P.carte; urp.msaaSampleCount = P.msaa; } Halo = P.halo; Resolution(); Cadence();
        }
        public bool Halo { get; private set; }
        void Resolution() { if (urp) urp.renderScale = Mathf.Clamp(P.rendu * echelle * (R.eco ? .85f : 1), .45f, 1); }
        void Cadence() { bool lent = R.ips == 30 || R.eco || Natif.Econome || chauffe > 1; Application.targetFrameRate = menu ? 30 : lent ? 30 : 60; }
        public void Menu(bool b) { if (menu == b) return; menu = b; mesure = 0; Cadence(); }
        public void Mesurer(float dt)
        {
            if ((eco -= dt) < 0) { eco = 5; int c = Natif.Chauffe; if (c != chauffe) { chauffe = c; Appliquer(); } } if (menu || dt > .2f) return; float ms = dt * 1000; moyenne += (ms - moyenne) * .04f; if (R.qualite >= 0 || ++mesure < 90) return; mesure = 0; float but = Application.targetFrameRate == 30 ? 33.3f : 16.7f;
            if (moyenne > but * 1.18f) { if (echelle > .74f) { echelle -= .08f; Resolution(); } else if (niveau > 0) { niveau--; echelle = 1; Appliquer(); } } else if (moyenne < but * 1.05f && echelle < 1) { echelle = Mathf.Min(1, echelle + .03f); Resolution(); }
        }
    }
}
