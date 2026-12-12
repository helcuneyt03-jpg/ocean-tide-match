using System;
using System.Collections.Generic;

namespace Tide.Core
{
    public enum SessionState { Playing, Won, Lost }

    /// <summary>Tactical sea weapons available from the bottom dock.</summary>
    /// <summary>Boosters. 1-4 are aimed at a cell; TideShuffle, ExtraMoves and FishHelper act at once (no aiming).</summary>
    public enum SeaWeapon { None = 0, CoralHammer = 1, OceanTorpedo = 2, WhirlpoolBomb = 3, PearlNova = 4, TideShuffle = 5, ExtraMoves = 6, FishHelper = 7 }

    /// <summary>
    /// One level being played. Every player action resolves instantly into a list of events that the view plays back.
    /// Same level + same swaps = same events (all randomness comes from the level seed).
    /// </summary>
    public sealed class GameSession
    {
        public const int PointsPerTile = 60;
        public const int PointsPerBonusMove = 500;

        public readonly LevelDef Level;
        public readonly Board Board;
        public readonly LiquidLevel Liquid;
        public GravityField Field { get; private set; }
        public int MovesLeft { get; private set; }
        public int Score { get; private set; }
        public SessionState State { get; private set; }
        public readonly List<Treasure> Treasures = new List<Treasure>();
        readonly Rng _rng;

        public GameSession(LevelDef level)
        {
            var errors = level.Validate();
            if (errors.Count > 0) throw new ArgumentException("level " + level.Id + ": " + string.Join("; ", errors));
            Level = level;
            Board = new Board(level.W, level.H, level.Colors);
            _rng = new Rng(level.Seed);
            MovesLeft = level.Moves;

            for (int x = 0; x < level.W; x++)
                for (int y = 0; y < level.H; y++)
                    Board.At(x, y).Playable = level.Playable(x, y);
            foreach (var c in level.Cells)
                foreach (var l in c.Layers)
                {
                    if (l == "source") Board.At(c.X, c.Y).Fixture = Fixture.Clam;
                    else if (l.StartsWith("block")) Board.At(c.X, c.Y).Block = l[5] - '0';
                }
            for (int i = 0; i < level.Treasures.Count; i++)
            {
                var d = level.Treasures[i];
                var t = new Treasure { Id = i + 1, Kind = d.Kind };
                for (int x = d.X; x < d.X + d.W; x++)
                    for (int y = d.Y; y < d.Y + d.H; y++)
                    {
                        t.Cells.Add(new P(x, y));
                        Board.At(x, y).Treasure = t.Id;
                    }
                Treasures.Add(t);
            }

            Liquid = level.Liquid != null
                ? new LiquidLevel(level.Liquid.Start, level.Liquid.RisePerSource, level.H)
                : new LiquidLevel(0, 0, level.H);
            Field = GravityField.ForTide(level.W, level.H, Liquid.Surface);

            foreach (var p in Board.All())
                if (Board[p].Holds) Board[p].Tile = Board.NewTile(Refill.SafeColor(Board, p, _rng));
            if (MoveFinder.FindMove(Board) == null) Shuffler.Shuffle(Board, _rng, new List<BoardEvent>(), 0);
        }

        public int GoalValue => Level.Goal switch
        {
            "liquid" => Liquid.Surface,
            "treasure" => Treasures.FindAll(t => t.Found).Count,
            _ => Score,
        };

        public int GoalTarget => Level.Goal switch
        {
            "liquid" => Level.Liquid.Target,
            "treasure" => Treasures.Count,
            _ => Level.Stars[0],
        };
        public bool GoalMet => GoalValue >= GoalTarget;

        public int StarsEarned
        {
            get
            {
                if (State != SessionState.Won) return 0;
                int s = 1;
                if (Score >= Level.Stars[1]) s = 2;
                if (Score >= Level.Stars[2]) s = 3;
                return s;
            }
        }

        public List<BoardEvent> TrySwap(P a, P b)
        {
            var ev = new List<BoardEvent>();
            if (State != SessionState.Playing || !MoveFinder.CanSwap(Board, a, b)) return ev;

            MoveFinder.Swap(Board, a, b);
            bool combo = Specials.IsComboSwap(Board, a, b);
            if (!combo && !MatchFinder.InLine(Board, a) && !MatchFinder.InLine(Board, b))
            {
                MoveFinder.Swap(Board, a, b);
                ev.Add(new BoardEvent { Kind = EventKind.SwapRejected, A = a, B = b });
                return ev;
            }

            ev.Add(new BoardEvent { Kind = EventKind.Swapped, A = a, B = b });
            MovesLeft--;
            var fired = new HashSet<P>();
            var first = combo ? Specials.Combo(Board, a, b, _rng, fired, ev, 1) : new HashSet<P>();
            RunCascade(ev, 1, first, fired, a, b);
            Finish(ev);
            return ev;
        }

