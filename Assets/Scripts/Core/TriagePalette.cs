using UnityEngine;

namespace SmartTriage.Core
{
    /// <summary>
    /// Single-source clinical color palette for SmartTriage 3D anatomy and uGUI
    /// (Calm Mint-Teal & Warm Clinical White theme).
    /// </summary>
    public static class TriagePalette
    {
        public static Color FromHex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(1f, 1f, 1f, alpha);
        }

        // Scene & Clinical Studio Backdrop
        public static readonly Color StudioBgTop = FromHex("#F6FAFA");
        public static readonly Color StudioBgBottom = FromHex("#E7F1EF");
        public static readonly Color VoidNavy = FromHex("#F1F7F6");      // Bright clinical mint-white studio backdrop
        public static readonly Color SkyHorizon = FromHex("#E7F1EF");
        public static readonly Color PedestalBase = FromHex("#FCFDFD");
        public static readonly Color PedestalRing = FromHex("#D6E7E4");

        // Anatomy Layer Materials (calibrated for bright clinical studio legibility)
        public static readonly Color SkinShell = FromHex("#7FB7BE", 0.24f);
        public static readonly Color SkinShellExploded = FromHex("#7FB7BE", 0.11f);
        public static readonly Color SkinRimTint = FromHex("#3A7D88", 1.0f);
        public static readonly Color BoneIvory = FromHex("#E5DAC7");
        public static readonly Color HeartCrimson = FromHex("#C93B4B");
        public static readonly Color LungCoral = FromHex("#D97E86");
        public static readonly Color BrainGold = FromHex("#DFAF62");
        public static readonly Color EyeSclera = FromHex("#C7E2ED");
        public static readonly Color EntTeal = FromHex("#429B98");
        public static readonly Color LiverMahogany = FromHex("#8F3F34");
        public static readonly Color StomachTerracotta = FromHex("#CC7856");
        public static readonly Color IntestineRose = FromHex("#C9716A");
        public static readonly Color KidneyPlum = FromHex("#8F4554");
        public static readonly Color PelvisSlate = FromHex("#B09B8C");
        public static readonly Color JointCartilage = FromHex("#79B0DC");

        // Highlight & Selection (subtle clinical glow on bright studio)
        public static readonly Color HoverEmission = FromHex("#0EA5A4");
        public static readonly Color SelectedEmission = FromHex("#0D9488");
        public static readonly Color AlertEmission = FromHex("#EA580C");

        // UI Surfaces & Borders (Calm Mint-Teal & Warm Clinical White)
        public static readonly Color UiSurface = FromHex("#FFFFFF", 0.99f);
        public static readonly Color UiSurfaceTint = FromHex("#F7FBFA", 0.99f);
        public static readonly Color UiCard = FromHex("#F3F8F7", 1.0f);
        public static readonly Color UiCardHover = FromHex("#E6F4F1", 1.0f);
        public static readonly Color UiInputBg = FromHex("#FFFFFF", 1.0f);
        public static readonly Color UiBorder = FromHex("#D4E4E1");
        public static readonly Color UiDivider = FromHex("#E6F0EE");
        public static readonly Color UiShadow = new Color(0.06f, 0.24f, 0.22f, 0.11f);

        // Brand & Interactive Accents
        public static readonly Color UiAccentTeal = FromHex("#0D9488");
        public static readonly Color UiAccentTealHover = FromHex("#0F766E");
        public static readonly Color UiAccentTealSoft = FromHex("#E5F5F2");
        public static readonly Color UiAccentTealBorder = FromHex("#14B8A6");
        public static readonly Color UiAccentSky = FromHex("#0284C7");

        // Typography Hierarchy (WCAG AA/AAA compliant on white)
        public static readonly Color UiTextPrimary = FromHex("#1E293B");
        public static readonly Color UiTextSecondary = FromHex("#475569");
        public static readonly Color UiTextMuted = FromHex("#7E9195");
        public static readonly Color UiTextOnAccent = FromHex("#FFFFFF");

        // Triage Urgency & Chat
        public static readonly Color UrgencyEmergency = FromHex("#DC2626");
        public static readonly Color UrgencyEmergencySoft = FromHex("#FEF2F2");
        public static readonly Color UrgencyPrompt = FromHex("#D97706");
        public static readonly Color UrgencyPromptSoft = FromHex("#FFFBEB");
        public static readonly Color UrgencyRoutine = FromHex("#0D9488");
        public static readonly Color UrgencyRoutineSoft = FromHex("#ECFDF5");

        public static readonly Color ChatUserBubble = FromHex("#0D9488");
        public static readonly Color ChatAiBubble = FromHex("#F1F7F6");
    }
}
