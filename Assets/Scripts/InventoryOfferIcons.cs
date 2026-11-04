using UnityEngine;

/// <summary>웨이브 보상 스탯·스킬용 런타임 아이콘(64×64).</summary>
public static class InventoryOfferIcons
{
    const int Size = 64;
    static readonly System.Collections.Generic.Dictionary<string, Sprite> Cache = new();

    public static Sprite Get(WaveBonusOffer offer)
    {
        string key = offer.isSkill ? $"sk_{offer.skill}_{offer.skillTier}" : $"st_{offer.stat}";
        if (Cache.TryGetValue(key, out Sprite cached))
            return cached;

        Sprite sprite = offer.isSkill
            ? BuildSkillIcon(offer.skill, offer.skillTier)
            : BuildStatIcon(offer.stat);
        Cache[key] = sprite;
        return sprite;
    }

    public static Sprite GetEmptySlotFrame()
    {
        const string key = "empty";
        if (Cache.TryGetValue(key, out Sprite cached))
            return cached;

        Color[] px = NewBuffer();
        FillRect(px, 0, 0, Size, Size, new Color(0.07f, 0.09f, 0.13f, 0.92f));
        StrokeRect(px, 2, 2, Size - 4, Size - 4, new Color(0.28f, 0.34f, 0.42f, 0.85f), 2);
        StrokeRect(px, 8, 8, Size - 16, Size - 16, new Color(0.16f, 0.2f, 0.26f, 0.55f), 1);
        Cache[key] = CreateSprite(px);
        return Cache[key];
    }

    static Sprite BuildStatIcon(StatOfferKind kind)
    {
        Color[] px = NewBuffer();
        FillRect(px, 0, 0, Size, Size, new Color(0.06f, 0.08f, 0.12f, 1f));
        StrokeRect(px, 3, 3, Size - 6, Size - 6, new Color(0.22f, 0.28f, 0.36f, 1f), 2);

        switch (kind)
        {
            case StatOfferKind.MaxHealthPlus20:
                FillCircle(px, 32, 30, 16, new Color(0.92f, 0.28f, 0.38f, 1f));
                DrawPlus(px, 32, 30, 10, new Color(1f, 0.55f, 0.6f, 1f));
                break;
            case StatOfferKind.MaxStaminaPlus15:
                DrawBolt(px, 32, 32, new Color(0.35f, 0.95f, 0.5f, 1f));
                break;
            case StatOfferKind.MoveSpeedPlus5Pct:
                DrawArrow(px, 32, 32, new Color(0.45f, 0.75f, 1f, 1f), horizontal: true);
                break;
            case StatOfferKind.AttackSpeedPlus5Pct:
                DrawSlash(px, 32, 32, new Color(1f, 0.72f, 0.32f, 1f));
                break;
            case StatOfferKind.HpRegenPlus1PerSec:
                FillCircle(px, 32, 30, 14, new Color(0.92f, 0.28f, 0.38f, 0.5f));
                DrawArrow(px, 32, 32, new Color(0.4f, 0.95f, 0.65f, 1f), horizontal: false);
                break;
            case StatOfferKind.DamageAbsorbPlus3:
                DrawShield(px, 32, 34, new Color(1f, 0.78f, 0.3f, 1f));
                break;
            case StatOfferKind.IncomingDamageDown5Pct:
                DrawShield(px, 32, 34, new Color(0.45f, 0.82f, 1f, 1f));
                break;
            case StatOfferKind.StaminaCostDown10Pct:
                DrawHourglass(px, 32, 32, new Color(0.35f, 0.95f, 0.5f, 1f));
                break;
            case StatOfferKind.AttackDamagePlus4:
                DrawSlash(px, 32, 32, new Color(0.95f, 0.25f, 0.2f, 1f));
                break;
            case StatOfferKind.CritChancePlus5Pct:
                FillCircle(px, 32, 32, 14, new Color(1f, 0.69f, 0.13f, 1f));
                DrawPlus(px, 32, 32, 10, new Color(1f, 0.95f, 0.7f, 1f));
                break;
            case StatOfferKind.CritDamagePlus20Pct:
                FillCircle(px, 32, 32, 16, new Color(1f, 0.69f, 0.13f, 0.45f));
                DrawSlash(px, 32, 32, new Color(1f, 0.69f, 0.13f, 1f));
                break;
            case StatOfferKind.PenetrationPlus8Pct:
                DrawShield(px, 32, 34, new Color(0.6f, 0.6f, 0.66f, 1f));
                DrawArrow(px, 32, 32, new Color(1f, 0.45f, 0.3f, 1f), horizontal: true);
                break;
            default:
                DrawPlus(px, 32, 32, 8, Color.white);
                break;
        }

        return CreateSprite(px);
    }

