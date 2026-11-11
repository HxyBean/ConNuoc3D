namespace ConNuoc.Core
{
    /// <summary>
    /// One play-through of a level: current state, undo stack and action log kept in step.
    /// Turns go through <see cref="TideRules"/>; Undo/Reset/Hint are handled here and never spend a beat.
    /// Pure C#, so the GameController and the tests drive it the same way.
    /// </summary>
    public sealed class LevelSession
    {
        public LevelData Level { get; }
        public GameState State { get; private set; }
        public UndoStack Undo { get; } = new UndoStack();
        public ActionLog Log { get; } = new ActionLog();

        public LevelSession(LevelData level)
        {
            Level = level;
            State = GameState.Initial(level);
        }

        public StepResult Apply(GameAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.Undo: return UndoLastTurn();
                case ActionKind.Reset: return Restart();
                case ActionKind.Hint: return StepResult.Ignored(State); // hints are a UI feature, no beat
                default: return TakeTurn(action);
            }
        }

        StepResult TakeTurn(GameAction action)
        {
            var result = TideRules.Step(State, Level, action);
            if (!result.SpentBeat) return result; // blocked, swept or ignored: nothing recorded

            Undo.Push(State);
            Log.Append(action);
            State = result.Next;
            return result;
        }

        StepResult UndoLastTurn()
        {
            var before = State;
            if (!Undo.TryPop(out var restored)) return StepResult.Ignored(State);

            Log.RemoveLast();
            State = restored;
            return StepResult.Rewound(TurnOutcome.Undone, before, restored);
        }

        StepResult Restart()
        {
            var before = State;
            Undo.Clear();
            Log.Clear();
            State = GameState.Initial(Level);
            return StepResult.Rewound(TurnOutcome.Restarted, before, State);
        }
    }
}
