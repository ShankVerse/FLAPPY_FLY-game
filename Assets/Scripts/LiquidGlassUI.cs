using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Builds and drives the complete iOS 26 Liquid Glass UI overlay at runtime:
/// - True multi-layer Liquid Glass (Soft Shadow + Frosted Grain Body + Un-tinted Specular Rim + Hover Sheen)
/// - Underdamped iOS spring open/close animations & tactile pointer/hover button feedback (unscaled time)
/// - Safe Area fitting for Android notches/cutouts + full-bleed edge-to-edge modal dimming
/// - Complete button set: Play, Restart, Pause, Resume, Main Menu, Sound/Mute, Settings, and Windows-only Quit
/// - Full Settings/Audio modal (Volume slider, Mute, Screen Shake toggle, Windows Resolution/Fullscreen, Reset Stats)
/// </summary>
public class LiquidGlassUI : MonoBehaviour
{
    public static LiquidGlassUI Instance { get; private set; }

    public bool IsSettingsOpen { get; private set; } = false;

    private Canvas canvas;
    private RectTransform safeAreaRoot;
    private Font uiFont;

    private int lastScreenW = -1;
    private int lastScreenH = -1;
    private Rect lastSafeArea;

    // Layers & Modal FX
    private RectTransform titleLayer;
    private LiquidGlassModalFX titleCardFX;
    private RectTransform readyLayer;
    private LiquidGlassModalFX readyPillFX;
    private RectTransform hudLayer;
    private RectTransform pauseLayer;
    private LiquidGlassModalFX pauseCardFX;
    private RectTransform gameOverLayer;
    private LiquidGlassModalFX gameOverCardFX;
    private RectTransform settingsLayer;
    private LiquidGlassModalFX settingsCardFX;
    private RectTransform popupLayer;

    private Image modalDimBackdrop;
    private Image flashOverlay;

    // Title widgets
    private Text titleBestValue;
    private Text titleFlightsValue;
    private Image titleMedalIcon;
    private RectTransform playButtonRect;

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
    private Image goSoundIcon;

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
    private LiquidGlassModalFX newBestBadgeFX;

    // Settings widgets
    private Slider volumeSlider;
    private Text volumeValueText;
    private Image settingsSoundIcon;
    private Text settingsMuteLabel;
    private Text settingsShakeLabel;
    private Image settingsShakeCheck;
    private Text settingsDisplayModeLabel;
    private Text settingsResLabel;
    private Text resetStatsBtnLabel;
    private bool resetStatsArmed = false;

    private static readonly (int w, int h)[] DesktopResolutions =
    {
        (1920, 1080),
        (1920, 1200),
        (1280, 720)
    };
    private int desktopResIndex = 0;

    // Animation state
    private float scorePopScale = 1f;
    private float flashAlpha = 0f;
    private Color flashColor = Color.white;
    private Coroutine countUpRoutine;
    private ScoreManager.GameState currentState = ScoreManager.GameState.Title;

    private static readonly Color TextWhite = new Color(1f, 1f, 1f, 1f);
    private static readonly Color TextMuted = new Color(0.90f, 0.95f, 1f, 0.84f);
    private static readonly Color AccentCyan = new Color(0.35f, 0.88f, 1.00f, 1f);
    private static readonly Color AccentBlue = new Color(0.14f, 0.56f, 1.00f, 0.84f);
    private static readonly Color AccentEmerald = new Color(0.14f, 0.80f, 0.52f, 0.86f);
    private static readonly Color AccentCoral = new Color(0.92f, 0.28f, 0.34f, 0.80f);
    private static readonly Color AccentGold = new Color(1.00f, 0.84f, 0.24f, 1f);
    private static readonly Color CardTint = new Color(0.08f, 0.14f, 0.26f, 0.62f);
    private static readonly Color PillTint = new Color(0.09f, 0.15f, 0.28f, 0.58f);
    private static readonly Color GlassSecondaryTint = new Color(0.76f, 0.86f, 1.00f, 0.24f);
    private static readonly Color InnerSlotTint = new Color(1f, 1f, 1f, 0.12f);

    private static bool IsDesktopQuitSupported =>
        Application.platform == RuntimePlatform.WindowsPlayer ||
        Application.platform == RuntimePlatform.WindowsEditor;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SyncCurrentDesktopResIndex();
        SetupCanvasAndHideLegacyUI();
        BuildAllLayers();
        ApplySafeArea();
        RefreshSoundIcons();
        RefreshSettingsControls();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void SyncCurrentDesktopResIndex()
    {
        for (int i = 0; i < DesktopResolutions.Length; i++)
        {
            if (Screen.width == DesktopResolutions[i].w && Screen.height == DesktopResolutions[i].h)
            {
                desktopResIndex = i;
                return;
            }
        }
        desktopResIndex = 0;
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

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform child = canvas.transform.GetChild(i);
            if (child.name == "LiquidGlassRoot") continue;
            child.gameObject.SetActive(false);
        }

        // Full-bleed modal dim backdrop outside SafeArea so notched phones dim edge-to-edge
        GameObject dimGo = new GameObject("ModalDimBackdrop", typeof(RectTransform), typeof(Image));
        dimGo.transform.SetParent(canvas.transform, false);
        StretchFull(dimGo.GetComponent<RectTransform>());
        modalDimBackdrop = dimGo.GetComponent<Image>();
        modalDimBackdrop.color = new Color(0.02f, 0.06f, 0.16f, 0.48f);
        modalDimBackdrop.raycastTarget = true;
        dimGo.SetActive(false);

        // SafeArea container for all interactive UI
        GameObject rootGo = new GameObject("LiquidGlassRoot", typeof(RectTransform));
        rootGo.transform.SetParent(canvas.transform, false);
        safeAreaRoot = rootGo.GetComponent<RectTransform>();
        StretchFull(safeAreaRoot);

