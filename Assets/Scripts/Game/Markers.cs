using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Flat markers lying on a tile (preview square, hint route, hint key ring). Uses the BoardStyle prefab
    /// when set; otherwise a tinted placeholder quad, so the game works before Marker_* prefabs exist.
    /// </summary>
    public static class Markers
    {
        public static readonly Color PreviewColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color RouteColor = new Color(1f, 0.85f, 0.3f, 1f);
        public static readonly Color KeyColor = new Color(1f, 0.45f, 0.2f, 1f);
        const float PlaceholderSize = 0.6f;

        public static GameObject Spawn(GameObject prefab, Transform parent, string name, Color placeholderColor)
        {
            var marker = prefab != null ? Object.Instantiate(prefab, parent) : Placeholder(parent, placeholderColor);
            marker.name = name;
            return marker;
        }

        /// <summary>A quad lying flat (its face up), without collider so it never blocks a tap.</summary>
        static GameObject Placeholder(Transform parent, Color color)
        {
            var root = new GameObject();
            root.transform.SetParent(parent, false);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = Vector3.one * PlaceholderSize;
            var renderer = quad.GetComponent<Renderer>();
            renderer.material.color = color;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }
    }
}
