using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Motel.Vue
{
    // Seul dans son fichier : Unity refuse d'enregistrer un ScriptableObject dont le fichier ne porte pas le même nom.
    /// <summary>Ensemble de modèles fabriqué par l'atelier (un fichier .piece).</summary>
    public class LotDePieces : ScriptableObject
    {
        public Maillage[] maillages = Array.Empty<Maillage>(); [HideInInspector] public string infosJson = "{}";
        Dictionary<string, Maillage> _parNom; InfosLot _infos;
        public Maillage this[string nom] { get { if (_parNom == null) { _parNom = new Dictionary<string, Maillage>(maillages.Length); foreach (var m in maillages) _parNom[m.nom] = m; } return _parNom.TryGetValue(nom, out var r) ? r : null; } }
        public InfosLot Infos => _infos ??= JsonConvert.DeserializeObject<InfosLot>(infosJson) ?? new InfosLot();
        public InfoPiece Info(string nom) => Infos.pieces != null && Infos.pieces.TryGetValue(nom, out var p) ? p : null;
    }
}
