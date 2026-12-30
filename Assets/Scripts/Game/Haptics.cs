using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Short haptic ticks (§9). On Android this calls View.performHapticFeedback on the activity's
    /// decor view, which needs no permission (unlike Vibrator / Handheld.Vibrate, which add VIBRATE).
    /// It follows the phone's own "touch feedback" setting. No-op on other platforms and in the editor.
    /// Never call Handheld.Vibrate anywhere: just referencing it adds the VIBRATE permission.
    /// </summary>
    public static class Haptics
    {
        /// <summary>Settings toggle (§9). The Settings screen will drive this.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>How many pulses were requested (lets tests and the editor see that a pulse happened).</summary>
        public static int PulseCount { get; private set; }

        // android.view.HapticFeedbackConstants
        const int VirtualKey = 1;
        const int Confirm = 16; // API 30+

        public static void LeverPulled() => Pulse();

        public static void Pulse()
        {
            if (!Enabled) return;
            PulseCount++;
#if UNITY_ANDROID && !UNITY_EDITOR
            PerformOnAndroid();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void PerformOnAndroid()
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    int feedback = version.GetStatic<int>("SDK_INT") >= 30 ? Confirm : VirtualKey;
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                        using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                            view.Call<bool>("performHapticFeedback", feedback);
                    }));
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ConNuoc] Haptic feedback failed: {e.Message}");
            }
        }
#endif
    }
}
