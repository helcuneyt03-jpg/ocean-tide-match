using System;
using System.Collections.Generic;
using System.Linq;

namespace Tide.Core
{
    /// <summary>
    /// Seeded level generator. Same id = same level. Levels 3..30 follow a hand-written plan (which mechanic each one
    /// teaches); later levels mix mechanics on a difficulty curve with a breather pattern and a harder 10th level in
    /// every ten. Every candidate is then tuned by playing it with <see cref="Bot"/>: moves (or the score target) are
    /// set from how the bot actually did, and a level that the bot cannot win often enough is rebuilt easier.
    /// </summary>
    public static class LevelGenerator
    {
        public const int W = 8, H = 9;
        public const int PerRegion = 150;
        public const int Regions = 7;
        public const int Total = PerRegion * Regions; // 1050

        public static readonly string[] RegionKeys =
            { "coral_bay", "sunken_ship", "crystal_caves", "jellyfish_lagoon", "deep_ocean", "volcanic_reef", "frozen_abyss" };

        /// <summary>1..7. Past level 1050 the seven regions come round again.</summary>
        public static int RegionOf(int id) => Math.Max(0, id - 1) / PerRegion % Regions + 1;

        /// <summary>
        /// 1..10. Rises across the whole game and inside each region (a new region starts a little easier than the
        /// end of the last), with a saw tooth inside each ten: levels 1-2 of a ten are breathers, level 10 is a peak.
        /// </summary>
        public static int DifficultyOf(int id)
        {
            if (id <= 5) return 1;
            if (id <= 30) return Math.Min(4, 1 + (id - 1) / 8);
            double game = Math.Min(1.0, (id - 1) / (double)(Total - 1));   // past 1050 the curve stays at its top, with the same saw tooth
            double region = ((id - 1) % PerRegion) / (double)PerRegion;
            int inTen = (id - 1) % 10;
            double saw = inTen == 9 ? 1.6 : inTen <= 1 ? -1.2 : (inTen - 5) * 0.2;
            double d = 2.6 + game * 4.2 + region * 1.8 + saw;
            return Math.Max(1, Math.Min(10, (int)Math.Round(d)));
        }

        /// <summary>Share of bot games that should be won at the tuned moves, by difficulty.</summary>
        public static double TargetWinRate(int difficulty) => 0.88 - (difficulty - 1) * 0.07;

        public const int MinMoves = 10, MaxMoves = 40;

        // Board outlines. Row 0 is the top line. '#' playable, '.' hole.
        static readonly string[][] Masks =
        {
            new[] { "########", "########", "########", "########", "########", "########", "########", "########", "########" },
            new[] { "########", "########", "########", "########", "########", "########", "########", "########", ".######." },
            new[] { ".######.", "########", "########", "########", "########", "########", "########", "########", "########" },
            new[] { ".######.", "########", "########", "########", "########", "########", "########", "########", ".######." },
            new[] { "..####..", ".######.", "########", "########", "########", "########", "########", ".######.", "..####.." },
            new[] { "########", "########", "########", "###..###", "###..###", "########", "########", "########", "########" },
            new[] { "########", "########", "########", "########", ".######.", "########", "########", "########", "########" },
            new[] { "###..###", "###..###", "########", "########", "########", "########", "########", "########", "########" },
            new[] { "########", "########", "########", ".######.", ".######.", ".######.", "########", "########", "########" },
            new[] { ".######.", "########", "########", "########", "###..###", "########", "########", "########", ".######." },
            new[] { "##.##.##", "########", "########", "########", "########", "########", "########", "########", "########" },
            new[] { "########", "########", "#.####.#", "########", "########", "########", "#.####.#", "########", "########" },
        };

        /// <summary>What a level asks for, before it is laid out and tuned.</summary>
        public sealed class Spec
        {
            public string Goal = "liquid";
            public int Colors = 5, Mask, Clams = 3, SpareClams = 1, LiquidStart = 1, LiquidTarget = 7;
            public int Rocks, RockLayers = 1, Treasures, MaxTreasureSize = 1;
            public int ScoreMoves = 20;
            public int ClamRowLow = 1, ClamRowHigh = 4;
        }

