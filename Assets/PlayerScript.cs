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
        if (isDead) return;

        bool jumpPressed = false;

        // 1. Android Mobile Screen Touch support
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            // UI buttons (Start / Restart) meeda tap chesinappudu bird jump avvakunda check chestundi
            int touchId = Touchscreen.current.primaryTouch.touchId.ReadValue();
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touchId))
            {
                jumpPressed = true;
            }
        }
        // 2. PC Editor Mouse Click support
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                jumpPressed = true;
            }
        }
        // 3. PC Editor Spacebar support
        else if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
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
        if (isDead) return;

        if (collision.gameObject.CompareTag("Pipe") || collision.gameObject.CompareTag("Ground"))
        {
            isDead = true;
            if (ScoreManager.instance != null)
            {
                ScoreManager.instance.GameOver();
            }
        }
    }
}