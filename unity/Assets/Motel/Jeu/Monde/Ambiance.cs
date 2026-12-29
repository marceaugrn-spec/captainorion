using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Motel.Vue
{
    /// <summary>Soleil bas, lune, aurores, brume et couleurs du ciel : traduit l'heure et la météo de la simulation en lumière.</summary>
    public class Ambiance
    {
        struct Cle { public double a; public Color zenith, horizon, soleil, ciel, sol; }
        static Cle K(double a, string z, string h, string s, string c, string g) => new Cle { a = a, zenith = Repere.Hex(z).linear, horizon = Repere.Hex(h).linear, soleil = Repere.Hex(s).linear, ciel = Repere.Hex(c).linear, sol = Repere.Hex(g).linear };
        /// <summary>Couleurs selon la hauteur du soleil : de la nuit noire au plein jour.</summary>
        static readonly Cle[] Cles = {
            K(-1, "#070c1a", "#182338", "#b4c4e0", "#38465f", "#2b3547"), K(-.18, "#0e1a38", "#2f3f66", "#b0c3e6", "#465780", "#39465f"), K(-.03, "#2b3f86", "#e08c7c", "#ff9a62", "#8f96c8", "#77809f"),
            K(.1, "#4a7cc8", "#f3cdbd", "#ffc79a", "#b0c6f0", "#a1aecb"), K(.36, "#3a7fcb", "#dce8f1", "#ffe9ca", "#cadef7", "#b8c5d8"), K(1, "#2c74c4", "#d6e6f2", "#fff5e4", "#d8e8fb", "#c4d2e4") };
        static readonly Dictionary<string, float> Nuages = new Dictionary<string, float> { ["nuages"] = .8f, ["neige"] = .85f, ["forte"] = 1, ["tempete"] = 1, ["brume"] = .5f, ["vent"] = .32f }, Poudre = new Dictionary<string, float> { ["tempete"] = .95f, ["forte"] = .6f, ["brume"] = .78f, ["vent"] = .34f, ["neige"] = .28f };
        static readonly Color Blanc = Repere.Hex("#dbe5ef").linear, Gris = Repere.Hex("#9aa5b4").linear, Vert = Repere.Hex("#2f8f78").linear;
        static int Id(string n) => Shader.PropertyToID(n);
        static readonly int Ciel = Id("_MotelCiel"), Sol = Id("_MotelSol"), Interieur = Id("_MotelInterieur"), Horizon = Id("_MotelHorizon"), Zenith = Id("_MotelZenith"), Brume = Id("_MotelBrume"), Force = Id("_MotelForce"), Vent = Id("_MotelVent"), CSoleilC = Id("_CielSoleilC"), CSoleil = Id("_CielSoleil"), CP = Id("_CielP"),
            FD = Id("_FloconsDecalage"), FV = Id("_FloconsVent"), FC = Id("_FloconsCouleur"), FP = Id("_FloconsP");

        public readonly Light soleil; public float vent = .2f, nuit, jour = 1, aurore, chute, clarte = 1, dedans, lampesInt = 1, lampesExt = 1, feu = 1; /// <summary>Hauteur du soleil, et ce que l'air renvoie de lumière : utilisés par l'étalonnage et la lumière volumétrique.</summary>
        public float hauteur, airSoleil, airLampes, volutes; public float PoudreActuelle => poudre; public bool volumes; public Color horizon; float nuages, poudre, brume = 1, temps; Vector3 decalage; readonly MeshRenderer flocons;

        public Ambiance(Catalogue c, Light l, Transform parent)
        {
            soleil = l; soleil.type = LightType.Directional; soleil.shadows = LightShadows.Soft; soleil.shadowStrength = .96f; RenderSettings.skybox = c.ciel; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.sun = soleil; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            const int N = 1800; var v = new Vector3[N * 4]; var u = new Vector2[N * 4]; var t = new int[N * 6]; var rnd = new System.Random(5); for (int i = 0; i < N; i++) { var p = new Vector3((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble()); for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; u[i * 4 + k] = new Vector2(k & 1, k >> 1); } int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 2; t[b + 2] = a + 3; t[b + 3] = a; t[b + 4] = a + 3; t[b + 5] = a + 1; }
            var o = new GameObject("flocons"); o.transform.SetParent(parent, false); o.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = "flocons", vertices = v, uv = u, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 5000) }; o.layer = Couches.Flocons; flocons = o.AddComponent<MeshRenderer>(); flocons.sharedMaterial = c.flocons; Fabrique.Regler(flocons, false, false);
        }

        /// <summary>dt = 0 place tout de suite l'ambiance voulue.</summary>
        public void Avancer(Etat S, float dt, Vector3 cible, bool interieur, bool courant, float qualite)
        {
            double a = Temps.SunAlt(S.t); var W = Db.Weather[S.weather.k]; int i = 0; while (i < Cles.Length - 2 && Cles[i + 1].a < a) i++; Cle A = Cles[i], B = Cles[i + 1]; float k = Mathf.Clamp01((float)((a - A.a) / (B.a - A.a))), e = dt <= 0 ? 1 : Repere.Suivi(.5f, dt), h = (float)a;
            float Vers(float v, float but) => v + (but - v) * e; brume = Vers(brume, (float)W.fog); nuages = Vers(nuages, Nuages.TryGetValue(W.k, out var n) ? n : .05f); poudre = Vers(poudre, Poudre.TryGetValue(W.k, out var pq) ? pq : 0); vent = Vers(vent, (float)W.wind); chute = Vers(chute, (float)W.fall); aurore = Vers(aurore, (float)Temps.Aurora(S)); temps += dt;
            hauteur = h; airSoleil = .0016f + (1 - brume) * .0042f + chute * .0012f + .0085f * (1 - Repere.Lisse(.1f, .45f, h)); airLampes = .016f + (1 - brume) * .04f + chute * .018f; volutes = Mathf.Clamp01(poudre * .9f); jour = Mathf.Clamp01((h + .06f) / .3f); nuit = 1 - Mathf.Clamp01((h + .16f) / .22f); dedans = dt <= 0 ? (interieur ? 1 : 0) : Mathf.MoveTowards(dedans, interieur ? 1 : 0, dt * 2.5f);
            Color z = Color.Lerp(A.zenith, B.zenith, k), hz = Color.Lerp(A.horizon, B.horizon, k), so = Color.Lerp(A.soleil, B.soleil, k), ci = Color.Lerp(A.ciel, B.ciel, k), sl = Color.Lerp(A.sol, B.sol, k), voile = Blanc * (.03f + .85f * jour), gris = Gris * (.04f + .85f * jour);
            hz = Color.Lerp(hz, voile, poudre * .85f); z = Color.Lerp(z, voile, poudre * .5f); hz = Color.Lerp(hz, gris, nuages > .5f ? (nuages - .5f) * .8f : 0); horizon = hz;

            float az = (float)((Temps.Hour(S.t) - 12.4) / 24 * Mathf.PI * 2); bool lune = h < -.06f; Vector3 d;   // direction vers l'astre, repère de la simulation
            if (lune) d = new Vector3(Mathf.Sin(az) * .75f, .5f, -Mathf.Cos(az) * .75f + .35f); else { float y = .05f + Mathf.Clamp01(h) * .6f, r = Mathf.Sqrt(1 - y * y); d = new Vector3(-Mathf.Sin(az) * r, y, Mathf.Cos(az) * r); }
            d.x = -d.x; d.Normalize(); Shader.SetGlobalVector(CSoleil, d); if (!lune && d.y < .1f) { d.y = .1f; d.Normalize(); }
            soleil.transform.rotation = Quaternion.LookRotation(-d); float force = lune ? .16f * nuit * (1 - nuages * .5f) : 1.75f * Mathf.Clamp01((h + .05f) / .2f) * (1 - nuages * .6f) * (1 - poudre * .6f); soleil.color = so.gamma; soleil.intensity = force; soleil.enabled = force > .004f; clarte = jour;

            ci = Color.Lerp(ci, Vert, aurore * .3f); float am = Mathf.Lerp(.62f, .74f, jour) * (1 + nuages * .12f); Shader.SetGlobalColor(Ciel, ci * am); Shader.SetGlobalColor(Sol, sl * (am * .72f));
            Shader.SetGlobalColor(Interieur, Color.Lerp(new Color(.030f, .028f, .034f), new Color(.20f, .19f, .185f), jour)); Shader.SetGlobalColor(Horizon, hz); Shader.SetGlobalColor(Zenith, z);
            float portee = Mathf.Lerp(24, 620, Mathf.Pow(brume, 1.3f)); Shader.SetGlobalVector(Brume, new Vector4(1 / portee, Mathf.Lerp(1.05f, 1.55f, brume), temps, (volumes ? .1f : .22f) * (1 - nuages) * (1 - nuit)));
            feu = .88f + .12f * Mathf.Sin(temps * 13) * Mathf.Sin(temps * 7.7f); lampesInt = courant ? .5f + .5f * nuit : .05f; lampesExt = courant ? Mathf.Clamp01(nuit * 1.15f + poudre * .5f) : .02f; Shader.SetGlobalVector(Force, new Vector4(lampesInt, lampesExt, feu, .85f));
            Shader.SetGlobalVector(Vent, new Vector4(-1, .35f, vent, temps)); Shader.SetGlobalColor(CSoleilC, so); Shader.SetGlobalVector(CP, new Vector4(nuit, nuages, poudre * .8f, aurore));

            flocons.enabled = chute > .03f && !interieur; if (!flocons.enabled) return; float w2 = vent * vent; var v = new Vector3(-(.4f + 13 * w2), -(1.1f + vent * 1.4f), .2f + 4 * w2); decalage += v * dt; Shader.SetGlobalVector(FD, decalage); Shader.SetGlobalVector(FV, v);
            Shader.SetGlobalColor(FC, Color.Lerp(hz, Blanc, .55f) * Mathf.Lerp(.5f, 1.15f, jour)); Shader.SetGlobalVector(FP, new Vector4(qualite * Mathf.Clamp01(chute + .05f), Mathf.Lerp(.35f, .95f, Mathf.Clamp01(jour + .25f)), .036f, .035f));
        }
        /// <summary>Le ciel dessiné par la caméra, et rien d'autre : utile pour les menus et les photos.</summary>
        public static void Abris(IReadOnlyList<Vector4> boites, float hauteur, Vector4 cour) { var a = new Vector4[6]; int n = Mathf.Min(6, boites.Count); for (int i = 0; i < n; i++) a[i] = boites[i]; Shader.SetGlobalVectorArray("_MotelAbris", a); Shader.SetGlobalInt("_MotelAbrisN", n); Shader.SetGlobalVector("_MotelAbrisH", new Vector4(hauteur, 0, 0, 0)); Shader.SetGlobalVector("_MotelCour", cour); }
        public static Vector4 Boite(double x0, double z0, double x1, double z1) => new Vector4(-(float)x1, (float)z0, -(float)x0, (float)z1);
    }

    /// <summary>Choisit à chaque instant les lampes qui éclairent les objets mobiles : les 8 plus proches, chacune enfermée dans sa pièce.</summary>
    public class Lampes
    {
        public class Lampe { public Vector3 p, min, max; public Color c; public float i, portee; public bool ext, feu; public string piece; public float d; }
        const int N = 8; /// <summary>Éclairage d'appoint, toujours retenu (écran titre).</summary>
        public Lampe appoint; readonly List<Lampe> choix = new List<Lampe>(); readonly Vector4[] P = new Vector4[N], C = new Vector4[N], A = new Vector4[N], B = new Vector4[N]; static readonly Color Chaude = Repere.Hex("#ffc27e").linear;
        static readonly int IP = Shader.PropertyToID("_MotelLampeP"), IC = Shader.PropertyToID("_MotelLampeC"), IA = Shader.PropertyToID("_MotelLampeMin"), IB = Shader.PropertyToID("_MotelLampeMax"), IN = Shader.PropertyToID("_MotelLampeN");
        public static Lampe Creer(InfoLampe l, string piece)
        {
            var q = new Lampe { p = Repere.P(l.x, l.y, l.z), i = l.i * (l.ext != 0 ? 2.6f : 2.9f), portee = l.ext != 0 ? 13 : 11, ext = l.ext != 0, feu = l.fire != 0, piece = l.room, c = l.col != null ? Repere.Hex(l.col).linear : Chaude }; double x0 = -400, x1 = 400, z0 = -400, z1 = 400;
            if (l.room != null && Plan.Rooms.TryGetValue(l.room, out var r)) { x0 = r.x0; x1 = r.x1; z0 = r.z0; z1 = r.z1; } else switch (piece) { case "accueil": x0 = -6; x1 = 6; z0 = 4; z1 = 12; break; case "reserve": x0 = -18; x1 = -6; z0 = 4; z1 = 12; break; case "restaurant": x0 = 6; x1 = 18; z0 = 4; z1 = 12; break; case "sauna": x0 = -6; x1 = 6; z0 = -24; z1 = -16; break; case "cour": x0 = -10; x1 = 10; z0 = -16; z1 = 4; break; }
            q.min = new Vector3(-(float)x1, -5, (float)z0); q.max = new Vector3(-(float)x0, l.ext != 0 ? 60 : 3.6f, (float)z1); return q;
        }
        public void Choisir(List<Lampe> toutes, Vector3 cible, Ambiance a)
        {
            choix.Clear(); foreach (var l in toutes) { l.d = (l.p - cible).sqrMagnitude; if (l.d < 40 * 40) choix.Add(l); } choix.Sort((u, v) => u.d.CompareTo(v.d)); if (appoint != null) choix.Insert(0, appoint); int n = Mathf.Min(N, choix.Count);
            for (int i = 0; i < n; i++) { var l = choix[i]; float f = l == appoint ? 1 : l.feu ? a.feu : l.ext ? a.lampesExt : a.lampesInt; P[i] = new Vector4(l.p.x, l.p.y, l.p.z, 1 / (l.portee * l.portee)); C[i] = l.c * (l.i * f); A[i] = l.min; B[i] = l.max; }
            Shader.SetGlobalInt(IN, n); if (n == 0) return; Shader.SetGlobalVectorArray(IP, P); Shader.SetGlobalVectorArray(IC, C); Shader.SetGlobalVectorArray(IA, A); Shader.SetGlobalVectorArray(IB, B);
        }
    }
}
