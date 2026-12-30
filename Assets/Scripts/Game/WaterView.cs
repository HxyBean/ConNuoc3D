using System.Collections.Generic;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// One body of water for the shared tide plus one per zone; each rises or falls to its level
    /// in RiseSeconds. Tiles under the surface read as flooded (BoardMetrics).
    /// </summary>
    public class WaterView : MonoBehaviour
    {
        /// <summary>Same as one turn (PlayerView.MoveSeconds), so the next queued turn starts on still water (NOTES.md, step 0.5).</summary>
        public const float RiseSeconds = 0.2f;
        public const int SharedBody = 0;
        public const int NoBody = -1;
        /// <summary>
        /// Water cells are a hair wider than the touching ground blocks, so a cell's sides never lie in the
        /// same plane as the block inside it (no z-fighting flicker). 0.002 is far below one pixel.
        /// </summary>
        public const float CellWidth = 1.002f;

        // ---- Inspector ----
        [SerializeField] BoardView board;
        [Header("Effects (step 8.2)")]
        [SerializeField] Ripples ripples;
        [SerializeField] bool splashWhenSwept = true;
        [SerializeField] Color splashColor = new Color(0.85f, 0.95f, 1f, 0.9f);

        // ---- State ----
        readonly List<WaterBody> bodies = new List<WaterBody>();
        int[] bodyOfTile = new int[0];
        LevelData level;
        float animationStart;
        public bool IsAnimating { get; private set; }

        // Update is called once per frame
        void Update()
        {
            if (!IsAnimating) return;
            float t = Mathf.Clamp01((Time.unscaledTime - animationStart) / RiseSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            foreach (var body in bodies) body.Set(Mathf.Lerp(body.From, body.To, eased));
            if (t >= 1f) IsAnimating = false;
        }

        // ---- Public API ----
        public void Build(LevelData levelData)
        {
            level = levelData;
            Clear();
            for (int i = 0; i <= level.Zones.Count; i++) bodies.Add(new WaterBody());
            bodyOfTile = new int[level.Width * level.Height];
            for (int y = 0; y < level.Height; y++)
            for (int x = 0; x < level.Width; x++)
                AddCell(new GridPos(x, y));
            IsAnimating = false;
        }

        /// <summary>Moves every body toward the water level <paramref name="state"/> has there (TideRules.WaterLevelAt).</summary>
        public void Show(GameState state, bool animate)
        {
            foreach (var body in bodies)
            {
                if (body.IsEmpty) continue;
                body.From = body.Current;
                body.To = board.Metrics.WaterY(TideRules.WaterLevelAt(state, level, body.Sample));
                if (!animate) body.Set(body.To);
            }
            animationStart = Time.unscaledTime;
            IsAnimating = animate;
        }

        public void FinishNow()
        {
            foreach (var body in bodies) body.Set(body.To);
            IsAnimating = false;
        }

        /// <summary>Swept turn: a ring spreading on the water Mây would have stood in (its "would-be" level).</summary>
        public void Splash(GameState attempted, GridPos tile)
        {
            if (!splashWhenSwept || ripples == null) return;
            float surface = board.Metrics.WaterY(TideRules.WaterLevelAt(attempted, level, tile));
            var centre = board.CenterOf(tile) + board.transform.up * (surface + 0.01f);
            ripples.Spawn(centre, 0.1f, 0.7f, 0.6f, splashColor, 0.05f);
        }

        /// <summary>Surface height (world Y) at a tile right now, also mid-animation, for markers and borders. Walls: their top.</summary>
        public float SurfaceYAt(GridPos tile)
        {
            int body = bodyOfTile[tile.Y * level.Width + tile.X];
            float localY = body == NoBody ? board.Metrics.BlockTopY(level, tile) : bodies[body].Current;
            return transform.TransformPoint(0f, localY, 0f).y;
        }

        /// <summary>Which body of water covers a tile: the shared tide, its zone's (index + 1), or none on a wall.</summary>
        public static int BodyIndexOf(LevelData level, GridPos tile)
        {
            if (level.IsWall(tile)) return NoBody;
            int zone = level.ZoneIndexAt(tile);
            return zone == LevelData.NoZone ? SharedBody : zone + 1;
        }

        // ---- Helpers ----
        void AddCell(GridPos tile)
        {
            int body = BodyIndexOf(level, tile);
            bodyOfTile[tile.Y * level.Width + tile.X] = body;
            if (body == NoBody) return; // walls never flood: no water on them
            var cell = Instantiate(board.Style.waterCellPrefab, transform);
            cell.name = $"Water {tile.X},{tile.Y}";
            cell.transform.localPosition = board.Metrics.CellCenter(tile);
            bodies[body].Add(cell.transform, tile);
        }

        void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            bodies.Clear();
        }

        /// <summary>The cells of one body share a surface; each cell is scaled from Y = 0 up to it.</summary>
        sealed class WaterBody
        {
            readonly List<Transform> cells = new List<Transform>();
            public GridPos Sample { get; private set; }
            public float From, To, Current;
            public bool IsEmpty => cells.Count == 0;

            public void Add(Transform cell, GridPos tile)
            {
                if (IsEmpty) Sample = tile;
                cells.Add(cell);
            }

            public void Set(float surfaceY)
            {
                Current = surfaceY;
                foreach (var cell in cells) cell.localScale = new Vector3(CellWidth, surfaceY, CellWidth);
            }
        }
    }
}
