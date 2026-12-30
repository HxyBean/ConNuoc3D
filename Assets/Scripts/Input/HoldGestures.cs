namespace ConNuoc.Input
{
    /// <summary>
    /// Reset button logic (§9): fires only after being held for the full duration; a quick tap only
    /// asks the HUD to show "hold to restart". Pure: time is passed in.
    /// </summary>
    public sealed class HoldToConfirm
    {
        public const float DefaultSeconds = 0.6f;

        readonly float duration;
        float pressedAt;
        bool holding;
        bool fired;

        public HoldToConfirm(float duration = DefaultSeconds) => this.duration = duration;

        public bool IsHolding => holding;

        public void Press(float time)
        {
            holding = true;
            fired = false;
            pressedAt = time;
        }

        /// <summary>0..1 for the progress ring; 0 when not held.</summary>
        public float Progress(float time) => holding ? Clamp01((time - pressedAt) / duration) : 0f;

        /// <summary>True exactly once, on the tick when the hold reaches the full duration.</summary>
        public bool Tick(float time)
        {
            if (!holding || fired || time - pressedAt < duration) return false;
            fired = true;
            return true;
        }

        /// <summary>Returns true when this release was a short tap (released before the hold confirmed).</summary>
        public bool Release()
        {
            if (!holding) return false;
            holding = false;
            return !fired;
        }

        /// <summary>The finger left the button: cancel without firing or hinting.</summary>
        public void Cancel() => holding = false;

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// Undo button logic (§9): one action on press, then another every <see cref="DefaultInterval"/>
    /// seconds while held. Pure: time is passed in.
    /// </summary>
    public sealed class HoldToRepeat
    {
        public const float DefaultInterval = 0.15f;

        readonly float interval;
        float nextFireAt;
        bool holding;

        public HoldToRepeat(float interval = DefaultInterval) => this.interval = interval;

        public bool IsHolding => holding;

        /// <summary>Always fires once immediately.</summary>
        public int Press(float time)
        {
            holding = true;
            nextFireAt = time + interval;
            return 1;
        }

        /// <summary>How many repeats are due since the last tick (0 when not held).</summary>
        public int Tick(float time)
        {
            if (!holding) return 0;
            int count = 0;
            while (time >= nextFireAt)
            {
                count++;
                nextFireAt += interval;
            }
            return count;
        }

        public void Release() => holding = false;
    }
}
