using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>One lever: tinted in its zone colour; handle thrown and padlock shown while the zone is locked.</summary>
    public class LeverView : MonoBehaviour
    {
        public const float ThrowSeconds = 0.2f;
        public const float ThrowDegrees = 35f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // ---- Inspector ----
        [Tooltip("Rotates around its local Z: -35° open, +35° locked.")]
        [SerializeField] Transform handle;
        [SerializeField] GameObject padlock;
        [SerializeField] Renderer[] tinted;

        // ---- State ----
        bool locked;
        float fromAngle, toAngle, startedAt = float.NegativeInfinity;

        // Update is called once per frame
        void Update()
        {
            if (handle == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - startedAt) / ThrowSeconds);
            handle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fromAngle, toAngle, Mathf.SmoothStep(0f, 1f, t)));
        }

        // ---- Public API ----

        /// <summary>For a lever built from code (no prefab): the parts it moves and tints.</summary>
        public void Configure(Transform handleTransform, GameObject padlockObject, Renderer[] tintedRenderers)
        {
            handle = handleTransform;
            padlock = padlockObject;
            tinted = tintedRenderers;
            SetLocked(false, animate: false);
        }

        public void SetZoneColor(Color color)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in tinted)
            {
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                renderer.SetPropertyBlock(block);
            }
        }

        public void SetLocked(bool isLocked, bool animate)
        {
            bool changed = isLocked != locked;
            locked = isLocked;
            if (padlock != null) padlock.SetActive(locked);
            float target = locked ? ThrowDegrees : -ThrowDegrees;
            fromAngle = animate && changed ? CurrentAngle() : target;
            toAngle = target;
            startedAt = animate && changed ? Time.unscaledTime : float.NegativeInfinity;
            Update();
        }

        // ---- Helpers ----
        float CurrentAngle()
        {
            float z = handle != null ? handle.localEulerAngles.z : 0f;
            return z > 180f ? z - 360f : z;
        }
    }
}
