using System.Collections.Generic;

namespace ConNuoc.Core
{
    /// <summary>Outcome of <see cref="Solver.Solve(LevelData)"/>.</summary>
    public sealed class SolverResult
    {
        /// <summary>A winning sequence was found.</summary>
        public bool Solved { get; }

        /// <summary>The search stopped at the state limit before finding a solution (result unknown).</summary>
        public bool HitStateLimit { get; }

        /// <summary>Shortest number of beats to win from the start state; -1 when not solved.</summary>
        public int Par { get; }

        /// <summary>One shortest winning sequence of Move/Wait actions (empty when not solved).</summary>
        public IReadOnlyList<GameAction> Solution { get; }

        /// <summary>Distinct situations visited, for the Level Checker.</summary>
        public int StatesExplored { get; }

        SolverResult(bool solved, bool hitLimit, IReadOnlyList<GameAction> solution, int explored)
        {
            Solved = solved;
            HitStateLimit = hitLimit;
            Solution = solution;
            Par = solved ? solution.Count : -1;
            StatesExplored = explored;
        }

        public static SolverResult Found(IReadOnlyList<GameAction> solution, int explored) =>
            new SolverResult(true, false, solution, explored);

        public static SolverResult NotFound(bool hitLimit, int explored) =>
            new SolverResult(false, hitLimit, new GameAction[0], explored);
    }

    /// <summary>
    /// Breadth-first search over game states using <see cref="TideRules"/> itself, so the Solver can
    /// never disagree with the game. Every accepted turn costs one beat, so the first win found is
    /// the shortest (= par, §8). Situations are compared without the step counter.
    /// </summary>
    public static class Solver
    {
        public const int DefaultStateLimit = 1_000_000;

        // Fixed order keeps the returned solution deterministic.
        static readonly GameAction[] Candidates =
            { GameAction.Up, GameAction.Down, GameAction.Left, GameAction.Right, GameAction.Wait };

        public static SolverResult Solve(LevelData level, int stateLimit = DefaultStateLimit) =>
            Solve(level, GameState.Initial(level), stateLimit);

        /// <summary>Shortest win from any state (used later for hints mid-level).</summary>
        public static SolverResult Solve(LevelData level, GameState from, int stateLimit = DefaultStateLimit)
        {
            if (from.Won) return SolverResult.Found(new GameAction[0], 1);

            var nodes = new List<Node> { new Node(from, -1, default) };
            var visited = new HashSet<GameState>(GameState.SameSituation) { from };

            for (int current = 0; current < nodes.Count; current++)
            {
                foreach (var action in Candidates)
                {
                    var result = TideRules.Step(nodes[current].State, level, action);
                    if (!result.SpentBeat || !visited.Add(result.Next)) continue;

                    nodes.Add(new Node(result.Next, current, action));
                    if (result.Won) return SolverResult.Found(PathTo(nodes, nodes.Count - 1), visited.Count);
                    if (visited.Count >= stateLimit) return SolverResult.NotFound(true, visited.Count);
                }
            }

            return SolverResult.NotFound(false, visited.Count);
        }

        static List<GameAction> PathTo(List<Node> nodes, int index)
        {
            var path = new List<GameAction>();
            for (int i = index; nodes[i].Parent >= 0; i = nodes[i].Parent) path.Add(nodes[i].Action);
            path.Reverse();
            return path;
        }

        readonly struct Node
        {
            public readonly GameState State;
            public readonly int Parent;
            public readonly GameAction Action;

            public Node(GameState state, int parent, GameAction action)
            {
                State = state;
                Parent = parent;
                Action = action;
            }
        }
    }
}