        // Fullscreen flash overlay above everything
        GameObject flashGo = new GameObject("ScreenFlash", typeof(RectTransform), typeof(Image));
        flashGo.transform.SetParent(canvas.transform, false);
        StretchFull(flashGo.GetComponent<RectTransform>());
        flashOverlay = flashGo.GetComponent<Image>();
        flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        flashOverlay.raycastTarget = false;
    }

    private void BuildAllLayers()
    {
        popupLayer = CreateLayer("PopupLayer");
        hudLayer = CreateLayer("HudLayer");
        readyLayer = CreateLayer("ReadyLayer");
        titleLayer = CreateLayer("TitleLayer");
        pauseLayer = CreateLayer("PauseLayer");
        gameOverLayer = CreateLayer("GameOverLayer");
        settingsLayer = CreateLayer("SettingsLayer");

        BuildTitleLayer();
        BuildReadyLayer();
        BuildHudLayer();
        BuildPauseLayer();
        BuildGameOverLayer();
        BuildSettingsLayer();

        titleLayer.gameObject.SetActive(false);
        readyLayer.gameObject.SetActive(false);
        hudLayer.gameObject.SetActive(false);
        pauseLayer.gameObject.SetActive(false);
        gameOverLayer.gameObject.SetActive(false);
        settingsLayer.gameObject.SetActive(false);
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
    // 1. START / TITLE MENU (Bird remains unobstructed on the left!)
    // -------------------------------------------------------------------------
    private void BuildTitleLayer()
    {
        // Top-right utility buttons: Sound, Settings, and Windows-only Quit
        float rightX = -84f;
        CreateGlassCircleButton(titleLayer, new Vector2(1f, 1f), new Vector2(rightX, -82f), 88f, ProceduralAssets.GetSoundIcon(false), PillTint, out titleSoundIcon, () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
            RefreshSettingsControls();
        }).gameObject.name = "TitleSoundButton";

        rightX -= 108f;
        CreateGlassCircleButton(titleLayer, new Vector2(1f, 1f), new Vector2(rightX, -82f), 88f, ProceduralAssets.GetGearIcon(), PillTint, out _, () =>
        {
            SoundManager.Instance?.PlayButton();
            OpenSettings();
        }).gameObject.name = "TitleSettingsButton";

        if (IsDesktopQuitSupported)
        {
            rightX -= 108f;
            CreateGlassCircleButton(titleLayer, new Vector2(1f, 1f), new Vector2(rightX, -82f), 88f, ProceduralAssets.GetQuitIcon(), AccentCoral, out _, () =>
            {
                SoundManager.Instance?.PlayButton();
                ScoreManager.instance?.QuitGame();
            }).gameObject.name = "TitleQuitButton";
        }

        // Hero Liquid Glass Card positioned right-of-center so Bird on left stays crystal clear
        RectTransform card = CreateGlassCard(titleLayer, new Vector2(0.65f, 0.50f), Vector2.zero, new Vector2(740f, 540f), CardTint, out titleCardFX);

        // Top edition pill
        RectTransform badge = CreateGlassPill(card, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(280f, 48f), new Color(0.24f, 0.76f, 1f, 0.30f));
        CreateText(badge, "SKY EDITION", 23, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter);

        // Title
        Text title = CreateText(card, "FLAPPY FLY", 82, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(660f, 110f));
        AddSoftTextShadow(title, new Vector2(0f, -4f), new Color(0.02f, 0.08f, 0.22f, 0.60f));

        // Stats strip (Medal + Best + Flights)
        RectTransform statsStrip = CreateRoundedBox(card, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(620f, 124f), InnerSlotTint);

        RectTransform medalGo = new GameObject("TitleMedal", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        medalGo.SetParent(statsStrip, false);
        medalGo.anchorMin = medalGo.anchorMax = new Vector2(0f, 0.5f);
        medalGo.anchoredPosition = new Vector2(74f, 0f);
        medalGo.sizeDelta = new Vector2(76f, 76f);
        titleMedalIcon = medalGo.GetComponent<Image>();
        titleMedalIcon.preserveAspect = true;
        titleMedalIcon.raycastTarget = false;

        CreateText(statsStrip, "BEST", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(204f, 24f), new Vector2(140f, 34f));
        titleBestValue = CreateText(statsStrip, "0", 48, FontStyle.Bold, TextWhite, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(204f, -18f), new Vector2(180f, 56f));

        GameObject div = new GameObject("Divider", typeof(RectTransform), typeof(Image));
        div.transform.SetParent(statsStrip, false);
        RectTransform divRt = div.GetComponent<RectTransform>();
        divRt.anchorMin = divRt.anchorMax = new Vector2(0.58f, 0.5f);
        divRt.sizeDelta = new Vector2(2f, 70f);
        Image divImg = div.GetComponent<Image>();
        divImg.color = new Color(1f, 1f, 1f, 0.25f);
        divImg.raycastTarget = false;

        CreateText(statsStrip, "FLIGHTS", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.79f, 0.5f), new Vector2(0.79f, 0.5f), new Vector2(0f, 24f), new Vector2(180f, 34f));
        titleFlightsValue = CreateText(statsStrip, "0", 46, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter,
            new Vector2(0.79f, 0.5f), new Vector2(0.79f, 0.5f), new Vector2(0f, -18f), new Vector2(180f, 56f));

        // Primary PLAY button
        playButtonRect = CreateGlassButton(card, new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(360f, 94f), "PLAY", AccentEmerald, 40, ProceduralAssets.GetPlayIcon(), () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.StartGame();
        });
        LiquidGlassButtonFX playFx = playButtonRect.GetComponent<LiquidGlassButtonFX>();
        if (playFx != null) playFx.idlePulse = true;

        CreateText(card, "Tap, Click, or Press Space to Fly", 22, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(580f, 36f));
    }

    // -------------------------------------------------------------------------
    // 2. READY OVERLAY
    // -------------------------------------------------------------------------
    private void BuildReadyLayer()
    {
        RectTransform pill = CreateGlassPill(readyLayer, new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(460f, 90f), PillTint);
        readyPillFX = pill.gameObject.AddComponent<CanvasGroup>().gameObject.AddComponent<LiquidGlassModalFX>();
        Text txt = CreateText(pill, "TAP TO FLY", 36, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter);
        AddSoftTextShadow(txt, new Vector2(0f, -2f), new Color(0f, 0f, 0f, 0.45f));
    }

    // -------------------------------------------------------------------------
    // 3. IN-GAME HUD
    // -------------------------------------------------------------------------
    private void BuildHudLayer()
    {
        scorePillRect = CreateGlassPill(hudLayer, new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(220f, 122f), PillTint);
        scoreHudText = CreateText(scorePillRect, "0", 68, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(204f, 82f));
        AddSoftTextShadow(scoreHudText, new Vector2(0f, -3f), new Color(0f, 0.08f, 0.2f, 0.55f));

        scoreBestSubText = CreateText(scorePillRect, "BEST 0", 20, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(200f, 28f));

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.scoreText = scoreHudText;
        }

        RectTransform skyPill = CreateGlassPill(hudLayer, new Vector2(0f, 1f), new Vector2(146f, -76f), new Vector2(196f, 58f), PillTint);
        skyBadgeText = CreateText(skyPill, "MORNING", 24, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter);

        streakBadgeRect = CreateGlassPill(hudLayer, new Vector2(0f, 1f), new Vector2(146f, -146f), new Vector2(196f, 52f), new Color(1f, 0.72f, 0.16f, 0.44f));
        streakBadgeText = CreateText(streakBadgeRect, "STREAK x3", 22, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter);
        streakBadgeRect.gameObject.SetActive(false);

        CreateGlassCircleButton(hudLayer, new Vector2(1f, 1f), new Vector2(-84f, -82f), 88f, ProceduralAssets.GetPauseIcon(), PillTint, out _, () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.TogglePause();
        }).gameObject.name = "HudPauseButton";

        CreateGlassCircleButton(hudLayer, new Vector2(1f, 1f), new Vector2(-192f, -82f), 88f, ProceduralAssets.GetSoundIcon(false), PillTint, out hudSoundIcon, () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
            RefreshSettingsControls();
        }).gameObject.name = "HudSoundButton";
    }

    // -------------------------------------------------------------------------
    // 4. PAUSE MODAL
    // -------------------------------------------------------------------------
    private void BuildPauseLayer()
    {
        RectTransform card = CreateGlassCard(pauseLayer, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 530f), CardTint, out pauseCardFX);

        Text heading = CreateText(card, "PAUSED", 58, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(460f, 76f));
        AddSoftTextShadow(heading, new Vector2(0f, -3f), new Color(0f, 0f, 0f, 0.45f));

        CreateGlassButton(card, new Vector2(0.5f, 0.5f), new Vector2(0f, 88f), new Vector2(380f, 82f), "RESUME", AccentBlue, 32, ProceduralAssets.GetPlayIcon(), () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.ResumeGame();
        });

        CreateGlassButton(card, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(380f, 76f), "RESTART", GlassSecondaryTint, 29, ProceduralAssets.GetRestartIcon(), () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.RestartGame();
        });

        CreateGlassButton(card, new Vector2(0.5f, 0.5f), new Vector2(0f, -98f), new Vector2(380f, 76f), "MAIN MENU", GlassSecondaryTint, 28, ProceduralAssets.GetHomeIcon(), () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.GoToTitle();
        });

        // Bottom utility icon row: Sound, Settings, and Windows-only Quit
        float iconSpacing = IsDesktopQuitSupported ? 106f : 56f;
        float startX = IsDesktopQuitSupported ? -iconSpacing : -iconSpacing;

        CreateGlassCircleButton(card, new Vector2(0.5f, 0f), new Vector2(startX, 58f), 78f, ProceduralAssets.GetSoundIcon(false), GlassSecondaryTint, out pauseSoundIcon, () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
            RefreshSettingsControls();
        }).gameObject.name = "PauseSoundButton";

        CreateGlassCircleButton(card, new Vector2(0.5f, 0f), new Vector2(IsDesktopQuitSupported ? 0f : iconSpacing, 58f), 78f, ProceduralAssets.GetGearIcon(), GlassSecondaryTint, out _, () =>
        {
            SoundManager.Instance?.PlayButton();
            OpenSettings();
        }).gameObject.name = "PauseSettingsButton";

        if (IsDesktopQuitSupported)
        {
            CreateGlassCircleButton(card, new Vector2(0.5f, 0f), new Vector2(iconSpacing, 58f), 78f, ProceduralAssets.GetQuitIcon(), AccentCoral, out _, () =>
            {
                SoundManager.Instance?.PlayButton();
                ScoreManager.instance?.QuitGame();
            }).gameObject.name = "PauseQuitButton";
        }
    }

    // -------------------------------------------------------------------------
    // 5. GAME OVER RETENTION CARD
    // -------------------------------------------------------------------------
    private void BuildGameOverLayer()
    {
        gameOverCardRect = CreateGlassCard(gameOverLayer, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 595f), CardTint, out gameOverCardFX);

        goHeaderText = CreateText(gameOverCardRect, "GAME OVER", 62, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(680f, 82f));
        AddSoftTextShadow(goHeaderText, new Vector2(0f, -4f), new Color(0f, 0.08f, 0.2f, 0.55f));

        // Top-right sound button (plus Quit on Windows)
        CreateGlassCircleButton(gameOverCardRect, new Vector2(1f, 1f), new Vector2(-56f, -56f), 68f, ProceduralAssets.GetSoundIcon(false), GlassSecondaryTint, out goSoundIcon, () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
            RefreshSettingsControls();
        }).gameObject.name = "GameOverSoundButton";

        if (IsDesktopQuitSupported)
        {
            CreateGlassCircleButton(gameOverCardRect, new Vector2(0f, 1f), new Vector2(56f, -56f), 68f, ProceduralAssets.GetQuitIcon(), AccentCoral, out _, () =>
            {
                SoundManager.Instance?.PlayButton();
                ScoreManager.instance?.QuitGame();
            }).gameObject.name = "GameOverQuitButton";
        }

        // NEW BEST glowing badge with its own spring animator
        RectTransform nbRect = CreateGlassPill(gameOverCardRect, new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(236f, 44f), new Color(1f, 0.78f, 0.14f, 0.90f));
        newBestBadgeFX = nbRect.gameObject.AddComponent<CanvasGroup>().gameObject.AddComponent<LiquidGlassModalFX>();
        CreateText(nbRect, "NEW BEST!", 22, FontStyle.Bold, new Color(0.16f, 0.09f, 0.02f, 1f), TextAnchor.MiddleCenter);
        nbRect.gameObject.SetActive(false);

        // 3-column inner glass metrics slot (MEDAL | SCORE | BEST)
        RectTransform row = CreateRoundedBox(gameOverCardRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(730f, 184f), InnerSlotTint);

        CreateText(row, "MEDAL", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.18f, 1f), new Vector2(0.18f, 1f), new Vector2(0f, -30f), new Vector2(180f, 32f));
        RectTransform medalSlot = new GameObject("GoMedal", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        medalSlot.SetParent(row, false);
        medalSlot.anchorMin = medalSlot.anchorMax = new Vector2(0.18f, 0.5f);
        medalSlot.anchoredPosition = new Vector2(0f, -4f);
        medalSlot.sizeDelta = new Vector2(92f, 92f);
        goMedalIcon = medalSlot.GetComponent<Image>();
        goMedalIcon.preserveAspect = true;
        goMedalIcon.raycastTarget = false;
        goMedalLabel = CreateText(row, "NONE", 20, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.18f, 0f), new Vector2(0.18f, 0f), new Vector2(0f, 24f), new Vector2(180f, 30f));

        CreateText(row, "SCORE", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.52f, 1f), new Vector2(0.52f, 1f), new Vector2(0f, -30f), new Vector2(180f, 32f));
        goScoreText = CreateText(row, "0", 72, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.52f, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0f, -14f), new Vector2(210f, 94f));

        CreateText(row, "BEST", 22, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.83f, 1f), new Vector2(0.83f, 1f), new Vector2(0f, -30f), new Vector2(180f, 32f));
        goBestText = CreateText(row, "0", 66, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter,
            new Vector2(0.83f, 0.5f), new Vector2(0.83f, 0.5f), new Vector2(0f, -14f), new Vector2(210f, 90f));

        // Next milestone progress bar
        goProgressLabel = CreateText(gameOverCardRect, "5 pipes to BRONZE medal", 23, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -98f), new Vector2(680f, 36f));

        RectTransform barBg = CreateRoundedBox(gameOverCardRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -136f), new Vector2(630f, 22f), new Color(1f, 1f, 1f, 0.16f));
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
        goProgressFill.raycastTarget = false;

        goStatsText = CreateText(gameOverCardRect, "FLIGHTS: 0   •   TOTAL PIPES: 0", 21, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(680f, 32f));

        // Action buttons: PLAY AGAIN + MAIN MENU
        CreateGlassButton(gameOverCardRect, new Vector2(0.5f, 0f), new Vector2(-128f, 68f), new Vector2(360f, 84f), "PLAY AGAIN", AccentEmerald, 32, ProceduralAssets.GetRestartIcon(), () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.RestartGame();
        });

        CreateGlassButton(gameOverCardRect, new Vector2(0.5f, 0f), new Vector2(204f, 68f), new Vector2(260f, 84f), "MENU", GlassSecondaryTint, 28, ProceduralAssets.GetHomeIcon(), () =>
        {
            SoundManager.Instance?.PlayButton();
            ScoreManager.instance?.GoToTitle();
        });
    }

    // -------------------------------------------------------------------------
    // 6. SETTINGS / AUDIO MODAL (Liquid Glass)
    // -------------------------------------------------------------------------
    private void BuildSettingsLayer()
    {
        float cardH = IsDesktopQuitSupported ? 600f : 520f;
        RectTransform card = CreateGlassCard(settingsLayer, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(730f, cardH), CardTint, out settingsCardFX);

        Text heading = CreateText(card, "SETTINGS", 52, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(460f, 70f));
        AddSoftTextShadow(heading, new Vector2(0f, -3f), new Color(0f, 0f, 0f, 0.45f));

        CreateGlassCircleButton(card, new Vector2(1f, 1f), new Vector2(-56f, -56f), 68f, ProceduralAssets.GetCloseIcon(), GlassSecondaryTint, out _, () =>
        {
            SoundManager.Instance?.PlayButton();
            CloseSettings();
        }).gameObject.name = "SettingsCloseButton";

        float yCursor = cardH * 0.5f - 154f;

        // Row 1: Sound Volume & Mute Toggle
        RectTransform audioRow = CreateRoundedBox(card, new Vector2(0.5f, 0.5f), new Vector2(0f, yCursor), new Vector2(630f, 102f), InnerSlotTint);

        RectTransform muteBtn = CreateGlassButton(audioRow, new Vector2(0f, 0.5f), new Vector2(108f, 0f), new Vector2(180f, 64f), "SOUND", GlassSecondaryTint, 24, ProceduralAssets.GetSoundIcon(false), () =>
        {
            SoundManager.Instance?.ToggleMute();
            RefreshSoundIcons();
            RefreshSettingsControls();
        });
        settingsSoundIcon = muteBtn.Find("BtnIcon")?.GetComponent<Image>();
        settingsMuteLabel = muteBtn.Find("Text")?.GetComponent<Text>();

        CreateText(audioRow, "VOLUME", 20, FontStyle.Bold, TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12f, 24f), new Vector2(150f, 28f));
        volumeValueText = CreateText(audioRow, "100%", 20, FontStyle.Bold, AccentCyan, TextAnchor.MiddleRight,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-46f, 24f), new Vector2(100f, 28f));

        volumeSlider = CreateGlassSlider(audioRow, new Vector2(0.5f, 0.5f), new Vector2(92f, -14f), new Vector2(360f, 34f), val =>
        {
            SoundManager.Instance?.SetVolume(val);
            RefreshSoundIcons();
            RefreshSettingsControls();
        });

        yCursor -= 108f;

        // Row 2: Screen Shake & FX toggle
        RectTransform shakeRow = CreateRoundedBox(card, new Vector2(0.5f, 0.5f), new Vector2(0f, yCursor), new Vector2(630f, 84f), InnerSlotTint);
        CreateText(shakeRow, "CAMERA SHAKE & FX", 24, FontStyle.Bold, TextWhite, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(190f, 0f), new Vector2(320f, 44f));

        RectTransform shakeBtn = CreateGlassButton(shakeRow, new Vector2(1f, 0.5f), new Vector2(-106f, 0f), new Vector2(168f, 56f), "ON", AccentBlue, 23, ProceduralAssets.GetCheckIcon(), () =>
        {
            if (JuiceFX.Instance != null)
            {
                JuiceFX.Instance.SetScreenShakeEnabled(!JuiceFX.Instance.ScreenShakeEnabled);
            }
            SoundManager.Instance?.PlayButton();
            RefreshSettingsControls();
        });
        settingsShakeCheck = shakeBtn.Find("BtnIcon")?.GetComponent<Image>();
        settingsShakeLabel = shakeBtn.Find("Text")?.GetComponent<Text>();

        yCursor -= 96f;

        // Row 3 (Windows only): Fullscreen / Windowed & Resolution selector
        if (IsDesktopQuitSupported)
        {
            RectTransform displayRow = CreateRoundedBox(card, new Vector2(0.5f, 0.5f), new Vector2(0f, yCursor), new Vector2(630f, 84f), InnerSlotTint);
            CreateText(displayRow, "DISPLAY", 24, FontStyle.Bold, TextWhite, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(115f, 0f), new Vector2(170f, 44f));

            RectTransform modeBtn = CreateGlassButton(displayRow, new Vector2(0.5f, 0.5f), new Vector2(-2f, 0f), new Vector2(194f, 56f), "FULLSCREEN", GlassSecondaryTint, 21, null, () =>
            {
                SoundManager.Instance?.PlayButton();
                bool nextFullscreen = !Screen.fullScreen;
                var res = DesktopResolutions[desktopResIndex];
                ResponsiveWorld.Instance?.SetDisplayMode(nextFullscreen, res.w, res.h);
                RefreshSettingsControls();
            });
            settingsDisplayModeLabel = modeBtn.Find("Text")?.GetComponent<Text>();

            RectTransform resBtn = CreateGlassButton(displayRow, new Vector2(1f, 0.5f), new Vector2(-112f, 0f), new Vector2(190f, 56f), "1920x1080", GlassSecondaryTint, 21, null, () =>
            {
                SoundManager.Instance?.PlayButton();
                desktopResIndex = (desktopResIndex + 1) % DesktopResolutions.Length;
                var res = DesktopResolutions[desktopResIndex];
                ResponsiveWorld.Instance?.SetDisplayMode(Screen.fullScreen, res.w, res.h);
                RefreshSettingsControls();
            });
            settingsResLabel = resBtn.Find("Text")?.GetComponent<Text>();

            yCursor -= 90f;
        }

        // Controls guide strip
        string controlsHint = IsDesktopQuitSupported
            ? "Click / Space / Up Arrow: Flap   •   Esc: Pause"
            : "Tap anywhere to Flap   •   Landscape Auto-Rotation";
        CreateText(card, controlsHint, 20, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(640f, 34f));

        // Bottom row: Reset Stats + DONE
        RectTransform resetBtn = CreateGlassButton(card, new Vector2(0.5f, 0f), new Vector2(-148f, 66f), new Vector2(260f, 76f), "RESET STATS", AccentCoral, 24, null, () =>
        {
            SoundManager.Instance?.PlayButton();
            if (!resetStatsArmed)
            {
                resetStatsArmed = true;
                if (resetStatsBtnLabel != null) resetStatsBtnLabel.text = "CONFIRM RESET?";
            }
            else
            {
                resetStatsArmed = false;
                ScoreManager.instance?.ResetAllProgress();
                if (resetStatsBtnLabel != null) resetStatsBtnLabel.text = "STATS CLEARED";
            }
        });
        resetStatsBtnLabel = resetBtn.Find("Text")?.GetComponent<Text>();

        CreateGlassButton(card, new Vector2(0.5f, 0f), new Vector2(158f, 66f), new Vector2(260f, 76f), "DONE", AccentEmerald, 30, ProceduralAssets.GetCheckIcon(), () =>
        {
            SoundManager.Instance?.PlayButton();
            CloseSettings();
        });
    }

    // -------------------------------------------------------------------------
    // PUBLIC STATE & MODAL API
    // -------------------------------------------------------------------------
    public void ApplyState(ScoreManager.GameState state)
    {
        currentState = state;
        CloseSettings(true);

        bool showTitle = state == ScoreManager.GameState.Title;
        bool showReady = state == ScoreManager.GameState.Ready;
        bool showHud = state == ScoreManager.GameState.Ready || state == ScoreManager.GameState.Playing;
        bool showPause = state == ScoreManager.GameState.Paused;
        bool showGameOver = state == ScoreManager.GameState.GameOver;

        // Title
        if (showTitle)
        {
            titleLayer.gameObject.SetActive(true);
            titleCardFX?.Show();
            if (ScoreManager.instance != null)
            {
                int best = ScoreManager.instance.HighScore;
                titleBestValue.text = best.ToString();
                titleFlightsValue.text = ScoreManager.instance.GamesPlayed.ToString();
                titleMedalIcon.sprite = ProceduralAssets.GetMedalSprite(ScoreManager.GetMedalTier(best));
            }
        }
        else if (titleLayer.gameObject.activeSelf)
        {
            titleCardFX?.Hide(() =>
            {
                if (currentState != ScoreManager.GameState.Title)
                {
                    titleLayer.gameObject.SetActive(false);
                }
            });
        }

        // Ready
        if (showReady)
        {
            readyLayer.gameObject.SetActive(true);
            readyPillFX?.Show();
        }
        else if (readyLayer.gameObject.activeSelf)
        {
            readyPillFX?.Hide(() =>
            {
                if (currentState != ScoreManager.GameState.Ready)
                {
                    readyLayer.gameObject.SetActive(false);
                }
            });
        }

        // HUD
        hudLayer.gameObject.SetActive(showHud);
        if (showHud)
        {
            UpdateScoreDisplay(
                ScoreManager.instance != null ? ScoreManager.instance.Score : 0,
                ScoreManager.instance != null ? ScoreManager.instance.HighScore : 0,
                ScoreManager.instance != null ? ScoreManager.instance.CurrentStreak : 0,
                false);
        }

        // Pause
        if (showPause)
        {
            pauseLayer.gameObject.SetActive(true);
            pauseCardFX?.Show();
        }
        else if (pauseLayer.gameObject.activeSelf)
        {
            pauseCardFX?.Hide(() =>
            {
                if (currentState != ScoreManager.GameState.Paused && !IsSettingsOpen)
                {
                    pauseLayer.gameObject.SetActive(false);
                }
            });
        }

        // Game Over
        if (showGameOver)
        {
            gameOverLayer.gameObject.SetActive(true);
            gameOverCardFX?.Show();
            if (ScoreManager.instance != null)
            {
                ShowGameOverSummary(ScoreManager.instance);
            }
        }
        else if (gameOverLayer.gameObject.activeSelf)
        {
            newBestBadgeFX?.Hide(null, true);
            gameOverCardFX?.Hide(() =>
            {
                if (currentState != ScoreManager.GameState.GameOver)
                {
                    gameOverLayer.gameObject.SetActive(false);
                }
            });
        }

        UpdateBackdropVisibility();
        RefreshSoundIcons();
    }

    public void OpenSettings()
    {
        IsSettingsOpen = true;
        resetStatsArmed = false;
        if (resetStatsBtnLabel != null) resetStatsBtnLabel.text = "RESET STATS";
        RefreshSettingsControls();
        settingsLayer.gameObject.SetActive(true);
        settingsCardFX?.Show();
        UpdateBackdropVisibility();
    }

    public void CloseSettings(bool immediate = false)
    {
        IsSettingsOpen = false;
        resetStatsArmed = false;
        if (settingsCardFX != null)
        {
            settingsCardFX.Hide(() =>
            {
                if (!IsSettingsOpen)
                {
                    settingsLayer.gameObject.SetActive(false);
                }
            }, immediate);
        }
        else if (settingsLayer != null)
        {
            settingsLayer.gameObject.SetActive(false);
        }
        UpdateBackdropVisibility();
    }

    private void UpdateBackdropVisibility()
    {
        if (modalDimBackdrop == null) return;
        bool needBackdrop = IsSettingsOpen ||
                            currentState == ScoreManager.GameState.Paused ||
                            currentState == ScoreManager.GameState.GameOver;
        modalDimBackdrop.gameObject.SetActive(needBackdrop);
    }

    public void ResetTransientUI()
    {
        if (countUpRoutine != null)
        {
            StopCoroutine(countUpRoutine);
            countUpRoutine = null;
        }
        if (popupLayer != null)
        {
            for (int i = popupLayer.childCount - 1; i >= 0; i--)
            {
                GameObject child = popupLayer.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }
        flashAlpha = 0f;
        if (flashOverlay != null)
        {
            flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        }
        scorePopScale = 1f;
        if (scorePillRect != null) scorePillRect.localScale = Vector3.one;
        CloseSettings(true);
    }

    public void RefreshStatsAndSettings()
    {
        if (ScoreManager.instance != null)
        {
            titleBestValue.text = ScoreManager.instance.HighScore.ToString();
            titleFlightsValue.text = ScoreManager.instance.GamesPlayed.ToString();
            titleMedalIcon.sprite = ProceduralAssets.GetMedalSprite(ScoreManager.GetMedalTier(ScoreManager.instance.HighScore));
        }
        RefreshSettingsControls();
    }

    private void RefreshSettingsControls()
    {
        bool muted = SoundManager.Instance != null && SoundManager.Instance.IsMuted;
        float vol = SoundManager.Instance != null ? SoundManager.Instance.MasterVolume : 1f;

        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
        if (volumeValueText != null) volumeValueText.text = muted ? "MUTED" : $"{Mathf.RoundToInt(vol * 100f)}%";
        if (settingsSoundIcon != null) settingsSoundIcon.sprite = ProceduralAssets.GetSoundIcon(muted);
        if (settingsMuteLabel != null) settingsMuteLabel.text = muted ? "MUTED" : "ON";

        bool shakeOn = JuiceFX.Instance == null || JuiceFX.Instance.ScreenShakeEnabled;
        if (settingsShakeLabel != null) settingsShakeLabel.text = shakeOn ? "ON" : "OFF";
        if (settingsShakeCheck != null) settingsShakeCheck.enabled = shakeOn;

        if (settingsDisplayModeLabel != null)
        {
            settingsDisplayModeLabel.text = Screen.fullScreen ? "FULLSCREEN" : "WINDOWED";
        }
        if (settingsResLabel != null)
        {
            var res = DesktopResolutions[desktopResIndex];
            settingsResLabel.text = $"{res.w}x{res.h}";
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
        rt.sizeDelta = new Vector2(440f, 84f);
        Text t = rt.GetComponent<Text>();
        t.font = uiFont;
        t.text = message;
        t.fontSize = fontSize;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        AddSoftTextShadow(t, new Vector2(0f, -2f), new Color(0f, 0f, 0f, 0.55f));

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

        if (sm.IsNewBest)
        {
            newBestBadgeFX?.Show();
        }
        else
        {
            newBestBadgeFX?.Hide(null, true);
        }

        goBestText.text = best.ToString();
        goMedalIcon.sprite = ProceduralAssets.GetMedalSprite(medalTier);
        goMedalLabel.text = ScoreManager.GetMedalName(medalTier);
        goMedalLabel.color = medalTier > 0 ? AccentGold : TextMuted;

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
        countUpRoutine = StartCoroutine(AnimateGameOverScoreCount(finalScore));
    }

    private IEnumerator AnimateGameOverScoreCount(int targetScore)
    {
        float elapsed = 0f;
        const float countDur = 0.34f;
        while (elapsed < countDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / countDur);
            float ease = 1f - Mathf.Pow(1f - u, 3f);
            goScoreText.text = Mathf.RoundToInt(Mathf.Lerp(0f, targetScore, ease)).ToString();
            yield return null;
        }
        goScoreText.text = targetScore.ToString();
    }

    private void RefreshSoundIcons()
    {
        bool muted = SoundManager.Instance != null && SoundManager.Instance.IsMuted;
        Sprite sp = ProceduralAssets.GetSoundIcon(muted);
        if (hudSoundIcon != null) hudSoundIcon.sprite = sp;
        if (titleSoundIcon != null) titleSoundIcon.sprite = sp;
        if (pauseSoundIcon != null) pauseSoundIcon.sprite = sp;
        if (goSoundIcon != null) goSoundIcon.sprite = sp;
        if (settingsSoundIcon != null) settingsSoundIcon.sprite = sp;
    }

    private void Update()
    {
        if (Screen.width != lastScreenW || Screen.height != lastScreenH || Screen.safeArea != lastSafeArea)
        {
            ApplySafeArea();
        }

        float dt = Time.unscaledDeltaTime;

        if (scorePillRect != null)
        {
            scorePopScale = Mathf.Lerp(scorePopScale, 1f, Mathf.Min(1f, dt * 11f));
            scorePillRect.localScale = Vector3.one * scorePopScale;
        }

        if (skyBadgeText != null && ResponsiveWorld.Instance != null && hudLayer.gameObject.activeSelf)
        {
            skyBadgeText.text = ResponsiveWorld.Instance.SkyPhaseName;
        }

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
    // MULTI-LAYER LIQUID GLASS UI BUILDER HELPERS
    // -------------------------------------------------------------------------
    private RectTransform CreateGlassCard(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color tint, out LiquidGlassModalFX modalFx)
    {
        GameObject container = new GameObject("GlassCard", typeof(RectTransform), typeof(CanvasGroup), typeof(LiquidGlassModalFX));
        container.transform.SetParent(parent, false);
        RectTransform rt = container.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        modalFx = container.GetComponent<LiquidGlassModalFX>();

        // 1. Soft elevation drop shadow behind the card
        GameObject shadow = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
        shadow.transform.SetParent(rt, false);
        RectTransform sRt = shadow.GetComponent<RectTransform>();
        sRt.anchorMin = Vector2.zero;
        sRt.anchorMax = Vector2.one;
        sRt.offsetMin = new Vector2(-24f, -34f);
        sRt.offsetMax = new Vector2(24f, 12f);
        Image sImg = shadow.GetComponent<Image>();
        sImg.sprite = ProceduralAssets.GetSoftShadowSprite();
        sImg.type = Image.Type.Sliced;
        sImg.raycastTarget = false;

        // 2. Frosted tinted glass body (blocks taps behind modal)
        GameObject body = new GameObject("FrostedBody", typeof(RectTransform), typeof(Image));
        body.transform.SetParent(rt, false);
        StretchFull(body.GetComponent<RectTransform>());
        Image bImg = body.GetComponent<Image>();
        bImg.sprite = ProceduralAssets.GetGlassCardSprite();
        bImg.type = Image.Type.Sliced;
        bImg.color = tint;
        bImg.raycastTarget = true;

        // 3. Un-tinted crisp luminous specular top-edge highlight + outer rim
        GameObject rim = new GameObject("SpecularRim", typeof(RectTransform), typeof(Image));
        rim.transform.SetParent(rt, false);
        StretchFull(rim.GetComponent<RectTransform>());
        Image rImg = rim.GetComponent<Image>();
        rImg.sprite = ProceduralAssets.GetGlassCardRimSprite();
        rImg.type = Image.Type.Sliced;
        rImg.color = Color.white;
        rImg.raycastTarget = false;

        return rt;
    }

    private RectTransform CreateGlassPill(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color tint)
    {
        GameObject container = new GameObject("GlassPill", typeof(RectTransform));
        container.transform.SetParent(parent, false);
        RectTransform rt = container.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        GameObject body = new GameObject("FrostedBody", typeof(RectTransform), typeof(Image));
        body.transform.SetParent(rt, false);
        StretchFull(body.GetComponent<RectTransform>());
        Image bImg = body.GetComponent<Image>();
        bImg.sprite = ProceduralAssets.GetGlassPillSprite();
        bImg.type = Image.Type.Sliced;
        bImg.color = tint;
        bImg.raycastTarget = false;

        GameObject rim = new GameObject("SpecularRim", typeof(RectTransform), typeof(Image));
        rim.transform.SetParent(rt, false);
        StretchFull(rim.GetComponent<RectTransform>());
        Image rImg = rim.GetComponent<Image>();
        rImg.sprite = ProceduralAssets.GetGlassPillRimSprite();
        rImg.type = Image.Type.Sliced;
        rImg.color = Color.white;
        rImg.raycastTarget = false;

        return rt;
    }

    private RectTransform CreateRoundedBox(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color tint)
    {
        GameObject container = new GameObject("RoundedBox", typeof(RectTransform));
        container.transform.SetParent(parent, false);
        RectTransform rt = container.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        GameObject body = new GameObject("FrostedBody", typeof(RectTransform), typeof(Image));
        body.transform.SetParent(rt, false);
        StretchFull(body.GetComponent<RectTransform>());
        Image bImg = body.GetComponent<Image>();
        bImg.sprite = ProceduralAssets.GetGlassCardSprite();
        bImg.type = Image.Type.Sliced;
        bImg.color = tint;
        bImg.raycastTarget = false;

        GameObject rim = new GameObject("SpecularRim", typeof(RectTransform), typeof(Image));
        rim.transform.SetParent(rt, false);
        StretchFull(rim.GetComponent<RectTransform>());
        Image rImg = rim.GetComponent<Image>();
        rImg.sprite = ProceduralAssets.GetGlassCardRimSprite();
        rImg.type = Image.Type.Sliced;
        rImg.color = new Color(1f, 1f, 1f, 0.45f);
        rImg.raycastTarget = false;

        return rt;
    }

    private RectTransform CreateGlassButton(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color tint, int fontSize, Sprite iconSprite, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LiquidGlassButtonFX));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image bodyImg = go.GetComponent<Image>();
        bodyImg.sprite = ProceduralAssets.GetGlassPillSprite();
        bodyImg.type = Image.Type.Sliced;
        bodyImg.color = tint;
        bodyImg.raycastTarget = true;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = bodyImg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(onClick);

        // Hover glow overlay
        GameObject glowGo = new GameObject("HoverGlow", typeof(RectTransform), typeof(Image));
        glowGo.transform.SetParent(rt, false);
        StretchFull(glowGo.GetComponent<RectTransform>());
        Image glowImg = glowGo.GetComponent<Image>();
        glowImg.sprite = ProceduralAssets.GetGlassPillSprite();
        glowImg.type = Image.Type.Sliced;
        glowImg.color = new Color(1f, 1f, 1f, 0f);
        glowImg.raycastTarget = false;

        LiquidGlassButtonFX btnFx = go.GetComponent<LiquidGlassButtonFX>();
        btnFx.hoverOverlay = glowImg;

        // Luminous glass rim on top
        GameObject rimGo = new GameObject("SpecularRim", typeof(RectTransform), typeof(Image));
        rimGo.transform.SetParent(rt, false);
        StretchFull(rimGo.GetComponent<RectTransform>());
        Image rimImg = rimGo.GetComponent<Image>();
        rimImg.sprite = ProceduralAssets.GetGlassPillRimSprite();
        rimImg.type = Image.Type.Sliced;
        rimImg.color = Color.white;
        rimImg.raycastTarget = false;

        if (iconSprite != null)
        {
            GameObject ic = new GameObject("BtnIcon", typeof(RectTransform), typeof(Image));
            ic.transform.SetParent(rt, false);
            RectTransform iRt = ic.GetComponent<RectTransform>();
            float iconSize = Mathf.Min(36f, size.y * 0.44f);
            iRt.anchorMin = iRt.anchorMax = new Vector2(0f, 0.5f);
            iRt.anchoredPosition = new Vector2(36f, 0f);
            iRt.sizeDelta = new Vector2(iconSize, iconSize);
            Image iImg = ic.GetComponent<Image>();
            iImg.sprite = iconSprite;
            iImg.color = TextWhite;
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;
        }

        Text txt = CreateText(rt, label, fontSize, FontStyle.Bold, TextWhite, TextAnchor.MiddleCenter);
        if (iconSprite != null)
        {
            txt.rectTransform.offsetMin = new Vector2(30f, 0f);
            txt.rectTransform.offsetMax = new Vector2(-12f, 0f);
        }
        AddSoftTextShadow(txt, new Vector2(0f, -2f), new Color(0f, 0f, 0f, 0.38f));
        return rt;
    }

    private RectTransform CreateGlassCircleButton(Transform parent, Vector2 anchor, Vector2 pos, float size, Sprite iconSprite, Color tint, out Image iconOut, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("GlassCircleBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LiquidGlassButtonFX));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);

        Image bg = go.GetComponent<Image>();
        bg.sprite = ProceduralAssets.GetGlassCircleSprite();
        bg.type = Image.Type.Simple;
        bg.color = tint;
        bg.raycastTarget = true;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(onClick);

        GameObject glowGo = new GameObject("HoverGlow", typeof(RectTransform), typeof(Image));
        glowGo.transform.SetParent(rt, false);
        StretchFull(glowGo.GetComponent<RectTransform>());
        Image glowImg = glowGo.GetComponent<Image>();
        glowImg.sprite = ProceduralAssets.GetGlassCircleSprite();
        glowImg.type = Image.Type.Simple;
        glowImg.color = new Color(1f, 1f, 1f, 0f);
        glowImg.raycastTarget = false;

        LiquidGlassButtonFX btnFx = go.GetComponent<LiquidGlassButtonFX>();
        btnFx.hoverOverlay = glowImg;

        GameObject rimGo = new GameObject("SpecularRim", typeof(RectTransform), typeof(Image));
        rimGo.transform.SetParent(rt, false);
        StretchFull(rimGo.GetComponent<RectTransform>());
        Image rimImg = rimGo.GetComponent<Image>();
        rimImg.sprite = ProceduralAssets.GetGlassCircleRimSprite();
        rimImg.type = Image.Type.Simple;
        rimImg.color = Color.white;
        rimImg.raycastTarget = false;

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

    private Slider CreateGlassSlider(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction<float> onValueChanged)
    {
        GameObject sliderGo = new GameObject("GlassSlider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(parent, false);
        RectTransform sRt = sliderGo.GetComponent<RectTransform>();
        sRt.anchorMin = sRt.anchorMax = anchor;
        sRt.anchoredPosition = pos;
        sRt.sizeDelta = size;

        // Track background
        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(sRt, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.30f);
        bgRt.anchorMax = new Vector2(1f, 0.70f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bgGo.GetComponent<Image>();
        bgImg.sprite = ProceduralAssets.GetGlassPillSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(1f, 1f, 1f, 0.18f);

        // Fill area
        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(sRt, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.30f);
        faRt.anchorMax = new Vector2(1f, 0.70f);
        faRt.offsetMin = new Vector2(4f, 0f);
        faRt.offsetMax = new Vector2(-4f, 0f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(faRt, false);
        RectTransform fRt = fillGo.GetComponent<RectTransform>();
        StretchFull(fRt);
        Image fImg = fillGo.GetComponent<Image>();
        fImg.sprite = ProceduralAssets.GetGlassPillSprite();
        fImg.type = Image.Type.Sliced;
        fImg.color = AccentCyan;

        // Handle slide area
        GameObject handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
        handleArea.transform.SetParent(sRt, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        StretchFull(haRt);
        haRt.offsetMin = new Vector2(16f, 0f);
        haRt.offsetMax = new Vector2(-16f, 0f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGo.transform.SetParent(haRt, false);
        RectTransform hRt = handleGo.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(32f, 32f);
        Image hImg = handleGo.GetComponent<Image>();
        hImg.sprite = ProceduralAssets.GetGlassCircleSprite();
        hImg.color = Color.white;

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.onValueChanged.AddListener(onValueChanged);

        return slider;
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
