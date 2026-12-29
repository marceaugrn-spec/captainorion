using System;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Hauteur du sol par formule : mêmes valeurs que l'atelier, utilisée par Adam, les véhicules et les animaux sans lancer de rayon.</summary>
    public static class Relief
    {
        public const double Limite = 292, GlaceY = -.46, RayonLac = 27;
        static double Ss(double a, double b, double x) { double t = U.Clamp((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static double Rect(double x, double z, double x0, double z0, double x1, double z1) => U.Hypot(Math.Max(Math.Max(x0 - x, 0), x - x1), Math.Max(Math.Max(z0 - z, 0), z - z1));
        /// <summary>Pistes balisées.</summary>
        public static readonly double[][] Pistes = { new double[] { 0, 44, 6, 70, 16, 100, 18, 140 }, new double[] { 60, 36, 66, 10, 58, -24, 66, -54 }, new double[] { -60, 36, -64, 0, -74, -50, -88, -92 }, new double[] { 72, -100, 110, -118, 150, -124 } };
        public static readonly double[][] Forets = { V(-78, -34, 36), V(112, -34, 34), V(30, -84, 34), V(138, -80, 28), V(62, 92, 40), V(-48, 92, 42), V(-150, -46, 36), V(-176, 78, 30), V(-104, 78, 30), V(150, 82, 36), V(-24, -92, 34), V(-34, -170, 42), V(62, -170, 38), V(186, -20, 30), V(-60, 6, 13), V(64, 0, 12), V(-150, -130, 34), V(80, 170, 34), V(-60, 178, 36) };
        static double[] V(params double[] v) => v;

        public static double DistPiste(double x, double z)
        {
            double m = 1e9; foreach (var t in Pistes) for (int i = 2; i < t.Length; i += 2) { double ax = t[i - 2], az = t[i - 1], dx = t[i] - ax, dz = t[i + 1] - az, k = U.Clamp(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)); m = Math.Min(m, U.Hypot(x - ax - dx * k, z - az - dz * k)); } return m;
        }
        public static double Lac(double x, double z) => U.Hypot(x - 78, (z + 78) * 1.12) * (1 - .05 * Math.Sin(Math.Atan2(z + 78, x - 78) * 3 + 1));
        public static bool SurGlace(double x, double z) => Lac(x, z) < RayonLac - .5;

        static readonly double[] TrousN = { -26, 26, -66, -54, 54, 66, -146, -90, 78, 114 }, TrousS = { -7, 7 };
        /// <summary>Bourrelet laissé par le chasse-neige au bord de la route.</summary>
        static double Congere(double x, double z)
        {
            double d = z - 40, a = Math.Abs(d) - 5.4; if (a < -1.3 || a > 1.6) return 0; double k = 1; var t = d > 0 ? TrousS : TrousN; for (int i = 0; i < t.Length; i += 2) k = Math.Min(k, 1 - Ss(t[i] - 3, t[i], x) * (1 - Ss(t[i + 1], t[i + 1] + 3, x)));
            return k * (.55 + .16 * Math.Sin(x * .7) * Math.Sin(x * .23 + 1)) * Math.Exp(-(a / .75 * (a / .75)));
        }
        static double Sol(double x, double z)
        {
            double m = Math.Min(Math.Min(Math.Min(Ss(0, 40, Rect(x, z, -50, -34, 54, 40)), Ss(9, 40, Math.Abs(z - 40))), Math.Min(Ss(20, 52, U.Hypot(x - 96, z - 27)), Ss(38, 70, U.Hypot(x + 118, z - 14)))), Ss(30, 58, U.Hypot(x - 78, z + 78))), d = 0;
            if (m > 0)
            {
                double r1 = .5 + .5 * Math.Sin(x * .019 + Math.Sin(z * .011) * 1.3 + z * .009), r2 = .5 + .5 * Math.Sin(x * .036 + z * .047 + Math.Sin(x * .017) * 2), loin = Ss(150, 300, U.Hypot(x, z)), gx = (x - 18) / 50, gz = (z - 158) / 38;
                d = Math.Pow(r1, 1.5) * 8 + r2 * 2.4 + Math.Sin(x * .11 + z * .07) * .22 + loin * 12 + 24 * Math.Exp(-(gx * gx) - gz * gz); d *= U.Lerp(.5, 1, Ss(2, 16, DistPiste(x, z)));
            }
            double h = m * d; h = U.Lerp(2.6, h, Ss(16, 36, U.Hypot(x + 92, z + 112))); h = U.Lerp(1.8, h, Ss(16, 34, U.Hypot(x - 168, z + 128))); double ro = Lac(x, z); return ro < 36 ? U.Lerp(-.5, h, Ss(RayonLac - 1, 35, ro)) : h;
        }
        public static double H(double x, double z) { double z0 = Math.Abs(Math.Abs(z - 40) - 5.4); return Sol(x, z) + (z0 < 1.7 ? Congere(x, z) : 0) + (SurGlace(x, z) ? GlaceY + .5 : 0); }
        /// <summary>Pente : dérivées de la hauteur selon x et z (repère de la simulation).</summary>
        public static (double dx, double dz) Pente(double x, double z) { const double e = .6; return ((H(x + e, z) - H(x - e, z)) / (2 * e), (H(x, z + e) - H(x, z - e)) / (2 * e)); }
        /// <summary>Normale du sol dans le repère d'Unity.</summary>
        public static Vector3 Normale(double x, double z) { var (dx, dz) = Pente(x, z); return new Vector3((float)dx, 1, -(float)dz).normalized; }
    }
}
