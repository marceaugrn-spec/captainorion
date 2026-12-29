using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;

namespace Motel.Vue
{
    [Serializable] public class Maillage { public string nom; public Mesh mesh; public string[] groupes; }
    [Serializable] public class ImageNommee { public string nom; public Texture2D image; }
    [Serializable] public class CoucheTexture { public string nom; public Vector3 moyenne; }

    // --- renseignements écrits par l'atelier à côté des modèles (repère de la simulation) ---
    public class InfoLampe { public float x, y, z, i; public string col, room; public int ext, @in, fire; }
    public class InfoEnseigne { public string txt; }
    public class InfoPanneau { public InfoEnseigne panneau; public float w, h, x, y, z, ry, em; }
    public class InfoBoite { public float x0, x1, z0, z1, h; }
    public class InfoPassant { public float x, z, ry; public int look; public string sexe; }
    public class InfoPeche { public float x, z, hx, hz; }
    public class InfoRepere { public float x, z; }
    public class InfoPiece
    {
        public bool fixe; public float[] pos, centre, roue, siege, patte; public float rayon, echelle = 1; public InfoLampe[] lampes; public float[][] sapins, flammes, fumees, yeux; public Dictionary<string, float[]> reperes; public InfoPanneau[] panneaux;
        public InfoBoite[] collisions; public InfoPassant[] passants; public InfoPeche peche; public InfoRepere magasin;
    }
    public class InfoBois { public float x, z; public int i; }
    public class InfosLot { public Dictionary<string, InfoPiece> pieces = new Dictionary<string, InfoPiece>(); public float[][] os, arbres, rochers; public InfoBois[] bois; }

    /// <summary>Ensemble de modèles fabriqué par l'atelier (un fichier .piece).</summary>
    public class LotDePieces : ScriptableObject
    {
        public Maillage[] maillages = Array.Empty<Maillage>(); [HideInInspector] public string infosJson = "{}";
        Dictionary<string, Maillage> _parNom; InfosLot _infos;
        public Maillage this[string nom] { get { if (_parNom == null) { _parNom = new Dictionary<string, Maillage>(maillages.Length); foreach (var m in maillages) _parNom[m.nom] = m; } return _parNom.TryGetValue(nom, out var r) ? r : null; } }
        public InfosLot Infos => _infos ??= JsonConvert.DeserializeObject<InfosLot>(infosJson) ?? new InfosLot();
        public InfoPiece Info(string nom) => Infos.pieces != null && Infos.pieces.TryGetValue(nom, out var p) ? p : null;
    }

    /// <summary>Tout ce que le jeu utilise, réuni par l'usine (menu Motel, Tout préparer).</summary>
    public class Catalogue : ScriptableObject
    {
        [Header("Modèles")] public LotDePieces motel; public LotDePieces nature, lieux, meubles, vehicules, betes, humains;
        [Header("Textures")] public Texture2DArray couleurs; public Texture2DArray reliefs; public CoucheTexture[] couches; public ImageNommee[] enseignes;
        [Header("Matériaux")] public Material decor; public Material mobile, neige, terrain, sapin, tronc, lampe, fenetre, enseigne, glace, glacon, eau, verre, ciel, flocons, fumee, flamme, ombre, trace, volume, herbe;
        [Header("Interface")] public PanelSettings panneau; public StyleSheet style; public Font titre, texte, texteGras;

        public int Couche(string nom) { for (int i = 0; i < couches.Length; i++) if (couches[i].nom == nom) return i; return 0; }
        public Vector3 Moyenne(string nom) => couches[Couche(nom)].moyenne;
        public Texture2D Enseigne(string texte) { string n = Nom(texte); foreach (var e in enseignes) if (e.nom == n) return e.image; return null; }
        /// <summary>« Le Motel d’Adam » → « le_motel_d_adam », comme dans enseignes.py.</summary>
        public static string Nom(string t) { var b = new System.Text.StringBuilder(); bool sep = false; foreach (char c in t.ToLowerInvariant()) { if (c >= 'a' && c <= 'z' || c >= '0' && c <= '9') { if (sep && b.Length > 0) b.Append('_'); sep = false; b.Append(c); } else sep = true; } return b.ToString(); }
    }
}
