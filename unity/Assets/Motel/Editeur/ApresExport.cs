#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Motel.Editeur
{
    /// <summary>Derniers réglages du projet Xcode : informations demandées par l'App Store et retour haptique.</summary>
    static class ApresExport
    {
        [PostProcessBuild(50)]
        static void Regler(BuildTarget cible, string chemin)
        {
            if (cible != BuildTarget.iOS) return; string f = Path.Combine(chemin, "Info.plist"); var p = new PlistDocument(); p.ReadFromFile(f); p.root.SetBoolean("ITSAppUsesNonExemptEncryption", false); p.root.SetString("CFBundleDevelopmentRegion", "fr"); p.root.CreateArray("CFBundleLocalizations").AddString("fr"); p.root.SetBoolean("UIStatusBarHidden", true); p.root.SetBoolean("CADisableMinimumFrameDurationOnPhone", true); p.root.SetString("LSApplicationCategoryType", "public.app-category.simulation-games"); p.WriteToFile(f);
            string q = PBXProject.GetPBXProjectPath(chemin); var x = new PBXProject(); x.ReadFromFile(q); x.AddFrameworkToProject(x.GetUnityFrameworkTargetGuid(), "UIKit.framework", false); x.SetBuildProperty(x.ProjectGuid(), "ENABLE_BITCODE", "NO"); x.WriteToFile(q);
        }
    }
}
#endif
