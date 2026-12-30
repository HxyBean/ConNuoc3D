using System;

namespace ConNuoc.Core
{
    public enum ActionKind { Move, Wait, Undo, Reset, Hint }

    /// <summary>
    /// The only vocabulary Core understands (CORE_MECHANICS §9). Every input device maps to one of these.
    /// </summary>
    public readonly struct GameAction : IEquatable<GameAction>
    {
        public readonly ActionKind Kind;

        /// <summary>Only meaningful when Kind is Move.</summary>
        public readonly Direction Direction;

        GameAction(ActionKind kind, Direction direction)
        {
            Kind = kind;
            Direction = direction;
        }

        public static GameAction Move(Direction direction) => new GameAction(ActionKind.Move, direction);
        public static readonly GameAction Wait = new GameAction(ActionKind.Wait, default);
        public static readonly GameAction Undo = new GameAction(ActionKind.Undo, default);
        public static readonly GameAction Reset = new GameAction(ActionKind.Reset, default);
        public static readonly GameAction Hint = new GameAction(ActionKind.Hint, default);

        public static readonly GameAction Up = Move(Direction.Up);
        public static readonly GameAction Down = Move(Direction.Down);
        public static readonly GameAction Left = Move(Direction.Left);
        public static readonly GameAction Right = Move(Direction.Right);

        /// <summary>Move and Wait cost one tide beat; Undo/Reset/Hint never do (§3).</summary>
        public bool AdvancesTide => Kind == ActionKind.Move || Kind == ActionKind.Wait;

        public bool Equals(GameAction other) =>
            Kind == other.Kind && (Kind != ActionKind.Move || Direction == other.Direction);

        public override bool Equals(object obj) => obj is GameAction other && Equals(other);
        public override int GetHashCode() => Kind == ActionKind.Move ? HashCode.Combine(Kind, Direction) : (int)Kind;
        public static bool operator ==(GameAction a, GameAction b) => a.Equals(b);
        public static bool operator !=(GameAction a, GameAction b) => !a.Equals(b);
        public override string ToString() => Kind == ActionKind.Move ? $"Move({Direction})" : Kind.ToString();
    }
}
