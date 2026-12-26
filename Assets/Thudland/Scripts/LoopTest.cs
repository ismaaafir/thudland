// Thudland — self-playing speed test for Google's device lab ("Game Loop" test). Compiled only into test builds
// (THUD_LOOP); store builds have neither this code nor the intent filter that starts it. No ads are requested while it runs.
// It holds each picture level, measures real frame times calm and busy, then plays with automatic quality, and writes
// the numbers to the log and to the file the lab hands over.
#if THUD_LOOP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class LoopTest : MonoBehaviour
    {
        static int running = -1;
        public static bool Running
        {
            get
            {
                if (running < 0)
                {
                    running = 0;
                    try { using var i = Intent(); if (i.Call<string>("getAction") == "com.google.intent.action.TEST_LOOP") running = 1; } catch (System.Exception) { }
                }
                return running == 1;
            }
        }
        static AndroidJavaObject Activity() { using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); return up.GetStatic<AndroidJavaObject>("currentActivity"); }
        static AndroidJavaObject Intent() { using var a = Activity(); return a.Call<AndroidJavaObject>("getIntent"); }

        readonly StringBuilder log = new StringBuilder();
        readonly List<float> ms = new List<float>(4096); bool measuring;

        void Say(string s) { log.AppendLine(s); Debug.Log("[ThudLoop] " + s); }
        void Update() { if (measuring) ms.Add(Time.unscaledDeltaTime * 1000f); }

        IEnumerator Measure(string name, float seconds, System.Action everyTwo = null)
        {
            ms.Clear(); measuring = true; float end = Time.realtimeSinceStartup + seconds, next = 0f;
            while (Time.realtimeSinceStartup < end)
            {
                if (everyTwo != null && Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + 2.2f; everyTwo(); }
                yield return null;
            }
            measuring = false; var s = ms.OrderBy(x => x).ToList(); if (s.Count == 0) yield break;
            Say($"{name}: level {AutoQuality.Level}, {1000f * s.Count / s.Sum():F1} fps average, 95% of frames under {s[(int)(s.Count * 0.95f)]:F1} ms, 99% under {s[(int)(s.Count * 0.99f)]:F1} ms, worst {s[s.Count - 1]:F0} ms, {Item.All.Count} things");
        }

        void Throw()
        {
            var h = Targets.Hero; if (h == null || h.Frozen) return;
            Vector3 d = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward; h.AddImpulse((d * 7f + Vector3.up * 7f) * h.TotalMass);
        }

        void Crowd()
        {
            var ids = Catalog.All.Where(d => d.cat == Cat.Props).Select(d => d.id).ToArray();
            for (int i = 0; i < 30; i++) Item.Spawn(ids[i % ids.Length], new Vector3(Random.Range(-9f, 9f), 0.6f + (i % 3) * 1.2f, Random.Range(-9f, 9f)), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            foreach (var id in new[] { "bull", "goat", "ostrich", "go_kart", "monster_truck" }) Item.Spawn(id, new Vector3(Random.Range(-7f, 7f), 0.6f, Random.Range(-7f, 7f)), Quaternion.identity);
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Say($"device {SystemInfo.deviceModel}, {SystemInfo.operatingSystem}, {SystemInfo.systemMemorySize} MB, {SystemInfo.processorCount} cores, {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height} at {Screen.currentResolution.refreshRateRatio.value:F0} Hz");
            Say($"game {Application.version}, playable title after {Time.realtimeSinceStartup:F1} s from engine start");
            Say($"title on screen {SinceStart():F1} s after the tap on the icon started the process");
            yield return new WaitForSeconds(4f);
            var game = FindFirstObjectByType<ThudGame>(); game.SendMessage("StartSandbox");
            yield return new WaitForSeconds(3f);
            Say($"level chosen for this phone: {AutoQuality.Level}; screen now {FramePace.Hz:F0} Hz, aiming for {Application.targetFrameRate}"); int own = AutoQuality.Level;
            for (int l = 0; l <= 4; l++) { AutoQuality.Hold(l); yield return new WaitForSeconds(1.5f); yield return Measure("calm", 7f); }
            Crowd(); yield return new WaitForSeconds(2.5f);
            foreach (int l in new[] { 0, 1, 2, 4 })
            {
                AutoQuality.Hold(l); Disaster.Begin(l == 0 ? "tornado" : l == 1 ? "meteor_rain" : l == 2 ? "black_hole" : "tornado"); yield return new WaitForSeconds(1f);
                yield return Measure("busy", 9f, Throw);
            }
            Item.ClearAll(); AutoQuality.Hold(-1, own);
            foreach (var map in MapManager.Ids)
            {
                MapManager.Instance.Load(map); game.SendMessage("ResetHero"); yield return new WaitForSeconds(1.5f);
                foreach (var id in new[] { "crate", "beach_ball", "goat" }) Item.Spawn(id, new Vector3(Random.Range(-4f, 4f), 0.6f, Random.Range(-1f, 5f)), Quaternion.identity);
                yield return Measure("automatic, " + map, 12f, Throw);
            }
            Say($"memory {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576} MB reserved by the engine"); Say("done");
            Hand(log.ToString());
            yield return new WaitForSeconds(1f);
            using (var a = Activity()) a.Call("finish");
        }

        static float SinceStart()
        {
            try { using var p = new AndroidJavaClass("android.os.Process"); using var c = new AndroidJavaClass("android.os.SystemClock"); return (c.CallStatic<long>("elapsedRealtime") - p.CallStatic<long>("getStartElapsedRealtime")) / 1000f; }
            catch (System.Exception) { return -1f; }
        }

        static void Hand(string text)
        {
            try
            {
                using var i = Intent(); using var uri = i.Call<AndroidJavaObject>("getData"); if (uri == null) return;
                using var a = Activity(); using var cr = a.Call<AndroidJavaObject>("getContentResolver"); using var os = cr.Call<AndroidJavaObject>("openOutputStream", uri);
                os.Call("write", (object)System.Array.ConvertAll(Encoding.UTF8.GetBytes(text), b => (sbyte)b)); os.Call("flush"); os.Call("close");
            }
            catch (System.Exception e) { Debug.Log("[ThudLoop] result file: " + e.Message); }
        }
    }
}
#endif
