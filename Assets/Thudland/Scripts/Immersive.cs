// Thudland — hides the status and navigation bars (swipe from the edge shows them for a moment).
using UnityEngine;

namespace Vibeskill.Thudland
{
    public static class Immersive
    {
        public static void Apply()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Screen.fullScreen = true;
            try
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                if (version.GetStatic<int>("SDK_INT") < 30) return;                       // older phones: Unity's own full-screen mode is enough
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using var window = activity.Call<AndroidJavaObject>("getWindow");
                        using var c = window.Call<AndroidJavaObject>("getInsetsController");
                        if (c == null) return;
                        using var type = new AndroidJavaClass("android.view.WindowInsets$Type");
                        c.Call("setSystemBarsBehavior", 2);                                // BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
                        c.Call("hide", type.CallStatic<int>("systemBars"));
                    }
                    catch (System.Exception e) { Debug.LogWarning("[Thudland] bars: " + e.Message); }
                }));
            }
            catch (System.Exception e) { Debug.LogWarning("[Thudland] immersive: " + e.Message); }
#endif
        }
    }
}
