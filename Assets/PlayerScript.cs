using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class PlayerScript : MonoBehaviour
{
    public Rigidbody2D myRigidbody;
    public float flapstrengt = 5f;
    private bool isDead = false;

    void Start()
    {
        if (myRigidbody == null)
        {
            myRigidbody = GetComponent<Rigidbody2D>();
        }
    }

    void Update()
    {
        if (isDead || Time.timeScale == 0f)
        {
            return;
        }

        bool jumpPressed = false;

        // 1. Android / mobile touch support (New Input System)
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
                        jumpPressed = true;
                        break;
                    }
                }
            }
        }

        // 2. PC mouse click support (New Input System)
        if (!jumpPressed && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                jumpPressed = true;
            }
        }

        // 3. PC keyboard Spacebar support (New Input System)
        if (!jumpPressed && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpPressed = true;
        }

        if (jumpPressed && myRigidbody != null)
        {
            myRigidbody.linearVelocity = Vector2.up * flapstrengt;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead)
        {
            return;
        }

        if (collision.gameObject.CompareTag("Pipe") || collision.gameObject.CompareTag("Ground"))
        {
            isDead = true;
            ScoreManager manager = ScoreManager.instance != null
                ? ScoreManager.instance
                : FindFirstObjectByType<ScoreManager>();

            if (manager != null)
            {
                manager.GameOver();
            }
        }
    }
}