        /// <summary>Extra moves after running out (bought or from an ad). Only while lost.</summary>
        public void AddMoves(int n)
        {
            if (State != SessionState.Lost || n <= 0) return;
            MovesLeft += n;
            State = SessionState.Playing;
        }

        /// <summary>Moves a booster adds while playing.</summary>
        public const int BoosterMoves = 5;
        /// <summary>How many cells the fish helper clears.</summary>
        public const int FishTargets = 5;

        /// <summary>True for boosters that act at once instead of waiting for a tap on the board.</summary>
        public static bool IsInstant(SeaWeapon w) => w == SeaWeapon.TideShuffle || w == SeaWeapon.ExtraMoves || w == SeaWeapon.FishHelper;

        /// <summary>
        /// Instant boosters. TideShuffle mixes every tile (always leaving a legal move), ExtraMoves adds moves,
        /// FishHelper picks the hardest targets (rocks first, then closed clams, then random tiles) and clears them.
        /// Returns the events to play; for ExtraMoves it is empty but the return value of <paramref name="used"/> is true.
        /// </summary>
        public List<BoardEvent> UseInstant(SeaWeapon weapon, out bool used)
        {
            var ev = new List<BoardEvent>();
            used = false;
            if (State != SessionState.Playing) return ev;
            switch (weapon)
            {
                case SeaWeapon.ExtraMoves:
                    MovesLeft += BoosterMoves;
                    used = true;
                    return ev;
                case SeaWeapon.TideShuffle:
                    Shuffler.Shuffle(Board, _rng, ev, 1);
                    used = ev.Count > 0;
                    return ev;
                case SeaWeapon.FishHelper:
                    var picks = new List<P>();
                    foreach (var p in Board.All()) if (Board[p].Playable && Board[p].Block > 0 && picks.Count < FishTargets) picks.Add(p);
                    foreach (var p in Board.All()) if (Board[p].Playable && Board[p].Fixture == Fixture.Clam && !picks.Contains(p) && picks.Count < FishTargets) picks.Add(p);
                    var rest = new List<P>();
                    foreach (var p in Board.All()) if (Board.TileAt(p) != null && !picks.Contains(p)) rest.Add(p);
                    while (picks.Count < FishTargets && rest.Count > 0)
                    {
                        int i = _rng.Next(rest.Count);
                        picks.Add(rest[i]);
                        rest.RemoveAt(i);
                    }
                    if (picks.Count == 0) return ev;
                    foreach (var p in picks) ev.Add(new BoardEvent { Kind = EventKind.SpecialFired, Step = 1, A = p, Value = (int)Special.None });
                    Strike(new HashSet<P>(picks), ev);
                    used = true;
                    return ev;
            }
            return ev;
        }

        /// <summary>
        /// Fires a tactical sea weapon without spending a move. Damages coral rocks,
        /// opens clams, clears tiles, and runs full cascades + tide rises + treasure reveals.
        /// </summary>
        public List<BoardEvent> UseSeaWeapon(SeaWeapon weapon, P target)
        {
            var ev = new List<BoardEvent>();
            if (State != SessionState.Playing || weapon == SeaWeapon.None || !Board.In(target) || !Board[target].Playable)
                return ev;

            var hitCells = new HashSet<P>();
            switch (weapon)
            {
                case SeaWeapon.CoralHammer:
                    hitCells.Add(target);
                    break;
                case SeaWeapon.OceanTorpedo:
                    for (int x = 0; x < Board.W; x++) { var p = new P(x, target.Y); if (Board[p].Playable) hitCells.Add(p); }
                    for (int y = 0; y < Board.H; y++) { var p = new P(target.X, y); if (Board[p].Playable) hitCells.Add(p); }
                    ev.Add(new BoardEvent { Kind = EventKind.SpecialFired, Step = 1, A = target, Value = (int)Special.LineH });
                    ev.Add(new BoardEvent { Kind = EventKind.SpecialFired, Step = 1, A = target, Value = (int)Special.LineV });
                    break;
                case SeaWeapon.WhirlpoolBomb:
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            var p = new P(target.X + dx, target.Y + dy);
                            if (Board.In(p) && Board[p].Playable) hitCells.Add(p);
                        }
                    ev.Add(new BoardEvent { Kind = EventKind.SpecialFired, Step = 1, A = target, Value = (int)Special.Bomb });
                    break;
                case SeaWeapon.PearlNova:
                    var t = Board.TileAt(target);
                    if (t == null) return ev;
                    int col = t.Color;
                    foreach (var p in Board.All())
                        if (Board.TileAt(p) is Tile other && other.Color == col) hitCells.Add(p);
                    ev.Add(new BoardEvent { Kind = EventKind.SpecialFired, Step = 1, A = target, Value = (int)Special.ColorBomb });
                    break;
                default:
                    return ev;   // instant boosters go through UseInstant
            }
            return Strike(hitCells, ev);
        }

