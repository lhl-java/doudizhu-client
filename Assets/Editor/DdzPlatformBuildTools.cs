using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Doudizhu.Editor
{
    /// <summary>
    /// 5-platform build helpers for PC (Windows64), Android, iOS, and WebGL / WeChat Mini-Game.
    /// </summary>
    public static class DdzPlatformBuildTools
    {
        private static string[] GetScenes() => new[] { DdzOnlineSceneBuilder.MainScenePath };

        [MenuItem("Doudizhu/Build/Windows PC (x64)")]
        public static void BuildWindowsPC()
        {
            EnsureSceneAndArt();
            string outPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "PC", "DoudizhuOnline.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            RunBuild(BuildTarget.StandaloneWindows64, outPath);
        }

        [MenuItem("Doudizhu/Build/Android APK")]
        public static void BuildAndroidApk()
        {
            EnsureSceneAndArt();
            string outPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "Android", "DoudizhuOnline.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            RunBuild(BuildTarget.Android, outPath);
        }

        [MenuItem("Doudizhu/Build/iOS Xcode Project")]
        public static void BuildIOSProject()
        {
            EnsureSceneAndArt();
            string outPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "iOS");
            Directory.CreateDirectory(outPath);
            RunBuild(BuildTarget.iOS, outPath);
        }

        [MenuItem("Doudizhu/Build/WebGL & WeChat Mini-Game Base")]
        public static void BuildWebGL()
        {
            EnsureSceneAndArt();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            string outPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "WebGL");
            Directory.CreateDirectory(outPath);
            RunBuild(BuildTarget.WebGL, outPath);
        }

        private static void EnsureSceneAndArt()
        {
            if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, DdzOnlineSceneBuilder.MainScenePath)))
            {
                DdzOnlineSceneBuilder.CreateOrOpenMainScene();
            }
            string atlas = Path.Combine(Application.streamingAssetsPath, "DdzArt", "assets", "game", "atlas.json");
            if (!File.Exists(atlas))
            {
                throw new FileNotFoundException("StreamingAssets/DdzArt is not synced. Run ..\\scripts\\sync-art.ps1 before building.", atlas);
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
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }
    }
}
