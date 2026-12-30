using ConNuoc.Input;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Tilted orthographic camera (yaw 0, so a swipe up is "up the grid") that fits the whole board,
    /// tallest block included, into the HUD's board area with a 16 dp margin.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        public const float MarginDp = 16f;
        const float Clearance = 10f; // distance kept between the camera and the nearest board corner

        // ---- Inspector ----
        [Tooltip("Owner's chosen value 50 (NOTES.md, stage 3); still tunable.")]
        [SerializeField, Range(45f, 80f)] float pitch = 50f;
        [SerializeField] BoardView board;
        [Tooltip("HUD's BoardArea (between the tide gauge and the bottom bar). Empty = whole safe area.")]
        [SerializeField] RectTransform boardArea;

        // ---- State ----
        Camera cam;
        Vector2 fittedScreen;
        Rect fittedArea;
        float fittedPitch;
        Bounds fittedBounds;
        readonly Vector3[] corners = new Vector3[8];
        readonly Vector3[] areaCorners = new Vector3[4];

        /// <summary>Width of one tile on screen, in pixels.</summary>
        public float TilePixels { get; private set; }
        /// <summary>Width of one tile on screen, in dp (the 48 dp touch target check).</summary>
        public float TileDp => TilePixels * 160f / (ScreenInfo.Dpi > 0f ? ScreenInfo.Dpi : GestureMath.FallbackDpi);

        void Awake() => cam = GetComponent<Camera>();

        // LateUpdate runs after SafeAreaPanel and HudView moved the board area this frame
        void LateUpdate()
        {
            if (NeedsFit()) Fit();
        }

        // ---- Public API ----
        public void Fit()
        {
            Remember();
            if (board.Level == null) return;
            cam.orthographic = true;
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            FitBox(TargetRect());
        }

        // ---- Helpers ----
        bool NeedsFit() =>
            board != null && (ScreenInfo.Size != fittedScreen || AreaInPixels() != fittedArea
                              || !Mathf.Approximately(pitch, fittedPitch) || board.WorldBounds != fittedBounds);

        void Remember()
        {
            fittedScreen = ScreenInfo.Size;
            fittedArea = AreaInPixels();
            fittedPitch = pitch;
            fittedBounds = board.WorldBounds;
        }

        /// <summary>Screen rectangle (pixels) the board must fit in, margin already removed.</summary>
        Rect TargetRect()
        {
            var area = AreaInPixels();
            float margin = ScreenInfo.DpToPixels(MarginDp);
            return new Rect(area.x + margin, area.y + margin, area.width - 2f * margin, area.height - 2f * margin);
        }

        /// <summary>The HUD's board area in screen pixels, or the safe area when none is set.</summary>
        Rect AreaInPixels() => boardArea != null ? BoardAreaInPixels() : ScreenInfo.SafeArea;

        /// <summary>
        /// Measured in the root canvas's own space, then scaled to the screen, so moving or tilting this camera
        /// (the canvas is Screen Space - Camera on it) can never skew the result.
        /// </summary>
        Rect BoardAreaInPixels()
        {
            var canvas = boardArea.GetComponentInParent<Canvas>();
            if (canvas == null) return ScreenInfo.SafeArea;
            var canvasRect = (RectTransform)canvas.rootCanvas.transform;
            boardArea.GetWorldCorners(areaCorners);
            var min = Normalized(canvasRect, areaCorners[0]);
            var max = Normalized(canvasRect, areaCorners[2]);
            var screen = ScreenInfo.Size;
            return Rect.MinMaxRect(min.x * screen.x, min.y * screen.y, max.x * screen.x, max.y * screen.y);
        }

        static Vector2 Normalized(RectTransform canvasRect, Vector3 worldPoint)
        {
            Vector2 local = canvasRect.InverseTransformPoint(worldPoint);
            var r = canvasRect.rect;
            return new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
        }

        /// <summary>Projects the board's 8 corners on the camera plane, sizes the view and centres it on the rect.</summary>
        void FitBox(Rect target)
        {
            var bounds = board.WorldBounds;
            var rotation = transform.rotation;
            FillCorners(bounds);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            float nearest = float.PositiveInfinity;
            var inverse = Quaternion.Inverse(rotation);
            foreach (var corner in corners)
            {
                var local = inverse * (corner - bounds.center);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
                nearest = Mathf.Min(nearest, local.z);
            }

            var screen = ScreenInfo.Size;
            var extent = max - min;
            cam.orthographicSize = Mathf.Max(extent.x * screen.y / (2f * target.width), extent.y * screen.y / (2f * target.height));
            float worldPerPixel = 2f * cam.orthographicSize / screen.y;
            TilePixels = 1f / worldPerPixel;

            var boxCentre = bounds.center + rotation * (Vector3)((min + max) / 2f);
            var offset = (target.center - screen / 2f) * worldPerPixel; // rect centre vs screen centre
            float distance = Clearance - nearest;
            transform.position = boxCentre - rotation * (Vector3)offset - rotation * Vector3.forward * distance;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = distance + bounds.size.magnitude + Clearance;
        }

        void FillCorners(Bounds b)
        {
            for (int i = 0; i < 8; i++)
                corners[i] = new Vector3(
                    (i & 1) == 0 ? b.min.x : b.max.x,
                    (i & 2) == 0 ? b.min.y : b.max.y,
                    (i & 4) == 0 ? b.min.z : b.max.z);
        }
    }
}
