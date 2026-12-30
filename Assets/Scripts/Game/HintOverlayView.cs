using System.Collections.Generic;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>Hint tier 1 (route markers) and tier 2 (pulsing ring on the key tile), resting on ground or water.</summary>
    public class HintOverlayView : MonoBehaviour
    {
        const float PulseSpeed = 4f;
        const float PulseAmount = 0.12f;
        const float KeyLift = 0.005f; // the key ring sits just above a route marker on the same tile

        // ---- Inspector ----
        [SerializeField] BoardView board;

        // ---- State ----
        readonly List<(GameObject marker, GridPos tile)> route = new List<(GameObject, GridPos)>();
        GameObject keyMarker;
        GridPos keyTile;

        // LateUpdate runs after the water moved this frame
        void LateUpdate()
        {
            foreach (var (marker, tile) in route) Rest(marker, tile, 0f);
            if (keyMarker == null) return;
            Rest(keyMarker, keyTile, KeyLift);
            float scale = 1f + Mathf.Sin(Time.unscaledTime * PulseSpeed) * PulseAmount;
            keyMarker.transform.localScale = new Vector3(scale, 1f, scale);
        }

        // ---- Public API ----
        public void ShowRoute(IReadOnlyList<GridPos> tiles)
        {
            ClearRoute();
            foreach (var tile in tiles)
            {
                var marker = Markers.Spawn(board.Style.routeMarkerPrefab, transform, "Hint route", Markers.RouteColor);
                route.Add((marker, tile));
                Rest(marker, tile, 0f);
            }
        }

        public void ShowKey(GridPos tile)
        {
            HideKey();
            keyTile = tile;
            keyMarker = Markers.Spawn(board.Style.keyMarkerPrefab, transform, "Hint key", Markers.KeyColor);
            Rest(keyMarker, tile, KeyLift);
        }

        public void Clear()
        {
            ClearRoute();
            HideKey();
        }

        // ---- Helpers ----

        /// <summary>On the block top, or on the water when it covers the tile (BoardView.SurfaceYAt).</summary>
        void Rest(GameObject marker, GridPos tile, float extraLift)
        {
            var centre = board.CenterOf(tile);
            centre.y = board.SurfaceYAt(tile) + BoardView.MarkerLift + extraLift;
            marker.transform.position = centre;
        }

        void ClearRoute()
        {
            foreach (var (marker, _) in route) Destroy(marker);
            route.Clear();
        }

        void HideKey()
        {
            if (keyMarker != null) Destroy(keyMarker);
            keyMarker = null;
        }
    }
}
