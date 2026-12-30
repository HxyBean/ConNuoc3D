using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>The lighthouse on H: its lamp glows softly, and flashes when the level is won (step 8.2).</summary>
    public class LighthouseView : MonoBehaviour
    {
        public const float FlashSeconds = 1.2f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // ---- Inspector ----
        [SerializeField] Light beacon;
        [SerializeField] Renderer lamp;
        [SerializeField] float idleIntensity = 0.6f;
        [SerializeField] float flashIntensity = 6f;
        [SerializeField] Color idleLampColor = new Color(1f, 0.85f, 0.45f);
        [SerializeField] Color flashLampColor = new Color(1f, 1f, 0.9f);

        // ---- State ----
        float flashStartedAt = float.NegativeInfinity;
        MaterialPropertyBlock block;

        // Update is called once per frame
        void Update()
        {
            float t = (Time.unscaledTime - flashStartedAt) / FlashSeconds;
            float glow = t >= 0f && t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
            if (beacon != null) beacon.intensity = Mathf.Lerp(idleIntensity, flashIntensity, glow);
            if (lamp != null) Tint(Color.Lerp(idleLampColor, flashLampColor, glow));
        }

        // ---- Public API ----

        /// <summary>For a lighthouse built from code (no prefab).</summary>
        public void Configure(Light beaconLight, Renderer lampRenderer)
        {
            beacon = beaconLight;
            lamp = lampRenderer;
        }

        public void Flash() => flashStartedAt = Time.unscaledTime;

        // ---- Helpers ----
        void Tint(Color color)
        {
            block ??= new MaterialPropertyBlock();
            lamp.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            lamp.SetPropertyBlock(block);
        }
    }
}
