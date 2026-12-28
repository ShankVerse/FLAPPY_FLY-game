using UnityEngine;

/// <summary>
/// Generates crisp, anti-aliased procedural iOS 26 Liquid Glass UI sprites,
/// separated frosted bodies + luminous specular rim overlays, vector icons,
/// medals, and particle textures at runtime with zero external dependencies.
/// </summary>
public static class ProceduralAssets
{
    private static Sprite glassCardBodySprite;
    private static Sprite glassCardRimSprite;
    private static Sprite glassPillBodySprite;
    private static Sprite glassPillRimSprite;
    private static Sprite glassCircleBodySprite;
    private static Sprite glassCircleRimSprite;
    private static Sprite softShadowSprite;
    private static Sprite softGlowSprite;
    private static Sprite particleCircleSprite;
    private static Sprite sparkleSprite;
    private static Sprite solidWhiteSprite;

    private static Sprite soundOnIcon;
    private static Sprite soundOffIcon;
    private static Sprite pauseIcon;
    private static Sprite playIcon;
    private static Sprite restartIcon;
    private static Sprite gearIcon;
    private static Sprite homeIcon;
    private static Sprite quitIcon;
    private static Sprite closeIcon;
    private static Sprite checkIcon;
    private static Sprite[] medalSprites;

