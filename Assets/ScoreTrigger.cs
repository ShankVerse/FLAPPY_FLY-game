using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ScoreTrigger : MonoBehaviour
{
    private ScoreManager scoreManager;
    private bool hasScored = false;
    private int playerLayer;

    private void Start()
    {
        scoreManager = FindAnyObjectByType<ScoreManager>();
        if (scoreManager == null)
        {
            scoreManager = ScoreManager.instance;
        }

        playerLayer = LayerMask.NameToLayer("Player");

        BoxCollider2D triggerCollider = GetComponent<BoxCollider2D>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasScored || collision == null)
        {
            return;
        }

        bool isPlayer =
            collision.GetComponent<PlayerScript>() != null ||
            collision.CompareTag("Player") ||
            (playerLayer != -1 && collision.gameObject.layer == playerLayer);

        if (!isPlayer)
        {
            return;
        }

        hasScored = true;

        if (scoreManager == null)
        {
            scoreManager = FindAnyObjectByType<ScoreManager>() ?? ScoreManager.instance;
        }

        if (scoreManager != null)
        {
            // Reward flying cleanly near the middle of the pipe gap!
            float gapCenterWorldY = transform.parent != null ? transform.parent.position.y + 0.42f : transform.position.y;
            bool perfectCenter = Mathf.Abs(collision.transform.position.y - gapCenterWorldY) <= 0.72f;
            scoreManager.AddScore(1, perfectCenter, collision.transform.position);
#if UNITY_EDITOR
            Debug.Log($"[ScoreTrigger] Scored +1 via {collision.name} (layer: {LayerMask.LayerToName(collision.gameObject.layer)}, perfect: {perfectCenter})");
#endif
        }
#if UNITY_EDITOR
        else
        {
            Debug.LogWarning("[ScoreTrigger] ScoreManager not found in scene!");
        }
#endif
    }
}
