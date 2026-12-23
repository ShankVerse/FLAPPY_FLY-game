using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Builds and drives the complete iOS 26 Liquid Glass UI overlay at runtime:
/// - Safe Area fitting for Android punch-holes, notches, and gesture bars
/// - Clean Start Hero Card (bird fully visible and bobbing on the left!)
/// - Floating "TAP TO FLY" pill in Ready state
/// - Crisp top-center Liquid Glass Score Pill with spring pop animation
/// - Top-left Sky Phase / Streak pill, top-right circular Pause & Sound glass buttons
/// - Floating "+1" / "PERFECT!" / "NEW BEST!" animated popups
/// - Liquid Glass Pause Modal
/// - Liquid Glass Game Over Retention Card (Medal, Animated Score, Best, Milestone Progress Bar, Lifetime Stats, Play Again)
/// </summary>
public class LiquidGlassUI : MonoBehaviour
{
    public static LiquidGlassUI Instance { get; private set; }

    private Canvas canvas;
    private RectTransform safeAreaRoot;
    private Font uiFont;

    private int lastScreenW = -1;
    private int lastScreenH = -1;
    private Rect lastSafeArea;

    // Layers
    private RectTransform titleLayer;
    private RectTransform readyLayer;
    private RectTransform hudLayer;
    private RectTransform pauseLayer;
    private RectTransform gameOverLayer;
    private RectTransform popupLayer;
    private Image flashOverlay;

    // Title widgets
    private Text titleBestValue;
    private Text titleFlightsValue;
    private Image titleMedalIcon;
    private RectTransform playButtonRect;

    // Ready widgets
    private RectTransform readyPillRect;

    // HUD widgets
    private RectTransform scorePillRect;
    private Text scoreHudText;
    private Text scoreBestSubText;
    private Text skyBadgeText;
    private Text streakBadgeText;
    private RectTransform streakBadgeRect;
    private Image hudSoundIcon;
    private Image titleSoundIcon;
    private Image pauseSoundIcon;

    // Game Over widgets
    private RectTransform gameOverCardRect;
    private Text goHeaderText;
    private Text goScoreText;
    private Text goBestText;
    private Text goMedalLabel;
    private Image goMedalIcon;
    private Image goProgressFill;
    private Text goProgressLabel;
    private Text goStatsText;
    private GameObject newBestBanner;

    // Animation state
    private float scorePopScale = 1f;
    private float flashAlpha = 0f;
    private Color flashColor = Color.white;
    private Coroutine countUpRoutine;
    private bool skipNextTitleDelay;

    private static readonly Color TextWhite = new Color(1f, 1f, 1f, 1f);
    private static readonly Color TextMuted = new Color(0.90f, 0.95f, 1f, 0.80f);
    private static readonly Color AccentCyan = new Color(0.32f, 0.86f, 1.00f, 1f);
    private static readonly Color AccentBlue = new Color(0.14f, 0.56f, 1.00f, 0.94f);
    private static readonly Color AccentEmerald = new Color(0.16f, 0.82f, 0.54f, 0.94f);
    private static readonly Color AccentGold = new Color(1.00f, 0.84f, 0.24f, 1f);
    private static readonly Color CardTint = new Color(0.10f, 0.16f, 0.28f, 0.56f);
    private static readonly Color PillTint = new Color(0.10f, 0.16f, 0.30f, 0.54f);
    private static readonly Color InnerSlotTint = new Color(1f, 1f, 1f, 0.12f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SetupCanvasAndHideLegacyUI();
        BuildAllLayers();
        ApplySafeArea();
        RefreshSoundIcons();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void SetupCanvasAndHideLegacyUI()
    {
        canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject cGo = new GameObject("Canvas");
            canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cGo.AddComponent<GraphicRaycaster>();
        }

        // Reuse the bundled UI font guaranteed included in IL2CPP builds
        if (ScoreManager.instance != null && ScoreManager.instance.scoreText != null && ScoreManager.instance.scoreText.font != null)
        {
            uiFont = ScoreManager.instance.scoreText.font;
        }
        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Ensure EventSystem exists
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // Hide old static UI children cleanly without destroying scene references
        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform child = canvas.transform.GetChild(i);
            if (child.name == "LiquidGlassRoot") continue;
            child.gameObject.SetActive(false);
        }

