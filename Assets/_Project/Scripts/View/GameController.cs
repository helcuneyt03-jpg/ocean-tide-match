using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Tide.Core;
using UnityEngine;

namespace Tide.View
{
    /// <summary>
    /// The playable slice. Builds everything in code (camera, board, tide, HUD), reads swipes, sends swaps to the
    /// GameSession and plays back the event list. Views never decide outcomes.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] int levelId = 1;

        GameSession _s;
        Tweener _tw;
        Fx _fx;
        Sfx _sfx;
        Hud _hud;
        OceanMapView _map;
        Camera _cam;
        Transform _boardRoot, _tide, _surfaceLine;
        SeaWeapon _armedWeapon = SeaWeapon.None;
        float _feverCharge;
        float _idleTimer;
        int _turnsDone;
        (P a, P b)? _activeHint;
        SpriteRenderer _hintHand, _hintArrow, _hintGlowA, _hintGlowB;
        SpriteRenderer _surfaceHalo;
        Vector3 _camHome;
        readonly Dictionary<int, SpriteRenderer> _tiles = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<P, GameObject> _clams = new Dictionary<P, GameObject>();
        readonly Dictionary<P, SpriteRenderer> _rocks = new Dictionary<P, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _treasures = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, Special> _special = new Dictionary<int, Special>();
        int _levelId;
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        int[,] _grid;          // tile id per cell, as the view currently shows it
        bool _busy, _skipping;
        bool _failPending;   // the level ran out of moves: leaving or retrying it costs a life
        Vector3? _pressWorld;
        P _pressCell;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindAnyObjectByType<GameController>() == null) new GameObject("Game").AddComponent<GameController>();
        }

        void Start() => Boot();

        /// <summary>Builds the game. Also called by the editor screenshot tool outside play mode.</summary>
        public void Boot()
        {
            if (_tw != null) return;
            Application.targetFrameRate = 60;
            _tw = gameObject.AddComponent<Tweener>();
            _fx = gameObject.AddComponent<Fx>();
            _sfx = gameObject.AddComponent<Sfx>();
            _hud = gameObject.AddComponent<Hud>();
            Stats = gameObject.AddComponent<FrameStats>();
            _hud.Skip += () => _skipping = true;
            _hud.MapPressed += () => _map?.Open(_cam);
            _hud.WeaponPressed += OnWeaponPressed;
            _hud.FeverPressed += OnFeverPressed;
            _map = gameObject.AddComponent<OceanMapView>();
            _map.LevelSelected += StartLevel;
            Strings.Changed += OnLanguageChanged;
            LoadLevel(levelId);
        }

        void OnDestroy() => Strings.Changed -= OnLanguageChanged;

        void OnLanguageChanged()
        {
            if (_hud == null || _s == null) return;
            _hud.SetLevel(_levelId);
            _hud.SetGoalKind(_s.Level.Goal);
            _hud.RefreshWeapons(_armedWeapon);
            _hud.SetFeverProgress(_feverCharge);
        }

        /// <summary>Editor screenshots: open the Ocean World Map.</summary>
        public void ShowcaseMap() => _map?.Open(_cam);
        /// <summary>Editor screenshot: the map with the shop open.</summary>
        public void ShowcaseShop() { _map?.Open(_cam); _map?.ShowcaseShop(); }
        public void ShowcaseSettings() { _map?.Open(_cam); _map?.ShowcaseSettings(); }

        /// <summary>Editor screenshots: show the animated Level 1 tutorial swipe hand and glowing hint.</summary>
        public void ShowcaseHint()
        {
            var move = MoveFinder.FindBestHint(_s.Board);
            if (!move.HasValue || _hintHand == null) return;
            Vector3 pa = Pos(move.Value.Item1), pb = Pos(move.Value.Item2);
            _hintGlowA.gameObject.SetActive(true);
            _hintGlowB.gameObject.SetActive(true);
            _hintArrow.gameObject.SetActive(true);
            _hintHand.gameObject.SetActive(true);
            _hintGlowA.transform.localPosition = pa;
            _hintGlowA.transform.localScale = Vector3.one * 0.68f;
            _hintGlowB.transform.localPosition = pb;
            _hintGlowB.transform.localScale = Vector3.one * 0.68f;
            _hintArrow.transform.localPosition = (pa + pb) * 0.5f;
            _hintArrow.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg);
            _hintHand.transform.localPosition = Vector3.Lerp(pa, pb, 0.35f) + new Vector3(0.32f, -0.45f, 0f);
            _hud.SetFeverProgress(0.65f);
        }

        /// <summary>Editor screenshots: start on a given level.</summary>
        public void Boot(int id) { levelId = id; Boot(); }

        /// <summary>Editor screenshots only: put one of each special on the board so the picture shows them.</summary>
        public void ShowcaseSpecials()
        {
            var picks = new[] { Special.LineH, Special.LineV, Special.Bomb, Special.ColorBomb };
            int i = 0;
            foreach (var p in _s.Board.All())
            {
                if (i >= picks.Length) break;
                var t = _s.Board.TileAt(p);
                if (t == null || p.Y < 2 || (p.X + p.Y) % 3 != 0) continue;
                t.Special = picks[i++];
                SetLook(t.Id, t.Color, t.Special);
            }
        }

        /// <summary>Editor screenshots only: open the win popup as it would look.</summary>
        public void ShowcaseWin() => ShowWin();

        /// <summary>Frame meter (also read by the performance test).</summary>
        public FrameStats Stats { get; private set; }

        /// <summary>Performance test: plays the first legal move as a player would, or restarts a finished level.
        /// Returns false while a move is still animating.</summary>
        public bool PlayDemoMove()
        {
            if (_s == null || _busy) return false;
            if (_s.State != SessionState.Playing || _hud.PopupOpen) { _hud.HidePopup(); LoadLevel(_levelId); return true; }
            var m = MoveFinder.FindMove(_s.Board);
            if (m == null) return false;
            StartCoroutine(Play(_s.TrySwap(m.Value.Item1, m.Value.Item2)));
            return true;
        }

        /// <summary>Player-started level: pays the life for a failed try, and stops at zero lives.</summary>
        void StartLevel(int id)
        {
            var d = TideSave.Data;
            if (_failPending) { _failPending = false; d.LoseLife(System.DateTime.UtcNow); TideSave.Save(); }
            d.RefreshLives(System.DateTime.UtcNow);
            if (d.lives <= 0) { ShowNoLives(id); return; }
            LoadLevel(id);
        }

        void ShowNoLives(int id)
        {
            var d = TideSave.Data;
            var wait = d.NextLifeIn(System.DateTime.UtcNow);
            string body = Strings.Show(Strings.Raw("lives.next") + " " + $"{(int)wait.TotalMinutes:00}:{wait.Seconds:00}");
            System.Action refill = d.pearls >= TideSaveData.LifeRefillPearls
                ? () => { if (TideSave.Data.RefillLivesWithPearls()) { TideSave.Save(); _sfx?.Win(); LoadLevel(id); } }
                : () => TideMonetization.ShowRewarded("tide_life", () => { TideSave.Data.AddLives(1); TideSave.Save(); LoadLevel(id); });
            _hud.ShowPopup(Strings.T("lives.none"), body,
                Strings.T(d.pearls >= TideSaveData.LifeRefillPearls ? "lives.refill" : "lives.ad"), refill,
                Strings.T("close"), () => { _hud.HidePopup(); _map?.Open(_cam); });
        }

        void LoadLevel(int id)
        {
            if (_boardRoot != null) Destroy(_boardRoot.gameObject);
            _tiles.Clear(); _clams.Clear(); _pool.Clear(); _rocks.Clear(); _treasures.Clear(); _special.Clear();
            _levelId = id;
            _busy = false; _skipping = false;
            _armedWeapon = SeaWeapon.None;
            _feverCharge = 0f;
            _idleTimer = 0f;
            _turnsDone = 0;
            _activeHint = null;

            var def = LevelLoader.Load(id);
            _s = new GameSession(def);
            if (TideSave.Data.extraMovesStart) _s.AddMoves(3);
            SetupCamera(def);
            if (_hud.transform.childCount == 0) _hud.Build(def.Stars, _cam);
            _hud.HidePopup();
            _hud.ShowSkip(false);
            _hud.SetLevel(def.Id);
            _hud.SetGoalKind(def.Goal);
            _hud.RefreshWeapons(_armedWeapon);
            _hud.SetFeverProgress(0f);
            RefreshHud();
            BuildBoard();
            BuildHintVisuals();
        }

        void SetupCamera(LevelDef def)
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                _cam = go.GetComponent<Camera>();
            }
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Theme.BgDeep;
            float aspect = _cam.aspect;
            // Board width plus margin must fit; leave generous room for top HUD + Mission banner and bottom Fever + 4-weapon dock.
            _cam.orthographicSize = Mathf.Max((def.H + 7.2f) / 2f, (def.W + 0.9f) / (2f * aspect));
            _camHome = new Vector3(0f, 0.25f, -10f);
            _cam.transform.position = _camHome;
        }

        Vector3 Pos(P p) => new Vector3(p.X - (_s.Board.W - 1) / 2f, p.Y - (_s.Board.H - 1) / 2f, 0f);

        void BuildBoard()
        {
            var b = _s.Board;
            _boardRoot = new GameObject("Board").transform;
            _grid = new int[b.W, b.H];

            // One mask square per playable cell, so water, light and falling tiles never show over holes.
            foreach (var p in b.All())
            {
                if (!b[p].Playable) continue;
                var mask = new GameObject("Mask", typeof(SpriteMask)).GetComponent<SpriteMask>();
                mask.sprite = ShapeFactory.Square();
                mask.transform.SetParent(_boardRoot, false);
                mask.transform.localPosition = Pos(p);
            }

            // Radiant Sunlit Tropical Coral Reef ocean backdrop (aspect-preserving cover fit, outside board mask).
            var oceanArt = ShapeFactory.BgOcean;
            if (oceanArt != null)
            {
                var bg = Sprite("OceanBackdrop", oceanArt, Color.white, -40);
                bg.maskInteraction = SpriteMaskInteraction.None;
                float camH = _cam.orthographicSize * 2f + 0.5f;
                float camW = camH * Mathf.Max(0.45f, _cam.aspect) + 0.5f;
                float cover = Mathf.Max(camW / oceanArt.bounds.size.x, camH / oceanArt.bounds.size.y);
                bg.transform.localScale = new Vector3(cover, cover, 1f);
                bg.transform.localPosition = new Vector3(_cam.transform.position.x, _cam.transform.position.y, 2f);
            }
            else
            {
                var sea = Sprite("Sea", ShapeFactory.Square(), Theme.OceanBottom, -40);
                sea.maskInteraction = SpriteMaskInteraction.None;
                sea.transform.localScale = new Vector3(60f, 60f, 1f);
                var seaLight = Sprite("SeaLight", ShapeFactory.VGradient(0f, 1f), Theme.OceanTop, -39);
                seaLight.maskInteraction = SpriteMaskInteraction.None;
                seaLight.transform.localScale = new Vector3(60f, 30f, 1f);
                seaLight.transform.localPosition = new Vector3(0f, 6f, 0f);
            }

            // Sculpted luminous ocean-crystal board frame with glowing aqua rim halo.
            var rim = Sprite("FrameGlow", ShapeFactory.Glow(), new Color(0.25f, 0.96f, 1f, 0.42f), -31);
            rim.maskInteraction = SpriteMaskInteraction.None;
            rim.transform.localScale = new Vector3(b.W * 1.55f, b.H * 1.48f, 1f);
            var panelOcean = ShapeFactory.PanelOcean;
            if (panelOcean != null)
            {
                var frame = Sprite("Frame", panelOcean, Color.white, -30);
                frame.maskInteraction = SpriteMaskInteraction.None;
                frame.drawMode = SpriteDrawMode.Sliced;
                frame.size = new Vector2(b.W + 0.56f, b.H + 0.56f);
            }
            else
            {
                var frame = Sprite("Frame", ShapeFactory.Cell(), Theme.BoardFrame, -30);
                frame.maskInteraction = SpriteMaskInteraction.None;
                frame.transform.localScale = new Vector3(b.W + 0.4f, b.H + 0.4f, 1f);
            }

            foreach (var p in b.All())
            {
                var cell = b[p];
                if (!cell.Playable) continue;
                var bg = Sprite("Cell", ShapeFactory.Cell(), (p.X + p.Y) % 2 == 0 ? Theme.CellLight : Theme.CellDark, -10);
                bg.transform.localPosition = Pos(p);
                bg.transform.localScale = Vector3.one * 0.96f;
                if (cell.Fixture == Fixture.Clam)
                {
                    var clam = Sprite("Clam", ShapeFactory.ClamArt(), Color.white, 5);
                    if (!ShapeFactory.HasRichClam)
                    {
                        var pearl = Sprite("Pearl", ShapeFactory.OrbArt(), Color.white, 6);
                        pearl.transform.SetParent(clam.transform, false);
                        pearl.transform.localScale = Vector3.one * 0.32f;
                    }
                    clam.transform.localPosition = Pos(p);
                    clam.transform.localScale = Vector3.one * 0.94f;
                    _clams[p] = clam.gameObject;
                }
                if (cell.Block > 0)
                {
                    var rock = Sprite("Rock", ShapeFactory.RockArt(cell.Block), Color.white, 6);
                    rock.transform.localPosition = Pos(p);
                    rock.transform.localScale = Vector3.one * 0.98f;
                    _rocks[p] = rock;
                }
                if (cell.Tile != null)
                {
                    var t = NewTile(cell.Tile.Id, cell.Tile.Color, Pos(p));
                    _grid[p.X, p.Y] = cell.Tile.Id;
                    SetLook(cell.Tile.Id, cell.Tile.Color, cell.Tile.Special);
                }
            }

            // Treasure sits on the sea bed under the rock (drawn below it), one sprite per piece.
            foreach (var t in _s.Treasures)
            {
                int minX = t.Cells.Min(c => c.X), maxX = t.Cells.Max(c => c.X), minY = t.Cells.Min(c => c.Y), maxY = t.Cells.Max(c => c.Y);
                int w = maxX - minX + 1, h = maxY - minY + 1;
                var r = Sprite("Treasure", ShapeFactory.TreasureArt(t.Kind, w, h), Color.white, 3);
                r.transform.localPosition = (Pos(new P(minX, minY)) + Pos(new P(maxX, maxY))) / 2f;
                r.transform.localScale = new Vector3(w * 0.92f, h * 0.92f, 1f);
                _treasures[t.Id] = r;
            }

            // Tide band: behind tiles, in front of cells. Pivot centre, bottom edge kept at the board bottom.
            var deep = Sprite("Tide", ShapeFactory.Square(), Theme.WaterDeep, -6);
            _tide = deep.transform;
            var light = Sprite("WaterLight", ShapeFactory.VGradient(0f, 1f), Theme.WaterTop, -5);
            light.transform.SetParent(_tide, false);
            _surfaceLine = Sprite("Surface", ShapeFactory.Square(), Theme.SurfaceGlow, 11).transform;
            var halo = Sprite("SurfaceHalo", ShapeFactory.Glow(), new Color(0.6f, 1f, 0.97f, 0.55f), 10);
            halo.transform.SetParent(_surfaceLine, false);
            halo.transform.localScale = new Vector3(1.05f, 8f, 1f);
            _surfaceHalo = halo;
            if (ShapeFactory.Water != null)
            {
                // the water shader draws depth, glow and light itself: the flat gradient overlay is not needed
                deep.sharedMaterial = ShapeFactory.Water;
                light.enabled = false;
            }
            SetTide(_s.Liquid.Surface, instant: true);

            float left = Pos(new P(0, 0)).x - 0.4f, right = Pos(new P(b.W - 1, 0)).x + 0.4f, bottom = -b.H / 2f;
            _fx.Init(_boardRoot, left, right, bottom, () => bottom + _tide.localScale.y,
                b.All().Where(p => b[p].Playable).Select(Pos).ToList());
        }

        const float TileScale = 0.96f;

        /// <summary>Editor screenshots: let the water effects run for a moment.</summary>
        public void ShowcaseWater() => _fx.Prewarm(4f);

        /// <summary>Editor screenshots only: match bursts and a special's flash, caught a moment after they start.</summary>
        public void ShowcaseBursts()
        {
            var b = _s.Board;
            for (int x = 1; x <= 3; x++)
            {
                var t = b.TileAt(new P(x, b.H - 2));
                if (t != null) _fx.Burst(Pos(new P(x, b.H - 2)), Theme.Tiles[t.Color]);
            }
            var c = b.TileAt(new P(5, b.H - 4));
            if (c != null) _fx.Burst(Pos(new P(5, b.H - 4)), Theme.Tiles[c.Color]);
            _fx.Flash(Pos(new P(4, b.H - 5)), Theme.Orb, 1.3f);
            _fx.Simulate(0.1f);
        }

        SpriteRenderer Sprite(string name, Sprite s, Color c, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(_boardRoot, false);
            var r = go.GetComponent<SpriteRenderer>();
            r.sprite = s; r.color = c; r.sortingOrder = order;
            r.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            return r;
        }

        SpriteRenderer NewTile(int id, int color, Vector3 pos)
        {
            var r = _pool.Count > 0 ? _pool.Pop() : Sprite("Tile", null, Color.white, 0);
            r.gameObject.SetActive(true);
            r.sprite = ShapeFactory.Tile(color);
            r.color = Color.white;
            if (ShapeFactory.Glossy != null) r.sharedMaterial = ShapeFactory.Glossy;
            r.transform.localPosition = pos;
            r.transform.localScale = Vector3.one * TileScale;
            _tiles[id] = r;
            SetLook(id, color, Special.None);
            return r;
        }

        /// <summary>Tile face: the ocean orb replaces the creature; lines and whirlpools add a white mark on top.</summary>
        void SetLook(int id, int color, Special sp)
        {
            if (!_tiles.TryGetValue(id, out var r)) return;
            _special[id] = sp;
            r.sprite = sp == Special.ColorBomb ? ShapeFactory.OrbArt() : ShapeFactory.Tile(color);
            r.color = Color.white;
            // Soft drop shadow under each piece, so the pieces sit above the board.
            var shadowTr = r.transform.Find("Shadow");
            var shadow = shadowTr != null ? shadowTr.GetComponent<SpriteRenderer>() : null;
            if (shadow == null)
            {
                shadow = new GameObject("Shadow", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                shadow.transform.SetParent(r.transform, false);
                shadow.transform.localPosition = new Vector3(0.05f, -0.08f, 0f);
                shadow.sortingOrder = -1;
                shadow.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                shadow.color = new Color(0.01f, 0.06f, 0.14f, 0.38f);
            }
            shadow.sprite = r.sprite;
            var markTr = r.transform.Find("Mark");
            var mark = markTr != null ? markTr.GetComponent<SpriteRenderer>() : null;
            if (mark == null)
            {
                mark = new GameObject("Mark", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                mark.transform.SetParent(r.transform, false);
                mark.sortingOrder = 1;
                mark.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            mark.sprite = sp switch
            {
                Special.LineH => ShapeFactory.Stripes(true),
                Special.LineV => ShapeFactory.Stripes(false),
                Special.Bomb => ShapeFactory.Whirlpool(),
                _ => null,
            };
            mark.color = sp == Special.Bomb ? new Color(1f, 1f, 1f, 0.95f) : Theme.Mark;
            mark.enabled = mark.sprite != null;
        }

        /// <summary>A short flash over the cells a special clears.</summary>
        void Blast(Vector3 centre, Vector2 size)
        {
            var r = Sprite("Blast", ShapeFactory.Square(), Theme.Blast, 20);
            r.transform.localPosition = centre;
            r.transform.localScale = new Vector3(size.x, size.y, 1f);
            _tw.Scale(r.transform, new Vector3(size.x, 0f, 1f), Theme.BlastTime);
            Destroy(r.gameObject, Theme.BlastTime + 0.05f);
        }

        void BlastFor(BoardEvent e)
        {
            var b = _s.Board;
            _fx.Flash(e.Kind == EventKind.ComboFired ? Pos(e.B) : Pos(e.A), Theme.Orb, e.Kind == EventKind.ComboFired ? 1.6f : 1f);
            if (e.Kind == EventKind.ComboFired)
            {
                Blast(Pos(e.B), new Vector2(Mathf.Min(b.W, 5), Mathf.Min(b.H, 5)));
                return;
            }
            switch ((Special)e.Value)
            {
                case Special.LineH: Blast(new Vector3(0f, Pos(e.A).y, 0f), new Vector2(b.W, 0.8f)); break;
                case Special.LineV: Blast(new Vector3(Pos(e.A).x, 0f, 0f), new Vector2(0.8f, b.H)); break;
                case Special.Bomb: Blast(Pos(e.A), new Vector2(3f, 3f)); break;
                default: Blast(Pos(e.A), new Vector2(1.6f, 1.6f)); break;
            }
        }

        void Release(int id)
        {
            if (!_tiles.TryGetValue(id, out var r)) return;
            _tiles.Remove(id);
            r.gameObject.SetActive(false);
            _pool.Push(r);
        }

        float SetTide(int surface, bool instant)
        {
            var b = _s.Board;
            float bottom = -b.H / 2f;
            float hgt = surface;
            _tide.localScale = new Vector3(b.W, instant ? hgt : _tide.localScale.y, 1f);
            _tide.localPosition = new Vector3(0f, bottom + _tide.localScale.y / 2f, 0f);
            var lineTo = new Vector3(0f, bottom + hgt, 0f);
            _surfaceLine.localScale = new Vector3(b.W, 0.08f, 1f);
            _surfaceLine.gameObject.SetActive(surface > 0 && surface < b.H);
            if (instant) { _surfaceLine.localPosition = lineTo; return 0f; }
            float rows = Mathf.Abs(hgt - _tide.localScale.y);
            float dur = rows * Theme.SurfaceRisePerRow;
            _tw.Height(_tide, hgt, dur);
            _tw.Move(_surfaceLine, lineTo, dur);
            return dur;
        }

        void RefreshHud()
        {
            _hud.SetMoves(_s.MovesLeft, _s.MovesLeft <= 5);
            _hud.SetScore(_s.Score);
            _hud.SetGoal(_s.GoalValue, _s.GoalTarget, _s.GoalMet);
        }

        void BuildHintVisuals()
        {
            _hintGlowA = Sprite("HintGlowA", ShapeFactory.Vfx("cfxr_ring") ?? ShapeFactory.Glow(), new Color(1f, 0.92f, 0.25f, 0.95f), 26);
            _hintGlowA.maskInteraction = SpriteMaskInteraction.None;
            _hintGlowA.gameObject.SetActive(false);

            _hintGlowB = Sprite("HintGlowB", ShapeFactory.Vfx("cfxr_ring") ?? ShapeFactory.Glow(), new Color(1f, 0.92f, 0.25f, 0.95f), 26);
            _hintGlowB.maskInteraction = SpriteMaskInteraction.None;
            _hintGlowB.gameObject.SetActive(false);

            _hintArrow = Sprite("HintArrow", ShapeFactory.Booster("hint_arrow") ?? ShapeFactory.Glow(), Color.white, 28);
            _hintArrow.maskInteraction = SpriteMaskInteraction.None;
            _hintArrow.transform.localScale = Vector3.one * 0.95f;
            _hintArrow.gameObject.SetActive(false);

            _hintHand = Sprite("HintHand", ShapeFactory.Booster("hand_pointer") ?? ShapeFactory.Glow(), Color.white, 30);
            _hintHand.maskInteraction = SpriteMaskInteraction.None;
            _hintHand.transform.localScale = Vector3.one * 1.15f;
            _hintHand.gameObject.SetActive(false);
        }

        void ClearHint()
        {
            _activeHint = null;
            _idleTimer = 0f;
            if (_hintGlowA != null) _hintGlowA.gameObject.SetActive(false);
            if (_hintGlowB != null) _hintGlowB.gameObject.SetActive(false);
            if (_hintArrow != null) _hintArrow.gameObject.SetActive(false);
            if (_hintHand != null) _hintHand.gameObject.SetActive(false);
        }

        void UpdateOnboardingAndHints()
        {
            // Gently pulse objective Clams so players immediately notice them!
            float pulse = 0.94f + 0.06f * Mathf.Sin(Time.time * 4.2f);
            foreach (var kv in _clams)
                if (kv.Value != null) kv.Value.transform.localScale = Vector3.one * pulse;

            if (_busy || _s == null || _s.State != SessionState.Playing || _hud.PopupOpen || (_map != null && _map.IsOpen))
            {
                if (_activeHint.HasValue) ClearHint();
                return;
            }

            // Show animated swipe hint immediately on Level 1 Turn 1 (0.5s), or after 3.2s idle on any level!
            float delay = (_levelId == 1 && _turnsDone == 0) ? 0.5f : 3.2f;
            _idleTimer += Time.deltaTime;
            if (_idleTimer >= delay && !_activeHint.HasValue)
            {
                var move = MoveFinder.FindBestHint(_s.Board);
                if (move.HasValue)
                {
                    _activeHint = move.Value;
                    _hintGlowA.gameObject.SetActive(true);
                    _hintGlowB.gameObject.SetActive(true);
                    _hintArrow.gameObject.SetActive(true);
                    _hintHand.gameObject.SetActive(true);
                }
            }

            if (_activeHint.HasValue && _hintHand != null)
            {
                Vector3 pa = Pos(_activeHint.Value.a);
                Vector3 pb = Pos(_activeHint.Value.b);
                float ringScale = 0.62f + 0.08f * Mathf.Sin(Time.time * 6f);
                _hintGlowA.transform.localPosition = pa;
                _hintGlowA.transform.localScale = Vector3.one * ringScale;
                _hintGlowB.transform.localPosition = pb;
                _hintGlowB.transform.localScale = Vector3.one * ringScale;

                _hintArrow.transform.localPosition = (pa + pb) * 0.5f;
                float ang = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;
                _hintArrow.transform.localRotation = Quaternion.Euler(0, 0, ang);

                float slide = Mathf.PingPong(Time.time * 1.4f, 1f);
                slide = slide * slide * (3f - 2f * slide);
                _hintHand.transform.localPosition = Vector3.Lerp(pa, pb, slide) + new Vector3(0.32f, -0.45f, 0f);
            }
        }

        void OnFeverPressed()
        {
            if (_busy || _s == null || _s.State != SessionState.Playing || _feverCharge < 0.999f) return;
            _feverCharge = 0f;
            _hud.SetFeverProgress(0f);
            ClearHint();
            // Pick highest-value target (Clam > Coral Rock > Center tile)
            P best = new P(_s.Board.W / 2, _s.Board.H / 2);
            foreach (var p in _s.Board.All())
            {
                if (_s.Board[p].Fixture == Fixture.Clam) { best = p; break; }
                if (_s.Board[p].Block > 0) best = p;
            }
            var ev = _s.UseSeaWeapon(SeaWeapon.OceanTorpedo, best);
            if (ev.Count > 0)
            {
                StartCoroutine(CameraShake(0.24f));
                StartCoroutine(Play(ev));
            }
        }

        IEnumerator CameraShake(float intensity)
        {
            float t = 0f;
            const float dur = 0.24f;
            while (t < dur && _cam != null)
            {
                t += Time.deltaTime;
                float k = 1f - t / dur;
                Vector2 off = Random.insideUnitCircle * (intensity * k);
                _cam.transform.position = _camHome + new Vector3(off.x, off.y, 0f);
                yield return null;
            }
            if (_cam != null) _cam.transform.position = _camHome;
        }

        void OnWeaponPressed(SeaWeapon w)
        {
            if (_busy || _s == null || _s.State != SessionState.Playing || _hud.PopupOpen) return;
            ClearHint();
            if (_armedWeapon == w)
            {
                _armedWeapon = SeaWeapon.None;
                _hud.RefreshWeapons(_armedWeapon);
                return;
            }
            var save = TideSave.Data;
            if (save.GetWeapon(w) <= 0)
            {
                if (!save.TrySpend(TideSaveData.WeaponCost(w))) { _sfx?.Reject(); return; }
                save.AddWeapon(w, 1);
                TideSave.Save();
            }
            if (GameSession.IsInstant(w))
            {
                _armedWeapon = SeaWeapon.None;
                var ev = _s.UseInstant(w, out bool used);
                if (!used) { _sfx?.Reject(); _hud.RefreshWeapons(_armedWeapon); return; }
                save.TryUseWeapon(w);
                TideSave.Save();
                _turnsDone++;
                _sfx?.SpecialMade();
                _hud.RefreshWeapons(_armedWeapon);
                RefreshHud();
                if (ev.Count > 0) StartCoroutine(Play(ev));
                return;
            }
            _armedWeapon = w;
            _sfx?.SpecialMade();
            _hud.RefreshWeapons(_armedWeapon);
        }

        // ---- input: press on a tile, drag towards a neighbour (or tap with armed sea weapon) ----

        void Update()
        {
            if (_surfaceHalo != null)   // the glow on the water line breathes gently
                _surfaceHalo.color = new Color(0.6f, 1f, 0.97f, 0.45f + 0.15f * Mathf.Sin(Time.time * 2.2f));
            UpdateOnboardingAndHints();
            if (_busy || _s == null || _s.State != SessionState.Playing || _hud.PopupOpen || (_map != null && _map.IsOpen))
            {
                _pressWorld = null;
                return;
            }
            if (Input.GetMouseButtonDown(0))
            {
                var w = _cam.ScreenToWorldPoint(Input.mousePosition);
                var p = SwipeMath.CellAt(w - _boardRoot.position, _s.Board.W, _s.Board.H);
                if (_armedWeapon != SeaWeapon.None && _s.Board.In(p) && _s.Board[p].Playable)
                {
                    ClearHint();
                    _turnsDone++;
                    var weapon = _armedWeapon;
                    _armedWeapon = SeaWeapon.None;
                    var ev = _s.UseSeaWeapon(weapon, p);
                    if (ev.Count > 0)
                    {
                        TideSave.Data.TryUseWeapon(weapon);
                        TideSave.Save();
                        _hud.RefreshWeapons(_armedWeapon);
                        StartCoroutine(CameraShake(0.22f));
                        StartCoroutine(Play(ev));
                    }
                    else _hud.RefreshWeapons(_armedWeapon);
                    return;
                }
                if (_s.Board.TileAt(p) != null)
                {
                    ClearHint();
                    _pressWorld = w; _pressCell = p; Select(p, true);
                }
            }
            else if (_pressWorld.HasValue && Input.GetMouseButton(0))
            {
                var dir = SwipeMath.Direction(_cam.ScreenToWorldPoint(Input.mousePosition) - _pressWorld.Value);
                if (dir == null) return;
                _pressWorld = null;
                Select(_pressCell, false);
                var target = _pressCell + dir.Value;
                if (_s.Board.TileAt(target) != null)
                {
                    _turnsDone++;
                    if (_turnsDone >= 2) _hud.HideMissionGuide();
                    StartCoroutine(Play(_s.TrySwap(_pressCell, target)));
                }
            }
            else if (Input.GetMouseButtonUp(0) && _pressWorld.HasValue) { _pressWorld = null; Select(_pressCell, false); }
        }

        /// <summary>A pressed piece pops up a little with a soft tick; it settles back on release or swipe.</summary>
        void Select(P p, bool on)
        {
            int id = _grid[p.X, p.Y];
            if (!_tiles.TryGetValue(id, out var r)) return;
            _tw.Scale(r.transform, Vector3.one * (on ? TileScale * 1.12f : TileScale), 0.08f);
            if (on) _sfx?.Select();
        }

        // ---- playback ----

        IEnumerator Play(List<BoardEvent> events)
        {
            if (events.Count == 0) yield break;
            _busy = true;
            _skipping = false;
            int chain = 0;

            foreach (var step in events.GroupBy(e => e.Step))
            {
                var list = step.ToList();
                PlaySounds(list, ref chain);
                if (list.Any(e => e.Kind == EventKind.BonusMove)) { yield return EndBonus(list); continue; }
                float wait = 0f;

                // Swap first (step 0).
                foreach (var e in list.Where(e => e.Kind == EventKind.Swapped || e.Kind == EventKind.SwapRejected))
                    wait = Mathf.Max(wait, AnimateSwap(e));
                if (wait > 0f) { yield return Wait(wait); wait = 0f; }

                var clearedIds = new HashSet<int>(list.Where(e => e.Kind == EventKind.Cleared).Select(e => e.TileId));
                foreach (var e in list.Where(e => e.Kind == EventKind.SpecialMade && clearedIds.Contains(e.TileId)))
                    SetLook(e.TileId, e.Color, (Special)e.Value);
                foreach (var e in list.Where(e => e.Kind == EventKind.SpecialFired || e.Kind == EventKind.ComboFired))
                    BlastFor(e);
                foreach (var e in list.Where(e => e.Kind == EventKind.BlockHit))
                {
                    if (!_rocks.TryGetValue(e.A, out var rock)) continue;
                    if (e.Value > 0) { rock.sprite = ShapeFactory.RockArt(e.Value); rock.color = Color.white; }
                    else { _tw.Scale(rock.transform, Vector3.zero, Theme.Clear); Destroy(rock.gameObject, Theme.Clear + 0.05f); _rocks.Remove(e.A); }
                }
                foreach (var e in list.Where(e => e.Kind == EventKind.Revealed))
                    if (_treasures.TryGetValue(e.Value, out var chest)) { _fx.Flash(chest.transform.localPosition, Theme.Treasure, 1.3f); StartCoroutine(RevealTreasure(chest)); }
                int clearedHere = 0;
                foreach (var e in list.Where(e => e.Kind == EventKind.Cleared))
                {
                    if (_tiles.TryGetValue(e.TileId, out var r)) _tw.PopOut(r.transform, Theme.Clear);
                    _fx.Burst(Pos(e.A), Theme.Tiles[e.Color]);
                    _grid[e.A.X, e.A.Y] = 0;
                    wait = Theme.Clear;
                    clearedHere++;
                }
                if (clearedHere > 0)
                {
                    float mult = TideSave.Data.doubleFever ? 2f : 1f;
                    _feverCharge = Mathf.Clamp01(_feverCharge + clearedHere * 0.055f * mult);
                    _hud.SetFeverProgress(_feverCharge);
                    TideSave.Data.AddMissionProgress(clearedHere, 0, 0);
                    if (chain >= 2) _hud.ShowPraise(chain);
                    if (clearedHere >= 5 || chain >= 3) StartCoroutine(CameraShake(0.16f));
                }
                foreach (var e in list.Where(e => e.Kind == EventKind.ClamOpened))
                    if (_clams.TryGetValue(e.A, out var clam)) { _tw.Scale(clam.transform, Vector3.zero, Theme.Clear); _clams.Remove(e.A); }
                if (wait > 0f) yield return Wait(wait);
                foreach (var e in list.Where(e => e.Kind == EventKind.Cleared)) Release(e.TileId);
                foreach (var e in list.Where(e => e.Kind == EventKind.SpecialMade && !clearedIds.Contains(e.TileId)))
                {
                    SetLook(e.TileId, e.Color, (Special)e.Value);
                    if (_tiles.TryGetValue(e.TileId, out var made)) { made.transform.localScale = Vector3.one * 1.1f; _tw.Scale(made.transform, Vector3.one * TileScale, Theme.Clear); }
                }
                wait = 0f;

                foreach (var e in list.Where(e => e.Kind == EventKind.SurfaceMoved))
                {
                    wait = Mathf.Max(wait, SetTide(e.Value2, false));
                    _fx.Splash(-_s.Board.H / 2f + e.Value2);
                }
                if (wait > 0f) { yield return Wait(wait); wait = 0f; }

                foreach (var e in list.Where(e => e.Kind == EventKind.Moved)) if (_grid[e.A.X, e.A.Y] == e.TileId) _grid[e.A.X, e.A.Y] = 0;
                foreach (var e in list.Where(e => e.Kind == EventKind.Moved))
                {
                    _grid[e.B.X, e.B.Y] = e.TileId;
                    int cells = Mathf.Abs(e.B.X - e.A.X) + Mathf.Abs(e.B.Y - e.A.Y);
                    float per = e.Dir == Dir.Up ? Theme.FloatPerCell : Theme.FallPerCell;
                    if (_tiles.TryGetValue(e.TileId, out var r)) wait = Mathf.Max(wait, _tw.Move(r.transform, Pos(e.B), cells * per, e.Dir == Dir.Down));
                }
                foreach (var e in list.Where(e => e.Kind == EventKind.Spawned))
                {
                    var from = e.B;
                    for (int i = 0; i < e.Steps; i++) from = from.Step(e.Dir.Opposite());
                    var r = NewTile(e.TileId, e.Color, Pos(from));
                    _grid[e.B.X, e.B.Y] = e.TileId;
                    float per = e.Dir == Dir.Up ? Theme.FloatPerCell : Theme.FallPerCell;
                    wait = Mathf.Max(wait, _tw.Move(r.transform, Pos(e.B), e.Steps * per, e.Dir == Dir.Down));
                }
                foreach (var e in list.Where(e => e.Kind == EventKind.Shuffled))
                {
                    _grid[e.B.X, e.B.Y] = e.TileId;
                    if (_tiles.TryGetValue(e.TileId, out var r))
                    {
                        SetLook(e.TileId, e.Color, _special.TryGetValue(e.TileId, out var sp) ? sp : Special.None);
                        wait = Mathf.Max(wait, _tw.Move(r.transform, Pos(e.B), 0.3f));
                    }
                }
                if (wait > 0f) yield return Wait(wait);

                foreach (var e in list.Where(e => e.Kind == EventKind.Score)) _hud.SetScore(e.Value2);
                foreach (var e in list.Where(e => e.Kind == EventKind.GoalProgress)) _hud.SetGoal(e.Value, e.Value2, e.Value >= e.Value2);
                _hud.SetMoves(_s.MovesLeft, _s.MovesLeft <= 5);

                if (list.Any(e => e.Kind == EventKind.Won)) ShowWin();
                if (list.Any(e => e.Kind == EventKind.Lost)) ShowOutOfMoves();
            }

            RefreshHud();
            _busy = false;
        }

        /// <summary>One sound per kind of event in a cascade step.</summary>
        void PlaySounds(List<BoardEvent> list, ref int chain)
        {
            if (_sfx == null) return;
            if (list.Any(e => e.Kind == EventKind.Swapped)) _sfx.Swap();
            if (list.Any(e => e.Kind == EventKind.SwapRejected)) _sfx.Reject();
            if (list.Any(e => e.Kind == EventKind.ComboFired)) _sfx.Combo();
            else if (list.Any(e => e.Kind == EventKind.SpecialFired)) _sfx.SpecialFired();
            if (list.Any(e => e.Kind == EventKind.Cleared)) _sfx.Match(chain++);
            if (list.Any(e => e.Kind == EventKind.SpecialMade)) _sfx.SpecialMade();
            if (list.Any(e => e.Kind == EventKind.BlockHit)) _sfx.Rock();
            foreach (var e in list.Where(e => e.Kind == EventKind.SurfaceMoved)) _sfx.Tide(e.Value2);
            if (list.Any(e => e.Kind == EventKind.Revealed)) _sfx.Treasure();
            if (list.Any(e => e.Kind == EventKind.Won) && !list.Any(e => e.Kind == EventKind.BonusMove)) _sfx.Win();
            if (list.Any(e => e.Kind == EventKind.Lost)) _sfx.Lose();
        }

        float AnimateSwap(BoardEvent e)
        {
            int ia = _grid[e.A.X, e.A.Y], ib = _grid[e.B.X, e.B.Y];
            if (!_tiles.TryGetValue(ia, out var ra) || !_tiles.TryGetValue(ib, out var rb)) return 0f;
            if (e.Kind == EventKind.Swapped)
            {
                _grid[e.A.X, e.A.Y] = ib; _grid[e.B.X, e.B.Y] = ia;
                _tw.Move(ra.transform, Pos(e.B), Theme.Swap);
                return _tw.Move(rb.transform, Pos(e.A), Theme.Swap);
            }
            StartCoroutine(SwapBack(ra.transform, rb.transform, Pos(e.A), Pos(e.B)));
            return Theme.Swap * 2f;
        }

        IEnumerator SwapBack(Transform a, Transform b, Vector3 pa, Vector3 pb)
        {
            _tw.Move(a, pb, Theme.Swap); _tw.Move(b, pa, Theme.Swap);
            yield return new WaitForSeconds(Theme.Swap);
            _tw.Move(a, pa, Theme.Swap); _tw.Move(b, pb, Theme.Swap);
        }

        IEnumerator RevealTreasure(SpriteRenderer chest)
        {
            var s = chest.transform.localScale;
            chest.sortingOrder = 25;
            _tw.Scale(chest.transform, s * 1.25f, Theme.Reveal * 0.4f);
            yield return new WaitForSeconds(Theme.Reveal * 0.6f);
            _tw.Scale(chest.transform, Vector3.zero, Theme.Reveal * 0.4f);
            yield return new WaitForSeconds(Theme.Reveal * 0.45f);
            if (chest != null) chest.gameObject.SetActive(false);
        }

        IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !_skipping) yield return null;
            if (_skipping) _tw.Skip();
        }

        /// <summary>Leftover moves count up into the score. Skip (pill or any tap) jumps to the result.</summary>
        IEnumerator EndBonus(List<BoardEvent> list)
        {
            _hud.ShowSkip(true);
            int moves = list.Count(e => e.Kind == EventKind.BonusMove);
            foreach (var e in list.Where(e => e.Kind == EventKind.BonusMove))
            {
                if (_skipping || Input.GetMouseButtonDown(0)) { _skipping = true; break; }
                _hud.SetScore(e.Value2);
                _hud.SetMoves(--moves, false);
                yield return new WaitForSeconds(Theme.BonusTick);
            }
            _hud.ShowSkip(false);
            _hud.SetScore(_s.Score);
            _hud.SetMoves(0, false);
            if (list.Any(e => e.Kind == EventKind.Won)) { _sfx?.Win(); ShowWin(); }
        }

        void ShowWin()
        {
            int stars = Mathf.Max(1, _s.StarsEarned);
            int coins = TideSave.Data.RecordWin(_levelId, stars);
            TideSave.Save();
            TideMonetization.OnLevelCompleted(_levelId);
            string title = Strings.T(_s.Level.Goal == "treasure" ? "win.treasure" : "win.title");
            string body = Strings.Show(Strings.Raw("win.score") + " " + _s.Score);
            // every 20 stars opens a star chest right on the win screen
            if (TideSave.Data.OpenStarChest(out _))
            {
                TideSave.Save();
                body += "\n" + Strings.T("starchest") + " " + Strings.T("starchest.body");
            }
            LevelLoader.Prefetch(_levelId + 1);
            if (LevelLoader.Exists(_levelId + 1))
                _hud.ShowPopup(title, body, Strings.T("win.next"), () => StartLevel(_levelId + 1), Strings.T("win.again"), () => StartLevel(_levelId), stars, coins);
            else
                _hud.ShowPopup(title, body, Strings.T("win.again"), () => StartLevel(_levelId), stars: stars, coins: coins);
        }

        void ShowOutOfMoves()
        {
            _failPending = true;
            _hud.ShowPopup(Strings.T("out.title"),
                Strings.Show(Strings.Raw(_s.Level.Goal == "treasure" ? "treasure" : "tide") + " " + _s.GoalValue + "/" + _s.GoalTarget) + "\n" + Strings.T("out.body"),
                Strings.T("out.more"), () => TideMonetization.ShowRewarded("tide_out_of_moves", () => { _failPending = false; _s.AddMoves(5); RefreshHud(); }),
                Strings.T("out.retry"), () => StartLevel(_levelId));
        }
    }
}
