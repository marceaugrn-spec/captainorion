using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Taille et zone sûre de l'écran. Les essais automatiques imposent les marges d'un iPhone 16.</summary>
    public static class Ecran
    {
        /// <summary>Marges imposées, en points : gauche, haut, droite, bas.</summary>
        public static Vector4? Marges; public static int L => Screen.width; public static int H => Screen.height;
        public static Rect Sur { get { if (Marges == null) return Screen.safeArea; var m = Marges.Value * Entrees.Echelle; return new Rect(m.x, m.w, L - m.x - m.z, H - m.y - m.w); } }
    }
}
