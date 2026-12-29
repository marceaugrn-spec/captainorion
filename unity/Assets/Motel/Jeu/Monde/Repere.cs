using UnityEngine;

namespace Motel.Vue
{
    /// <summary>
    /// Passage du repère de la simulation (x vers la droite, z vers le sud, angle compté depuis +z) au repère d'Unity.
    /// Unity est un repère « main gauche » : l'axe x est donc inversé, partout et uniquement ici.
    /// </summary>
    public static class Repere
    {
        public static Vector3 P(double x, double y, double z) => new Vector3(-(float)x, (float)y, (float)z);
        public static Quaternion R(double ry) => Quaternion.Euler(0, -(float)ry * Mathf.Rad2Deg, 0);
        public static Vector3 Avant(double ry) => new Vector3(-Mathf.Sin((float)ry), 0, Mathf.Cos((float)ry));
        /// <summary>Rotation locale (x, y, z en radians) d'un modèle, dans l'ordre du jeu d'origine.</summary>
        public static Quaternion Euler(float x, float y, float z) => Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(-z * Mathf.Rad2Deg, Vector3.forward);
        public static Color Hex(string h, Color d = default) => h != null && ColorUtility.TryParseHtmlString(h, out var c) ? c : d;
        public static float Lisse(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        /// <summary>Part à rattraper pendant dt pour un suivi régulier quelle que soit la cadence d'images.</summary>
        public static float Suivi(float vitesse, float dt) => 1 - Mathf.Exp(-vitesse * dt);
        public static void Detruire(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }
}
