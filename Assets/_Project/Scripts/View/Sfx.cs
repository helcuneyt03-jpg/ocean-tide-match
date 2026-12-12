using System.Collections.Generic;
using UnityEngine;

namespace Tide.View
{
    /// <summary>
    /// Sound effects from Kenney's CC0 packs (Resources/Audio, credited in LICENSES.md). A small pool of 2D sources,
    /// one call per event kind per cascade step so a big clear is one rich sound, not twenty stacked ones.
    /// Matches rise in pitch along a chain of cascades.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        public static Sfx I { get; private set; }
        // Player settings, kept on the device (PlayerPrefs) and changed from the map's settings window
        public static bool SoundOn { get => PlayerPrefs.GetInt("tide.sound", 1) == 1; set { PlayerPrefs.SetInt("tide.sound", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool MusicOn { get => PlayerPrefs.GetInt("tide.music", 1) == 1; set { PlayerPrefs.SetInt("tide.music", value ? 1 : 0); PlayerPrefs.Save(); I?.ApplyMusic(); } }
        public static bool VibrationOn { get => PlayerPrefs.GetInt("tide.vibe", 1) == 1; set { PlayerPrefs.SetInt("tide.vibe", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool Muted { get => !SoundOn; set => SoundOn = !value; }
        float _lastBuzz = -1f;

        readonly List<AudioSource> _src = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        AudioSource _bgm;
        int _next;

        void Awake()
        {
            I = this;
            for (int i = 0; i < 8; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f;
                _src.Add(s);
            }
            if (Application.isPlaying)
            {
                var bgmClip = Resources.Load<AudioClip>("StoreArt/Audio/bgm");
                if (bgmClip != null)
                {
                    _bgm = gameObject.AddComponent<AudioSource>();
                    _bgm.clip = bgmClip;
                    _bgm.loop = true;
                    _bgm.volume = 0.22f;
                    if (MusicOn) _bgm.Play();
                }
            }
        }

        void ApplyMusic()
        {
            if (_bgm == null) return;
            if (MusicOn && !_bgm.isPlaying) _bgm.Play();
            else if (!MusicOn && _bgm.isPlaying) _bgm.Stop();
        }

        /// <summary>A short phone buzz for big moments (combo, treasure, win). Never more than one every 0.3 s.</summary>
        public void Buzz()
        {
            if (!VibrationOn || !Application.isPlaying || Time.unscaledTime - _lastBuzz < 0.3f) return;
            _lastBuzz = Time.unscaledTime;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        AudioClip Clip(string name)
        {
            if (!_clips.TryGetValue(name, out var c)) _clips[name] = c = Resources.Load<AudioClip>("Audio/" + name);
            return c;
        }

        void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var c = Clip(name);
            if (c == null) return;
            var s = _src[_next]; _next = (_next + 1) % _src.Count;
            s.pitch = pitch; s.PlayOneShot(c, volume);
        }

        static readonly string[] Glass = { "glass_002", "glass_003", "glass_005" };
        static readonly string[] Mining = { "impactMining_000", "impactMining_002" };

        public void Select() => Play("select_002", 0.35f, 1.3f);
        public void Swap() => Play("drop_002", 0.7f);
        /// <summary>The tide goes up one notch: a low water drop, a little higher for each row it has risen.</summary>
        public void Tide(int surface) => Play("drop_004", 0.8f, 0.6f + Mathf.Min(surface, 9) * 0.04f);
        public void Reject() => Play("error_004", 0.6f);
        /// <summary>chain: 0 for the first clear of a move, 1, 2... for each cascade after it.</summary>
        public void Match(int chain) => Play(Glass[chain % Glass.Length], 0.9f, 1f + Mathf.Min(chain, 8) * 0.07f);
        public void SpecialMade() => Play("confirmation_003", 0.8f);
        public void SpecialFired() => Play("impactGlass_heavy_000", 0.8f);
        public void Combo() { Buzz(); Play("impactBell_heavy_000", 0.7f); }
        public void Rock() => Play(Mining[Random.Range(0, Mining.Length)], 0.55f, 1.15f);
        public void Treasure() { Buzz(); Play("jingles_PIZZI04", 0.9f); }
        /// <summary>One coin counted on the win screen; the pitch climbs with the count.</summary>
        public void CoinTick(int n) => Play("select_002", 0.25f, 1.2f + Mathf.Min(n, 20) * 0.03f);
        public void Win() { Buzz(); Play("jingles_STEEL07", 0.9f); }
        public void Lose() => Play("jingles_STEEL04", 0.8f);
        public void Click() => Play("select_002", 0.6f);
        /// <summary>A result star lights up: i = 0, 1, 2, each one a step higher.</summary>
        public void Star(int i) => Play("confirmation_003", 0.85f, 1f + i * 0.15f);
    }
}