        // Levels 3..30: what each one teaches. (goal, colours, mask, clams, spare, target, rocks, layers, treasures, size)
        static readonly (string g, int c, int m, int cl, int sp, int tg, int r, int ly, int tr, int sz)[] Plan =
        {
            /* 3 */ ("score", 4, 0, 0, 0, 0, 0, 1, 0, 1),
            /* 4 */ ("score", 4, 1, 0, 0, 0, 0, 1, 0, 1),
            /* 5 */ ("liquid", 4, 0, 2, 2, 5, 0, 1, 0, 1),
            /* 6 */ ("liquid", 4, 1, 2, 2, 5, 0, 1, 0, 1),
            /* 7 */ ("liquid", 4, 0, 3, 1, 7, 0, 1, 0, 1),
            /* 8 */ ("liquid", 5, 3, 3, 1, 7, 0, 1, 0, 1),
            /* 9 */ ("liquid", 5, 2, 3, 2, 7, 0, 1, 0, 1),
            /* 10 */ ("liquid", 5, 4, 4, 0, 9, 0, 1, 0, 1),
            /* 11 */ ("score", 5, 0, 1, 1, 3, 0, 1, 0, 1),
            /* 12 */ ("score", 5, 5, 1, 1, 3, 0, 1, 0, 1),
            /* 13 */ ("score", 5, 6, 2, 1, 5, 0, 1, 0, 1),
            /* 14 */ ("liquid", 5, 7, 3, 1, 7, 0, 1, 0, 1),
            /* 15 */ ("score", 5, 8, 2, 0, 5, 0, 1, 0, 1),
            /* 16 */ ("treasure", 5, 0, 1, 0, 3, 1, 1, 1, 1),
            /* 17 */ ("treasure", 5, 1, 1, 0, 3, 2, 1, 2, 1),
            /* 18 */ ("treasure", 5, 3, 2, 0, 5, 3, 1, 2, 2),
            /* 19 */ ("treasure", 5, 0, 2, 0, 5, 2, 1, 1, 3),
            /* 20 */ ("treasure", 5, 9, 2, 0, 5, 4, 1, 3, 2),
            /* 21 */ ("liquid", 5, 2, 3, 1, 7, 3, 1, 0, 1),
            /* 22 */ ("treasure", 5, 10, 2, 0, 5, 4, 2, 2, 2),
            /* 23 */ ("liquid", 5, 11, 3, 1, 7, 4, 1, 0, 1),
            /* 24 */ ("treasure", 5, 4, 2, 0, 5, 2, 2, 2, 3),
            /* 25 */ ("score", 5, 5, 2, 0, 5, 6, 1, 0, 1),
            /* 26 */ ("treasure", 5, 0, 2, 0, 5, 5, 2, 3, 2),
            /* 27 */ ("liquid", 5, 8, 4, 0, 9, 4, 2, 0, 1),
            /* 28 */ ("treasure", 5, 6, 3, 0, 7, 4, 2, 3, 3),
            /* 29 */ ("liquid", 5, 9, 4, 0, 9, 6, 2, 0, 1),
            /* 30 */ ("treasure", 5, 3, 3, 0, 7, 6, 2, 4, 3),
        };

        public static Spec SpecFor(int id, int attempt)
        {
            var rng = new Rng(id * 7919 + attempt * 104729 + 17);
            int d = Math.Max(1, DifficultyOf(id) - attempt); // each failed attempt makes the level a step easier
            Spec s;
            if (attempt >= 5)
            {
                // Last resort, so no id is ever missing: an open board and a short, plain tide.
                s = new Spec { Goal = "liquid", Colors = 5, Mask = 0, Clams = 3, SpareClams = 1, LiquidTarget = 7 };
            }
            else if (id >= 3 && id <= 30)
            {
                var p = Plan[id - 3];
                s = new Spec { Goal = p.g, Colors = p.c, Mask = p.m, Clams = p.cl, SpareClams = p.sp + attempt, LiquidTarget = p.tg,
                               Rocks = Math.Max(0, p.r - attempt), RockLayers = Math.Max(1, p.ly - (attempt > 1 ? 1 : 0)),
                               Treasures = Math.Max(Math.Min(1, p.tr), p.tr - attempt / 2), MaxTreasureSize = Math.Max(1, p.sz - attempt / 2) };
            }
            else
            {
                // The goal, colours and outline belong to the level id, so a retry keeps them and only gets easier.
                var fixedRng = new Rng(id * 7919 + 17);
                s = new Spec();
                int roll = fixedRng.Next(100);
                s.Goal = roll < 40 ? "liquid" : roll < 80 ? "treasure" : "score";
                s.Colors = d >= 8 && id > 300 && fixedRng.Next(3) == 0 ? 6 : d <= 2 && id < 60 ? 4 : 5;
                s.Mask = fixedRng.Next(Masks.Length);
                int maxLayers = id < 60 ? 2 : 3;
                s.RockLayers = Math.Max(1, Math.Min(maxLayers, 1 + d / 3 + (rng.Next(3) == 0 ? 1 : 0)) - attempt / 2);
                s.Rocks = Math.Max(0, Math.Min(12, d / 2 + rng.Next(3)) - attempt * 2);
                if (s.Goal == "liquid")
                {
                    // Harder tide levels: the water starts lower, the clams sit higher, no spare clams.
                    s.LiquidStart = d >= 6 ? 0 : 1;
                    s.LiquidTarget = Math.Min(H, 5 + d / 2 + rng.Next(2));
                    s.Clams = (s.LiquidTarget - s.LiquidStart + 1) / 2;
                    s.SpareClams = (d <= 2 ? 1 : 0) + attempt;
                    s.ClamRowLow = d >= 5 ? 2 : 1;
                    s.ClamRowHigh = d >= 7 ? 6 : d >= 4 ? 5 : 4;
                }
                else
                {
                    s.Clams = 1 + rng.Next(3);
                    s.SpareClams = 0;
                    s.LiquidTarget = Math.Min(H, 1 + 2 * s.Clams);
                }
                if (s.Goal == "treasure")
                {
                    s.Treasures = Math.Max(1, Math.Min(5, 2 + d / 3 + rng.Next(2)) - attempt);
                    s.MaxTreasureSize = Math.Max(1, (d <= 2 ? 1 : d <= 5 ? 2 : 3) - attempt / 2);
                }
            }
            s.ScoreMoves = 16 + Math.Min(14, d + rng.Next(5));
            return s;
        }

