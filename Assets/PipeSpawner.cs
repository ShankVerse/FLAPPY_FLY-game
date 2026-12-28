using UnityEngine;

public class PipeSpawner : MonoBehaviour
{
    public GameObject PipePair;
    public float SpawnTime = 1.65f;

    private float timer = 0f;
    private bool firstPipeSpawned = false;
    private float lastGapY = 0f;

    public void ResetSpawner()
    {
        timer = 0f;
        firstPipeSpawned = false;
        lastGapY = 0f;

        PipeMove[] activePipes = FindObjectsByType<PipeMove>();
        for (int i = 0; i < activePipes.Length; i++)
        {
            if (activePipes[i] != null)
            {
                activePipes[i].gameObject.SetActive(false);
                Destroy(activePipes[i].gameObject);
            }
        }
    }

    void Update()
    {
        if (PipePair == null) return;
        if (ScoreManager.instance != null && ScoreManager.instance.State != ScoreManager.GameState.Playing)
        {
            if (ScoreManager.instance.State == ScoreManager.GameState.Ready ||
                ScoreManager.instance.State == ScoreManager.GameState.Title)
            {
                timer = 0f;
                firstPipeSpawned = false;
                lastGapY = 0f;
            }
            return;
        }

        float interval = firstPipeSpawned
            ? (ScoreManager.instance != null ? ScoreManager.instance.CurrentSpawnInterval : SpawnTime)
            : 0.45f; // Quick first pipe so gameplay feels snappy right after first flap

        timer += Time.deltaTime;
        if (timer >= interval)
        {
            timer = 0f;
            firstPipeSpawned = true;

            // Smooth bounded gap variation so consecutive pipes are always fair and fun
            float delta = Random.Range(-1.15f, 1.15f);
            float randomY = Mathf.Clamp(lastGapY + delta, -0.82f, 0.78f);
            if (Mathf.Abs(randomY - lastGapY) < 0.28f)
            {
                randomY = Mathf.Clamp(lastGapY + (randomY >= 0f ? -0.55f : 0.55f), -0.82f, 0.78f);
            }
            lastGapY = randomY;

            float spawnX = ResponsiveWorld.Instance != null ? ResponsiveWorld.Instance.SpawnX : transform.position.x;
            Instantiate(PipePair, new Vector3(spawnX, randomY, 0f), Quaternion.identity);
        }
    }
}
