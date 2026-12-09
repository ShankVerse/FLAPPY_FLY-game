using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;

    public Text scoreText;
    public Text highScoreText;
    public GameObject gameOverPanel;
    public GameObject startPanel;

    private int score = 0;
    private int highScore = 0;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    void Start()
    {
        Time.timeScale = 0f; // START nokke varaku bird kindha padakunda pause chestundi
        if (startPanel != null)
            startPanel.SetActive(true);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (scoreText != null)
            scoreText.text = score.ToString();
        UpdateHighScoreUI();
    }

    public void StartGame()
    {
        if (startPanel != null)
            startPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void AddScore(int amount = 1)
    {
        score += amount;
        if (scoreText != null)
            scoreText.text = score.ToString();

        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
            UpdateHighScoreUI();
        }
    }

    public void GameOver()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void UpdateHighScoreUI()
    {
        if (highScoreText != null)
            highScoreText.text = "BestScore: " + highScore.ToString();
    }
}