using System;
using System.Collections;
using Tide.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Tide.View
{
    /// <summary>
    /// Full-screen scrollable 1050-level sea map: 7 regions of 150 levels, a chapter ribbon every 50, built only near the screen,
    /// AR/TR/EN switcher, Winged Player Rank Shield + Royal Crown, Ornate Gold Node Frame,
    /// Daily Missions with progress bars, Lucky Spin Wheel, Daily Chest, and full Coin + Real-Money IAP Store.
    /// </summary>
    public sealed class OceanMapView : MonoBehaviour
    {
        public event Action<int> LevelSelected;
        public event Action Closed;

        GameObject _root;
        GameObject _subModal;
        Text _coinsText;
        Text _livesText, _livesTimer;
        float _livesTick;

        void Update()
        {
            if (_livesText == null || !IsOpen) return;
            _livesTick -= Time.unscaledDeltaTime;
            if (_livesTick > 0f) return;
            _livesTick = 1f;
            RefreshLivesPill();
        }

        void RefreshLivesPill()
        {
            var d = TideSave.Data;
            var wait = d.NextLifeIn(DateTime.UtcNow);
            _livesText.text = d.lives.ToString();
            if (_livesTimer != null)
                _livesTimer.text = d.lives >= TideSaveData.MaxLives ? Strings.T("lives.full") : $"{(int)wait.TotalMinutes:00}:{wait.Seconds:00}";
        }
        ScrollRect _scroll;
        Camera _cam;
        bool _spinning;

        public bool IsOpen => _root != null && _root.activeSelf;

        public void Open(Camera cam)
        {
            _cam = cam;
            Rebuild(cam);
            _root.SetActive(true);
        }

        public void Close()
        {
            if (_spinning) return;
            CloseSubModal();
            if (_root != null) _root.SetActive(false);
            Closed?.Invoke();
        }

        void Rebuild(Camera cam)
        {
            if (_root != null) Destroy(_root);

            var go = new GameObject("OceanWorldMap", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 4f;
            canvas.sortingOrder = 150;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080, 1920);
            sc.matchWidthOrHeight = 0.5f;
            _root = go;
            var root = (RectTransform)go.transform;

            var save = TideSave.Data;
            save.EnsureMissionsFresh(DateTime.UtcNow);
            int unlocked = save.UnlockedLevel;
            _count = save.LevelsOnMap;   // grows as the player goes on: the map never ends

            // Sunlit Coral Reef backdrop
            var bg = Img("MapBg", root, ShapeFactory.BgOcean ?? ShapeFactory.Square(), Color.white);
            Stretch(bg.rectTransform);
            var veil = Img("Veil", root, ShapeFactory.Square(), new Color(0.01f, 0.14f, 0.28f, 0.30f));
            Stretch(veil.rectTransform);

            // Scrollable trail of every level. Only the nodes near the screen exist; the rest are built as you scroll.
            var scrollRt = Rect("Scroll", root);
            Fill(scrollRt, 0, 210, 0, 315);
            _scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.2f;
            _scroll.scrollSensitivity = 60f;

            var vp = Rect("Viewport", scrollRt);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            vp.gameObject.AddComponent<Image>().color = Color.clear;

            var content = Rect("Content", vp);
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(1, 0);
            content.pivot = new Vector2(0.5f, 0);
            content.sizeDelta = new Vector2(0, PosOf(_count).y + 520f);
            _scroll.viewport = vp;
            _scroll.content = content;
            _content = content;
            _veil = veil;
            _unlocked = unlocked;
            _built.Clear();
            _builtLo = 1; _builtHi = 0;
            _scroll.onValueChanged.AddListener(_ => RefreshVisible());

            // Top bar (2 clean rows: Row 1 = Close + Title + Lang AR/TR/EN + Daily Chest; Row 2 = Rank Crest + Stars + Coins)
            var bar = Img("TopBar", root, ShapeFactory.PanelOcean ?? ShapeFactory.Bevel(), Color.white);
            bar.type = Image.Type.Sliced;
            bar.rectTransform.anchorMin = new Vector2(0, 1);
            bar.rectTransform.anchorMax = Vector2.one;
            bar.rectTransform.pivot = new Vector2(0.5f, 1);
            bar.rectTransform.offsetMin = new Vector2(18, -304);
            bar.rectTransform.offsetMax = new Vector2(-18, -14);

            var closeSp = ShapeFactory.Envato("btn_wood_close");
            if (closeSp != null)
            {
                var cl = Img("Close", bar.transform, closeSp, Color.white);
                cl.preserveAspect = true;
                cl.raycastTarget = true;
                Place(cl.rectTransform, new Vector2(0.07f, 0.78f), new Vector2(100, 100), Vector2.zero);
                cl.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.I?.Click(); Close(); });
            }
            else MakeBtn(bar.transform, "X", ShapeFactory.BtnRed, Color.white, new Vector2(0.07f, 0.78f), new Vector2(98, 82), () => { Sfx.I?.Click(); Close(); });
            Label(bar.transform, Strings.T("map.title"), 58, Theme.GoldText, new Vector2(0.44f, 0.78f), Strings.TitleFont);

            // Language cycle button (AR / TR / EN)
            // Settings (sound, music, vibration, language)
            var setSp = ShapeFactory.Envato("btn_wood_settings");
            if (setSp != null)
            {
                var st = Img("Settings", bar.transform, setSp, Color.white);
                st.preserveAspect = true;
                st.raycastTarget = true;
                Place(st.rectTransform, new Vector2(0.665f, 0.78f), new Vector2(92, 92), Vector2.zero);
                st.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.I?.Click(); OpenSettings(root); });
            }
            MakeBtn(bar.transform, Strings.LangCode, ShapeFactory.BtnCyan, Color.white, new Vector2(0.785f, 0.78f), new Vector2(118, 82), () =>
            {
                Sfx.I?.Click();
                Strings.CycleLang();
                Rebuild(_cam);
            });

            // Daily Treasure Chest button (top-right)
            var gift = Img("DailyChest", bar.transform, ShapeFactory.Envato("chest_gold") ?? ShapeFactory.Booster("booster_gift") ?? ShapeFactory.TreasureIcon, Color.white);
            gift.preserveAspect = true;
            gift.raycastTarget = true;
            Place(gift.rectTransform, new Vector2(0.92f, 0.78f), new Vector2(102, 102), Vector2.zero);
            gift.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.I?.Click(); OpenDaily(root); });

            // Row 2 Left: Winged Royal Player Rank Shield (+ optional Golden Crown)
            var rp = Img("RankPill", bar.transform, ShapeFactory.PanelOcean ?? ShapeFactory.Bevel(), Color.white);
            rp.type = Image.Type.Sliced;
            Place(rp.rectTransform, new Vector2(0.19f, 0.25f), new Vector2(340, 92), Vector2.zero);
            var rankSp = ShapeFactory.Booster("rank_" + save.RankIndex);
            if (rankSp != null)
            {
                var ri = Img("RankIcon", rp.transform, rankSp, Color.white);
                ri.preserveAspect = true;
                Place(ri.rectTransform, new Vector2(0.16f, 0.52f), new Vector2(92, 92), Vector2.zero);
                if (save.vipCrown && ShapeFactory.Booster("crown_3d") != null)
                {
                    var cr = Img("Crown", ri.transform, ShapeFactory.Booster("crown_3d"), Color.white);
                    cr.preserveAspect = true;
                    Place(cr.rectTransform, new Vector2(0.5f, 0.98f), new Vector2(54, 54), Vector2.zero);
                }
            }
            Label(rp.transform, Strings.T("rank." + save.RankIndex), 30, Theme.GoldText, new Vector2(0.60f, 0.50f), Strings.BodyFont);

            // Row 2 Center: Stars pill
            var sp = Img("StarPill", bar.transform, ShapeFactory.PanelOcean ?? ShapeFactory.Bevel(), Color.white);
            sp.type = Image.Type.Sliced;
            Place(sp.rectTransform, new Vector2(0.455f, 0.25f), new Vector2(190, 92), Vector2.zero);
            if (ShapeFactory.StarOn != null)
            {
                var si = Img("Star", sp.transform, ShapeFactory.StarOn, Color.white);
                si.preserveAspect = true;
                Place(si.rectTransform, new Vector2(0.24f, 0.56f), new Vector2(58, 58), Vector2.zero);
            }
            Label(sp.transform, save.TotalStars.ToString(), 38, Color.white, new Vector2(0.66f, 0.58f), Strings.NumberFont);
            // progress to the next star chest (one every 20 stars)
            Label(sp.transform, $"{save.TotalStars % TideSaveData.StarsPerChest}/{TideSaveData.StarsPerChest}", 22, Theme.GoldText, new Vector2(0.5f, 0.16f), Strings.NumberFont);

            // Row 2: lives pill (heart + count + time to the next life)
            var lp = Img("LivesPill", bar.transform, ShapeFactory.PanelOcean ?? ShapeFactory.Bevel(), Color.white);
            lp.type = Image.Type.Sliced;
            Place(lp.rectTransform, new Vector2(0.625f, 0.25f), new Vector2(150, 92), Vector2.zero);
            var heartSp = ShapeFactory.Envato("heart_life");
            if (heartSp != null)
            {
                var hi = Img("Heart", lp.transform, heartSp, Color.white);
                hi.preserveAspect = true;
                Place(hi.rectTransform, new Vector2(0.27f, 0.58f), new Vector2(60, 56), Vector2.zero);
            }
            _livesText = Label(lp.transform, "", 38, Color.white, new Vector2(0.72f, 0.58f), Strings.NumberFont);
            _livesTimer = Label(lp.transform, "", 20, Theme.GoldText, new Vector2(0.5f, 0.16f), Strings.BodyFont);
            RefreshLivesPill();

            // Row 2 Right: Coins pill (opens full Coin + Real-Money Store)
            var cp = Img("CoinPill", bar.transform, ShapeFactory.PanelOcean ?? ShapeFactory.Bevel(), Color.white);
            cp.type = Image.Type.Sliced;
            cp.raycastTarget = true;
            Place(cp.rectTransform, new Vector2(0.845f, 0.25f), new Vector2(250, 92), Vector2.zero);
            if (ShapeFactory.Coin != null)
            {
                var ci = Img("Coin", cp.transform, ShapeFactory.Coin, Color.white);
                ci.preserveAspect = true;
                Place(ci.rectTransform, new Vector2(0.18f, 0.5f), new Vector2(64, 64), Vector2.zero);
            }
            _coinsText = Label(cp.transform, save.coins.ToString(), 44, Theme.GoldText, new Vector2(0.62f, 0.5f), Strings.NumberFont);
            cp.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.I?.Click(); OpenShop(root); });

            // Bottom Action Dock: Missions | Play Level | Lucky Spin Wheel | Store
            var mBtn = MakeBtn(root, Strings.T("missions"), ShapeFactory.BtnCyan, Color.white,
                new Vector2(0.135f, 0.055f), new Vector2(220, 120), () => { Sfx.I?.Click(); OpenMissions(root); }, 34);
            if (save.HasUnclaimedMission)
            {
                var dot = Img("Alert", mBtn.transform, ShapeFactory.BtnRoundGold ?? ShapeFactory.Bevel(), Color.white);
                Place(dot.rectTransform, new Vector2(0.92f, 0.90f), new Vector2(46, 46), Vector2.zero);
                Label(dot.transform, "!", 32, new Color(0.25f, 0.06f, 0f), new Vector2(0.5f, 0.5f), Strings.NumberFont);
            }

            int nextLvl = Mathf.Clamp(unlocked, 1, _count);
            LevelLoader.Prefetch(nextLvl);
            MakeBtn(root, Strings.Show(Strings.Raw("level") + " " + nextLvl), ShapeFactory.BtnGreen, Color.white,
                new Vector2(0.455f, 0.055f), new Vector2(410, 126), () => { Sfx.I?.Click(); Close(); LevelSelected?.Invoke(nextLvl); }, 42);

            var wheelImg = Img("WheelBtn", root, ShapeFactory.Envato("ship_wheel") ?? ShapeFactory.Booster("booster_wheel") ?? ShapeFactory.BtnRoundGold, Color.white);
            wheelImg.preserveAspect = true;
            wheelImg.raycastTarget = true;
            Place(wheelImg.rectTransform, new Vector2(0.73f, 0.055f), new Vector2(134, 134), Vector2.zero);
            wheelImg.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.I?.Click(); OpenSpinWheel(root); });

            MakeBtn(root, Strings.T("shop"), ShapeFactory.BtnGold, new Color(0.24f, 0.09f, 0.01f),
                new Vector2(0.895f, 0.055f), new Vector2(204, 120), () => { Sfx.I?.Click(); OpenShop(root); }, 36);

            // open centred on the next level, then build what is on screen
            Canvas.ForceUpdateCanvases();
            float viewH = ((RectTransform)_scroll.viewport).rect.height;
            if (viewH <= 1f) viewH = 1400f;
            float maxScroll = Mathf.Max(1f, content.sizeDelta.y - viewH);
            _scroll.verticalNormalizedPosition = Mathf.Clamp01((PosOf(nextLvl).y - viewH * 0.4f) / maxScroll);
            content.anchoredPosition = new Vector2(0, -Mathf.Clamp(PosOf(nextLvl).y - viewH * 0.4f, 0f, maxScroll));
            RefreshVisible();
        }

        // ---- virtualized level trail ----
        const float StepY = 235f, Swing = 245f, NodeSize = 186f, ChapterGap = 150f;
        const int PerChapter = 50, PerRegion = 150, BuildMargin = 8;
        RectTransform _content;
        Image _veil;
        int _unlocked, _builtLo = 1, _builtHi, _count = TideSaveData.ShippedLevels;
        readonly System.Collections.Generic.Dictionary<int, GameObject> _built = new System.Collections.Generic.Dictionary<int, GameObject>();

        /// <summary>Region colour wash over the backdrop: warm and sunny first, darker and stranger deeper down.</summary>
        static readonly Color[] RegionVeil =
        {
            new Color(0.01f, 0.20f, 0.30f, 0.25f),   // coral bay
            new Color(0.10f, 0.12f, 0.20f, 0.45f),   // sunken ship
            new Color(0.10f, 0.05f, 0.35f, 0.45f),   // crystal caves
            new Color(0.25f, 0.05f, 0.35f, 0.40f),   // jellyfish lagoon
            new Color(0.00f, 0.04f, 0.18f, 0.62f),   // deep ocean
            new Color(0.35f, 0.07f, 0.03f, 0.45f),   // volcanic reef
            new Color(0.30f, 0.55f, 0.75f, 0.40f),   // frozen abyss
        };

        static int RegionOf(int id) => LevelGenerator.RegionOf(id);

        /// <summary>Node centre in content space: a winding path, with room for a ribbon at every chapter start.</summary>
        static Vector2 PosOf(int id) =>
            new Vector2(Mathf.Sin((id - 1) * 0.85f) * Swing, 360f + (id - 1) * StepY + ((id - 1) / PerChapter + 1) * ChapterGap);

        /// <summary>Builds the nodes inside the visible window (+ a margin) and destroys the ones that left it.</summary>
        void RefreshVisible()
        {
            if (_content == null) return;
            float bottom = -_content.anchoredPosition.y;          // content y at the bottom edge of the viewport
            float top = bottom + ((RectTransform)_scroll.viewport).rect.height;
            int lo = Mathf.Clamp(Mathf.FloorToInt((bottom - 360f) / (StepY + ChapterGap / PerChapter)) + 1 - BuildMargin, 1, _count);
            int hi = Mathf.Clamp(Mathf.CeilToInt((top - 360f) / StepY) + 1 + BuildMargin, 1, _count);
            if (lo == _builtLo && hi == _builtHi) return;
            var drop = new System.Collections.Generic.List<int>();
            foreach (var kv in _built) if (kv.Key < lo || kv.Key > hi) drop.Add(kv.Key);
            foreach (var id in drop) { Destroy(_built[id]); _built.Remove(id); }
            for (int id = lo; id <= hi; id++) if (!_built.ContainsKey(id)) _built[id] = BuildNode(id);
            _builtLo = lo; _builtHi = hi;
            if (_veil != null) _veil.color = RegionVeil[RegionOf(Mathf.Clamp((lo + hi) / 2, 1, _count)) - 1];
        }

        /// <summary>One level: path bubbles to the next node, a chapter ribbon if it starts a chapter, the node and its stars.</summary>
        GameObject BuildNode(int id)
        {
            var save = TideSave.Data;
            var holder = Rect("L" + id, _content);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = Vector2.zero;
            holder.anchoredPosition = Vector2.zero;
            holder.SetAsFirstSibling();   // older siblings draw first: keeps path dots under the nodes

            if (id < _count)
            {
                Vector2 a = PosOf(id), b = PosOf(id + 1);
                bool lit = id < _unlocked;
                for (int k = 1; k <= 3; k++)
                {
                    var d = Img("Dot", holder, ShapeFactory.Bubble(), lit ? new Color(0.55f, 0.98f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.55f));
                    Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(30, 30), Vector2.Lerp(a, b, k / 4f));
                }
            }

            if ((id - 1) % PerChapter == 0)
            {
                int chapter = (id - 1) / PerChapter + 1;
                string name = Strings.Raw("region." + RegionOf(id));
                BuildChapter(holder, Strings.Show(Strings.Raw("chapter.n") + " " + chapter + ": " + name),
                    PosOf(id) + new Vector2(-PosOf(id).x, -StepY * 0.5f - ChapterGap * 0.6f));
            }

            int stars = save.StarsFor(id);
            bool done = stars > 0;
            bool current = id == _unlocked && !done;
            bool locked = id > _unlocked;
            int lvl = id;

            var node = Rect("Level" + id, holder);
            Place(node, new Vector2(0.5f, 0.5f), new Vector2(NodeSize, NodeSize), PosOf(id));

            if (current && ShapeFactory.Vfx("cfxr_aura_rays") != null)
            {
                var glow = Img("Glow", node, ShapeFactory.Vfx("cfxr_aura_rays"), new Color(0.45f, 0.98f, 1f, 0.85f));
                Place(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.one * NodeSize * 1.85f, Vector2.zero);
            }

            Sprite faceSp = done ? (ShapeFactory.BtnRoundTeal ?? ShapeFactory.Bevel())
                : current ? (ShapeFactory.BtnRoundGold ?? ShapeFactory.Bevel())
                : (ShapeFactory.BtnRoundViolet ?? ShapeFactory.Bevel());
            var face = Img("Face", node, faceSp, locked ? new Color(0.75f, 0.8f, 0.92f, 0.92f) : Color.white);
            face.raycastTarget = true;
            Place(face.rectTransform, new Vector2(0.5f, 0.5f), Vector2.one * (current ? NodeSize * 1.08f : NodeSize), Vector2.zero);

            var ornate = current ? ShapeFactory.Booster("frame_gold") : null;
            if (ornate != null)
            {
                var fr = Img("OrnateFrame", node, ornate, Color.white);
                fr.preserveAspect = true;
                Place(fr.rectTransform, new Vector2(0.5f, 0.5f), Vector2.one * NodeSize * 1.62f, Vector2.zero);
            }

            if (locked && ShapeFactory.Lock != null)
            {
                var lk = Img("Lock", face.transform, ShapeFactory.Lock, Color.white);
                lk.preserveAspect = true;
                Place(lk.rectTransform, new Vector2(0.5f, 0.5f), Vector2.one * NodeSize * 0.5f, Vector2.zero);
            }
            else
            {
                Label(face.transform, id.ToString(), id >= 1000 ? 56 : 74, current ? new Color(0.22f, 0.08f, 0.01f) : Color.white,
                    new Vector2(0.5f, 0.5f), Strings.NumberFont);
            }

            if (done && ShapeFactory.StarOn != null)
            {
                for (int s = 0; s < 3; s++)
                {
                    var st = Img("St" + s, node, s < stars ? ShapeFactory.StarOn : (ShapeFactory.StarOff ?? ShapeFactory.StarOn), Color.white);
                    st.preserveAspect = true;
                    Place(st.rectTransform, new Vector2(0.5f, 0), new Vector2(56, 56), new Vector2((s - 1) * 56f, -34f));
                }
            }

            var btn = face.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            if (!locked)
                btn.onClick.AddListener(() => { Sfx.I?.Click(); Close(); LevelSelected?.Invoke(lvl); });
            else
                btn.onClick.AddListener(() => Sfx.I?.Reject());
            return holder.gameObject;
        }

        void BuildChapter(RectTransform parent, string label, Vector2 pos)
        {
            var r = Img("Chapter", parent, ShapeFactory.RibbonCoral ?? ShapeFactory.PanelOcean, Color.white);
            r.type = Image.Type.Sliced;
            Place(r.rectTransform, new Vector2(0.5f, 0), new Vector2(700, 108), pos);
            Label(r.transform, label, 40, Color.white, new Vector2(0.5f, 0.55f), Strings.TitleFont);
        }

        void CloseSubModal() { if (_subModal != null) Destroy(_subModal); _subModal = null; }

        RectTransform OpenModal(RectTransform root, string title, float height = 1040f)
        {
            CloseSubModal();
            var scrim = Img("SubModal", root, ShapeFactory.Square(), Theme.Scrim);
            scrim.raycastTarget = true;
            Stretch(scrim.rectTransform);
            _subModal = scrim.gameObject;

            var card = Img("Card", scrim.transform, ShapeFactory.PanelOceanPopup ?? ShapeFactory.Bevel(), Color.white);
            card.type = Image.Type.Sliced;
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(940, height), Vector2.zero);

            var rib = Img("Ribbon", card.transform, ShapeFactory.RibbonCoral, Color.white);
            rib.type = Image.Type.Sliced;
            Place(rib.rectTransform, new Vector2(0.5f, 0.97f), new Vector2(820, 146), Vector2.zero);
            Label(rib.transform, title, 50, Color.white, new Vector2(0.5f, 0.56f), Strings.TitleFont);
            return card.rectTransform;
        }

        // ---- SETTINGS MODAL ----
        void OpenSettings(RectTransform root)
        {
            var card = OpenModal(root, Strings.T("settings"), 900f);
            void Row(float y, string key, bool on, Action toggle)
            {
                Label(card, Strings.T(key), 40, Color.white, new Vector2(0.33f, y), Strings.BodyFont);
                MakeBtn(card, Strings.T(on ? "on" : "off"), on ? ShapeFactory.BtnGreen : ShapeFactory.BtnRed, Color.white,
                    new Vector2(0.72f, y), new Vector2(250, 96), () => { toggle(); Sfx.I?.Click(); OpenSettings(root); }, 36);
            }
            Row(0.74f, "set.sound", Sfx.SoundOn, () => Sfx.SoundOn = !Sfx.SoundOn);
            Row(0.60f, "set.music", Sfx.MusicOn, () => Sfx.MusicOn = !Sfx.MusicOn);
            Row(0.46f, "set.vibe", Sfx.VibrationOn, () => { Sfx.VibrationOn = !Sfx.VibrationOn; Sfx.I?.Buzz(); });
            // Language: three named buttons, each written in its own language; the one in use is green
            Label(card, Strings.T("set.lang"), 40, Color.white, new Vector2(0.5f, 0.335f), Strings.BodyFont);
            var langs = new[] { (GameLang.Ar, ArabicShaper.Shape("عربي")), (GameLang.Tr, "Türkçe"), (GameLang.En, "English") };
            for (int i = 0; i < langs.Length; i++)
            {
                var (lang, name) = langs[i];
                bool on = Strings.Current == lang;
                var lb = MakeBtn(card, name, on ? ShapeFactory.BtnGreen : ShapeFactory.BtnCyan, Color.white, new Vector2(0.2f + i * 0.3f, 0.235f), new Vector2(250, 96), () =>
                {
                    Sfx.I?.Click();
                    if (Strings.Current == lang) return;
                    Strings.Current = lang; Rebuild(_cam); OpenSettings((RectTransform)_root.transform);
                }, 34);
                var lt = lb.GetComponentInChildren<Text>();
                if (lt != null) lt.font = Strings.BodyFont;   // Cairo has ç, ğ, ş, ü and Arabic
            }
            MakeBtn(card, Strings.T("close"), ShapeFactory.BtnRed, Color.white, new Vector2(0.5f, 0.085f), new Vector2(540, 102), CloseSubModal);
        }

        /// <summary>Editor screenshot: opens the settings window over the map.</summary>
        public void ShowcaseSettings() { if (_root != null) OpenSettings((RectTransform)_root.transform); }

        // ---- DAILY MISSIONS MODAL ----
        void OpenMissions(RectTransform root)
        {
            var save = TideSave.Data;
            save.EnsureMissionsFresh(DateTime.UtcNow);
            var card = OpenModal(root, Strings.T("missions.title"), 1020f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float y = 0.72f - i * 0.21f;
                var row = Img("Quest" + i, card, ShapeFactory.PanelOcean ?? ShapeFactory.RoundedRect(), Color.white);
                row.type = Image.Type.Sliced;
                Place(row.rectTransform, new Vector2(0.5f, y), new Vector2(840, 178), Vector2.zero);

                Label(row.transform, Strings.T("m." + i), 30, Color.white, new Vector2(0.5f, 0.72f), Strings.BodyFont);

                int cur = save.missionProgress[i];
                int tgt = TideSaveData.MissionTargets[i];
                var track = Img("BarBg", row.transform, ShapeFactory.RoundedRect(), new Color(0.02f, 0.12f, 0.28f, 0.9f));
                track.type = Image.Type.Sliced;
                Place(track.rectTransform, new Vector2(0.35f, 0.30f), new Vector2(460, 44), Vector2.zero);

                var fill = Img("Fill", track.transform, ShapeFactory.Square(), cur >= tgt ? Theme.Success : new Color(0.2f, 0.88f, 1f));
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01((float)cur / tgt);
                Stretch(fill.rectTransform);
                Label(track.transform, $"{cur}/{tgt}", 28, Color.white, new Vector2(0.5f, 0.5f), Strings.NumberFont);

                bool claimed = save.missionClaimed[i];
                bool ready = save.CanClaimMission(i);
                var btn = MakeBtn(row.transform,
                    claimed ? Strings.T("claimed") : Strings.T("claim"),
                    claimed ? ShapeFactory.BtnCyan : ready ? ShapeFactory.BtnGreen : ShapeFactory.BtnGold,
                    ready || claimed ? Color.white : new Color(0.24f, 0.09f, 0.01f),
                    new Vector2(0.82f, 0.30f), new Vector2(210, 74), () =>
                    {
                        if (save.ClaimMission(idx))
                        {
                            TideSave.Save();
                            if (_coinsText != null) _coinsText.text = save.coins.ToString();
                            Sfx.I?.Win();
                            OpenMissions(root);
                        }
                    }, 30);
                btn.interactable = ready;
            }

            MakeBtn(card, Strings.T("close"), ShapeFactory.BtnRed, Color.white, new Vector2(0.5f, 0.11f), new Vector2(540, 108), () => { CloseSubModal(); Rebuild(_cam); });
        }

        // ---- LUCKY SPIN WHEEL MODAL ----
        static readonly (string label, int coins, SeaWeapon weapon)[] WheelPrizes =
        {
            ("+100", 100, SeaWeapon.None),
            ("Hammer +1", 0, SeaWeapon.CoralHammer),
            ("+250", 250, SeaWeapon.None),
            ("Torpedo +1", 0, SeaWeapon.OceanTorpedo),
            ("+75", 75, SeaWeapon.None),
            ("Bomb +1", 0, SeaWeapon.WhirlpoolBomb),
            ("+400", 400, SeaWeapon.None),
            ("Pearl +1", 0, SeaWeapon.PearlNova),
        };

        void OpenSpinWheel(RectTransform root)
        {
            var save = TideSave.Data;
            var card = OpenModal(root, Strings.T("wheel.title"), 1160f);

            var wheelImg = Img("Wheel", card, ShapeFactory.Booster("wheel_spin") ?? ShapeFactory.BtnRoundGold, Color.white);
            wheelImg.preserveAspect = true;
            Place(wheelImg.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(560, 560), Vector2.zero);

            var ptr = Img("Pointer", card, ShapeFactory.Booster("wheel_pointer") ?? ShapeFactory.StarOn, Color.white);
            ptr.preserveAspect = true;
            Place(ptr.rectTransform, new Vector2(0.5f, 0.81f), new Vector2(104, 104), Vector2.zero);

            var resultLbl = Label(card, "", 42, Theme.GoldText, new Vector2(0.5f, 0.27f), Strings.TitleFont);

            bool freeAvail = save.CanFreeSpin(DateTime.UtcNow);
            Button spinBtn = null;
            spinBtn = MakeBtn(card, freeAvail ? Strings.T("wheel.spin") : Strings.T("wheel.ad"),
                freeAvail ? ShapeFactory.BtnGreen : ShapeFactory.BtnGold,
                freeAvail ? Color.white : new Color(0.24f, 0.09f, 0.01f),
                new Vector2(0.5f, 0.175f), new Vector2(640, 114), () =>
                {
                    if (_spinning) return;
                    Action doSpin = () =>
                    {
                        if (freeAvail) { save.MarkFreeSpinUsed(DateTime.UtcNow); TideSave.Save(); freeAvail = false; }
                        StartCoroutine(SpinRoutine(wheelImg.rectTransform, resultLbl, spinBtn, root));
                    };
                    if (freeAvail) doSpin();
                    else TideMonetization.ShowRewarded("tide_lucky_wheel", doSpin);
                }, 40);

            MakeBtn(card, Strings.T("close"), ShapeFactory.BtnRed, Color.white, new Vector2(0.5f, 0.07f), new Vector2(460, 96), () =>
            {
                if (!_spinning) CloseSubModal();
            }, 38);
        }

        IEnumerator SpinRoutine(RectTransform wheelRt, Text resultLbl, Button spinBtn, RectTransform root)
        {
            _spinning = true;
            if (spinBtn != null) spinBtn.interactable = false;
            int winIdx = UnityEngine.Random.Range(0, WheelPrizes.Length);
            float startAng = wheelRt.localEulerAngles.z;
            float targetAng = startAng + 360f * 5f + winIdx * (360f / WheelPrizes.Length);
            const float dur = 2.6f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                if (wheelRt != null) wheelRt.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(startAng, targetAng, ease));
                yield return null;
            }
            if (wheelRt != null) wheelRt.localEulerAngles = new Vector3(0, 0, targetAng);

            var prize = WheelPrizes[winIdx];
            var save = TideSave.Data;
            if (prize.coins > 0) save.coins += prize.coins;
            if (prize.weapon != SeaWeapon.None) save.AddWeapon(prize.weapon, 1);
            TideSave.Save();
            if (_coinsText != null) _coinsText.text = save.coins.ToString();
            Sfx.I?.Win();
            if (resultLbl != null) resultLbl.text = Strings.T("wheel.won") + " " + prize.label;
            _spinning = false;
            if (spinBtn != null)
            {
                spinBtn.interactable = true;
                var txt = spinBtn.GetComponentInChildren<Text>();
                if (txt != null) txt.text = Strings.T("wheel.ad");
            }
        }

        // ---- DAILY CHEST MODAL ----
        void OpenDaily(RectTransform root)
        {
            var save = TideSave.Data;
            var card = OpenModal(root, Strings.T("daily"), 920f);
            var chest = Img("Chest", card, ShapeFactory.Envato("chest_gold") ?? ShapeFactory.Booster("booster_gift") ?? ShapeFactory.TreasureIcon, Color.white);
            chest.preserveAspect = true;
            Place(chest.rectTransform, new Vector2(0.5f, 0.66f), new Vector2(240, 240), Vector2.zero);

            if (save.CanClaimDaily(DateTime.UtcNow))
            {
                MakeBtn(card, Strings.T("claim"), ShapeFactory.BtnGreen, Color.white, new Vector2(0.5f, 0.36f), new Vector2(640, 124), () =>
                {
                    if (save.ClaimDaily(DateTime.UtcNow, out _, out _))
                    {
                        TideSave.Save();
                        if (_coinsText != null) _coinsText.text = save.coins.ToString();
                        Sfx.I?.Win();
                    }
                    CloseSubModal();
                });
            }
            else
            {
                Label(card, Strings.T("claimed"), 44, Color.white, new Vector2(0.5f, 0.36f), Strings.BodyFont);
            }
            MakeBtn(card, Strings.T("close"), ShapeFactory.BtnCyan, Color.white, new Vector2(0.5f, 0.16f), new Vector2(540, 114), CloseSubModal);
        }

        // ---- FULL SCROLLABLE COIN + REAL-MONEY IAP STORE ----
        /// <summary>Editor screenshot: opens the shop over the map.</summary>
        public void ShowcaseShop() { if (_root != null) OpenShop((RectTransform)_root.transform); }

        void OpenShop(RectTransform root)
        {
            var save = TideSave.Data;
            var card = OpenModal(root, Strings.T("shop"), 1420f);

            var scrollRt = Rect("ShopScroll", card);
            Fill(scrollRt, 36, 150, 36, 118);
            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 36f;

            var vp = Rect("Viewport", scrollRt);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            vp.gameObject.AddComponent<Image>().color = Color.clear;

            var content = Rect("Content", vp);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            sr.viewport = vp;
            sr.content = content;

            float y = -28f;
            void AddHeader(string key)
            {
                var t = Label(content, Strings.T(key), 36, Theme.GoldText, new Vector2(0.5f, 1f), Strings.TitleFont);
                t.rectTransform.anchoredPosition = new Vector2(0, y - 24f);
                y -= 66f;
            }
            Button AddItem(string label, Sprite sp, Color fg, bool enabled, Action onClick)
            {
                var b = MakeBtn(content, label, sp, fg, new Vector2(0.5f, 1f), new Vector2(810, 102), onClick, 31);
                ((RectTransform)b.transform).anchoredPosition = new Vector2(0, y - 54f);
                b.interactable = enabled;
                y -= 118f;
                return b;
            }

            // real-money rows say "(soon)" and do nothing until the store is connected (TIDE_IAP)
            string Iap(string key) => TideMonetization.IapAvailable ? Strings.T(key) : Strings.Show(Strings.Raw(key) + " " + Strings.Raw("shop.soon"));
            void Refresh() { if (_coinsText != null) _coinsText.text = save.coins.ToString(); Sfx.I?.Win(); OpenShop(root); }

            // Section 1: Real-Money Coins & VIP Bundles + Free Rewarded Ad
            AddHeader("shop.sec.iap");
            AddItem(save.starterBought ? Strings.T("shop.starter.done") : Iap("shop.starter"), ShapeFactory.BtnGreen, Color.white,
                !save.starterBought && TideMonetization.IapAvailable,
                () => TideMonetization.PurchaseIap(TideMonetization.SkuStarter, Refresh));
            AddItem(Strings.T("shop.ad"), ShapeFactory.BtnCyan, Color.white, true, () =>
            {
                TideMonetization.ShowRewarded("tide_shop_ad", () =>
                {
                    save.coins += 100;
                    save.AddWeapon(SeaWeapon.OceanTorpedo, 1);
                    TideSave.Save();
                    if (_coinsText != null) _coinsText.text = save.coins.ToString();
                    Sfx.I?.Win();
                    OpenShop(root);
                });
            });
            AddItem(Iap("shop.coins600"), ShapeFactory.BtnGold, new Color(0.24f, 0.09f, 0.01f), TideMonetization.IapAvailable, () =>
            {
                TideMonetization.PurchaseIap(TideMonetization.SkuCoins600, () => { if (_coinsText != null) _coinsText.text = save.coins.ToString(); Sfx.I?.Win(); OpenShop(root); });
            });
            AddItem(Iap("shop.coins2200"), ShapeFactory.BtnGold, new Color(0.24f, 0.09f, 0.01f), TideMonetization.IapAvailable, () =>
            {
                TideMonetization.PurchaseIap(TideMonetization.SkuCoins2200, () => { if (_coinsText != null) _coinsText.text = save.coins.ToString(); Sfx.I?.Win(); OpenShop(root); });
            });
            AddItem(save.removeAds ? Strings.T("shop.noads.done") : Iap("shop.noads"), ShapeFactory.BtnGreen, Color.white, !save.removeAds && TideMonetization.IapAvailable, () =>
            {
                TideMonetization.PurchaseIap(TideMonetization.SkuRemoveAds, () => { Sfx.I?.Win(); OpenShop(root); });
            });
            AddItem(Iap("shop.hero"), ShapeFactory.BtnGold, new Color(0.24f, 0.09f, 0.01f), TideMonetization.IapAvailable, () =>
            {
                TideMonetization.PurchaseIap(TideMonetization.SkuOceanHero, () => { if (_coinsText != null) _coinsText.text = save.coins.ToString(); Sfx.I?.Win(); OpenShop(root); });
            });

            AddItem(Strings.T("shop.restore"), ShapeFactory.BtnCyan, Color.white, true, () => TideMonetization.Restore(Refresh));

            // Section 1b: pearls (premium currency from 3-star wins and the pearl pouch)
            AddHeader("shop.sec.pearls");
            var have = Label(content, Strings.Show(Strings.Raw("shop.pearls.have") + " " + save.pearls), 34, Color.white, new Vector2(0.5f, 1f), Strings.BodyFont);
            have.rectTransform.anchoredPosition = new Vector2(0, y - 22f);
            y -= 56f;
            AddItem(Iap("shop.pearls50"), ShapeFactory.BtnViolet ?? ShapeFactory.BtnCyan, Color.white, TideMonetization.IapAvailable,
                () => TideMonetization.PurchaseIap(TideMonetization.SkuPearls50, Refresh));
            AddItem(Strings.T("shop.pearlchest"), ShapeFactory.BtnViolet ?? ShapeFactory.BtnCyan, Color.white, save.pearls >= TideMonetization.PearlChestCost, () =>
            {
                if (save.pearls < TideMonetization.PearlChestCost) { Sfx.I?.Reject(); return; }
                save.pearls -= TideMonetization.PearlChestCost;
                for (int w = 1; w <= 7; w++) save.AddWeapon((SeaWeapon)w, 1);
                TideSave.Save(); Refresh();
            });

            // Section 2: Permanent Power Upgrades (Buyable with Coins!)
            AddHeader("shop.sec.upgrades");
            AddItem(save.doubleFever ? Strings.T("owned") + " - " + Strings.T("shop.up.fever") : Strings.T("shop.up.fever"),
                ShapeFactory.BtnCyan, Color.white, !save.doubleFever && save.coins >= TideSaveData.CostDoubleFever, () =>
                {
                    if (!save.TrySpend(TideSaveData.CostDoubleFever)) { Sfx.I?.Reject(); return; }
                    save.doubleFever = true; TideSave.Save();
                    if (_coinsText != null) _coinsText.text = save.coins.ToString();
                    Sfx.I?.Win(); OpenShop(root);
                });
            AddItem(save.extraMovesStart ? Strings.T("owned") + " - " + Strings.T("shop.up.moves") : Strings.T("shop.up.moves"),
                ShapeFactory.BtnCyan, Color.white, !save.extraMovesStart && save.coins >= TideSaveData.CostExtraMoves, () =>
                {
                    if (!save.TrySpend(TideSaveData.CostExtraMoves)) { Sfx.I?.Reject(); return; }
                    save.extraMovesStart = true; TideSave.Save();
                    if (_coinsText != null) _coinsText.text = save.coins.ToString();
                    Sfx.I?.Win(); OpenShop(root);
                });
            AddItem(save.vipCrown ? Strings.T("owned") + " - " + Strings.T("shop.up.crown") : Strings.T("shop.up.crown"),
                ShapeFactory.BtnGold, new Color(0.24f, 0.09f, 0.01f), !save.vipCrown && save.coins >= TideSaveData.CostVipCrown, () =>
                {
                    if (!save.TrySpend(TideSaveData.CostVipCrown)) { Sfx.I?.Reject(); return; }
                    save.vipCrown = true; TideSave.Save();
                    if (_coinsText != null) _coinsText.text = save.coins.ToString();
                    Sfx.I?.Win(); Rebuild(_cam); OpenShop(root);
                });

            // Section 3: Weapons with Coins
            AddHeader("shop.sec.weapons");
            AddItem(Strings.T("shop.pack"), ShapeFactory.BtnGreen, Color.white, save.coins >= 240, () =>
            {
                if (!save.TrySpend(240)) { Sfx.I?.Reject(); return; }
                save.AddWeapon(SeaWeapon.CoralHammer, 1); save.AddWeapon(SeaWeapon.OceanTorpedo, 1);
                save.AddWeapon(SeaWeapon.WhirlpoolBomb, 1); save.AddWeapon(SeaWeapon.PearlNova, 1);
                TideSave.Save(); if (_coinsText != null) _coinsText.text = save.coins.ToString();
                Sfx.I?.Win(); OpenShop(root);
            });
            void AddWeaponRow(string key, SeaWeapon w)
            {
                int cost = TideSaveData.WeaponCost(w);
                AddItem(Strings.T(key), ShapeFactory.BtnCyan, Color.white, save.coins >= cost, () =>
                {
                    if (!save.TrySpend(cost)) { Sfx.I?.Reject(); return; }
                    save.AddWeapon(w, 1); TideSave.Save();
                    if (_coinsText != null) _coinsText.text = save.coins.ToString();
                    Sfx.I?.Win(); OpenShop(root);
                });
            }
            AddWeaponRow("shop.w.hammer", SeaWeapon.CoralHammer);
            AddWeaponRow("shop.w.torpedo", SeaWeapon.OceanTorpedo);
            AddWeaponRow("shop.w.bomb", SeaWeapon.WhirlpoolBomb);
            AddWeaponRow("shop.w.nova", SeaWeapon.PearlNova);
            AddWeaponRow("shop.w.shuffle", SeaWeapon.TideShuffle);
            AddWeaponRow("shop.w.fish", SeaWeapon.FishHelper);
            AddWeaponRow("shop.w.moves", SeaWeapon.ExtraMoves);

            content.sizeDelta = new Vector2(0, -y + 24f);
            MakeBtn(card, Strings.T("close"), ShapeFactory.BtnRed, Color.white, new Vector2(0.5f, 0.055f), new Vector2(540, 102), CloseSubModal);
        }

        // ---- helpers ----
        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        static void Fill(RectTransform rt, float l, float b, float r, float t) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
        static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        static Image Img(string name, Transform p, Sprite s, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(p, false);
            var img = go.GetComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
            return img;
        }
        static Text Label(Transform p, string s, int size, Color c, Vector2 anchor, Font font)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(p, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0.02f, 0.08f, 0.22f, 0.78f); sh.effectDistance = new Vector2(0, -3);
            Place(t.rectTransform, anchor, new Vector2(400, size * 1.4f), Vector2.zero);
            return t;
        }
        static Button MakeBtn(Transform p, string label, Sprite sp, Color fg, Vector2 anchor, Vector2 size, Action onClick, int fontSize = 42)
        {
            var img = Img("Btn", p, sp ?? ShapeFactory.Bevel(), Color.white);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            Place(img.rectTransform, anchor, size, Vector2.zero);
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick?.Invoke());
            Label(img.transform, label, fontSize, fg, new Vector2(0.5f, 0.52f), Strings.TitleFont);
            return b;
        }
    }
}
