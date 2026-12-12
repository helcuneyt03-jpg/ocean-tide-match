using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide.View
{
    /// <summary>
    /// Placeholder art drawn in code: six sea silhouettes (crab, starfish, turtle shell, jellyfish, fan shell, pearl),
    /// the clam, and UI shapes. White with a dark rim, tinted by the renderer. Replaced by real art after /replica-brand.
    /// </summary>
    public static class ShapeFactory
    {
        const int Size = 128;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // Each shape answers "is (x, y) inside?" for x, y in -1..1.
        static readonly Func<float, float, bool>[] TileShapes =
        {
            Crab, Starfish, TurtleShell, Jellyfish, FanShell, Pearl,
        };

        static readonly Dictionary<string, Sprite> ResCache = new Dictionary<string, Sprite>();

        static Sprite LoadRes(string path)
        {
            if (ResCache.TryGetValue(path, out var s) && s != null) return s;
            s = Resources.Load<Sprite>(path);
            if (s != null) ResCache[path] = s;
            return s;
        }

        // Modern 2026 tropical ocean backdrops, UI panels, buttons & icons
        public static Sprite BgOcean => LoadRes("Art/bg_ocean");
        public static Sprite PanelOcean => LoadRes("Art/Ui/panel_ocean");
        public static Sprite PanelOceanPopup => LoadRes("Art/Ui/panel_ocean_popup");
        public static Sprite BtnGold => LoadRes("Art/Ui/btn_gold");
        public static Sprite BtnGreen => LoadRes("Art/Ui/btn_green");
        public static Sprite BtnCyan => LoadRes("Art/Ui/btn_cyan");
        public static Sprite BtnRed => LoadRes("Art/Ui/btn_red");
        public static Sprite BtnViolet => LoadRes("Art/Ui/btn_violet");
        public static Sprite BtnRoundGold => LoadRes("Art/Ui/btn_round_gold");
        public static Sprite BtnRoundTeal => LoadRes("Art/Ui/btn_round_teal");
        public static Sprite BtnRoundViolet => LoadRes("Art/Ui/btn_round_violet");
        public static Sprite Coin => LoadRes("StoreArt/Envato/coin_pirate") ?? LoadRes("StoreArt/Envato/ui3d_coin") ?? LoadRes("Art/Ui/coin");
        public static Sprite MapIcon => LoadRes("StoreArt/Envato/map_treasure") ?? LoadRes("StoreArt/Envato/ui3d_map");
        public static Sprite InfoButton => LoadRes("StoreArt/Envato/btn_wood_info") ?? LoadRes("StoreArt/Envato/ui3d_btn_info");
        public static Sprite Gems => LoadRes("StoreArt/Envato/crystal_red") ?? LoadRes("StoreArt/Envato/ui3d_gems");
        /// <summary>Strong 3D art from the user's Envato packs (Resources/StoreArt/Envato, git-ignored). Null if missing.</summary>
        public static Sprite Envato(string name) => LoadRes("StoreArt/Envato/" + name);
        public static Sprite Lock => LoadRes("Art/Ui/lock");
        public static Sprite RibbonCoral => LoadRes("Art/Ui/ribbon_coral");
        public static Sprite StarOn => LoadRes("Art/Ui/star_on");
        public static Sprite StarOff => LoadRes("Art/Ui/star_off");
        public static Sprite WaterDrop => LoadRes("Art/Ui/water_drop");
        public static Sprite TreasureIcon => LoadRes("StoreArt/Envato/chest_gold") ?? LoadRes("StoreArt/Envato/ui3d_chest") ?? LoadRes("Art/Props/treasure");

        static Material _water; static bool _waterTried;
        /// <summary>Glowing, deep water for the tide band (Resources/Shaders/TideWater). Null if the shader is missing.</summary>
        public static Material Water
        {
            get
            {
                if (_waterTried) return _water;
                _waterTried = true;
                var sh = Resources.Load<Shader>("Shaders/TideWater");
                if (sh == null || !sh.isSupported) return null;
                _water = new Material(sh) { name = "TideWater" };
                var deep = Theme.WaterDeep;
                _water.SetColor("_DeepColor", new Color(deep.r * 0.55f, deep.g * 0.6f, deep.b * 0.75f, deep.a));
                _water.SetColor("_TopColor", Theme.WaterTop);
                _water.SetColor("_GlowColor", Theme.SurfaceGlow);
                return _water;
            }
        }

        static Material _glossy; static bool _glossyTried;
        /// <summary>Lit, glossy 3D look for the sea pieces (Resources/Shaders/TideGlossy). Null if the shader is missing.</summary>
        public static Material Glossy
        {
            get
            {
                if (_glossyTried) return _glossy;
                _glossyTried = true;
                var sh = Resources.Load<Shader>("Shaders/TideGlossy");
                if (sh != null && sh.isSupported) _glossy = new Material(sh) { name = "TideGlossy" };
                return _glossy;
            }
        }
        public static Sprite Booster(string name) => LoadRes("Art/Boosters/" + name);
        public static Sprite Vfx(string name) => LoadRes("StoreArt/Vfx/" + name);
        public static bool HasRichClam => LoadRes("Art/Props/clam") != null;

        /// <summary>Full-colour sea creature tile art from Resources/Art/Tiles, with procedural fallback.</summary>
        public static Sprite Tile(int color) =>
            LoadRes("Art/Tiles/tile_" + (color % 6)) ?? Art("art" + color, TileShapes[color], Theme.Tiles[color]);

        /// <summary>Grey silhouette of a tile shape, for tinting (HUD stars).</summary>
        public static Sprite TileShape(int color) => Get("tile" + color, TileShapes[color], true);

        /// <summary>Soft round glow, white centre fading to clear. For bursts, bubbles and light.</summary>
        public static Sprite Glow() => Soft("glow", (x, y) => Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)));

        /// <summary>Bubble: thin bright rim, faint body, small highlight.</summary>
        public static Sprite Bubble() => Soft("bubble", (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r > 0.95f) return 0f;
            float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) / 0.13f);
            float hi = (x + 0.35f) * (x + 0.35f) + (y - 0.35f) * (y - 0.35f) < 0.03f ? 1f : 0f;
            return Mathf.Max(0.18f, Mathf.Max(rim, hi));
        });

        /// <summary>Vertical gradient strip, alpha from bottom (a0) to top (a1), white; tint per use.</summary>
        public static Sprite VGradient(float a0, float a1) => Soft("vgrad" + a0 + "_" + a1, (x, y) => Mathf.Lerp(a0, a1, (y + 1f) / 2f));

        /// <summary>Caustic light: wavy bright lines, mostly clear.</summary>
        public static Sprite Caustics() => Soft("caustics", (x, y) =>
        {
            float v = Mathf.Sin(x * 9f + Mathf.Sin(y * 7f) * 1.6f) + Mathf.Sin(y * 8f + Mathf.Sin(x * 6f) * 1.8f);
            return Mathf.Clamp01((v - 1.25f) * 1.4f) * 0.8f;
        });

        /// <summary>Rounded cell tile for the board, white with a faint inner top light; tint per cell.</summary>
        public static Sprite Cell() => Soft("cell", (x, y) =>
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            float d = Mathf.Pow(Mathf.Pow(ax, 8f) + Mathf.Pow(ay, 8f), 1f / 8f);
            return d < 0.94f ? 1f : Mathf.Clamp01((1f - d) / 0.06f);
        }, (x, y) => 0.86f + 0.14f * (y + 1f) / 2f);

        static Sprite Art(string key, Func<float, float, bool> inside, Color baseC)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var light = Color.Lerp(baseC, Color.white, 0.42f);
            var dark = Color.Lerp(baseC, Color.black, 0.32f);
            var line = Color.Lerp(baseC, new Color(0.05f, 0.08f, 0.2f), 0.72f);
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    // Shapes drawn a little larger than the old silhouettes: bolder at a glance.
                    float x = ((i + 0.5f) / Size * 2f - 1f) * 1.04f, y = ((j + 0.5f) / Size * 2f - 1f) * 1.04f;
                    int hits = 0;
                    for (int sx = 0; sx < 3; sx++)
                        for (int sy = 0; sy < 3; sy++)
                            if (inside(x + (sx - 1f) / Size, y + (sy - 1f) / Size)) hits++;
                    if (hits == 0) { px[j * Size + i] = Color.clear; continue; }
                    Color c;
                    if (!inside(x * 1.13f, y * 1.13f)) c = line;                       // dark outline
                    else
                    {
                        float t = Mathf.Clamp(y * 0.9f + x * -0.25f, -1f, 1f);            // light from the top left
                        c = t > 0f ? Color.Lerp(baseC, light, t) : Color.Lerp(baseC, dark, -t);
                        if (!inside(x * 1.24f, y * 1.24f)) c = Color.Lerp(c, dark, 0.35f);  // inner edge shade
                        float gx = (x + 0.22f) / 0.36f, gy = (y - 0.36f) / 0.17f;         // gloss
                        float g = 1f - (gx * gx + gy * gy);
                        if (g > 0f) c = Color.Lerp(c, Color.white, Mathf.Clamp01(g * 2.2f) * 0.75f);
                    }
                    c.a = hits / 9f;
                    px[j * Size + i] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        /// <summary>White sprite with a computed alpha (and optional brightness) per point, x and y in -1..1.</summary>
        static Sprite Soft(string key, Func<float, float, float> alpha, Func<float, float, float> bright = null)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float x = (i + 0.5f) / Size * 2f - 1f, y = (j + 0.5f) / Size * 2f - 1f;
                    float v = bright == null ? 1f : bright(x, y);
                    px[j * Size + i] = new Color(v, v, v, alpha(x, y));
                }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        /// <summary>Bevelled button: rounded, light top lip, darker lower body and a deep bottom edge. 9-sliced, tint per use.</summary>
        public static Sprite Bevel()
        {
            if (Cache.TryGetValue("bevel", out var s) && s != null) return s;
            const int n = 96, r = 30;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float cx = Mathf.Clamp(i + 0.5f, r, n - r), cy = Mathf.Clamp(j + 0.5f, r, n - r);
                    float d = Mathf.Sqrt((i + 0.5f - cx) * (i + 0.5f - cx) + (j + 0.5f - cy) * (j + 0.5f - cy));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    float v = j < 10 ? 0.6f : j > n - 12 ? 1f : Mathf.Lerp(0.82f, 0.97f, (j - 10f) / (n - 22f));
                    if (j > n - 12 && j < n - 6 && i > 12 && i < n - 12) v = 1f;
                    px[j * n + i] = new Color(v, v, v, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, 14, r, 16));
            Cache["bevel"] = s;
            return s;
        }
        public static Sprite Clam() => Get("clam", Clam, true);

        /// <summary>Giant clam in full colour: glossy pink-pearl giant clam sprite, with procedural fallback.</summary>
        public static Sprite ClamArt() => LoadRes("Art/Props/clam") ?? Art("clamart", (x, y) =>
        {
            bool shell = (x / 0.92f) * (x / 0.92f) + (y / 0.66f) * (y / 0.66f) < 1f;
            bool ridge = y > 0.06f && Mathf.Abs(Mathf.Repeat(x * 3.2f + 10f, 1f) - 0.5f) < 0.06f && y < 0.55f;
            bool lip = Mathf.Abs(y) < 0.05f && Mathf.Abs(x) < 0.86f && Mathf.Abs(x) > 0.22f;
            return shell && !ridge && !lip;
        }, new Color(1f, 0.55f, 0.78f));
        public static Sprite Square() => Get("square", (x, y) => true, false);

        /// <summary>Current tile mark: three bars along the line it clears.</summary>
        public static Sprite Stripes(bool horizontal) => Get(horizontal ? "stripesH" : "stripesV", (x, y) =>
        {
            float a = horizontal ? y : x, b = horizontal ? x : y;
            return Mathf.Abs(b) < 0.62f && (Mathf.Abs(a) < 0.07f || Mathf.Abs(Mathf.Abs(a) - 0.3f) < 0.06f);
        }, false);

        /// <summary>Whirlpool mark: a spiral ring.</summary>
        public static Sprite Whirlpool() => Get("whirl", (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x);
            return r > 0.18f && r < 0.62f && Mathf.Sin(a * 2f + r * 14f) > 0.15f;
        }, false);

        /// <summary>Ocean orb: a round pearl with six window dots.</summary>
        public static Sprite Orb() => Get("orb", (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r > 0.8f) return false;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                float dx = x - 0.45f * Mathf.Cos(a), dy = y - 0.45f * Mathf.Sin(a);
                if (dx * dx + dy * dy < 0.018f) return false;
            }
            return true;
        }, true);

        /// <summary>Ocean orb in full colour: radiant iridescent rainbow pearl sprite, with procedural fallback.</summary>
        public static Sprite OrbArt()
        {
            var imported = LoadRes("Art/Props/orb");
            if (imported != null) return imported;
            if (Cache.TryGetValue("orbart", out var s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float x = (i + 0.5f) / Size * 2f - 1f, y = (j + 0.5f) / Size * 2f - 1f;
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r > 0.86f) { px[j * Size + i] = Color.clear; continue; }
                    Color c;
                    if (r > 0.79f) c = new Color(0.1f, 0.1f, 0.3f);
                    else
                    {
                        float hue = Mathf.Repeat(Mathf.Atan2(y, x) / (2f * Mathf.PI) + r * 0.35f, 1f);
                        c = Color.Lerp(Color.HSVToRGB(hue, 0.75f, 1f), Color.white, Mathf.Clamp01(0.55f - r * 0.6f));
                        float gx = (x + 0.25f) / 0.3f, gy = (y - 0.35f) / 0.16f;
                        float g = 1f - (gx * gx + gy * gy);
                        if (g > 0f) c = Color.Lerp(c, Color.white, Mathf.Clamp01(g * 2.5f) * 0.85f);
                    }
                    c.a = Mathf.Clamp01((0.86f - r) * Size * 0.5f);
                    px[j * Size + i] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            Cache["orbart"] = s;
            return s;
        }

        /// <summary>Sculpted coral reef rock in full colour (layers 1-3), with procedural fallback.</summary>
        public static Sprite RockArt(int layers)
        {
            int cl = Mathf.Clamp(layers, 1, 3);
            return LoadRes("Art/Props/rock_" + cl) ?? Art("rockart" + cl, RockShape(cl), Theme.Rock[cl]);
        }

        /// <summary>Ornate golden sunken treasure chest sprite, with procedural fallback.</summary>
        public static Sprite TreasureArt(string kind, int w, int h) =>
            LoadRes("Art/Props/treasure") ?? Art("treasureart-" + kind + w + "x" + h, TreasureShape(kind, w, h), Theme.Treasure);

        /// <summary>Coral rock: a rounded lump with one pore per layer left.</summary>
        public static Sprite Rock(int layers) => Get("rock" + layers, RockShape(layers), true);

        static Func<float, float, bool> RockShape(int layers) => (x, y) =>
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            if (ax * ax * ax * ax + ay * ay * ay * ay > 0.78f + 0.05f * Mathf.Sin(x * 9f) * Mathf.Cos(y * 7f)) return false;
            var pores = new[] { new Vector2(-0.35f, 0.3f), new Vector2(0.3f, -0.25f), new Vector2(0.25f, 0.42f) };
            for (int i = 0; i < layers && i < 3; i++)
                if ((x - pores[i].x) * (x - pores[i].x) + (y - pores[i].y) * (y - pores[i].y) < 0.016f) return false;
            return true;
        };

        /// <summary>Sunken treasure, drawn into a w x h cell area: a pot (1x1) or a chest with a lid band.</summary>
        public static Sprite Treasure(string kind, int w, int h) => Get("treasure-" + kind + w + "x" + h, TreasureShape(kind, w, h), true);

        static Func<float, float, bool> TreasureShape(string kind, int w, int h) => (x, y) =>
        {
            if (kind == "pot")
            {
                bool body = x * x + (y + 0.15f) * (y + 0.15f) < 0.42f;
                bool neck = Mathf.Abs(x) < 0.3f && y > 0.2f && y < 0.62f;
                bool lip = Mathf.Abs(x) < 0.42f && y > 0.55f && y < 0.7f;
                return body || neck || lip;
            }
            float sx = 1f - 0.12f / w, sy = 1f - 0.12f / h;
            if (Mathf.Abs(x) > 0.82f * sx || Mathf.Abs(y) > 0.7f * sy) return false;
            bool band = Mathf.Abs(y - 0.18f) < 0.05f;
            bool lockHole = Mathf.Abs(x) < 0.06f && y < 0.12f && y > -0.1f;
            return !band && !lockHole;
        };

        static bool Pearl(float x, float y) => x * x + y * y < 0.72f;

        static bool Crab(float x, float y)
        {
            bool body = (x / 0.8f) * (x / 0.8f) + ((y + 0.1f) / 0.5f) * ((y + 0.1f) / 0.5f) < 1f;
            bool clawL = (x + 0.62f) * (x + 0.62f) + (y - 0.5f) * (y - 0.5f) < 0.07f;
            bool clawR = (x - 0.62f) * (x - 0.62f) + (y - 0.5f) * (y - 0.5f) < 0.07f;
            bool legs = y < -0.35f && y > -0.75f && Mathf.Abs(Mathf.Repeat(x + 0.1f, 0.4f) - 0.2f) < 0.06f && Mathf.Abs(x) < 0.7f;
            return body || clawL || clawR || legs;
        }

        static bool Starfish(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x) - Mathf.PI / 2f;
            float k = Mathf.Abs(Mathf.Cos(a * 2.5f));
            return r < 0.34f + 0.52f * k * k;
        }

        static bool TurtleShell(float x, float y)
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            return Mathf.Max(ax * 0.866f + ay * 0.5f, ay) < 0.78f;
        }

        static bool Jellyfish(float x, float y)
        {
            bool dome = y > -0.15f && x * x + (y + 0.15f) * (y + 0.15f) < 0.62f;
            bool tails = y <= -0.15f && y > -0.85f
                && Mathf.Abs(Mathf.Repeat(x + 0.06f * Mathf.Sin(y * 9f) + 0.45f, 0.3f) - 0.15f) < 0.055f
                && Mathf.Abs(x) < 0.55f;
            return dome || tails;
        }

        static bool FanShell(float x, float y)
        {
            float px = x, py = y + 0.75f;                       // pivot at the bottom
            float r = Mathf.Sqrt(px * px + py * py);
            float a = Mathf.Abs(Mathf.Atan2(px, py));           // 0 = straight up
            bool fan = r < 1.3f && a < 0.85f;
            bool hinge = Mathf.Abs(x) < 0.3f && y < -0.55f && y > -0.85f;
            return fan || hinge;
        }

        static bool Clam(float x, float y)
        {
            bool shell = (x / 0.9f) * (x / 0.9f) + (y / 0.62f) * (y / 0.62f) < 1f;
            bool lip = Mathf.Abs(y) < 0.04f && Mathf.Abs(x) < 0.85f;
            return shell && !lip;
        }

        static Sprite Get(string key, Func<float, float, bool> inside, bool rim)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float x = (i + 0.5f) / Size * 2f - 1f, y = (j + 0.5f) / Size * 2f - 1f;
                    int hits = 0;
                    for (int sx = 0; sx < 2; sx++)      // 2x2 supersampling for soft edges
                        for (int sy = 0; sy < 2; sy++)
                            if (inside(x + (sx - 0.5f) / Size, y + (sy - 0.5f) / Size)) hits++;
                    if (hits == 0) { px[j * Size + i] = new Color32(0, 0, 0, 0); continue; }
                    bool edge = rim && !inside(x * 1.1f, y * 1.1f);
                    float shade = edge ? 0.45f : 1f - 0.18f * Mathf.Clamp01((x - y) * 0.5f + 0.3f);   // rim + soft light from top-left
                    byte v = (byte)(255 * shade);
                    px[j * Size + i] = new Color32(v, v, v, (byte)(hits * 255 / 4));
                }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        /// <summary>Rounded rectangle for UI cards and buttons, 9-sliced.</summary>
        public static Sprite RoundedRect()
        {
            if (Cache.TryGetValue("round", out var s) && s != null) return s;
            const int n = 64, r = 24;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float cx = Mathf.Clamp(i + 0.5f, r, n - r), cy = Mathf.Clamp(j + 0.5f, r, n - r);
                    float d = Mathf.Sqrt((i + 0.5f - cx) * (i + 0.5f - cx) + (j + 0.5f - cy) * (j + 0.5f - cy));
                    byte a = (byte)(255 * Mathf.Clamp01(r - d + 0.5f));
                    px[j * n + i] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            Cache["round"] = s;
            return s;
        }
    }
}
