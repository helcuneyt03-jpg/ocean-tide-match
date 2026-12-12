using System.Collections.Generic;

namespace Tide.Core
{
    public static class MatchFinder
    {
        /// <summary>All cells in a horizontal or vertical line of 3+ tiles of one colour.</summary>
        public static HashSet<P> Find(Board b)
        {
            var hit = new HashSet<P>();
            for (int y = 0; y < b.H; y++) Scan(b, hit, new P(0, y), new P(1, 0), b.W);
            for (int x = 0; x < b.W; x++) Scan(b, hit, new P(x, 0), new P(0, 1), b.H);
            return hit;
        }

        static void Scan(Board b, HashSet<P> hit, P start, P d, int len)
        {
            int i = 0;
            while (i < len)
            {
                var p = new P(start.X + d.X * i, start.Y + d.Y * i);
                var t = b.TileAt(p);
                if (t == null) { i++; continue; }
                int j = i + 1;
                while (j < len && b.TileAt(new P(start.X + d.X * j, start.Y + d.Y * j)) is Tile u && u.Color == t.Color) j++;
                if (j - i >= 3)
                    for (int k = i; k < j; k++) hit.Add(new P(start.X + d.X * k, start.Y + d.Y * k));
                i = j;
            }
        }

        /// <summary>Does the tile at p sit in a line of 3+?</summary>
        public static bool InLine(Board b, P p)
        {
            var t = b.TileAt(p);
            if (t == null) return false;
            return Count(b, p, new P(1, 0), t.Color) + Count(b, p, new P(-1, 0), t.Color) >= 2
                || Count(b, p, new P(0, 1), t.Color) + Count(b, p, new P(0, -1), t.Color) >= 2;
        }

        static int Count(Board b, P p, P d, int c)
        {
            int n = 0;
            for (var q = p + d; b.TileAt(q) is Tile t && t.Color == c; q = q + d) n++;
            return n;
        }
    }

    public static class MoveFinder
    {
        public static bool CanSwap(Board b, P a, P c) =>
            b.In(a) && b.In(c) && System.Math.Abs(a.X - c.X) + System.Math.Abs(a.Y - c.Y) == 1
            && b.TileAt(a) != null && b.TileAt(c) != null;

        public static void Swap(Board b, P a, P c)
        {
            var t = b[a].Tile; b[a].Tile = b[c].Tile; b[c].Tile = t;
        }

        /// <summary>First swap that makes a match or fires a combo, or null.</summary>
        public static (P, P)? FindMove(Board b)
        {
            foreach (var p in b.All())
            {
                foreach (var d in new[] { new P(1, 0), new P(0, 1) })
                {
                    var q = p + d;
                    if (!CanSwap(b, p, q)) continue;
                    if (Specials.IsComboSwap(b, p, q)) return (p, q);
                    Swap(b, p, q);
                    bool ok = MatchFinder.InLine(b, p) || MatchFinder.InLine(b, q);
                    Swap(b, p, q);
                    if (ok) return (p, q);
                }
            }
            return null;
        }

        /// <summary>
        /// Smart hint for onboarding & idle guidance: prioritizes swaps that fire a combo
        /// or match right next to a Pearl Clam or Coral Rock so players immediately learn the goal.
        /// </summary>
        public static (P, P)? FindBestHint(Board b)
        {
            (P, P)? best = null;
            int bestScore = int.MinValue;
            foreach (var p in b.All())
            {
                foreach (var d in new[] { new P(1, 0), new P(0, 1) })
                {
                    var q = p + d;
                    if (!CanSwap(b, p, q)) continue;
                    if (Specials.IsComboSwap(b, p, q)) return (p, q);
                    Swap(b, p, q);
                    bool ok = MatchFinder.InLine(b, p) || MatchFinder.InLine(b, q);
                    int score = 0;
                    if (ok)
                    {
                        var matched = MatchFinder.Find(b);
                        score = matched.Count * 10;
                        foreach (var c in matched)
                        {
                            foreach (var n in P.Neighbours4)
                            {
                                var np = c + n;
                                if (!b.In(np)) continue;
                                if (b[np].Fixture == Fixture.Clam) score += 120;
                                if (b[np].Block > 0) score += 80;
                            }
                        }
                    }
                    Swap(b, p, q);
                    if (ok && score > bestScore) { bestScore = score; best = (p, q); }
                }
            }
            return best;
        }
    }

    public static class Shuffler
    {
        /// <summary>Rearranges the tiles (never fixtures or holes) until there is no ready match and at least one move.</summary>
        public static bool Shuffle(Board b, Rng rng, List<BoardEvent> ev, int step)
        {
            var cells = new List<P>();
            var tiles = new List<Tile>();
            foreach (var p in b.All()) if (b.TileAt(p) is Tile t) { cells.Add(p); tiles.Add(t); }
            var origin = new Dictionary<int, P>();
            for (int i = 0; i < cells.Count; i++) origin[tiles[i].Id] = cells[i];

            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int i = tiles.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (tiles[i], tiles[j]) = (tiles[j], tiles[i]);
                }
                for (int i = 0; i < cells.Count; i++) b[cells[i]].Tile = tiles[i];
                if (MatchFinder.Find(b).Count == 0 && MoveFinder.FindMove(b) != null)
                {
                    for (int i = 0; i < cells.Count; i++)
                        if (origin[tiles[i].Id] != cells[i])
                            ev.Add(new BoardEvent { Kind = EventKind.Shuffled, Step = step, TileId = tiles[i].Id, Color = tiles[i].Color, A = origin[tiles[i].Id], B = cells[i] });
                    return true;
                }
            }
            // Colour counts make a move impossible: recolour instead (rare, tiny boards only).
            for (int attempt = 0; attempt < 50; attempt++)
            {
                foreach (var p in cells) b[p].Tile.Color = Refill.SafeColor(b, p, rng);
                if (MoveFinder.FindMove(b) != null) break;
            }
            foreach (var p in cells)
            {
                var t = b[p].Tile;
                ev.Add(new BoardEvent { Kind = EventKind.Shuffled, Step = step, TileId = t.Id, Color = t.Color, A = origin[t.Id], B = p });
            }
            return MoveFinder.FindMove(b) != null;
        }
    }
}
