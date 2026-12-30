using System;

namespace ConNuoc.Core
{
    /// <summary>The four move directions. Up is y - 1 (origin is the top-left tile).</summary>
    public enum Direction { Up, Down, Left, Right }

    /// <summary>A tile coordinate: x to the right, y downwards, (0,0) at the top-left.</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int X;
        public readonly int Y;

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public GridPos Step(Direction direction) => this + Offset(direction);

        public bool IsAdjacentTo(GridPos other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y) == 1;

        public static GridPos Offset(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return new GridPos(0, -1);
                case Direction.Down: return new GridPos(0, 1);
                case Direction.Left: return new GridPos(-1, 0);
                case Direction.Right: return new GridPos(1, 0);
                default: throw new ArgumentOutOfRangeException(nameof(direction), direction, null);
            }
        }

        public static GridPos operator +(GridPos a, GridPos b) => new GridPos(a.X + b.X, a.Y + b.Y);
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);

        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X},{Y})";
    }
}
