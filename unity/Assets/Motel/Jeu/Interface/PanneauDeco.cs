using UnityEngine.UIElements;
using static Motel.Vue.UIx;

namespace Motel.Vue
{
    /// <summary>Barre du mode décoration : catalogue, tourner, valider, annuler, vendre.</summary>
    public class PanneauDeco
    {
        readonly Partie P; public readonly VisualElement ecran = B("deco"); string cat = "Lits"; Label message; Button ok; float defile; public PanneauDeco(Partie p) { P = p; ecran.style.display = DisplayStyle.None; }
        static VisualElement Solide(VisualElement e) { e.pickingMode = PickingMode.Position; return e; }
        public void Dessiner()
        {
            var D = P.deco; bool on = D != null && D.active; ecran.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; ecran.Clear(); message = null; ok = null; if (!on) return; ecran.Add(B("deco-haut", B("plaque ligne-p", G("Décoration : " + D.Nom(D.id)), T(Kr(P.G.S.money), "deco-kr")), Bouton("Terminer", D.Sortir)));
            if (D.EnMain)
            {
                var f = Db.Furn[D.Meuble]; message = G("", "refus"); ok = Bouton(D.Neuf ? $"Poser ({Kr(f.price)})" : "Poser ici", D.Valider, "cta", "ok"); ecran.Add(Solide(B("deco-bas", B("deco-info", G(f.name), T($"Confort +{f.c.ToString("0.#", U.Fr)} · qualité {f.q}/3 · {f.w.ToString("0.#", U.Fr)} × {f.d.ToString("0.#", U.Fr)} m", "petit"), message), B("btns", Bouton(null, D.Tourner, "carre", "turn"), D.Neuf ? null : Bouton(Kr(f.price * .5), D.Vendre, "fantome", "trash"), Bouton(null, D.Annuler, "carre", "x"), ok)))); Etat(D.probleme);
            }
            else
            {
                var onglets = new ScrollView(ScrollViewMode.Horizontal).Classe("rangee"); var objets = new ScrollView(ScrollViewMode.Horizontal).Classe("rangee"); foreach (var s in new[] { onglets, objets }) { s.horizontalScrollerVisibility = s.verticalScrollerVisibility = ScrollerVisibility.Hidden; }
                foreach (var c in Db.FurnCats) onglets.Add(Bouton(c, () => { cat = c; defile = onglets.scrollOffset.x; Dessiner(); }, "onglet" + (c == cat ? " on" : ""))); onglets.schedule.Execute(() => onglets.scrollOffset = new UnityEngine.Vector2(defile, 0)).StartingIn(30); foreach (var f in Db.Furn.Values) if (f.cat == cat) { var b = Zone("objet", () => D.Prendre(f.k), G(f.name), T(Kr(f.price)), T("Confort +" + f.c.ToString("0.#", U.Fr), "petit")); b.SetEnabled(P.G.S.money >= f.price); objets.Add(b); }
                ecran.Add(Solide(B("deco-bas catalogue", onglets, objets, Note("Touche un meuble en place pour le déplacer. Glisse à côté pour bouger la vue."))));
            }
        }
        public void Etat(string raison) { if (ok == null) return; ok.SetEnabled(raison == null); message.text = raison ?? ""; }
    }
}
