using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidBuildScript
{
    private const string OutputApkPath = "Builds/FlappyBird.apk";

    [MenuItem("Build/Android APK")]
    public static void BuildAndroidAPK()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" };
        }

        string outputDirectory = Path.GetDirectoryName(OutputApkPath);
        if (!string.IsNullOrEmpty(outputDirectory) && !Directory.Exists(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android,
                BuildTarget.Android
            );
            if (!switched)
            {
                string message = "[AndroidBuildScript] Failed to switch active build target to Android.";
                Debug.LogError(message);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw new InvalidOperationException(message);
            }
        }

        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        Debug.Log($"[AndroidBuildScript] Building Android APK to {OutputApkPath} with scenes: {string.Join(", ", scenes)}");
        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[AndroidBuildScript] Build succeeded: {summary.outputPath} ({summary.totalSize} bytes)");
        }
        else
        {
            string message = $"[AndroidBuildScript] Build failed with result: {summary.result} (errors: {summary.totalErrors})";
            Debug.LogError(message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw new Exception(message);
        }
    }
}
