using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Wendogo.EditorTools
{
    /// <summary>
    /// Google Play release: Tools/Wendigo/Android Release/...
    /// "Apply Store Settings" writes the Play requirements into Player Settings (committed).
    /// "Build Signed AAB" checks the scene and the keystore, then builds Builds/Android/Wendigo-{version}-{code}.aab (Google Play).
    /// "Build Signed APK" builds the same game as an .apk, to share outside the store (itch.io, sideloading): it starts in
    /// English on first launch (define WENDIGO_ENGLISH_FIRST, see Loc), subtitles on (their default everywhere).
    /// The keystore (WendogoKeystore.keystore, project root) is not in git: put it there and type its two passwords in
    /// Player Settings > Publishing Settings (Unity forgets them on restart), or set the environment variables
    /// WENDIGO_KEYSTORE_PASS and WENDIGO_KEYALIAS_PASS.
    /// </summary>
    public static class AndroidRelease
    {
        /// <summary>Google Play: new apps and updates target API 36 (Android 16) from 31 Aug 2026.</summary>
        public const int TargetSdk = 36;
        private const string GameScene = "Assets/Scenes/Game Martin UI.unity";
        private const string OutputFolder = "Builds/Android";

        [MenuItem("Tools/Wendigo/Android Release/Apply Store Settings")]
        public static void ApplyFromMenu() => Debug.Log(ApplyStoreSettings());

        [MenuItem("Tools/Wendigo/Android Release/Build Signed AAB")]
        public static void BuildFromMenu() => Debug.Log(Build(false));

        [MenuItem("Tools/Wendigo/Android Release/Build Signed APK")]
        public static void BuildApkFromMenu() => Debug.Log(Build(false, apk: true, englishFirst: true));

        public static string ApplyStoreSettings()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; // Play requires 64-bit
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetSdk;
            PlayerSettings.Android.forceInternetPermission = true; // online-only game: never let Unity guess
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            // Odin Inspector was removed: its defines only pretend it is there.
            var defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android)
                .Split(';').Where(d => d.Length > 0 && !d.StartsWith("ODIN_INSPECTOR")).ToArray();
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, defines);

            AssetDatabase.SaveAssets();
            return $"[AndroidRelease] Store settings: IL2CPP, ARM64, target API {TargetSdk}, INTERNET required, " +
                   $"defines '{string.Join(";", defines)}', version {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}).";
        }

        /// <summary>
        /// Builds the store AAB, or an APK with <paramref name="apk"/>. <paramref name="debugKey"/> signs with Unity's debug
        /// key instead: a check build only (Google Play refuses it, and players could not update over it).
        /// </summary>
        public static string Build(bool debugKey, bool apk = false, bool englishFirst = false)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Android, BuildTarget.Android);
                return "[AndroidRelease] Switched the active platform to Android. Wait for the reimport, then build again.";
            }

            var problem = CheckGameScene() ?? (debugKey ? null : CheckKeystore());
            if (problem != null) return "[AndroidRelease] Not built: " + problem;

            ApplyStoreSettings();
            EditorUserBuildSettings.buildAppBundle = !apk;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.development = false;
#if UNITY_ANDROID
            // Play Console asks for native symbols to read crash reports.
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.Zip;
#endif

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(OutputFolder);
            var name = $"Wendigo-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}"
                       + (englishFirst ? "-en" : "") + (debugKey ? "-DEBUGKEY-not-for-store" : "") + (apk ? ".apk" : ".aab");
            var output = Path.Combine(OutputFolder, name);

            var useCustom = PlayerSettings.Android.useCustomKeystore;
            if (debugKey) PlayerSettings.Android.useCustomKeystore = false;
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, locationPathName = output, target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android, options = BuildOptions.None,
                    extraScriptingDefines = englishFirst ? new[] { "WENDIGO_ENGLISH_FIRST" } : null,
                });
                var s = report.summary;
                return $"[AndroidRelease] {s.result}: {output} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, " +
                       $"{s.totalWarnings} warnings, {s.totalTime.TotalMinutes:0.0} min). Scenes: {string.Join(", ", scenes)}";
            }
            finally
            {
                if (debugKey) { PlayerSettings.Android.useCustomKeystore = useCustom; AssetDatabase.SaveAssets(); }
            }
        }

        /// <summary>The direct-connect test bootstrapper must stay off in the shipped game scene.</summary>
        private static string CheckGameScene()
        {
            var text = File.ReadAllText(GameScene);
            var m = Regex.Match(text, @"propertyPath: autoConnect\s+value: (\d)");
            return m.Success && m.Groups[1].Value == "0" ? null : $"autoConnect is on in {GameScene}: turn it off.";
        }

        private static string CheckKeystore()
        {
            if (!PlayerSettings.Android.useCustomKeystore) return "no upload keystore is set (Publishing Settings > Custom Keystore).";
            var path = PlayerSettings.Android.keystoreName ?? "";
            if (path.StartsWith("{inproject}:")) path = path.Substring("{inproject}:".Length).Trim(); // relative to the project
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return $"keystore '{path}' not found. Put the team's upload keystore there (it is not in git).";
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("WENDIGO_KEYSTORE_PASS") ?? "";
            if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("WENDIGO_KEYALIAS_PASS") ?? "";
            return string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass)
                ? "keystore passwords missing: type them in Player Settings > Publishing Settings, or set WENDIGO_KEYSTORE_PASS / WENDIGO_KEYALIAS_PASS."
                : null;
        }
    }
}
