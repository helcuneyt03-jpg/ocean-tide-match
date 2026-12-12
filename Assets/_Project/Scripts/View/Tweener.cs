using System.Collections.Generic;
using UnityEngine;

namespace Tide.View
{
    /// <summary>Tiny tween runner for the slice (DOTween from BOUNCY replaces it in milestone 2). Skip() jumps every tween to its end.</summary>
    public sealed class Tweener : MonoBehaviour
    {
        enum Kind { Move, Scale, Height }
        enum Ease { Out, In, InOut, Fall, Squash, PopOut }

        sealed class T
        {
            public Transform Tr; public Kind Kind; public Ease Ease;
            public Vector3 From, To; public float Start, Dur;
        }

        readonly List<T> _list = new List<T>();
        public bool Busy => _list.Count > 0;

        public float Move(Transform tr, Vector3 to, float dur, bool fall = false) =>
            Add(tr, Kind.Move, tr.localPosition, to, dur, fall ? Ease.Fall : Ease.Out);

        public float Scale(Transform tr, Vector3 to, float dur) => Add(tr, Kind.Scale, tr.localScale, to, dur, Ease.In);

        /// <summary>Clear a piece: a quick swell (+15%) then a shrink to nothing. Reads snappier than a plain shrink.</summary>
        public float PopOut(Transform tr, float dur) => Add(tr, Kind.Scale, tr.localScale, Vector3.zero, dur, Ease.PopOut);

        /// <summary>Landing squash after a fall: wider and flatter for a moment, then back to the same scale.</summary>
        const float SquashTime = 0.13f, SquashAmount = 0.14f;

        /// <summary>Animates localScale.y and keeps the bottom edge fixed (pivot at centre): for the tide band.</summary>
        public float Height(Transform tr, float to, float dur) =>
            Add(tr, Kind.Height, tr.localScale, new Vector3(tr.localScale.x, to, 1f), dur, Ease.InOut);

        float Add(Transform tr, Kind k, Vector3 from, Vector3 to, float dur, Ease e)
        {
            for (int i = _list.Count - 1; i >= 0; i--)   // no lambda: no garbage per tween
                if (_list[i].Tr == tr && _list[i].Kind == k) _list.RemoveAt(i);
            _list.Add(new T { Tr = tr, Kind = k, From = from, To = to, Start = Time.time, Dur = Mathf.Max(0.001f, dur), Ease = e });
            return dur;
        }

        public void Skip()
        {
            foreach (var t in _list) if (t.Tr != null) Apply(t, 1f);
            _list.Clear();
        }

        void Update()
        {
            for (int i = _list.Count - 1; i >= 0; i--)
            {
                var t = _list[i];
                if (t.Tr == null) { _list.RemoveAt(i); continue; }
                float k = Mathf.Clamp01((Time.time - t.Start) / t.Dur);
                Apply(t, k);
                if (k >= 1f)
                {
                    _list.RemoveAt(i);
                    if (t.Ease == Ease.Fall)   // landed: squash once
                        _list.Add(new T { Tr = t.Tr, Kind = Kind.Scale, From = t.Tr.localScale, To = t.Tr.localScale, Start = Time.time, Dur = SquashTime, Ease = Ease.Squash });
                }
            }
        }

        static void Apply(T t, float k)
        {
            float e = t.Ease switch
            {
                Ease.In => k * k,
                Ease.InOut => k * k * (3f - 2f * k),
                Ease.Fall => k * k,                                     // gravity: speeds up until it lands
                Ease.PopOut => k < 0.3f ? -0.15f * Mathf.Sin(k / 0.3f * Mathf.PI * 0.5f) : -0.15f + 1.15f * ((k - 0.3f) / 0.7f) * ((k - 0.3f) / 0.7f),
                Ease.Squash => Mathf.Sin(k * Mathf.PI) * (1f - 0.5f * k),
                _ => 1f - (1f - k) * (1f - k),
            };
            if (t.Ease == Ease.Squash)
            {
                float a = SquashAmount * e;
                t.Tr.localScale = new Vector3(t.From.x * (1f + a), t.From.y * (1f - a), t.From.z);
                return;
            }
            var v = Vector3.LerpUnclamped(t.From, t.To, e);
            switch (t.Kind)
            {
                case Kind.Move: t.Tr.localPosition = v; break;
                case Kind.Scale: t.Tr.localScale = v; break;
                case Kind.Height:
                    var p = t.Tr.localPosition;
                    float bottom = p.y - t.Tr.localScale.y / 2f;
                    t.Tr.localScale = new Vector3(v.x, Mathf.Max(0f, v.y), 1f);
                    t.Tr.localPosition = new Vector3(p.x, bottom + t.Tr.localScale.y / 2f, p.z);
                    break;
            }
        }
    }
}
