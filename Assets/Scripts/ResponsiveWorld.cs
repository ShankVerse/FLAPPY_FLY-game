using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fixes mobile landscape aspect ratios across 16:9, 18:9, 19.5:9, 20:9, 21:9 phones and 4:3 tablets.
/// Builds full-bleed scrolling parallax layers (sky gradient, sun/moon, twinkling stars, clouds,
/// mountains, bushes, seamless ground) reusing the project's existing art sprites, and smoothly
/// transitions Day -> Golden Hour -> Dusk -> Night -> Dawn as the player's score rises.
/// </summary>
public class ResponsiveWorld : MonoBehaviour
{
    public static ResponsiveWorld Instance { get; private set; }

    public Camera MainCam { get; private set; }
    public float HalfWidth { get; private set; } = 9.5f;
    public float HalfHeight { get; private set; } = 5.3f;
    public float LeftEdge => CamCenterX - HalfWidth;
    public float RightEdge => CamCenterX + HalfWidth;
    public float TopEdge => CamCenterY + HalfHeight;
    public float BottomEdge => CamCenterY - HalfHeight;
    public float CamCenterX { get; private set; } = -0.05f;
    public float CamCenterY { get; private set; } = 0.03f;
    public float SpawnX => RightEdge + 2.2f;
    public float DespawnX => LeftEdge - 3.2f;
    public float PlayerAnchorX => Mathf.Clamp(-HalfWidth * 0.34f, -4.0f, -2.1f);
    public float GroundTopY { get; private set; } = -3.335f;
    public string SkyPhaseName { get; private set; } = "DAY";

    private const float BaseOrthoSize = 5.3f;
    private const float MinWorldHalfWidth = 7.8f;

    private int lastScreenW = -1;
    private int lastScreenH = -1;

    private SpriteRenderer skyRenderer;
    private Texture2D skyTex;
    private SpriteRenderer celestialRenderer;
    private SpriteRenderer celestialGlowRenderer;
    private readonly List<SpriteRenderer> starRenderers = new List<SpriteRenderer>();
    private readonly List<float> starPhases = new List<float>();

    private ParallaxStrip cloudsFarStrip;
    private ParallaxStrip cloudsNearStrip;
    private ParallaxStrip mountainsStrip;
    private ParallaxStrip bushesStrip;
    private ParallaxStrip groundStrip;

    private BoxCollider2D groundCollider;
    private SpriteRenderer groundSubFill;
    private float currentCycleT = 0f;
    private float targetCycleT = 0f;
    private Color lastTopCol;
    private Color lastMidCol;
    private Color lastBotCol;

    private class ParallaxStrip
    {
        public readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();
        public float tileWidth;
        public float speedMultiplier;
        public float y;
        public float scale;
        public int sortingOrder;
        public Transform root;
        public Sprite sprite;

        public void Rebuild(float minTotalWidth)
        {
            if (sprite == null) return;
            float spriteW = sprite.bounds.size.x * scale;
            if (spriteW <= 0.01f) return;
            tileWidth = spriteW;

            int needed = Mathf.Max(3, Mathf.CeilToInt((minTotalWidth + spriteW * 2f) / spriteW) + 1);
            while (tiles.Count < needed)
            {
                GameObject go = new GameObject($"Tile_{tiles.Count}");
                go.transform.SetParent(root, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = sortingOrder;
                go.transform.localScale = Vector3.one * scale;
                tiles.Add(sr);
            }

            float startX = -needed * 0.5f * tileWidth;
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].gameObject.SetActive(i < needed);
                if (i < needed)
                {
                    tiles[i].transform.localPosition = new Vector3(startX + i * tileWidth, y, 0f);
                }
            }
        }

        public void Scroll(float dx, float leftBound)
        {
            if (tiles.Count == 0 || tileWidth <= 0.01f) return;
            float maxRight = float.MinValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                if (!tiles[i].gameObject.activeSelf) continue;
                Vector3 p = tiles[i].transform.localPosition;
                p.x += dx * speedMultiplier;
                tiles[i].transform.localPosition = p;
                if (p.x > maxRight) maxRight = p.x;
            }

