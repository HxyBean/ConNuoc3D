using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Builds the 3D ground of a level (blocks, walls, lighthouse, levers, pearls) and answers
    /// "which tile is under this screen point". Never decides rules.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] BoardStyle style;
        [SerializeField] Transform groundRoot;
        [SerializeField] Transform objectsRoot;
        [Tooltip("Layer of the ground blocks; raycasts for touches only hit it (step 6.1).")]
        [SerializeField] LayerMask boardLayer;

        // ---- State ----
        public LevelData Level { get; private set; }
        public BoardStyle Style => style;
        public BoardMetrics Metrics => style.metrics;

        /// <summary>World-space box around every block, tallest included. Empty before Build.</summary>
        public Bounds WorldBounds { get; private set; }

        // Start / Update removed: the board only changes when GameController calls Build / Show*.

        void OnDrawGizmosSelected()
        {
            if (Level == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(WorldBounds.center, WorldBounds.size);
        }

        // ---- Public API ----
        public void Build(LevelData level)
        {
            Level = level;
            Clear(groundRoot);
            Clear(objectsRoot);
            for (int y = 0; y < level.Height; y++)
            for (int x = 0; x < level.Width; x++)
                SpawnBlock(new GridPos(x, y));
            SpawnRing();
            SpawnLighthouse();
            WorldBounds = ComputeBounds();
        }

        public Vector3 CenterOf(GridPos tile) => transform.TransformPoint(Metrics.CellCenter(tile));

        /// <summary>Centre of the top face of the block on <paramref name="tile"/> (wall or ground).</summary>
        public Vector3 TopOf(GridPos tile) =>
            transform.TransformPoint(Metrics.CellCenter(tile) + Vector3.up * Metrics.BlockTopY(Level, tile));

        public bool TryScreenToTile(Vector2 screenPosition, Camera camera, out GridPos tile)
        {
            tile = default; // TODO 6.1: Physics.Raycast on boardLayer → TileBlock
            return false;
        }

        public void ShowGates(GameState state) { }   // TODO 7.1
        public void ShowPearls(GameState state) { }  // TODO 8.1
        public void ShowPreview(GridPos tile) { }    // TODO 6.2
        public void HidePreview() { }                // TODO 6.2

        // ---- Helpers ----
        void SpawnBlock(GridPos tile)
        {
            int height = Level.HeightAt(tile);
            var block = Instantiate(style.GroundPrefab(height), groundRoot);
            block.name = $"{(height == LevelData.Wall ? "Wall" : "Ground_h" + height)} {tile.X},{tile.Y}";
            block.transform.localPosition = Metrics.CellCenter(tile);
            if (!style.HasOverride(height))
            {
                block.transform.localScale = new Vector3(1f, Metrics.BlockTopY(Level, tile), 1f);
                Paint(block, style.GroundMaterial(height));
            }
            SetLayer(block);
            TileBlockOf(block).Init(tile);
        }

        /// <summary>
        /// Decoration only (owner, NOTES.md stage 3): a ring of wall blocks outside the grid so every level
        /// sits in rock. No collider, no TileBlock, not in WorldBounds: the camera still fits the grid.
        /// </summary>
        void SpawnRing()
        {
            int ring = style.ringTiles;
            for (int y = -ring; y < Level.Height + ring; y++)
            for (int x = -ring; x < Level.Width + ring; x++)
            {
                var tile = new GridPos(x, y);
                if (!Level.InBounds(tile)) SpawnRingBlock(tile);
            }
        }

        void SpawnRingBlock(GridPos tile)
        {
            var block = Instantiate(style.blockPrefab, groundRoot);
            block.name = $"Ring {tile.X},{tile.Y}";
            block.transform.localPosition = Metrics.CellCenter(tile);
            block.transform.localScale = new Vector3(1f, Metrics.WallTopY(Level, tile), 1f);
            Paint(block, style.wallMaterial);
            foreach (var collider in block.GetComponentsInChildren<Collider>()) Destroy(collider);
            if (block.TryGetComponent<TileBlock>(out var tileBlock)) Destroy(tileBlock);
        }

        void SpawnLighthouse()
        {
            var lighthouse = style.lighthousePrefab != null
                ? Instantiate(style.lighthousePrefab, objectsRoot)
                : PlaceholderLighthouse();
            lighthouse.name = "Lighthouse";
            lighthouse.transform.position = TopOf(Level.Goal);
        }

        /// <summary>Until Lighthouse.prefab exists (step 8.1): a white column standing on the H tile.</summary>
        GameObject PlaceholderLighthouse()
        {
            var column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(column.GetComponent<Collider>());
            var pivot = new GameObject();
            pivot.transform.SetParent(objectsRoot, false);
            column.transform.SetParent(pivot.transform, false);
            column.transform.localScale = new Vector3(0.35f, 0.3f, 0.35f);  // cylinder is 2 high: 0.6 tall
            column.transform.localPosition = new Vector3(0f, 0.3f, 0f);      // bottom on the pivot
            return pivot;
        }

        Bounds ComputeBounds()
        {
            float top = 0f;
            for (int y = 0; y < Level.Height; y++)
            for (int x = 0; x < Level.Width; x++)
                top = Mathf.Max(top, Metrics.BlockTopY(Level, new GridPos(x, y)));
            var min = new Vector3(-0.5f, 0f, -(Level.Height - 1) - 0.5f);
            var max = new Vector3(Level.Width - 0.5f, top, 0.5f);
            var bounds = new Bounds(transform.TransformPoint((min + max) / 2f), Vector3.zero);
            bounds.Encapsulate(transform.TransformPoint(min));
            bounds.Encapsulate(transform.TransformPoint(max));
            return bounds;
        }

        void SetLayer(GameObject block)
        {
            int layer = LayerIndex(boardLayer);
            if (layer < 0) return; // mask not set: keep the prefab's own layer
            foreach (var child in block.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        }

        static TileBlock TileBlockOf(GameObject block) =>
            block.TryGetComponent<TileBlock>(out var tileBlock) ? tileBlock : block.AddComponent<TileBlock>();

        static void Paint(GameObject block, Material material)
        {
            if (material == null) return;
            foreach (var renderer in block.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
        }

        static int LayerIndex(LayerMask mask)
        {
            for (int i = 0; i < 32; i++)
                if (mask.value == 1 << i) return i;
            return -1;
        }

        static void Clear(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
        }
    }
}
