using System;
using System.IO;
using Tide.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tide.EditorTools
{
    /// <summary>
    /// Store setup, screenshot capture, Android APK/AAB builds, and iOS Xcode export for Ocean Tide Match.
    /// </summary>
    public static class TideProjectSetup
    {
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        public const string Company = "HusseinGames";
        public const string Product = "Ocean Tide Match";
        public const string BundleId = "com.husseingames.oceantidematch";
        public const string Version = "1.0.0";

        [MenuItem("Tide/Setup Project")]
        public static void Setup()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            cam.GetComponent<Camera>().orthographic = true;
            cam.transform.position = new Vector3(0, 0, -10);
            new GameObject("Game").AddComponent<GameController>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ApplyStoreSettings();
            Debug.Log("[Tide] setup done: " + ScenePath);
        }

        [MenuItem("Tide/Configure Store Settings (Android + iOS)")]
        public static void ApplyStoreSettings()
        {
            PlayerSettings.companyName = Company;
            PlayerSettings.productName = Product;
            PlayerSettings.bundleVersion = Version;

            // Remove Unity splash screen logo completely (supported on Unity 6!)
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/app_icon.png");
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, new[] { icon }, IconKind.Any);
            }

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.iOS.targetOSVersionString = "14.0";
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            AssetDatabase.SaveAssets();
        }

        static string GetArg(string flag, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == flag) return args[i + 1];
            return fallback;
        }

        [MenuItem("Tide/Build Android APK")]
        public static void BuildAndroidApk() => BuildAndroid(false);

        [MenuItem("Tide/Build Android AAB (Google Play)")]
        public static void BuildAndroidAab() => BuildAndroid(true);

        static void BuildAndroid(bool appBundle)
        {
            string ext = appBundle ? "aab" : "apk";
            string fallback = Path.GetFullPath(Path.Combine(Application.dataPath, $"../Builds/Android/OceanTideMatch.{ext}"));
            string outPath = GetArg("-out", fallback);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            ApplyStoreSettings();
            EditorUserBuildSettings.buildAppBundle = appBundle;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            Debug.Log($"[Tide] Android {ext.ToUpper()}: {report.summary.result} ({report.summary.totalSize / (1024 * 1024)} MB) -> {outPath}");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Tide/Export iOS Xcode Project (for Codemagic)")]
        public static void ExportIosXcode()
        {
            string outPath = GetArg("-out", Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/iOS/XcodeProject")));
            Directory.CreateDirectory(outPath);
            ApplyStoreSettings();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = BuildTarget.iOS,
                options = BuildOptions.None,
            });
            Debug.Log($"[Tide] iOS Xcode export: {report.summary.result} -> {outPath}");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Tide/Screenshot Board")]
        public static void Screenshot()
        {
            Shot(1, "S04-slice.png", gc => { gc.ShowcaseWater(); gc.ShowcaseHint(); });
            Shot(2, "S04-level2.png", gc => { gc.ShowcaseSpecials(); gc.ShowcaseWater(); });
            Shot(1, "S05-win.png", gc => gc.ShowcaseWin());
            Shot(2, "S06-fx.png", gc => { gc.ShowcaseWater(); gc.ShowcaseBursts(); });
            Shot(1, "S07-map.png", gc => gc.ShowcaseMap());
            Shot(1, "S08-shop.png", gc => gc.ShowcaseShop());
            Shot(1, "S09-settings.png", gc => gc.ShowcaseSettings());
        }

        static void Shot(int level, string file, Action<GameController> extra)
        {
            EditorSceneManager.OpenScene(ScenePath);
            var rt = new RenderTexture(1080, 1920, 24);
            var cam = Camera.main;
            cam.targetTexture = rt;
            var gc = UnityEngine.Object.FindAnyObjectByType<GameController>();
            gc.Boot(level);
            extra?.Invoke(gc);
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../replica/clone-screens"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, file);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log("[Tide] screenshot: " + path);
            EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
