// Thudland — asks the screen for 60 Hz. Phones with a 90 Hz screen can only show 90, 45 or 30 frames a second, so a game
// that aims for 60 ends up at 45 there (measured on a Galaxy A32). If the phone keeps its own rate, the game follows it.
using System.Collections;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class FramePace : MonoBehaviour
    {
        public static double Hz => Screen.currentResolution.refreshRateRatio.value;
        static bool Fits(double hz) => hz < 1.0 || System.Math.Abs(hz - 60.0 * System.Math.Max(1.0, System.Math.Round(hz / 60.0))) < 2.0;

        IEnumerator Start()
        {
            if (Application.isEditor) yield break;
            Ask60(); yield return new WaitForSecondsRealtime(2f);
            if (!Fits(Hz)) Application.targetFrameRate = Hz > 100.0 ? Mathf.RoundToInt((float)Hz * 0.5f) : Mathf.RoundToInt((float)Hz);      // 90 → 90, 144 → 72
            Debug.Log($"[Thudland] screen {Hz:F0} Hz, aiming for {Application.targetFrameRate} fps");
        }

        static void Ask60()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                act.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using var win = act.Call<AndroidJavaObject>("getWindow"); using var lp = win.Call<AndroidJavaObject>("getAttributes");
                        lp.Set("preferredRefreshRate", 60f); win.Call("setAttributes", lp);
                    }
                    catch (System.Exception e) { Debug.Log("[Thudland] 60 Hz request: " + e.Message); }
                    finally { act.Dispose(); }
                }));
            }
            catch (System.Exception e) { Debug.Log("[Thudland] 60 Hz request: " + e.Message); }
#endif
        }
    }
}
