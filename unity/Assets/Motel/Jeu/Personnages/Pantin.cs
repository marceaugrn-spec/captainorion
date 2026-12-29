using System;
using UnityEngine;

namespace Motel.Vue
{
    public enum Pose { Debout, Assis, Conduit, Dort, Accroupi, Porte, Travaille, Pelle, Salue, Hanches, Comptoir, Peche, Photo }

    /// <summary>
    /// Personnage articulé (12 os et deux paupières) animé par calcul : marche, course, gestes. Rien n'est joué hors champ,
    /// les personnages éloignés sont animés moins souvent et portent un modèle allégé.
    /// </summary>
    public class Pantin
    {
        public const int Racine = 0, Bassin = 1, Buste = 2, Tete = 3, BrasG = 4, AvantBrasG = 5, BrasD = 6, AvantBrasD = 7, CuisseG = 8, TibiaG = 9, CuisseD = 10, TibiaD = 11;
        public readonly GameObject o; public readonly SkinnedMeshRenderer peau; public readonly Transform[] os; readonly Vector3[] rot = new Vector3[12], cils; readonly Transform[] globes; readonly Mesh pres, loin; readonly float seuil; bool detail = true; readonly MeshRenderer ombre; readonly System.Random rnd = new System.Random();
        public float phase, temps; public bool fixe; public static Vector3? Oeil; float couche, clin = 2, K, bassinY = .94f; MeshRenderer tenu; string cleTenu; readonly Fabrique F;

        public Pantin(Fabrique f, string modele, Transform parent, float echelle = 0)
        {
            F = f; var lot = f.C.humains; var m = lot[modele]; o = f.Vide(modele, parent); var pos = lot.Infos.os; os = new Transform[pos.Length]; for (int i = 0; i < os.Length; i++) { var t = new GameObject("os" + i).transform; int p = (int)pos[i][3]; t.SetParent(p < 0 ? o.transform : os[p], false); var a = Repere.P(pos[i][0], pos[i][1], pos[i][2]); if (p >= 0) a -= Repere.P(pos[p][0], pos[p][1], pos[p][2]); t.localPosition = a; os[i] = t; }
            var c = f.Vide("corps", o.transform); peau = c.AddComponent<SkinnedMeshRenderer>(); peau.sharedMesh = pres = m.mesh; loin = lot[modele + "_1"]?.mesh; seuil = modele == "adam" ? 2.9f : 4.2f; peau.bones = os; peau.rootBone = os[Bassin]; peau.quality = SkinQuality.Bone4; peau.updateWhenOffscreen = false; peau.localBounds = new Bounds(Vector3.zero, new Vector3(2.4f, 2.6f, 2.4f)); peau.skinnedMotionVectors = false;
            var mats = new Material[m.groupes.Length]; for (int i = 0; i < mats.Length; i++) mats[i] = f.Matiere(m.groupes[i], true); peau.sharedMaterials = mats; Fabrique.Regler(peau, true); var inf = lot.Info(modele); float e = echelle > 0 ? echelle : inf != null && inf.echelle > 0 ? inf.echelle : 1; o.transform.localScale = Vector3.one * e; ombre = f.OmbreDouce(o.transform, .95f, .95f); ombre.transform.localPosition = new Vector3(0, .015f, 0);
            cils = new Vector3[Mathf.Max(0, os.Length - 12)]; for (int i = 0; i < cils.Length; i++) { var a = pos[12 + i]; var q = inf?.paupieres != null && i < inf.paupieres.Length ? inf.paupieres[i] : a; cils[i] = Repere.P(q[0], q[1], q[2]); }
            if (inf?.yeux == null) return; globes = new Transform[inf.yeux.Length]; for (int i = 0; i < globes.Length; i++) { var y = f.Vide("oeil" + i, os[Tete]).transform; y.localPosition = Repere.P(inf.yeux[i][0], inf.yeux[i][1], inf.yeux[i][2]); var r = f.Objet(lot, "adam_globe", y, true, false); globes[i] = r ? r.transform : null; }
        }

