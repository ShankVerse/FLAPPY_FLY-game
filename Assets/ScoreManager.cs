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

        Time.timeScale = 0f; // Pause until player presses Start
        if (startPanel != null)
            startPanel.SetActive(true);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (scoreText != null)
            scoreText.text = score.ToString();
        UpdateHighScoreUI();
    }

    private void EnsureScoreTextReference()
    {
        if (scoreText != null)
        {
            return;
        }

        GameObject scoreObj = GameObject.Find("PlayerScore");
        if (scoreObj != null)
        {
            scoreText = scoreObj.GetComponent<Text>();
        }
    }

    public void StartGame()
    {
        if (startPanel != null)
            startPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void AddScore(int scoreToAdd = 1)
    {
        score += scoreToAdd;
        EnsureScoreTextReference();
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
