using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ScoreTrigger : MonoBehaviour
{
    private ScoreManager scoreManager;
    private bool hasScored = false;
    private int playerLayer;

    private void Start()
    {
        scoreManager = FindFirstObjectByType<ScoreManager>();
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
            scoreManager = FindFirstObjectByType<ScoreManager>() ?? ScoreManager.instance;
        }

        if (scoreManager != null)
        {
            scoreManager.AddScore(1);
#if UNITY_EDITOR
            Debug.Log($"[ScoreTrigger] Scored +1 via {collision.name} (layer: {LayerMask.LayerToName(collision.gameObject.layer)})");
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
