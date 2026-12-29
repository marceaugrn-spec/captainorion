using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Motel.Vue
{
    /// <summary>Icône au trait, dessinée par l'interface elle-même : nette à toutes les tailles, sans image à charger. Prend la couleur du texte.</summary>
    public class Icone : VisualElement
    {
        string nom; public string Nom { get => nom; set { if (nom == value) return; nom = value; MarkDirtyRepaint(); } }
        public Icone(string nom, float taille = 22) { this.nom = nom; pickingMode = PickingMode.Ignore; style.width = style.height = taille; style.flexShrink = 0; generateVisualContent += Dessiner; }
        void Dessiner(MeshGenerationContext c)
        {
            float w = contentRect.width, e = w / 24; if (w < 1) return; var p = c.painter2D; p.strokeColor = resolvedStyle.color; p.lineWidth = 1.9f * e; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath();
            foreach (var l in Traits(nom)) { p.MoveTo(l[0] * e); if (l.Count == 1 || (l[1] - l[0]).sqrMagnitude < .002f && l.Count == 2) p.LineTo((l[0] + new Vector2(.02f, 0)) * e); else for (int i = 1; i < l.Count; i++) p.LineTo(l[i] * e); } p.Stroke();
        }

        static readonly Dictionary<string, List<List<Vector2>>> cache = new Dictionary<string, List<List<Vector2>>>();
        public static List<List<Vector2>> Traits(string nom) { if (nom == null || !Chemins.ContainsKey(nom)) nom = "bell"; if (!cache.TryGetValue(nom, out var l)) cache[nom] = l = Lire(Chemins[nom]); return l; }
        /// <summary>Lit un tracé au format SVG (M L H V C S A Z, absolus ou relatifs) et le transforme en lignes brisées.</summary>
        static List<List<Vector2>> Lire(string s)
        {
            var o = new List<List<Vector2>>(); List<Vector2> l = null; Vector2 p = default, debut = default, poignee = default; bool courbe = false; int i = 0; char c = 'M';
            float N() { while (i < s.Length && (s[i] == ' ' || s[i] == ',')) i++; int a = i; if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++; bool pt = false; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' && !pt)) { if (s[i] == '.') pt = true; i++; } return float.Parse(s.Substring(a, i - a), CultureInfo.InvariantCulture); }
            bool Reste() { while (i < s.Length && (s[i] == ' ' || s[i] == ',')) i++; return i < s.Length; } void Vers(Vector2 q) { if (l == null) { l = new List<Vector2> { p }; o.Add(l); } l.Add(q); p = q; }
            while (Reste())
            {
                if (char.IsLetter(s[i])) c = s[i++]; bool r = char.IsLower(c); Vector2 b = r ? p : Vector2.zero; switch (char.ToUpperInvariant(c))
                {
                    case 'M': p = b + new Vector2(N(), N()); debut = p; l = new List<Vector2> { p }; o.Add(l); c = r ? 'l' : 'L'; break; case 'L': Vers(b + new Vector2(N(), N())); break; case 'H': Vers(new Vector2(b.x + N(), p.y)); break; case 'V': Vers(new Vector2(p.x, b.y + N())); break;
                    case 'C': case 'S': { Vector2 a = p, u = char.ToUpperInvariant(c) == 'C' ? b + new Vector2(N(), N()) : courbe ? 2 * p - poignee : p, v = b + new Vector2(N(), N()), z = b + new Vector2(N(), N()); for (int k = 1; k <= 10; k++) { float t = k / 10f, m = 1 - t; Vers(a * (m * m * m) + u * (3 * m * m * t) + v * (3 * m * t * t) + z * (t * t * t)); } poignee = v; courbe = true; continue; }
                    case 'A': { float rx = N(), ry = N(); N(); bool grand = N() > .5f, sens = N() > .5f; Arc(p, b + new Vector2(N(), N()), rx, ry, grand, sens, Vers); break; }
                    case 'Z': if (l != null) l.Add(debut); p = debut; l = null; break; default: throw new FormatException("tracé inconnu : " + c);
                }
                courbe = false;
            }
            return o;
        }
        static void Arc(Vector2 a, Vector2 b, float rx, float ry, bool grand, bool sens, Action<Vector2> vers)
        {
            Vector2 d = (a - b) / 2; float k = d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry); if (k > 1) { k = Mathf.Sqrt(k); rx *= k; ry *= k; } float n = rx * rx * ry * ry - rx * rx * d.y * d.y - ry * ry * d.x * d.x, q = rx * rx * d.y * d.y + ry * ry * d.x * d.x, f = q <= 0 ? 0 : Mathf.Sqrt(Mathf.Max(0, n / q)) * (grand == sens ? -1 : 1);
            var c1 = new Vector2(f * rx * d.y / ry, -f * ry * d.x / rx); var c = c1 + (a + b) / 2; float t0 = Mathf.Atan2((d.y - c1.y) / ry, (d.x - c1.x) / rx), t1 = Mathf.Atan2((-d.y - c1.y) / ry, (-d.x - c1.x) / rx), dt = t1 - t0; if (sens && dt < 0) dt += 2 * Mathf.PI; else if (!sens && dt > 0) dt -= 2 * Mathf.PI; int m = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(dt) / .22f)); for (int i = 1; i <= m; i++) { float t = t0 + dt * i / m; vers(i == m ? b : c + new Vector2(Mathf.Cos(t) * rx, Mathf.Sin(t) * ry)); }
        }

        public static readonly Dictionary<string, string> Chemins = new Dictionary<string, string>
        {
            ["snow"] = "M7 14h10a4 4 0 0 0 .5-8A6 6 0 0 0 6 5.6 4.2 4.2 0 0 0 7 14M8 18h.01M12 17.500h.01M16 18h.01M10 21h.01M14 21h.01",
            ["flake"] = "M12 3v18M4.200 7.500l15.600 9M19.800 7.500l-15.600 9M9.500 4.500 12 7l2.500-2.500M9.500 19.500 12 17l2.500 2.500M4.600 11l3.400-.9-.9-3.400M19.400 13l-3.400.9.9 3.400M19.400 11l-3.400-.9.9-3.400M4.600 13l3.400.9-.9 3.400",
            ["aurora"] = "M3 17c3-1 3-7 6-8s3 5 6 4 3-6 6-7M3 21c3-1 3-7 6-8s3 5 6 4 3-6 6-7M9 9V4M15 13V7M21 6V3",
            ["axe"] = "M5 21 15.500 8.500M13 4c3-1.500 6 0 8 3-1 2.500-3 4-5.500 4.500L11.500 7z",
            ["fire"] = "M12 21a6 6 0 0 1-6-6c0-4 4-5.500 3.500-11 4 2 4.500 5 4.500 7 1-.5 1.700-1.500 2-3 1.500 2 2 4.500 2 7a6 6 0 0 1-6 6",
            ["sun"] = "M12 7.5a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9M12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.4 1.4M17.6 17.6 19 19M19 5l-1.4 1.4M6.4 17.6 5 19",
            ["cloud"] = "M7 18h10a4 4 0 0 0 .5-8A6 6 0 0 0 6 9.5 4.3 4.3 0 0 0 7 18",
            ["wind"] = "M3 9h11a3 3 0 1 0-3-3M3 13h15a3 3 0 1 1-3 3M3 17h7",
            ["haze"] = "M4 7h16M6 11h12M3 15h18M7 19h10",
            ["storm"] = "M20 5c-4-2-12-2-16 0M18 9c-3 1.4-9 1.4-12 0M15 13c-2 .8-4 .8-6 0M13 17c-.7.3-1.3.3-2 0M12 20v1",
            ["rain"] = "M7 14h10a4 4 0 0 0 .5-8A6 6 0 0 0 6 5.6 4.2 4.2 0 0 0 7 14M8 17l-1 3M12 17l-1 3M16 17l-1 3",
            ["moon"] = "M20 14.5A8.5 8.5 0 1 1 9.5 4a7 7 0 0 0 10.5 10.500",
            ["phone"] = "M7 2.500h10a1.500 1.500 0 0 1 1.500 1.500v16a1.500 1.500 0 0 1-1.500 1.500H7A1.500 1.500 0 0 1 5.500 20V4A1.500 1.500 0 0 1 7 2.500M10.500 18.500h3",
            ["bank"] = "M3 9l9-5 9 5M4 20h16M6 10v8M10 10v8M14 10v8M18 10v8",
            ["cal"] = "M4 6h16v14H4zM4 10h16M8 3v4M16 3v4M8 14h2M14 14h2",
            ["msg"] = "M4 5h16v11H11l-5 4v-4H4z",
            ["map"] = "M3 6l6-2 6 2 6-2v14l-6 2-6-2-6 2zM9 4v14M15 6v14",
            ["cart"] = "M3 4h2.500l2.500 11h10l2-8H6.500M9 19.500h.01M17 19.500h.01",
            ["team"] = "M9 11a3.500 3.500 0 1 0 0-7 3.500 3.500 0 0 0 0 7M2.500 20a6.500 6.500 0 0 1 13 0M16 4.500a3.300 3.300 0 0 1 0 6M18 14.500a6 6 0 0 1 3.500 5.500",
            ["chart"] = "M4 20V10M10 20V4M16 20v-7M21 20H3",
            ["hammer"] = "M14 6l4 4M12.500 7.500 4 16l4 4 8.500-8.500M12 4l5-1 4 4-1 5z",
            ["bed"] = "M3 18V7M3 14h18v4M21 14v-2a3 3 0 0 0-3-3h-7v5M7 11.500h.01",
            ["pot"] = "M4 11h16v4a5 5 0 0 1-5 5H9a5 5 0 0 1-5-5zM2.500 11h19M9 7c0-2 2-2 2-4M13 7c0-2 2-2 2-4",
            ["box"] = "M4 8l8-4 8 4v9l-8 4-8-4zM4 8l8 4 8-4M12 12v9",
            ["star"] = "M12 3l2.700 5.800 6.300.800-4.600 4.300 1.200 6.300L12 17.200 6.400 20.200l1.200-6.300L3 9.600l6.300-.800z",
            ["bell"] = "M6 16V11a6 6 0 1 1 12 0v5l1.500 2h-15zM10 21h4",
            ["key"] = "M8 13a4 4 0 1 0 0-8 4 4 0 0 0 0 8M11 11l9 9M17 17l2-2M14.500 14.500l1.500-1.500",
            ["wrench"] = "M14.500 6.500a4 4 0 0 1 5-3l-2.500 2.500 1 2 2 1L22 6a4.500 4.500 0 0 1-6.500 5.500L7 20a2.100 2.100 0 0 1-3-3l8.500-8.500a4 4 0 0 1 2-2",
            ["bolt"] = "M13 2.500 5 14h6l-1 7.500L19 10h-6z",
            ["angry"] = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M8 9l2 1M16 9l-2 1M8.500 16.500a4 4 0 0 1 7 0",
            ["door"] = "M6 21V4h12v17M3 21h18M14.500 12.500h.01",
            ["bulb"] = "M9 18h6M10 21h4M8 14.500a6 6 0 1 1 8 0c-.7.700-1 1.500-1 2.500H9c0-1-.3-1.800-1-2.500",
            ["clean"] = "M14 3l-4 9M7 12h8l2 8H5zM9 16v4M13 16v4",
            ["temp"] = "M10 14V5a2 2 0 1 1 4 0v9a4 4 0 1 1-4 0M12 9v8",
            ["screen"] = "M3 5h18v11H3zM9 20h6M12 16v4",
            ["mug"] = "M5 9h11v5a5 5 0 0 1-5 5h-1a5 5 0 0 1-5-5zM16 10h2a2 2 0 0 1 0 5h-2M8 6c0-1.500 1.500-1.500 1.500-3M12 6c0-1.500 1.500-1.500 1.500-3",
            ["give"] = "M12 13V4M8.500 7.500 12 4l3.500 3.500M4 13v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5",
            ["talk"] = "M4 5h12v8H9l-3 3v-3H4zM18 9h2v8h-2v3l-3-3h-5v-1.500",
            ["shovel"] = "M18 3l3 3M19.500 4.500 11 13M8 10l6 6-2.500 3.500A5 5 0 0 1 4 20a5 5 0 0 1 .5-7.500z",
            ["car"] = "M3 16v-4l2.500-5h11L20 12h1v4h-2M8 16h7M6.500 18.500a2 2 0 1 0 0-4 2 2 0 0 0 0 4M17 18.500a2 2 0 1 0 0-4 2 2 0 0 0 0 4M5 12h13",
            ["exit"] = "M14 4H5v16h9M10 12h11M17.500 8.500 21 12l-3.500 3.500",
            ["plow"] = "M3 8c3 3 3 7 0 11h4c2-4 2-8 0-11zM7 13h6l2-6h5v8h-7",
            ["fuel"] = "M5 21V4h9v17M3.500 21h12M7.500 7.500h4v3h-4zM14 11h2v6a2 2 0 0 0 4 0V9l-3-3",
            ["plate"] = "M3 17h18M5 17a7 7 0 0 1 14 0M12 10V8M8 20h8",
            ["drop"] = "M12 4v11M8 11l4 4 4-4M5 20h14",
            ["date"] = "M12 21v-9M12 12c-5 0-7-3-7-6 4 0 7 2 7 6M12 12c5 0 7-3 7-6-4 0-7 2-7 6M12 8c0-3 0-4 0-5",
            ["fish"] = "M3 12c3-5 9-6 14 0-5 6-11 5-14 0M17 12l4-4v8zM7.500 11h.01",
            ["photo"] = "M4 8h4l2-3h4l2 3h4v11H4zM12 16.500a3.300 3.300 0 1 0 0-6.600 3.300 3.300 0 0 0 0 6.600",
            ["run"] = "M14 5.500h.01M9 21l2.500-5-3-3 2-5 4 2 2 2.500h3M11 8 7.500 9.500 6 13M11.500 16l4 1 1 4",
            ["crouch"] = "M12 5.500h.01M8 21v-4l4-3-1-5 4 3 3 1M12 14l4 2v5",
            ["jump"] = "M12 15V5M8 9l4-4 4 4M5 20h14",
            ["eye"] = "M2.500 12c5-8 14-8 19 0-5 8-14 8-19 0M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6",
            ["gear"] = "M12 15.500a3.500 3.500 0 1 0 0-7 3.500 3.500 0 0 0 0 7M12 2.500v3M12 18.500v3M2.500 12h3M18.500 12h3M5.300 5.300l2.100 2.100M16.600 16.600l2.100 2.100M18.700 5.300l-2.100 2.100M7.400 16.600l-2.100 2.100",
            ["x"] = "M5 5l14 14M19 5 5 19",
            ["ok"] = "M4 12.500l5.500 5.500L20 6.500",
            ["turn"] = "M19 12a7 7 0 1 1-2-5M19 3v5h-5",
            ["trash"] = "M5 7h14M9 7V4h6v3M7 7l1 13h8l1-13M10.500 11v5M13.500 11v5",
            ["back"] = "M15 5l-7 7 7 7",
            ["pause"] = "M8 5v14M16 5v14",
            ["minus"] = "M5 12h14",
            ["plus"] = "M5 12h14M12 5v14",
            ["bag"] = "M5 8h14l1 12H4zM8.500 8a3.500 3.500 0 0 1 7 0",
            ["target"] = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8M12 12h.01",
            ["save"] = "M5 4h11l3 3v13H5zM8 4v5h7V4M8 20v-6h8v6",
            ["brush"] = "M20 4 10 14M8 13a4 4 0 0 0-4 4c0 2-1 3-1 3h5a4 4 0 0 0 3-4 3 3 0 0 0-3-3"
        };
    }
}