        /// <summary>Damages and clears the given cells, then resolves cascades, tide and treasures.</summary>
        List<BoardEvent> Strike(HashSet<P> hitCells, List<BoardEvent> ev)
        {
            // Direct rock/clam hits even if the target cell holds a rock or clam instead of a tile
            var firstTiles = new HashSet<P>();
            bool touchedDirect = false;
            foreach (var p in hitCells)
            {
                var cell = Board[p];
                if (cell.Tile != null) firstTiles.Add(p);
                if (cell.Block > 0)
                {
                    cell.Block--;
                    touchedDirect = true;
                    ev.Add(new BoardEvent { Kind = EventKind.BlockHit, Step = 1, A = p, Value = cell.Block });
                }
                if (cell.Fixture == Fixture.Clam)
                {
                    cell.Fixture = Fixture.None;
                    Liquid.QueueRise();
                    touchedDirect = true;
                    ev.Add(new BoardEvent { Kind = EventKind.ClamOpened, Step = 1, A = p, Value = Liquid.RisePerSource });
                }
            }

            if (firstTiles.Count > 0)
            {
                RunCascade(ev, 1, firstTiles, new HashSet<P>(), null, null);
            }
            else if (touchedDirect)
            {
                // Resolve treasures & tide if weapon only cracked rocks/opened clams
                foreach (var tr in Treasures)
                {
                    if (tr.Found || tr.Cells.Exists(p => Board[p].Block > 0)) continue;
                    tr.Found = true;
                    ev.Add(new BoardEvent { Kind = EventKind.Revealed, Step = 1, A = tr.Cells[0], Value = tr.Id,
                        Value2 = System.Array.IndexOf(LevelDef.TreasureKinds, tr.Kind) });
                    if (Level.Goal == "treasure")
                        ev.Add(new BoardEvent { Kind = EventKind.GoalProgress, Step = 1, Value = GoalValue, Value2 = GoalTarget });
                }
                if (Liquid.Apply(out int from, out int to))
                {
                    Field = GravityField.ForTide(Board.W, Board.H, to);
                    ev.Add(new BoardEvent { Kind = EventKind.SurfaceMoved, Step = 1, Value = from, Value2 = to });
                    if (Level.Goal == "liquid")
                        ev.Add(new BoardEvent { Kind = EventKind.GoalProgress, Step = 1, Value = GoalValue, Value2 = GoalTarget });
                }
                Gravity.Apply(Board, Field, ev, 1);
                Refill.Apply(Board, Field, _rng, ev, 1);
                RunCascade(ev, 2, new HashSet<P>(), new HashSet<P>(), null, null);
            }

            if (ev.Count > 0) Finish(ev);
            return ev;
        }

