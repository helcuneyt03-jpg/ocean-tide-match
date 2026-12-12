using UnityEngine;

namespace Tide.View
{
    /// <summary>
    /// Vibrant Sunlit Tropical Coral Reef colour palette (Project Tide).
    /// Bright luminous sapphire-turquoise ocean & pearl-gold HUD contrast.
    /// </summary>
    public static class Theme
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public static readonly Color BgDeep = Hex("#062B5C");
        public static readonly Color BgShallow = Hex("#0E74A8");
        public static readonly Color Surface = Hex("#0E4E86");
        public static readonly Color SurfaceRaised = Hex("#1265A4");
        public static readonly Color Border = Hex("#48DCFA");
        public static readonly Color Text = Hex("#FFFFFF");
        public static readonly Color TextMuted = Hex("#C6F4FF");
        public static readonly Color TextOnDark = Hex("#FFFFFF");
        public static readonly Color GoldText = Hex("#FFE055");
        public static readonly Color Accent = Hex("#FF594F");
        public static readonly Color OnAccent = Hex("#FFFFFF");
        public static readonly Color Accent2 = Hex("#15C9B6");
        public static readonly Color Danger = Hex("#FF3D6E");
        public static readonly Color Success = Hex("#38F89C");
        public static readonly Color StarFill = Hex("#FFD426");
        public static readonly Color CellA = new Color(0.05f, 0.27f, 0.52f, 0.86f);
        public static readonly Color CellB = new Color(0.08f, 0.35f, 0.62f, 0.86f);
        public static readonly Color Liquid = new Color(0.10f, 0.85f, 0.90f, 0.65f);
        public static readonly Color LiquidSurface = Hex("#A6FFF8");
        public static readonly Color Scrim = new Color(0.02f, 0.08f, 0.19f, 0.72f);

        /// <summary>Coral rock by layers left: 1 light, 3 dark.</summary>
        public static readonly Color[] Rock = { Hex("#000000"), Hex("#FF9E80"), Hex("#E2634A"), Hex("#A8392C") };
        public static readonly Color Treasure = Hex("#FFD026");
        public static readonly Color TreasureDark = Hex("#8A5A12");
        public static readonly Color Mark = new Color(1f, 1f, 1f, 0.95f);
        public static readonly Color Orb = Hex("#FFFFFF");
        public static readonly Color Blast = new Color(0.65f, 1f, 0.98f, 0.92f);

        /// <summary>Reef palette: coral pink crab, sun-yellow starfish, emerald baby turtle, electric-cyan jellyfish, violet scallop shell, tangerine clownfish.</summary>
        public static readonly Color[] Tiles =
        {
            Hex("#FF3B6B"), Hex("#FFD41F"), Hex("#2BE85E"), Hex("#19DDFF"), Hex("#A84DFF"), Hex("#FF881B"),
        };

        public static readonly Color OceanTop = Hex("#14A8D8");
        public static readonly Color OceanBottom = Hex("#042452");
        public static readonly Color BoardFrame = new Color(0.04f, 0.17f, 0.38f, 0.92f);
        public static readonly Color CellLight = new Color(0.08f, 0.34f, 0.62f, 0.86f);
        public static readonly Color CellDark = new Color(0.05f, 0.25f, 0.49f, 0.86f);
        public static readonly Color WaterTop = new Color(0.14f, 0.96f, 1f, 0.68f);
        public static readonly Color WaterDeep = new Color(0.02f, 0.54f, 0.76f, 0.82f);
        public static readonly Color SurfaceGlow = Hex("#C6FFFA");

        // Motion tokens (seconds).
        public const float Swap = 0.14f;
        public const float FallPerCell = 0.06f;
        public const float FloatPerCell = 0.075f;
        public const float Clear = 0.16f;
        public const float SurfaceRisePerRow = 0.35f;
        public const float BonusTick = 0.08f;
        public const float BlastTime = 0.22f;
        public const float Reveal = 0.45f;
    }
}
