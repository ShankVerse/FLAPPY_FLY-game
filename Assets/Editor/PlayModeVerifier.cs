using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Batchmode PlayMode end-to-end verifier: boots SampleScene in real Unity PlayMode
/// and exercises Launch -> Title -> Play -> Ready -> Playing -> Pause -> Settings ->
/// Resume -> GameOver -> Restart -> Main Menu, verifying zero leftover objects/errors.
/// </summary>
public static class PlayModeVerifier
{
    private const string ActiveKey = "FlappyFly_PlayModeVerifyActive";
    private const string StepKey = "FlappyFly_PlayModeVerifyStep";
    private const string StartTimeKey = "FlappyFly_PlayModeVerifyStart";

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        SessionState.SetBool(ActiveKey, true);
        SessionState.SetInt(StepKey, 0);
        SessionState.SetFloat(StartTimeKey, (float)EditorApplication.timeSinceStartup);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void OnDomainReload()
    {
        if (SessionState.GetBool(ActiveKey, false))
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(ActiveKey, false))
        {
            EditorApplication.update -= Tick;
            return;
        }

        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(StartTimeKey, 0f) > 45f)
        {
            Fail("Timed out waiting for PlayMode verification.");
            return;
        }

        if (!EditorApplication.isPlaying)
        {
            return;
        }

        int step = SessionState.GetInt(StepKey, 0);
        try
        {
            RunStep(step);
        }
        catch (Exception ex)
        {
            Fail($"Exception at step {step}: {ex}");
        }
    }

    private static void RunStep(int step)
    {
        var sm = ScoreManager.instance;
        var ui = LiquidGlassUI.Instance;
        var world = ResponsiveWorld.Instance;
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerScript>();
        var spawner = UnityEngine.Object.FindAnyObjectByType<PipeSpawner>();

        if (sm == null || ui == null || world == null || player == null || spawner == null)
        {
            return; // Wait for scene boot
        }

        switch (step)
        {
            case 0:
                Assert(sm.State == ScoreManager.GameState.Title, $"Expected Title on boot, got {sm.State}");
                Assert(Mathf.Approximately(Time.timeScale, 1f), "Expected timeScale=1 on Title");
                Assert(world.HalfWidth > 0f && world.SpawnX > world.RightEdge && world.DespawnX < world.LeftEdge, "Invalid ResponsiveWorld bounds");
                AssertExists("TitleSoundButton");
                AssertExists("TitleSettingsButton");
                AssertExists("Btn_PLAY");
                sm.StartGame();
                SessionState.SetInt(StepKey, 1);
                break;

            case 1:
                Assert(sm.State == ScoreManager.GameState.Ready, $"Expected Ready, got {sm.State}");
                AssertExists("HudPauseButton");
                AssertExists("HudSoundButton");
                sm.BeginPlaying();
                sm.AddScore(1, true, Vector3.zero);
                Assert(sm.Score == 1, $"Expected Score=1, got {sm.Score}");
                SessionState.SetInt(StepKey, 2);
                break;

            case 2:
                // Spawn a dummy pipe to verify Restart cleans all pipes up
                if (spawner.PipePair != null)
                {
                    UnityEngine.Object.Instantiate(spawner.PipePair, Vector3.zero, Quaternion.identity);
                }
                sm.TogglePause();
                Assert(sm.State == ScoreManager.GameState.Paused, $"Expected Paused, got {sm.State}");
                Assert(Mathf.Approximately(Time.timeScale, 0f), "Expected timeScale=0 when Paused");
                AssertExists("Btn_RESUME");
                AssertExists("Btn_RESTART");
                AssertExists("Btn_MAIN MENU");
                AssertExists("PauseSettingsButton");
                ui.OpenSettings();
                Assert(ui.IsSettingsOpen, "Expected Settings modal open");
                AssertExists("SettingsCloseButton");
                AssertExists("Btn_DONE");
                ui.CloseSettings(true);
                Assert(!ui.IsSettingsOpen, "Expected Settings modal closed");
                sm.ResumeGame();
                Assert(sm.State == ScoreManager.GameState.Playing, $"Expected Playing after Resume, got {sm.State}");
                Assert(Mathf.Approximately(Time.timeScale, 1f), "Expected timeScale=1 after Resume");
                SessionState.SetInt(StepKey, 3);
                break;

            case 3:
                sm.GameOver();
                Assert(sm.State == ScoreManager.GameState.GameOver, $"Expected GameOver, got {sm.State}");
                AssertExists("Btn_PLAY AGAIN");
                AssertExists("Btn_MENU");
                sm.RestartGame();
                SessionState.SetInt(StepKey, 4);
                break;

            case 4:
                Assert(sm.State == ScoreManager.GameState.Ready, $"Expected Ready after Restart, got {sm.State}");
                Assert(Mathf.Approximately(Time.timeScale, 1f), "Expected timeScale=1 after Restart");
                Assert(sm.Score == 0, $"Expected Score=0 after Restart, got {sm.Score}");
                var leftoverPipes = UnityEngine.Object.FindObjectsByType<PipeMove>();
                Assert(leftoverPipes.Length == 0, $"Expected 0 leftover pipes after Restart, found {leftoverPipes.Length}");
                sm.GoToTitle();
                SessionState.SetInt(StepKey, 5);
                break;

            case 5:
                Assert(sm.State == ScoreManager.GameState.Title, $"Expected Title after GoToTitle, got {sm.State}");
                Assert(Mathf.Approximately(Time.timeScale, 1f), "Expected timeScale=1 after GoToTitle");
                Debug.Log("[PlayModeVerifier] ALL END-TO-END PLAYMODE CHECKS PASSED!");
                SessionState.SetBool(ActiveKey, false);
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                if (Application.isBatchMode) EditorApplication.Exit(0);
                break;
        }
    }

    private static void Assert(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException(msg);
    }

    private static void AssertExists(string goName)
    {
        if (GameObject.Find(goName) == null)
        {
            throw new InvalidOperationException($"Expected active UI object '{goName}' not found.");
        }
    }

    private static void Fail(string msg)
    {
        Debug.LogError($"[PlayModeVerifier] FAILED: {msg}");
        SessionState.SetBool(ActiveKey, false);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
