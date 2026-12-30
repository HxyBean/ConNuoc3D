using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// The look of the board: materials per height, prefabs, zone colours and the tunable metrics.
    /// Swap art here; code never changes for new art.
    /// </summary>
    [CreateAssetMenu(fileName = "BoardStyle", menuName = "Con Nuoc/Board Style")]
    public class BoardStyle : ScriptableObject
    {
        // ---- Data (edited in the Inspector) ----
        public BoardMetrics metrics = new BoardMetrics();

        [Header("Ground")]
        [Tooltip("Height 0..4 (4 = rock, S, H).")]
        public Material[] groundMaterials = new Material[GroundLevels];
        public Material wallMaterial;
        public GameObject blockPrefab;
        [Tooltip("Decorative wall ring around the grid, in tiles (0 = none). Outside the rules and the camera fit.")]
        [Range(0, 3)] public int ringTiles = 1;
        [Tooltip("Optional: own model per height 0..4; empty = blockPrefab + material.")]
        public GameObject[] groundPrefabOverrides = new GameObject[GroundLevels];

        [Header("Water and objects")]
        public GameObject waterCellPrefab;
        public GameObject raftPrefab;
        public GameObject leverPrefab;
        public GameObject lighthousePrefab;
        public GameObject pearlPrefab;

        [Header("Markers")]
        public GameObject previewMarkerPrefab;
        public GameObject routeMarkerPrefab;
        public GameObject keyMarkerPrefab;

        [Header("Effects")]
        [Tooltip("Transparent unlit material for water rings (Ripples). Empty = Sprites/Default.")]
        public Material effectMaterial;

        [Header("Zones (order of the level file)")]
        public Color[] zoneColors =
        {
            new Color(1.00f, 0.62f, 0.11f), // A orange
            new Color(0.88f, 0.34f, 0.99f), // B magenta
            new Color(0.18f, 0.90f, 0.84f), // C cyan
            new Color(0.72f, 0.95f, 0.36f), // D lime
        };

        const int GroundLevels = LevelData.RockHeight + 1;

        // ---- Lookups ----
        public Color ZoneColor(int zoneIndex) => zoneColors[zoneIndex % zoneColors.Length];

        /// <summary>Material for a tile height 0..4, or the wall material for <see cref="LevelData.Wall"/>.</summary>
        public Material GroundMaterial(int height) =>
            height == LevelData.Wall ? wallMaterial : At(groundMaterials, height);

        /// <summary>The prefab to build a block of this height from: its override if set, else blockPrefab.</summary>
        public GameObject GroundPrefab(int height)
        {
            var custom = height == LevelData.Wall ? null : At(groundPrefabOverrides, height);
            return custom != null ? custom : blockPrefab;
        }

        /// <summary>True when the override model already carries its own look (no material swap).</summary>
        public bool HasOverride(int height) => height != LevelData.Wall && At(groundPrefabOverrides, height) != null;

        // OnValidate is called in the Editor when the asset is loaded or a value changes in the Inspector
        void OnValidate()
        {
            if (!metrics.IsValid(out var reason)) Debug.LogWarning($"[ConNuoc] {name}: metrics invalid: {reason}", this);
            if (blockPrefab == null) Debug.LogWarning($"[ConNuoc] {name}: blockPrefab is missing.", this);
            if (groundMaterials.Length != GroundLevels)
                Debug.LogWarning($"[ConNuoc] {name}: groundMaterials needs {GroundLevels} entries (height 0..4).", this);
        }

        // ---- Helpers ----
        static T At<T>(T[] items, int index) where T : class =>
            items != null && index >= 0 && index < items.Length ? items[index] : null;
    }
}
