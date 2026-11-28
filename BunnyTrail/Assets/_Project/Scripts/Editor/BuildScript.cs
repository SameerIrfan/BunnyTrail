using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BunnyTrail.EditorTools
{
    /// <summary>Headless builds. Outputs go to D:/BunnyTrail/Builds (outside the Unity project).</summary>
    public static class BuildScript
    {
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds"));
        static string[] Scenes => new[] { ProjectSetup.ScenePath };

        [MenuItem("Bunny Trail/Build/Windows (QA)")]
        public static void BuildWindows()
        {
            ProjectSetup.Run();
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes,
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(OutDir, "Windows", "BunnyTrail.exe"),
                options = BuildOptions.Development,
            };
            Report(BuildPipeline.BuildPlayer(opts));
        }

        [MenuItem("Bunny Trail/Build/Android APK (test)")]
        public static void BuildAndroidApk()
        {
            ProjectSetup.Run();
            EditorUserBuildSettings.buildAppBundle = false;
            ConfigureSigning();
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes,
                target = BuildTarget.Android,
                locationPathName = Path.Combine(OutDir, "Android", "BunnyTrail-" + PlayerSettings.bundleVersion + "-test.apk"),
                options = BuildOptions.None,
            };
            Report(BuildPipeline.BuildPlayer(opts));
        }

        [MenuItem("Bunny Trail/Build/Android AAB (Google Play)")]
        public static void BuildAndroidAab()
        {
            ProjectSetup.Run();
            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.Android.bundleVersionCode = Math.Max(PlayerSettings.Android.bundleVersionCode, VersionCodeFromArgs());
            ConfigureSigning();
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes,
                target = BuildTarget.Android,
                locationPathName = Path.Combine(OutDir, "Android", "BunnyTrail-" + PlayerSettings.bundleVersion + "-" + PlayerSettings.Android.bundleVersionCode + ".aab"),
                options = BuildOptions.None,
            };
            Report(BuildPipeline.BuildPlayer(opts));
        }

        static int VersionCodeFromArgs()
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-versionCode" && int.TryParse(a[i + 1], out var v)) return v;
            return 1;
        }

        /// <summary>Uses keystore settings from BunnyTrail/../keystore.properties if present (never committed).</summary>
        static void ConfigureSigning()
        {
            var props = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "keystore.properties"));
            if (!File.Exists(props))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.Log("[BT] No keystore.properties — building with the debug key (fine for testing, NOT for Google Play).");
                return;
            }
            string store = null, storePass = null, alias = null, aliasPass = null;
            foreach (var line in File.ReadAllLines(props))
            {
                var i = line.IndexOf('=');
                if (i < 0) continue;
                var k = line.Substring(0, i).Trim();
                var v = line.Substring(i + 1).Trim();
                if (k == "storeFile") store = v;
                else if (k == "storePassword") storePass = v;
                else if (k == "keyAlias") alias = v;
                else if (k == "keyPassword") aliasPass = v;
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = store;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = aliasPass;
            Debug.Log("[BT] Signing with " + store + " alias " + alias);
        }

        static void Report(BuildReport r)
        {
            var s = r.summary;
            Debug.Log("[BT] Build " + s.result + " -> " + s.outputPath + " (" + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + s.totalErrors + " errors)");
            if (s.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
