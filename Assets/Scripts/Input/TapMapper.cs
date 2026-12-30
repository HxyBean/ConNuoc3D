using ConNuoc.Core;

namespace ConNuoc.Input
{
    public enum TapKind
    {
        /// <summary>Nothing happens (outside the board, or on Mây: Wait is button-only, §5).</summary>
        None,

        /// <summary>Adjacent tile: a Move toward it (§9).</summary>
        Move,

        /// <summary>Non-adjacent tile: only a quick 6-beat preview, never pathfinding (§9).</summary>
        Preview,
    }

    public readonly struct TapResult
    {
        public readonly TapKind Kind;
        public readonly GridPos Tile;
        public readonly GameAction Action;

        TapResult(TapKind kind, GridPos tile, GameAction action)
        {
            Kind = kind;
            Tile = tile;
            Action = action;
        }

        public static readonly TapResult None = new TapResult(TapKind.None, default, default);
        public static TapResult Move(GridPos tile, Direction d) => new TapResult(TapKind.Move, tile, GameAction.Move(d));
        public static TapResult Preview(GridPos tile) => new TapResult(TapKind.Preview, tile, default);
    }

    /// <summary>Turns a tap on a tile into a Move or a preview request.</summary>
    public static class TapMapper
    {
        public static TapResult Map(GridPos tapped, GridPos player, bool insideBoard)
        {
            if (!insideBoard || tapped == player) return TapResult.None;
            var direction = GestureMath.DirectionTo(player, tapped);
            return direction.HasValue ? TapResult.Move(tapped, direction.Value) : TapResult.Preview(tapped);
        }
    }
}