        /// <summary>Lays a spec out on the board. Moves and stars are placeholders here; Tune sets them.</summary>
        public static LevelDef Build(int id, Spec s, int attempt)
        {
            var rng = new Rng(id * 31337 + attempt * 7 + 3);
            var l = new LevelDef
            {
                Id = id, W = W, H = H, Colors = s.Colors, Seed = id * 7919 + 13, Mask = Masks[s.Mask],
                Region = RegionOf(id), Difficulty = DifficultyOf(id), Goal = s.Goal, Moves = 30, Stars = new[] { 1, 2, 3 },
            };
            var used = new HashSet<P>();
            bool Free(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && l.Playable(x, y) && !used.Contains(new P(x, y));
            var layers = new Dictionary<P, List<string>>();
            void Layer(P p, string v) { if (!layers.TryGetValue(p, out var list)) layers[p] = list = new List<string>(); list.Add(v); }

            // Treasure first (largest pieces first), low-to-mid rows, then rock over every treasure cell.
            var sizes = new List<(int w, int h, string kind)>();
            for (int i = 0; i < s.Treasures; i++)
            {
                int k = rng.Next(s.MaxTreasureSize);
                sizes.Add(k == 0 ? (1, 1, "pot") : k == 1 ? (rng.Next(2) == 0 ? (2, 1, "chest") : (1, 2, "chest")) : (2, 2, "bigchest"));
            }
            foreach (var (tw, th, kind) in sizes.OrderByDescending(t => t.w * t.h))
            {
                for (int tries = 0; tries < 60; tries++)
                {
                    int x = rng.Next(W - tw + 1), y = 1 + rng.Next(Math.Max(1, 6 - th));
                    bool ok = true;
                    for (int dx = 0; dx < tw && ok; dx++) for (int dy = 0; dy < th && ok; dy++) ok = Free(x + dx, y + dy);
                    if (!ok) continue;
                    l.Treasures.Add(new LevelDef.TreasureDef { Kind = kind, X = x, Y = y, W = tw, H = th });
                    for (int dx = 0; dx < tw; dx++) for (int dy = 0; dy < th; dy++)
                    {
                        var p = new P(x + dx, y + dy);
                        used.Add(p);
                        Layer(p, "block" + s.RockLayers);
                    }
                    break;
                }
            }

            // Loose rock, rows 2..7, away from the treasure.
            for (int i = 0, tries = 0; i < s.Rocks && tries < 200; tries++)
            {
                int x = rng.Next(W), y = 2 + rng.Next(6);
                if (!Free(x, y)) continue;
                var p = new P(x, y);
                used.Add(p);
                Layer(p, "block" + Math.Max(1, s.RockLayers - rng.Next(2)));
                i++;
            }

            // Giant clams, rows 1..4, spread across columns.
            int clams = s.Clams + s.SpareClams;
            for (int i = 0, tries = 0; i < clams && tries < 300; tries++)
            {
                int x = rng.Next(W), y = s.ClamRowLow + rng.Next(s.ClamRowHigh - s.ClamRowLow + 1);
                if (!Free(x, y) || used.Any(q => layers.TryGetValue(q, out var ls) && ls.Contains("source") && Math.Abs(q.X - x) + Math.Abs(q.Y - y) < 2)) continue;
                var p = new P(x, y);
                used.Add(p);
                Layer(p, "source");
                i++;
            }
            int placedClams = layers.Values.Count(v => v.Contains("source"));

            foreach (var kv in layers.OrderBy(k => k.Key.Y).ThenBy(k => k.Key.X))
                l.Cells.Add(new LevelDef.CellDef { X = kv.Key.X, Y = kv.Key.Y, Layers = kv.Value.ToArray() });

            if (placedClams > 0 || s.Goal == "liquid")
            {
                int target = s.Goal == "liquid" ? Math.Min(s.LiquidTarget, s.LiquidStart + 2 * placedClams) : Math.Min(H, s.LiquidStart + 2 * Math.Max(1, placedClams));
                if (target <= s.LiquidStart) target = s.LiquidStart + 1;
                l.Liquid = new LevelDef.LiquidDef { Start = s.LiquidStart, RisePerSource = 2, Target = target };
            }
            return l;
        }

        public sealed class Result
        {
            public LevelDef Level;
            public int Attempts;
            /// <summary>Bot wins at the shipped moves, on seeds the tuning never saw.</summary>
            public int Wins, Games;
            public double WinRate => Games == 0 ? 0 : Wins / (double)Games;
        }

        /// <summary>
        /// Builds and tunes level id. Calibration games use seeds 1..n; the check games use seeds n+1..2n, so the
        /// reported win rate is measured on games the tuning did not see.
        /// </summary>
        public static Result Generate(int id, int n = 16, double minWinRate = 0.2)
        {
            Result best = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                var spec = SpecFor(id, attempt);
                var l = Build(id, spec, attempt);
                if (l.Validate().Count > 0) continue;
                if (!Tune(l, spec, n)) continue;
                var r = new Result { Level = l, Attempts = attempt + 1, Games = n };
                var scores = new List<int>();
                for (int seed = n + 1; seed <= 2 * n; seed++)
                {
                    var s = new GameSession(With(l, seed, l.Moves));
                    Bot.Play(s, l.Moves + 5);
                    if (s.State == SessionState.Won) { r.Wins++; scores.Add(s.Score); }
                }
                SetStars(l, scores);
                if (best == null || r.WinRate > best.WinRate) best = r;
                if (r.WinRate >= minWinRate) return r;
            }
            return best;
        }

