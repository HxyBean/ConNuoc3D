using System.Collections.Generic;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>Thin bars along each zone's outer edges, at the zone's water surface; faint when open, solid when locked.</summary>
    public class ZoneBorderView : MonoBehaviour
    {
        public const float OpenAlpha = 0.35f;
        const float BarHeight = 0.04f;
        const float OpenThickness = 0.04f;
        const float LockedThickness = 0.08f;
        const float OpenDarken = 0.55f; // placeholder bars are opaque: an open zone is also drawn darker
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // ---- Inspector ----
        [SerializeField] BoardView board;
        [Tooltip("Optional: a 1 × 1 × 1 cube (pivot in the middle) with a transparent material. Empty = placeholder cube.")]
        [SerializeField] GameObject barPrefab;

        // ---- State ----
        readonly List<Bar> bars = new List<Bar>();
        MaterialPropertyBlock block;

        // LateUpdate runs after WaterView moved the surface this frame
        void LateUpdate()
        {
            foreach (var bar in bars) Place(bar);
        }

        // ---- Public API ----
        public void Build(LevelData level)
        {
            foreach (var bar in bars) if (bar.Transform != null) Destroy(bar.Transform.gameObject);
            bars.Clear();
            for (int z = 0; z < level.Zones.Count; z++)
                foreach (var (tile, direction) in OuterEdges(level, z))
                    bars.Add(new Bar(SpawnBar(level.Zones[z].Name), z, tile, direction));
        }

        public void Show(GameState state)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var bar in bars)
            {
                bar.Locked = state.IsZoneLocked(bar.Zone);
                Tint(bar, board.Style.ZoneColor(bar.Zone));
                Place(bar);
            }
        }

        /// <summary>Edges of zone tiles whose neighbour (in that direction) is not in the same zone.</summary>
        public static List<(GridPos tile, Direction side)> OuterEdges(LevelData level, int zone)
        {
            var edges = new List<(GridPos, Direction)>();
            foreach (var tile in level.Zones[zone].Tiles)
                foreach (Direction side in System.Enum.GetValues(typeof(Direction)))
                {
                    var next = tile.Step(side);
                    bool sameZone = level.InBounds(next) && level.ZoneIndexAt(next) == zone;
                    if (!sameZone) edges.Add((tile, side));
                }
            return edges;
        }

        // ---- Helpers ----
        Transform SpawnBar(string zoneName)
        {
            GameObject bar;
            if (barPrefab != null) bar = Instantiate(barPrefab, transform);
            else
            {
                bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(bar.GetComponent<Collider>());
                bar.transform.SetParent(transform, false);
                bar.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            bar.name = $"Zone {zoneName} border";
            return bar.transform;
        }

        /// <summary>On the edge of the tile, lying on its surface (water or ground), thicker when locked.</summary>
        void Place(Bar bar)
        {
            var centre = board.CenterOf(bar.Tile);
            var edge = board.CenterOf(bar.Tile.Step(bar.Side)) - centre; // one tile toward the side
            centre += edge * 0.5f;
            centre.y = board.SurfaceYAt(bar.Tile) + BarHeight / 2f;
            float thickness = bar.Locked ? LockedThickness : OpenThickness;
            bool alongX = Mathf.Abs(edge.x) < 0.5f; // an Up/Down edge runs along X
            bar.Transform.position = centre;
            bar.Transform.localScale = alongX ? new Vector3(1f, BarHeight, thickness) : new Vector3(thickness, BarHeight, 1f);
        }

        void Tint(Bar bar, Color zoneColor)
        {
            var color = bar.Locked ? zoneColor : Color.Lerp(Color.black, zoneColor, OpenDarken);
            color.a = bar.Locked ? 1f : OpenAlpha;
            var renderer = bar.Transform.GetComponentInChildren<Renderer>();
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(block);
        }

        sealed class Bar
        {
            public readonly Transform Transform;
            public readonly int Zone;
            public readonly GridPos Tile;
            public readonly Direction Side;
            public bool Locked;

            public Bar(Transform transform, int zone, GridPos tile, Direction side)
            {
                Transform = transform;
                Zone = zone;
                Tile = tile;
                Side = side;
            }
        }
    }
}