            for (int i = 0; i < tiles.Count; i++)
            {
                if (!tiles[i].gameObject.activeSelf) continue;
                Vector3 p = tiles[i].transform.localPosition;
                if (p.x + tileWidth * 0.5f < leftBound)
                {
                    p.x = maxRight + tileWidth;
                    maxRight = p.x;
                    tiles[i].transform.localPosition = p;
                }
            }
        }

        public void SetTint(Color c)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].color = c;
            }
        }
    }

    private struct SkyPreset
    {
        public string label;
        public Color top;
        public Color mid;
        public Color bot;
        public Color cloudTint;
        public Color mountainTint;
        public Color bushTint;
        public Color groundTint;
        public Color celestialColor;
        public float starAlpha;
    }

    private static readonly SkyPreset[] Presets =
    {
        new SkyPreset
        {
            label = "MORNING",
            top = new Color(0.16f, 0.56f, 0.96f),
            mid = new Color(0.46f, 0.80f, 0.99f),
            bot = new Color(0.84f, 0.96f, 1.00f),
            cloudTint = new Color(1.00f, 1.00f, 1.00f, 0.94f),
            mountainTint = new Color(0.76f, 0.90f, 0.98f, 1f),
            bushTint = new Color(0.32f, 0.92f, 0.48f, 1f),
            groundTint = Color.white,
            celestialColor = new Color(1.00f, 0.96f, 0.72f, 1f),
            starAlpha = 0f
        },
        new SkyPreset
        {
            label = "SUNSET",
            top = new Color(0.28f, 0.22f, 0.62f),
            mid = new Color(0.88f, 0.44f, 0.46f),
            bot = new Color(1.00f, 0.78f, 0.42f),
            cloudTint = new Color(1.00f, 0.86f, 0.76f, 0.92f),
            mountainTint = new Color(0.72f, 0.48f, 0.64f, 1f),
            bushTint = new Color(0.45f, 0.68f, 0.36f, 1f),
            groundTint = new Color(1.00f, 0.88f, 0.76f, 1f),
            celestialColor = new Color(1.00f, 0.72f, 0.32f, 1f),
            starAlpha = 0.22f
        },
        new SkyPreset
        {
            label = "TWILIGHT",
            top = new Color(0.06f, 0.10f, 0.28f),
            mid = new Color(0.18f, 0.24f, 0.52f),
            bot = new Color(0.42f, 0.36f, 0.68f),
            cloudTint = new Color(0.55f, 0.58f, 0.78f, 0.68f),
            mountainTint = new Color(0.26f, 0.30f, 0.52f, 1f),
            bushTint = new Color(0.18f, 0.42f, 0.38f, 1f),
            groundTint = new Color(0.68f, 0.70f, 0.84f, 1f),
            celestialColor = new Color(0.92f, 0.96f, 1.00f, 1f),
            starAlpha = 0.95f
        },
        new SkyPreset
        {
            label = "DAWN",
            top = new Color(0.20f, 0.42f, 0.78f),
            mid = new Color(0.66f, 0.68f, 0.92f),
            bot = new Color(1.00f, 0.86f, 0.82f),
            cloudTint = new Color(1.00f, 0.94f, 0.94f, 0.92f),
            mountainTint = new Color(0.64f, 0.68f, 0.86f, 1f),
            bushTint = new Color(0.32f, 0.80f, 0.52f, 1f),
            groundTint = new Color(1.00f, 0.96f, 0.94f, 1f),
            celestialColor = new Color(1.00f, 0.92f, 0.78f, 1f),
            starAlpha = 0.15f
        }
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        MainCam = Camera.main;
        if (MainCam != null)
        {
            CamCenterX = MainCam.transform.position.x;
            CamCenterY = MainCam.transform.position.y;
        }

        BuildSceneLayers();
        UpdateCameraFraming(true);
        ApplyAtmosphere(0f, true);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (skyTex != null) Destroy(skyTex);
    }

    private void BuildSceneLayers()
    {
        // Grab sprites from existing scene objects so IL2CPP bundles them cleanly with zero missing refs
        Sprite cloudSprite = GrabAndHideSprite("Clouds_1");
        Sprite mountainSprite = GrabAndHideSprite("Mountain_2");
        Sprite bushSprite = GrabAndHideSprite("Bush_1");
        if (bushSprite == null) bushSprite = GrabAndHideSprite("Bush_2");
        HideObject("Bush_1 (1)");
        HideObject("Bush_2");
        HideObject("Bush_3");
        HideObject("Sky_Background");

        GameObject groundObj = GameObject.Find("Ground");
        Sprite groundSprite = null;
        if (groundObj != null)
        {
            SpriteRenderer gSr = groundObj.GetComponent<SpriteRenderer>();
            if (gSr != null)
            {
                groundSprite = gSr.sprite;
                gSr.enabled = false; // Replaced by infinitely tiling ground strip
            }
            groundCollider = groundObj.GetComponent<BoxCollider2D>();
            if (groundCollider != null)
            {
                GroundTopY = groundObj.transform.position.y + groundCollider.offset.y + groundCollider.size.y * 0.5f;
            }
        }

        // 1. Dynamic smooth gradient sky backdrop
        GameObject skyGo = new GameObject("SkyGradient");
        skyGo.transform.SetParent(transform, false);
        skyTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        skyRenderer = skyGo.AddComponent<SpriteRenderer>();
        skyRenderer.sprite = Sprite.Create(skyTex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 1f);
        skyRenderer.sortingOrder = -20;

        // 2. Celestial sun/moon + soft glow
        GameObject glowGo = new GameObject("CelestialGlow");
        glowGo.transform.SetParent(transform, false);
        celestialGlowRenderer = glowGo.AddComponent<SpriteRenderer>();
        celestialGlowRenderer.sprite = ProceduralAssets.GetSoftGlowSprite();
        celestialGlowRenderer.sortingOrder = -18;
        glowGo.transform.localScale = Vector3.one * 4.5f;

        GameObject celGo = new GameObject("CelestialDisc");
        celGo.transform.SetParent(transform, false);
        celestialRenderer = celGo.AddComponent<SpriteRenderer>();
        celestialRenderer.sprite = ProceduralAssets.GetParticleCircleSprite();
        celestialRenderer.sortingOrder = -17;
        celGo.transform.localScale = Vector3.one * 1.45f;

        // 3. Twinkling night stars
        Sprite sparkle = ProceduralAssets.GetSparkleSprite();
        for (int i = 0; i < 24; i++)
        {
            GameObject st = new GameObject($"Star_{i}");
            st.transform.SetParent(transform, false);
            SpriteRenderer sr = st.AddComponent<SpriteRenderer>();
            sr.sprite = sparkle;
            sr.sortingOrder = -16;
            sr.color = new Color(1f, 1f, 1f, 0f);
            float sx = Random.Range(-15f, 15f);
            float sy = Random.Range(-0.2f, 5.1f);
            st.transform.localPosition = new Vector3(sx, sy, 0f);
            st.transform.localScale = Vector3.one * Random.Range(0.10f, 0.28f);
            starRenderers.Add(sr);
            starPhases.Add(Random.Range(0f, Mathf.PI * 2f));
        }

        // 4. Seamless infinite parallax strips
        cloudsFarStrip = CreateStrip("CloudsFar", cloudSprite, 0.10f, 1.35f, 0.90f, -15);
        cloudsNearStrip = CreateStrip("CloudsNear", cloudSprite, 0.20f, 0.25f, 1.00f, -14);
        mountainsStrip = CreateStrip("MountainsParallax", mountainSprite, 0.28f, -1.75f, 1.00f, -13);
        bushesStrip = CreateStrip("BushesParallax", bushSprite, 0.52f, -3.05f, 1.25f, -12);
        groundStrip = CreateStrip("GroundParallax", groundSprite, 1.00f, -4.30f, 1.00f, -1);

        // Solid earth fill below the ground sprite so 4:3 tablets never reveal sky under the floor
        GameObject subGo = new GameObject("GroundSubFill");
        subGo.transform.SetParent(transform, false);
        groundSubFill = subGo.AddComponent<SpriteRenderer>();
        groundSubFill.sprite = ProceduralAssets.GetSolidWhiteSprite();
        groundSubFill.color = new Color(0.24f, 0.17f, 0.12f, 1f);
        groundSubFill.sortingOrder = -2;
    }

    private ParallaxStrip CreateStrip(string name, Sprite sprite, float speedMult, float y, float scale, int sortingOrder)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(transform, false);
        return new ParallaxStrip
        {
            root = root.transform,
            sprite = sprite,
            speedMultiplier = speedMult,
            y = y,
            scale = scale,
            sortingOrder = sortingOrder
        };
    }

    private static Sprite GrabAndHideSprite(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return null;
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Sprite s = sr != null ? sr.sprite : null;
        go.SetActive(false);
        return s;
    }

    private static void HideObject(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null) go.SetActive(false);
    }

    public void SetScoreProgress(int score)
    {
        // Smooth full sky cycle every 48 points (each atmosphere phase ~12 points)
        targetCycleT = (score / 12f) % Presets.Length;
    }

    private void Update()
    {
        if (Screen.width != lastScreenW || Screen.height != lastScreenH)
        {
            UpdateCameraFraming(false);
        }

        // Smooth atmospheric transition
        float diff = targetCycleT - currentCycleT;
        if (diff < -Presets.Length * 0.5f) diff += Presets.Length;
        if (diff > Presets.Length * 0.5f) diff -= Presets.Length;
        currentCycleT = (currentCycleT + diff * Mathf.Min(1f, Time.unscaledDeltaTime * 0.8f) + Presets.Length) % Presets.Length;
        ApplyAtmosphere(currentCycleT, false);

        // Determine scroll speed from game state
        float scrollSpeed = 1.6f; // Gentle ambient breeze on Title/Ready screen
        if (ScoreManager.instance != null)
        {
            if (ScoreManager.instance.State == ScoreManager.GameState.Playing)
            {
                scrollSpeed = ScoreManager.instance.CurrentPipeSpeed;
            }
            else if (ScoreManager.instance.State == ScoreManager.GameState.Paused ||
                     ScoreManager.instance.State == ScoreManager.GameState.GameOver)
            {
                scrollSpeed = 0f;
            }
        }

        float dx = -scrollSpeed * Time.unscaledDeltaTime;
        if (Mathf.Abs(dx) > 0.0001f)
        {
            float leftBound = LeftEdge - 4f;
            cloudsFarStrip?.Scroll(dx, leftBound);
            cloudsNearStrip?.Scroll(dx, leftBound);
            mountainsStrip?.Scroll(dx, leftBound);
            bushesStrip?.Scroll(dx, leftBound);
            groundStrip?.Scroll(dx, leftBound);
        }

        // Keep PipeSpawner synced off-screen right
        PipeSpawner spawner = FindAnyObjectByType<PipeSpawner>();
        if (spawner != null)
        {
            Vector3 sp = spawner.transform.position;
            sp.x = SpawnX;
            spawner.transform.position = sp;
        }
    }

    private void UpdateCameraFraming(bool force)
    {
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        if (MainCam == null) MainCam = Camera.main;
        if (MainCam == null || Screen.height <= 0) return;

        float aspect = Screen.width / (float)Screen.height;
        float ortho = BaseOrthoSize;

        // If on a narrow screen (e.g. 4:3 tablet or square foldable), zoom out slightly for fair sightline
        if (aspect * ortho < MinWorldHalfWidth)
        {
            ortho = MinWorldHalfWidth / Mathf.Max(0.5f, aspect);
        }

        MainCam.orthographic = true;
        MainCam.orthographicSize = ortho;
        HalfHeight = ortho;
        HalfWidth = ortho * aspect;

        // Keep Ground bottom aligned cleanly at BottomEdge - 0.1f on zoomed-out screens
        CamCenterX = MainCam.transform.position.x;
        CamCenterY = MainCam.transform.position.y;
        JuiceFX.Instance?.SetCameraBasePosition(MainCam.transform.position);

        float fullWidth = HalfWidth * 2f + 10f;
        float fullHeight = HalfHeight * 2f + 4f;

        if (skyRenderer != null)
        {
            skyRenderer.transform.localPosition = new Vector3(CamCenterX, CamCenterY, 0f);
            skyRenderer.transform.localScale = new Vector3(fullWidth, fullHeight / 64f, 1f);
        }

        if (celestialRenderer != null && celestialGlowRenderer != null)
        {
            Vector3 sunPos = new Vector3(CamCenterX + HalfWidth * 0.56f, CamCenterY + HalfHeight * 0.56f, 0f);
            celestialRenderer.transform.localPosition = sunPos;
            celestialGlowRenderer.transform.localPosition = sunPos;
        }

        cloudsFarStrip?.Rebuild(fullWidth);
        cloudsNearStrip?.Rebuild(fullWidth);
        if (cloudsNearStrip != null && cloudsNearStrip.root != null)
        {
            // Phase-shift near cloud layer so it never overlaps the far layer symmetrically
            cloudsNearStrip.root.localPosition = new Vector3(4.5f, 0f, 0f);
        }
        mountainsStrip?.Rebuild(fullWidth);
        bushesStrip?.Rebuild(fullWidth);
        groundStrip?.Rebuild(fullWidth);

        if (groundSubFill != null)
        {
            float groundBottom = -5.1f;
            float fillBottom = BottomEdge - 2.5f;
            float fillHeight = Mathf.Max(2f, groundBottom - fillBottom);
            groundSubFill.transform.localPosition = new Vector3(CamCenterX, fillBottom + fillHeight * 0.5f, 0f);
            groundSubFill.transform.localScale = new Vector3(fullWidth + 16f, fillHeight, 1f);
        }

        if (groundCollider != null)
        {
            Vector2 sz = groundCollider.size;
            sz.x = fullWidth + 16f;
            groundCollider.size = sz;
        }

        // Keep player anchored cleanly on left third if currently not playing mid-fall
        if (force && ScoreManager.instance != null && ScoreManager.instance.State != ScoreManager.GameState.Playing)
        {
            PlayerScript p = FindAnyObjectByType<PlayerScript>();
            if (p != null)
            {
                Vector3 pos = p.transform.position;
                pos.x = PlayerAnchorX;
                p.transform.position = pos;
            }
        }
    }

    private void ApplyAtmosphere(float cycleT, bool forceTex)
    {
        int i0 = Mathf.FloorToInt(cycleT) % Presets.Length;
        int i1 = (i0 + 1) % Presets.Length;
        float f = cycleT - Mathf.Floor(cycleT);
        f = f * f * (3f - 2f * f); // smoothstep

        SkyPreset a = Presets[i0];
        SkyPreset b = Presets[i1];

        SkyPhaseName = f < 0.5f ? a.label : b.label;

        Color top = Color.Lerp(a.top, b.top, f);
        Color mid = Color.Lerp(a.mid, b.mid, f);
        Color bot = Color.Lerp(a.bot, b.bot, f);

        if (forceTex || ColorDelta(top, lastTopCol) + ColorDelta(mid, lastMidCol) + ColorDelta(bot, lastBotCol) > 0.008f)
        {
            lastTopCol = top;
            lastMidCol = mid;
            lastBotCol = bot;
            Color32[] cols = new Color32[64];
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                cols[y] = t < 0.45f ? Color.Lerp(bot, mid, t / 0.45f) : Color.Lerp(mid, top, (t - 0.45f) / 0.55f);
            }
            skyTex.SetPixels32(cols);
            skyTex.Apply(false, false);
        }

        if (MainCam != null) MainCam.backgroundColor = mid;

        Color cel = Color.Lerp(a.celestialColor, b.celestialColor, f);
        if (celestialRenderer != null) celestialRenderer.color = cel;
        if (celestialGlowRenderer != null) celestialGlowRenderer.color = new Color(cel.r, cel.g, cel.b, 0.34f);

        cloudsFarStrip?.SetTint(Color.Lerp(a.cloudTint, b.cloudTint, f) * new Color(1f, 1f, 1f, 0.72f));
        cloudsNearStrip?.SetTint(Color.Lerp(a.cloudTint, b.cloudTint, f));
        mountainsStrip?.SetTint(Color.Lerp(a.mountainTint, b.mountainTint, f));
        bushesStrip?.SetTint(Color.Lerp(a.bushTint, b.bushTint, f));
        Color gTint = Color.Lerp(a.groundTint, b.groundTint, f);
        groundStrip?.SetTint(gTint);
        if (groundSubFill != null)
        {
            groundSubFill.color = new Color(0.24f, 0.17f, 0.12f, 1f) * gTint;
        }

        float starAlpha = Mathf.Lerp(a.starAlpha, b.starAlpha, f);
        float time = Time.unscaledTime;
        for (int i = 0; i < starRenderers.Count; i++)
        {
            float twinkle = 0.65f + 0.35f * Mathf.Sin(time * 2.4f + starPhases[i]);
            starRenderers[i].color = new Color(1f, 1f, 1f, starAlpha * twinkle);
        }
    }

    private static float ColorDelta(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
    }
}