    static Sprite BuildSkillIcon(SkillOfferKind skill, SkillTier tier)
    {
        Color[] px = NewBuffer();
        Color tierColor = SkillTierUtil.GetColor(tier);
        FillRect(px, 0, 0, Size, Size, new Color(0.05f, 0.07f, 0.11f, 1f));
        FillCircle(px, 32, 32, 24, new Color(tierColor.r * 0.22f, tierColor.g * 0.22f, tierColor.b * 0.22f, 1f));
        StrokeCircle(px, 32, 32, 24, tierColor, 3);
        StrokeCircle(px, 32, 32, 18, new Color(0.12f, 0.14f, 0.2f, 1f), 2);

        Color letterColor = Color.Lerp(Color.white, tierColor, 0.35f);
        char letter = skill switch
        {
            SkillOfferKind.CrossSlash => 'Q',
            SkillOfferKind.BladeBolt => 'W',
            SkillOfferKind.SlashDash => 'E',
            SkillOfferKind.BladeStorm => 'R',
            _ => '?'
        };
        DrawGlyph(px, letter, 32, 34, letterColor);

        return CreateSprite(px);
    }

    static Color[] NewBuffer()
    {
        return new Color[Size * Size];
    }

    static Sprite CreateSprite(Color[] px)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    static void FillRect(Color[] px, int x, int y, int w, int h, Color c)
    {
        for (int j = y; j < y + h; j++)
        {
            for (int i = x; i < x + w; i++)
                Set(px, i, j, c);
        }
    }

    static void StrokeRect(Color[] px, int x, int y, int w, int h, Color c, int thickness)
    {
        for (int t = 0; t < thickness; t++)
        {
            for (int i = x; i < x + w; i++)
            {
                Set(px, i, y + t, c);
                Set(px, i, y + h - 1 - t, c);
            }

            for (int j = y; j < y + h; j++)
            {
                Set(px, x + t, j, c);
                Set(px, x + w - 1 - t, j, c);
            }
        }
    }

    static void FillCircle(Color[] px, int cx, int cy, int r, Color c)
    {
        for (int y = -r; y <= r; y++)
        {
            for (int x = -r; x <= r; x++)
            {
                if (x * x + y * y <= r * r)
                    Set(px, cx + x, cy + y, c);
            }
        }
    }

    static void StrokeCircle(Color[] px, int cx, int cy, int r, Color c, int thickness)
    {
        for (int t = 0; t < thickness; t++)
        {
            int rt = r - t;
            for (int y = -rt; y <= rt; y++)
            {
                for (int x = -rt; x <= rt; x++)
                {
                    int d2 = x * x + y * y;
                    if (d2 >= (rt - 1) * (rt - 1) && d2 <= rt * rt)
                        Set(px, cx + x, cy + y, c);
                }
            }
        }
    }

    static void DrawPlus(Color[] px, int cx, int cy, int arm, Color c)
    {
        FillRect(px, cx - arm / 2, cy - 2, arm, 5, c);
        FillRect(px, cx - 2, cy - arm / 2, 5, arm, c);
    }

