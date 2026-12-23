using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class PlayerScript : MonoBehaviour
{
    public Rigidbody2D myRigidbody;
    public float flapstrengt = 5f;

    private bool isDead = false;
    private float baseGravityScale = 1.9f;
    private float effectiveFlapStrength = 7.4f;
    private Vector3 baseScale = new Vector3(0.74f, 0.74f, 1f);
    private Vector3 squashScale = Vector3.one;
    private float bobTime = 0f;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        if (myRigidbody == null)
        {
            myRigidbody = GetComponent<Rigidbody2D>();
        }
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = 2; // Always render crisply in front of pipes & parallax
        }

        // Sleeker bird proportions for mobile landscape readability and fair pipe gaps
        transform.localScale = baseScale;
        squashScale = baseScale;

        // Snappier arcade feel (falls crisply, responds immediately to taps)
        effectiveFlapStrength = Mathf.Max(flapstrengt, 7.6f);
        baseGravityScale = 2.0f;

        if (myRigidbody != null)
        {
            myRigidbody.gravityScale = 0f;
            myRigidbody.linearVelocity = Vector2.zero;
            myRigidbody.freezeRotation = true;
        }

        float startX = ResponsiveWorld.Instance != null ? ResponsiveWorld.Instance.PlayerAnchorX : -2.6f;
        transform.position = new Vector3(startX, 0.35f, 0f);
    }

    void Update()
    {
        ScoreManager sm = GetScoreManager();
        ScoreManager.GameState state = sm != null ? sm.State : ScoreManager.GameState.Playing;

        // Smooth squash-and-stretch recovery
        squashScale = Vector3.Lerp(squashScale, baseScale, Mathf.Min(1f, Time.unscaledDeltaTime * 12f));
        transform.localScale = squashScale;

        if (state == ScoreManager.GameState.Paused)
        {
            return;
        }

        // Title or Ready: gentle floating hover bob on the left third of the screen
        if (state == ScoreManager.GameState.Title || state == ScoreManager.GameState.Ready)
        {
            bobTime += Time.unscaledDeltaTime;
            float anchorX = ResponsiveWorld.Instance != null ? ResponsiveWorld.Instance.PlayerAnchorX : -2.6f;
            float bobY = 0.35f + Mathf.Sin(bobTime * 3.1f) * 0.28f;
            transform.position = new Vector3(anchorX, bobY, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(bobTime * 3.1f) * 6f);
            if (myRigidbody != null)
            {
                myRigidbody.gravityScale = 0f;
                myRigidbody.linearVelocity = Vector2.zero;
            }

            // On Title screen, pressing Space starts cleanly; on Ready screen, first tap/Space immediately launches & flaps!
            if (state == ScoreManager.GameState.Title)
            {
                if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                {
                    SoundManager.Instance?.PlayButton();
                    sm?.StartGame();
                }
                return;
            }

            if (WasJumpPressed())
            {
                sm?.BeginPlaying();
                DoFlap();
            }
            return;
        }

        // Dead: tumble gracefully + Space quick restart
        if (isDead || state == ScoreManager.GameState.GameOver)
        {
            float targetZ = -80f;
            float z = Mathf.LerpAngle(transform.eulerAngles.z, targetZ, Mathf.Min(1f, Time.deltaTime * 6f));
            transform.rotation = Quaternion.Euler(0f, 0f, z);

            if (state == ScoreManager.GameState.GameOver && Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                sm?.RestartGame();
            }
            return;
        }

        // Active Gameplay
        if (WasJumpPressed())
        {
            DoFlap();
        }

        // Smooth velocity-driven bird tilt rotation
        if (myRigidbody != null)
        {
            float vy = myRigidbody.linearVelocity.y;
            float targetAngle = Mathf.Clamp(vy * 5.2f, -68f, 26f);
            float z = Mathf.LerpAngle(transform.eulerAngles.z, targetAngle, Mathf.Min(1f, Time.deltaTime * 11f));
            transform.rotation = Quaternion.Euler(0f, 0f, z);

            // Prevent cheesing by flying above the top screen ceiling
            float ceilingY = (ResponsiveWorld.Instance != null ? ResponsiveWorld.Instance.TopEdge : 5.3f) - 0.42f;
            if (transform.position.y > ceilingY)
            {
                Vector3 p = transform.position;
                p.y = ceilingY;
                transform.position = p;
                if (myRigidbody.linearVelocity.y > 0f)
                {
                    myRigidbody.linearVelocity = new Vector2(myRigidbody.linearVelocity.x, 0f);
                }
            }
        }
    }

    private void DoFlap()
    {
        if (myRigidbody == null) return;
        myRigidbody.gravityScale = baseGravityScale;
        myRigidbody.linearVelocity = Vector2.up * effectiveFlapStrength;
        squashScale = new Vector3(baseScale.x * 1.18f, baseScale.y * 0.86f, 1f);
        SoundManager.Instance?.PlayFlap();
        JuiceFX.Instance?.BurstFlap(transform.position);
    }

    private bool WasJumpPressed()
    {
        // 1. Android / mobile multi-touch support (New Input System)
        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (touch.press.wasPressedThisFrame)
                {
                    int touchId = touch.touchId.ReadValue();
                    if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touchId))
                    {
                        return true;
                    }
                }
            }
        }

        // 2. PC mouse click support
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                return true;
            }
        }

        // 3. PC keyboard Space / Up Arrow support
        if (Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame))
        {
            return true;
        }

        return false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return;
        ScoreManager sm = GetScoreManager();
        if (sm != null && sm.State != ScoreManager.GameState.Playing) return;

        if (collision.gameObject.CompareTag("Pipe") || collision.gameObject.CompareTag("Ground"))
        {
            isDead = true;
            if (animator != null) animator.speed = 0f;
            if (myRigidbody != null)
            {
                myRigidbody.linearVelocity = new Vector2(-1.6f, 3.2f);
            }
            SoundManager.Instance?.PlayHit();
            JuiceFX.Instance?.BurstCrash(transform.position);
            JuiceFX.Instance?.ShakeCamera(0.28f, 0.28f);
            LiquidGlassUI.Instance?.TriggerFlash(Color.white, 0.42f);

            StartCoroutine(ShowGameOverDelayed(sm));
        }
    }

    private IEnumerator ShowGameOverDelayed(ScoreManager sm)
    {
        yield return new WaitForSecondsRealtime(0.42f);
        if (sm != null)
        {
            sm.GameOver();
        }
    }

    private static ScoreManager GetScoreManager()
    {
        return ScoreManager.instance != null
            ? ScoreManager.instance
            : FindAnyObjectByType<ScoreManager>();
    }
}
