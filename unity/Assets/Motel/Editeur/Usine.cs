using System;
using System.IO;
using System.Linq;
using Motel.Vue;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Motel.Editeur
{
    /// <summary>
    /// Fabrique tout ce que le jeu utilise à partir des fichiers de l'atelier : textures, matériaux, catalogue, scène, réglages.
    /// Menu Motel &gt; Tout préparer, ou en ligne de commande.
    /// </summary>
    public static class Usine
    {
        const string G = "Assets/Motel/Genere", Scene = G + "/Motel.unity", Fiche = G + "/Catalogue.asset"; static string Sortie => Path.GetFullPath(Path.Combine(Application.dataPath, "../../sortie"));

        [UnityEditor.MenuItem("Motel/Tout préparer")]
        public static void ToutPreparer()
        {
            var t = DateTime.Now; void Dit(string s) => Debug.Log($"MOTEL {(DateTime.Now - t).TotalSeconds:0} s : {s}"); Directory.CreateDirectory(G); AssetDatabase.Refresh(); foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Motel/Rendu" })) { var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); if (ShaderUtil.ShaderHasError(s)) throw new Exception("MOTEL : le shader " + s.name + " contient une erreur : " + string.Join(" / ", ShaderUtil.GetShaderMessages(s).Select(m => m.message + " (ligne " + m.line + ")").Take(4))); }
            var c = AssetDatabase.LoadAssetAtPath<Catalogue>(Fiche); if (!c) { c = ScriptableObject.CreateInstance<Catalogue>(); AssetDatabase.CreateAsset(c, Fiche); } Modeles(c); c.paquets = null; Dit("modèles lus");
            (c.couleurs, c.reliefs) = Textures.Tableaux(G, "", 1024, true); Dit("textures compressées"); c.couches = Textures.Moyennes(); c.enseignes = Textures.Enseignes(); Materiaux(c, Textures.Branches(G)); Interface(c); EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); Dit("matériaux et interface"); Reglages(); Composer(c); AssetDatabase.SaveAssets(); Dit("scène prête");
        }

        static void Modeles(Catalogue c)
        {
            LotDePieces Lot(string n) => AssetDatabase.LoadAssetAtPath<LotDePieces>($"Assets/Motel/Art/Modeles/{n}.piece") ?? throw new Exception($"MOTEL : modèle {n} absent, lance l'atelier (node construire.mjs)."); c.motel = Lot("motel"); c.nature = Lot("nature"); c.lieux = Lot("lieux"); c.meubles = Lot("meubles"); c.vehicules = Lot("vehicules"); c.betes = Lot("betes"); c.humains = Lot("humains");
        }

        // ---------- matériaux ----------
        static Material Mat(string nom, string shader, Action<Material> f = null, bool instances = false)
        {
            var s = Shader.Find(shader); if (!s) throw new Exception("MOTEL : shader introuvable " + shader); string p = $"{G}/{nom}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s) { name = nom }; AssetDatabase.CreateAsset(m, p); } else m.shader = s; m.enableInstancing = instances; f?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }
        static void Materiaux(Catalogue c, Texture2D branches)
        {
            c.decor = Mat("decor", "Motel/Decor", null, true); c.mobile = Mat("mobile", "Motel/Decor", m => { m.SetFloat("_Dyn", 1); m.EnableKeyword("_DYNAMIQUE"); }, true); c.herbe = Mat("herbe", "Motel/Decor", m => { m.SetFloat("_Dyn", 1); m.EnableKeyword("_DYNAMIQUE"); m.SetFloat("_Vent", .5f); m.SetFloat("_Faces", 0); }, true); c.volume = Mat("volume", "Hidden/Motel/Volume"); c.neige = Mat("neige", "Motel/Decor", m => m.SetFloat("_Neige", 1)); c.tronc = Mat("tronc", "Motel/Decor", null, true); c.terrain = Mat("terrain", "Motel/Terrain"); c.sapin = Mat("sapin", "Motel/Sapin", m => m.SetTexture("_BaseMap", branches), true);
            c.lampe = Mat("lampe", "Motel/Lumineux", null, true); c.fenetre = Mat("fenetre", "Motel/Lumineux", m => m.SetFloat("_Fenetre", 1)); c.enseigne = Mat("enseigne", "Motel/Lumineux", m => { m.SetFloat("_Img", 1); m.EnableKeyword("_IMAGE"); m.SetColor("_Teinte", Color.white); });
            c.glace = Mat("glace", "Motel/Glace"); c.glacon = Mat("glacon", "Motel/Glace", m => { m.SetFloat("_Echelle", .6f); m.SetFloat("_Relief", .7f); m.SetFloat("_Profondeur", .25f); m.SetColor("_Teinte", new Color(.62f, .82f, .92f)); m.SetColor("_Fond", new Color(.16f, .36f, .5f)); }); c.eau = Mat("eau", "Motel/Glace", m => { m.SetFloat("_Couche", Array.IndexOf(Textures.Couches, "eau")); m.SetFloat("_Echelle", .5f); m.SetFloat("_Relief", .35f); m.SetFloat("_Brillance", .94f); m.SetVector("_Coule", new Vector4(.03f, .05f, 0, 0)); m.SetColor("_Teinte", new Color(.32f, .7f, .74f)); m.SetColor("_Fond", new Color(.05f, .3f, .36f)); });
            c.verre = Mat("verre", "Motel/Verre"); c.ciel = Mat("ciel", "Motel/Ciel"); c.flocons = Mat("flocons", "Motel/Flocons"); c.fumee = Mat("fumee", "Motel/Fumee"); c.flamme = Mat("flamme", "Motel/Flamme"); c.ombre = Mat("ombre", "Motel/Ombre", null, true); c.trace = Mat("trace", "Hidden/Motel/Trace");
        }

        // ---------- interface ----------
        static T Fichier<T>(string f) where T : UnityEngine.Object { var o = AssetDatabase.LoadAssetAtPath<T>(f); if (!o) throw new Exception("MOTEL : fichier absent ou illisible " + f); return o; }
        static void Interface(Catalogue c)
        {
            const string I = "Assets/Motel/Interface/"; c.titre = Fichier<Font>(I + "Polices/OleoScript-Bold.ttf"); c.texte = Fichier<Font>(I + "Polices/ReadexPro-Regular.ttf"); c.texteGras = Fichier<Font>(I + "Polices/ReadexPro-SemiBold.ttf"); c.style = Fichier<StyleSheet>(I + "Motel.uss"); string p = G + "/Panneau.asset"; var s = AssetDatabase.LoadAssetAtPath<PanelSettings>(p); if (!s) { s = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(s, p); }
            s.themeStyleSheet = Fichier<ThemeStyleSheet>(I + "Motel.tss"); s.scaleMode = PanelScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2Int(852, 393); s.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; s.match = 1; s.sortingOrder = 10; EditorUtility.SetDirty(s); c.panneau = s;
        }

        // ---------- scène ----------
        static VolumeProfile Image()
        {
            string p = G + "/Image.asset"; AssetDatabase.DeleteAsset(p); var v = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(v, p); T Ajoute<T>() where T : VolumeComponent { var e = v.Add<T>(false); e.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(e, v); return e; }
            var t = Ajoute<Tonemapping>(); t.mode.Override(TonemappingMode.ACES); var b = Ajoute<Bloom>(); b.threshold.Override(1.05f); b.intensity.Override(.42f); b.scatter.Override(.62f); b.highQualityFiltering.Override(false); b.maxIterations.Override(5); b.downscale.Override(BloomDownscaleMode.Half); var c = Ajoute<ColorAdjustments>(); c.postExposure.Override(.12f); c.contrast.Override(6); c.saturation.Override(4); Ajoute<WhiteBalance>().temperature.Override(0); Ajoute<SplitToning>().balance.Override(0); Ajoute<FilmGrain>().intensity.Override(0); var g = Ajoute<Vignette>(); g.intensity.Override(.2f); g.smoothness.Override(.5f); EditorUtility.SetDirty(v); return v;
        }
        static void Composer(Catalogue c)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var cam = new GameObject("Caméra") { tag = "MainCamera" }.AddComponent<Camera>(); cam.nearClipPlane = .08f; cam.farClipPlane = 900; cam.fieldOfView = 56; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true; cam.allowMSAA = true; cam.gameObject.AddComponent<AudioListener>(); var u = cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.renderShadows = true; u.antialiasing = AntialiasingMode.None; u.dithering = true;
            var l = new GameObject("Soleil").AddComponent<Light>(); l.type = LightType.Directional; l.shadows = LightShadows.Soft; var v = new GameObject("Image").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = Image(); var d = new GameObject("Interface").AddComponent<UIDocument>(); d.panelSettings = c.panneau; var j = new GameObject("Demarrage").AddComponent<Demarrage>(); j.catalogue = c; j.cam = cam; j.soleil = l; j.document = d; j.volume = v;
            RenderSettings.skybox = c.ciel; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; Lightmapping.lightingSettings = null; EditorSceneManager.SaveScene(s, Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        }

        // ---------- réglages de l'appli ----------
        static void Reglages()
        {
            var ios = NamedBuildTarget.iOS; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(ios, ManagedStrippingLevel.Low); PlayerSettings.stripUnusedMeshComponents = false; PlayerSettings.gcIncremental = true; PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad; PlayerSettings.iOS.requiresFullScreen = true; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.SplashScreen.backgroundColor = Repere.Hex("#0f2036");
            const string f = "Assets/Motel/Interface/Icone.png"; if (!File.Exists(f)) return; var i = (TextureImporter)AssetImporter.GetAtPath(f); i.textureType = TextureImporterType.Default; i.mipmapEnabled = false; i.alphaSource = TextureImporterAlphaSource.None; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport(); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(f); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { t }, IconKind.Any);
        }

        // ---------- compilations ----------
        static void Compiler(BuildPlayerOptions o)
        {
            if (!File.Exists(Scene)) ToutPreparer(); o.scenes = new[] { Scene }; Directory.CreateDirectory(Path.GetDirectoryName(o.locationPathName)); var r = BuildPipeline.BuildPlayer(o); var s = r.summary; Debug.Log($"MOTEL compilation {o.target} : {s.result}, {s.totalErrors} erreur(s), {s.totalSize >> 20} Mo, {s.totalTime.TotalMinutes:0.0} min"); foreach (var e in r.steps.SelectMany(p => p.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Take(20)) Debug.Log("MOTEL erreur : " + e.content); if (s.result != BuildResult.Succeeded) throw new Exception("MOTEL : compilation échouée");
        }
        [UnityEditor.MenuItem("Motel/Exporter pour iPhone")] public static void ExporterIOS()
        {
            if (!File.Exists(Scene)) ToutPreparer(); var c = AssetDatabase.LoadAssetAtPath<Catalogue>(Fiche); if (!c.couleurs || !c.reliefs || c.couleurs.format != TextureFormat.ASTC_6x6) throw new Exception("MOTEL : le catalogue ne contient pas les textures compressées pour l'iPhone.");
            Compiler(new BuildPlayerOptions { target = BuildTarget.iOS, targetGroup = BuildTargetGroup.iOS, locationPathName = Sortie + "/ios" });
        }

        /// <summary>Version qui s'ouvre dans Safari par un simple lien. Les fichiers sont décompressés par la page : l'hébergeur n'a rien à régler.</summary>
        [UnityEditor.MenuItem("Motel/Construire la version web")]
        public static void ConstruireWeb()
        {
            if (!File.Exists(Scene)) ToutPreparer(); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 }); PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High); PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.WebGL.template = "PROJECT:Motel"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.nameFilesAsHashes = true; PlayerSettings.WebGL.dataCaching = false; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance; PlayerSettings.WebGL.showDiagnostics = false; PlayerSettings.runInBackground = false; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false;
            // (fabriquer les paquets libère les objets chargés : le catalogue est relu juste après)
            // La mémoire grandit par petits pas : un iPhone ferme la page si on lui en demande trop d'un coup.
            PlayerSettings.WebGL.initialMemorySize = 128; PlayerSettings.WebGL.maximumMemorySize = 1024; PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Linear; PlayerSettings.WebGL.linearMemoryGrowthStep = 16; EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; CodeCompact();
            Catalogue c = null; try { var (fichiers, plan) = Paqueter(); c = AssetDatabase.LoadAssetAtPath<Catalogue>(Fiche); c.paquets = fichiers; c.motel = c.nature = c.lieux = c.meubles = c.vehicules = c.betes = c.humains = null; c.couleurs = c.reliefs = null; EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); Compiler(new BuildPlayerOptions { target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, locationPathName = Sortie + "/web", assetBundleManifestPath = plan }); var d = Sortie + "/web/StreamingAssets"; Directory.CreateDirectory(d); foreach (var f in fichiers) File.Copy(DossierPaquets + "/" + f.Split('.')[0], d + "/" + f, true); }
            finally { c = AssetDatabase.LoadAssetAtPath<Catalogue>(Fiche); c.paquets = null; Modeles(c); (c.couleurs, c.reliefs) = (AssetDatabase.LoadAssetAtPath<Texture2DArray>(G + "/couleurs.asset"), AssetDatabase.LoadAssetAtPath<Texture2DArray>(G + "/reliefs.asset")); EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); }
        }
        static readonly string[] Lots = { "humains", "motel", "nature", "lieux", "meubles", "vehicules", "betes" }; static string DossierPaquets => Path.GetFullPath(Application.dataPath + "/../Library/MotelPaquets");
        /// <summary>Modèles et textures en paquets séparés, que le jeu télécharge puis libère un par un (voir Paquets). Le nom porte l'empreinte du contenu : jamais d'ancien fichier gardé par le navigateur.</summary>
        static (string[] fichiers, string plan) Paqueter()
        {
            Textures.Tableaux(G, "_web", 1024, true, TextureFormat.ASTC_8x8); // les plus gros d'abord : la place qu'ils libèrent resservira aux suivants
            var l = Lots.Select(n => new AssetBundleBuild { assetBundleName = n, assetNames = new[] { $"Assets/Motel/Art/Modeles/{n}.piece" } }).Concat(new[] { "couleurs", "reliefs" }.Select(n => new AssetBundleBuild { assetBundleName = n, assetNames = new[] { $"{G}/{n}_web.asset" } })).ToArray();
            Directory.CreateDirectory(DossierPaquets); var m = BuildPipeline.BuildAssetBundles(DossierPaquets, l, BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.DisableWriteTypeTree | BuildAssetBundleOptions.StrictMode, BuildTarget.WebGL); if (!m) throw new Exception("MOTEL : paquets non fabriqués");
            var f = l.Select(b => $"{b.assetBundleName}.{m.GetAssetBundleHash(b.assetBundleName).ToString().Substring(0, 10)}.paquet").ToArray(); foreach (var b in l) Debug.Log($"MOTEL paquet {b.assetBundleName} : {new FileInfo(DossierPaquets + "/" + b.assetBundleName).Length / 1048576f:0.0} Mo"); return (f, DossierPaquets + "/MotelPaquets.manifest");
        }
        /// <summary>Programme compilé pour prendre le moins de place possible. Le réglage est dans un module qui n'existe que si l'export web est installé.</summary>
        static void CodeCompact()
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.WebGL.UserBuildSettings")).FirstOrDefault(x => x != null); var p = t?.GetProperty("codeOptimization"); if (p == null) { Debug.LogWarning("MOTEL : réglage de taille du programme introuvable"); return; }
            p.SetValue(null, Enum.Parse(p.PropertyType, "DiskSizeLTO")); Debug.Log("MOTEL programme : " + p.GetValue(null));
        }

        /// <summary>Version pour ordinateur, sans compression iPhone, qui sert aux essais automatiques et aux images.</summary>
        [UnityEditor.MenuItem("Motel/Construire la version d'essai")]
        public static void ConstruireEssai()
        {
            if (!File.Exists(Scene)) ToutPreparer(); var c = AssetDatabase.LoadAssetAtPath<Catalogue>(Fiche); try { (c.couleurs, c.reliefs) = Textures.Tableaux(G, "_essai", 512, false); EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore }); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true; Compiler(new BuildPlayerOptions { target = BuildTarget.StandaloneLinux64, targetGroup = BuildTargetGroup.Standalone, locationPathName = Sortie + "/essai/motel" }); }
            finally { c = AssetDatabase.LoadAssetAtPath<Catalogue>(Fiche); (c.couleurs, c.reliefs) = (AssetDatabase.LoadAssetAtPath<Texture2DArray>(G + "/couleurs.asset"), AssetDatabase.LoadAssetAtPath<Texture2DArray>(G + "/reliefs.asset")); EditorUtility.SetDirty(c);   // la compilation libère les objets chargés : on les relit
                foreach (var n in new[] { "couleurs_essai", "reliefs_essai" }) AssetDatabase.DeleteAsset($"{G}/{n}.asset"); AssetDatabase.SaveAssets(); }
        }
    }
}
