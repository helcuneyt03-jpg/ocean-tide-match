using System.Collections.Generic;

namespace Tide.Core
{
    /// <summary>One connected set of same-colour cells cleared by a match, and the special it leaves behind.</summary>
    public sealed class MatchGroup
    {
        public readonly List<P> Cells = new List<P>();
        public int Color;
        public Special Make;
        public P At;
    }

    /// <summary>
    /// Special pieces (sea names in design/world.md): current tile = LineH/LineV, whirlpool = Bomb, ocean orb = ColorBomb.
    /// Made by: 4 in a row = line (same axis as the row), L or T = bomb, 5 in a row = colour bomb.
    /// </summary>
    public static class Specials
    {
        /// <summary>Groups of matched cells. A special is placed on a swapped cell when the group has one, else mid-run.</summary>
        public static List<MatchGroup> Groups(Board b, P? swapA = null, P? swapB = null)
        {
            var runs = new List<(List<P> cells, bool horizontal)>();
            for (int y = 0; y < b.H; y++) Runs(b, runs, new P(0, y), new P(1, 0), b.W, true);
            for (int x = 0; x < b.W; x++) Runs(b, runs, new P(x, 0), new P(0, 1), b.H, false);

            // Union runs that share a cell (an L or T is one horizontal + one vertical run).
            var parent = new int[runs.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            var owner = new Dictionary<P, int>();
            for (int i = 0; i < runs.Count; i++)
                foreach (var p in runs[i].cells)
                {
                    if (owner.TryGetValue(p, out int j)) parent[Find(i)] = Find(j);
                    else owner[p] = i;
                }

            var byRoot = new Dictionary<int, List<int>>();
            for (int i = 0; i < runs.Count; i++)
            {
                int r = Find(i);
                if (!byRoot.TryGetValue(r, out var l)) byRoot[r] = l = new List<int>();
                l.Add(i);
            }

            var groups = new List<MatchGroup>();
            foreach (var kv in byRoot)
            {
                var g = new MatchGroup();
                var seen = new HashSet<P>();
                int longest = 0; bool longestH = true; List<P> longestRun = null;
                bool hasH = false, hasV = false;
                foreach (int i in kv.Value)
                {
                    var (cells, horizontal) = runs[i];
                    if (horizontal) hasH = true; else hasV = true;
                    if (cells.Count > longest) { longest = cells.Count; longestH = horizontal; longestRun = cells; }
                    foreach (var p in cells) if (seen.Add(p)) g.Cells.Add(p);
                }
                g.Color = b.TileAt(g.Cells[0]).Color;

                if (longest >= 5) g.Make = Special.ColorBomb;
                else if (hasH && hasV) g.Make = Special.Bomb;
                else if (longest == 4) g.Make = longestH ? Special.LineH : Special.LineV;
                else g.Make = Special.None;

                if (g.Make != Special.None)
                {
                    P? at = null;
                    if (swapA is P a && seen.Contains(a) && b.TileAt(a).Special == Special.None) at = a;
                    else if (swapB is P c && seen.Contains(c) && b.TileAt(c).Special == Special.None) at = c;
                    else if (g.Make == Special.Bomb)
                    {
                        // The corner: the cell that sits in both a horizontal and a vertical run.
                        foreach (int i in kv.Value)
                            if (!runs[i].horizontal)
                                foreach (var p in runs[i].cells)
                                    foreach (int k in kv.Value)
                                        if (runs[k].horizontal && runs[k].cells.Contains(p) && b.TileAt(p).Special == Special.None) { at = p; break; }
                    }
                    if (at == null)
                    {
                        // Middle of the longest run, then any free cell.
                        var mid = longestRun[longestRun.Count / 2];
                        if (b.TileAt(mid).Special == Special.None) at = mid;
                        else foreach (var p in g.Cells) if (b.TileAt(p).Special == Special.None) { at = p; break; }
                    }
                    if (at == null) g.Make = Special.None;   // every cell already holds a special: they all fire instead
                    else g.At = at.Value;
                }
                groups.Add(g);
            }
            // Stable order for deterministic replays.
            groups.Sort((x, y) => Key(x.Cells).CompareTo(Key(y.Cells)));
            return groups;
        }

        static int Key(List<P> cells)
        {
            int k = int.MaxValue;
            foreach (var p in cells) k = System.Math.Min(k, p.Y * 1000 + p.X);
            return k;
        }

        static void Runs(Board b, List<(List<P>, bool)> runs, P start, P d, int len, bool horizontal)
        {
            int i = 0;
            while (i < len)
            {
                var t = b.TileAt(new P(start.X + d.X * i, start.Y + d.Y * i));
                if (t == null) { i++; continue; }
                int j = i + 1;
                while (j < len && b.TileAt(new P(start.X + d.X * j, start.Y + d.Y * j)) is Tile u && u.Color == t.Color) j++;
                if (j - i >= 3)
                {
                    var cells = new List<P>();
                    for (int k = i; k < j; k++) cells.Add(new P(start.X + d.X * k, start.Y + d.Y * k));
                    runs.Add((cells, horizontal));
                }
                i = j;
            }
        }

        /// <summary>Cells a special at p reaches when it fires on its own.</summary>
        public static IEnumerable<P> Area(Board b, P p, Special s)
        {
            switch (s)
            {
                case Special.LineH: for (int x = 0; x < b.W; x++) yield return new P(x, p.Y); break;
                case Special.LineV: for (int y = 0; y < b.H; y++) yield return new P(p.X, y); break;
                case Special.Bomb: foreach (var q in Square(b, p, 1)) yield return q; break;
                case Special.ColorBomb:
                    int c = MostCommonColor(b);
                    foreach (var q in b.All()) if (b.TileAt(q) is Tile t && t.Color == c) yield return q;
                    yield return p;
                    break;
            }
        }

        public static IEnumerable<P> Square(Board b, P p, int r)
        {
            for (int x = p.X - r; x <= p.X + r; x++)
                for (int y = p.Y - r; y <= p.Y + r; y++)
                {
                    var q = new P(x, y);
                    if (b.In(q)) yield return q;
                }
        }

        public static int MostCommonColor(Board b)
        {
            var n = new int[6];
            foreach (var p in b.All()) if (b.TileAt(p) is Tile t && t.Special == Special.None) n[t.Color]++;
            int best = 0;
            for (int c = 1; c < 6; c++) if (n[c] > n[best]) best = c;
            return best;
        }

        public static bool IsLine(Special s) => s == Special.LineH || s == Special.LineV;

        /// <summary>A swap that does something without a match: an ocean orb with anything, or two specials.</summary>
        public static bool IsComboSwap(Board b, P a, P c)
        {
            var ta = b.TileAt(a); var tc = b.TileAt(c);
            if (ta == null || tc == null) return false;
            return ta.Special == Special.ColorBomb || tc.Special == Special.ColorBomb
                || (ta.Special != Special.None && tc.Special != Special.None);
        }

        /// <summary>
        /// The cells a combo swap clears. Tiles at a and c are already swapped (c is where the player dragged to).
        /// Both swapped tiles are marked fired so they do not fire again on their own. Specials made by an orb + special
        /// combo are written onto the board and reported, then fire in the chain.
        /// </summary>
        public static HashSet<P> Combo(Board b, P a, P c, Rng rng, HashSet<P> fired, List<BoardEvent> ev, int step)
        {
            var ta = b.TileAt(a); var tc = b.TileAt(c);
            var sa = ta.Special; var sc = tc.Special;
            var hit = new HashSet<P> { a, c };
            fired.Add(a); fired.Add(c);
            ev.Add(new BoardEvent { Kind = EventKind.ComboFired, Step = step, A = a, B = c, Value = (int)sa, Value2 = (int)sc });

            if (sa == Special.ColorBomb && sc == Special.ColorBomb)
            {
                foreach (var p in b.All()) if (b.TileAt(p) != null) hit.Add(p);
                return hit;
            }
            if (sa == Special.ColorBomb || sc == Special.ColorBomb)
            {
                var other = sa == Special.ColorBomb ? tc : ta;
                int color = other.Color;
                foreach (var p in b.All())
                {
                    var t = b.TileAt(p);
                    if (t == null || t.Color != color || t == other) continue;
                    if (other.Special != Special.None && t.Special == Special.None)
                    {
                        t.Special = other.Special == Special.Bomb ? Special.Bomb : (rng.Next(2) == 0 ? Special.LineH : Special.LineV);
                        ev.Add(new BoardEvent { Kind = EventKind.SpecialMade, Step = step, TileId = t.Id, Color = t.Color, A = p, Value = (int)t.Special });
                    }
                    hit.Add(p);
                }
                if (other.Special != Special.None) fired.Remove(other == ta ? a : c);   // the partner fires its own effect too
                return hit;
            }
            if (IsLine(sa) && IsLine(sc))
            {
                foreach (var p in Area(b, c, Special.LineH)) hit.Add(p);
                foreach (var p in Area(b, c, Special.LineV)) hit.Add(p);
                return hit;
            }
            if (sa == Special.Bomb && sc == Special.Bomb)
            {
                foreach (var p in Square(b, c, 2)) hit.Add(p);
                return hit;
            }
            // line + bomb: three rows and three columns
            for (int d = -1; d <= 1; d++)
            {
                foreach (var p in Area(b, new P(c.X, c.Y + d), Special.LineH)) if (b.In(p)) hit.Add(p);
                foreach (var p in Area(b, new P(c.X + d, c.Y), Special.LineV)) if (b.In(p)) hit.Add(p);
            }
            return hit;
        }

        /// <summary>
        /// Grows a clear set by firing every special inside it (chains), except cells in keep. Returns every cell any
        /// blast reached (tiles or not), for things that are hit by area, like clams.
        /// </summary>
        public static HashSet<P> Expand(Board b, HashSet<P> clear, HashSet<P> keep, HashSet<P> fired, List<BoardEvent> ev, int step)
        {
            var reached = new HashSet<P>(clear);
            var queue = new Queue<P>(clear);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                var t = b.TileAt(p);
                if (t == null || t.Special == Special.None || fired.Contains(p) || keep.Contains(p)) continue;
                fired.Add(p);
                ev.Add(new BoardEvent { Kind = EventKind.SpecialFired, Step = step, TileId = t.Id, Color = t.Color, A = p, Value = (int)t.Special });
                foreach (var q in Area(b, p, t.Special))
                {
                    reached.Add(q);
                    if (keep.Contains(q) || b.TileAt(q) == null) continue;
                    if (clear.Add(q)) queue.Enqueue(q);
                }
            }
            return reached;
        }
    }
}
