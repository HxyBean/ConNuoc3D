using System.Collections.Generic;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Expanding rings lying on the water (step 8.2): the splash of a swept turn and the gentle rings around a
    /// floating raft. Pooled LineRenderers, no package, no allocation while playing.
    /// </summary>
    public class Ripples : MonoBehaviour
    {
        const int Segments = 32;

        // ---- Inspector ----
        [SerializeField] BoardView board;
        [Tooltip("Transparent unlit material for the rings. Empty = BoardStyle.effectMaterial, then Sprites/Default.")]
        [SerializeField] Material material;

        // ---- State ----
        readonly List<Ring> rings = new List<Ring>();
        readonly Vector3[] points = new Vector3[Segments];

        // Update is called once per frame
        void Update()
        {
            rings.RemoveAll(ring => ring.Line == null); // destroyed with a rebuilt board: forget it
            foreach (var ring in rings)
                if (ring.Line.enabled) Animate(ring);
        }

        // ---- Public API ----

        /// <summary>A ring at <paramref name="centre"/> (world, on the water) growing from one radius to another while fading out.</summary>
        public void Spawn(Vector3 centre, float fromRadius, float toRadius, float seconds, Color color, float width)
        {
            var ring = FreeRing();
            ring.Centre = centre;
            ring.From = fromRadius;
            ring.To = toRadius;
            ring.Seconds = seconds;
            ring.Color = color;
            ring.Line.widthMultiplier = width;
            ring.StartedAt = Time.unscaledTime;
            ring.Line.enabled = true;
            Animate(ring);
        }

        // ---- Helpers ----
        void Animate(Ring ring)
        {
            float t = (Time.unscaledTime - ring.StartedAt) / ring.Seconds;
            if (t >= 1f)
            {
                ring.Line.enabled = false;
                return;
            }
            float radius = Mathf.Lerp(ring.From, ring.To, 1f - (1f - t) * (1f - t));
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                points[i] = ring.Centre + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }
            ring.Line.SetPositions(points);
            var color = ring.Color;
            color.a *= 1f - t;
            ring.Line.startColor = ring.Line.endColor = color;
        }

        Ring FreeRing()
        {
            foreach (var ring in rings)
                if (ring.Line != null && !ring.Line.enabled) return ring;
            var line = new GameObject("Ripple").AddComponent<LineRenderer>();
            // Under the Board root, which nothing clears (WaterView.Build clears Board/Water's children).
            line.transform.SetParent(board != null ? board.transform : transform, false);
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = Segments;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = RingMaterial();
            var created = new Ring(line);
            rings.Add(created);
            return created;
        }

        Material RingMaterial()
        {
            if (material != null) return material;
            if (board != null && board.Style.effectMaterial != null) return material = board.Style.effectMaterial;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) Debug.LogWarning("[ConNuoc] Ripples: set a material (Sprites/Default not found).", this);
            return material = shader != null ? new Material(shader) : null;
        }

        sealed class Ring
        {
            public readonly LineRenderer Line;
            public Vector3 Centre;
            public float From, To, Seconds, StartedAt;
            public Color Color;

            public Ring(LineRenderer line) => Line = line;
        }
    }
}
