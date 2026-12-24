using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cardboard.EditorTools
{
    public static class ProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/Game.unity";

        [MenuItem("Cardboard/Setup Project")]
        public static void Setup()
        {
            PlayerSettings.productName = "Картонное подземелье";
            PlayerSettings.companyName = "Mopch";
            PlayerSettings.bundleVersion = "2.2.0";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.colorSpace = ColorSpace.Gamma;

            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Cardboard] Project setup complete");
        }

        [MenuItem("Cardboard/Run Self Tests")]
        public static void RunSelfTests()
        {
            bool ok = SelfTest.RunAll();
            if (!ok)
            {
                throw new Exception("[Cardboard] Self tests failed");
            }
            Debug.Log("[Cardboard] Self tests passed");
        }

        public static void BuildBrowser()
        {
            Setup();
            var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"BuildBrowser",BuildTarget.WebGL,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("WebGL build failed");
        }

        [MenuItem("Cardboard/Build macOS (Apple Silicon)")]
        public static void BuildMacAppleSilicon()
        {
            const BuildTarget target = BuildTarget.StandaloneOSX;
            const int arm64 = 1;
            const string app = "Build/Mac/CardboardDungeon.app";
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Install Mac Build Support (Mono) for this editor.");
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException("Switch to macOS or launch Unity with -buildTarget StandaloneOSX.");

            Setup();
            var standalone = NamedBuildTarget.Standalone;
            int previousArchitecture = PlayerSettings.GetArchitecture(standalone);
            var previousIcons = PlayerSettings.GetIcons(standalone, IconKind.Application);
            try
            {
                PlayerSettings.SetArchitecture(standalone, arm64);
                var wizard = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/wizard.png");
                var sizes = PlayerSettings.GetIconSizes(standalone, IconKind.Application);
                if (wizard != null && sizes.Length > 0)
                    PlayerSettings.SetIcons(standalone, Array.ConvertAll(sizes, _ => wizard), IconKind.Application);
                Directory.CreateDirectory("Build/Mac");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = app,
                    target = target,
                    subtarget = (int)StandaloneBuildSubtarget.Player,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception("macOS build failed: " + report.summary.result);
                Debug.Log("[Cardboard] macOS ARM64 build OK: " + report.summary.outputPath +
                          " size=" + report.summary.totalSize);
            }
            finally
            {
                PlayerSettings.SetArchitecture(standalone, previousArchitecture);
                PlayerSettings.SetIcons(standalone, previousIcons, IconKind.Application);
            }
        }

        public static void BuildWindows()
        {
            Setup();
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;
            Directory.CreateDirectory("Build");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/CardboardDungeon.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("[Cardboard] Build failed: " + report.summary.result);
            }
            Debug.Log("[Cardboard] Build OK: " + report.summary.outputPath + " size=" + report.summary.totalSize);
        }

        public static void BuildQA()
        {
            Setup();
            string original = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = "CardboardDungeonQA";
                BuildIsolatedQA();
            }
            finally { PlayerSettings.productName = original; }
        }

        private static void BuildIsolatedQA()
        {
            Directory.CreateDirectory("Build/qa");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/qa/CardboardDungeonQA.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("[Cardboard] QA build failed: " + report.summary.result);
            }
            Debug.Log("[Cardboard] QA build OK");
        }
    }
}
