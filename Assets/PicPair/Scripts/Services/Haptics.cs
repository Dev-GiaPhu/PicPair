using UnityEngine;

namespace PicPair.Services
{
    /// <summary>Short vibrations on Android phones. No-op on desktop or when disabled in settings.</summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator;
        private static int sdk = -1;

        private static void Init()
        {
            if (vibrator != null) return;
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                sdk = version.GetStatic<int>("SDK_INT");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[PicPair] Vibrator unavailable: " + e.Message);
            }
        }
#endif

        public static void Light() => Vibrate(12, 60);
        public static void Medium() => Vibrate(25, 140);
        public static void Heavy() => Vibrate(45, 255);
        public static void Error() => Vibrate(60, 200);

        private static void Vibrate(long ms, int amplitude)
        {
            if (!SaveSystem.Data.haptics) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Init();
            if (vibrator == null) return;
            try
            {
                if (sdk >= 26)
                {
                    using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", ms);
                }
            }
            catch (System.Exception)
            {
                Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            if (amplitude > 150) Handheld.Vibrate();
#endif
        }
    }
}
