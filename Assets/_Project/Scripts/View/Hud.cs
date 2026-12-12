using System;
using System.Collections;
using Tide.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tide.View
{
    /// <summary>
    /// Modern 2026 Tropical Ocean HUD: luminous sapphire-aqua beveled glass cards,
    /// clear Arabic Mission Onboarding Banner, ? Help button, Fever Super-Wave meter,
    /// floating Combo Praise callouts, Weapon Instruction Toast, 3D Ocean Map button,
    /// and bottom 4-Sea-Weapon tactical dock.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly SeaWeapon[] DockWeapons =
            { SeaWeapon.CoralHammer, SeaWeapon.OceanTorpedo, SeaWeapon.WhirlpoolBomb, SeaWeapon.TideShuffle, SeaWeapon.FishHelper, SeaWeapon.ExtraMoves };
        static readonly string[] DockSprites =
            { "booster_hammer", "booster_rocket", "booster_bomb", "booster_shuffle", null, null };
        /// <summary>3D icons drawn on a glossy disc in place of the flat booster art (null = keep the flat art).</summary>
        static readonly string[] DockIcons3D = { "hammer_3d", null, "bomb_rope", null, null, null };

        Text _score, _level, _moves, _goal, _popupTitle, _popupBody;
        Image _starBar;
        Image[] _stars = new Image[3];
        Image[] _popupStars = new Image[3];
        GameObject _coinRow; Text _coinText; Image _coinIcon;
        Image[] _weaponRings;
        Text[] _weaponCounts;
        RectTransform[] _weaponSlots;
        GameObject _popup, _skip;
        Button _primary, _secondary;
        Text _primaryLabel, _secondaryLabel;
        int[] _starScores = { 1, 2, 3 };
        Image _tideIcon;
        Text _goalLabel;

        // Onboarding mission banner, weapon toast, Fever bar, and combo praise
        GameObject _missionBanner;
        Text _missionText;
        Image _missionIcon;
        GameObject _weaponToast;
        Text _weaponToastText;
        Image _feverFill;
        Text _feverText;
        Button _feverBtn;
        Text _praiseText;
        Coroutine _praiseCo;
        string _currentGoalKind = "liquid";

        public event Action Skip;
        public event Action MapPressed;
        public event Action FeverPressed;
        public event Action<SeaWeapon> WeaponPressed;

        public void Build(int[] starScores, Camera cam)
        {
            _starScores = starScores;

            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var safe = Rect("Safe", canvasGo.transform);
            ApplySafeArea(safe);

            bool rtl = Strings.Arabic;
            var left = rtl ? Card(safe, 0.645f, 0.98f) : Card(safe, 0.02f, 0.355f);
            var mid = Card(safe, 0.365f, 0.635f);
            var right = rtl ? Card(safe, 0.02f, 0.355f) : Card(safe, 0.645f, 0.98f);

            // Score + 3D Stars card
            _starBar = Bar(left);
            bool richStars = ShapeFactory.StarOn != null;
            for (int i = 0; i < 3; i++)
            {
                _stars[i] = Img("Star" + i, left, richStars ? (ShapeFactory.StarOff ?? ShapeFactory.StarOn) : ShapeFactory.TileShape(1),
                    richStars ? Color.white : Theme.Border);
                _stars[i].preserveAspect = true;
                Place(_stars[i].rectTransform, new Vector2(0.16f + 0.34f * i, 0.77f), new Vector2(64, 64));
            }
            _score = Label(left, "0", 46, Theme.GoldText, new Vector2(0.5f, 0.23f), Strings.NumberFont);

            // Moves + Level card
            _level = Label(mid, "", 34, Theme.TextMuted, new Vector2(0.5f, 0.78f), Strings.BodyFont);
            _moves = Label(mid, "0", 96, Color.white, new Vector2(0.5f, 0.34f), Strings.NumberFont);

            // Goal card
            var goalSp = ShapeFactory.WaterDrop ?? ShapeFactory.Square();
            _tideIcon = Img("TideIcon", right, goalSp, ShapeFactory.WaterDrop != null ? Color.white : Theme.Liquid);
            _tideIcon.preserveAspect = true;
            Place(_tideIcon.rectTransform, new Vector2(0.26f, 0.56f), new Vector2(104, 104));
            _goalLabel = Label(right, Strings.T("tide"), 26, Theme.TextMuted, new Vector2(0.26f, 0.16f), Strings.BodyFont);
            _goal = Label(right, "0/0", 60, Color.white, new Vector2(0.68f, 0.50f), Strings.NumberFont);

            // 3D Ocean World Map button below top-left card
            var mapBtnImg = Img("MapBtn", safe, ShapeFactory.MapIcon ?? ShapeFactory.Booster("booster_map") ?? ShapeFactory.BtnRoundTeal ?? ShapeFactory.Bevel(), Color.white);
            mapBtnImg.preserveAspect = true;
            mapBtnImg.raycastTarget = true;
            var mrt = mapBtnImg.rectTransform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(0.08f, 1f);
            mrt.pivot = new Vector2(0.5f, 1f);
            mrt.sizeDelta = new Vector2(114, 114);
            mrt.anchoredPosition = new Vector2(0, -244);
            mapBtnImg.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.I?.Click(); MapPressed?.Invoke(); });

            // Crystal-clear Mission Guide Banner centered between top cards and board (solves player confusion!)
            BuildMissionBanner(safe);

            // Quick Help '?' button below top-right card (toggles Mission Guide banner anytime)
            var helpImg = Img("HelpBtn", safe, ShapeFactory.InfoButton ?? ShapeFactory.BtnRoundGold ?? ShapeFactory.Bevel(), Color.white);
            helpImg.preserveAspect = true;
            helpImg.raycastTarget = true;
            var hrt = helpImg.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.92f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(96, 96);
            hrt.anchoredPosition = new Vector2(0, -252);
            if (ShapeFactory.InfoButton == null) Label(helpImg.transform, "?", 52, new Color(0.24f, 0.09f, 0.01f), new Vector2(0.5f, 0.52f), Strings.NumberFont);
            helpImg.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                Sfx.I?.Click();
                if (_missionBanner != null) _missionBanner.SetActive(!_missionBanner.activeSelf);
            });

            // Floating Combo Praise Callout over center of board
            _praiseText = Label(safe, "", 82, Theme.GoldText, new Vector2(0.5f, 0.56f), Strings.TitleFont);
            _praiseText.gameObject.SetActive(false);

            // Fever Super-Wave Gauge + Weapon Instruction Toast + Bottom 4-Sea-Weapon Tactical Dock
            BuildFeverBar(safe);
            BuildWeaponToast(safe);
            BuildWeaponDock(safe);

            // Skip pill (end bonus)
            _skip = Pill(safe, Strings.T("skip"), () => Skip?.Invoke());
            _skip.SetActive(false);

            BuildPopup(canvasGo.transform);
            RefreshWeapons(SeaWeapon.None);
            SetFeverProgress(0f);
        }

        void BuildMissionBanner(RectTransform safe)
        {
            var bg = Img("MissionBanner", safe, ShapeFactory.PanelOcean ?? ShapeFactory.RoundedRect(), Color.white);
            bg.type = Image.Type.Sliced;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(730, 108);
            rt.anchoredPosition = new Vector2(0, -246);
            _missionBanner = bg.gameObject;

            _missionIcon = Img("MissionIcon", bg.transform, ShapeFactory.ClamArt(), Color.white);
            _missionIcon.preserveAspect = true;
            Place(_missionIcon.rectTransform, new Vector2(0.90f, 0.5f), new Vector2(78, 78));

            _missionText = Label(bg.transform, Strings.T("mission.liquid"), 28, Color.white, new Vector2(0.43f, 0.5f), Strings.BodyFont);
            _missionText.rectTransform.sizeDelta = new Vector2(585, 86);
            _missionText.resizeTextForBestFit = true;
            _missionText.resizeTextMinSize = 20;
            _missionText.resizeTextMaxSize = 30;
            _missionText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void BuildFeverBar(RectTransform safe)
        {
            var track = Img("FeverTrack", safe, ShapeFactory.RoundedRect(), new Color(0.02f, 0.12f, 0.28f, 0.92f));
            track.type = Image.Type.Sliced;
            track.raycastTarget = true;
            var rt = track.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(760, 56);
            rt.anchoredPosition = new Vector2(0, 212);

            _feverFill = Img("FeverFill", track.transform, ShapeFactory.RoundedRect(), new Color(0.15f, 0.88f, 1f, 0.95f));
            _feverFill.type = Image.Type.Filled;
            _feverFill.fillMethod = Image.FillMethod.Horizontal;
            _feverFill.fillAmount = 0f;
            var frt = _feverFill.rectTransform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(6, 5); frt.offsetMax = new Vector2(-6, -5);

            _feverText = Label(track.transform, Strings.T("fever.charge"), 28, Color.white, new Vector2(0.5f, 0.52f), Strings.BodyFont);
            _feverBtn = track.gameObject.AddComponent<Button>();
            _feverBtn.interactable = false;
            _feverBtn.onClick.AddListener(() => { Sfx.I?.Click(); FeverPressed?.Invoke(); });
        }

        void BuildWeaponToast(RectTransform safe)
        {
            var bg = Img("WeaponToast", safe, ShapeFactory.RibbonCoral ?? ShapeFactory.PanelOcean, Color.white);
            bg.type = Image.Type.Sliced;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(820, 96);
            rt.anchoredPosition = new Vector2(0, 274);
            _weaponToast = bg.gameObject;
            _weaponToastText = Label(bg.transform, "", 30, Color.white, new Vector2(0.5f, 0.54f), Strings.BodyFont);
            _weaponToastText.rectTransform.sizeDelta = new Vector2(700, 74);
            _weaponToast.SetActive(false);
        }

        void BuildWeaponDock(RectTransform safe)
        {
            var dock = Img("WeaponDock", safe, ShapeFactory.PanelOcean ?? ShapeFactory.Bevel(), Color.white);
            dock.type = Image.Type.Sliced;
            dock.pixelsPerUnitMultiplier = 1.3f;
            var drt = dock.rectTransform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0f);
            drt.pivot = new Vector2(0.5f, 0f);
            drt.sizeDelta = new Vector2(1040, 168);
            drt.anchoredPosition = new Vector2(0, 24);

            _weaponRings = new Image[DockWeapons.Length];
            _weaponCounts = new Text[DockWeapons.Length];
            _weaponSlots = new RectTransform[DockWeapons.Length];

            const float spacing = 166f;
            float startX = -(DockWeapons.Length - 1) * spacing * 0.5f;
            for (int i = 0; i < DockWeapons.Length; i++)
            {
                SeaWeapon w = DockWeapons[i];
                var slot = new GameObject("SeaWeapon_" + w, typeof(RectTransform)).GetComponent<RectTransform>();
                slot.SetParent(dock.transform, false);
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(136, 136);
                slot.anchoredPosition = new Vector2(startX + i * spacing, 0);
                _weaponSlots[i] = slot;

                var ring = Img("Ring", slot, ShapeFactory.Vfx("cfxr_ring") ?? ShapeFactory.Glow(), new Color(0.45f, 1f, 0.95f, 0.95f));
                Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(180, 180));
                ring.gameObject.SetActive(false);
                _weaponRings[i] = ring;

                var icon3d = DockIcons3D[i] != null ? ShapeFactory.Envato(DockIcons3D[i])
                    : w == SeaWeapon.FishHelper ? ShapeFactory.Tile(2)   // the turtle helper swims in and clears targets
                    : null;
                var icon = Img("Icon", slot, icon3d != null ? (ShapeFactory.BtnRoundTeal ?? ShapeFactory.Bevel())
                    : ShapeFactory.Booster(DockSprites[i]) ?? ShapeFactory.BtnRoundGold ?? ShapeFactory.Bevel(), Color.white);
                icon.preserveAspect = true;
                icon.raycastTarget = true;
                Stretch(icon.rectTransform);
                if (icon3d != null)
                {
                    var art = Img("Art", icon.transform, icon3d, Color.white);
                    art.preserveAspect = true;
                    Place(art.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(104, 104));
                }
                else if (w == SeaWeapon.ExtraMoves)
                    Label(icon.transform, "+" + Tide.Core.GameSession.BoosterMoves, 54, Color.white, new Vector2(0.5f, 0.52f), Strings.NumberFont);

                var badge = Img("Badge", slot, ShapeFactory.RoundedRect(), new Color(0.02f, 0.14f, 0.30f, 0.95f));
                badge.type = Image.Type.Sliced;
                Place(badge.rectTransform, new Vector2(0.84f, 0.14f), new Vector2(68, 44));
                var cnt = Label(badge.transform, "3", 28, Color.white, new Vector2(0.5f, 0.52f), Strings.NumberFont);
                _weaponCounts[i] = cnt;

                var btn = icon.gameObject.AddComponent<Button>();
                btn.targetGraphic = icon;
                btn.onClick.AddListener(() => { Sfx.I?.Click(); WeaponPressed?.Invoke(w); });
            }
        }

        public void SetFeverProgress(float pct)
        {
            if (_feverFill == null) return;
            pct = Mathf.Clamp01(pct);
            _feverFill.fillAmount = pct;
            bool ready = pct >= 0.999f;
            _feverFill.color = ready ? new Color(1f, 0.84f, 0.18f, 1f) : new Color(0.15f, 0.86f, 1f, 0.92f);
            _feverText.text = ready ? Strings.T("fever.ready") : Strings.T("fever.charge") + $" {Mathf.RoundToInt(pct * 100)}%";
            _feverText.color = ready ? new Color(0.20f, 0.07f, 0.01f, 1f) : Color.white;
            _feverBtn.interactable = ready;
        }

        public void ShowPraise(int chain)
        {
            if (_praiseText == null || chain < 2) return;
            if (_praiseCo != null) StopCoroutine(_praiseCo);
            _praiseCo = StartCoroutine(PlayPraise(Strings.T("praise." + Mathf.Min(chain, 4))));
        }

        IEnumerator PlayPraise(string text)
        {
            _praiseText.text = text;
            _praiseText.gameObject.SetActive(true);
            var rt = _praiseText.rectTransform;
            const float dur = 0.95f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = k < 0.2f ? Mathf.Lerp(0.4f, 1.25f, k / 0.2f) : Mathf.Lerp(1.25f, 1f, (k - 0.2f) / 0.8f);
                rt.localScale = Vector3.one * s;
                rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-20f, 90f, k));
                var c = Theme.GoldText; c.a = k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
                _praiseText.color = c;
                yield return null;
            }
            _praiseText.gameObject.SetActive(false);
        }

        public void ShowMissionGuide(string goalKind)
        {
            _currentGoalKind = goalKind;
            if (_missionBanner == null) return;
            bool treasure = goalKind == "treasure";
            bool score = goalKind == "score";
            _missionText.text = Strings.T(treasure ? "mission.treasure" : score ? "mission.score" : "mission.liquid");
            _missionIcon.sprite = treasure ? (ShapeFactory.TreasureIcon ?? ShapeFactory.StarOn) : (ShapeFactory.ClamArt() ?? ShapeFactory.WaterDrop);
            _missionBanner.SetActive(true);
        }

        public void HideMissionGuide()
        {
            if (_missionBanner != null) _missionBanner.SetActive(false);
        }

        public void RefreshWeapons(SeaWeapon armed)
        {
            if (_weaponRings == null) return;
            var save = TideSave.Data;
            for (int i = 0; i < DockWeapons.Length; i++)
            {
                var w = DockWeapons[i];
                int c = save.GetWeapon(w);
                bool active = w == armed;
                _weaponRings[i].gameObject.SetActive(active);
                _weaponSlots[i].localScale = active ? Vector3.one * 1.12f : Vector3.one;
                _weaponCounts[i].text = c > 0 ? c.ToString() : "+" + TideSaveData.WeaponCost(w);
                _weaponCounts[i].color = c > 0 ? Color.white : Theme.GoldText;
            }
            if (_weaponToast != null)
            {
                bool show = armed != SeaWeapon.None;
                _weaponToast.SetActive(show);
                if (show)
                {
                    string key = armed switch
                    {
                        SeaWeapon.CoralHammer => "w.hammer",
                        SeaWeapon.OceanTorpedo => "w.torpedo",
                        SeaWeapon.WhirlpoolBomb => "w.bomb",
                        _ => "w.nova"
                    };
                    _weaponToastText.text = Strings.T(key);
                }
            }
        }

        public void SetGoalKind(string goal)
        {
            bool treasure = goal == "treasure";
            bool score = goal == "score";
            _goalLabel.text = Strings.T(treasure ? "treasure" : score ? "score" : "tide");
            if (treasure && ShapeFactory.TreasureIcon != null)
            {
                _tideIcon.sprite = ShapeFactory.TreasureIcon;
                _tideIcon.color = Color.white;
            }
            else if (score && ShapeFactory.StarOn != null)
            {
                _tideIcon.sprite = ShapeFactory.StarOn;
                _tideIcon.color = Color.white;
            }
            else if (ShapeFactory.WaterDrop != null)
            {
                _tideIcon.sprite = ShapeFactory.WaterDrop;
                _tideIcon.color = Color.white;
            }
            else
            {
                _tideIcon.color = treasure ? Theme.Treasure : Theme.Liquid;
            }
            ShowMissionGuide(goal);
        }

        public void SetLevel(int id) => _level.text = Strings.Show(Strings.Raw("level") + " " + id);
        public void SetMoves(int n, bool low) { _moves.text = n.ToString(); _moves.color = low ? Theme.Danger : Color.white; }
        public void SetGoal(int value, int target, bool done) { _goal.text = (done ? target : value) + "/" + target; _goal.color = done ? Theme.Success : Color.white; }

        public void SetScore(int score)
        {
            _score.text = score.ToString();
            _starBar.fillAmount = Mathf.Clamp01((float)score / _starScores[2]);
            bool richStars = ShapeFactory.StarOn != null;
            for (int i = 0; i < 3; i++)
            {
                bool lit = score >= _starScores[i];
                if (richStars)
                {
                    _stars[i].sprite = lit ? ShapeFactory.StarOn : (ShapeFactory.StarOff ?? ShapeFactory.StarOn);
                    _stars[i].color = Color.white;
                }
                else
                {
                    _stars[i].color = lit ? Theme.StarFill : Theme.Border;
                }
            }
        }

        public void ShowSkip(bool on) => _skip.SetActive(on);

        /// <param name="stars">0..3 to show the result stars (they light up one by one); -1 hides them.</param>
        public void ShowPopup(string title, string body, string primary, Action onPrimary, string secondary = null, Action onSecondary = null, int stars = -1, int coins = -1)
        {
            _popupTitle.text = title;
            _popupBody.text = body;
            _primaryLabel.text = primary;
            _primary.onClick.RemoveAllListeners();
            _primary.onClick.AddListener(() => { Sfx.I?.Click(); HidePopup(); onPrimary?.Invoke(); });
            _secondary.gameObject.SetActive(secondary != null);
            if (secondary != null)
            {
                _secondaryLabel.text = secondary;
                _secondary.onClick.RemoveAllListeners();
                _secondary.onClick.AddListener(() => { Sfx.I?.Click(); HidePopup(); onSecondary?.Invoke(); });
            }
            _popup.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(PopIn(_popup.transform.GetChild(0)));
            for (int i = 0; i < 3; i++) if (_popupStars[i] != null) _popupStars[i].gameObject.SetActive(stars >= 0);
            if (stars >= 0 && _popupStars[0] != null) StartCoroutine(StarsIn(Mathf.Clamp(stars, 0, 3)));
            if (_coinRow != null)
            {
                _coinRow.SetActive(coins >= 0);
                if (coins >= 0)
                {
                    _coinText.text = "+" + (Application.isPlaying ? 0 : coins);
                    if (Application.isPlaying) StartCoroutine(CoinsUp(coins, 0.45f + Mathf.Clamp(stars, 0, 3) * 0.42f));
                }
            }
            if (stars >= 0 && _popupStars[0] != null && !Application.isPlaying)
                for (int i = 0; i < 3; i++) // editor screenshots: no coroutines, show the end state
                {
                    bool lit = i < stars;
                    _popupStars[i].sprite = lit ? ShapeFactory.StarOn : (ShapeFactory.StarOff ?? ShapeFactory.StarOn);
                    _popupStars[i].color = lit || ShapeFactory.StarOff != null ? Color.white : new Color(0.35f, 0.4f, 0.5f, 0.8f);
                    _popupStars[i].rectTransform.localScale = Vector3.one;
                }
        }

        /// <summary>The coin reward runs up from 0 after the stars land, with a ticking chime and a little bounce on the icon.</summary>
        IEnumerator CoinsUp(int total, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            const float dur = 0.8f;
            int shown = 0, ticks = 0;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = 1f - (1f - t / dur) * (1f - t / dur);   // fast at first, settles at the end
                int v = Mathf.RoundToInt(total * k);
                if (v != shown)
                {
                    shown = v;
                    _coinText.text = "+" + v;
                    if (ticks++ % 3 == 0) Sfx.I?.CoinTick(ticks / 3);
                }
                _coinIcon.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Abs(Mathf.Sin(t * 18f)) * (1f - t / dur));
                yield return null;
            }
            _coinText.text = "+" + total;
            _coinIcon.rectTransform.localScale = Vector3.one;
        }

        /// <summary>Win result: all three stars start dim, then the earned ones pop in, each with a higher chime.</summary>
        IEnumerator StarsIn(int earned)
        {
            var off = ShapeFactory.StarOff ?? ShapeFactory.StarOn;
            bool tint = ShapeFactory.StarOff == null;
            for (int i = 0; i < 3; i++)
            {
                _popupStars[i].sprite = off;
                _popupStars[i].color = tint ? new Color(0.35f, 0.4f, 0.5f, 0.8f) : Color.white;
                _popupStars[i].rectTransform.localScale = Vector3.one;
            }
            yield return new WaitForSecondsRealtime(0.4f);
            for (int i = 0; i < earned; i++)
            {
                var img = _popupStars[i];
                img.sprite = ShapeFactory.StarOn;
                img.color = Color.white;
                Sfx.I?.Star(i);
                const float dur = 0.32f;
                for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
                {
                    float k = t / dur;
                    float s = k < 0.6f ? Mathf.Lerp(0.2f, 1.35f, k / 0.6f) : Mathf.Lerp(1.35f, 1f, (k - 0.6f) / 0.4f);
                    img.rectTransform.localScale = Vector3.one * s;
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, (1f - k) * 25f);
                    yield return null;
                }
                img.rectTransform.localScale = Vector3.one;
                img.rectTransform.localRotation = Quaternion.identity;
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }

        IEnumerator PopIn(Transform panel)
        {
            const float dur = 0.38f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = 1f + Mathf.Sin(k * Mathf.PI * 1.25f) * (1f - k) * 0.35f - (1f - k) * (1f - k) * 0.35f;
                panel.localScale = Vector3.one * s;
                yield return null;
            }
            panel.localScale = Vector3.one;
        }

        public void HidePopup() => _popup.SetActive(false);
        public bool PopupOpen => _popup.activeSelf;

        void BuildPopup(Transform root)
        {
            _popup = new GameObject("Popup", typeof(RectTransform), typeof(Image));
            _popup.transform.SetParent(root, false);
            var scrim = _popup.GetComponent<Image>();
            scrim.color = Theme.Scrim;
            Stretch(_popup.GetComponent<RectTransform>());

            var popupSp = ShapeFactory.PanelOceanPopup ?? ShapeFactory.RoundedRect();
            var panel = Img("Panel", _popup.transform, popupSp, ShapeFactory.PanelOceanPopup != null ? Color.white : Theme.SurfaceRaised);
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(920, 860));

            if (ShapeFactory.RibbonCoral != null)
            {
                var rib = Img("Ribbon", panel.transform, ShapeFactory.RibbonCoral, Color.white);
                rib.type = Image.Type.Sliced;
                Place(rib.rectTransform, new Vector2(0.5f, 0.96f), new Vector2(820, 175));
                _popupTitle = Label(rib.transform, "", 64, Color.white, new Vector2(0.5f, 0.56f), Strings.TitleFont);
            }
            else
            {
                _popupTitle = Label(panel.transform, "", 72, Theme.GoldText, new Vector2(0.5f, 0.85f), Strings.TitleFont);
            }

            if (ShapeFactory.StarOn != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = 0.31f + i * 0.19f;
                    float y = i == 1 ? 0.76f : 0.73f;
                    float sz = i == 1 ? 132 : 108;
                    _popupStars[i] = Img("PopStar" + i, panel.transform, ShapeFactory.StarOn, Color.white);
                    _popupStars[i].preserveAspect = true;
                    Place(_popupStars[i].rectTransform, new Vector2(x, y), new Vector2(sz, sz));
                }
            }

            _popupBody = Label(panel.transform, "", 44, Theme.TextMuted, new Vector2(0.5f, 0.56f), Strings.BodyFont);

            // win reward: a coin icon and a count that runs up from 0
            _coinRow = new GameObject("CoinRow", typeof(RectTransform));
            _coinRow.transform.SetParent(panel.transform, false);
            Place((RectTransform)_coinRow.transform, new Vector2(0.5f, 0.47f), new Vector2(420, 100));
            _coinIcon = Img("Coin", _coinRow.transform, ShapeFactory.Coin, Color.white);
            _coinIcon.preserveAspect = true;
            Place(_coinIcon.rectTransform, new Vector2(0.28f, 0.5f), new Vector2(96, 96));
            _coinText = Label(_coinRow.transform, "+0", 64, Theme.GoldText, new Vector2(0.62f, 0.5f), Strings.NumberFont);
            _coinRow.SetActive(false);
            _popupBody.rectTransform.sizeDelta = new Vector2(800, 180);

            (_primary, _primaryLabel) = Button(panel.transform, ShapeFactory.BtnGreen, Theme.Accent, Color.white, new Vector2(0.5f, 0.34f));
            (_secondary, _secondaryLabel) = Button(panel.transform, ShapeFactory.BtnCyan, Theme.Accent2, Color.white, new Vector2(0.5f, 0.15f));
            _popup.SetActive(false);
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            return rt;
        }

        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        static void ApplySafeArea(RectTransform rt)
        {
            var s = Screen.safeArea;
            rt.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
            rt.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
        }

        Transform Card(RectTransform parent, float x0, float x1)
        {
            var sp = ShapeFactory.PanelOcean ?? ShapeFactory.Bevel();
            var img = Img("Card", parent, sp, ShapeFactory.PanelOcean != null ? Color.white : Theme.SurfaceRaised);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.25f;
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(x0, 1f);
            rt.anchorMax = new Vector2(x1, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0, 210);
            rt.anchoredPosition = new Vector2(0, -24);
            return rt;
        }

        Image Bar(Transform card)
        {
            var track = Img("Track", card, ShapeFactory.RoundedRect(), new Color(0.02f, 0.12f, 0.28f, 0.9f));
            track.type = Image.Type.Sliced;
            Place(track.rectTransform, new Vector2(0.5f, 0.50f), new Vector2(280, 28));
            var fill = Img("Fill", track.transform, ShapeFactory.Square(), Theme.StarFill);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            Stretch(fill.rectTransform);
            return fill;
        }

        static Image Img(string name, Transform parent, Sprite sprite, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Text Label(Transform parent, string s, int size, Color c, Vector2 anchor, Font font)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.08f, 0.22f, 0.78f);
            sh.effectDistance = new Vector2(0f, -3f);
            Place(t.rectTransform, anchor, new Vector2(400, size * 1.3f));
            return t;
        }

        (Button, Text) Button(Transform parent, Sprite richSprite, Color bg, Color fg, Vector2 anchor)
        {
            bool rich = richSprite != null;
            var img = Img("Button", parent, rich ? richSprite : ShapeFactory.Bevel(), rich ? Color.white : bg);
            img.type = Image.Type.Sliced;
            if (rich) img.pixelsPerUnitMultiplier = 1.25f;
            img.raycastTarget = true;
            Place(img.rectTransform, anchor, new Vector2(600, 124));
            var b = img.gameObject.AddComponent<Button>();
            var label = Label(img.transform, "", 52, fg, new Vector2(0.5f, 0.52f), Strings.TitleFont);
            return (b, label);
        }

        GameObject Pill(RectTransform parent, string s, Action onClick)
        {
            var sp = ShapeFactory.BtnGold ?? ShapeFactory.Bevel();
            var img = Img("Skip", parent, sp, ShapeFactory.BtnGold != null ? Color.white : Theme.Surface);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.86f, 0.84f);
            rt.sizeDelta = new Vector2(220, 104);
            img.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.I?.Click(); onClick(); });
            Label(img.transform, s, 44, new Color(0.24f, 0.09f, 0.01f, 1f), new Vector2(0.5f, 0.52f), Strings.TitleFont);
            return img.gameObject;
        }
    }
}
