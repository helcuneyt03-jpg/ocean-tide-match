using System.Collections.Generic;

namespace Tide.Core
{
    /// <summary>
    /// The tide. Cells with y &lt; Surface are under water. The surface only moves when <see cref="Apply"/> is called,
    /// which the cascade does once per step (after clears, before gravity), so tiles never stop half-way.
    /// </summary>
    public sealed class LiquidLevel
    {
        public int Surface { get; private set; }
        public readonly int Max;
        public readonly int RisePerSource;
        public int Pending { get; private set; }

        public LiquidLevel(int start, int risePerSource, int max)
        {
            Max = max;
            Surface = Clamp(start);
            RisePerSource = risePerSource;
        }

        int Clamp(int v) => v < 0 ? 0 : v > Max ? Max : v;
        public void QueueRise() => Pending += RisePerSource;

        /// <summary>Applies queued rises. Returns true and the old/new surface when it moved.</summary>
        public bool Apply(out int from, out int to)
        {
            from = Surface;
            to = Clamp(Surface + Pending);
            Pending = 0;
            Surface = to;
            return to != from;
        }
    }

    /// <summary>Direction tiles move in, per cell. Data, not a rule, so later levels can add side currents.</summary>
    public sealed class GravityField
    {
        readonly Dir[,] _dir;
        public GravityField(int w, int h) { _dir = new Dir[w, h]; }
        public Dir this[P p] => _dir[p.X, p.Y];
        public void Set(P p, Dir d) => _dir[p.X, p.Y] = d;

        /// <summary>Above the surface tiles fall down; under it they float up. Both meet at the surface line.</summary>
        public static GravityField ForTide(int w, int h, int surface)
        {
            var f = new GravityField(w, h);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    f._dir[x, y] = y < surface ? Dir.Up : Dir.Down;
            return f;
        }
    }

    public static class Gravity
    {
        static bool CanEnter(Board b, GravityField f, P from, P to) =>
            b.In(to) && b[to].Holds && b[to].Tile == null && f[to] == f[from];

        /// <summary>Moves every tile along its cell's direction until nothing moves. One Moved event per tile that moved.</summary>
        public static void Apply(Board b, GravityField f, List<BoardEvent> ev, int step)
        {
            var start = new Dictionary<int, P>();
            foreach (var p in b.All()) { var t = b.TileAt(p); if (t != null) start[t.Id] = p; }

            bool moved = true;
            while (moved)
            {
                moved = false;
                // Down cells bottom-up, Up cells top-down: each tile then slides as far as it can in one visit.
                for (int y = 0; y < b.H; y++)
                    for (int x = 0; x < b.W; x++)
                        moved |= Slide(b, f, new P(x, y), Dir.Down);
                for (int y = b.H - 1; y >= 0; y--)
                    for (int x = 0; x < b.W; x++)
                        moved |= Slide(b, f, new P(x, y), Dir.Up);
                for (int x = 0; x < b.W; x++)
                    for (int y = 0; y < b.H; y++)
                        moved |= Slide(b, f, new P(x, y), Dir.Left);
                for (int x = b.W - 1; x >= 0; x--)
                    for (int y = 0; y < b.H; y++)
                        moved |= Slide(b, f, new P(x, y), Dir.Right);
            }

            foreach (var p in b.All())
            {
                var t = b.TileAt(p);
                if (t != null && start.TryGetValue(t.Id, out var s) && s != p)
                    ev.Add(new BoardEvent { Kind = EventKind.Moved, Step = step, TileId = t.Id, A = s, B = p, Dir = f[p] });
            }
        }

        static bool Slide(Board b, GravityField f, P p, Dir only)
        {
            var c = b[p];
            if (c.Tile == null || f[p] != only) return false;
            var cur = p;
            while (CanEnter(b, f, cur, cur.Step(only))) cur = cur.Step(only);
            if (cur == p) return false;
            b[cur].Tile = c.Tile;
            c.Tile = null;
            return true;
        }
    }

    public static class Refill
    {
        /// <summary>
        /// Fills every empty cell. After gravity the empty cells of a run sit at its source end (the top for falling
        /// tiles, the bottom under the tide), so new tiles slide in from there. Avoids colours that make a ready 3.
        /// </summary>
        public static void Apply(Board b, GravityField f, Rng rng, List<BoardEvent> ev, int step)
        {
            var emptyInRun = new Dictionary<P, int>();
            foreach (var p in b.All())
                if (b[p].Holds && b[p].Tile == null)
                    emptyInRun[p] = CountEmptyInRun(b, f, p);

            foreach (var p in b.All())
            {
                if (!emptyInRun.TryGetValue(p, out int k)) continue;
                var t = b.NewTile(SafeColor(b, p, rng));
                b[p].Tile = t;
                ev.Add(new BoardEvent { Kind = EventKind.Spawned, Step = step, TileId = t.Id, Color = t.Color, B = p, Steps = k, Dir = f[p] });
            }
        }

        static int CountEmptyInRun(Board b, GravityField f, P p)
        {
            var d = f[p];
            int n = 0;
            for (var q = p; b.In(q) && b[q].Holds && f[q] == d; q = q.Step(d.Opposite())) if (b[q].Tile == null) n++;
            for (var q = p.Step(d); b.In(q) && b[q].Holds && f[q] == d; q = q.Step(d)) if (b[q].Tile == null) n++;
            return n;
        }

        public static int SafeColor(Board b, P p, Rng rng)
        {
            var ok = new List<int>(b.Colors);
            for (int c = 0; c < b.Colors; c++) if (!MakesLine(b, p, c)) ok.Add(c);
            return ok.Count > 0 ? ok[rng.Next(ok.Count)] : rng.Next(b.Colors);
        }

        public static bool MakesLine(Board b, P p, int color) =>
            Run(b, p, new P(1, 0), color) + Run(b, p, new P(-1, 0), color) >= 2 ||
            Run(b, p, new P(0, 1), color) + Run(b, p, new P(0, -1), color) >= 2;

        static int Run(Board b, P p, P d, int color)
        {
            int n = 0;
            for (var q = p + d; b.TileAt(q) is Tile t && t.Color == color; q = q + d) n++;
            return n;
        }
    }
}
