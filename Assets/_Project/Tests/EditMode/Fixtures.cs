using System.Collections.Generic;
using System.Text;
using Tide.Core;

namespace Tide.Tests
{
    /// <summary>
    /// Boards from text. Rows are written top first (like the level files).
    /// '0'-'5' tile colour, '_' empty playable cell, '.' hole, 'C' clam.
    /// </summary>
    static class Fixtures
    {
        public static Board Make(params string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var b = new Board(w, h, 6);
            for (int r = 0; r < h; r++)
            {
                int y = h - 1 - r;
                for (int x = 0; x < w; x++)
                {
                    char c = rows[r][x];
                    var cell = b.At(x, y);
                    if (c == '.') cell.Playable = false;
                    else if (c == 'C') cell.Fixture = Fixture.Clam;
                    else if (c != '_') cell.Tile = b.NewTile(c - '0');
                }
            }
            return b;
        }

        public static string[] Dump(Board b)
        {
            var rows = new string[b.H];
            for (int r = 0; r < b.H; r++)
            {
                int y = b.H - 1 - r;
                var sb = new StringBuilder();
                for (int x = 0; x < b.W; x++)
                {
                    var cell = b.At(x, y);
                    sb.Append(!cell.Playable ? '.' : cell.Fixture == Fixture.Clam ? 'C' : cell.Tile == null ? '_' : (char)('0' + cell.Tile.Color));
                }
                rows[r] = sb.ToString();
            }
            return rows;
        }

        /// <summary>
        /// A score-goal session (no tide) whose board is set from rows, top first. '0'-'5' colour, '.' filler from a
        /// pattern of colours 0-3 that never lines up three ((x + 2y) mod 4), so tests use 4 and 5 for the pieces they place.
        /// </summary>
        public static GameSession Session(params string[] rows) => Session(null, rows);

        /// <summary>As Session(rows), with setup changing the level first (rock, treasures, goal). Rock cells hold no tile.</summary>
        public static GameSession Session(System.Action<LevelDef> setup, params string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var level = new LevelDef
            {
                Id = 99, W = w, H = h, Moves = 30, Colors = 6, Seed = 5, Goal = "score",
                Stars = new[] { 1000000, 2000000, 3000000 },
            };
            setup?.Invoke(level);
            var s = new GameSession(level);
            for (int r = 0; r < h; r++)
            {
                int y = h - 1 - r;
                for (int x = 0; x < w; x++)
                {
                    var t = s.Board.At(x, y).Tile;
                    if (t == null) continue;
                    char c = rows[r][x];
                    t.Color = c == '.' ? (x + 2 * y) % 4 : c - '0';
                    t.Special = Special.None;
                }
            }
            return s;
        }

        public static void SetSpecial(GameSession s, int x, int y, Special sp) => s.Board.At(x, y).Tile.Special = sp;

        public static void Rock(LevelDef l, int x, int y, int layers) =>
            l.Cells.Add(new LevelDef.CellDef { X = x, Y = y, Layers = new[] { "block" + layers } });

        public static LevelDef TideLevel(int seed = 7, int moves = 20)
        {
            var l = new LevelDef
            {
                Id = 1, W = 7, H = 8, Moves = moves, Colors = 5, Seed = seed,
                Liquid = new LevelDef.LiquidDef { Start = 1, RisePerSource = 2, Target = 5 },
                Goal = "liquid",
                Stars = new[] { 1000, 3000, 6000 },
            };
            l.Cells.Add(new LevelDef.CellDef { X = 1, Y = 3, Layers = new[] { "source" } });
            l.Cells.Add(new LevelDef.CellDef { X = 5, Y = 3, Layers = new[] { "source" } });
            return l;
        }

        /// <summary>Plays the first available move until the level ends or maxMoves. Returns every event as text.</summary>
        public static List<string> AutoPlay(GameSession s, int maxMoves = 100)
        {
            var log = new List<string>();
            for (int i = 0; i < maxMoves && s.State == SessionState.Playing; i++)
            {
                var m = MoveFinder.FindMove(s.Board);
                if (m == null) break;
                foreach (var e in s.TrySwap(m.Value.Item1, m.Value.Item2)) log.Add(e.ToString());
            }
            return log;
        }
    }
}