    static void DrawBolt(Color[] px, int cx, int cy, Color c)
    {
        int[,] pts = { { 0, -14 }, { 6, -2 }, { 2, -2 }, { 8, 14 }, { -2, 4 }, { 2, 4 }, { -6, -14 } };
        for (int i = 0; i < pts.GetLength(0); i++)
            FillRect(px, cx + pts[i, 0] - 2, cy + pts[i, 1] - 2, 5, 5, c);
    }

    static void DrawArrow(Color[] px, int cx, int cy, Color c, bool horizontal)
    {
        if (horizontal)
        {
            FillRect(px, cx - 14, cy - 3, 22, 7, c);
            FillRect(px, cx + 6, cy - 8, 8, 8, c);
            FillRect(px, cx + 6, cy + 1, 8, 8, c);
        }
        else
        {
            FillRect(px, cx - 3, cy - 14, 7, 22, c);
            FillRect(px, cx - 8, cy + 6, 8, 8, c);
            FillRect(px, cx + 1, cy + 6, 8, 8, c);
        }
    }

    static void DrawSlash(Color[] px, int cx, int cy, Color c)
    {
        for (int i = -16; i <= 16; i++)
            FillRect(px, cx + i - 2, cy - i - 2, 5, 5, c);
    }

    static void DrawHourglass(Color[] px, int cx, int cy, Color c)
    {
        FillRect(px, cx - 10, cy - 14, 20, 5, c);
        FillRect(px, cx - 10, cy + 9, 20, 5, c);
        for (int i = -8; i <= 8; i++)
            FillRect(px, cx + i - 2, cy + i - 2, 5, 5, c);
    }

    static void DrawShield(Color[] px, int cx, int cy, Color c)
    {
        FillCircle(px, cx, cy, 14, c);
        FillRect(px, cx - 8, cy + 4, 16, 12, new Color(0.06f, 0.08f, 0.12f, 1f));
        FillCircle(px, cx, cy - 2, 8, new Color(0.55f, 0.88f, 1f, 1f));
    }

    static void DrawGlyph(Color[] px, char letter, int cx, int cy, Color c)
    {
        bool[,] g = letter switch
        {
            'Q' => GlyphQ,
            'W' => GlyphW,
            'E' => GlyphE,
            'R' => GlyphR,
            _ => GlyphQ
        };

        int gw = g.GetLength(0);
        int gh = g.GetLength(1);
        int ox = cx - gw / 2;
        int oy = cy - gh / 2;
        for (int y = 0; y < gh; y++)
        {
            for (int x = 0; x < gw; x++)
            {
                if (!g[x, y]) continue;
                FillRect(px, ox + x * 3, oy + y * 3, 4, 4, c);
            }
        }
    }

    static void Set(Color[] px, int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= Size || y >= Size) return;
        px[y * Size + x] = c;
    }

    static readonly bool[,] GlyphQ =
    {
        { true, true, true, true, true },
        { true, false, false, false, true },
        { true, false, false, true, true },
        { true, false, false, false, true },
        { true, true, true, true, true },
        { false, false, false, true, true },
        { false, false, false, false, false }
    };

    static readonly bool[,] GlyphW =
    {
        { true, false, false, false, true },
        { true, false, false, false, true },
        { true, false, true, false, true },
        { true, true, false, true, true },
        { true, false, false, false, true },
        { true, false, false, false, true },
        { false, false, false, false, false }
    };

    static readonly bool[,] GlyphE =
    {
        { true, true, true, true, true },
        { true, false, false, false, false },
        { true, true, true, true, false },
        { true, false, false, false, false },
        { true, true, true, true, true },
        { false, false, false, false, false },
        { false, false, false, false, false }
    };

    static readonly bool[,] GlyphR =
    {
        { true, true, true, true, false },
        { true, false, false, false, true },
        { true, true, true, true, false },
        { true, false, true, false, false },
        { true, false, false, true, false },
        { true, false, false, false, true },
        { false, false, false, false, false }
    };
}
