namespace Tide.Core
{
    public enum EventKind
    {
        Swapped,        // A <-> B, valid
        SwapRejected,   // A <-> B tried and swapped back
        Cleared,        // tile TileId at A removed by a match
        ClamOpened,     // clam at A popped, tide will rise by Value
        SurfaceMoved,   // tide surface Value -> Value2
        Moved,          // tile TileId from A to B by gravity
        Spawned,        // tile TileId (Color) appears at B, entering from Steps cells beyond the source end, along Dir
        Shuffled,       // tile TileId moved from A to B by a reshuffle
        Score,          // +Value points
        GoalProgress,   // Value of Value2
        BonusMove,      // one leftover move turned into Value points at the end
        Won,
        Lost,
        SpecialMade,    // tile TileId at A became special (Special)Value
        SpecialFired,   // special tile TileId at A went off: (Special)Value
        ComboFired,     // two specials swapped at A and B: (Special)Value with (Special)Value2
        BlockHit,       // coral rock at A lost a layer, Value layers left
        Revealed,       // treasure Value (kind index Value2) found; A = its bottom-left cell
    }

    /// <summary>One thing that happened in the logic. Views play these in order; Step groups events that animate together.</summary>
    public sealed class BoardEvent
    {
        public EventKind Kind;
        public int Step;
        public int TileId;
        public int Color;
        public P A, B;
        public int Steps;
        public Dir Dir;
        public int Value, Value2;

        public override string ToString() => $"{Step}:{Kind} t{TileId} {A}->{B} v{Value}/{Value2}";
    }
}
