using UnityEngine;

namespace SmartTriage.Core
{
    /// <summary>
    /// Single-source clinical color palette for SmartTriage 3D anatomy and uGUI.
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

        // Scene & Pedestal
        public static readonly Color VoidNavy = FromHex("#08101C");
        public static readonly Color SkyHorizon = FromHex("#0F1D32");
        public static readonly Color PedestalBase = FromHex("#122136");
        public static readonly Color PedestalRing = FromHex("#14B8A6");

        // Anatomy Layer Materials
        public static readonly Color SkinShell = FromHex("#6EC6E6", 0.28f);
        public static readonly Color SkinShellExploded = FromHex("#6EC6E6", 0.11f);
        public static readonly Color BoneIvory = FromHex("#EAE2D3");
        public static readonly Color HeartCrimson = FromHex("#D94452");
        public static readonly Color LungCoral = FromHex("#E58D92");
        public static readonly Color BrainGold = FromHex("#ECC778");
        public static readonly Color EyeSclera = FromHex("#D7EEF7");
        public static readonly Color EntTeal = FromHex("#5AB3B0");
        public static readonly Color LiverMahogany = FromHex("#99463B");
        public static readonly Color StomachTerracotta = FromHex("#D48562");
        public static readonly Color IntestineRose = FromHex("#CF7C72");
        public static readonly Color KidneyPlum = FromHex("#9B4E5C");
        public static readonly Color PelvisSlate = FromHex("#B8A598");
        public static readonly Color JointCartilage = FromHex("#93C5FD");

        // Highlight & Selection
        public static readonly Color HoverEmission = FromHex("#22D3EE");
        public static readonly Color SelectedEmission = FromHex("#14B8A6");
        public static readonly Color AlertEmission = FromHex("#F59E0B");

        // UI Surfaces & Text
        public static readonly Color UiSurface = FromHex("#0F1929", 0.94f);
        public static readonly Color UiCard = FromHex("#17253B", 0.96f);
        public static readonly Color UiCardHover = FromHex("#1F324F", 0.98f);
        public static readonly Color UiInputBg = FromHex("#0B1422", 0.98f);
        public static readonly Color UiBorder = FromHex("#294061");
        public static readonly Color UiAccentTeal = FromHex("#14B8A6");
        public static readonly Color UiAccentTealHover = FromHex("#2DD4BF");
        public static readonly Color UiAccentSky = FromHex("#38BDF8");
        public static readonly Color UiTextPrimary = FromHex("#F1F5F9");
        public static readonly Color UiTextSecondary = FromHex("#94A3B8");
        public static readonly Color UiTextMuted = FromHex("#64748B");

        // Triage Urgency & Chat
        public static readonly Color UrgencyEmergency = FromHex("#EF4444");
        public static readonly Color UrgencyPrompt = FromHex("#F59E0B");
        public static readonly Color UrgencyRoutine = FromHex("#10B981");
        public static readonly Color ChatUserBubble = FromHex("#0D9488");
        public static readonly Color ChatAiBubble = FromHex("#1B2B44");
    }
}
