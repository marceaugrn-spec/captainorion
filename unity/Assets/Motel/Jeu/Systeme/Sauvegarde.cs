using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace Motel.Vue
{
    /// <summary>
    /// Trois emplacements. Chaque enregistrement est écrit à côté, relu, vérifié par somme de contrôle, puis seulement alors rendu actif :
    /// une coupure pendant l'écriture ne peut pas abîmer la partie précédente.
    /// </summary>
    public static class Sauvegarde
    {
        class Boite { public int v; public long quand; public double t, rep; public int argent; public string somme, etat; } public class Resume { public int place; public DateTime quand; public double t, rep; public int argent; public Etat etat; }
        class Arrondi : JsonConverter<double> { public override bool CanRead => false; public override double ReadJson(JsonReader r, Type t, double v, bool e, JsonSerializer s) => throw new NotSupportedException(); public override void WriteJson(JsonWriter w, double v, JsonSerializer s) { if (double.IsNaN(v) || double.IsInfinity(v)) w.WriteValue(v); else w.WriteValue(Math.Round(v, 4)); } }
        static readonly JsonSerializerSettings Regles = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, ObjectCreationHandling = ObjectCreationHandling.Replace, FloatFormatHandling = FloatFormatHandling.Symbol, Culture = System.Globalization.CultureInfo.InvariantCulture, Converters = { new Arrondi() } };
        public static string Dossier = null; static string D { get { var d = Dossier ?? Path.Combine(Application.persistentDataPath, "parties"); Directory.CreateDirectory(d); return d; } }
        static string F(int i, int n) => Path.Combine(D, $"partie{i}.{n}.json"); static string Actif(int i) => Path.Combine(D, $"partie{i}.actif");
        static string Somme(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return h.ToString("x8"); }

        public static string Emballer(Etat S) { string e = JsonConvert.SerializeObject(S, Regles); return JsonConvert.SerializeObject(new Boite { v = Etat.Version, quand = DateTime.UtcNow.Ticks, t = S.t, rep = S.rep, argent = S.money, somme = Somme(e), etat = e }); }
        public static Resume Deballer(string brut) { try { var b = JsonConvert.DeserializeObject<Boite>(brut); if (b == null || b.v > Etat.Version || Somme(b.etat) != b.somme) return null; var s = JsonConvert.DeserializeObject<Etat>(b.etat, Regles); return s == null ? null : new Resume { quand = new DateTime(b.quand, DateTimeKind.Utc).ToLocalTime(), t = b.t, rep = b.rep, argent = b.argent, etat = s }; } catch (Exception e) { Debug.LogWarning("MOTEL sauvegarde illisible : " + e.Message); return null; } }
        const string Marque = "MOTEL1:";
        /// <summary>Une partie en un seul texte, à copier d'une version à l'autre.</summary>
        public static string Code(string brut) { using (var m = new MemoryStream()) { using (var z = new GZipStream(m, System.IO.Compression.CompressionLevel.Optimal, true)) { var b = Encoding.UTF8.GetBytes(brut); z.Write(b, 0, b.Length); } return Marque + Convert.ToBase64String(m.ToArray()); } }
        /// <summary>Comprend une partie de cette version, de la première version du jeu, ou un texte copié. Null si ce n'en est pas une.</summary>
        public static Resume Comprendre(string t)
        {
            t = t?.Trim(); if (string.IsNullOrEmpty(t)) return null;
            if (t.StartsWith(Marque)) try { using (var z = new GZipStream(new MemoryStream(Convert.FromBase64String(string.Concat(t.Substring(Marque.Length).Where(c => !char.IsWhiteSpace(c))))), CompressionMode.Decompress)) using (var l = new StreamReader(z, Encoding.UTF8)) t = l.ReadToEnd(); } catch (Exception e) when (e is FormatException || e is InvalidDataException || e is IOException) { return null; }
            if (t.IndexOf("\"etat\"", StringComparison.Ordinal) >= 0) return Deballer(t); var S = Reprise.Lire(t, out var q); return S == null ? null : new Resume { quand = q, t = S.t, rep = S.rep, argent = S.money, etat = S };
        }
        static int N(int i) { try { return File.Exists(Actif(i)) && File.ReadAllText(Actif(i)).Trim() == "1" ? 1 : 0; } catch { return 0; } }
        public static bool Ecrire(int i, Etat S)
        {
            try { int n = N(i) ^ 1; string f = F(i, n), tmp = f + ".tmp", brut = Emballer(S); File.WriteAllText(tmp, brut, new UTF8Encoding(false)); if (File.ReadAllText(tmp) != brut) return false; if (File.Exists(f)) File.Delete(f); File.Move(tmp, f); File.WriteAllText(Actif(i), n.ToString()); PlayerPrefs.SetInt("derniere", i); PlayerPrefs.Save(); Natif.Garder(); return true; } catch (Exception e) { Debug.LogWarning("MOTEL sauvegarde impossible : " + e.Message); return false; }
        }
        public static Resume Lire(int i) { int n = N(i); foreach (int k in new[] { n, n ^ 1 }) if (File.Exists(F(i, k))) { Resume r = null; try { r = Deballer(File.ReadAllText(F(i, k))); } catch (IOException) { } if (r != null) { r.place = i; return r; } } return null; }
        public static Resume[] Lister() => new[] { Lire(1), Lire(2), Lire(3) }; public static int Derniere => PlayerPrefs.GetInt("derniere", 0);
        public static void Effacer(int i) { foreach (var f in new[] { F(i, 0), F(i, 1), Actif(i) }) if (File.Exists(f)) File.Delete(f); Natif.Garder(); }
    }

    /// <summary>Choix du joueur, gardés entre deux parties.</summary>
    [Serializable]
    public class Reglages
    {
        public int ips = 60; public int qualite = -1, style = 1; public bool eco, courseAuto, compteur, vibrations = true; public float musique = .45f, effets = .8f, ambiance = .6f, sensibilite = 1;
        public static Reglages Charger() { try { var s = PlayerPrefs.GetString("reglages", ""); return s == "" ? new Reglages() : JsonUtility.FromJson<Reglages>(s) ?? new Reglages(); } catch { return new Reglages(); } }
        public void Garder() { PlayerPrefs.SetString("reglages", JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
    }
}
