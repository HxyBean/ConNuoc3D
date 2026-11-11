using System.Collections.Generic;

namespace ConNuoc.Core
{
    public enum HintKeyKind
    {
        /// <summary>The solution needs no Wait and no lever: just the right route.</summary>
        None,
        Wait,
        Lever,
    }

    /// <summary>What the three hint tiers show, all derived from one Solver solution.</summary>
    public sealed class HintPlan
    {
        public bool Solvable { get; }

        /// <summary>The current position cannot be won any more: the plan starts from a reset.</summary>
        public bool FromStart { get; }

        public IReadOnlyList<GameAction> Solution { get; }

        /// <summary>Tier 1: every tile Mây stands on along the solution, in order, starting where the plan starts.</summary>
        public IReadOnlyList<GridPos> Route { get; }

        /// <summary>Tier 2: the first Wait or lever pull of the solution.</summary>
        public HintKeyKind KeyKind { get; }

        /// <summary>For a Wait: the tile Mây waits on. For a pull: the lever tile.</summary>
        public GridPos KeyTile { get; }

        /// <summary>The beat (step number) on which the key action is played.</summary>
        public int KeyBeat { get; }

        /// <summary>How many actions from the plan's start until the key action (0 = right now).</summary>
        public int ActionsBeforeKey { get; }

        public HintPlan(bool solvable, bool fromStart, IReadOnlyList<GameAction> solution, IReadOnlyList<GridPos> route,
            HintKeyKind keyKind, GridPos keyTile, int keyBeat, int actionsBeforeKey)
        {
            Solvable = solvable;
            FromStart = fromStart;
            Solution = solution;
            Route = route;
            KeyKind = keyKind;
            KeyTile = keyTile;
            KeyBeat = keyBeat;
            ActionsBeforeKey = actionsBeforeKey;
        }

        public static readonly HintPlan Unsolvable = new HintPlan(false, false, new GameAction[0], new GridPos[0],
            HintKeyKind.None, default, 0, 0);
    }

    /// <summary>
    /// Builds hints from the Solver's shortest solution from the current state; if the current state can no
    /// longer be won, from the level start instead. Pure, so every tier is unit-testable.
    /// </summary>
    public static class HintPlanner
    {
        public static HintPlan Plan(LevelData level, GameState current)
        {
            var result = Solver.Solve(level, current);
            if (result.Solved) return Describe(level, current, result.Solution, fromStart: false);

            var start = GameState.Initial(level);
            result = Solver.Solve(level, start);
            return result.Solved ? Describe(level, start, result.Solution, fromStart: true) : HintPlan.Unsolvable;
        }

        static HintPlan Describe(LevelData level, GameState from, IReadOnlyList<GameAction> solution, bool fromStart)
        {
            var route = new List<GridPos> { from.Player };
            var keyKind = HintKeyKind.None;
            GridPos keyTile = default;
            int keyBeat = 0, keyIndex = 0;
            var state = from;

            for (int i = 0; i < solution.Count; i++)
            {
                var step = TideRules.Step(state, level, solution[i]);
                if (keyKind == HintKeyKind.None && TryKey(step, solution[i], out keyKind, out keyTile))
                {
                    keyBeat = state.Steps + 1;
                    keyIndex = i;
                }
                state = step.Next;
                if (!route.Contains(state.Player)) route.Add(state.Player);
            }
            return new HintPlan(true, fromStart, solution, route, keyKind, keyTile, keyBeat, keyIndex);
        }

        static bool TryKey(StepResult step, GameAction action, out HintKeyKind kind, out GridPos tile)
        {
            kind = HintKeyKind.None;
            tile = default;
            if (step.Outcome == TurnOutcome.Waited)
            {
                kind = HintKeyKind.Wait;
                tile = step.Previous.Player;
            }
            else if (step.Outcome == TurnOutcome.LeverPulled)
            {
                kind = HintKeyKind.Lever;
                tile = step.Previous.Player.Step(action.Direction);
            }
            return kind != HintKeyKind.None;
        }
    }
}