        // Fullscreen flash overlay (outside SafeArea so it covers edge-to-edge)
        GameObject flashGo = new GameObject("ScreenFlash", typeof(RectTransform), typeof(Image));
        flashGo.transform.SetParent(canvas.transform, false);
        RectTransform fRt = flashGo.GetComponent<RectTransform>();
        StretchFull(fRt);
        flashOverlay = flashGo.GetComponent<Image>();
        flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        flashOverlay.raycastTarget = false;

        // SafeArea container
        GameObject rootGo = new GameObject("LiquidGlassRoot", typeof(RectTransform));
        rootGo.transform.SetParent(canvas.transform, false);
        safeAreaRoot = rootGo.GetComponent<RectTransform>();
        StretchFull(safeAreaRoot);
    }

    private void BuildAllLayers()
    {
        popupLayer = CreateLayer("PopupLayer");
        hudLayer = CreateLayer("HudLayer");
        readyLayer = CreateLayer("ReadyLayer");
        titleLayer = CreateLayer("TitleLayer");
        pauseLayer = CreateLayer("PauseLayer");
        gameOverLayer = CreateLayer("GameOverLayer");

        BuildTitleLayer();
        BuildReadyLayer();
        BuildHudLayer();
        BuildPauseLayer();
        BuildGameOverLayer();
    }

    private RectTransform CreateLayer(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(safeAreaRoot, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        StretchFull(rt);
        return rt;
    }

    // -------------------------------------------------------------------------
    // 1. START / TITLE SCREEN (Bird stays heroically visible on left!)
    // -------------------------------------------------------------------------
    private void BuildTitleLayer()
    {
        // Top-right sound button
        RectTransform soundBtn = CreateGlassCircleButton(titleLayer, new Vector2(1f, 1f), new Vector2(-88f, -84f), 92f, ProceduralAssets.GetSoundIcon(false), out titleSoundIcon, () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
        });
        soundBtn.gameObject.name = "TitleSoundButton";

        // Floating Hero Glass Card positioned right-of-center so Bird on left stays completely clear
        RectTransform card = CreateGlassCard(titleLayer, new Vector2(0.66f, 0.50f), new Vector2(720f, 520f), CardTint);

        // Top badge pill
        RectTransform badge = CreateGlassPill(card, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(280f, 48f), new Color(0.28f, 0.78f, 1f, 0.30f));
        CreateText(badge, "SKY EDITION", 24, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter);

        // Main Title
        Text title = CreateText(card, "FLAPPY FLY", 82, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(640f, 110f));
        AddSoftTextShadow(title, new Vector2(0f, -4f), new Color(0.02f, 0.08f, 0.22f, 0.55f));

        // Stats strip (Best + Medal + Flights)
        RectTransform statsStrip = CreateRoundedBox(card, new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(600f, 122f), InnerSlotTint);

        // Best column
        RectTransform medalGo = new GameObject("TitleMedal", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        medalGo.SetParent(statsStrip, false);
        medalGo.anchorMin = medalGo.anchorMax = new Vector2(0f, 0.5f);
        medalGo.anchoredPosition = new Vector2(76f, 0f);
        medalGo.sizeDelta = new Vector2(76f, 76f);
        titleMedalIcon = medalGo.GetComponent<Image>();
        titleMedalIcon.preserveAspect = true;

        CreateText(statsStrip, "BEST", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(205f, 24f), new Vector2(140f, 34f));
        titleBestValue = CreateText(statsStrip, "0", 48, FontStyle.Bold, TextWhite, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(205f, -18f), new Vector2(180f, 56f));

        // Subtle divider
        GameObject div = new GameObject("Divider", typeof(RectTransform), typeof(Image));
        div.transform.SetParent(statsStrip, false);
        RectTransform divRt = div.GetComponent<RectTransform>();
        divRt.anchorMin = divRt.anchorMax = new Vector2(0.58f, 0.5f);
        divRt.sizeDelta = new Vector2(2f, 68f);
        div.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.25f);

        // Flights column
        CreateText(statsStrip, "FLIGHTS", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.79f, 0.5f), new Vector2(0.79f, 0.5f), new Vector2(0f, 24f), new Vector2(180f, 34f));
        titleFlightsValue = CreateText(statsStrip, "0", 46, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter,
            new Vector2(0.79f, 0.5f), new Vector2(0.79f, 0.5f), new Vector2(0f, -18f), new Vector2(180f, 56f));

        // Liquid Glass PLAY button
        playButtonRect = CreateGlassButton(card, new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(360f, 96f), "PLAY", AccentEmerald, 40, () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.StartGame();
        });

        // Subtle hint below button
        CreateText(card, "Tap anywhere or press Space to fly", 22, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(560f, 36f));
    }

    // -------------------------------------------------------------------------
    // 2. READY OVERLAY (Hover bob before first tap)
    // -------------------------------------------------------------------------
    private void BuildReadyLayer()
    {
        readyPillRect = CreateGlassPill(readyLayer, new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(460f, 88f), PillTint);
        Text txt = CreateText(readyPillRect, "TAP TO FLY", 36, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter);
        AddSoftTextShadow(txt, new Vector2(0f, -2f), new Color(0f, 0f, 0f, 0.4f));
    }

    // -------------------------------------------------------------------------
    // 3. IN-GAME HUD (Minimal, ultra-crisp, zero clutter)
    // -------------------------------------------------------------------------
    private void BuildHudLayer()
    {
        // Top-center Score Glass Pill
        scorePillRect = CreateGlassPill(hudLayer, new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(210f, 118f), PillTint);
        scoreHudText = CreateText(scorePillRect, "0", 68, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(200f, 82f));
        AddSoftTextShadow(scoreHudText, new Vector2(0f, -3f), new Color(0f, 0.08f, 0.2f, 0.5f));

        scoreBestSubText = CreateText(scorePillRect, "BEST 0", 20, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(190f, 28f));

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.scoreText = scoreHudText;
        }

        // Top-left Sky Phase pill
        RectTransform skyPill = CreateGlassPill(hudLayer, new Vector2(0f, 1f), new Vector2(146f, -76f), new Vector2(192f, 58f), PillTint);
        skyBadgeText = CreateText(skyPill, "MORNING", 24, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter);

        // Streak pill below sky badge (appears when flowing >= 3)
        streakBadgeRect = CreateGlassPill(hudLayer, new Vector2(0f, 1f), new Vector2(146f, -146f), new Vector2(192f, 52f), new Color(1f, 0.72f, 0.16f, 0.42f));
        streakBadgeText = CreateText(streakBadgeRect, "STREAK x3", 22, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter);
        streakBadgeRect.gameObject.SetActive(false);

        // Top-right Pause & Sound circular glass buttons
        CreateGlassCircleButton(hudLayer, new Vector2(1f, 1f), new Vector2(-88f, -84f), 90f, ProceduralAssets.GetPauseIcon(), out _, () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.TogglePause();
        });

        CreateGlassCircleButton(hudLayer, new Vector2(1f, 1f), new Vector2(-196f, -84f), 90f, ProceduralAssets.GetSoundIcon(false), out hudSoundIcon, () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
        });
    }

    // -------------------------------------------------------------------------
    // 4. PAUSE MODAL
    // -------------------------------------------------------------------------
    private void BuildPauseLayer()
    {
        Image dim = pauseLayer.gameObject.AddComponent<Image>();
        dim.color = new Color(0.03f, 0.08f, 0.18f, 0.42f);

        RectTransform card = CreateGlassCard(pauseLayer, new Vector2(0.5f, 0.5f), new Vector2(540f, 440f), CardTint);
        Text heading = CreateText(card, "PAUSED", 60, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(460f, 80f));
        AddSoftTextShadow(heading, new Vector2(0f, -3f), new Color(0f, 0f, 0f, 0.45f));

        CreateGlassButton(card, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(360f, 86f), "RESUME", AccentBlue, 34, () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.ResumeGame();
        });

        CreateGlassButton(card, new Vector2(0.5f, 0.5f), new Vector2(0f, -82f), new Vector2(360f, 78f), "RESTART", new Color(1f, 1f, 1f, 0.22f), 30, () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.RestartGame();
        });

        CreateGlassCircleButton(card, new Vector2(0.5f, 0f), new Vector2(0f, 54f), 74f, ProceduralAssets.GetSoundIcon(false), out pauseSoundIcon, () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
        });
    }

    // -------------------------------------------------------------------------
    // 5. GAME OVER RETENTION CARD (Zero clipping on ANY mobile ratio!)
    // -------------------------------------------------------------------------
    private void BuildGameOverLayer()
    {
        Image dim = gameOverLayer.gameObject.AddComponent<Image>();
        dim.color = new Color(0.03f, 0.08f, 0.18f, 0.46f);

        gameOverCardRect = CreateGlassCard(gameOverLayer, new Vector2(0.5f, 0.5f), new Vector2(820f, 590f), CardTint);

        // Header
        goHeaderText = CreateText(gameOverCardRect, "GAME OVER", 64, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(680f, 86f));
        AddSoftTextShadow(goHeaderText, new Vector2(0f, -4f), new Color(0f, 0.08f, 0.2f, 0.55f));

        // NEW BEST glowing pill badge
        RectTransform nbRect = CreateGlassPill(gameOverCardRect, new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(230f, 44f), new Color(1f, 0.78f, 0.14f, 0.85f));
        CreateText(nbRect, "NEW BEST!", 22, FontStyle.Bold, new Color(0.18f, 0.10f, 0.02f, 1f), TextAnchor.MiddleCenter);
        newBestBanner = nbRect.gameObject;
        newBestBanner.SetActive(false);

        // 3-column inner glass metrics row (MEDAL | SCORE | BEST)
        RectTransform row = CreateRoundedBox(gameOverCardRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(710f, 186f), InnerSlotTint);

        // Medal column
        CreateText(row, "MEDAL", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.18f, 1f), new Vector2(0.18f, 1f), new Vector2(0f, -30f), new Vector2(180f, 32f));
        RectTransform medalSlot = new GameObject("GoMedal", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        medalSlot.SetParent(row, false);
        medalSlot.anchorMin = medalSlot.anchorMax = new Vector2(0.18f, 0.5f);
        medalSlot.anchoredPosition = new Vector2(0f, -4f);
        medalSlot.sizeDelta = new Vector2(92f, 92f);
        goMedalIcon = medalSlot.GetComponent<Image>();
        goMedalIcon.preserveAspect = true;
        goMedalLabel = CreateText(row, "NONE", 20, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.18f, 0f), new Vector2(0.18f, 0f), new Vector2(0f, 24f), new Vector2(180f, 30f));

        // Score column
        CreateText(row, "SCORE", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.52f, 1f), new Vector2(0.52f, 1f), new Vector2(0f, -30f), new Vector2(180f, 32f));
        goScoreText = CreateText(row, "0", 72, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.52f, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0f, -14f), new Vector2(210f, 94f));

        // Best column
        CreateText(row, "BEST", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.83f, 1f), new Vector2(0.83f, 1f), new Vector2(0f, -30f), new Vector2(180f, 32f));
        goBestText = CreateText(row, "0", 66, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter,
            new Vector2(0.83f, 0.5f), new Vector2(0.83f, 0.5f), new Vector2(0f, -14f), new Vector2(210f, 90f));

        // Next milestone progress bar (player retention hook!)
        goProgressLabel = CreateText(gameOverCardRect, "5 pipes to BRONZE medal", 24, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(680f, 36f));

        RectTransform barBg = CreateRoundedBox(gameOverCardRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -138f), new Vector2(620f, 22f), new Color(1f, 1f, 1f, 0.16f));
        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(barBg, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);
        goProgressFill = fillGo.GetComponent<Image>();
        goProgressFill.sprite = ProceduralAssets.GetGlassPillSprite();
        goProgressFill.type = Image.Type.Filled;
        goProgressFill.fillMethod = Image.FillMethod.Horizontal;
        goProgressFill.color = AccentCyan;
        goProgressFill.fillAmount = 0f;

        // Lifetime mini stats line
        goStatsText = CreateText(gameOverCardRect, "FLIGHTS: 0   •   TOTAL PIPES: 0", 21, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(680f, 32f));

        // Action buttons: PLAY AGAIN (primary) + MENU (secondary)
        CreateGlassButton(gameOverCardRect, new Vector2(0.5f, 0f), new Vector2(-115f, 68f), new Vector2(360f, 86f), "PLAY AGAIN", AccentEmerald, 34, () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.RestartGame();
        });

        CreateGlassButton(gameOverCardRect, new Vector2(0.5f, 0f), new Vector2(215f, 68f), new Vector2(230f, 86f), "MENU", new Color(1f, 1f, 1f, 0.22f), 28, () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.GoToTitle();
        });
    }

    // -------------------------------------------------------------------------
    // PUBLIC STATE API
    // -------------------------------------------------------------------------
    public void ApplyState(ScoreManager.GameState state)
    {
        titleLayer.gameObject.SetActive(state == ScoreManager.GameState.Title);
        readyLayer.gameObject.SetActive(state == ScoreManager.GameState.Ready);
        hudLayer.gameObject.SetActive(state == ScoreManager.GameState.Ready || state == ScoreManager.GameState.Playing);
        pauseLayer.gameObject.SetActive(state == ScoreManager.GameState.Paused);
        gameOverLayer.gameObject.SetActive(state == ScoreManager.GameState.GameOver);

        RefreshSoundIcons();

        if (state == ScoreManager.GameState.Title && ScoreManager.instance != null)
        {
            int best = ScoreManager.instance.HighScore;
            titleBestValue.text = best.ToString();
            titleFlightsValue.text = ScoreManager.instance.GamesPlayed.ToString();
            titleMedalIcon.sprite = ProceduralAssets.GetMedalSprite(ScoreManager.GetMedalTier(best));
        }

        if (state == ScoreManager.GameState.Ready || state == ScoreManager.GameState.Playing)
        {
            UpdateScoreDisplay(ScoreManager.instance != null ? ScoreManager.instance.Score : 0,
                               ScoreManager.instance != null ? ScoreManager.instance.HighScore : 0,
                               ScoreManager.instance != null ? ScoreManager.instance.CurrentStreak : 0,
                               false);
        }

        if (state == ScoreManager.GameState.GameOver && ScoreManager.instance != null)
        {
            ShowGameOverSummary(ScoreManager.instance);
        }
    }

    public void UpdateScoreDisplay(int score, int best, int streak, bool pop)
    {
        if (scoreHudText != null) scoreHudText.text = score.ToString();
        if (scoreBestSubText != null)
        {
            bool beating = score > 0 && score >= best;
            scoreBestSubText.text = beating ? "★ NEW BEST" : $"BEST {best}";
            scoreBestSubText.color = beating ? AccentGold : TextMuted;
        }
        if (pop) scorePopScale = 1.32f;

        if (streakBadgeRect != null)
        {
            bool showStreak = streak >= 3;
            streakBadgeRect.gameObject.SetActive(showStreak);
            if (showStreak && streakBadgeText != null)
            {
                streakBadgeText.text = $"STREAK x{streak}";
            }
        }
    }

    public void SpawnFloatingPopup(Vector3 worldPos, string text, Color color, int fontSize = 44)
    {
        if (popupLayer == null || Camera.main == null) return;
        Vector2 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(popupLayer, screenPos, null, out Vector2 localPos);
        StartCoroutine(AnimatePopup(localPos, text, color, fontSize));
    }

    private IEnumerator AnimatePopup(Vector2 startPos, string message, Color color, int fontSize)
    {
        RectTransform rt = new GameObject("Popup", typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
        rt.SetParent(popupLayer, false);
        rt.anchoredPosition = startPos;
        rt.sizeDelta = new Vector2(420f, 80f);
        Text t = rt.GetComponent<Text>();
        t.font = uiFont;
        t.text = message;
        t.fontSize = fontSize;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.raycastTarget = false;
        AddSoftTextShadow(t, new Vector2(0f, -2f), new Color(0f, 0f, 0f, 0.5f));

        float elapsed = 0f;
        const float duration = 0.85f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = elapsed / duration;
            rt.anchoredPosition = startPos + new Vector2(0f, Mathf.Lerp(0f, 115f, 1f - (1f - u) * (1f - u)));
            float sc = u < 0.18f ? Mathf.Lerp(0.6f, 1.15f, u / 0.18f) : Mathf.Lerp(1.15f, 0.95f, (u - 0.18f) / 0.82f);
            rt.localScale = Vector3.one * sc;
            Color c = color;
            c.a = 1f - u * u;
            t.color = c;
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    public void TriggerFlash(Color color, float peakAlpha)
    {
        flashColor = color;
        flashAlpha = peakAlpha;
    }

    private void ShowGameOverSummary(ScoreManager sm)
    {
        int finalScore = sm.Score;
        int best = sm.HighScore;
        int medalTier = ScoreManager.GetMedalTier(finalScore);

        goHeaderText.text = sm.IsNewBest ? "AMAZING RUN!" : "GAME OVER";
        goHeaderText.color = sm.IsNewBest ? AccentGold : TextWhite;
        newBestBanner.SetActive(sm.IsNewBest);

        goBestText.text = best.ToString();
        goMedalIcon.sprite = ProceduralAssets.GetMedalSprite(medalTier);
        goMedalLabel.text = ScoreManager.GetMedalName(medalTier);
        goMedalLabel.color = medalTier > 0 ? AccentGold : TextMuted;

        // Retention milestone progress bar
        int targetScore;
        string goalLabel;
        if (medalTier == 0) { targetScore = 5; goalLabel = $"{Mathf.Max(0, 5 - finalScore)} more to BRONZE medal"; }
        else if (medalTier == 1) { targetScore = 15; goalLabel = $"{Mathf.Max(0, 15 - finalScore)} more to SILVER medal"; }
        else if (medalTier == 2) { targetScore = 30; goalLabel = $"{Mathf.Max(0, 30 - finalScore)} more to GOLD medal"; }
        else if (medalTier == 3) { targetScore = 50; goalLabel = $"{Mathf.Max(0, 50 - finalScore)} more to PLATINUM medal"; }
        else { targetScore = Mathf.Max(1, finalScore); goalLabel = "PLATINUM MASTER UNLOCKED!"; }

        goProgressLabel.text = goalLabel;
        goProgressFill.fillAmount = Mathf.Clamp01(finalScore / (float)Mathf.Max(1, targetScore));
        goProgressFill.color = medalTier >= 3 ? AccentGold : AccentCyan;

        goStatsText.text = $"FLIGHTS: {sm.GamesPlayed}   •   TOTAL PIPES: {sm.TotalPipesCleared}";

        if (countUpRoutine != null) StopCoroutine(countUpRoutine);
        countUpRoutine = StartCoroutine(AnimateGameOverEntry(finalScore));
    }

    private IEnumerator AnimateGameOverEntry(int targetScore)
    {
        float elapsed = 0f;
        const float popDur = 0.28f;
        while (elapsed < popDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / popDur);
            float ease = 1f - Mathf.Pow(1f - u, 3f);
            gameOverCardRect.localScale = Vector3.one * Mathf.Lerp(0.84f, 1f, ease);
            int shown = Mathf.RoundToInt(Mathf.Lerp(0f, targetScore, ease));
            goScoreText.text = shown.ToString();
            yield return null;
        }
        gameOverCardRect.localScale = Vector3.one;
        goScoreText.text = targetScore.ToString();
    }

    private void RefreshSoundIcons()
    {
        bool muted = SoundManager.Instance != null && SoundManager.Instance.IsMuted;
        Sprite sp = ProceduralAssets.GetSoundIcon(muted);
        if (hudSoundIcon != null) hudSoundIcon.sprite = sp;
        if (titleSoundIcon != null) titleSoundIcon.sprite = sp;
        if (pauseSoundIcon != null) pauseSoundIcon.sprite = sp;
    }

    private void Update()
    {
        if (Screen.width != lastScreenW || Screen.height != lastScreenH || Screen.safeArea != lastSafeArea)
        {
            ApplySafeArea();
        }

        float dt = Time.unscaledDeltaTime;

        // Smooth score pill bounce back
        if (scorePillRect != null)
        {
            scorePopScale = Mathf.Lerp(scorePopScale, 1f, Mathf.Min(1f, dt * 11f));
            scorePillRect.localScale = Vector3.one * scorePopScale;
        }

        // Gentle breathing pulse on Play button and Ready pill
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.8f) * 0.032f;
        if (playButtonRect != null && titleLayer.gameObject.activeSelf)
        {
            playButtonRect.localScale = Vector3.one * pulse;
        }
        if (readyPillRect != null && readyLayer.gameObject.activeSelf)
        {
            readyPillRect.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.045f);
        }

        // Update sky phase label in HUD
        if (skyBadgeText != null && ResponsiveWorld.Instance != null && hudLayer.gameObject.activeSelf)
        {
            skyBadgeText.text = ResponsiveWorld.Instance.SkyPhaseName;
        }

        // Fade flash overlay
        if (flashOverlay != null && flashAlpha > 0.002f)
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - dt * 2.8f);
            flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);
        }
    }

    private void ApplySafeArea()
    {
        if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        lastSafeArea = Screen.safeArea;

        Vector2 min = lastSafeArea.position;
        Vector2 max = lastSafeArea.position + lastSafeArea.size;
        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;

        safeAreaRoot.anchorMin = min;
        safeAreaRoot.anchorMax = max;
        safeAreaRoot.offsetMin = Vector2.zero;
        safeAreaRoot.offsetMax = Vector2.zero;
    }

    // -------------------------------------------------------------------------
    // UI BUILDER HELPERS
    // -------------------------------------------------------------------------
    private RectTransform CreateGlassCard(Transform parent, Vector2 anchor, Vector2 size, Color tint)
    {
        GameObject shadow = new GameObject("GlassCardShadow", typeof(RectTransform), typeof(Image));
        shadow.transform.SetParent(parent, false);
        RectTransform sRt = shadow.GetComponent<RectTransform>();
        sRt.anchorMin = sRt.anchorMax = anchor;
        sRt.sizeDelta = size + new Vector2(44f, 44f);
        sRt.anchoredPosition = new Vector2(0f, -12f);
        Image sImg = shadow.GetComponent<Image>();
        sImg.sprite = ProceduralAssets.GetSoftShadowSprite();
        sImg.type = Image.Type.Sliced;
        sImg.raycastTarget = false;

        GameObject go = new GameObject("GlassCard", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.sprite = ProceduralAssets.GetGlassCardSprite();
        img.type = Image.Type.Sliced;
        img.color = tint;

        // Keep shadow synced under card even when animated
        sRt.SetParent(rt, true);
        sRt.SetAsFirstSibling();
        sRt.anchorMin = new Vector2(0f, 0f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.offsetMin = new Vector2(-22f, -34f);
        sRt.offsetMax = new Vector2(22f, 10f);

        return rt;
    }

    private RectTransform CreateGlassPill(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color tint)
    {
        GameObject go = new GameObject("GlassPill", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.sprite = ProceduralAssets.GetGlassPillSprite();
        img.type = Image.Type.Sliced;
        img.color = tint;
        img.raycastTarget = false;
        return rt;
    }

    private RectTransform CreateRoundedBox(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color tint)
    {
        GameObject go = new GameObject("RoundedBox", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.sprite = ProceduralAssets.GetGlassCardSprite();
        img.type = Image.Type.Sliced;
        img.color = tint;
        img.raycastTarget = false;
        return rt;
    }

    private RectTransform CreateGlassButton(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color tint, int fontSize, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.sprite = ProceduralAssets.GetGlassHighlightSprite();
        img.type = Image.Type.Sliced;
        img.color = tint;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
        cb.pressedColor = new Color(0.84f, 0.88f, 0.94f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        Text txt = CreateText(rt, label, fontSize, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter);
        AddSoftTextShadow(txt, new Vector2(0f, -2f), new Color(0f, 0f, 0f, 0.35f));
        return rt;
    }

    private RectTransform CreateGlassCircleButton(Transform parent, Vector2 anchor, Vector2 pos, float size, Sprite iconSprite, out Image iconOut, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("GlassCircleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);

        Image bg = go.GetComponent<Image>();
        bg.sprite = ProceduralAssets.GetGlassCircleSprite();
        bg.type = Image.Type.Simple;
        bg.color = PillTint;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = bg;
        btn.onClick.AddListener(onClick);

        GameObject ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        ic.transform.SetParent(rt, false);
        RectTransform iRt = ic.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0.24f, 0.24f);
        iRt.anchorMax = new Vector2(0.76f, 0.76f);
        iRt.offsetMin = Vector2.zero;
        iRt.offsetMax = Vector2.zero;
        iconOut = ic.GetComponent<Image>();
        iconOut.sprite = iconSprite;
        iconOut.color = TextWhite;
        iconOut.preserveAspect = true;
        iconOut.raycastTarget = false;
        return rt;
    }

    private Text CreateText(Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        StretchFull(rt);
        Text t = go.GetComponent<Text>();
        t.font = uiFont;
        t.text = content;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = alignment;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private Text CreateText(Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        Text t = CreateText(parent, content, fontSize, style, color, alignment);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return t;
    }

    private static void AddSoftTextShadow(Text t, Vector2 offset, Color col)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectDistance = offset;
        s.effectColor = col;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
