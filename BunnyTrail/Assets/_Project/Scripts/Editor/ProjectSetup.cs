using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BunnyTrail.EditorTools
{
    /// <summary>Idempotent project configuration (player settings, icons, scene, materials). Run headless:
    /// Unity -batchmode -executeMethod BunnyTrail.EditorTools.ProjectSetup.Run</summary>
    public static class ProjectSetup
    {
        public const string Company = "Paper Garden Games";
        public const string Product = "Bunny Trail";
        public const string PackageId = "com.papergarden.bunnytrail";
        public const string ScenePath = "Assets/_Project/Scenes/Main.unity";

        /// <summary>AdMob App ID written into the Android manifest. Google's sample ID until the owner creates the AdMob app.
        /// TODO(owner): replace with your real AdMob App ID (ca-app-pub-XXXX~YYYY) before publishing.</summary>
        public const string AdMobAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string Defines = "BT_ADMOB;BT_IAP";

        [MenuItem("Bunny Trail/Setup Project")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            Player();
            Icons();
            Material();
            AdMob();
            Scene();
            AssetDatabase.SaveAssets();
            Debug.Log("[BT] Project setup complete");
        }

        static void Player()
        {
            PlayerSettings.companyName = Company;
            PlayerSettings.productName = Product;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageId);
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = false;

            // Android
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard_2_0);
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Standalone (used for automated screenshot QA)
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 1170;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.usePlayerLog = true;
        }

        static void AdMob()
        {
            foreach (var t in new[] { NamedBuildTarget.Android, NamedBuildTarget.Standalone })
            {
                var cur = PlayerSettings.GetScriptingDefineSymbols(t);
                if (cur != Defines) PlayerSettings.SetScriptingDefineSymbols(t, Defines);
            }
            System.Type settingsType = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                settingsType = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
                if (settingsType != null) break;
            }
            if (settingsType == null) { Debug.LogWarning("[BT] GoogleMobileAdsSettings type not found"); return; }
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            var instance = settingsType.GetMethod("LoadInstance", flags)?.Invoke(null, null) as ScriptableObject;
            if (instance == null) { Debug.LogWarning("[BT] Could not load AdMob settings"); return; }
            var prop = settingsType.GetProperty("GoogleMobileAdsAndroidAppId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if ((string)prop.GetValue(instance) != AdMobAppId)
            {
                prop.SetValue(instance, AdMobAppId);
                EditorUtility.SetDirty(instance);
            }
            Debug.Log("[BT] AdMob Android App ID = " + AdMobAppId);
        }

        static void Icons()
        {
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Icons/icon_512.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Icons/icon_adaptive_bg.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Icons/icon_adaptive_fg.png");
            if (full == null) { Debug.LogWarning("[BT] icons missing"); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);

            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);

            var round = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Round);
            foreach (var icon in round) icon.SetTextures(full);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Round, round);

            var legacy = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Legacy);
            foreach (var icon in legacy) icon.SetTextures(full);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Legacy, legacy);
        }

        static void Material()
        {
            const string path = "Assets/_Project/Resources/Materials/SpriteUnlit.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Directory.CreateDirectory("Assets/_Project/Resources/Materials");
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) { Debug.LogError("[BT] Sprite-Unlit shader not found"); return; }
            var mat = new Material(shader) { name = "SpriteUnlit" };
            AssetDatabase.CreateAsset(mat, path);
        }

        static void Scene()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var app = new GameObject("App");
            app.AddComponent<App>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
