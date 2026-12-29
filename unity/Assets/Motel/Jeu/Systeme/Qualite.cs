using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Motel.Vue
{
    /// <summary>Fonctions de l'iPhone et de la page web. Sans effet ailleurs.</summary>
    public static class Natif
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void MotelVibrer(int force); [DllImport("__Internal")] static extern int MotelChauffe();
        public static void Vibrer(int f) => MotelVibrer(f); public static int Chauffe => MotelChauffe(); public static bool Econome => UnityEngine.iOS.Device.lowPowerModeEnabled; public const bool PeutVibrer = true;
#else
        public static void Vibrer(int f) { } public static int Chauffe => 0; public static bool Econome => false; public const bool PeutVibrer = false;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern float MotelMarge(int i); [DllImport("__Internal")] static extern void MotelGarder(); [DllImport("__Internal")] static extern void MotelPret(); [DllImport("__Internal")] static extern void MotelAvance(float a); [DllImport("__Internal")] static extern void MotelEchec(string t); [DllImport("__Internal")] static extern int MotelLeger(); [DllImport("__Internal")] static extern string MotelAncienne(int i); [DllImport("__Internal")] static extern void MotelTransfert(string t); [DllImport("__Internal")] static extern int MotelTransfertEtat(); [DllImport("__Internal")] static extern string MotelColle();
        public const bool Web = true; public static float Marge(int i) => MotelMarge(i); public static void Garder() => MotelGarder(); public static void Pret() => MotelPret(); public static void Avance(float a) => MotelAvance(a); public static void Echec(string t) => MotelEchec(t); /// <summary>Le navigateur a déjà fermé le jeu faute de mémoire : on dessine moins.</summary>
        public static bool Leger => MotelLeger() != 0;
        /// <summary>Partie de la première version du jeu, si ce navigateur la garde (sinon texte vide).</summary>
        public static string Ancienne(int i) => MotelAncienne(i); /// <summary>Ouvre le panneau copier-coller de la page : un navigateur ne donne le presse-papiers qu'à un vrai bouton de page.</summary>
        public static void Transfert(string t) { WebGLInput.captureAllKeyboardInput = false; MotelTransfert(t); } /// <summary>0 fermé, 1 ouvert, 2 une partie est collée.</summary>
        public static int TransfertEtat { get { int e = MotelTransfertEtat(); if (e != 1) WebGLInput.captureAllKeyboardInput = true; return e; } } public static string Colle() => MotelColle();
#else
        public const bool Web = false; public static float Marge(int i) => 0; public static void Garder() { } public static void Pret() { } public static void Avance(float a) { } public static void Echec(string t) => Debug.LogError("MOTEL " + t); public static bool Leger => false; public static string Ancienne(int i) => ""; public static void Transfert(string t) { } public static int TransfertEtat => 0; public static string Colle() => "";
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
        readonly Reglages R; readonly UniversalAdditionalCameraData cam; UniversalRenderPipelineAsset urp; readonly bool leger = Natif.Leger; int niveau = Natif.Leger ? 0 : Natif.Web ? 1 : 2, mesure, chauffe, cible = 60; float echelle = 1, moyenne = 16, attente, eco; public bool menu; public float Detail => P.detail; public float Neige => P.neige; public int Monde => P.monde; Palier P => Paliers[niveau]; public float Moyenne => moyenne; public int Niveau => niveau; public float Rendu => urp ? urp.renderScale : 1;
        public Qualite(Reglages r, Camera c)
        {
            R = r; cam = c.GetUniversalAdditionalCameraData(); if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { urp = a;
#if UNITY_EDITOR
                urp = Object.Instantiate(a); QualitySettings.renderPipeline = urp;   // ne pas modifier le fichier du projet
#endif
            }
            QualitySettings.realtimeReflectionProbes = true; Appliquer();
        }
        public void Appliquer()
        {
            niveau = R.qualite >= 0 ? R.qualite : niveau; if (R.eco || Natif.Econome || chauffe > 1) niveau = Mathf.Min(niveau, 1); if (chauffe > 2 || leger && R.qualite < 0) niveau = 0; if (urp) { urp.shadowDistance = P.ombres; urp.shadowCascadeCount = P.cascades; urp.mainLightShadowmapResolution = Natif.Web ? 1024 : P.carte; urp.msaaSampleCount = Natif.Web ? Mathf.Min(P.msaa, 2) : P.msaa;   // sur le web, ces images prennent la mémoire du jeu
                } Halo = P.halo; Resolution(); Cadence();
        }
        public bool Halo { get; private set; }
        void Resolution() { if (urp) urp.renderScale = Mathf.Clamp(P.rendu * echelle * (R.eco ? .85f : 1) * (Natif.Web ? 1.2f : 1), .45f, 1);   // la page web dessine déjà moins de pixels que l'écran n'en a
        }
        void Cadence() { bool lent = R.ips == 30 || R.eco || Natif.Econome || chauffe > 1; cible = menu || lent ? 30 : 60; Rythme(cible); }
        /// <summary>Images par seconde. Un navigateur ne sait suivre que le rythme de l'écran : toutes les images, ou une sur deux.</summary>
        public static void Rythme(int n) { QualitySettings.vSyncCount = !Natif.Web ? 0 : n == 30 ? 2 : 1; Application.targetFrameRate = Natif.Web ? -1 : n; }
        public void Menu(bool b) { if (menu == b) return; menu = b; mesure = 0; Cadence(); }
        public void Mesurer(float dt)
        {
            if ((eco -= dt) < 0) { eco = 5; int c = Natif.Chauffe; if (c != chauffe) { chauffe = c; Appliquer(); } } if (menu || dt > .2f) return; float ms = dt * 1000; moyenne += (ms - moyenne) * .04f; if (R.qualite >= 0 || ++mesure < 90) return; mesure = 0; float but = cible == 30 ? 33.3f : 16.7f;
            if (moyenne > but * 1.18f) { if (echelle > .74f) { echelle -= .08f; Resolution(); } else if (niveau > 0) { niveau--; echelle = 1; Appliquer(); } } else if (moyenne < but * 1.05f && echelle < 1) { echelle = Mathf.Min(1, echelle + .03f); Resolution(); }
        }
    }
}
