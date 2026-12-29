using System;
using System.Collections.Generic;

namespace Motel.Vue
{
    /// <summary>Obstacles rangés par cases de 5 m : une collision ne regarde que les boîtes voisines.</summary>
    public class Grille
    {
        readonly Dictionary<int, List<Box>> m = new Dictionary<int, List<Box>>();
        static int Cle(int i, int j) => i * 1000 + j; static int C(double v) => (int)Math.Floor(v / 5);
        public void Remplir(IEnumerable<Box> l) { m.Clear(); foreach (var c in l) for (int i = C(c.x0); i <= C(c.x1); i++) for (int j = C(c.z0); j <= C(c.z1); j++) { if (!m.TryGetValue(Cle(i, j), out var a)) m[Cle(i, j)] = a = new List<Box>(); a.Add(c); } }
        /// <summary>Repousse un cercle hors des boîtes. Renvoie vrai s'il touchait quelque chose.</summary>
        public bool Pousser(ref double x, ref double z, double r, Func<Box, bool> sauf = null)
        {
            bool touche = false; for (int n = 0; n < 2; n++) for (int i = C(x - r), i1 = C(x + r); i <= i1; i++) for (int j = C(z - r), j1 = C(z + r); j <= j1; j++)
                    {
                        if (!m.TryGetValue(Cle(i, j), out var a)) continue; foreach (var c in a)
                        {
                            if (sauf != null && sauf(c)) continue; double px = U.Clamp(x, c.x0, c.x1), pz = U.Clamp(z, c.z0, c.z1), dx = x - px, dz = z - pz, d = dx * dx + dz * dz; if (d >= r * r) continue; touche = true;
                            if (d > 1e-7) { double l = Math.Sqrt(d); x = px + dx / l * r; z = pz + dz / l * r; continue; }
                            double g = x - c.x0, dr = c.x1 - x, h = z - c.z0, b = c.z1 - z, k = Math.Min(Math.Min(g, dr), Math.Min(h, b)); if (k == g) x = c.x0 - r; else if (k == dr) x = c.x1 + r; else if (k == h) z = c.z0 - r; else z = c.z1 + r;
                        }
                    }
            return touche;
        }
        /// <summary>La caméra traverserait-elle un mur ici ?</summary>
        public bool Occupe(double x, double z, double y, Func<Box, bool> sauf) { if (m.TryGetValue(Cle(C(x), C(z)), out var a)) foreach (var c in a) if (!c.low && x > c.x0 - .12 && x < c.x1 + .12 && z > c.z0 - .12 && z < c.z1 + .12 && y < (c.h > 0 ? c.h : 3.4) && !sauf(c)) return true; return false; }
    }
}
