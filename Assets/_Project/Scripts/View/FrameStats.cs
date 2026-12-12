using Unity.Profiling;
using UnityEngine;

namespace Tide.View
{
    /// <summary>
    /// Frame meter: average and worst frame time over the last 2 seconds, and garbage allocated per frame.
    /// Shown in the corner in development builds, or when PlayerPrefs "tide.fps" is 1. Costs nothing when hidden.
    /// </summary>
    public sealed class FrameStats : MonoBehaviour
    {
        const int Window = 120;
        readonly float[] _ms = new float[Window];
        int _count, _next;
        ProfilerRecorder _gc;
        bool _show;
        string _text = "";
        float _nextText;

        public float AvgMs { get; private set; }
        public float WorstMs { get; private set; }
        /// <summary>Bytes of managed garbage made in the last frame (0 if the recorder is unavailable).</summary>
        public long GcBytes { get; private set; }

        void OnEnable()
        {
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _show = Debug.isDebugBuild || PlayerPrefs.GetInt("tide.fps", 0) == 1;
        }

        void OnDisable() => _gc.Dispose();

        /// <summary>Starts a fresh measurement window.</summary>
        public void ResetWindow() { _count = 0; _next = 0; }

        void Update()
        {
            _ms[_next] = Time.unscaledDeltaTime * 1000f;
            _next = (_next + 1) % Window;
            if (_count < Window) _count++;
            float sum = 0f, worst = 0f;
            for (int i = 0; i < _count; i++) { sum += _ms[i]; if (_ms[i] > worst) worst = _ms[i]; }
            AvgMs = sum / _count;
            WorstMs = worst;
            GcBytes = _gc.Valid ? _gc.LastValue : 0;
            if (_show && Time.unscaledTime >= _nextText)
            {
                _nextText = Time.unscaledTime + 0.5f;
                _text = $"{1000f / Mathf.Max(0.01f, AvgMs):0} fps   worst {WorstMs:0.0} ms   GC {GcBytes} B";
            }
        }

        void OnGUI()
        {
            if (!_show) return;
            GUI.Label(new Rect(12, 12, 520, 40), _text);
        }
    }
}