        static bool Tune(LevelDef l, Spec spec, int n)
        {
            double p = TargetWinRate(l.Difficulty);
            if (l.Goal == "score")
            {
                // Play a fixed number of moves with an unreachable target, then set the target so a share p would win.
                l.Moves = spec.ScoreMoves;
                var finals = new List<int>();
                for (int seed = 1; seed <= n; seed++)
                {
                    var probe = With(l, seed, l.Moves);
                    probe.Stars = new[] { 10000000, 10000001, 10000002 };
                    var s = new GameSession(probe);
                    Bot.Play(s, l.Moves + 5);
                    finals.Add(s.Score);
                }
                finals.Sort();
                int at = Math.Max(0, Math.Min(n - 1, (int)Math.Floor((1 - p) * n)));
                int target = finals[at] / 100 * 100;
                if (target < 600) return false;
                l.Stars = new[] { target, target + 1, target + 2 };
                return true;
            }

            // Tide and treasure: give plenty of moves, record when each game is won, ship the moves at the p share.
            const int Plenty = 60;
            var wonAt = new List<int>();
            for (int seed = 1; seed <= n; seed++)
            {
                var s = new GameSession(With(l, seed, Plenty));
                int used = Bot.Play(s, Plenty);
                wonAt.Add(s.State == SessionState.Won ? used : int.MaxValue);
            }
            wonAt.Sort();
            int k = Math.Max(1, (int)Math.Ceiling(p * n)) - 1;
            if (wonAt[k] > MaxMoves) return false; // too long (or never won): rebuild easier
            int slack = l.Difficulty <= 3 ? 2 : l.Difficulty <= 6 ? 1 : 0;
            l.Moves = Math.Max(MinMoves, Math.Min(MaxMoves, wonAt[k] + slack));
            return true;
        }

        /// <summary>Stars from what the bot scored when it won: 2 stars at the median, 3 stars above most bot wins.</summary>
        static void SetStars(LevelDef l, List<int> wins)
        {
            int first = l.Goal == "score" ? l.Stars[0] : 100;
            if (wins.Count == 0) { l.Stars = new[] { first, first * 2, first * 3 }; return; }
            wins.Sort();
            int median = wins[wins.Count / 2], high = wins[Math.Min(wins.Count - 1, (int)(wins.Count * 0.85))];
            int two = Math.Max(first + 100, Round(median)), three = Math.Max(two + 100, Round(high * 1.1));
            l.Stars = new[] { first, two, three };
        }

        static int Round(double v) => (int)(Math.Round(v / 100.0) * 100);

        static LevelDef With(LevelDef l, int seed, int moves) => new LevelDef
        {
            Id = l.Id, W = l.W, H = l.H, Moves = moves, Colors = l.Colors, Seed = seed, Mask = l.Mask, Cells = l.Cells,
            Liquid = l.Liquid, Treasures = l.Treasures, Goal = l.Goal, Stars = (int[])l.Stars.Clone(), Region = l.Region, Difficulty = l.Difficulty,
        };
    }
}
