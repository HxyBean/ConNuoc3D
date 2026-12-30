using System;
using System.Collections.Generic;
using System.Text;

namespace ConNuoc.Core
{
    /// <summary>
    /// The Move/Wait actions that built the current state, oldest first. Undo removes the last entry
    /// and Reset clears it, so the log always has exactly as many entries as the undo stack has
    /// snapshots. Saved on app pause and replayed to restore a level (§10).
    /// Text form: one letter per action, U D L R for moves and W for Wait (e.g. "DDRWRRRUU").
    /// </summary>
    public sealed class ActionLog
    {
        readonly List<GameAction> actions = new List<GameAction>();

        public IReadOnlyList<GameAction> Actions => actions;
        public int Count => actions.Count;

        public void Append(GameAction action)
        {
            if (!action.AdvancesTide)
                throw new ArgumentException($"Only Move and Wait are logged, not {action}.", nameof(action));
            actions.Add(action);
        }

        public void RemoveLast()
        {
            if (actions.Count > 0) actions.RemoveAt(actions.Count - 1);
        }

        public void Clear() => actions.Clear();

        /// <summary>Rebuilds the state and undo stack by running every action through the rules again.</summary>
        public static LevelSession Replay(LevelData level, IEnumerable<GameAction> actions)
        {
            var session = new LevelSession(level);
            foreach (var action in actions) session.Apply(action);
            return session;
        }

        public string Serialize()
        {
            var sb = new StringBuilder(actions.Count);
            foreach (var action in actions) sb.Append(ToLetter(action));
            return sb.ToString();
        }

        public static List<GameAction> Deserialize(string text)
        {
            var result = new List<GameAction>();
            for (int i = 0; i < (text ?? string.Empty).Length; i++)
                result.Add(FromLetter(text[i], i));
            return result;
        }

        static char ToLetter(GameAction action)
        {
            if (action.Kind == ActionKind.Wait) return 'W';
            switch (action.Direction)
            {
                case Direction.Up: return 'U';
                case Direction.Down: return 'D';
                case Direction.Left: return 'L';
                default: return 'R';
            }
        }

        static GameAction FromLetter(char letter, int index)
        {
            switch (letter)
            {
                case 'U': return GameAction.Up;
                case 'D': return GameAction.Down;
                case 'L': return GameAction.Left;
                case 'R': return GameAction.Right;
                case 'W': return GameAction.Wait;
                default: throw new FormatException($"Action log has unknown letter '{letter}' at position {index}.");
            }
        }
    }
}
