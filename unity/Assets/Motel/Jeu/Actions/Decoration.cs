using System;
using System.Collections.Generic;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Mode décoration : vue de dessus, meuble déplacé au doigt, aperçu vert ou rouge, rotation, annulation, vente.</summary>
    public class Decoration
    {
        class Choix { public string k; public double x, z; public int r; public bool neuf; public FurnItem source; }
        public class Zone { public string nom; public double x0, z0, x1, z1; }
        static readonly Dictionary<string, Zone> Zones = new Dictionary<string, Zone> { ["cour"] = new Zone { nom = "Cour", x0 = -9.8, z0 = -15.8, x1 = 9.8, z1 = 3.8 }, ["accueil"] = new Zone { nom = "Réception", x0 = -5.8, z0 = 4.2, x1 = 5.8, z1 = 11.8 }, ["abords"] = new Zone { nom = "Abords", x0 = -24, z0 = 12.6, x1 = 40, z1 = 35 } };
        readonly Partie P; Choix sel; MeshRenderer apercu; readonly MaterialPropertyBlock bloc = new MaterialPropertyBlock(); List<Box> base_; public bool active; public string id, probleme; public double cx, cz; double zoom, dx, dz; bool tire, glisse; Vector2 avant; int doigt = -1; MeshRenderer cadre;
        Etat S => P.G.S; bool Chambre => Plan.Rooms.ContainsKey(id); public bool EnMain => sel != null; public string Meuble => sel?.k; public bool Neuf => sel != null && sel.neuf;
        public Decoration(Partie p) { P = p; }

        /// <summary>Quelle zone peut-on décorer ici ?</summary>
        public string Ou(double x, double z) { foreach (var k in Plan.RoomIds) { var r = Plan.Rooms[k]; if (S.rooms[k].open && r.Contains(x, z)) return k; } foreach (var a in Zones) if (x > a.Value.x0 && x < a.Value.x1 && z > a.Value.z0 && z < a.Value.z1) return a.Key; return null; }
        public string Nom(string i) => Zones.TryGetValue(i, out var a) ? a.nom : P.G.Label(i);
        Zone Rect() { if (!Chambre) return Zones[id]; var r = Plan.Rooms[id]; return new Zone { x0 = r.x0 + .17, x1 = r.x1 - .17, z0 = r.z0 + .17, z1 = r.z1 - .17 }; }
        List<FurnItem> Liste => Chambre ? S.rooms[id].furn : S.furn;

        public void Entrer(string i)
        {
            id = i; active = true; P.motel.forcee = i == "abords" ? null : i; P.motel.toit.SetActive(false); P.motel.SansAttendre(); P.entrees.Relacher(); P.entrees.capture = Doigt; var r = Rect(); cx = Chambre ? (r.x0 + r.x1) / 2 : U.Clamp(P.adam.x, r.x0, r.x1); cz = Chambre ? (r.z0 + r.z1) / 2 : U.Clamp(P.adam.z, r.z0, r.z1); zoom = Chambre ? Math.Max(r.x1 - r.x0, r.z1 - r.z0) : 12; P.adam.corps.o.SetActive(false); sel = null; P.ui.Mode("deco");
        }
        public void Sortir() { Annuler(); active = false; P.motel.forcee = null; P.motel.toit.SetActive(true); P.motel.SansAttendre(); P.entrees.capture = null; P.entrees.Relacher(); P.adam.corps.o.SetActive(true); P.ui.Mode("pied"); }
        public void Cadrer() { var c = P.cam; float h = (float)zoom * (c.aspect > 1 ? 1.08f : 1.45f) + 2; var p = Repere.P(cx, h, cz + h * .34); c.transform.position = p; c.transform.rotation = Quaternion.LookRotation(Repere.P(cx, 0, cz + (c.aspect > 1 ? .3 : 1.2)) - p); }

        public void Prendre(string k) { Annuler(); var r = Rect(); sel = new Choix { k = k, x = Chambre ? (r.x0 + r.x1) / 2 : cx, z = Chambre ? (r.z0 + r.z1) / 2 : cz, neuf = true }; Fantome(); }
        void Fantome() { Cacher(); if (sel != null) { apercu = P.F.Objet(P.F.C.meubles, sel.k, P.racine, true); cadre = P.F.OmbreDouce(apercu.transform, 1, 1, false); cadre.sharedMaterial = P.F.C.lampe; var d = Db.Furn[sel.k]; cadre.transform.localScale = new Vector3((float)d.w + .16f, 1, (float)d.d + .16f); cadre.transform.localPosition = new Vector3(0, .02f, 0); Deplacer(sel.x, sel.z); } P.ui.Deco(); }
        void Cacher() { if (!apercu) return; apercu.gameObject.SetActive(false); Repere.Detruire(apercu.gameObject); apercu = null; cadre = null; }
        static double Pas(double v) => Math.Round(v * 10) / 10;
        void Deplacer(double x, double z)
        {
            var r = Rect(); var d = Db.Furn[sel.k]; bool t = sel.r % 2 != 0; double w = (t ? d.d : d.w) / 2, h = (t ? d.w : d.d) / 2; sel.x = Math.Min(r.x1 - w, Math.Max(r.x0 + w, Pas(x))); sel.z = Math.Min(r.z1 - h, Math.Max(r.z0 + h, Pas(z))); apercu.transform.localPosition = Repere.P(sel.x, .03, sel.z); apercu.transform.localRotation = Repere.R(sel.r * Math.PI / 2);
            probleme = Pourquoi(); Fabrique.Couleur(cadre, probleme == null ? Repere.Hex("#3fd07a") : Repere.Hex("#ff4a35"), bloc); P.ui.EtatDeco(probleme);
        }
        /// <summary>null si le meuble peut rester ici, sinon la raison du refus.</summary>
        string Pourquoi()
        {
            var d = Db.Furn[sel.k]; if (sel.neuf && S.money < d.price) return "Fonds insuffisants"; if (!d.block) return null; var b = Plan.FurnBox(new FurnItem { k = sel.k, x = sel.x, z = sel.z, r = sel.r }); base_ ??= Plan.Colliders(S);
            foreach (var c in base_) { double m = c.door != null ? .75 : -.02; if (b.x1 > c.x0 - m && b.x0 < c.x1 + m && b.z1 > c.z0 - m && b.z0 < c.z1 + m) return c.door != null ? "Laisse la porte libre" : "Emplacement occupé"; }
            if (Chambre) { var i = Plan.Rooms[id].inside; if (U.Hypot(Math.Max(Math.Max(b.x0 - i.x, 0), i.x - b.x1), Math.Max(Math.Max(b.z0 - i.z, 0), i.z - b.z1)) < .45) return "Laisse l’entrée libre"; } return null;
        }
        public void Tourner() { if (sel == null) return; sel.r = (sel.r + 1) % 4; Deplacer(sel.x, sel.z); P.sons.Jouer("clic"); }
        public void Valider() { if (sel == null || probleme != null) return; var d = Db.Furn[sel.k]; if (sel.neuf) P.G.Pay(-d.price, "Mobilier", d.name); Liste.Add(new FurnItem { k = sel.k, x = Math.Round(sel.x, 2), z = Math.Round(sel.z, 2), r = sel.r }); Finir(); P.sons.Jouer("pose"); P.Vibrer(1); }
        void Finir() { sel = null; Cacher(); Refaire(); P.ui.Deco(); }
        void Refaire() { base_ = null; P.G.Relayout(); if (Chambre) P.motel.Refaire(id); else P.motel.Communs(); }
        public void Annuler() { if (sel == null) return; if (sel.source != null) Liste.Add(sel.source); Finir(); }
        public void Vendre() { if (sel == null) return; if (!sel.neuf) { var d = Db.Furn[sel.k]; P.G.Pay(d.price * .5, "Mobilier", "Vente : " + d.name); } Finir(); }

        bool Toucher(Vector2 e, out double x, out double z) { x = z = 0; var r = P.cam.ScreenPointToRay(e); if (Mathf.Abs(r.direction.y) < 1e-4f) return false; float t = (.03f - r.origin.y) / r.direction.y; if (t < 0) return false; var p = r.GetPoint(t); x = -p.x; z = p.z; return true; }
        void Doigt(int i, Phase f, Vector2 e)
        {
            if (f == Phase.Debut) { if (doigt >= 0) return; doigt = i; avant = e; if (!Toucher(e, out var x, out var z)) return; if (sel != null) { dx = sel.x - x; dz = sel.z - z; if (U.Hypot(dx, dz) >= Math.Max(1.1, Db.Furn[sel.k].w)) dx = dz = 0; tire = true; } else Saisir(x, z); return; } if (i != doigt) return;
            if (f == Phase.Fin) { doigt = -1; tire = glisse = false; return; } if (sel != null && tire) { if (Toucher(e, out var x, out var z)) Deplacer(x + dx, z + dz); } else if (glisse && !Chambre) { double k = zoom / 420 / Entrees.Echelle; var r = Rect(); cx = U.Clamp(cx - (e.x - avant.x) * k, r.x0, r.x1); cz = U.Clamp(cz + (e.y - avant.y) * k, r.z0, r.z1); avant = e; }
        }
        void Saisir(double x, double z)
        {
            FurnItem b = null; double m = 9; foreach (var f in Liste) { var q = Plan.FurnBox(f); double d = U.Hypot(x - f.x, z - f.z) + (Db.Furn[f.k].rug ? 2 : 0); if (x > q.x0 - .15 && x < q.x1 + .15 && z > q.z0 - .15 && z < q.z1 + .15 && d < m) { m = d; b = f; } } if (b == null) { glisse = true; return; }
            Liste.Remove(b); Refaire(); sel = new Choix { k = b.k, x = b.x, z = b.z, r = b.r, source = b }; dx = b.x - x; dz = b.z - z; tire = true; Fantome(); P.sons.Jouer("clic");
        }
    }
}
