using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;
    public int PlayerScore = 0;
    public Text scoreText;
    public GameObject gameOverPanel;
    public GameObject startPanel; 

    private void Awake()
    {
        instance = this;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        
        if (startPanel != null)
        {
            startPanel.SetActive(true);
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    public void StartGame()
    {
        if (startPanel != null) startPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void AddScore(int scoreToAdd)
    {
        PlayerScore = PlayerScore + scoreToAdd;
        scoreText.text = PlayerScore.ToString();
    }

    public void GameOver()
    {
        gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}