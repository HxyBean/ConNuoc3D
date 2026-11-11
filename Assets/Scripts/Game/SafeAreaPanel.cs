using ConNuoc.Input;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>Keeps this RectTransform inside Screen.safeArea (notch, camera hole, gesture bar; §11).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaPanel : MonoBehaviour
    {
        Rect appliedSafeArea;
        Vector2 appliedSize;

        void OnEnable() => Apply();

        void Update()
        {
            if (ScreenInfo.SafeArea != appliedSafeArea || ScreenInfo.Size != appliedSize) Apply();
        }

        public void Apply()
        {
            var size = ScreenInfo.Size;
            var safe = ScreenInfo.SafeArea;
            if (size.x <= 0f || size.y <= 0f) return;

            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            rect.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            appliedSafeArea = safe;
            appliedSize = size;
        }
    }
}
