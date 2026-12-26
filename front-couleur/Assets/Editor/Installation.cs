using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;

namespace FrontCouleur.Edition
{
    /// <summary>Règle le projet tout seul à la première ouverture, puis construit le jeu depuis le menu « Front Couleur ».</summary>
    [InitializeOnLoad]
    public static class Installation
    {
        const string Scene = "Assets/Scenes/Principale.unity", Xr = "Assets/XR/ReglagesXR.asset";
        static Installation() { if (!Application.isBatchMode) EditorApplication.delayCall += () => { if (!File.Exists(Scene) || !File.Exists(Xr)) Tout(); }; }

        [MenuItem("Front Couleur/1. Installer ou réparer les réglages")]
        public static void Tout()
        {
            if (!File.Exists(Scene)) { Directory.CreateDirectory("Assets/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, Scene); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            PlayerSettings.companyName = "Bruce"; PlayerSettings.productName = "Front Couleur"; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.SplashScreen.backgroundColor = new Color32(27, 30, 33, 255);
            foreach (var b in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android }) { PlayerSettings.SetApplicationIdentifier(b, "com.bruce.frontcouleur"); PlayerSettings.SetScriptingBackend(b, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(b, ManagedStrippingLevel.Low); }
            PlayerSettings.iOS.cameraUsageDescription = "La caméra affiche ta pièce, qui devient le terrain de jeu."; PlayerSettings.iOS.targetOSVersionString = "15.0"; PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad; PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)Mathf.Max(29, (int)PlayerSettings.Android.minSdkVersion); PlayerSettings.Android.forceInternetPermission = true;   // sockets du réseau local
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            XR(BuildTargetGroup.iOS, "UnityEngine.XR.ARKit.ARKitLoader"); XR(BuildTargetGroup.Android, "UnityEngine.XR.ARCore.ARCoreLoader"); XR(BuildTargetGroup.Standalone, "UnityEngine.XR.Simulation.SimulationLoader");
            Icone(); AssetDatabase.SaveAssets(); if (!Application.isBatchMode) EditorSceneManager.OpenScene(Scene); Debug.Log("Front Couleur : réglages prêts. Appuie sur Lecture pour essayer dans une pièce simulée.");
        }
        static void XR(BuildTargetGroup g, string chargeur)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget r) || r == null)
            {
                Directory.CreateDirectory("Assets/XR"); r = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(Xr); if (r == null) { r = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>(); AssetDatabase.CreateAsset(r, Xr); } EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, r, true);
            }
            if (!r.HasSettingsForBuildTarget(g)) r.CreateDefaultSettingsForBuildTarget(g); if (!r.HasManagerSettingsForBuildTarget(g)) r.CreateDefaultManagerSettingsForBuildTarget(g);
            var s = r.SettingsForBuildTarget(g); s.InitManagerOnStart = true; EditorUtility.SetDirty(r);
            if (!s.Manager.activeLoaders.Any(l => l != null && l.GetType().FullName == chargeur) && !XRPackageMetadataStore.AssignLoader(s.Manager, chargeur, g)) Debug.LogWarning("Front Couleur : chargeur AR absent pour " + g + " (" + chargeur + "). Vérifie Project Settings > XR Plug-in Management.");
        }
        /// <summary>Icône : une tache orange sur fond asphalte.</summary>
        static void Icone()
        {
            const string c = "Assets/Icone.png"; if (!File.Exists(c))
            {
                const int S = 1024; var t = new Texture2D(S, S, TextureFormat.RGB24, false); var al = new System.Random(4); var b = Enumerable.Range(0, 26).Select(i => { double a = i * .2417, d = i < 10 ? 90 : 190 + al.Next(170); return new Vector3(512 + (float)(System.Math.Cos(a * 2.6) * d), 512 + (float)(System.Math.Sin(a * 2.6) * d), i < 10 ? 150 : 24 + al.Next(44)); }).ToArray();
                var p = new Color32[S * S]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float v = 0; foreach (var k in b) { float dx = x - k.x, dy = y - k.y; v += k.z * k.z / (dx * dx + dy * dy + 1); } p[y * S + x] = Color32.Lerp(new Color32(27, 30, 33, 255), v > 9 ? new Color32(255, 146, 72, 255) : new Color32(255, 106, 19, 255), Mathf.Clamp01((v - 1.6f) * 12)); }
                t.SetPixels32(p); t.Apply(); File.WriteAllBytes(c, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(c);
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(c) }, IconKind.Any);
        }

        [MenuItem("Front Couleur/2. Construire l'APK Android")]
        public static void Android() => Construit(BuildTarget.Android, "Builds/FrontCouleur.apk");
        [MenuItem("Front Couleur/3. Construire le projet Xcode (iPhone)")]
        public static void IOS() => Construit(BuildTarget.iOS, "Builds/iOS");
        static void Construit(BuildTarget c, string ou)
        {
            Tout(); Directory.CreateDirectory("Builds"); EditorUserBuildSettings.buildAppBundle = false;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = c, targetGroup = BuildPipeline.GetBuildTargetGroup(c), locationPathName = ou });
            bool ok = r.summary.result == BuildResult.Succeeded; Debug.Log(ok ? "Front Couleur : terminé, voir " + ou : "Front Couleur : échec de la construction."); if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); else if (ok) EditorUtility.RevealInFinder(ou);
        }
    }
#if UNITY_IOS
    /// <summary>Texte demandé par iOS avant l'accès au réseau local.</summary>
    sealed class Plist : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;
        public void OnPostprocessBuild(BuildReport r)
        {
            if (r.summary.platform != BuildTarget.iOS) return; string c = Path.Combine(r.summary.outputPath, "Info.plist"); var p = new UnityEditor.iOS.Xcode.PlistDocument(); p.ReadFromFile(c);
            p.root.SetString("NSLocalNetworkUsageDescription", "Sert à jouer avec les téléphones de tes potes sur le même Wi-Fi."); p.root.SetBoolean("ITSAppUsesNonExemptEncryption", false); p.WriteToFile(c);
        }
    }
#endif
}
