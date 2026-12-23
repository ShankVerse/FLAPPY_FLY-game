using UnityEngine;

public class PipeMove : MonoBehaviour
{
    public float speed = 5f;

    void Update()
    {
        if (ScoreManager.instance != null && ScoreManager.instance.State != ScoreManager.GameState.Playing)
        {
            return;
        }

        float moveSpeed = ScoreManager.instance != null ? ScoreManager.instance.CurrentPipeSpeed : speed;
        transform.position += Vector3.left * moveSpeed * Time.deltaTime;

        float despawnX = ResponsiveWorld.Instance != null ? ResponsiveWorld.Instance.DespawnX : -14f;
        if (transform.position.x <= despawnX)
        {
            Destroy(gameObject);
        }
    }
}
