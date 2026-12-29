using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Motel.Vue;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Motel.Editeur
{
    /// <summary>
    /// Range toutes les matières dans deux tableaux de textures : une seule image à changer pour tout le décor, donc très peu d'appels de dessin.
    /// Couleurs : rgb = couleur, a = part de la teinte. Reliefs : rg = relief, b = brillance, a = creux.
    /// </summary>
    static class Textures
    {
        public static readonly string[] Couches = { "uni", "bardage", "bois", "pin", "plancher", "rondins", "bardeaux", "ecorce", "pierre", "platre", "faience", "ardoise", "gres", "roche", "beton", "neige", "tassee", "glace", "parka", "tricot", "jean", "cuir", "fourrure", "peau", "metal", "eau", "lambris" };
        const string Source = "Assets/Motel/Art/Textures~/";

        static Color32[] Lire(string fichier, int taille, bool lineaire)
        {
            string f = Source + fichier; if (!File.Exists(f)) throw new FileNotFoundException("MOTEL : texture absente, lance l'atelier (textures.py).", f); var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, lineaire); if (!t.LoadImage(File.ReadAllBytes(f))) throw new InvalidDataException("MOTEL : image illisible " + f); var p = t.GetPixels32(); int w = t.width, h = t.height; UnityEngine.Object.DestroyImmediate(t); return w == taille && h == taille ? p : Redimensionner(p, w, h, taille);
        }
        static Color32[] Redimensionner(Color32[] p, int w, int h, int n)
        {
            var o = new Color32[n * n]; if (w > n) { int k = w / n; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int r = 0, g = 0, b = 0, a = 0; for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) { var c = p[(y * k + j) * w + x * k + i]; r += c.r; g += c.g; b += c.b; a += c.a; } int q = k * k; o[y * n + x] = new Color32((byte)(r / q), (byte)(g / q), (byte)(b / q), (byte)(a / q)); } return o; }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + .5f) * w / n - .5f, v = (y + .5f) * h / n - .5f; int x0 = Mathf.FloorToInt(u), y0 = Mathf.FloorToInt(v); float fx = u - x0, fy = v - y0; Color32 P(int i, int j) => p[(j % h + h) % h * w + (i % w + w) % w]; o[y * n + x] = Color32.Lerp(Color32.Lerp(P(x0, y0), P(x0 + 1, y0), fx), Color32.Lerp(P(x0, y0 + 1), P(x0 + 1, y0 + 1), fx), fy); } return o;
        }

        /// <summary>Fabrique les deux tableaux. compresse : ASTC pour l'iPhone ; sinon pixels simples pour les essais sur ordinateur.</summary>
        public static (Texture2DArray couleurs, Texture2DArray reliefs) Tableaux(string dossier, string suffixe, int taille, bool compresse, TextureFormat compact = TextureFormat.ASTC_6x6)
        {
            int n = Couches.Length; var format = compresse ? compact : TextureFormat.RGBA32; Texture2DArray N(string nom, bool lineaire) => new Texture2DArray(taille, taille, n, format, true, lineaire) { name = nom, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = lineaire ? 2 : 4 }; Texture2DArray A = N("couleurs" + suffixe, false), B = N("reliefs" + suffixe, true);
            for (int i = 0; i < n; i++)
            {
                var c = Lire(Couches[i] + "_c.jpg", taille, false); var m = Lire(Couches[i] + "_m.jpg", taille, true); var r = Lire(Couches[i] + "_n.jpg", taille, true); var a = new Color32[c.Length]; var b = new Color32[c.Length]; for (int k = 0; k < c.Length; k++) { a[k] = new Color32(c[k].r, c[k].g, c[k].b, m[k].b); b[k] = new Color32(r[k].r, r[k].g, m[k].g, m[k].r); }
                Poser(A, i, a, taille, compresse, false); Poser(B, i, b, taille, compresse, true); EditorUtility.DisplayProgressBar("Le Motel d'Adam", "Textures : " + Couches[i], i / (float)n);
            }
            EditorUtility.ClearProgressBar(); return (Garder(A, dossier), Garder(B, dossier));
        }
        static void Poser(Texture2DArray t, int couche, Color32[] p, int n, bool compresse, bool lineaire)
        {
            var s = new Texture2D(n, n, TextureFormat.RGBA32, true, lineaire); s.SetPixels32(p); s.Apply(true, false); if (compresse) EditorUtility.CompressTexture(s, t.format, TextureCompressionQuality.Normal); if (s.format != t.format) throw new InvalidOperationException($"MOTEL : compression {t.format} impossible ({s.format})."); for (int m = 0; m < t.mipmapCount; m++) t.SetPixelData(s.GetPixelData<byte>(m), m, couche); UnityEngine.Object.DestroyImmediate(s);
        }
        static Texture2DArray Garder(Texture2DArray t, string dossier) { t.Apply(false, false); string f = $"{dossier}/{t.name}.asset"; AssetDatabase.DeleteAsset(f); AssetDatabase.CreateAsset(t, f); var s = new SerializedObject(t); var p = s.FindProperty("m_IsReadable"); if (p != null) { p.boolValue = false; s.ApplyModifiedPropertiesWithoutUndo(); } return t; }

        /// <summary>Couleur moyenne de chaque matière : sert à repeindre un mur d'une teinte exacte.</summary>
        public static CoucheTexture[] Moyennes() { var j = JObject.Parse(File.ReadAllText(Source + "moyennes.json")); return Couches.Select(k => new CoucheTexture { nom = k, moyenne = j[k] is JArray a ? new Vector3((float)a[0], (float)a[1], (float)a[2]) : Vector3.one * .8f }).ToArray(); }

        static void Regler(string f, Action<TextureImporter> reglage, TextureImporterFormat iphone, int max)
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(f); if (i == null) throw new FileNotFoundException("MOTEL : image non importée", f); i.textureType = TextureImporterType.Default; i.sRGBTexture = true; i.npotScale = TextureImporterNPOTScale.None; i.isReadable = false; i.maxTextureSize = max; reglage(i); i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "iPhone", overridden = true, format = iphone, maxTextureSize = max, compressionQuality = 50 }); i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, format = iphone, maxTextureSize = max, compressionQuality = 50 }); i.SaveAndReimport();   // Safari ne lit que l'ASTC : tout autre format serait décompressé en mémoire
        }
        public static ImageNommee[] Enseignes()
        {
            var l = new List<ImageNommee>(); foreach (var f in Directory.GetFiles("Assets/Motel/Art/Enseignes", "*.png").Select(f => f.Replace('\\', '/')).OrderBy(f => f)) { Regler(f, i => { i.mipmapEnabled = true; i.npotScale = TextureImporterNPOTScale.ToNearest; i.wrapMode = TextureWrapMode.Clamp; i.anisoLevel = 4; i.alphaSource = TextureImporterAlphaSource.None; }, TextureImporterFormat.ASTC_5x5, 1024); l.Add(new ImageNommee { nom = Path.GetFileNameWithoutExtension(f), image = AssetDatabase.LoadAssetAtPath<Texture2D>(f) }); } return l.ToArray();
        }
        /// <summary>Branches de sapin découpées : la transparence garde son épaisseur de loin.</summary>
        public static Texture2D Branches(string dossier)
        {
            string f = dossier + "/branches.png"; File.Copy(Source + "sapin_c.png", f, true); AssetDatabase.ImportAsset(f); Regler(f, i => { i.mipmapEnabled = true; i.alphaIsTransparency = true; i.alphaSource = TextureImporterAlphaSource.FromInput; i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = .45f; i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 2; }, TextureImporterFormat.ASTC_5x5, 1024); return AssetDatabase.LoadAssetAtPath<Texture2D>(f);
        }
    }
}