        /// <summary>De près, le modèle détaillé ; plus loin, l'allégé. Une petite marge évite les allers-retours.</summary>
        void Detailler() { if (!loin) return; bool d = fixe || Oeil == null || (Oeil.Value - os[Tete].position).sqrMagnitude < seuil * seuil * (detail ? 1.25f : 1); if (d == detail) return; detail = d; peau.sharedMesh = d ? pres : loin; peau.quality = d ? SkinQuality.Bone4 : SkinQuality.Bone2; }
        /// <summary>Tourne une paupière autour du centre de l'œil de ce personnage, qui n'est pas celui du squelette commun.</summary>
        void Paupieres(float angle) { var q = Repere.Euler(angle, 0, 0); var pos = F.C.humains.Infos.os; var tete = Repere.P(pos[Tete][0], pos[Tete][1], pos[Tete][2]); for (int i = 0; i < cils.Length; i++) { var a = pos[12 + i]; os[12 + i].localRotation = q; os[12 + i].localPosition = q * (Repere.P(a[0], a[1], a[2]) - cils[i]) + cils[i] - tete; } }

        void T(int b, float x = 0, float y = 0, float z = 0) { rot[b] = Vector3.LerpUnclamped(rot[b], new Vector3(x, y, z), K); }
        void Bras(float g, float d, float ag = -.18f, float ad = -.18f, float zg = .045f, float zd = -.045f) { T(BrasG, g, 0, zg); T(BrasD, d, 0, zd); T(AvantBrasG, ag); T(AvantBrasD, ad); }

        /// <param name="siege">hauteur d'assise ; <paramref name="lit"/> : hauteur du matelas ; <paramref name="regard"/> : lacet, tangage de la tête.</param>
        public void Animer(float dt, Pose pose, float vitesse = 0, float siege = -1, float lit = .62f, Vector2? regard = null, float volant = 0)
        {
            float t = temps += dt; bool mv = vitesse > .08f; K = Repere.Suivi(13, dt); phase += dt * (mv ? 2.6f + vitesse * 2.15f : 0); float s = Mathf.Sin(phase), c = Mathf.Cos(phase), course = Repere.Lisse(2.6f, 4.4f, vitesse), A = mv ? Mathf.Lerp(Mathf.Min(1, .35f + vitesse * .3f) * .52f, .95f, course) : 0, souffle = Mathf.Sin(t * 1.7f) * .012f, hy = 0, allonge = 0;
            if (pose == Pose.Assis || pose == Pose.Conduit)
            {
                hy = siege >= 0 ? siege - .92f : -.48f; T(CuisseG, -1.5f, 0, .1f); T(CuisseD, -1.5f, 0, -.1f); T(TibiaG, 1.45f); T(TibiaD, 1.45f); if (pose == Pose.Conduit) Bras(-1.05f + volant * .2f, -1.05f - volant * .2f, -.5f, -.5f, -.12f, .12f); else Bras(-.5f + souffle, -.5f, -.75f, -.75f, .12f, -.12f); T(Buste, .02f + souffle);
            }
            else if (pose == Pose.Dort) { allonge = 1; T(CuisseG); T(CuisseD); T(TibiaG, .1f); T(TibiaD, .1f); Bras(.05f, .05f, -.3f, -.3f, .22f, -.22f); T(Buste, souffle * 2); }
            else
            {
                T(CuisseG, -s * A * 1.05f); T(CuisseD, s * A * 1.05f); T(TibiaG, mv ? Mathf.Max(0, c) * A * 1.5f + .06f : 0); T(TibiaD, mv ? Mathf.Max(0, -c) * A * 1.5f + .06f : 0); hy = mv ? Mathf.Abs(c) * .028f * (1 + course) - .02f : souffle * .3f; T(Buste, mv ? .05f + course * .16f : souffle, mv ? s * .08f : Mathf.Sin(t * .6f) * .02f); float w;
                switch (pose)
                {
                    case Pose.Accroupi: hy -= .38f; T(CuisseG, -1.25f - s * A * .4f); T(CuisseD, -.75f + s * A * .4f); T(TibiaG, 1.7f); T(TibiaD, 1.55f); T(Buste, .35f); Bras(-.6f, -.4f, -.9f, -.9f); break;
                    case Pose.Porte: Bras(-.82f + souffle, -.82f + souffle, -.85f, -.85f, -.12f, .12f); break;
                    case Pose.Travaille: w = Mathf.Sin(t * 7); Bras(-1.15f + w * .22f, -1.15f - w * .22f, -.55f, -.55f, -.05f, .05f); T(Buste, .3f + w * .03f, w * .1f); break;
                    case Pose.Pelle: w = Mathf.Sin(t * 4.6f); Bras(-.75f + w * .45f, -.45f + w * .5f, -.7f, -.5f, -.2f, .1f); T(Buste, .38f + w * .2f, .25f * w); break;
                    case Pose.Salue: w = Mathf.Sin(t * 6.5f); Bras(.02f, -.25f, -.2f, -.3f, .1f, -2.42f + w * .2f); break;
                    case Pose.Hanches: T(BrasG, .3f, 0, .72f); T(BrasD, .3f, 0, -.72f); T(AvantBrasG, -.45f, 0, -1.55f); T(AvantBrasD, -.45f, 0, 1.55f); T(Buste, souffle, Mathf.Sin(t * .5f) * .04f); break;
                    case Pose.Comptoir: w = Mathf.Sin(t * 6) * .03f; Bras(-.72f + w, -.72f - w, -.72f, -.72f, .02f, -.02f); break;
                    case Pose.Peche: w = Mathf.Sin(t * 1.6f) * .04f; Bras(-.62f + w, -.72f + w, -.8f, -.75f, -.1f, .16f); T(Buste, .08f + souffle); break;
                    case Pose.Photo: Bras(-1.3f, -1.3f, -1.05f, -1.05f, -.18f, .18f); T(Buste, .03f + souffle); break;
                    default: Bras(mv ? s * A * .95f : souffle * 2, mv ? -s * A * .95f : souffle * 2, mv ? -.25f - course * 1.1f : -.16f, mv ? -.25f - course * 1.1f : -.16f); break;
                }
            }
            T(Tete, (regard?.y ?? 0) - (mv ? .03f : 0), regard?.x ?? (mv ? 0 : Mathf.Sin(t * .37f) * .16f)); for (int i = Buste; i < 12; i++) os[i].localRotation = Repere.Euler(rot[i].x, rot[i].y, rot[i].z);
            bassinY += (.94f + hy - bassinY) * K; os[Bassin].localPosition = new Vector3(0, bassinY, 0); couche += (allonge - couche) * K; os[Racine].localRotation = Quaternion.Euler(-couche * 90, 0, 0); os[Racine].localPosition = new Vector3(0, couche * lit, couche * .85f); if (ombre) ombre.enabled = couche < .3f && pose != Pose.Conduit;
            Detailler(); clin -= dt; float cl = clin < .16f ? Mathf.Sin(Mathf.Max(0, clin) / .16f * Mathf.PI) : 0; if (clin < 0) clin = 1.6f + (float)rnd.NextDouble() * 3.6f; Paupieres(pose == Pose.Dort ? .8f : cl * .8f);
            if (globes != null) { var g = Repere.Euler(.04f, Mathf.Sin(t * .9f) * .12f, 0); foreach (var o in globes) if (o) o.localRotation = g; }
        }

