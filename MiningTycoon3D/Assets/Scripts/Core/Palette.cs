using UnityEngine;

namespace DeepCore.Core
{
    /// <summary>
    /// Single source of truth for DeepCore Tycoon biome, machinery, semantic, and UI colors.
    /// Zero literal Color constants should appear anywhere else in the codebase.
    /// </summary>
    public static class Palette
    {
        // --- Surface Quarry (S1 & S2: 60-30-10) ---
        public static readonly Color Sandstone = Hex("#C29B6B");
        public static readonly Color Grass = Hex("#6E8B5A");
        public static readonly Color PineNeedles = Hex("#4A6B3E");
        public static readonly Color Timber = Hex("#8B5A2B");
        public static readonly Color Steel = Hex("#475569");
        public static readonly Color Amber = Hex("#F59E0B");
        public static readonly Color Tin = Hex("#CBD5E1");
        public static readonly Color Iron = Hex("#B45309");
        public static readonly Color SurfaceFog = Hex("#D6C7B2");
        public static readonly Color SurfaceSun = Hex("#FFF3D6");

        // --- Crystal Cavern (S3: 60-30-10) ---
        public static readonly Color DeepSlate = Hex("#1E293B");
        public static readonly Color ReinforcedSteel = Hex("#334155");
        public static readonly Color Cobalt = Hex("#38BDF8");
        public static readonly Color Crystal = Hex("#C084FC");
        public static readonly Color CavernFog = Hex("#0F172A");

        // --- Abyssal Core (S4: 60-30-10) ---
        public static readonly Color Basalt = Hex("#18181B");
        public static readonly Color Titanium = Hex("#3F3F46");
        public static readonly Color Uranium = Hex("#84CC16");
        public static readonly Color Magma = Hex("#F97316");
        public static readonly Color Unobtainium = Hex("#EC4899");
        public static readonly Color CoreFog = Hex("#1C1014");

        // --- Machinery & Semantic ---
        public static readonly Color DarkBelt = Hex("#111827");
        public static readonly Color Affordable = Hex("#22C55E");
        public static readonly Color Unaffordable = Hex("#EF4444");
        public static readonly Color Locked = Hex("#64748B");
        public static readonly Color Warning = Hex("#F59E0B");

        // --- UI & Overlays ---
        public static readonly Color ScrimSolid = Hex("#0F172A");
        public static readonly Color Scrim = WithAlpha(Hex("#0F172A"), 0.75f);
        public static readonly Color PanelBg = WithAlpha(Hex("#1E293B"), 0.94f);
        public static readonly Color CardBg = Hex("#273549");
        public static readonly Color CardBorder = Hex("#334155");
        public static readonly Color TextPrimary = Hex("#F8FAFC");
        public static readonly Color TextMuted = Hex("#94A3B8");
        public static readonly Color PureWhite = Hex("#FFFFFF");
        public static readonly Color DarkInk = Hex("#0B0F1E");
        public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        // --- V2 Open-World, Pill UI, VFX & Combat ---
        public static readonly Color PillBackdrop = WithAlpha(Hex("#0F172A"), 0.82f);
        public static readonly Color HologramValid = WithAlpha(Hex("#22C55E"), 0.42f);
        public static readonly Color HologramInvalid = WithAlpha(Hex("#EF4444"), 0.42f);
        public static readonly Color TelegraphRed = Hex("#EF4444");
        public static readonly Color TelegraphRing = WithAlpha(Hex("#EF4444"), 0.55f);
        public static readonly Color CleanerMist = WithAlpha(Hex("#38BDF8"), 0.85f);
        public static readonly Color SmokeGray = WithAlpha(Hex("#94A3B8"), 0.65f);
        public static readonly Color GoldCoin = Hex("#FBBF24");
        public static readonly Color HealthFull = Hex("#22C55E");
        public static readonly Color HealthMid = Hex("#F59E0B");
        public static readonly Color HealthLow = Hex("#EF4444");
        public static readonly Color SoftRock = Hex("#78716C");

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        public static Color Hdr(Color color, float intensity)
        {
            return new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a);
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed))
                return parsed;
            return new Color(1f, 0f, 1f, 1f);
        }
    }
}
