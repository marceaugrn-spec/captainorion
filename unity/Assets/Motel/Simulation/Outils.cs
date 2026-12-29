using System;
using System.Collections.Generic;

namespace Motel
{
    /// <summary>Petites fonctions communes à toute la simulation (hasard, bornes, choix pondéré).</summary>
    public static class U
    {
        static Random _r = new Random();
        public static void Seed(int s) => _r = new Random(s);
        public static double Rnd() => _r.NextDouble();
        public static double Rnd(double a) => _r.NextDouble() * a;
        public static double Rnd(double a, double b) => a + _r.NextDouble() * (b - a);
        public static int IRnd(int a, int b) => (int)Math.Floor(Rnd(a, b + 1));
        public static T Pick<T>(IReadOnlyList<T> l) => l[_r.Next(l.Count)];
        public static T WPick<T>(IReadOnlyList<T> l, Func<T, double> w)
        {
            double t = 0; foreach (var i in l) t += w(i);
            double r = _r.NextDouble() * t;
            foreach (var i in l) if ((r -= w(i)) <= 0) return i;
            return l[l.Count - 1];
        }
        public static double Clamp(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Hypot(double x, double z) => Math.Sqrt(x * x + z * z);
        public static double Wrap(double a) => Math.Atan2(Math.Sin(a), Math.Cos(a));
        public static string S(int n) => n > 1 ? "s" : "";
        /// <summary>1234567 → « 1 234 567 »</summary>
        public static string Nb(double n) => Math.Round(n).ToString("#,0", Fr);
        public static readonly System.Globalization.NumberFormatInfo Fr = new System.Globalization.NumberFormatInfo { NumberGroupSeparator = "\u00a0", NumberDecimalSeparator = ",", NumberGroupSizes = new[] { 3 } };
    }

    /// <summary>Point du plan, en mètres. Le nord du motel est vers les z négatifs.</summary>
    public struct Pt
    {
        public double x, z; public int r;
        public Pt(double x, double z, int r = -1) { this.x = x; this.z = z; this.r = r; }
        public double Dist(double ax, double az) => U.Hypot(ax - x, az - z);
    }
}