        /// <summary>Met un objet dans les mains : « caisse » (selon le produit), pelle, plateau, canne…</summary>
        public void Tenir(string objet)
        {
            if (cleTenu == objet) return; cleTenu = objet; if (tenu) { tenu.gameObject.SetActive(false); Repere.Detruire(tenu.gameObject); tenu = null; } if (string.IsNullOrEmpty(objet)) return; tenu = F.Objet(F.C.meubles, objet, os[Buste], true); if (!tenu) return; var t = tenu.transform;
            Vector3 p; Quaternion q = Quaternion.identity; if (objet == "objet_pelle") { p = Repere.P(.02, -.1, .42); q = Repere.Euler(-.6f, 0, .35f); } else if (objet == "objet_hache") { p = Repere.P(-.2, -.02, .4); q = Repere.Euler(.5f, 0, .15f); } else if (objet == "objet_canne") { p = Repere.P(-.12, .02, .46); q = Repere.Euler(.75f, 0, 0); } else p = Repere.P(0, objet.StartsWith("caisse_") ? -.12 : .06, .43);
            t.localPosition = p; t.localRotation = q;
        }
        public static string Caisse(string produit) { if (!Db.Products.TryGetValue(produit, out var p)) return "caisse_technique"; return "caisse_" + p.cat.ToLowerInvariant(); }
        /// <summary>Client, employé : choisit un des modèles existants à partir de son apparence.</summary>
        public static string Modele(string role, string sexe, int look) => $"{role ?? "client"}_{(sexe == "f" ? "f" : "m")}_{((look % 1000) + 1000) % (role == null ? 6 : 1)}";
        public void Detruire() { o.SetActive(false); Repere.Detruire(o); }
    }
}
