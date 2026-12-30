using System.Collections.Generic;

namespace ConNuoc.Core
{
    /// <summary>Snapshots taken before each accepted turn. Undo never spends a beat (§3).</summary>
    public sealed class UndoStack
    {
        readonly Stack<GameState> states = new Stack<GameState>();

        public int Count => states.Count;

        public void Push(GameState state) => states.Push(state);

        public bool TryPop(out GameState state)
        {
            if (states.Count == 0)
            {
                state = null;
                return false;
            }

            state = states.Pop();
            return true;
        }

        public void Clear() => states.Clear();
    }
}
