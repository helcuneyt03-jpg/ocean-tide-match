using System.Collections.Generic;

namespace Tide.Core
{
    /// <summary>
    /// The level checker's player: always takes the first legal swap it finds. Deliberately weak, so a level it can
    /// win is a level a person can win. Used by the level generator and by tests.
    /// </summary>
    public static class Bot
    {
        /// <summary>Plays until won, lost or out of ideas. Returns the number of swaps made.</summary>
        public static int Play(GameSession s, int maxMoves = 100, List<string> log = null)
        {
            int moves = 0;
            while (moves < maxMoves && s.State == SessionState.Playing)
            {
                var m = MoveFinder.FindMove(s.Board);
                if (m == null) break;
                var ev = s.TrySwap(m.Value.Item1, m.Value.Item2);
                if (log != null) foreach (var e in ev) log.Add(e.ToString());
                moves++;
            }
            return moves;
        }
    }
}
