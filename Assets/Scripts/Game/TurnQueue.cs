using ConNuoc.Core;

namespace ConNuoc.Game
{
    public enum QueueDecision
    {
        /// <summary>Execute now.</summary>
        RunNow,

        /// <summary>Execute now after finishing any running animation instantly (Undo/Reset, §9).</summary>
        RunNowInterrupting,

        /// <summary>Held in the single slot until the running animation ends.</summary>
        Queued,

        /// <summary>Thrown away: the slot is full, or a swept wave is playing.</summary>
        Dropped,
    }

    /// <summary>
    /// Turn pacing of §9 (pure): while a 0.2 s turn animation plays, keep at most one pending Move/Wait;
    /// further ones are dropped. Undo/Reset clear the slot and interrupt. During the 0.3 s swept wave
    /// nothing new is accepted.
    /// </summary>
    public sealed class TurnQueue
    {
        GameAction? pending;

        public bool IsAnimating { get; private set; }
        public bool IsLocked { get; private set; }
        public bool HasPending => pending.HasValue;

        public QueueDecision Submit(GameAction action)
        {
            if (IsLocked) return QueueDecision.Dropped;
            if (action.Kind == ActionKind.Undo || action.Kind == ActionKind.Reset)
            {
                pending = null;
                return IsAnimating ? QueueDecision.RunNowInterrupting : QueueDecision.RunNow;
            }
            if (!action.AdvancesTide || !IsAnimating) return QueueDecision.RunNow; // Hint never waits
            if (pending.HasValue) return QueueDecision.Dropped;
            pending = action;
            return QueueDecision.Queued;
        }

        /// <summary>A normal turn animation started: one more Move/Wait may queue.</summary>
        public void BeginTurnAnimation() => IsAnimating = true;

        /// <summary>A swept wave started: drop everything until it ends.</summary>
        public void BeginSweptAnimation()
        {
            IsAnimating = true;
            IsLocked = true;
            pending = null;
        }

        /// <summary>The animation ended (or was skipped). Returns the queued action to run next, if any.</summary>
        public bool Finish(out GameAction next)
        {
            IsAnimating = false;
            IsLocked = false;
            next = pending ?? default;
            bool has = pending.HasValue;
            pending = null;
            return has;
        }

        public void Clear()
        {
            IsAnimating = false;
            IsLocked = false;
            pending = null;
        }
    }
}
