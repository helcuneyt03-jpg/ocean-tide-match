using System.Collections.Generic;
using UnityEngine;

namespace Tide.View
{
    /// <summary>
    /// Light-weight board effects drawn in code: match bursts (sparks + ring), bubbles rising in the tide, and
    /// flickering caustic light on the cells under the water. Pooled sprites, one Update, no allocations per frame.
    /// </summary>
    public sealed class Fx : MonoBehaviour
    {
        sealed class Part
        {
            public SpriteRenderer R;
            public Vector3 Vel;
            public float Age, Life, S0, S1, Spin;
            public Color C;
            public bool Bubble;
        }

        readonly List<Part> _live = new List<Part>();
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        readonly List<SpriteRenderer> _caustics = new List<SpriteRenderer>();
        readonly List<Vector3> _causticHome = new List<Vector3>();
        Transform _root;
        System.Func<float> _surfaceY;
        float _left, _right, _bottom, _nextBubble;

        /// <summary>root: board root. surfaceY: current water top in board space. cells: centres of playable cells.</summary>
        public void Init(Transform root, float left, float right, float bottom, System.Func<float> surfaceY, IEnumerable<Vector3> cells)
        {
            _root = root; _left = left; _right = right; _bottom = bottom; _surfaceY = surfaceY;
            _live.Clear(); _pool.Clear(); _caustics.Clear(); _causticHome.Clear();
            foreach (var c in cells)
            {
                var r = Make(ShapeFactory.Caustics(), -3);
                r.transform.localPosition = c;
                r.transform.localScale = Vector3.one * 1.1f;
                r.color = new Color(0.75f, 1f, 1f, 0f);
                _caustics.Add(r);
                _causticHome.Add(c);
            }
        }

        SpriteRenderer Make(Sprite s, int order)
        {
            var go = new GameObject("Fx", typeof(SpriteRenderer));
            go.transform.SetParent(_root, false);
            var r = go.GetComponent<SpriteRenderer>();
            r.sprite = s; r.sortingOrder = order;
            r.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            return r;
        }

        Part Spawn(Sprite s, int order, Vector3 pos, Vector3 vel, float life, float s0, float s1, Color c, bool bubble = false)
        {
            var r = _pool.Count > 0 ? _pool.Pop() : Make(s, order);
            r.gameObject.SetActive(true);
            r.sprite = s; r.sortingOrder = order;
            r.transform.localPosition = pos;
            r.transform.localScale = Vector3.one * s0;
            r.transform.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
            r.color = c;
            var p = new Part { R = r, Vel = vel, Life = life, S0 = s0, S1 = s1, C = c, Bubble = bubble };
            _live.Add(p);
            return p;
        }

        static readonly Dictionary<string, Sprite> Kenney = new Dictionary<string, Sprite>();

        /// <summary>A white particle image from Kenney's CC0 Particle Pack (Resources/Particles), tinted at draw time.</summary>
        static Sprite K(string name)
        {
            if (Kenney.TryGetValue(name, out var s) && s != null) return s;
            var t = Resources.Load<Texture2D>("Particles/" + name);
            s = t == null ? ShapeFactory.Glow() : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);
            Kenney[name] = s;
            return s;
        }

