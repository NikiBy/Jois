#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jois.Editor
{
    public static class BuildHelper
    {
        private static string[] GetEnabledScenes()
        {
            var scenes = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled && !string.IsNullOrEmpty(s.path))
                {
                    scenes.Add(s.path);
                }
            }
            if (scenes.Count == 0)
            {
                scenes.Add("Assets/Scenes/SampleScene.unity");
            }
            return scenes.ToArray();
        }

        private static void ApplyCommonPlayerSettings()
        {
            PlayerSettings.productName = "Jois";
            PlayerSettings.companyName = "Shushpanov N.A.";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.WebGL.decompressionFallback = true;
        }

        [MenuItem("Tools/Jois/4. Собрать Windows билд (.exe)", false, 20)]
        [MenuItem("Window/Jois/4. Собрать Windows билд (.exe)", false, 20)]
        public static void BuildWindows()
        {
            EditorSceneManager.SaveOpenScenes();
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            QualitySettings.SetQualityLevel(1, true); // PC quality
            ApplyCommonPlayerSettings();

            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows"));
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "Jois.exe");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Jois Build] Windows билд успешно собран: {exePath} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(exePath);
            }
            else
            {
                Debug.LogError($"[Jois Build] Ошибка сборки Windows: {report.summary.result}");
            }
        }

        [MenuItem("Tools/Jois/5. Собрать WebGL билд (браузер / itch.io)", false, 21)]
        [MenuItem("Window/Jois/5. Собрать WebGL билд (браузер / itch.io)", false, 21)]
        public static void BuildWebGL()
        {
            EditorSceneManager.SaveOpenScenes();
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            QualitySettings.SetQualityLevel(0, true); // Mobile/WebGL Forward quality
            ApplyCommonPlayerSettings();

            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/WebGL"));
            Directory.CreateDirectory(buildDir);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = buildDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Jois Build] WebGL билд успешно собран в: {buildDir}");
                EditorUtility.RevealInFinder(buildDir);
            }
            else
            {
                Debug.LogError($"[Jois Build] Ошибка сборки WebGL: {report.summary.result}");
            }
        }

        [MenuItem("Tools/Jois/6. Сбросить кэш шрифта TMPro (если исказились буквы)", false, 30)]
        public static void ResetFallbackFontAtlas()
        {
            string fontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null)
            {
                font.ClearFontAssetData(true);
                EditorUtility.SetDirty(font);
                AssetDatabase.SaveAssets();
                TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, font);
                Debug.Log("[Jois] Кэш кириллического шрифта TMPro успешно сброшен!");
            }
        }
    }
}
#endif
