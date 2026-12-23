using UnityEngine;

public class PipeSpawner : MonoBehaviour
{
    public GameObject PipePair;
    public float SpawnTime = 2f;
    private float Timer = 0f;

    void Update()
    {
        if (Time.timeScale == 0f || PipePair == null)
        {
            return;
        }

        Timer += Time.deltaTime;
        if (Timer >= SpawnTime)
        {
            Timer = 0f;
            float randomY = Random.Range(-0.8f, 0.8f);
            Vector3 pos = new Vector3(transform.position.x, randomY, 0f);
            Instantiate(PipePair, pos, Quaternion.identity);
        }
    }
}
