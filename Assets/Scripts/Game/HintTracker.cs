namespace ConNuoc.Game
{
    /// <summary>
    /// When hints open (§9, owner decision): the Hint button becomes available after 2 minutes of play in
    /// the level or 5 resets; each press then opens the next tier (1 → 2 → 3). Opened tiers stay open until
    /// the level is left. Pure: play time is passed in.
    /// </summary>
    public sealed class HintTracker
    {
        public const float UnlockSeconds = 120f;
        public const int UnlockResets = 5;
        public const int MaxTier = 3;

        float playedSeconds;
        int resets;

        /// <summary>0 = no hint opened yet, else the highest tier opened.</summary>
        public int Tier { get; private set; }

        public bool IsAvailable => playedSeconds >= UnlockSeconds || resets >= UnlockResets;

        public float SecondsUntilAvailable => IsAvailable ? 0f : UnlockSeconds - playedSeconds;
        public int ResetsUntilAvailable => IsAvailable ? 0 : UnlockResets - resets;

        public void AddPlayTime(float seconds)
        {
            if (seconds > 0f) playedSeconds += seconds;
        }

        public void RecordReset() => resets++;

        /// <summary>Opens the next tier if hints are available. Returns the tier to show (0 = not available yet).</summary>
        public int Advance()
        {
            if (!IsAvailable) return 0;
            if (Tier < MaxTier) Tier++;
            return Tier;
        }
    }
}
