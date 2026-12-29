using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Motel.Vue
{
    /// <summary>
    /// Étalonnage des couleurs, comme au cinéma : chaque moment (jour polaire, heure dorée, heure bleue, nuit, aurore, blizzard, intérieur) a sa propre image,
    /// et le jeu passe de l'une à l'autre en douceur. L'exposition s'adapte comme l'œil quand on entre ou qu'on sort.
    /// </summary>
    public class Etalonnage
    {
        public struct Vue { public float expo, contraste, saturation, temperature, teinte, balance, halo, seuil, vignette; public Color ombres, lumieres; }
        // exposition, contraste, saturation, température, teinte, ombres, hautes lumières, balance, halo, seuil du halo, vignette
        static Vue V(float ex, float co, float sa, float te, float ti, string om, string lu, float ba, float ha, float se, float vi) => new Vue { expo = ex, contraste = co, saturation = sa, temperature = te, teinte = ti, ombres = Repere.Hex(om), lumieres = Repere.Hex(lu), balance = ba, halo = ha, seuil = se, vignette = vi };
        static readonly Vue
            Jour = V(.05f, 14, 10, -3, 0, "#74808f", "#87837b", 0, .32f, 1.15f, .16f),
            Dore = V(.08f, 14, 14, 12, 3, "#66789a", "#9c876a", 10, .55f, 1.0f, .22f),
            Bleue = V(.25f, 10, 8, -10, 2, "#5f75a4", "#8b8590", 5, .55f, .95f, .24f),
            Nuit = V(.55f, 12, -8, -5, 0, "#687893", "#8f877a", -5, .6f, .9f, .26f),
            Aurore = V(.5f, 12, 4, -5, -4, "#5a7a98", "#7f8c80", -5, .75f, .85f, .26f),
            Blizzard = V(.1f, -4, -24, -6, 0, "#7a838f", "#7f8388", 0, .5f, 1.0f, .2f),
            Piece = V(.3f, 8, -4, -16, -2, "#767d89", "#89847b", 5, .4f, 1.05f, .2f),
            Veillee = V(.3f, 10, -4, -12, -2, "#6e788a", "#8e8475", 8, .55f, 1.0f, .26f);

        readonly ColorAdjustments c; readonly WhiteBalance b; readonly SplitToning s; readonly Bloom h; readonly Vignette g; readonly FilmGrain grain; Vue vue; bool pret; public float Exposition => c ? c.postExposure.value : 0;
        public Etalonnage(Volume v) { if (!v) return; var p = v.profile; T Prendre<T>() where T : VolumeComponent { if (!p.TryGet<T>(out var e)) e = p.Add<T>(true); e.active = true; e.SetAllOverridesTo(true); return e; } c = Prendre<ColorAdjustments>(); b = Prendre<WhiteBalance>(); s = Prendre<SplitToning>(); h = Prendre<Bloom>(); g = Prendre<Vignette>(); grain = Prendre<FilmGrain>(); grain.type.value = FilmGrainLookup.Thin1; }

        static Vue Fondre(Vue a, Vue b, float k)
        {
            if (k <= 0) return a; k = Mathf.Clamp01(k); float M(float x, float y) => x + (y - x) * k; return new Vue { expo = M(a.expo, b.expo), contraste = M(a.contraste, b.contraste), saturation = M(a.saturation, b.saturation), temperature = M(a.temperature, b.temperature), teinte = M(a.teinte, b.teinte), balance = M(a.balance, b.balance), halo = M(a.halo, b.halo), seuil = M(a.seuil, b.seuil), vignette = M(a.vignette, b.vignette), ombres = Color.Lerp(a.ombres, b.ombres, k), lumieres = Color.Lerp(a.lumieres, b.lumieres, k) };
        }
        /// <summary>Mélange des images selon la hauteur du soleil, l'aurore, la neige soulevée et la pièce.</summary>
        public static Vue Choisir(float soleil, float aurore, float poudre, float dedans)
        {
            float S(float a, float b) => Repere.Lisse(a, b, soleil); var v = Fondre(Nuit, Bleue, S(-.2f, -.09f)); v = Fondre(v, Dore, S(-.06f, .03f)); v = Fondre(v, Jour, S(.16f, .36f)); v = Fondre(v, Aurore, aurore * .9f); v = Fondre(v, Blizzard, poudre * (1 - .4f * (1 - S(-.1f, .1f)))); return Fondre(v, Fondre(Veillee, Piece, S(-.05f, .15f)), dedans);
        }
        /// <summary>style : 0 naturel, 1 cinéma, 2 éclatant. dt = 0 : place l'image tout de suite.</summary>
        public void Avancer(float dt, Ambiance a, int style, bool halo)
        {
            if (!c) return; var but = Choisir(a.hauteur, a.aurore, a.PoudreActuelle, a.dedans); vue = pret && dt > 0 ? Fondre(vue, but, Repere.Suivi(1.6f, dt)) : but; pret = true; float k = style == 0 ? .4f : 1; var n = Color.gray;
            c.postExposure.value = vue.expo; c.contrast.value = vue.contraste * k + (style == 2 ? 6 : 0); c.saturation.value = vue.saturation * k + (style == 2 ? 16 : 0); b.temperature.value = vue.temperature * k; b.tint.value = vue.teinte * k; s.shadows.value = Color.Lerp(n, vue.ombres, k); s.highlights.value = Color.Lerp(n, vue.lumieres, k); s.balance.value = vue.balance;
            h.active = halo; h.intensity.value = vue.halo * (style == 0 ? .7f : 1); h.threshold.value = vue.seuil; g.intensity.value = vue.vignette * (style == 1 ? 1 : .6f); grain.active = style == 1 && halo; grain.intensity.value = .16f; grain.response.value = .8f;
        }
    }
}
