using System.Collections.Generic;

namespace Tide.Core
{
    /// <summary>
    /// A level, as read from levels/level_NNNN.json (the view layer parses the JSON and fills this).
    /// Mask row 0 is the TOP line of text; the loader flips it so y = 0 is the bottom row.
    /// </summary>
    public sealed class LevelDef
    {
        public int Id;
        public int W, H;
        public int Moves;
        public int Colors = 5;
        public int Seed = 1;
        /// <summary>World region 1..7 (Coral Bay .. Frozen Abyss). 0 in old files means region 1.</summary>
        public int Region = 1;
        /// <summary>Designed difficulty 1 (easy) .. 10 (hardest). Only for the map and tuning; rules ignore it.</summary>
        public int Difficulty = 1;
        public string[] Mask;
        public List<CellDef> Cells = new List<CellDef>();
        public LiquidDef Liquid;
        public List<TreasureDef> Treasures = new List<TreasureDef>();
        public string Goal = "liquid";
        public int[] Stars = { 1000, 2000, 3000 };

        public sealed class CellDef
        {
            public int X, Y;
            public string[] Layers;
        }

        /// <summary>A rectangle of w x h cells from (x, y) up and right: pot 1x1, chest 2x1 or 1x2, big chest 2x2.</summary>
        public sealed class TreasureDef
        {
            public string Kind = "pot";
            public int X, Y, W = 1, H = 1;
        }

        public static readonly string[] TreasureKinds = { "pot", "chest", "bigchest" };

        public sealed class LiquidDef
        {
            public int Start;
            public int RisePerSource = 2;
            public int Target;
        }

        public bool Playable(int x, int y)
        {
            if (Mask == null) return true;
            var row = Mask[H - 1 - y];
            return x < row.Length && row[x] == '#';
        }

        /// <summary>Coral rock layers set on a cell (0 if none).</summary>
        public int BlockAt(int x, int y)
        {
            foreach (var c in Cells)
                if (c.X == x && c.Y == y)
                    foreach (var l in c.Layers)
                        if (l.StartsWith("block")) return l[5] - '0';
            return 0;
        }

        public List<string> Validate()
        {
            var e = new List<string>();
            if (W < 3 || H < 3 || W > 12 || H > 12) e.Add("size must be 3..12");
            if (Moves < 1) e.Add("moves must be > 0");
            if (Colors < 3 || Colors > 6) e.Add("colors must be 3..6");
            if (Region < 1 || Region > 7) e.Add("region must be 1..7");
            if (Difficulty < 1 || Difficulty > 10) e.Add("difficulty must be 1..10");
            if (Mask != null)
            {
                if (Mask.Length != H) e.Add("mask needs " + H + " rows");
                else for (int i = 0; i < Mask.Length; i++)
                        if (Mask[i].Length != W) e.Add("mask row " + i + " needs " + W + " characters");
            }
            foreach (var c in Cells)
            {
                if (c.X < 0 || c.Y < 0 || c.X >= W || c.Y >= H) { e.Add("cell " + c.X + "," + c.Y + " is outside"); continue; }
                if (e.Count == 0 && !Playable(c.X, c.Y)) e.Add("cell " + c.X + "," + c.Y + " is a hole");
                foreach (var l in c.Layers)
                    if (l != "source" && l != "block1" && l != "block2" && l != "block3")
                        e.Add("unknown layer '" + l + "' at " + c.X + "," + c.Y);
            }
            if (Goal == "liquid")
            {
                if (Liquid == null) e.Add("goal 'liquid' needs a liquid block");
                else
                {
                    if (Liquid.Target <= Liquid.Start || Liquid.Target > H) e.Add("liquid target must be above start and <= h");
                    int sources = 0;
                    foreach (var c in Cells) foreach (var l in c.Layers) if (l == "source") sources++;
                    if (Liquid.Start + sources * Liquid.RisePerSource < Liquid.Target) e.Add("not enough sources to reach the target");
                }
            }
            else if (Goal == "treasure")
            {
                if (Treasures.Count == 0) e.Add("goal 'treasure' needs treasures");
            }
            else if (Goal != "score") e.Add("unknown goal '" + Goal + "'");
            var taken = new HashSet<(int, int)>();
            foreach (var t in Treasures)
            {
                if (System.Array.IndexOf(TreasureKinds, t.Kind) < 0) e.Add("unknown treasure '" + t.Kind + "'");
                for (int x = t.X; x < t.X + t.W; x++)
                    for (int y = t.Y; y < t.Y + t.H; y++)
                    {
                        if (x < 0 || y < 0 || x >= W || y >= H) { e.Add("treasure at " + t.X + "," + t.Y + " goes outside"); continue; }
                        if (!taken.Add((x, y))) e.Add("treasures overlap at " + x + "," + y);
                        if (BlockAt(x, y) == 0) e.Add("treasure cell " + x + "," + y + " needs coral rock over it");
                    }
            }
            if (Stars == null || Stars.Length != 3 || Stars[0] > Stars[1] || Stars[1] > Stars[2]) e.Add("stars must be 3 rising scores");
            return e;
        }
    }
}