        int RunCascade(List<BoardEvent> ev, int step, HashSet<P> first, HashSet<P> fired, P? swapA, P? swapB)
        {
            var clear = new HashSet<P>(first);
            var groups = Specials.Groups(Board, swapA, swapB);
            while (clear.Count > 0 || groups.Count > 0)
            {
                // 1 matches: every matched cell clears, except where a new special is made
                var keep = new HashSet<P>();
                foreach (var g in groups)
                {
                    foreach (var p in g.Cells) clear.Add(p);
                    if (g.Make == Special.None || first.Contains(g.At)) continue;
                    keep.Add(g.At);
                }
                foreach (var p in keep) clear.Remove(p);

                // 2 specials in the clear set fire, and chain
                var reached = Specials.Expand(Board, clear, keep, fired, ev, step);

                // 3 clear, then the new specials appear where their match was
                int cleared = 0;
                foreach (var p in clear)
                {
                    if (Board.TileAt(p) is not Tile t) continue;
                    ev.Add(new BoardEvent { Kind = EventKind.Cleared, Step = step, TileId = t.Id, Color = t.Color, A = p, Value = (int)t.Special });
                    Board[p].Tile = null;
                    cleared++;
                }
                foreach (var g in groups)
                {
                    if (!keep.Contains(g.At) || Board.TileAt(g.At) is not Tile t) continue;
                    t.Special = g.Make;
                    ev.Add(new BoardEvent { Kind = EventKind.SpecialMade, Step = step, TileId = t.Id, Color = t.Color, A = g.At, Value = (int)g.Make });
                }
                int pts = PointsPerTile * cleared * step;
                Score += pts;
                ev.Add(new BoardEvent { Kind = EventKind.Score, Step = step, Value = pts, Value2 = Score });

                // 4 clams hit by an adjacent clear or inside a blast
                foreach (var p in Board.All())
                {
                    if (Board[p].Fixture != Fixture.Clam) continue;
                    bool touched = reached.Contains(p);
                    foreach (var d in P.Neighbours4) if (clear.Contains(p + d)) { touched = true; break; }
                    if (!touched) continue;
                    Board[p].Fixture = Fixture.None;
                    Liquid.QueueRise();
                    ev.Add(new BoardEvent { Kind = EventKind.ClamOpened, Step = step, A = p, Value = Liquid.RisePerSource });
                }

                // 4b coral rock next to a clear, or inside a blast, loses one layer per step
                foreach (var p in Board.All())
                {
                    var cell = Board[p];
                    if (cell.Block == 0) continue;
                    bool touched = reached.Contains(p);
                    foreach (var d in P.Neighbours4) if (clear.Contains(p + d)) { touched = true; break; }
                    if (!touched) continue;
                    cell.Block--;
                    ev.Add(new BoardEvent { Kind = EventKind.BlockHit, Step = step, A = p, Value = cell.Block });
                }

                // 4c treasure with no rock left over it is found
                foreach (var t in Treasures)
                {
                    if (t.Found || t.Cells.Exists(p => Board[p].Block > 0)) continue;
                    t.Found = true;
                    ev.Add(new BoardEvent { Kind = EventKind.Revealed, Step = step, A = t.Cells[0], Value = t.Id,
                        Value2 = System.Array.IndexOf(LevelDef.TreasureKinds, t.Kind) });
                    if (Level.Goal == "treasure")
                        ev.Add(new BoardEvent { Kind = EventKind.GoalProgress, Step = step, Value = GoalValue, Value2 = GoalTarget });
                }

                // 4 tide moves between steps only
                if (Liquid.Apply(out int from, out int to))
                {
                    Field = GravityField.ForTide(Board.W, Board.H, to);
                    ev.Add(new BoardEvent { Kind = EventKind.SurfaceMoved, Step = step, Value = from, Value2 = to });
                    if (Level.Goal == "liquid")
                        ev.Add(new BoardEvent { Kind = EventKind.GoalProgress, Step = step, Value = GoalValue, Value2 = GoalTarget });
                }

                // 5 gravity + refill
                Gravity.Apply(Board, Field, ev, step);
                Refill.Apply(Board, Field, _rng, ev, step);

                step++;
                first.Clear();
                clear.Clear();
                groups = Specials.Groups(Board);
            }
            return step;
        }

        void Finish(List<BoardEvent> ev)
        {
            int step = ev.Count > 0 ? ev[ev.Count - 1].Step + 1 : 1;
            if (Level.Goal == "score")
                ev.Add(new BoardEvent { Kind = EventKind.GoalProgress, Step = step, Value = GoalValue, Value2 = GoalTarget });

            if (GoalMet)
            {
                // End bonus, resolved here at once: the view can skip straight to the result.
                while (MovesLeft > 0)
                {
                    MovesLeft--;
                    Score += PointsPerBonusMove;
                    ev.Add(new BoardEvent { Kind = EventKind.BonusMove, Step = step, Value = PointsPerBonusMove, Value2 = Score });
                }
                State = SessionState.Won;
                ev.Add(new BoardEvent { Kind = EventKind.Won, Step = step, Value = StarsEarned, Value2 = Score });
                return;
            }
            if (MovesLeft <= 0)
            {
                State = SessionState.Lost;
                ev.Add(new BoardEvent { Kind = EventKind.Lost, Step = step });
                return;
            }
            if (MoveFinder.FindMove(Board) == null) Shuffler.Shuffle(Board, _rng, ev, step);
        }
    }
}
