using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>On every ground block, so a raycast from a touch knows which tile it hit.</summary>
    public class TileBlock : MonoBehaviour
    {
        // ---- State ----
        public GridPos Tile { get; private set; }

        // Start / Update removed: a block only stores its tile.

        // ---- Public API ----
        public void Init(GridPos tile) => Tile = tile;
    }
}
