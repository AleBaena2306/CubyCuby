using UnityEngine;

namespace CubyCuby
{
    /// Vibracion corta en Android. En el resto de plataformas no hace nada.
    public static class Haptics
    {
        public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator;

        public static void Pulse(int milliseconds)
        {
            if (!Enabled) return;
            if (vibrator == null)
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator != null) vibrator.Call("vibrate", (long)milliseconds);
        }

        /// Unity solo pide el permiso de vibracion si ve esta llamada en el codigo.
        public static void AskPermission() => Handheld.Vibrate();
#else
        public static void Pulse(int milliseconds) { }
#endif
    }
}
