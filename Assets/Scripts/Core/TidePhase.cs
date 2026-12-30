using System;

namespace ConNuoc.Core
{
    /// <summary>
    /// The shared tide: a level 0..3 plus the direction of the next change.
    /// Ping-pong cycle of 6 beats: 0 → 1 → 2 → 3 → 2 → 1 → 0 → … (CORE_MECHANICS §3).
    /// </summary>
    public readonly struct TidePhase : IEquatable<TidePhase>
    {
        public const int Lowest = 0;
        public const int Highest = 3;
        public const int CycleLength = 6;

        public readonly int Level;

        /// <summary>True when the next beat raises the water.</summary>
        public readonly bool Rising;

        public TidePhase(int level, bool rising)
        {
            if (level < Lowest || level > Highest)
                throw new ArgumentOutOfRangeException(nameof(level), level, "Tide level must be 0..3.");
            Level = level;
            Rising = TurnAroundAtExtremes(level, rising);
        }

        /// <summary>The phase one beat later.</summary>
        public TidePhase Next() => new TidePhase(Rising ? Level + 1 : Level - 1, Rising);

        public TidePhase Advance(int beats)
        {
            var phase = this;
            for (int i = 0; i < beats; i++) phase = phase.Next();
            return phase;
        }

        // At 3 the tide can only fall and at 0 it can only rise, whatever was declared
        // (e.g. "phase: 3 up" means falling next). See NOTES.md.
        static bool TurnAroundAtExtremes(int level, bool rising)
        {
            if (level == Highest) return false;
            if (level == Lowest) return true;
            return rising;
        }

        public bool Equals(TidePhase other) => Level == other.Level && Rising == other.Rising;
        public override bool Equals(object obj) => obj is TidePhase other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Level, Rising);
        public static bool operator ==(TidePhase a, TidePhase b) => a.Equals(b);
        public static bool operator !=(TidePhase a, TidePhase b) => !a.Equals(b);
        public override string ToString() => $"{Level} {(Rising ? "up" : "down")}";
    }
}