    private static float SdRoundedBox(Vector2 p, Vector2 halfSize, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x) - halfSize.x + r, Mathf.Abs(p.y) - halfSize.y + r);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Vector2.Max(q, Vector2.zero).magnitude - r;
    }

    /// <summary>
    /// Creates the frosted translucent body layer that receives the card/button tint color.
    /// Includes subtle vertical depth gradient and fine frosted-glass micro-grain.
    /// </summary>
    private static Sprite CreateGlassBodyRect(int w, int h, float radius, float topAlpha, float bottomAlpha)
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
                float dist = SdRoundedBox(new Vector2(x, y) - center, halfSize, radius);
                float alphaMask = Mathf.Clamp01(0.5f - dist);
                if (alphaMask <= 0.001f)
                {
                    pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // Subtle deterministic frost grain for authentic frosted-glass feel
                float hash = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
                float grain = (hash - Mathf.Floor(hash) - 0.5f) * 0.035f;

                float baseAlpha = Mathf.Lerp(bottomAlpha, topAlpha, v) + grain;
                // Gentle upper brightness boost inside the glass volume
                float innerLight = Mathf.Lerp(0.88f, 1.0f, v);
                pixels[y * w + x] = new Color(innerLight, innerLight * 0.99f + 0.01f, 1f, Mathf.Clamp01(baseAlpha) * alphaMask);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        int bPx = Mathf.Min(Mathf.CeilToInt(radius) + 2, Mathf.Min(w, h) / 2 - 1);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bPx, bPx, bPx, bPx));
    }

    /// <summary>
    /// Creates the un-tinted luminous specular rim + diagonal liquid sheen overlay.
    /// Drawn with Color.white above the tinted body so highlights stay bright and crisp.
    /// </summary>
    private static Sprite CreateGlassRimRect(int w, int h, float radius, float topRimStrength, float borderWidth, float sheenStrength)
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

                // Crisp outer luminous border
                float outerBorder = Mathf.Clamp01(1f - Mathf.Abs(dist + borderWidth * 0.45f) / (borderWidth * 0.75f)) * Mathf.Lerp(0.32f, 0.76f, v);

                // Bright iOS Liquid Glass specular top-edge lip
                float topEdgeFactor = Mathf.Clamp01((v - 0.52f) / 0.48f);
                float topInnerLip = Mathf.Clamp01(1f - Mathf.Abs(dist + 2.4f) / 3.4f) * topEdgeFactor * topRimStrength;

                // Subtle cool bottom inner refraction caustic
                float bottomEdgeFactor = Mathf.Clamp01((0.35f - v) / 0.35f);
                float bottomCaustic = Mathf.Clamp01(1f - Mathf.Abs(dist + 2.2f) / 3.0f) * bottomEdgeFactor * (topRimStrength * 0.38f);

                // Diagonal specular liquid glass sheen across top-left
                float sheenCoord = u * 0.45f + v * 0.88f;
                float sheen = Mathf.Exp(-Mathf.Pow((sheenCoord - 1.04f) / 0.24f, 2f)) * sheenStrength;

                // Broad upper glass dome highlight
                float dome = Mathf.Clamp01((v - 0.62f) / 0.38f) * 0.11f;

                float finalAlpha = Mathf.Clamp01((outerBorder + topInnerLip + bottomCaustic + sheen + dome) * alphaMask);

                float r = Mathf.Clamp01(0.95f + topInnerLip * 0.05f - bottomCaustic * 0.10f);
                float g = Mathf.Clamp01(0.98f + topInnerLip * 0.02f);
                float b = 1.0f;

                pixels[y * w + x] = new Color(r, g, b, finalAlpha);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        int bPx = Mathf.Min(Mathf.CeilToInt(radius) + 2, Mathf.Min(w, h) / 2 - 1);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bPx, bPx, bPx, bPx));
    }

    public static Sprite GetGlassCardSprite()
    {
        if (glassCardBodySprite == null)
        {
            glassCardBodySprite = CreateGlassBodyRect(128, 128, 30f, 0.96f, 0.84f);
        }
        return glassCardBodySprite;
    }

    public static Sprite GetGlassCardRimSprite()
    {
        if (glassCardRimSprite == null)
        {
            glassCardRimSprite = CreateGlassRimRect(128, 128, 30f, 0.72f, 2.2f, 0.16f);
        }
        return glassCardRimSprite;
    }

    public static Sprite GetGlassPillSprite()
    {
        if (glassPillBodySprite == null)
        {
            glassPillBodySprite = CreateGlassBodyRect(128, 96, 46f, 0.98f, 0.85f);
        }
        return glassPillBodySprite;
    }

    public static Sprite GetGlassPillRimSprite()
    {
        if (glassPillRimSprite == null)
        {
            glassPillRimSprite = CreateGlassRimRect(128, 96, 46f, 0.78f, 2.2f, 0.18f);
        }
        return glassPillRimSprite;
    }

    public static Sprite GetGlassCircleSprite()
    {
        if (glassCircleBodySprite == null)
        {
            glassCircleBodySprite = CreateGlassBodyRect(128, 128, 62f, 0.98f, 0.84f);
        }
        return glassCircleBodySprite;
    }

    public static Sprite GetGlassCircleRimSprite()
    {
        if (glassCircleRimSprite == null)
        {
            glassCircleRimSprite = CreateGlassRimRect(128, 128, 62f, 0.84f, 2.4f, 0.20f);
        }
        return glassCircleRimSprite;
    }

    public static Sprite GetGlassHighlightSprite() => GetGlassPillSprite();

    public static Sprite GetSoftShadowSprite()
    {
        if (softShadowSprite != null) return softShadowSprite;
        int w = 128, h = 128;
        float r = 28f;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
        Vector2 halfSize = new Vector2((w - 40) * 0.5f, (h - 40) * 0.5f);
        Color32[] pixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = SdRoundedBox(new Vector2(x, y) - center, halfSize, r);
                float a = Mathf.Clamp01(1f - (d + 2f) / 24f);
                a = a * a * 0.52f;
                pixels[y * w + x] = new Color(0.02f, 0.05f, 0.14f, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        softShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(46, 46, 46, 46));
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
        if (solidWhiteSprite != null) return solidWhiteSprite;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply(false, true);
        solidWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        return solidWhiteSprite;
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

    public static Sprite GetGearIcon()
    {
        if (gearIcon != null) return gearIcon;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        Vector2 c = new Vector2(31.5f, 31.5f);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float r = p.magnitude;
                float ang = Mathf.Atan2(p.y, p.x);
                float teeth = Mathf.Clamp01(Mathf.Cos(ang * 8f) * 0.5f + 0.5f);
                float outerR = Mathf.Lerp(15.5f, 21.5f, Mathf.SmoothStep(0.35f, 0.72f, teeth));
                float outer = Mathf.Clamp01(0.5f - (r - outerR));
                float hole = Mathf.Clamp01((r - 6.8f) + 0.5f);
                float a = Mathf.Min(outer, hole);
                px[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        gearIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return gearIcon;
    }

    public static Sprite GetHomeIcon()
    {
        if (homeIcon != null) return homeIcon;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                // Roof triangle
                float rx = Mathf.Abs(x - 32f);
                float roof = Mathf.Max(rx - (50f - y) * 1.15f, 29f - y);
                // House body
                float body = SdRoundedBox(new Vector2(x - 32f, y - 22f), new Vector2(13f, 11f), 2f);
                float shape = Mathf.Min(roof, body);
                // Door cutout
                float door = SdRoundedBox(new Vector2(x - 32f, y - 16f), new Vector2(4.5f, 7f), 1.5f);
                float a = Mathf.Min(Mathf.Clamp01(0.5f - shape), Mathf.Clamp01(door + 0.5f));
                px[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        homeIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return homeIcon;
    }

    public static Sprite GetQuitIcon()
    {
        if (quitIcon != null) return quitIcon;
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
                float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 16f) / 2.8f);
                bool gap = ang > 55f && ang < 125f;
                float arc = gap ? 0f : ring;
                float stem = Mathf.Clamp01(0.5f - SdRoundedBox(new Vector2(x - 32f, y - 41f), new Vector2(2.6f, 10f), 2f));
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(arc, stem)));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        quitIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return quitIcon;
    }

    public static Sprite GetCloseIcon()
    {
        if (closeIcon != null) return closeIcon;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x - 32f, y - 32f);
                float d1 = Mathf.Abs(p.x - p.y) / 1.414f;
                float d2 = Mathf.Abs(p.x + p.y) / 1.414f;
                float r = p.magnitude;
                float mask = Mathf.Clamp01(0.5f - (r - 17f));
                float stroke = Mathf.Clamp01(1f - Mathf.Min(d1, d2) / 2.8f) * mask;
                px[y * s + x] = new Color(1f, 1f, 1f, stroke);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        closeIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return closeIcon;
    }

    public static Sprite GetCheckIcon()
    {
        if (checkIcon != null) return checkIcon;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d1 = DistanceToSegment(new Vector2(x, y), new Vector2(18f, 31f), new Vector2(28f, 21f));
                float d2 = DistanceToSegment(new Vector2(x, y), new Vector2(28f, 21f), new Vector2(46f, 43f));
                float a = Mathf.Clamp01(1f - (Mathf.Min(d1, d2) - 2.2f) / 1.6f);
                px[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        checkIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return checkIcon;
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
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
                float body = SdRoundedBox(new Vector2(x - 19f, y - 32f), new Vector2(5.5f, 8f), 2f);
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
            case 1:
                rimCol = new Color(0.95f, 0.67f, 0.42f);
                innerTop = new Color(0.86f, 0.52f, 0.25f);
                innerBot = new Color(0.58f, 0.30f, 0.14f);
                starCol = new Color(1f, 0.90f, 0.72f);
                break;
            case 2:
                rimCol = new Color(0.97f, 0.99f, 1.00f);
                innerTop = new Color(0.84f, 0.89f, 0.95f);
                innerBot = new Color(0.50f, 0.58f, 0.68f);
                starCol = new Color(1f, 1f, 1f);
                break;
            case 3:
                rimCol = new Color(1.00f, 0.95f, 0.58f);
                innerTop = new Color(1.00f, 0.80f, 0.18f);
                innerBot = new Color(0.82f, 0.52f, 0.06f);
                starCol = new Color(1f, 0.98f, 0.80f);
                break;
            case 4:
                rimCol = new Color(0.86f, 0.98f, 1.00f);
                innerTop = new Color(0.62f, 0.88f, 1.00f);
                innerBot = new Color(0.32f, 0.54f, 0.92f);
                starCol = new Color(1f, 1f, 1f);
                break;
            default:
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
                    float gloss = Mathf.Exp(-Mathf.Pow((v - 0.76f) / 0.16f, 2f)) * Mathf.Clamp01(1f - Mathf.Abs(p.x) / 42f) * 0.32f;
                    col = Color.Lerp(col, Color.white, gloss);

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
