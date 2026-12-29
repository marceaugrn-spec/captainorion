using System;
using System.Collections.Generic;

namespace Motel
{
    /// <summary>
    /// Navigation légère de la simulation : grille + A* + lissage par ligne de vue. Elle fonctionne même quand le motel n'est pas chargé à l'écran ;
    /// le NavMesh d'Unity sert au monde ouvert (animaux).
    /// </summary>
    public class Navigation
    {
        const double X0 = -60, Z0 = -46, C = .5, Pad = .26; const int NX = 240, NZ = 184, N = NX * NZ;
        readonly byte[] b = new byte[N]; readonly float[] g = new float[N], hf = new float[N * 4]; readonly int[] from = new int[N], mark = new int[N], hc = new int[N * 4]; int run, n0;

        public void Build(List<Box> cols)
        {
            Array.Clear(b, 0, N);
            foreach (var c in cols)
            {
                if (c.door != null) continue;       // les personnages ouvrent les portes
                int i0 = Math.Max(0, (int)Math.Ceiling((c.x0 - Pad - X0) / C - .5)), i1 = Math.Min(NX - 1, (int)Math.Floor((c.x1 + Pad - X0) / C - .5)), j0 = Math.Max(0, (int)Math.Ceiling((c.z0 - Pad - Z0) / C - .5)), j1 = Math.Min(NZ - 1, (int)Math.Floor((c.z1 + Pad - Z0) / C - .5));
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) b[j * NX + i] = 1;
            }
            // seules les cases reliées à l'entrée restent libres : personne ne vise une poche fermée
            var seen = new bool[N]; var q = new Stack<int>(); int s = Near(0, 34); seen[s] = true; q.Push(s);
            while (q.Count > 0) { int c = q.Pop(), i = c % NX, j = c / NX; for (int k = 0; k < 4; k++) { int ni = i + (k == 0 ? 1 : k == 1 ? -1 : 0), nj = j + (k == 2 ? 1 : k == 3 ? -1 : 0); if (ni < 0 || nj < 0 || ni >= NX || nj >= NZ) continue; int n = nj * NX + ni; if (!seen[n] && b[n] == 0) { seen[n] = true; q.Push(n); } } }
            for (int c = 0; c < N; c++) if (!seen[c]) b[c] = 1;
        }
        static int Cell(double x, double z) { int i = (int)Math.Floor((x - X0) / C), j = (int)Math.Floor((z - Z0) / C); return i < 0 || j < 0 || i >= NX || j >= NZ ? -1 : j * NX + i; }
        static Pt Pos(int c) => new Pt(X0 + (c % NX + .5) * C, Z0 + (c / NX + .5) * C);
        public bool Free(double x, double z) { int c = Cell(x, z); return c >= 0 && b[c] == 0; }
        int Near(double x, double z, int max = 8)
        {
            int c = Cell(x, z); if (c >= 0 && b[c] == 0) return c; int ci = (int)Math.Floor((x - X0) / C), cj = (int)Math.Floor((z - Z0) / C);
            for (int r = 1; r <= max; r++)
            {
                int best = -1; double bd = 1e9;
                for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++) { if (Math.Max(Math.Abs(i - ci), Math.Abs(j - cj)) != r || i < 0 || j < 0 || i >= NX || j >= NZ) continue; int k = j * NX + i; if (b[k] != 0) continue; var p = Pos(k); double d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z); if (d < bd) { bd = d; best = k; } }
                if (best >= 0) return best;
            }
            return -1;
        }
        bool Los(double ax, double az, double bx, double bz) { double d = U.Hypot(bx - ax, bz - az); int n = (int)Math.Ceiling(d / (C * .45)); for (int i = 0; i <= n; i++) { double t = n > 0 ? (double)i / n : 0; if (!Free(ax + (bx - ax) * t, az + (bz - az) * t)) return false; } return true; }
        void Push(int c, float f) { int i = n0++; while (i > 0) { int p = (i - 1) >> 1; if (hf[p] <= f) break; hf[i] = hf[p]; hc[i] = hc[p]; i = p; } hf[i] = f; hc[i] = c; }
        int Pop() { int t = hc[0]; float f = hf[--n0]; int c = hc[n0], i = 0; for (; ; ) { int a = 2 * i + 1; if (a >= n0) break; if (a + 1 < n0 && hf[a + 1] < hf[a]) a++; if (hf[a] >= f) break; hf[i] = hf[a]; hc[i] = hc[a]; i = a; } hf[i] = f; hc[i] = c; return t; }

        public List<Pt> Path(double ax, double az, double bx, double bz)
        {
            int s = Near(ax, az), e = Near(bx, bz); if (s < 0 || e < 0) return null; var end = Free(bx, bz) ? new Pt(bx, bz) : Pos(e);
            if (Los(ax, az, end.x, end.z)) return new List<Pt> { end };
            run++; n0 = 0; int ei = e % NX, ej = e / NX; float Est(int c) { int dx = Math.Abs(c % NX - ei), dy = Math.Abs(c / NX - ej); return (Math.Max(dx, dy) + .414f * Math.Min(dx, dy)) * 1.35f; }
            g[s] = 0; mark[s] = run; from[s] = -1; Push(s, Est(s)); bool ok = false; int it = 0;
            while (n0 > 0 && it++ < 40000)
            {
                int c = Pop(); if (c == e) { ok = true; break; } int i = c % NX, j = c / NX;
                for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue; int ni = i + di, nj = j + dj; if (ni < 0 || nj < 0 || ni >= NX || nj >= NZ) continue; int n = nj * NX + ni; if (b[n] != 0) continue; if (di != 0 && dj != 0 && (b[j * NX + ni] != 0 || b[nj * NX + i] != 0)) continue;
                        float ng = g[c] + (di != 0 && dj != 0 ? 1.414f : 1); if (mark[n] == run && ng >= g[n]) continue; mark[n] = run; g[n] = ng; from[n] = c; if (n0 < hf.Length - 1) Push(n, ng + Est(n));
                    }
            }
            if (!ok) return null;
            var raw = new List<Pt>(); for (int c = e; c >= 0; c = from[c]) raw.Add(Pos(c)); raw.Reverse(); raw[raw.Count - 1] = end;
            var o = new List<Pt>(); var cur = new Pt(ax, az); int k = 0; if (!Free(ax, az)) { cur = raw[0]; o.Add(cur); }
            while (k < raw.Count - 1) { int j = raw.Count - 1; while (j > k + 1 && !Los(cur.x, cur.z, raw[j].x, raw[j].z)) j = j - k > 12 ? k + (int)((j - k) * .7) : j - 1; cur = raw[j]; o.Add(cur); k = j; }
            return o;
        }
    }
}
