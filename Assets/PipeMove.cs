using UnityEngine;

public class PipeMove : MonoBehaviour
{
    public float speed = 2f;
    private bool hasScored = false;

    void Update()
    {
        transform.position += Vector3.left * speed * Time.deltaTime;

        if (!hasScored && transform.position.x < 0f)
        {
            hasScored = true;
            ScoreManager.instance.AddScore(1);
        }

        if (transform.position.x <= -10)
        {
            Destroy(gameObject);
        }
    }
}
