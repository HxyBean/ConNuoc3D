using System;
using ConNuoc.Core;

namespace ConNuoc.Input
{
    /// <summary>Pure gesture maths (no UnityEngine), so it can be unit-tested. Screen space: +y is up.</summary>
    public static class GestureMath
    {
        /// <summary>Used when the device reports dpi 0 (Android baseline density).</summary>
        public const float FallbackDpi = 160f;

        public const float SwipeThresholdDp = 40f;
        public const float LongPressSeconds = 0.35f;

        public static float DpToPixels(float dp, float dpi) => dp * (dpi > 0f ? dpi : FallbackDpi) / 160f;

        /// <summary>
        /// A swipe of length ≥ threshold moves along its dominant axis; shorter swipes give null.
        /// An exact diagonal counts as horizontal.
        /// </summary>
        public static Direction? ClassifySwipe(float dx, float dy, float thresholdPixels)
        {
            if (Math.Sqrt(dx * dx + dy * dy) < thresholdPixels) return null;
            if (Math.Abs(dx) >= Math.Abs(dy)) return dx > 0f ? Direction.Right : Direction.Left;
            return dy > 0f ? Direction.Up : Direction.Down;
        }

        /// <summary>Direction from one tile to an adjacent tile, or null if they are not 4-neighbours.</summary>
        public static Direction? DirectionTo(GridPos from, GridPos to)
        {
            if (!from.IsAdjacentTo(to)) return null;
            if (to.X > from.X) return Direction.Right;
            if (to.X < from.X) return Direction.Left;
            return to.Y < from.Y ? Direction.Up : Direction.Down;
        }
    }
}
