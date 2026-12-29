using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Motel.Vue;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Motel.Editeur
{
    /// <summary>
    /// Lit les modèles fabriqués par l'atelier (.piece) : un en-tête JSON, puis les sommets et les triangles tels que la carte graphique les attend.
    /// Sommet de 32 octets : position, normale, couleur, uv, matière (couche, ciel, métal, brillance), lampes précalculées.
    /// </summary>
    [ScriptedImporter(3, "piece")]
    public class ImporteurPiece : ScriptedImporter
    {
        [StructLayout(LayoutKind.Sequential)] struct Sommet { public Vector3 p; public uint n, c, uv, info, lampe; }
        static readonly VertexAttributeDescriptor[] Forme = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4) };

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var b = File.ReadAllBytes(ctx.assetPath); if (b.Length < 8 || Encoding.ASCII.GetString(b, 0, 4) != "MOTL") throw new InvalidDataException("MOTEL : " + ctx.assetPath + " n'est pas un modèle de l'atelier."); int n = (int)BitConverter.ToUInt32(b, 4), o = 8 + n; var j = JObject.Parse(Encoding.UTF8.GetString(b, 8, n));
            var lot = ScriptableObject.CreateInstance<LotDePieces>(); lot.name = Path.GetFileNameWithoutExtension(ctx.assetPath); ctx.AddObjectToAsset("lot", lot); ctx.SetMainObject(lot); var poses = Poses(j["os"] as JArray); var l = new List<Maillage>();
            foreach (var m in (JArray)j["maillages"])
            {
                string nom = (string)m["nom"]; int ns = (int)m["sommets"], ni = (int)m["indices"]; var sommets = new Sommet[ns]; MemoryMarshal.Cast<byte, Sommet>(new ReadOnlySpan<byte>(b, o + (int)m["v"], ns * 32)).CopyTo(sommets); var mesh = new Mesh { name = nom }; bool large = Vrai(m["large"]); mesh.indexFormat = large ? IndexFormat.UInt32 : IndexFormat.UInt16;
                if (m["os"] != null && m["os"].Type != JTokenType.Null) Anime(mesh, sommets, b, o + (int)m["os"], poses); else { mesh.SetVertexBufferParams(ns, Forme); mesh.SetVertexBufferData(sommets, 0, 0, ns); }
                mesh.SetIndexBufferParams(ni, mesh.indexFormat); if (large) { var t = new uint[ni]; Buffer.BlockCopy(b, o + (int)m["i"], t, 0, ni * 4); mesh.SetIndexBufferData(t, 0, 0, ni); } else { var t = new ushort[ni]; Buffer.BlockCopy(b, o + (int)m["i"], t, 0, ni * 2); mesh.SetIndexBufferData(t, 0, 0, ni); }
                var sous = (JArray)m["sous"]; var groupes = new string[sous.Count]; mesh.subMeshCount = sous.Count; for (int i = 0; i < sous.Count; i++) { groupes[i] = (string)sous[i]["groupe"]; mesh.SetSubMesh(i, new SubMeshDescriptor((int)sous[i]["debut"], (int)sous[i]["nombre"]), MeshUpdateFlags.DontRecalculateBounds); }
                mesh.RecalculateBounds(); Verrouiller(mesh); ctx.AddObjectToAsset(nom, mesh); l.Add(new Maillage { nom = nom, mesh = mesh, groupes = groupes });
            }
            j.Remove("maillages"); lot.infosJson = j.ToString(Newtonsoft.Json.Formatting.None); lot.maillages = l.ToArray();
        }
        static bool Vrai(JToken t) => t != null && (t.Type == JTokenType.Boolean ? (bool)t : t.Type == JTokenType.Integer && (int)t != 0);
        /// <summary>Une seule copie en mémoire, côté carte graphique.</summary>
        static void Verrouiller(Mesh m)
        {
            // une fois envoyé à la puce graphique, un modèle ne doit plus occuper la mémoire du jeu : sans m_Keep…, Unity en garde une deuxième copie
            var s = new SerializedObject(m); foreach (var n in new[] { "m_IsReadable", "m_KeepVertices", "m_KeepIndices" }) { var p = s.FindProperty(n); if (p == null) { Debug.LogError("MOTEL modèle : réglage introuvable " + n); continue; } p.boolValue = false; }
            s.ApplyModifiedPropertiesWithoutUndo();
        }
        /// <summary>Squelette au repos : douze os sans rotation (mêmes positions que dans Pantin).</summary>
        static Matrix4x4[] Poses(JArray os) { if (os == null) return null; var l = new Matrix4x4[os.Count]; for (int i = 0; i < l.Length; i++) l[i] = Matrix4x4.Translate(-Repere.P((float)os[i][0], (float)os[i][1], (float)os[i][2])); return l; }
        // Personnages : position et normale en pleine précision (le squelette les déplace), le reste compact dans un second flux.
        static readonly VertexAttributeDescriptor[] FormeAnimee = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, 0), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2, 1), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4, 1) };
        [StructLayout(LayoutKind.Sequential)] struct Mobile { public Vector3 p, n; }
        [StructLayout(LayoutKind.Sequential)] struct Fixe { public uint c, uv, info; }
        static void Anime(Mesh mesh, Sommet[] s, byte[] b, int o, Matrix4x4[] poses)
        {
            int n = s.Length; var m = new Mobile[n]; var f = new Fixe[n]; var w = new BoneWeight[n]; float S(uint v, int k) => Mathf.Max(-1, (sbyte)(v >> k * 8 & 255) / 127f);
            for (int i = 0; i < n; i++)
            {
                var q = s[i]; m[i] = new Mobile { p = q.p, n = new Vector3(S(q.n, 0), S(q.n, 1), S(q.n, 2)).normalized }; f[i] = new Fixe { c = q.c, uv = q.uv, info = q.info }; int k = o + i * 8; float t = Mathf.Max(1, b[k + 4] + b[k + 5] + b[k + 6] + b[k + 7]);
                w[i] = new BoneWeight { boneIndex0 = b[k], boneIndex1 = b[k + 1], boneIndex2 = b[k + 2], boneIndex3 = b[k + 3], weight0 = b[k + 4] / t, weight1 = b[k + 5] / t, weight2 = b[k + 6] / t, weight3 = b[k + 7] / t };
            }
            mesh.SetVertexBufferParams(n, FormeAnimee); mesh.SetVertexBufferData(m, 0, 0, n, 0); mesh.SetVertexBufferData(f, 0, 0, n, 1); mesh.boneWeights = w; mesh.bindposes = poses;
            int octets = 0; for (int i = 0; i < mesh.vertexBufferCount; i++) octets += mesh.GetVertexBufferStride(i); Debug.Log($"MOTEL personnage {mesh.name} : {n} sommets de {octets} octets, {string.Join(", ", System.Linq.Enumerable.Select(mesh.GetVertexAttributes(), a => a.ToString()))}");
        }
    }
}
