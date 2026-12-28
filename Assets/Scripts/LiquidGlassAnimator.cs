using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Underdamped iOS-style spring open/close animator for Liquid Glass panels, modals, and badges.
/// Always runs in unscaled time so transitions stay buttery smooth when Time.timeScale == 0.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class LiquidGlassModalFX : MonoBehaviour
{
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;

    private enum AnimPhase
    {
        Hidden,
        Opening,
        Open,
        Closing
    }

    private AnimPhase phase = AnimPhase.Hidden;
    private float currentScale = 1f;
    private float scaleVelocity = 0f;
    private float currentAlpha = 0f;
    private Action onClosedCallback;

    private const float SpringStiffness = 390f;
    private const float SpringDamping = 21.5f;
    private const float StartScale = 0.78f;
    private const float CloseTargetScale = 0.88f;

    private void Awake()
    {
        EnsureComponents();
    }

    private void EnsureComponents()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
    }

    public void Show(bool immediate = false)
    {
        EnsureComponents();
        onClosedCallback = null;
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        if (immediate)
        {
            phase = AnimPhase.Open;
            currentScale = 1f;
            scaleVelocity = 0f;
            currentAlpha = 1f;
            ApplyTransform();
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            return;
        }

        // Start spring from slightly compact scale with positive impulse for crisp iOS overshoot
        if (phase == AnimPhase.Hidden || phase == AnimPhase.Closing)
        {
            currentScale = StartScale;
            scaleVelocity = 1.6f;
            currentAlpha = Mathf.Max(0f, currentAlpha);
        }

        phase = AnimPhase.Opening;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        ApplyTransform();
    }

    public void Hide(Action onClosed = null, bool immediate = false)
    {
        EnsureComponents();
        onClosedCallback = onClosed;

        if (!gameObject.activeSelf || immediate)
        {
            phase = AnimPhase.Hidden;
            currentScale = StartScale;
            scaleVelocity = 0f;
            currentAlpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            ApplyTransform();
            gameObject.SetActive(false);
            onClosedCallback?.Invoke();
            onClosedCallback = null;
            return;
        }

        phase = AnimPhase.Closing;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void Update()
    {
        if (phase == AnimPhase.Hidden || phase == AnimPhase.Open) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.04f);

        if (phase == AnimPhase.Opening)
        {
            float force = (1f - currentScale) * SpringStiffness - scaleVelocity * SpringDamping;
            scaleVelocity += force * dt;
            currentScale += scaleVelocity * dt;
            currentAlpha = Mathf.MoveTowards(currentAlpha, 1f, dt * 7.5f);

            if (Mathf.Abs(1f - currentScale) < 0.002f && Mathf.Abs(scaleVelocity) < 0.01f && currentAlpha >= 0.999f)
            {
                currentScale = 1f;
                scaleVelocity = 0f;
                currentAlpha = 1f;
                phase = AnimPhase.Open;
            }
            ApplyTransform();
        }
        else if (phase == AnimPhase.Closing)
        {
            currentScale = Mathf.Lerp(currentScale, CloseTargetScale, Mathf.Min(1f, dt * 18f));
            currentAlpha = Mathf.MoveTowards(currentAlpha, 0f, dt * 8.5f);
            ApplyTransform();

            if (currentAlpha <= 0.005f)
            {
                currentAlpha = 0f;
                phase = AnimPhase.Hidden;
                gameObject.SetActive(false);
                Action cb = onClosedCallback;
                onClosedCallback = null;
                cb?.Invoke();
            }
        }
    }

    private void ApplyTransform()
    {
        if (rectTransform != null)
        {
            rectTransform.localScale = new Vector3(currentScale, currentScale, 1f);
        }
        if (canvasGroup != null)
        {
            canvasGroup.alpha = currentAlpha;
        }
    }
}

/// <summary>
/// Tactile iOS + Desktop button feedback:
/// - Smooth scale-down on pointer/touch down
/// - Spring-back with subtle overshoot on release
/// - Gentle lift + specular hover glow on Windows/WebGL mouse hover
/// Runs on Time.unscaledDeltaTime so buttons remain responsive when paused.
/// </summary>
public class LiquidGlassButtonFX : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image hoverOverlay;
    public bool idlePulse = false;
    public float pulseAmplitude = 0.025f;
    public float pulseSpeed = 3.6f;

    private RectTransform rectTransform;
    private Button button;
    private bool isPointerDown = false;
    private bool isHovered = false;
    private float currentScale = 1f;
    private float scaleVelocity = 0f;
    private float currentHoverAlpha = 0f;

    private const float SpringStiffness = 540f;
    private const float SpringDamping = 23f;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        isPointerDown = false;
        isHovered = false;
        currentScale = 1f;
        scaleVelocity = 0f;
        currentHoverAlpha = 0f;
        ApplyVisuals(1f);
    }

    private void OnDisable()
    {
        isPointerDown = false;
        isHovered = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        isPointerDown = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isPointerDown)
        {
            isPointerDown = false;
            // Subtle upward spring velocity kick on release
            scaleVelocity = Mathf.Max(scaleVelocity, 1.35f);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPointerDown = false;
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.04f);

        float targetScale = 1f;
        float targetHoverAlpha = 0f;

        if (isPointerDown)
        {
            targetScale = 0.92f;
            targetHoverAlpha = 0.08f;
        }
        else if (isHovered)
        {
            targetScale = 1.045f;
            targetHoverAlpha = 0.18f;
        }

        float force = (targetScale - currentScale) * SpringStiffness - scaleVelocity * SpringDamping;
        scaleVelocity += force * dt;
        currentScale += scaleVelocity * dt;
        currentHoverAlpha = Mathf.Lerp(currentHoverAlpha, targetHoverAlpha, Mathf.Min(1f, dt * 16f));

        float pulse = (idlePulse && !isPointerDown && !isHovered)
            ? 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmplitude
            : 1f;

        ApplyVisuals(currentScale * pulse);
    }

    private void ApplyVisuals(float finalScale)
    {
        if (rectTransform != null)
        {
            rectTransform.localScale = new Vector3(finalScale, finalScale, 1f);
        }
        if (hoverOverlay != null)
        {
            Color c = hoverOverlay.color;
            c.a = currentHoverAlpha;
            hoverOverlay.color = c;
        }
    }
}
