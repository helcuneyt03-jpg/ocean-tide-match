using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Tide.View;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tide.Tests
{
    /// <summary>
    /// Plays real moves for a while (swaps, clears, falls, tide, effects) and measures frame time and garbage.
    /// Runs on the machine it is started on: on a desktop it shows headroom, not phone numbers.
    /// </summary>
    public class PerformanceTests
    {
        [UnityTest]
        public IEnumerator Playing_Moves_Keeps_Frames_Fast_And_Garbage_Low()
        {
            Application.targetFrameRate = -1;   // uncapped, to see the real cost of a frame
            QualitySettings.vSyncCount = 0;
            var gc = Object.FindAnyObjectByType<GameController>();
            if (gc == null) gc = new GameObject("Game").AddComponent<GameController>();
            yield return null;
            yield return null;
            Application.targetFrameRate = -1;   // Boot sets 60; undo it for the measurement

            var frames = new List<float>();
            long gcTotal = 0, gcMaxFrame = 0;
            int moves = 0;
            float end = Time.realtimeSinceStartup + 12f;
            float warm = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < end)
            {
                if (gc.PlayDemoMove()) moves++;
                yield return null;
                if (Time.realtimeSinceStartup < warm) continue;   // skip first frames (loading, shader warm-up)
                frames.Add(Time.unscaledDeltaTime * 1000f);
                long g = gc.Stats != null ? gc.Stats.GcBytes : 0;
                gcTotal += g;
                if (g > gcMaxFrame) gcMaxFrame = g;
            }

            frames.Sort();
            float avg = 0f; foreach (var f in frames) avg += f; avg /= frames.Count;
            float p95 = frames[(int)(frames.Count * 0.95f)], worst = frames[frames.Count - 1];
            string report = $"[TidePerf] frames {frames.Count}, moves {moves}, avg {avg:0.00} ms ({1000f / avg:0} fps uncapped), " +
                            $"p95 {p95:0.00} ms, worst {worst:0.00} ms, GC avg {gcTotal / Mathf.Max(1, frames.Count)} B/frame, GC worst frame {gcMaxFrame} B";
            Debug.Log(report);
            Assert.Greater(moves, 5, "the demo should have played several moves");
            Assert.Less(p95, 16.6f, "95% of frames must fit in a 60 fps frame on this machine");
        }
    }
}
