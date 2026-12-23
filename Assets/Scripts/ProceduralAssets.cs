using UnityEngine;

/// <summary>
/// Generates crisp, anti-aliased procedural iOS 26 Liquid Glass UI sprites,
/// vector icons, medals, sky gradients, and particle textures at runtime.
/// Zero external asset dependencies and fully IL2CPP Android compatible.
/// </summary>
public static class ProceduralAssets
{
    private static Sprite glassCardSprite;
    private static Sprite glassPillSprite;
    private static Sprite glassCircleSprite;
    private static Sprite glassHighlightSprite;
    private static Sprite softShadowSprite;
    private static Sprite softGlowSprite;
    private static Sprite particleCircleSprite;
    private static Sprite sparkleSprite;
    private static Sprite soundOnIcon;
    private static Sprite soundOffIcon;
    private static Sprite pauseIcon;
    private static Sprite playIcon;
    private static Sprite restartIcon;
    private static Sprite[] medalSprites;

    private static float SdRoundedBox(Vector2 p, Vector2 halfSize, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x) - halfSize.x + r, Mathf.Abs(p.y) - halfSize.y + r);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Vector2.Max(q, Vector2.zero).magnitude - r;
    }

    private static Sprite CreateGlassRect(int w, int h, float radius, float fillTopAlpha, float fillBottomAlpha, float rimStrength, float borderWidth)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
        Vector2 halfSize = new Vector2((w - 2) * 0.5f, (h - 2) * 0.5f);
        Color32[] pixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float dist = SdRoundedBox(new Vector2(x, y) - center, halfSize, radius);
                float alphaMask = Mathf.Clamp01(0.5f - dist);

                if (alphaMask <= 0.001f)
                {
                    pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // Vertical translucent frosted fill
                float baseAlpha = Mathf.Lerp(fillBottomAlpha, fillTopAlpha, v);

                // Subtle diagonal liquid sheen band across upper-left
                float sheenCoord = (u * 0.55f + v * 0.85f);
                float sheen = Mathf.Exp(-Mathf.Pow((sheenCoord - 0.92f) / 0.28f, 2f)) * 0.20f;

                // Inner specular top highlight (iOS Liquid Glass top lip)
                float topRim = Mathf.Clamp01(1f - Mathf.Abs(dist + 1.8f) / 2.6f) * Mathf.Clamp01((v - 0.35f) * 2.2f) * rimStrength;

                // Subtle cool bottom inner refraction lip
                float bottomRim = Mathf.Clamp01(1f - Mathf.Abs(dist + 1.8f) / 2.4f) * Mathf.Clamp01((0.38f - v) * 2.4f) * (rimStrength * 0.45f);

                // Crisp outer glass stroke border
                float outerBorder = Mathf.Clamp01(1f - Mathf.Abs(dist + borderWidth * 0.5f) / (borderWidth * 0.72f)) * (0.42f + 0.30f * v);

                float finalAlpha = Mathf.Clamp01((baseAlpha + sheen * 0.45f + topRim * 0.65f + bottomRim * 0.35f + outerBorder * 0.55f) * alphaMask);

                // Cool-white refractive tint (slight cyan-white on bottom rim, pure white on top rim)
                float r = Mathf.Clamp01(0.96f + topRim * 0.04f - bottomRim * 0.06f);
                float g = Mathf.Clamp01(0.98f + topRim * 0.02f);
                float b = 1.0f;

                pixels[y * w + x] = new Color(r, g, b, finalAlpha);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        int bPx = Mathf.CeilToInt(radius) + 2;
        bPx = Mathf.Min(bPx, Mathf.Min(w, h) / 2 - 1);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bPx, bPx, bPx, bPx));
    }

    public static Sprite GetGlassCardSprite()
    {
        if (glassCardSprite == null)
        {
            glassCardSprite = CreateGlassRect(128, 128, 30f, 0.30f, 0.14f, 0.92f, 2.2f);
        }
        return glassCardSprite;
    }

    public static Sprite GetGlassPillSprite()
    {
        if (glassPillSprite == null)
        {
            glassPillSprite = CreateGlassRect(128, 96, 46f, 0.34f, 0.16f, 0.95f, 2.2f);
        }
        return glassPillSprite;
    }

    public static Sprite GetGlassCircleSprite()
    {
        if (glassCircleSprite == null)
        {
            glassCircleSprite = CreateGlassRect(128, 128, 62f, 0.36f, 0.16f, 1.0f, 2.4f);
        }
        return glassCircleSprite;
    }

    public static Sprite GetGlassHighlightSprite()
    {
        if (glassHighlightSprite == null)
        {
            glassHighlightSprite = CreateGlassRect(128, 96, 46f, 0.88f, 0.62f, 1.0f, 2.2f);
        }
        return glassHighlightSprite;
    }

    public static Sprite GetSoftShadowSprite()
    {
        if (softShadowSprite != null) return softShadowSprite;
        int w = 128, h = 128;
        float r = 28f;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
        Vector2 halfSize = new Vector2((w - 36) * 0.5f, (h - 36) * 0.5f);
        Color32[] pixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = SdRoundedBox(new Vector2(x, y) - center, halfSize, r);
                float a = Mathf.Clamp01(1f - (d + 4f) / 22f);
                a = a * a * 0.48f;
                pixels[y * w + x] = new Color(0.03f, 0.08f, 0.18f, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        softShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(44, 44, 44, 44));
        return softShadowSprite;
    }

    public static Sprite GetSoftGlowSprite()
    {
        if (softGlowSprite != null) return softGlowSprite;
        int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color32[] pixels = new Color32[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - r);
                a = a * a * a;
                pixels[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        softGlowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return softGlowSprite;
    }

    public static Sprite GetParticleCircleSprite()
    {
        if (particleCircleSprite != null) return particleCircleSprite;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color32[] pixels = new Color32[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) - (c - 3f);
                float a = Mathf.Clamp01(0.5f - d);
                pixels[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        particleCircleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return particleCircleSprite;
    }

    public static Sprite GetSparkleSprite()
    {
        if (sparkleSprite != null) return sparkleSprite;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color32[] pixels = new Color32[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = Mathf.Abs(x - c) / c;
                float ny = Mathf.Abs(y - c) / c;
                float star = Mathf.Clamp01(1f - (Mathf.Pow(nx, 0.55f) + Mathf.Pow(ny, 0.55f)));
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny) * 2.2f);
                float a = Mathf.Clamp01(star * 1.4f + core * 0.8f);
                pixels[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        sparkleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return sparkleSprite;
    }

    public static Sprite GetSolidWhiteSprite()
    {
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
    }

    public static Sprite GetPauseIcon()
    {
        if (pauseIcon != null) return pauseIcon;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d1 = SdRoundedBox(new Vector2(x - 22f, y - 32f), new Vector2(5.5f, 16f), 3f);
                float d2 = SdRoundedBox(new Vector2(x - 42f, y - 32f), new Vector2(5.5f, 16f), 3f);
                float a = Mathf.Clamp01(0.5f - Mathf.Min(d1, d2));
                px[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        pauseIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return pauseIcon;
    }

    public static Sprite GetPlayIcon()
    {
        if (playIcon != null) return playIcon;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x - 21f) / 26f;
                float ny = Mathf.Abs(y - 32f) / 18f;
                float d = Mathf.Max(-nx, ny - (1f - nx) * 0.96f);
                float a = Mathf.Clamp01(0.5f - d * 18f);
                // Smooth rounding tip check
                if (nx < -0.05f || nx > 1.05f) a = 0f;
                px[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        playIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return playIcon;
    }

    public static Sprite GetRestartIcon()
    {
        if (restartIcon != null) return restartIcon;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        Vector2 c = new Vector2(32f, 32f);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float r = p.magnitude;
                float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 16f) / 3.4f);
                bool gap = ang > 25f && ang < 95f;
                float a = gap ? 0f : ring;

                // Arrow head near top
                Vector2 ap = new Vector2(x - 32f, y - 48f);
                float ax = ap.x;
                float ay = Mathf.Abs(ap.y);
                float arrowD = Mathf.Max(-ax - 2f, ay - (8f - ax) * 0.85f);
                float arrowA = (ax > -2f && ax < 10f) ? Mathf.Clamp01(0.5f - arrowD * 1.4f) : 0f;

                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(a, arrowA)));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        restartIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return restartIcon;
    }

    public static Sprite GetSoundIcon(bool muted)
    {
        if (!muted && soundOnIcon != null) return soundOnIcon;
        if (muted && soundOffIcon != null) return soundOffIcon;

        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                // Speaker body
                float body = SdRoundedBox(new Vector2(x - 19f, y - 32f), new Vector2(5.5f, 8f), 2f);
                // Speaker cone
                float cone = 10f;
                if (x >= 20 && x <= 35)
                {
                    float t = (x - 20f) / 15f;
                    float halfH = Mathf.Lerp(7f, 16f, t);
                    cone = Mathf.Abs(y - 32f) - halfH;
                }
                float a = Mathf.Clamp01(0.5f - Mathf.Min(body, cone));

                if (!muted)
                {
                    // Sound arcs
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(30f, 32f));
                    float ang = Mathf.Atan2(y - 32f, x - 30f) * Mathf.Rad2Deg;
                    if (Mathf.Abs(ang) < 42f)
                    {
                        float arc1 = Mathf.Clamp01(1f - Mathf.Abs(dist - 12f) / 2.2f);
                        float arc2 = Mathf.Clamp01(1f - Mathf.Abs(dist - 20f) / 2.2f);
                        a = Mathf.Max(a, Mathf.Max(arc1, arc2));
                    }
                }
                else
                {
                    // Diagonal X
                    Vector2 mp = new Vector2(x - 45f, y - 32f);
                    float d1 = Mathf.Abs(mp.x - mp.y) / 1.414f;
                    float d2 = Mathf.Abs(mp.x + mp.y) / 1.414f;
                    float bound = Mathf.Max(Mathf.Abs(mp.x), Mathf.Abs(mp.y));
                    if (bound < 10f)
                    {
                        float cross = Mathf.Clamp01(1f - Mathf.Min(d1, d2) / 2.4f);
                        a = Mathf.Max(a, cross);
                    }
                }

                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        if (muted) soundOffIcon = sp; else soundOnIcon = sp;
        return sp;
    }

    /// <summary>
    /// tier: 0 = None/Empty, 1 = Bronze, 2 = Silver, 3 = Gold, 4 = Platinum
    /// </summary>
    public static Sprite GetMedalSprite(int tier)
    {
        if (medalSprites == null) medalSprites = new Sprite[5];
        tier = Mathf.Clamp(tier, 0, 4);
        if (medalSprites[tier] != null) return medalSprites[tier];

        Color rimCol, innerTop, innerBot, starCol;
        switch (tier)
        {
            case 1: // Bronze
                rimCol = new Color(0.95f, 0.67f, 0.42f);
                innerTop = new Color(0.86f, 0.52f, 0.25f);
                innerBot = new Color(0.58f, 0.30f, 0.14f);
                starCol = new Color(1f, 0.90f, 0.72f);
                break;
            case 2: // Silver
                rimCol = new Color(0.97f, 0.99f, 1.00f);
                innerTop = new Color(0.84f, 0.89f, 0.95f);
                innerBot = new Color(0.50f, 0.58f, 0.68f);
                starCol = new Color(1f, 1f, 1f);
                break;
            case 3: // Gold
                rimCol = new Color(1.00f, 0.95f, 0.58f);
                innerTop = new Color(1.00f, 0.80f, 0.18f);
                innerBot = new Color(0.82f, 0.52f, 0.06f);
                starCol = new Color(1f, 0.98f, 0.80f);
                break;
            case 4: // Platinum
                rimCol = new Color(0.86f, 0.98f, 1.00f);
                innerTop = new Color(0.62f, 0.88f, 1.00f);
                innerBot = new Color(0.32f, 0.54f, 0.92f);
                starCol = new Color(1f, 1f, 1f);
                break;
            default: // Locked placeholder
                rimCol = new Color(1f, 1f, 1f, 0.38f);
                innerTop = new Color(1f, 1f, 1f, 0.14f);
                innerBot = new Color(1f, 1f, 1f, 0.06f);
                starCol = new Color(1f, 1f, 1f, 0.25f);
                break;
        }

        int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        float c = (s - 1) * 0.5f;

        for (int y = 0; y < s; y++)
        {
            float v = y / (float)(s - 1);
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x - c, y - c);
                float r = p.magnitude;
                float outerMask = Mathf.Clamp01(0.5f - (r - 56f));
                if (outerMask <= 0.001f) { px[y * s + x] = new Color32(0, 0, 0, 0); continue; }

                Color col;
                if (r > 47f)
                {
                    col = Color.Lerp(rimCol * 0.72f, rimCol, Mathf.Clamp01(v * 1.1f));
                }
                else
                {
                    col = Color.Lerp(innerBot, innerTop, v);
                    // Specular gloss arc at top
                    float gloss = Mathf.Exp(-Mathf.Pow((v - 0.76f) / 0.16f, 2f)) * Mathf.Clamp01(1f - Mathf.Abs(p.x) / 42f) * 0.32f;
                    col = Color.Lerp(col, Color.white, gloss);

                    // Crisp 4-point center sparkle star
                    float nx = Mathf.Abs(p.x) / 28f;
                    float ny = Mathf.Abs(p.y) / 28f;
                    float star = Mathf.Clamp01(1f - (Mathf.Pow(nx, 0.58f) + Mathf.Pow(ny, 0.58f)));
                    col = Color.Lerp(col, starCol, Mathf.Clamp01(star * 2.2f));
                }
                col.a *= outerMask;
                px[y * s + x] = col;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        medalSprites[tier] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return medalSprites[tier];
    }
}
