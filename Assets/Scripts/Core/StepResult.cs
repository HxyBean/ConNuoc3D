using System;
using System.Collections.Generic;

namespace ConNuoc.Core
{
    public enum TurnOutcome
    {
        /// <summary>Not a turn (Undo/Reset/Hint, or the level is already won). Nothing changed.</summary>
        Ignored,

        /// <summary>Move into '#' or off the grid: no beat spent, the player just bumps (§4 note).</summary>
        Blocked,

        /// <summary>The player would end on a flooded tile: the turn is cancelled (§4.5).</summary>
        Swept,

        Moved,
        Waited,

        /// <summary>Move toward an adjacent lever: Mây stays put, the zone locks or unlocks, one beat spent (§7).</summary>
        LeverPulled,

        /// <summary>Undo restored the previous snapshot (no beat spent; set by <see cref="LevelSession"/>).</summary>
        Undone,

        /// <summary>Reset returned to the level start (no beat spent; set by <see cref="LevelSession"/>).</summary>
        Restarted,
    }

    /// <summary>What the view should animate for a turn, in order.</summary>
    public enum TurnEvent
    {
        PlayerBumped,
        PlayerMoved,

        /// <summary>The floating raft under Mây followed her into a flooded tile (§6).</summary>
        RaftMoved,

        PlayerWaited,

        /// <summary>A lever was pulled: its zone locked or rejoined the shared tide (§7).</summary>
        LeverPulled,

        TideChanged,

        /// <summary>Mây picked up a pearl this turn (§8).</summary>
        PearlCollected,

        Swept,
        Won,
    }

    /// <summary>The result of <see cref="TideRules.Step"/>.</summary>
    public sealed class StepResult
    {
        static readonly TurnEvent[] NoEvents = Array.Empty<TurnEvent>();

        public TurnOutcome Outcome { get; }

        /// <summary>State before the action.</summary>
        public GameState Previous { get; }

        /// <summary>State after the action. Equal to <see cref="Previous"/> unless a beat was spent.</summary>
        public GameState Next { get; }

        /// <summary>
        /// For a swept turn: the state the turn would have produced (player on the flooded tile,
        /// tide already changed), so the view can show why it was refused. Otherwise null.
        /// </summary>
        public GameState Attempted { get; }

        public IReadOnlyList<TurnEvent> Events { get; }

        public bool Swept => Outcome == TurnOutcome.Swept;
        public bool Blocked => Outcome == TurnOutcome.Blocked;
        public bool SpentBeat =>
            Outcome == TurnOutcome.Moved || Outcome == TurnOutcome.Waited || Outcome == TurnOutcome.LeverPulled;
        public bool Won => SpentBeat && Next.Won;

        StepResult(TurnOutcome outcome, GameState previous, GameState next, GameState attempted,
            IReadOnlyList<TurnEvent> events)
        {
            Outcome = outcome;
            Previous = previous;
            Next = next;
            Attempted = attempted;
            Events = events;
        }

        public static StepResult Ignored(GameState state) =>
            new StepResult(TurnOutcome.Ignored, state, state, null, NoEvents);

        public static StepResult Bumped(GameState state) =>
            new StepResult(TurnOutcome.Blocked, state, state, null, new[] { TurnEvent.PlayerBumped });

        public static StepResult SweptAway(GameState state, GameState attempted, TurnEvent moveEvent) =>
            new StepResult(TurnOutcome.Swept, state, state, attempted,
                new[] { moveEvent, TurnEvent.TideChanged, TurnEvent.Swept });

        public static StepResult Accepted(TurnOutcome outcome, GameState previous, GameState next,
            IReadOnlyList<TurnEvent> events) =>
            new StepResult(outcome, previous, next, null, events);

        /// <summary>Undo or Reset: the view snaps straight to <paramref name="next"/> (§9).</summary>
        public static StepResult Rewound(TurnOutcome outcome, GameState previous, GameState next) =>
            new StepResult(outcome, previous, next, null, NoEvents);
    }
}
