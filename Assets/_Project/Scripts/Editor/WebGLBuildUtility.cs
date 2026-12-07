using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace CluckOfTheColosseum.Editor
{
    public static class WebGLBuildUtility
    {
        private const string OutputDir = "Builds/WebGL";

        private static readonly string[] RequiredRuntimeShaders =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit",
            "Sprites/Default"
        };

        [MenuItem("Cluck of the Colosseum/Build WebGL (itch.io Ready)")]
        public static void BuildWebGLForItchIO()
        {
            EnsureAlwaysIncludedShaders();
            ConfigureWebGLSettingsForItchIO();

            string[] scenes = CollectEnabledScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError("[WebGLBuildUtility] No enabled scenes in EditorBuildSettings!");
                EditorApplication.Exit(1);
                return;
            }

            if (Directory.Exists(OutputDir))
            {
                Directory.Delete(OutputDir, true);
            }
            Directory.CreateDirectory(OutputDir);

            Debug.Log($"[WebGLBuildUtility] Starting WebGL build ({scenes.Length} scenes) -> {Path.GetFullPath(OutputDir)}");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[WebGLBuildUtility] WEBGL_BUILD_SUCCEEDED size={summary.totalSize} bytes time={summary.totalTime.TotalSeconds:F1}s warnings={summary.totalWarnings}");
            }
            else
            {
                Debug.LogError($"[WebGLBuildUtility] WEBGL_BUILD_FAILED result={summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void ConfigureWebGLSettingsForItchIO()
        {
            PlayerSettings.productName = "Cluck of the Colosseum";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            // Gzip + decompressionFallback = universal itch.io compatibility (works even without custom Brotli/COOP headers)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.emscriptenArgs = string.Empty;

            AssetDatabase.SaveAssets();
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            Object graphicsAsset = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            if (graphicsAsset == null)
            {
                return;
            }

            SerializedObject so = new SerializedObject(graphicsAsset);
            SerializedProperty shadersProp = so.FindProperty("m_AlwaysIncludedShaders");
            if (shadersProp == null || !shadersProp.isArray)
            {
                return;
            }

            int added = 0;
            for (int i = 0; i < RequiredRuntimeShaders.Length; i++)
            {
                Shader sh = Shader.Find(RequiredRuntimeShaders[i]);
                if (sh == null) continue;

                bool exists = false;
                for (int j = 0; j < shadersProp.arraySize; j++)
                {
                    if (shadersProp.GetArrayElementAtIndex(j).objectReferenceValue == sh)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = shadersProp.arraySize;
                    shadersProp.InsertArrayElementAtIndex(idx);
                    shadersProp.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                    added++;
                }
            }

            if (added > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log($"[WebGLBuildUtility] Added {added} runtime shaders to AlwaysIncludedShaders.");
            }
        }

        private static string[] CollectEnabledScenes()
        {
            List<string> enabled = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                {
                    enabled.Add(s.path);
                }
            }
            return enabled.ToArray();
        }
    }
}
