using UnityEngine;

namespace ConNuoc.Input
{
    /// <summary>
    /// Screen size, safe area and dpi in one place, so layout code can be exercised with a simulated
    /// phone (e.g. a 20:9 screen with a camera cutout) in tests and previews.
    /// </summary>
    public static class ScreenInfo
    {
        static bool overridden;
        static Vector2 sizeOverride;
        static Rect safeAreaOverride;
        static float dpiOverride;

        public static Vector2 Size => overridden ? sizeOverride : new Vector2(Screen.width, Screen.height);
        public static Rect SafeArea => overridden ? safeAreaOverride : Screen.safeArea;
        public static float Dpi => overridden ? dpiOverride : Screen.dpi;

        public static void Override(Vector2 size, Rect safeArea, float dpi)
        {
            overridden = true;
            sizeOverride = size;
            safeAreaOverride = safeArea;
            dpiOverride = dpi;
        }

        public static void ClearOverride() => overridden = false;

        public static float DpToPixels(float dp) => GestureMath.DpToPixels(dp, Dpi);
    }
}
