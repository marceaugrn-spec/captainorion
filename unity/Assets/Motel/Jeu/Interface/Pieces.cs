using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Motel.Vue
{
    /// <summary>Bouton de jeu traité directement au contact du doigt : pas d'attente, et plusieurs à la fois.</summary>
    public class Touche : VisualElement { public Action appui, relache; public Touche() { pickingMode = PickingMode.Position; } }

    /// <summary>Petites briques d'interface communes à tous les écrans.</summary>
    public static class UIx
    {
        public static Font texte, gras, titre; public static Action clic;
        public static T Classe<T>(this T e, string classes) where T : VisualElement { if (!string.IsNullOrEmpty(classes)) foreach (var c in classes.Split(' ')) if (c != "") e.AddToClassList(c); return e; }
        public static T Avec<T>(this T e, params object[] enfants) where T : VisualElement { Mettre(e, enfants); return e; }
        static void Mettre(VisualElement e, IEnumerable l) { foreach (var x in l) { if (x == null) continue; if (x is VisualElement v) e.Add(v); else if (x is string s) e.Add(T(s)); else if (x is IEnumerable q) Mettre(e, q); } }
        public static VisualElement B(string classes, params object[] enfants) { var e = new VisualElement { pickingMode = PickingMode.Ignore }.Classe(classes); Mettre(e, enfants); return e; }
        public static Label T(string t, string classes = null) { var l = new Label(t) { pickingMode = PickingMode.Ignore, enableRichText = false }; l.ClearClassList(); return l.Classe(classes); }
        /// <summary>Texte en gras (police dédiée).</summary>
        public static Label G(string t, string classes = null) { var l = T(t, classes); if (gras) l.style.unityFontDefinition = FontDefinition.FromFont(gras); return l; }
        public static Label Titre(string t, string classes = null) { var l = T(t, classes); if (titre) l.style.unityFontDefinition = FontDefinition.FromFont(titre); return l; }
        public static Label H3(string t) => G(t, "h3"); public static Label Note(string t) => T(t, "note"); public static VisualElement Carte(params object[] l) => B("carte", l);

        public static Button Bouton(string t, Action f, string classes = "cta", string icone = null, bool actif = true)
        {
            var b = new Button { text = "" }; b.ClearClassList(); b.Classe("bt " + classes); b.clicked += () => { clic?.Invoke(); f(); }; if (icone != null) b.Add(new Icone(icone, 20)); if (t != null) b.Add(G(t, "bt-t")); b.SetEnabled(actif); return b;
        }
        /// <summary>Bouton au contenu libre.</summary>
        public static Button Zone(string classes, Action f, params object[] enfants) { var b = Bouton(null, f, classes); Mettre(b, enfants); return b; }
        public static VisualElement Ligne(object a, object b, string classes = null)
        {
            var g = a is string s ? T(s, "l-g") : (VisualElement)a; var d = b is string u ? G(u, "l-d") : (VisualElement)b; g?.AddToClassList("l-g"); return B("ligne " + classes, g, d);
        }
        /// <summary>Libellé avec une précision en petit dessous.</summary>
        public static VisualElement Double(string t, string petit, bool fort = false) => B("double", fort ? G(t) : T(t), T(petit, "petit"));
        public static VisualElement Barre(double v, string classes = "") { var i = B("barre-i"); i.style.width = Length.Percent(Mathf.Clamp01((float)v) * 100); return B("barre " + classes, i); }
        public static VisualElement Pas(double v, Func<double, string> texte, Action<double> regle, double d, double min, double max)
        {
            var t = G(texte(v), "pas-t"); void Va(int s) { v = Math.Max(min, Math.Min(max, v + s * d)); t.text = texte(v); regle(v); } return B("pas", Zone("pas-b", () => Va(-1), new Icone("minus", 18)), t, Zone("pas-b", () => Va(1), new Icone("plus", 18)));
        }
        public static VisualElement Bascule(bool on, string t, Action<bool> regle) { var i = B("bas-i", B("bas-p")); Button b = null; b = Zone("bascule", () => { on = !on; b.EnableInClassList("on", on); regle(on); }, T(t, "l-g"), i); b.EnableInClassList("on", on); return b; }
        public static VisualElement Segments<TV>(TV v, Action<TV> regle, params (TV v, string t)[] l) { var o = B("segs"); foreach (var q in l) { Button b = null; b = Bouton(q.t, () => { foreach (var e in o.Children()) e.EnableInClassList("on", e == b); regle(q.v); }, "seg"); b.EnableInClassList("on", EqualityComparer<TV>.Default.Equals(v, q.v)); o.Add(b); } return o; }
        public static VisualElement Glissiere(string t, float v, float a, float b, Action<float> regle) { var s = new Slider(a, b) { value = v }; s.RegisterValueChangedCallback(e => regle(e.newValue)); s.AddToClassList("gliss"); return Ligne(t, s); }
        public static VisualElement Boutons(params object[] l) => B("btns", l);
        public static string Kr(double n) => U.Nb(n) + "\u202fkr"; public static string Virg(double n, string f = "0.0") => n.ToString(f, U.Fr);
    }

    /// <summary>Note de 0 à 5 étoiles, au dixième près.</summary>
    public class Etoiles : VisualElement
    {
        double note; readonly float t; static readonly Vector2[] E = Forme(); public double Note { set { if (Math.Abs(note - value) < .02) return; note = value; MarkDirtyRepaint(); } }
        public Etoiles(double n, float taille = 13) { note = n; t = taille; pickingMode = PickingMode.Ignore; style.width = (taille + 1) * 5; style.height = taille; style.flexShrink = 0; generateVisualContent += Dessiner; }
        static Vector2[] Forme() { var o = new Vector2[10]; for (int i = 0; i < 10; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 5, r = i % 2 == 0 ? .5f : .215f; o[i] = new Vector2(.5f + Mathf.Cos(a) * r, .53f + Mathf.Sin(a) * r); } return o; }
        void Dessiner(MeshGenerationContext c) { var p = c.painter2D; for (int i = 0; i < 5; i++) { Une(p, i, 1, new Color(.56f, .64f, .71f, .48f)); float f = Mathf.Clamp01((float)note - i); if (f > .03f) Une(p, i, f, new Color(.94f, .69f, .29f)); } }
        void Une(Painter2D p, int i, float coupe, Color col)
        {
            p.fillColor = col; p.BeginPath(); bool debut = true; void Pt(Vector2 q) { q = new Vector2(i * (t + 1) + q.x * t, q.y * t); if (debut) p.MoveTo(q); else p.LineTo(q); debut = false; }
            for (int k = 0; k < 10; k++) { Vector2 a = E[k], b = E[(k + 1) % 10]; bool ia = a.x <= coupe, ib = b.x <= coupe; if (ia) Pt(a); if (ia != ib) Pt(Vector2.Lerp(a, b, (coupe - a.x) / (b.x - a.x))); } p.ClosePath(); p.Fill();
        }
    }
}
