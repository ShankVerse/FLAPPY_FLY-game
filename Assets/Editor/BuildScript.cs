using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    private const string AndroidOutputPath = "Builds/FlappyBird.apk";
    private const string WindowsOutputPath = "Builds/Windows/FlappyBird.exe";
    private const string WebGLOutputPath = "Builds/WebGL";

    private static string[] GetEnabledScenes()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" };
        }
        return scenes;
    }

    [MenuItem("Build/Verify Scene & Scripts")]
    public static void RunVerificationChecks()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            throw new InvalidOperationException("[BuildScript] Failed to open SampleScene.unity");
        }

        var missingScripts = new List<string>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            CheckMissingScriptsRecursive(root, missingScripts);
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                CheckMissingScriptsRecursive(prefab, missingScripts, path);
            }
        }

        if (missingScripts.Count > 0)
        {
            string msg = "[BuildScript] Missing scripts detected:\n" + string.Join("\n", missingScripts);
            Debug.LogError(msg);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new InvalidOperationException(msg);
        }

        var scoreMgr = UnityEngine.Object.FindAnyObjectByType<ScoreManager>();
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerScript>();
        var spawner = UnityEngine.Object.FindAnyObjectByType<PipeSpawner>();
        if (scoreMgr == null || player == null || spawner == null || spawner.PipePair == null)
        {
            string msg = $"[BuildScript] Missing core scene components: ScoreManager={scoreMgr != null}, Player={player != null}, PipeSpawner={spawner != null}, PipePair={(spawner != null && spawner.PipePair != null)}";
            Debug.LogError(msg);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new InvalidOperationException(msg);
        }

        Debug.Log("[BuildScript] Verification passed: SampleScene & prefabs have 0 missing scripts and all core gameplay references are valid.");
    }

    private static void CheckMissingScriptsRecursive(GameObject go, List<string> issues, string prefix = "")
    {
        Component[] components = go.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null)
            {
                issues.Add($"{prefix}{go.name} (component index {i})");
            }
        }

        foreach (Transform child in go.transform)
        {
            CheckMissingScriptsRecursive(child.gameObject, issues, prefix);
        }
    }

    [MenuItem("Build/Android APK")]
    public static void BuildAndroidAPK()
    {
        RunVerificationChecks();

        string outputDirectory = Path.GetDirectoryName(AndroidOutputPath);
        if (!string.IsNullOrEmpty(outputDirectory) && !Directory.Exists(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        SwitchTargetOrThrow(BuildTargetGroup.Android, BuildTarget.Android);
        ExecuteBuild(GetEnabledScenes(), AndroidOutputPath, BuildTarget.Android, "Android APK");
    }

    [MenuItem("Build/Windows PC (x64)")]
    public static void BuildWindowsPC()
    {
        RunVerificationChecks();

        string outputDirectory = Path.GetDirectoryName(WindowsOutputPath);
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, true);
            }
            Directory.CreateDirectory(outputDirectory);
        }

        SwitchTargetOrThrow(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        ExecuteBuild(GetEnabledScenes(), WindowsOutputPath, BuildTarget.StandaloneWindows64, "Windows PC");
    }

    [MenuItem("Build/WebGL")]
    public static void BuildWebGL()
    {
        RunVerificationChecks();

        if (Directory.Exists(WebGLOutputPath))
        {
            Directory.Delete(WebGLOutputPath, true);
        }
        Directory.CreateDirectory(WebGLOutputPath);

        SwitchTargetOrThrow(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        ExecuteBuild(GetEnabledScenes(), WebGLOutputPath, BuildTarget.WebGL, "WebGL");

        string rootVercelJson = Path.GetFullPath("vercel.json");
        if (File.Exists(rootVercelJson))
        {
            File.Copy(rootVercelJson, Path.Combine(WebGLOutputPath, "vercel.json"), true);
            Debug.Log("[BuildScript] Copied vercel.json into Builds/WebGL/vercel.json");
        }
    }

    private static void SwitchTargetOrThrow(BuildTargetGroup group, BuildTarget target)
    {
        if (EditorUserBuildSettings.activeBuildTarget == target) return;

        bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
        if (!switched)
        {
            string message = $"[BuildScript] Failed to switch active build target to {target}.";
            Debug.LogError(message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new InvalidOperationException(message);
        }
    }

    private static void ExecuteBuild(string[] scenes, string outputPath, BuildTarget target, string label)
    {
        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = target,
            options = BuildOptions.None
        };

        Debug.Log($"[BuildScript] Building {label} to {outputPath} with scenes: {string.Join(", ", scenes)}");
        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildScript] {label} build succeeded: {summary.outputPath} ({summary.totalSize} bytes)");
        }
        else
        {
            string message = $"[BuildScript] {label} build failed with result: {summary.result} (errors: {summary.totalErrors})";
            Debug.LogError(message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new Exception(message);
        }
    }
}
