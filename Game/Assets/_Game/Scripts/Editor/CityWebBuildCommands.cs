using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    public static partial class BuildCommands
    {
        [Serializable]
        private sealed class CityWebReport
        {
            public string editor, result;
            public string[] scenes;
            public int errors, warnings;
            public double durationSeconds;
            public long sizeBytes;
        }

        [MenuItem("Game/Build/CITY Web")]
        public static void BuildCityWeb()
        {
            const BuildTarget target = BuildTarget.WebGL;
            FoundationScenes.EnsureEditorReady();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, target))
                throw new BuildFailedException("Install Web Build Support for " + Application.unityVersion);
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new BuildFailedException("Select Web in Build Profiles or launch Unity with -buildTarget WebGL.");

            string project = Directory.GetParent(Application.dataPath).FullName;
            string[] scenes = { "Assets/_Game/Scenes/Bootstrap.unity", "Assets/_Game/Scenes/Home.unity",
                "Assets/_Game/Scenes/Stage4StreetMap.unity" };
            foreach (string scene in scenes)
                if (!File.Exists(Path.Combine(project, scene))) throw new BuildFailedException("Missing scene: " + scene);

            const string fontPath = "Assets/_Game/Resources/Fonts/NotoSans-Regular.ttf";
            string fontLicense = Path.Combine(project, "Assets/_Game/Resources/Fonts/NotoSans-OFL.txt");
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null || !font.dynamic || !font.HasCharacter('Я') || !font.HasCharacter('ё') || !File.Exists(fontLicense))
                throw new BuildFailedException("CITY requires the embedded Noto Sans font with Cyrillic glyphs and its license.");

            string id = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string folder = Path.Combine(project, "Builds", "CityDeploy", "Web", id);
            string player = Path.Combine(folder, "player");
            Directory.CreateDirectory(folder);
            string previousTemplate = PlayerSettings.WebGL.template;
            BuildReport report;
            try
            {
                PlayerSettings.WebGL.template = "PROJECT:CITY";
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = player,
                    target = target,
                    extraScriptingDefines = new[] { "CITY_WEB_RELEASE" },
                    options = BuildOptions.None
                });
            }
            finally
            {
                PlayerSettings.WebGL.template = previousTemplate;
            }
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
                File.Copy(fontLicense, Path.Combine(player, "NotoSans-OFL.txt"));
            var manifest = new CityWebReport
            {
                editor = Application.unityVersion, result = summary.result.ToString(), scenes = scenes,
                errors = summary.totalErrors, warnings = summary.totalWarnings, durationSeconds = summary.totalTime.TotalSeconds,
                sizeBytes = Directory.Exists(player) ? Directory.EnumerateFiles(player, "*", SearchOption.AllDirectories)
                    .Sum(path => new FileInfo(path).Length) : 0
            };
            File.WriteAllText(Path.Combine(folder, "build-report.json"), JsonUtility.ToJson(manifest, true));
            if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0 ||
                !File.Exists(Path.Combine(player, "index.html")))
                throw new BuildFailedException("CITY Web build failed: " + folder);
            Debug.Log("CITY_WEB_BUILD_OK " + player);
        }
    }
}