        /// <summary>A pop where a piece was cleared: Cartoon FX flare, radiant aura ring, spinning star flash and colorful sparks.</summary>
        public void Burst(Vector3 at, Color c)
        {
            if (_root == null) return;
            var bright = Color.Lerp(c, Color.white, 0.35f);
            Spawn(ShapeFactory.Glow(), 14, at, Vector3.zero, 0.32f, 0.75f, 2.0f, new Color(bright.r, bright.g, bright.b, 0.92f));
            var ring = Spawn(ShapeFactory.Vfx("cfxr_aura_rays") ?? K("circle_05"), 15, at, Vector3.zero, 0.32f, 0.6f, 1.85f, new Color(bright.r, bright.g, bright.b, 0.95f));
            ring.Spin = (Random.value < 0.5f ? -1f : 1f) * 140f;
            Spawn(ShapeFactory.Vfx("cfxr_flare") ?? K("star_06"), 17, at, Vector3.zero, 0.26f, 1.4f, 0.3f, new Color(1f, 1f, 1f, 0.98f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f + Random.value * 0.5f;
                var v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (2.4f + Random.value * 1.9f);
                var sp = i % 2 == 0 ? (ShapeFactory.Vfx("cfxr_spark") ?? K("spark_03")) : (ShapeFactory.Vfx("cfxr_bubble") ?? ShapeFactory.Bubble());
                var p = Spawn(sp, 16, at, v, 0.42f + Random.value * 0.16f, 0.42f, 0.08f, i % 3 == 0 ? Color.white : bright);
                p.Spin = Random.Range(-360f, 360f);
            }
        }

        /// <summary>Gentle periodic pearl sparkle glint across random sea tiles.</summary>
        public void Glint(Vector3 at, Color c)
        {
            if (_root == null) return;
            Spawn(ShapeFactory.Vfx("cfxr_flare") ?? K("star_06"), 16, at + new Vector3(-0.18f, 0.2f, 0f),
                Vector3.zero, 0.34f, 0.72f, 0.15f, Color.Lerp(c, Color.white, 0.78f));
        }

        /// <summary>The tide reaches a new row: a burst of bubbles and spray all along the new surface line.</summary>
        public void Splash(float y)
        {
            if (_root == null) return;
            for (float x = _left; x <= _right; x += 0.35f)
            {
                var v = new Vector3(Random.Range(-0.6f, 0.6f), 1.5f + Random.value * 1.5f, 0f);
                Spawn(K("circle_05"), 16, new Vector3(x, y, 0f), v, 0.45f + Random.value * 0.2f, 0.18f, 0.32f, new Color(0.85f, 1f, 1f, 0.85f));
                if (Random.value < 0.5f) Spawn(ShapeFactory.Glow(), 15, new Vector3(x, y, 0f), v * 0.5f, 0.35f, 0.4f, 0.1f, new Color(0.7f, 1f, 1f, 0.8f));
            }
        }

        /// <summary>A big flash for a special going off or a treasure coming up: a swirl and a ray of light.</summary>
        public void Flash(Vector3 at, Color c, float size = 1f)
        {
            if (_root == null) return;
            var tw = Spawn(K("twirl_02"), 18, at, Vector3.zero, 0.45f, 0.6f * size, 2.2f * size, new Color(c.r, c.g, c.b, 0.9f));
            tw.Spin = 300f;
            Spawn(K("light_02"), 13, at, Vector3.zero, 0.5f, 1.2f * size, 2.6f * size, new Color(1f, 1f, 1f, 0.7f));
        }

        void Update() => Tick(Time.deltaTime, Time.time);

        /// <summary>Editor screenshots: advance the effects by a fixed time without play mode.</summary>
        public void Simulate(float seconds) { for (float s = 0f; s < seconds; s += 0.02f) Tick(0.02f, s); }

        void Tick(float dt, float t)
        {
            if (_root == null) return;
            float top = _surfaceY();

            // Bubbles rise from the sea bed while there is water.
            if (top > _bottom + 0.3f && t >= _nextBubble)
            {
                _nextBubble = t + 0.12f + Random.value * 0.2f;
                var pos = new Vector3(Random.Range(_left, _right), _bottom + 0.1f, 0f);
                float s = 0.12f + Random.value * 0.16f;
                Spawn(ShapeFactory.Bubble(), 12, pos, new Vector3(0f, 0.9f + Random.value * 0.7f, 0f), 99f, s, s, new Color(0.85f, 1f, 1f, 0.75f), true);
            }

            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += dt;
                var tr = p.R.transform;
                var pos = tr.localPosition + p.Vel * dt;
                if (p.Bubble)
                {
                    pos.x += Mathf.Sin(t * 3f + p.S0 * 40f) * 0.25f * dt;
                    tr.localPosition = pos;
                    if (pos.y < top - 0.05f) continue;
                    p.Age = p.Life = 1f;   // reached the surface: pop
                }
                else
                {
                    p.Vel *= 1f - 4f * dt;
                    tr.localPosition = pos;
                    if (p.Spin != 0f) tr.Rotate(0f, 0f, p.Spin * dt);
                    float k = Mathf.Clamp01(p.Age / p.Life);
                    tr.localScale = Vector3.one * Mathf.Lerp(p.S0, p.S1, 1f - (1f - k) * (1f - k));
                    var c = p.C; c.a *= 1f - k * k;
                    p.R.color = c;
                }
                if (p.Age >= p.Life)
                {
                    p.R.gameObject.SetActive(false);
                    _pool.Push(p.R);
                    _live.RemoveAt(i);
                }
            }

            // Caustic light flickers on the cells under the water.
            for (int i = 0; i < _caustics.Count; i++)
            {
                var home = _causticHome[i];
                var r = _caustics[i];
                bool under = home.y < top - 0.45f;
                float a = under ? 0.28f + 0.2f * Mathf.Sin(t * 1.7f + home.x * 1.3f + home.y * 0.9f) : 0f;
                r.color = new Color(0.75f, 1f, 1f, a);
                r.transform.localPosition = home + new Vector3(Mathf.Sin(t * 0.8f + home.y) * 0.12f, Mathf.Cos(t * 0.6f + home.x) * 0.08f, 0f);
            }
        }

        /// <summary>Editor screenshots: run the effects for a moment of fake time so bubbles and light show.</summary>
        public void Prewarm(float seconds)
        {
            for (float s = 0f; s < seconds; s += 0.05f)
            {
                float top = _surfaceY();
                if (top > _bottom + 0.3f && Random.value < 0.35f)
                {
                    var pos = new Vector3(Random.Range(_left, _right), Random.Range(_bottom + 0.1f, top - 0.1f), 0f);
                    float sz = 0.12f + Random.value * 0.16f;
                    Spawn(ShapeFactory.Bubble(), 12, pos, new Vector3(0f, 1.2f, 0f), 99f, sz, sz, new Color(0.85f, 1f, 1f, 0.75f), true);
                }
            }
            for (int i = 0; i < _caustics.Count; i++)
                _caustics[i].color = new Color(0.75f, 1f, 1f, _causticHome[i].y < _surfaceY() - 0.45f ? 0.35f : 0f);
        }
    }
}
