using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Motel.Vue
{
    /// <summary>Seul composant posé dans la scène : charge le jeu par étapes, puis fait tourner la partie.</summary>
    [DefaultExecutionOrder(-50)]
    public class Demarrage : MonoBehaviour
    {
        public Catalogue catalogue; public Camera cam; public Light soleil; public UIDocument document; public Volume volume; public static bool Pret; /// <summary>Durée d'image imposée par les essais automatiques.</summary>
        public static float? Pas; public Partie P { get; private set; }
        IEnumerator Start()
        {
            void Dit(string e) => Debug.Log($"MOTEL démarrage {Time.realtimeSinceStartup:0.0} s : {e}"); Dit("interface"); Pret = false; Screen.sleepTimeout = SleepTimeout.NeverSleep; Qualite.Rythme(60); var ui = new Interface(document, catalogue); ui.Chargement(.08f, "Ouverture du motel"); yield return null; yield return null;
            yield return Paquets.Charger(catalogue, a => { Natif.Avance(a); ui.Chargement(.08f + a * .2f, "Ouverture du motel"); }); if (Paquets.Echec != null) { Natif.Echec(Paquets.Echec); yield break; }
            Dit("moteur"); Shader.SetGlobalTexture("_MotelCouleurs", catalogue.couleurs); Shader.SetGlobalTexture("_MotelReliefs", catalogue.reliefs); P = new Partie(catalogue, cam, soleil, transform, volume); ui.Chargement(.35f, "La neige recouvre la vallée"); yield return null;
            Dit("nature"); P.ConstruireNature(); ui.Chargement(.6f, "Adam enfile sa parka"); yield return null; Dit("partie"); P.ui = ui; ui.Relier(P); P.Charger(Partie.Vitrine()); ui.Chargement(.85f, "Les lanternes s’allument"); yield return null; Dit("titre"); P.Titre(true); yield return P.Portraiturer(); Dit("portraits faits"); ui.Chargement(1, "Bienvenue au motel !"); yield return null; ui.FinChargement(); System.GC.Collect(); Dit("prêt"); Pret = true; Natif.Pret();
#if UNITY_STANDALONE || UNITY_EDITOR || UNITY_WEBGL
            Pilote.Lancer(this);
#endif
        }
        void Update() { if (!Pret) return; P.Avancer(Pas ?? Mathf.Min(.1f, Time.unscaledDeltaTime)); }
        void OnApplicationPause(bool b) { if (P == null || !Pret) return; if (b) { P.Enregistrer(); P.entrees.Relacher(); P.ui.Relacher(); } }
        /// <summary>Appelé par la page web quand on la quitte : le navigateur coupe le jeu juste après.</summary>
        public void Quitter() => OnApplicationPause(true);
        void OnApplicationFocus(bool b) { if (!b && P != null && Pret) P.Enregistrer(); }
        void OnApplicationQuit() { if (P != null && Pret) P.Enregistrer(); }
        void OnDestroy() { if (P == null) return; P.Dispose(); }
    }
}
