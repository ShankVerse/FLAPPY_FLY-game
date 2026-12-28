using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight particle bursts (flap feathers, score sparkles, confetti, crash dust)
/// and camera micro-shake for juicy arcade game feel, with clean reset and toggle support.
/// </summary>
public class JuiceFX : MonoBehaviour
{
    public static JuiceFX Instance { get; private set; }

    private const string ShakePrefKey = "FlappyFly_ScreenShake";

    public bool ScreenShakeEnabled { get; private set; } = true;

    private struct ParticleItem
    {
        public GameObject go;
        public SpriteRenderer sr;
        public Vector2 velocity;
        public float life;
        public float maxLife;
        public float spin;
        public float gravity;
        public float startScale;
        public Color baseColor;
    }

    private readonly List<ParticleItem> active = new List<ParticleItem>(64);
    private Transform cameraTransform;
    private Vector3 cameraBaseLocalPos;
    private float shakeIntensity = 0f;
    private float shakeDuration = 0f;
    private float shakeTimer = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ScreenShakeEnabled = PlayerPrefs.GetInt(ShakePrefKey, 1) == 1;

        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            cameraBaseLocalPos = cameraTransform.localPosition;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetScreenShakeEnabled(bool enabled)
    {
        ScreenShakeEnabled = enabled;
        PlayerPrefs.SetInt(ShakePrefKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (!enabled && cameraTransform != null)
        {
            shakeTimer = 0f;
            cameraTransform.localPosition = cameraBaseLocalPos;
        }
    }

    public void SetCameraBasePosition(Vector3 pos)
    {
        cameraBaseLocalPos = pos;
        if (cameraTransform != null && shakeTimer <= 0f)
        {
            cameraTransform.localPosition = pos;
        }
    }

    public void ResetFX()
    {
        shakeTimer = 0f;
        shakeIntensity = 0f;
        shakeDuration = 0f;
        if (cameraTransform != null)
        {
            cameraTransform.localPosition = cameraBaseLocalPos;
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i].go != null)
            {
                Destroy(active[i].go);
            }
        }
        active.Clear();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (cameraTransform != null && shakeTimer > 0f)
        {
            shakeTimer -= dt;
            if (shakeTimer <= 0f)
            {
                cameraTransform.localPosition = cameraBaseLocalPos;
            }
            else
            {
                float strength = shakeIntensity * (shakeTimer / shakeDuration);
                cameraTransform.localPosition = cameraBaseLocalPos + new Vector3(
                    Random.Range(-strength, strength),
                    Random.Range(-strength, strength),
                    0f
                );
            }
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            ParticleItem p = active[i];
            p.life += dt;
            if (p.life >= p.maxLife || p.go == null)
            {
                if (p.go != null) Destroy(p.go);
                active.RemoveAt(i);
                continue;
            }

            float t = p.life / p.maxLife;
            p.velocity.y -= p.gravity * dt;
            p.go.transform.position += new Vector3(p.velocity.x, p.velocity.y, 0f) * dt;
            p.go.transform.Rotate(0f, 0f, p.spin * dt);
            p.go.transform.localScale = Vector3.one * (p.startScale * Mathf.Lerp(1f, 0.15f, t));
            Color c = p.baseColor;
            c.a *= (1f - t * t);
            p.sr.color = c;
            active[i] = p;
        }
    }

    public void ShakeCamera(float intensity = 0.22f, float duration = 0.24f)
    {
        if (!ScreenShakeEnabled) return;
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            cameraBaseLocalPos = cameraTransform.localPosition;
        }
        shakeIntensity = intensity;
        shakeDuration = duration;
        shakeTimer = duration;
    }

    public void BurstFlap(Vector3 position)
    {
        Sprite circle = ProceduralAssets.GetParticleCircleSprite();
        for (int i = 0; i < 6; i++)
        {
            Vector2 vel = new Vector2(Random.Range(-3.2f, -0.8f), Random.Range(-1.4f, 0.6f));
            Color col = Color.Lerp(new Color(1f, 1f, 1f, 0.85f), new Color(1f, 0.94f, 0.65f, 0.8f), Random.value);
            SpawnParticle(position + new Vector3(-0.3f, -0.25f, 0f), circle, vel, Random.Range(0.26f, 0.42f), Random.Range(0.14f, 0.26f), 2.5f, 0f, col, 6);
        }
    }

    public void BurstScore(Vector3 position, bool perfectCenter)
    {
        Sprite sparkle = ProceduralAssets.GetSparkleSprite();
        int count = perfectCenter ? 14 : 8;
        for (int i = 0; i < count; i++)
        {
            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            float spd = Random.Range(2.2f, perfectCenter ? 5.2f : 3.8f);
            Vector2 vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
            Color col = perfectCenter
                ? Color.Lerp(new Color(1f, 0.92f, 0.35f, 1f), new Color(0.55f, 0.96f, 1f, 1f), Random.value)
                : Color.Lerp(new Color(0.75f, 0.98f, 1f, 0.95f), Color.white, Random.value);
            SpawnParticle(position, sparkle, vel, Random.Range(0.4f, 0.68f), Random.Range(0.20f, 0.34f), 2.2f, Random.Range(-180f, 180f), col, 8);
        }
    }

    public void BurstConfetti(Vector3 position)
    {
        Sprite sparkle = ProceduralAssets.GetSparkleSprite();
        Color[] palette =
        {
            new Color(1f, 0.84f, 0.20f, 1f),
            new Color(0.25f, 0.92f, 1f, 1f),
            new Color(1f, 0.42f, 0.68f, 1f),
            new Color(0.45f, 1f, 0.58f, 1f),
            new Color(1f, 1f, 1f, 1f)
        };
        for (int i = 0; i < 28; i++)
        {
            Vector2 vel = new Vector2(Random.Range(-5.5f, 5.5f), Random.Range(2.5f, 7.5f));
            Color col = palette[i % palette.Length];
            SpawnParticle(position, sparkle, vel, Random.Range(0.85f, 1.35f), Random.Range(0.22f, 0.38f), 9.5f, Random.Range(-360f, 360f), col, 9);
        }
    }

    public void BurstCrash(Vector3 position)
    {
        Sprite circle = ProceduralAssets.GetParticleCircleSprite();
        for (int i = 0; i < 16; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(1.5f, 5.5f);
            Vector2 vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
            Color col = (i % 2 == 0) ? new Color(1f, 0.88f, 0.32f, 0.95f) : new Color(1f, 1f, 1f, 0.88f);
            SpawnParticle(position, circle, vel, Random.Range(0.35f, 0.65f), Random.Range(0.18f, 0.34f), 6.0f, 0f, col, 8);
        }
    }

    private void SpawnParticle(Vector3 pos, Sprite sprite, Vector2 vel, float maxLife, float scale, float gravity, float spin, Color color, int sortingOrder)
    {
        if (active.Count >= 80) return;
        GameObject go = new GameObject("FXParticle");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        active.Add(new ParticleItem
        {
            go = go,
            sr = sr,
            velocity = vel,
            life = 0f,
            maxLife = maxLife,
            spin = spin,
            gravity = gravity,
            startScale = scale,
            baseColor = color
        });
    }
}
