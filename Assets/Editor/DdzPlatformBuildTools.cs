using System;
using System.IO;
using Doudizhu.Net;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Doudizhu.Editor
{
    /// <summary>
    /// 5-platform build pipeline for PC (Windows64), Android APK, iOS Xcode Project,
    /// WebGL, and Slim WeChat Mini-Game WebGL (keeps StreamingAssets/DdzArt on remote CDN).
    /// </summary>
    public static class DdzPlatformBuildTools
    {
        private static string[] GetScenes() => new[] { DdzOnlineSceneBuilder.MainScenePath };

        [MenuItem("Doudizhu/Build/Windows PC (x64)")]
        public static void BuildWindowsPC()
        {
            ConfigureCommonBranding();
            EnsureSceneAndArt(requireBundledArt: true);
            string pcDir = Path.Combine(ProjectRoot(), "Builds", "PC");
            if (Directory.Exists(pcDir)) Directory.Delete(pcDir, recursive: true);
            Directory.CreateDirectory(pcDir);
            string outPath = Path.Combine(pcDir, "DoudizhuOnline.exe");
            RunWithEnvConfig(stripStreamingArtForCdn: false, () =>
                RunBuild(BuildTarget.StandaloneWindows64, outPath));
            ExitBatchModeIfNeeded();
        }

        [MenuItem("Doudizhu/Build/macOS PC (Universal)")]
        public static void BuildMacOSPC()
        {
            ConfigureCommonBranding();
            EnsureSceneAndArt(requireBundledArt: true);
            string outPath = Path.Combine(ProjectRoot(), "Builds", "macOS", "DoudizhuOnline.app");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            RunWithEnvConfig(stripStreamingArtForCdn: false, () =>
                RunBuild(BuildTarget.StandaloneOSX, outPath));
            ExitBatchModeIfNeeded();
        }

        [MenuItem("Doudizhu/Build/Android APK (ARM64 + ASTC)")]
        public static void BuildAndroidApk()
        {
            ConfigureCommonBranding();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.lhl.doudizhu");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EnsureSceneAndArt(requireBundledArt: true);
            string outPath = Path.Combine(ProjectRoot(), "Builds", "Android", "DoudizhuOnline.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            RunWithEnvConfig(stripStreamingArtForCdn: false, () =>
                RunBuild(BuildTarget.Android, outPath));
            ExitBatchModeIfNeeded();
        }

        [MenuItem("Doudizhu/Build/iOS Xcode Project (ASTC)")]
        public static void BuildIOSProject()
        {
            ConfigureCommonBranding();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.lhl.doudizhu");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            EnsureSceneAndArt(requireBundledArt: true);
            string outPath = Path.Combine(ProjectRoot(), "Builds", "iOS");
            Directory.CreateDirectory(outPath);
            RunWithEnvConfig(stripStreamingArtForCdn: false, () =>
                RunBuild(BuildTarget.iOS, outPath));
            ExitBatchModeIfNeeded();
        }

        [MenuItem("Doudizhu/Build/WebGL (Bundled Art)")]
        public static void BuildWebGL()
        {
            ConfigureCommonBranding();
            ConfigureWebGLSettings();
            EnsureSceneAndArt(requireBundledArt: true);
            string outPath = Path.Combine(ProjectRoot(), "Builds", "WebGL");
            Directory.CreateDirectory(outPath);
            RunWithEnvConfig(stripStreamingArtForCdn: false, () =>
                RunBuild(BuildTarget.WebGL, outPath));
            ExitBatchModeIfNeeded();
        }

        [MenuItem("Doudizhu/Build/Mini-Game & Web Slim WASM (WeChat/Douyin/Kuaishou/QQ/Discord/Poki CDN)")]
        public static void BuildWeChatMiniGameWebGL()
        {
            ConfigureCommonBranding();
            ConfigureWebGLSettings();
            EnsureSceneAndArt(requireBundledArt: false);
            string outPath = Path.Combine(ProjectRoot(), "Builds", "WebGL-MiniGame");
            Directory.CreateDirectory(outPath);
            // Temporarily exclude StreamingAssets/DdzArt from main bundle so Mini-Game first-package limits (4 MB) are respected.
            RunWithEnvConfig(stripStreamingArtForCdn: true, () =>
                RunBuild(BuildTarget.WebGL, outPath));
            ExitBatchModeIfNeeded();
        }

        private static string ProjectRoot() => Directory.GetParent(Application.dataPath).FullName;

        private static void ConfigureCommonBranding()
        {
            PlayerSettings.companyName = "DaoistGame";
            PlayerSettings.productName = "道友请出牌";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        private static void ConfigureWebGLSettings()
        {
            PlayerSettings.WebGL.template = "PROJECT:Doudizhu";
            string envComp = (Environment.GetEnvironmentVariable("DDZ_WEBGL_COMPRESSION") ?? string.Empty).Trim().ToLowerInvariant();
            PlayerSettings.WebGL.compressionFormat = envComp == "gzip"
                ? WebGLCompressionFormat.Gzip
                : WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
        }

        private static void EnsureSceneAndArt(bool requireBundledArt)
        {
            if (!File.Exists(Path.Combine(ProjectRoot(), DdzOnlineSceneBuilder.MainScenePath)))
            {
                DdzOnlineSceneBuilder.CreateOrOpenMainScene();
            }
            if (requireBundledArt)
            {
                string atlas = Path.Combine(Application.streamingAssetsPath, "DdzArt", "assets", "game", "atlas.json");
                if (!File.Exists(atlas))
                {
                    throw new FileNotFoundException("StreamingAssets/DdzArt is not synced. Run scripts/sync-art.ps1 before building.", atlas);
                }
            }
        }

        private static void RunWithEnvConfig(bool stripStreamingArtForCdn, Action buildAction)
        {
            string cfgPath = Path.Combine(Application.streamingAssetsPath, "ddz-runtime-config.json");
            string origCfg = File.Exists(cfgPath) ? File.ReadAllText(cfgPath) : null;
            string envHttp = Environment.GetEnvironmentVariable("DDZ_BUILD_HTTP_URL");
            string envCdn = Environment.GetEnvironmentVariable("DDZ_BUILD_CDN_URL");

            string artDir = Path.Combine(Application.streamingAssetsPath, "DdzArt");
            string tempArtDir = Path.Combine(ProjectRoot(), "Temp", "DdzArt_StagedOut");
            bool movedArt = false;

            try
            {
                if (!string.IsNullOrWhiteSpace(envHttp) || !string.IsNullOrWhiteSpace(envCdn))
                {
                    var cfg = !string.IsNullOrWhiteSpace(origCfg)
                        ? JsonConvert.DeserializeObject<DdzRuntimeConfigData>(origCfg) ?? new DdzRuntimeConfigData()
                        : new DdzRuntimeConfigData();
                    if (!string.IsNullOrWhiteSpace(envHttp)) cfg.HttpBaseUrl = envHttp.Trim();
                    if (!string.IsNullOrWhiteSpace(envCdn)) cfg.RemoteArtBaseUrl = envCdn.Trim();
                    Directory.CreateDirectory(Application.streamingAssetsPath);
                    File.WriteAllText(cfgPath, JsonConvert.SerializeObject(cfg, Formatting.Indented) + "\n");
                }

                if (stripStreamingArtForCdn && Directory.Exists(artDir))
                {
                    if (Directory.Exists(tempArtDir)) Directory.Delete(tempArtDir, recursive: true);
                    Directory.CreateDirectory(Path.GetDirectoryName(tempArtDir));
                    Directory.Move(artDir, tempArtDir);
                    movedArt = true;
                    Debug.Log("[Doudizhu] Temporarily staged out StreamingAssets/DdzArt for slim WeChat Mini-Game CDN build.");
                }

                AssetDatabase.Refresh();
                buildAction();
            }
            finally
            {
                if (movedArt && Directory.Exists(tempArtDir))
                {
                    if (Directory.Exists(artDir)) Directory.Delete(artDir, recursive: true);
                    Directory.Move(tempArtDir, artDir);
                }
                if (origCfg != null)
                {
                    File.WriteAllText(cfgPath, origCfg);
                }
                AssetDatabase.Refresh();
            }
        }

        private static void RunBuild(BuildTarget target, string locationPathName)
        {
            var opts = new BuildPlayerOptions
            {
                scenes = GetScenes(),
                locationPathName = locationPathName,
                target = target,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Build {target} failed: {report.summary.result}");
            }
            Debug.Log($"[Doudizhu] Build {target} SUCCEEDED -> {locationPathName} ({report.summary.totalSize / (1024f * 1024f):F2} MiB)");
        }

        private static void ExitBatchModeIfNeeded()
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }
    }
}
