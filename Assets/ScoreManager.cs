using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour
{
    public enum GameState
    {
        Title,
        Ready,
        Playing,
        Paused,
        GameOver
    }

    public static ScoreManager instance;

    public Text scoreText;
    public Text highScoreText;
    public GameObject gameOverPanel;
    public GameObject startPanel;

    public GameState State { get; private set; } = GameState.Title;
    public int Score { get; private set; } = 0;
    public int HighScore { get; private set; } = 0;
    public int GamesPlayed { get; private set; } = 0;
    public int TotalPipesCleared { get; private set; } = 0;
    public int CurrentStreak { get; private set; } = 0;
    public bool IsNewBest { get; private set; } = false;

    // Progressive difficulty curve (fair start, thrilling ramp)
    public float CurrentPipeSpeed => 4.8f + Mathf.Min(3.0f, Score * 0.06f);
    public float CurrentSpawnInterval => Mathf.Max(1.18f, 1.65f - Score * 0.012f);

    private const string HighScoreKey = "HighScore";
    private const string GamesPlayedKey = "FlappyFly_GamesPlayed";
    private const string TotalPipesKey = "FlappyFly_TotalPipes";

    private GameState stateBeforePause = GameState.Playing;
    private int lastAnnouncedMedalTier = 0;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        Time.timeScale = 1f;
        HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        GamesPlayed = PlayerPrefs.GetInt(GamesPlayedKey, 0);
        TotalPipesCleared = PlayerPrefs.GetInt(TotalPipesKey, 0);
        EnsureScoreTextReference();
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    void Start()
    {
        EnsureScoreTextReference();
        if (scoreText != null) scoreText.text = "0";
        UpdateHighScoreUI();
        SetState(GameState.Title);
        ResponsiveWorld.Instance?.ResetToMorningImmediate();
    }

    public void SyncUIState()
    {
        LiquidGlassUI.Instance?.ApplyState(State);
    }

    private void SetState(GameState newState)
    {
        State = newState;

        switch (newState)
        {
            case GameState.Title:
            case GameState.Ready:
            case GameState.Playing:
            case GameState.GameOver:
                Time.timeScale = 1f;
                break;
            case GameState.Paused:
                Time.timeScale = 0f;
                break;
        }

        if (LiquidGlassUI.Instance != null)
        {
            if (startPanel != null) startPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            LiquidGlassUI.Instance.ApplyState(newState);
        }
        else
        {
            if (startPanel != null) startPanel.SetActive(newState == GameState.Title);
            if (gameOverPanel != null) gameOverPanel.SetActive(newState == GameState.GameOver);
        }
    }

    private void EnsureScoreTextReference()
    {
        if (scoreText != null) return;
        GameObject scoreObj = GameObject.Find("PlayerScore");
        if (scoreObj != null)
        {
            scoreText = scoreObj.GetComponent<Text>();
        }
    }

    public void StartGame()
    {
        if (State == GameState.Title)
        {
            SetState(GameState.Ready);
        }
    }

    public void BeginPlaying()
    {
        if (State != GameState.Ready) return;
        Score = 0;
        CurrentStreak = 0;
        IsNewBest = false;
        lastAnnouncedMedalTier = 0;
        if (scoreText != null) scoreText.text = "0";
        SetState(GameState.Playing);
    }

    public void AddScore(int scoreToAdd = 1)
    {
        AddScore(scoreToAdd, false, Vector3.zero);
    }

    public void AddScore(int scoreToAdd, bool perfectCenter, Vector3 popupWorldPos)
    {
        if (State != GameState.Playing) return;

        Score += scoreToAdd;
        CurrentStreak += scoreToAdd;
        TotalPipesCleared += scoreToAdd;
        PlayerPrefs.SetInt(TotalPipesKey, TotalPipesCleared);

        EnsureScoreTextReference();
        if (scoreText != null)
        {
            scoreText.text = Score.ToString();
        }

        bool justBeatBest = false;
        if (Score > HighScore)
        {
            if (!IsNewBest && HighScore > 0)
            {
                justBeatBest = true;
            }
            IsNewBest = true;
            HighScore = Score;
            PlayerPrefs.SetInt(HighScoreKey, HighScore);
            UpdateHighScoreUI();
        }

        PlayerPrefs.Save();

        ResponsiveWorld.Instance?.SetScoreProgress(Score);

        SoundManager.Instance?.PlayScore(CurrentStreak);
        if (popupWorldPos != Vector3.zero)
        {
            JuiceFX.Instance?.BurstScore(popupWorldPos, perfectCenter);
            if (perfectCenter)
            {
                LiquidGlassUI.Instance?.SpawnFloatingPopup(popupWorldPos + Vector3.up * 0.65f, "PERFECT!", new Color(1f, 0.90f, 0.28f), 46);
            }
            else
            {
                LiquidGlassUI.Instance?.SpawnFloatingPopup(popupWorldPos + Vector3.up * 0.55f, $"+{scoreToAdd}", Color.white, 42);
            }
        }

        if (justBeatBest)
        {
            SoundManager.Instance?.PlayNewBest();
            JuiceFX.Instance?.BurstConfetti(popupWorldPos != Vector3.zero ? popupWorldPos : Vector3.zero);
            LiquidGlassUI.Instance?.TriggerFlash(new Color(1f, 0.88f, 0.35f), 0.22f);
            LiquidGlassUI.Instance?.SpawnFloatingPopup(popupWorldPos + Vector3.up * 1.25f, "NEW BEST!", new Color(1f, 0.84f, 0.20f), 50);
        }

        int tier = GetMedalTier(Score);
        if (tier > lastAnnouncedMedalTier)
        {
            lastAnnouncedMedalTier = tier;
            SoundManager.Instance?.PlayMedal();
            LiquidGlassUI.Instance?.SpawnFloatingPopup(popupWorldPos + Vector3.up * 1.15f, $"{GetMedalName(tier)} MEDAL!", new Color(0.55f, 0.95f, 1f), 44);
        }

        LiquidGlassUI.Instance?.UpdateScoreDisplay(Score, HighScore, CurrentStreak, true);
    }

    public void TogglePause()
    {
        if (State == GameState.Playing || State == GameState.Ready)
        {
            stateBeforePause = State;
            SetState(GameState.Paused);
        }
        else if (State == GameState.Paused)
        {
            ResumeGame();
        }
    }

    public void ResumeGame()
    {
        if (State == GameState.Paused)
        {
            GameState resumeTo = (stateBeforePause == GameState.Ready) ? GameState.Ready : GameState.Playing;
            SetState(resumeTo);
        }
    }

    public void GameOver()
    {
        if (State == GameState.GameOver) return;

        GamesPlayed++;
        PlayerPrefs.SetInt(GamesPlayedKey, GamesPlayed);
        PlayerPrefs.Save();

        SetState(GameState.GameOver);
    }

    public void RestartGame()
    {
        ResetWorldAndRunState();
        SetState(GameState.Ready);
    }

    public void GoToTitle()
    {
        ResetWorldAndRunState();
        SetState(GameState.Title);
    }

    public void ResetAllProgress()
    {
        HighScore = 0;
        GamesPlayed = 0;
        TotalPipesCleared = 0;
        IsNewBest = false;
        PlayerPrefs.SetInt(HighScoreKey, 0);
        PlayerPrefs.SetInt(GamesPlayedKey, 0);
        PlayerPrefs.SetInt(TotalPipesKey, 0);
        PlayerPrefs.Save();
        UpdateHighScoreUI();
        LiquidGlassUI.Instance?.RefreshStatsAndSettings();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE_WIN
        Application.Quit();
#endif
    }

    private void ResetWorldAndRunState()
    {
        Time.timeScale = 1f;
        Score = 0;
        CurrentStreak = 0;
        IsNewBest = false;
        lastAnnouncedMedalTier = 0;
        stateBeforePause = GameState.Playing;

        EnsureScoreTextReference();
        if (scoreText != null) scoreText.text = "0";
        UpdateHighScoreUI();

        PipeSpawner spawner = FindAnyObjectByType<PipeSpawner>();
        if (spawner != null) spawner.ResetSpawner();

        PlayerScript player = FindAnyObjectByType<PlayerScript>();
        if (player != null) player.ResetPlayer();

        JuiceFX.Instance?.ResetFX();
        SoundManager.Instance?.StopAllSFX();
        ResponsiveWorld.Instance?.ResetToMorningImmediate();
        LiquidGlassUI.Instance?.ResetTransientUI();
    }

    void UpdateHighScoreUI()
    {
        if (highScoreText != null)
        {
            highScoreText.text = "BestScore: " + HighScore.ToString();
        }
    }

    public static int GetMedalTier(int score)
    {
        if (score >= 50) return 4;
        if (score >= 30) return 3;
        if (score >= 15) return 2;
        if (score >= 5) return 1;
        return 0;
    }

    public static string GetMedalName(int tier)
    {
        switch (tier)
        {
            case 1: return "BRONZE";
            case 2: return "SILVER";
            case 3: return "GOLD";
            case 4: return "PLATINUM";
            default: return "NONE";
        }
    }
}
