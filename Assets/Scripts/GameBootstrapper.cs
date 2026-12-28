using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically boots ResponsiveWorld, SoundManager, JuiceFX, and LiquidGlassUI
/// on initial launch AND any subsequent scene load, and enforces mobile Landscape orientation.
/// </summary>
public static class GameBootstrapper
{
    private static bool hookRegistered = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnInitialSceneLoad()
    {
        if (!hookRegistered)
        {
            hookRegistered = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        InitializeGameSystems();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        InitializeGameSystems();
    }

    public static void InitializeGameSystems()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene")
        {
            return;
        }

        // Enforce horizontal Landscape on mobile devices
        if (Application.isMobilePlatform)
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1; // Let browser requestAnimationFrame pace smoothly
#else
        Application.targetFrameRate = 60;
#endif
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (SoundManager.Instance == null)
        {
            new GameObject("SoundManager").AddComponent<SoundManager>();
        }
        if (JuiceFX.Instance == null)
        {
            new GameObject("JuiceFX").AddComponent<JuiceFX>();
        }
        if (ResponsiveWorld.Instance == null)
        {
            new GameObject("ResponsiveWorld").AddComponent<ResponsiveWorld>();
        }
        if (LiquidGlassUI.Instance == null)
        {
            new GameObject("LiquidGlassUI").AddComponent<LiquidGlassUI>();
        }

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.SyncUIState();
        }
    }
}
