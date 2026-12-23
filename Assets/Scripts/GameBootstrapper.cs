using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically boots ResponsiveWorld, SoundManager, JuiceFX, and LiquidGlassUI
/// when SampleScene loads — zero fragile scene YAML edits required!
/// </summary>
public static class GameBootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeGameSystems()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene")
        {
            return;
        }

        // Crisp 60+ fps on mobile Android
        Application.targetFrameRate = 60;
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
