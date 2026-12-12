using Tide.Core;
using UnityEngine;

namespace Tide.View
{
    /// <summary>Pure maths for board input, kept out of GameController so it can be tested.</summary>
    public static class SwipeMath
    {
        /// <summary>How far (in cells) a finger must move before it counts as a swipe.</summary>
        public const float Threshold = 0.35f;

        /// <summary>The cell under a point given in board space (board centred on its root).</summary>
        public static P CellAt(Vector2 local, int w, int h) =>
            new P(Mathf.RoundToInt(local.x + (w - 1) / 2f), Mathf.RoundToInt(local.y + (h - 1) / 2f));

        /// <summary>The neighbour step for a drag, or null while the drag is still too short. The longer axis wins.</summary>
        public static P? Direction(Vector2 delta, float threshold = Threshold)
        {
            if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) < threshold) return null;
            return Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? new P(delta.x > 0 ? 1 : -1, 0) : new P(0, delta.y > 0 ? 1 : -1);
        }
    }
}
