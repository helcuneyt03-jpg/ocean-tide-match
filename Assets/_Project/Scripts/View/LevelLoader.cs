using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Tide.Core;
using UnityEngine;

namespace Tide.View
{
    /// <summary>Reads Resources/Levels/level_NNNN.json into a LevelDef. Format: replica/architecture.md, "Level file".</summary>
    public static class LevelLoader
    {
        [Serializable] class CellDto { public int x, y; public string[] layers; }
        [Serializable] class LiquidDto { public int start, risePerSource = 2, target; }
        [Serializable] class TreasureDto { public string kind = "pot"; public int x, y, w = 1, h = 1; }
        [Serializable]
        class LevelDto
        {
            public int id, w, h, moves, colors = 5, seed = 1, region = 1, difficulty = 1;
            public string[] mask;
            public CellDto[] cells;
            public LiquidDto liquid;
            public TreasureDto[] treasures;
            public string goal = "liquid";
            public int[] stars;
        }

        /// <summary>
        /// Levels 1..1050 are shipped files. After that a level is built from its number by the same seeded
        /// generator (same number = same level, tuned by the bot), so the levels never run out.
        /// </summary>
        public static LevelDef Load(int id)
        {
            if (id < 1) throw new ArgumentException("no level " + id);
            var asset = Resources.Load<TextAsset>("Levels/level_" + id.ToString("0000"));
            if (asset != null) return Parse(asset.text);
            return Generated(id).Result ?? Fallback(id);
        }

        public static bool Exists(int id) => id >= 1;

        /// <summary>Starts building a generated level on a worker thread, so it is ready when the player taps it.</summary>
        public static void Prefetch(int id)
        {
            if (id > LevelGenerator.Total && Exists(id)) Generated(id);
        }

        static readonly Dictionary<int, Task<LevelDef>> _built = new Dictionary<int, Task<LevelDef>>();

        static Task<LevelDef> Generated(int id)
        {
            lock (_built)
            {
                if (_built.TryGetValue(id, out var t) && !t.IsFaulted) return t;
                if (_built.Count > 8) _built.Clear();   // only a few are ever needed at once
                t = Task.Run(() => Build(id));   // a failed build returns null and Load falls back
                _built[id] = t;
                return t;
            }
        }

        // runs on a worker thread: pure Tide.Core code only, no Unity calls
        static LevelDef Build(int id) => LevelGenerator.Generate(id, 8)?.Level;

        /// <summary>Main thread. Never leaves a hole: a shipped level of the same place in its ten, renumbered.</summary>
        static LevelDef Fallback(int id)
        {
            var asset = Resources.Load<TextAsset>("Levels/level_" + (LevelGenerator.Total - 9 + (id - 1) % 10).ToString("0000"));
            var l = Parse(asset.text);
            l.Id = id;
            return l;
        }

        public static LevelDef Parse(string json)
        {
            var d = JsonUtility.FromJson<LevelDto>(json);
            var l = new LevelDef
            {
                Id = d.id, W = d.w, H = d.h, Moves = d.moves, Colors = d.colors, Seed = d.seed,
                Region = d.region < 1 ? 1 : d.region, Difficulty = d.difficulty < 1 ? 1 : d.difficulty,
                Mask = d.mask != null && d.mask.Length > 0 ? d.mask : null,
                Goal = string.IsNullOrEmpty(d.goal) ? "liquid" : d.goal,
                Stars = d.stars != null && d.stars.Length == 3 ? d.stars : new[] { 1000, 2000, 3000 },
                Cells = new List<LevelDef.CellDef>(),
            };
            if (d.cells != null)
                foreach (var c in d.cells) l.Cells.Add(new LevelDef.CellDef { X = c.x, Y = c.y, Layers = c.layers ?? new string[0] });
            if (d.treasures != null)
                foreach (var t in d.treasures)
                    l.Treasures.Add(new LevelDef.TreasureDef { Kind = t.kind, X = t.x, Y = t.y, W = Math.Max(1, t.w), H = Math.Max(1, t.h) });
            if (d.liquid != null && d.liquid.target > 0)
                l.Liquid = new LevelDef.LiquidDef { Start = d.liquid.start, RisePerSource = d.liquid.risePerSource, Target = d.liquid.target };
            return l;
        }
    }
}
