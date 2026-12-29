using System;
using System.Collections.Generic;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>Une porte : s'ouvre au doigt pour Adam, toute seule pour les clients et les employés.</summary>
    public class Porte { public DoorPlan plan; public GameObject o, planches; public readonly List<(Transform t, float s)> battants = new List<(Transform, float)>(); public bool ouverte, absente; public float a, tenue; public string id => plan.id; public double x => plan.x; public double z => plan.z; }

    /// <summary>Le motel : bâtiments construits ou non, chambres, saleté, meubles, portes et voyants. N'affiche que ce qui peut se voir.</summary>
    public class VueMotel
    {
        class Piece { public string nom; public GameObject o; public Func<bool> la; public Func<bool> vue; public readonly List<Lampes.Lampe> lampes = new List<Lampes.Lampe>(); }
        class VueChambre { public string id; public GameObject o, meubles; public MeshRenderer corps, voyant, etat; public Material sol, mur; public readonly Dictionary<string, GameObject> sale = new Dictionary<string, GameObject>(); public readonly List<Lampes.Lampe> lampes = new List<Lampes.Lampe>(); public bool vue = true; public float lampe = -1; }

        readonly Jeu G; readonly Fabrique F; readonly Transform racine; readonly List<Piece> pieces = new List<Piece>(); readonly Dictionary<string, VueChambre> chambres = new Dictionary<string, VueChambre>(); readonly MaterialPropertyBlock bloc = new MaterialPropertyBlock(); readonly List<Lampes.Lampe> actives = new List<Lampes.Lampe>();
        public readonly Dictionary<string, Porte> portes = new Dictionary<string, Porte>(); public GameObject communs, toit; Transform rotor; public string forcee; public Action<Porte, bool> bruit; double px, pz; float attente; readonly Foret foret; readonly int sapinsFixes; Light lumiere;
        static readonly Color Vert = Repere.Hex("#4fe08a"), Rouge = Repere.Hex("#ff4a35");

        public VueMotel(Jeu g, Fabrique f, Transform parent, Foret foret, int sapinsFixes)
        {
            G = g; F = f; racine = f.Vide("Motel", parent).transform; this.foret = foret; this.sapinsFixes = sapinsFixes; var S = g.S;
            bool Dedans() => Plan.InMotel(px, pz); bool Pres() => Dedans() || pz > 12 && pz < 32 && Math.Abs(px) < 24; bool Dehors(double d) => U.Hypot(px, pz + 6) < d;
            Bat("coque", null, null); toit = Bat("toit", null, null).o; Bat("cour", null, () => Dehors(60)); Bat("accueil", null, Pres); Bat("reserve", null, Pres); Bat("restaurant", "restaurant", Pres); Bat("sauna", "sauna", Dedans); Bat("dehors", null, null);
            foreach (var k in new[] { "nordique", "garage", "groupe", "eolienne" }) Bat(k, k, null); rotor = Bat("rotor", "eolienne", null).o.transform; { var p = f.C.motel.Info("rotor").pos; rotor.GetChild(0).localPosition = new Vector3(p[0], p[1], p[2]); }
            Bat("bouchon_resto", "restaurant", null, true); Bat("bouchon_resto2", "restaurant", null, true); Bat("bouchon_sauna", "sauna", null, true); foreach (var id in new[] { "C1", "C2", "C3", "C4" }) Bat("chalet_" + id, id, null);
            foreach (var id in Plan.RoomIds) Chambre(id); Portes(); communs = f.Vide("Mobilier commun", racine); Construire();
        }
        Piece Bat(string nom, string req, Func<bool> vue, bool inverse = false)
        {
            var o = F.Vide(nom, racine); F.Objet(F.C.motel, nom, o.transform); var i = F.C.motel.Info(nom); F.Accessoires(i, o.transform); var p = new Piece { nom = nom, o = o, vue = vue, la = req == null ? (Func<bool>)null : () => G.S.Built(req) != inverse }; if (i != null && i.lampes != null) foreach (var l in i.lampes) p.lampes.Add(Lampes.Creer(l, nom)); pieces.Add(p); return p;
        }

        // ---------- chambres ----------
        void Chambre(string id)
        {
            var v = chambres[id] = new VueChambre { id = id, o = F.Vide("chambre " + id, racine) }; v.corps = F.Objet(F.C.motel, "chambre_" + id, v.o.transform); var g = F.C.motel["chambre_" + id].groupes; var l = v.corps.sharedMaterials;
            v.sol = new Material(F.C.decor) { name = "sol " + id }; v.mur = new Material(F.C.decor) { name = "mur " + id }; for (int i = 0; i < g.Length; i++) { if (g[i] == "sol") l[i] = v.sol; else if (g[i] == "mur") l[i] = v.mur; } v.corps.sharedMaterials = l;
            var inf = F.C.motel.Info("chambre_" + id); if (inf.reperes != null && inf.reperes.TryGetValue("voyant_" + id, out var q)) v.voyant = F.Perle(v.o.transform, Repere.P(q[0], q[1], q[2]), .03f); if (inf.lampes != null) foreach (var a in inf.lampes) v.lampes.Add(Lampes.Creer(a, "chambre"));
            foreach (var k in new[] { "trash", "bed", "floor", "dust", "toilet", "shower", "sink", "plumb" }) { var r = F.Objet(F.C.motel, $"sale_{id}_{k}", v.o.transform, false, false); if (r) v.sale[k] = r.gameObject; } v.meubles = F.Vide("meubles", v.o.transform);
        }
        /// <summary>Refait les meubles, le sol et les murs d'une chambre.</summary>
        public void Refaire(string id)
        {
            var v = chambres[id]; var r = G.S.rooms[id]; Vider(v.meubles.transform); foreach (var f in r.furn) F.Meuble(f, v.meubles.transform);
            Finition(v.sol, r.floor, null); Finition(v.mur, r.wall == "lambris" ? "bardage" : "platre", Db.Walls[r.wall].col); Salete(id); v.lampe = -1;
        }
        void Finition(Material m, string couche, string col) { var c = F.C; m.SetFloat("_Couche", c.Couche(couche)); var t = Color.white; if (col != null) { var l = Repere.Hex(col).linear; var y = c.Moyenne(couche); t = new Color(l.r / Mathf.Max(.02f, y.x), l.g / Mathf.Max(.02f, y.y), l.b / Mathf.Max(.02f, y.z)); } m.SetColor("_Teinte", t); }
        public void Salete(string id)
        {
            var v = chambres[id]; var r = G.S.rooms[id]; foreach (var k in v.sale) { bool s = k.Key == "plumb" ? !r.plumb : r.d.TryGetValue(k.Key, out var d) && d > .02; if (k.Value.activeSelf != s) k.Value.SetActive(s); } if (v.voyant) Fabrique.Couleur(v.voyant, r.radOk ? Vert : Rouge, bloc);
        }
        public void Communs() { Vider(communs.transform); foreach (var f in G.S.furn) F.Meuble(f, communs.transform); }
        static void Vider(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var o = t.GetChild(i).gameObject; o.SetActive(false); o.transform.SetParent(null); Repere.Detruire(o); } }
        public Material[] MateriauxSolMur(string id) => new[] { chambres[id].sol, chambres[id].mur };

        /// <summary>À appeler quand un chantier se termine : montre les nouveaux bâtiments et met à jour les abris.</summary>
        public void Construire()
        {
            var S = G.S; foreach (var p in pieces) if (p.la != null) p.o.SetActive(p.la()); foreach (var id in Plan.RoomIds) Refaire(id); Communs(); foreach (var p in portes.Values) if (p.plan.room != null && Plan.Rooms[p.plan.room].type == "chalet") { p.absente = !S.Built(Plan.Rooms[p.plan.room].req); p.o.SetActive(!p.absente); }
            var b = new List<Vector4> { Ambiance.Boite(-18, -24, 18, 12) }; foreach (var id in new[] { "C1", "C2", "C3", "C4" }) if (S.Built(id)) { var r = Plan.Rooms[id]; b.Add(Ambiance.Boite(r.x0, r.z0, r.x1, r.z1)); } if (S.Built("garage")) b.Add(Ambiance.Boite(-43, 14.6, -29, 25.4)); Ambiance.Abris(b, 3.5f, Ambiance.Boite(-7.6, -13.6, 7.6, 1.6));
            foret.Garder(sapinsFixes); foreach (var p in pieces) if (p.la == null || p.la()) { var i = F.C.motel.Info(p.nom); if (i != null && i.sapins != null) foreach (var s in i.sapins) foret.Ajouter(s); } attente = 0;
        }

        // ---------- portes ----------
        void Portes()
        {
            foreach (var d in Plan.Doors.Values)
            {
                var p = portes[d.id] = new Porte { plan = d, o = F.Vide("porte " + d.id, racine) }; bool dbl = d.id == "main", ch = d.room != null && Plan.Rooms[d.room].type == "chalet"; p.o.transform.localPosition = Repere.P(d.x, 0, d.z); p.o.transform.localRotation = Repere.R(d.alongX ? 0 : Mathf.PI / 2);
                foreach (float s in dbl ? new[] { -1f, 1f } : new[] { -1f }) { var r = F.Objet(F.C.motel, dbl ? (s < 0 ? "porte_entree_g" : "porte_entree_d") : ch ? "porte_chalet" : d.room != null ? "porte_chambre" : d.w > 1.2 ? "porte_large" : "porte_service", p.o.transform, true); if (!r) continue; r.transform.localPosition = Repere.P(s * d.w / 2, .02, 0); p.battants.Add((r.transform, s)); F.instances.Suivre(r); }
                if (dbl) { p.ouverte = true; p.a = 1; } if (d.room == null) continue;
                var c = Plan.Rooms[d.room]; double e = ch ? .3 : .19; var q = c.At(-e, c.doorV + .85); double ry = c.Dir(-1, 0) * Math.PI / 2; var pl = F.Enseigne(d.room, .36f, .22f, racine, Repere.P(q.x, 1.75, q.z), Repere.R(ry), .12f); pl.transform.SetParent(p.o.transform, true); var et = F.Perle(racine, Repere.P(q.x, 1.54, q.z), .045f); et.transform.SetParent(p.o.transform, true); chambres[d.room].etat = et;
                var g = c.At(-.2, c.doorV); var b = F.Objet(F.C.motel, "planches_porte", racine, true); if (b) { b.transform.localPosition = Repere.P(g.x, 0, g.z); b.transform.localRotation = Repere.R(ry); b.transform.SetParent(p.o.transform, true); F.instances.Suivre(b); p.planches = b.gameObject; }
            }
        }
        static Color Etat(string s) { switch (s) { case "libre": return Vert; case "reservee": return Repere.Hex("#5aa9ff"); case "occupee": return Repere.Hex("#e2553d"); case "sale": return Repere.Hex("#f0a830"); case "nettoyage": return Repere.Hex("#e8e04f"); case "panne": return Repere.Hex("#c04fe0"); default: return Repere.Hex("#555555"); } }

        /// <summary>x, z : ce que regarde le joueur. marcheurs : tous ceux qui peuvent pousser une porte.</summary>
        public void Avancer(float dt, double x, double z, List<Walker> marcheurs, double ax, double az)
        {
            px = x; pz = z; var S = G.S; if (rotor.gameObject.activeSelf) rotor.GetChild(0).Rotate(0, 0, dt * (.4f + (float)G.WindPower() * .32f) * Mathf.Rad2Deg, Space.Self);
            foreach (var p in portes.Values)
            {
                bool pres = false; if (U.Hypot(x - p.x, z - p.z) < 45) { if (Math.Abs(ax - p.x) < 1.35 && Math.Abs(az - p.z) < 1.35) pres = true; else foreach (var w in marcheurs) if (Math.Abs(w.x - p.x) < 1.35 && Math.Abs(w.z - p.z) < 1.35) { pres = true; break; } }
                p.tenue = pres ? .8f : Mathf.Max(0, p.tenue - dt); float but = p.ouverte || p.tenue > 0 ? 1 : 0; if (p.a == but) continue; float o = p.a; p.a = Mathf.MoveTowards(p.a, but, dt * 3.2f); if (!p.absente && (o == 0 || p.a == 0)) bruit?.Invoke(p, o == 0); Battre(p);
            }
            if ((attente -= dt) > 0) return; attente = .12f;
            foreach (var p in pieces) if (p.vue != null) { bool v = (p.la == null || p.la()) && (p.vue() || forcee == "cour" || forcee == "accueil"); if (p.o.activeSelf != v) p.o.SetActive(v); }
            foreach (var v in chambres.Values)
            {
                var r = Plan.Rooms[v.id]; var s = S.rooms[v.id]; double dx = Math.Max(Math.Max(r.x0 - x, 0), x - r.x1), dz = Math.Max(Math.Max(r.z0 - z, 0), z - r.z1), d = U.Hypot(dx, dz); var p = portes["r" + v.id]; bool vu = s.open && (d < .3 || p.a > .01f && d < (r.type == "chalet" ? 26 : 16)) || forcee == v.id; if (vu != v.vue) v.o.SetActive(v.vue = vu);
                if (p.planches) { bool b = !p.absente && !s.open; if (p.planches.activeSelf != b) p.planches.SetActive(b); } if (v.etat && !p.absente) Fabrique.Couleur(v.etat, Etat(G.Status(v.id)), bloc);
                float l = s.light || forcee == v.id ? 1 : r.type == "chalet" && s.rad && s.radOk ? .35f : .03f; if (vu && Mathf.Abs(l - v.lampe) > .01f) { v.lampe = l; bloc.Clear(); bloc.SetFloat("_Lampe", l); v.corps.SetPropertyBlock(bloc); foreach (var k in v.sale.Values) k.GetComponent<Renderer>().SetPropertyBlock(bloc); }
            }
        }
        public static void Battre(Porte p) { float e = p.a * p.a * (3 - 2 * p.a); foreach (var (t, s) in p.battants) t.localRotation = Quaternion.Euler(0, s * e * 94.5f, 0); }
        /// <summary>Murs de la pièce où l'on se trouve, pour y caler les reflets. Null dehors et sous les galeries.</summary>
        public static (string cle, double x0, double z0, double x1, double z1)? PieceDe(Etat S, double x, double z)
        {
            var c = Plan.ChaletAt(S, x, z); if (c != null) return (c.id, c.x0, c.z0, c.x1, c.z1); if (!Plan.InMotel(x, z)) return null; foreach (var r in Plan.Rooms.Values) if (r.type != "chalet" && r.Contains(x, z)) return (r.id, r.x0, r.z0, r.x1, r.z1);
            if (z > 4) return x < -6 ? ("reserve", -18, 4, -6, 12) : x > 6 ? ("restaurant", 6, 4, 18, 12) : ("accueil", -6, 4, 6, 12); if (z < -16 && Math.Abs(x) < 6) return ("sauna", -6, -24, 6, -16); return null;
        }
        public void SansAttendre() => attente = 0;

        public List<Lampes.Lampe> LampesActives(List<Lampes.Lampe> ailleurs)
        {
            actives.Clear(); actives.AddRange(ailleurs); foreach (var p in pieces) if (p.lampes.Count > 0 && (p.la == null || p.la())) actives.AddRange(p.lampes);
            foreach (var v in chambres.Values) if (v.vue) { var s = G.S.rooms[v.id]; foreach (var l in v.lampes) if (l.feu ? s.rad && s.radOk : s.light || forcee == v.id) actives.Add(l); } return actives;
        }
        /// <summary>Emplacement du portrait d'Adam à la réception.</summary>
        public (Vector3 p, Quaternion q)? Portrait() { var i = F.C.motel.Info("accueil"); return i != null && i.reperes != null && i.reperes.TryGetValue("portrait", out var p) ? (Repere.P(p[0], p[1], p[2]), Repere.R(p[3])) : ((Vector3, Quaternion)?)null; }
    }
}
