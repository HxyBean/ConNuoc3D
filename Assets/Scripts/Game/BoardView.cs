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
        [Tooltip("For the preview marker's height: it rests on the water when the tile is flooded.")]
        [SerializeField] WaterView water;
        [Tooltip("On Board/Objects (step 7.2). Empty = no zone borders.")]
        [SerializeField] ZoneBorderView zoneBorders;

        /// <summary>Markers float this far above the ground or water surface.</summary>
        public const float MarkerLift = 0.01f;
        /// <summary>A pearl hovers this far above its tile top (under the surface when the tile is flooded).</summary>
        public const float PearlLift = 0.2f;
        const float RayLength = 1000f;

        // ---- State ----
        GameObject previewMarker;
        LighthouseView lighthouse;
        readonly System.Collections.Generic.List<PearlView> pearls = new System.Collections.Generic.List<PearlView>();
        readonly System.Collections.Generic.List<(LeverView lever, int zone)> levers =
            new System.Collections.Generic.List<(LeverView, int)>();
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
            previewMarker = null;
            for (int y = 0; y < level.Height; y++)
            for (int x = 0; x < level.Width; x++)
                SpawnBlock(new GridPos(x, y));
            SpawnRing();
            SpawnLighthouse();
            SpawnLevers();
            SpawnPearls();
            if (zoneBorders != null) zoneBorders.Build(level);
            WorldBounds = ComputeBounds();
        }

        public Vector3 CenterOf(GridPos tile) => transform.TransformPoint(Metrics.CellCenter(tile));

        /// <summary>Centre of the top face of the block on <paramref name="tile"/> (wall or ground).</summary>
        public Vector3 TopOf(GridPos tile) =>
            transform.TransformPoint(Metrics.CellCenter(tile) + Vector3.up * Metrics.BlockTopY(Level, tile));

        /// <summary>The tile whose block is under the finger: the one the player sees (§7.6). Water has no collider.</summary>
        public bool TryScreenToTile(Vector2 screenPosition, Camera camera, out GridPos tile)
        {
            tile = default;
            if (Level == null || camera == null) return false;
            var ray = camera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out var hit, RayLength, boardLayer, QueryTriggerInteraction.Ignore)) return false;
            var block = hit.collider.GetComponentInParent<TileBlock>();
            if (block == null) return false;
            tile = block.Tile;
            return true;
        }

        /// <summary>Highest visible surface on a tile right now: its block top, or the water over it.</summary>
        public float SurfaceYAt(GridPos tile)
        {
            float top = TopOf(tile).y;
            return water != null ? Mathf.Max(top, water.SurfaceYAt(tile)) : top;
        }

        /// <summary>Levers thrown and padlocked for locked zones; zone borders solid when locked (§7).</summary>
        public void ShowGates(GameState state)
        {
            foreach (var (lever, zone) in levers) lever.SetLocked(state.IsZoneLocked(zone), animate: true);
            if (zoneBorders != null) zoneBorders.Show(state);
        }
        /// <summary>Collected pearls hidden; Undo brings them back (8.1).</summary>
        public void ShowPearls(GameState state)
        {
            for (int i = 0; i < pearls.Count; i++) pearls[i].Show(state.PearlsCollected[i]);
        }

        /// <summary>Win: the lighthouse lamp flashes (8.2).</summary>
        public void FlashLighthouse()
        {
            if (lighthouse != null) lighthouse.Flash();
        }

        public void ShowPreview(GridPos tile)
        {
            if (previewMarker == null) previewMarker = Markers.Spawn(style.previewMarkerPrefab, objectsRoot, "Preview", Markers.PreviewColor);
            previewMarker.transform.position = CenterOf(tile) + Vector3.up * (SurfaceYAt(tile) - transform.position.y + MarkerLift);
            previewMarker.SetActive(true);
        }

        public void HidePreview()
        {
            if (previewMarker != null) previewMarker.SetActive(false);
        }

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
            var tower = style.lighthousePrefab != null
                ? Instantiate(style.lighthousePrefab, objectsRoot)
                : PlaceholderLighthouse();
            tower.name = "Lighthouse";
            tower.transform.position = TopOf(Level.Goal);
            lighthouse = tower.GetComponentInChildren<LighthouseView>();
        }

        void SpawnPearls()
        {
            pearls.Clear();
            for (int i = 0; i < Level.Pearls.Count; i++)
            {
                var tile = Level.Pearls[i];
                var pearl = style.pearlPrefab != null ? Instantiate(style.pearlPrefab, objectsRoot) : PlaceholderPearl();
                pearl.name = $"Pearl {tile.X},{tile.Y}";
                pearl.transform.position = TopOf(tile) + transform.up * PearlLift;
                var view = pearl.GetComponent<PearlView>();
                pearls.Add(view != null ? view : pearl.AddComponent<PearlView>());
            }
        }

        /// <summary>Until Pearl.prefab exists (step 8.1): a small ivory sphere.</summary>
        GameObject PlaceholderPearl()
        {
            var pearl = Part(PrimitiveType.Sphere, objectsRoot, Vector3.zero, Vector3.one * 0.25f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.98f, 0.95f, 0.86f));
            pearl.SetPropertyBlock(block);
            return pearl.gameObject;
        }

        void SpawnLevers()
        {
            levers.Clear();
            foreach (var gate in Level.Gates)
            {
                var lever = style.leverPrefab != null ? Instantiate(style.leverPrefab, objectsRoot) : PlaceholderLever();
                lever.name = $"Lever {gate.ZoneName} {gate.Lever.X},{gate.Lever.Y}";
                lever.transform.position = TopOf(gate.Lever);
                var view = lever.GetComponent<LeverView>();
                if (view == null) { Debug.LogWarning("[ConNuoc] leverPrefab has no LeverView.", lever); continue; }
                view.SetZoneColor(style.ZoneColor(gate.ZoneIndex));
                levers.Add((view, gate.ZoneIndex));
            }
        }

        /// <summary>Until Lever.prefab exists (step 7.1): a post, a handle that tilts, a padlock cube.</summary>
        GameObject PlaceholderLever()
        {
            var root = new GameObject();
            root.transform.SetParent(objectsRoot, false);
            var post = Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.05f, 0.3f));
            var pivot = new GameObject("Handle").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, 0.1f, 0f);
            var stick = Part(PrimitiveType.Cube, pivot, new Vector3(0f, 0.2f, 0f), new Vector3(0.06f, 0.4f, 0.06f));
            var padlock = Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.25f, -0.22f), new Vector3(0.16f, 0.16f, 0.06f));
            root.AddComponent<LeverView>().Configure(pivot, padlock.gameObject, new[] { post, stick });
            return root;
        }

        static Renderer Part(PrimitiveType shape, Transform parent, Vector3 position, Vector3 scale)
        {
            var part = GameObject.CreatePrimitive(shape);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            return part.GetComponent<Renderer>();
        }

        /// <summary>Until Lighthouse.prefab exists (step 8.1): a white column, a lamp and a point light on the H tile.</summary>
        GameObject PlaceholderLighthouse()
        {
            var pivot = new GameObject();
            pivot.transform.SetParent(objectsRoot, false);
            Part(PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.35f, 0.3f, 0.35f)); // 0.6 tall
            var lamp = Part(PrimitiveType.Sphere, pivot.transform, new Vector3(0f, 0.72f, 0f), Vector3.one * 0.26f);
            var light = new GameObject("Beacon").AddComponent<Light>();
            light.transform.SetParent(pivot.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            light.type = LightType.Point;
            light.range = 2.5f;
            light.color = new Color(1f, 0.9f, 0.6f);
            pivot.AddComponent<LighthouseView>().Configure(light, lamp);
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
