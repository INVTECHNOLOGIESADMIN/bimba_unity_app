using UnityEngine;

namespace BIMBA.UI
{
    /// <summary>Centralized color palette for the BIMBA_AR dashboard UI.</summary>
    public static class BimbaColors
    {
        // Background
        public static readonly Color BackgroundDeep   = new Color(0.039f, 0.055f, 0.078f, 1f); // #0a0e14
        public static readonly Color PanelGlass       = new Color(0.06f,  0.09f,  0.14f,  0.85f);
        public static readonly Color CardDark          = new Color(0.07f,  0.10f,  0.15f,  1f);

        // Neon card accents (border colors)
        public static readonly Color NeonPurple  = new Color(0.62f, 0.24f, 0.87f, 1f); // Projects
        public static readonly Color NeonPink    = new Color(0.93f, 0.18f, 0.55f, 1f); // 3D Assets
        public static readonly Color NeonGreen   = new Color(0.09f, 0.78f, 0.47f, 1f); // Clients
        public static readonly Color NeonTeal    = new Color(0.09f, 0.72f, 0.82f, 1f); // Access Requests
        public static readonly Color NeonBlue    = new Color(0.12f, 0.55f, 0.95f, 1f); // Account

        // Card background tints (dark + hue)
        public static readonly Color CardPurple  = new Color(0.13f, 0.07f, 0.20f, 1f);
        public static readonly Color CardPink    = new Color(0.22f, 0.06f, 0.14f, 1f);
        public static readonly Color CardGreen   = new Color(0.05f, 0.16f, 0.12f, 1f);
        public static readonly Color CardTeal    = new Color(0.05f, 0.15f, 0.20f, 1f);
        public static readonly Color CardBlue    = new Color(0.05f, 0.12f, 0.22f, 1f);

        // Typography
        public static readonly Color TextPrimary   = Color.white;
        public static readonly Color TextSecondary = new Color(0.60f, 0.68f, 0.78f, 1f);
        public static readonly Color TextAccent    = new Color(0.09f, 0.72f, 0.82f, 1f); // cyan

        // Buttons
        public static readonly Color ButtonPrimary = new Color(0.09f, 0.60f, 0.95f, 1f);
        public static readonly Color ButtonGoogle  = new Color(0.10f, 0.13f, 0.19f, 1f);

        // Input fields
        public static readonly Color InputBackground = new Color(0.08f, 0.12f, 0.18f, 1f);
        public static readonly Color InputBorder     = new Color(0.20f, 0.28f, 0.42f, 1f);
    }
}
