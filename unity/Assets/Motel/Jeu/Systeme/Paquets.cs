using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Motel.Vue
{
    /// <summary>
    /// Version web : modèles et textures arrivent par paquets, un seul à la fois, et chaque paquet est rendu au téléphone dès qu'il est lu.
    /// Un iPhone ferme une page qui garde tout en mémoire. Dans l'appli, le catalogue contient déjà tout : rien à charger.
    /// </summary>
    public static class Paquets
    {
        public static string Echec { get; private set; }
        public static IEnumerator Charger(Catalogue c, Action<float> avance)
        {
            Echec = null; var l = c.paquets; if (l == null || l.Length == 0) yield break;
            for (int i = 0; i < l.Length; i++)
            {
                string nom = l[i].Split('.')[0]; AssetBundle b = null;
                for (int essai = 0; essai < 4 && !b; essai++)
                {
                    if (essai > 0) yield return new WaitForSecondsRealtime(essai * 1.5f);
                    using (var w = UnityWebRequestAssetBundle.GetAssetBundle(Application.streamingAssetsPath + "/" + l[i])) { var a = w.SendWebRequest(); while (!a.isDone) { avance((i + a.progress * .8f) / l.Length); yield return null; } if (w.result == UnityWebRequest.Result.Success) b = DownloadHandlerAssetBundle.GetContent(w); else Debug.LogWarning($"MOTEL paquet {nom} : {w.error}"); }
                }
                if (!b) { Echec = "Impossible de télécharger une partie du jeu. Vérifie ta connexion."; yield break; }
                var q = b.LoadAllAssetsAsync(); while (!q.isDone) { avance((i + .8f + q.progress * .2f) / l.Length); yield return null; }
                foreach (var o in q.allAssets) switch (o)
                {
                    case LotDePieces p: Ranger(c, nom, p); break;
                    case Texture2DArray t: if (t.name.StartsWith("couleurs")) c.couleurs = t; else c.reliefs = t; break;
                }
                yield return null; b.Unload(false); yield return null;
            }
            foreach (var (n, o) in new (string, UnityEngine.Object)[] { ("motel", c.motel), ("nature", c.nature), ("lieux", c.lieux), ("meubles", c.meubles), ("vehicules", c.vehicules), ("betes", c.betes), ("humains", c.humains), ("couleurs", c.couleurs), ("reliefs", c.reliefs) }) if (!o) { Echec = "Il manque une partie du jeu (" + n + ")."; yield break; }
        }
        static void Ranger(Catalogue c, string nom, LotDePieces p)
        {
            switch (nom) { case "motel": c.motel = p; break; case "nature": c.nature = p; break; case "lieux": c.lieux = p; break; case "meubles": c.meubles = p; break; case "vehicules": c.vehicules = p; break; case "betes": c.betes = p; break; case "humains": c.humains = p; break; }
        }
    }
}
