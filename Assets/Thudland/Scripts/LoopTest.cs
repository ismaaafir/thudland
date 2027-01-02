// Thudland — self-playing speed test for Google's device lab ("Game Loop" test). Compiled only into test builds
// (THUD_LOOP); store builds have neither this code nor the intent filter that starts it. Scenarios 1 and 2 request no ads;
// scenario 3 plays Google's sample ads and Unity Ads in test mode and checks that the game goes on after each one.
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
            if (Scenario() == 3) { yield return AdsRun(); yield break; }
            if (Scenario() == 2) { yield return Long(game, 25f); yield break; }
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
            // Night Forest at its fullest: night 9, five Grumpstumps, the fire, logs, then a storm on top
            MapManager.Instance.Load(NightForest.Map); yield return new WaitForSeconds(1.5f); NightForest.Instance.Begin(9, false); NightForest.Instance.Clock = 20f; AutoQuality.Hold(-1, own);
            for (int i = 0; i < 5; i++) { NightForest.Instance.SpawnStump(NightForest.For(9)); yield return new WaitForSeconds(0.4f); }
            yield return new WaitForSeconds(3f); yield return Measure("night 9, " + Grumpstump.All.Count + " stumps", 20f, () => { NightForest.Instance.Refill(); Throw(); });
            Disaster.Begin("tornado"); yield return Measure("night 9 with a tornado", 11f, NightForest.Instance.Refill); AutoQuality.Hold(0); yield return new WaitForSeconds(2f); yield return Measure("night 9, best picture", 8f, NightForest.Instance.Refill); AutoQuality.Hold(-1, own); NightForest.Instance.Stop(false);
            Say($"memory {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576} MB reserved by the engine"); Say("done");
            Hand(log.ToString());
            yield return new WaitForSeconds(1f);
            using (var a = Activity()) a.Call("finish");
        }

        public static int Extra(string name) { try { using var i = Intent(); return i.Call<int>("getIntExtra", name, 0); } catch (System.Exception) { return 0; } }

        // ---------- scenario 3: ads ----------
        /// <summary>The IDs under which Google serves this phone test ads: the emulator's, and the hash of the phone's own ID.</summary>
        public static List<string> TestDevices()
        {
            var ids = new List<string> { "B3EEABB8EE11C2BE770B684D95219ECB" };
            try
            {
                using var a = Activity(); using var cr = a.Call<AndroidJavaObject>("getContentResolver"); using var sec = new AndroidJavaClass("android.provider.Settings$Secure");
                string id = sec.CallStatic<string>("getString", cr, "android_id");
                using var md5 = System.Security.Cryptography.MD5.Create(); ids.Add(System.BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(id ?? ""))).Replace("-", ""));
            }
            catch (System.Exception e) { Debug.Log("[ThudLoop] test device: " + e.Message); }
            return ids;
        }

        /// <summary>Remembers the screen (activity) on top, so the test can leave an ad the way the Back key does. It never taps an ad.</summary>
        sealed class TopScreen : AndroidJavaProxy
        {
            AndroidJavaObject top; readonly object gate = new object();
            public TopScreen() : base("android.app.Application$ActivityLifecycleCallbacks") { }
            public override AndroidJavaObject Invoke(string methodName, AndroidJavaObject[] javaArgs)
            {
                if (methodName == "onActivityResumed") lock (gate) { top = javaArgs[0]; }
                return null;
            }
            public void Leave(bool hard)
            {
                AndroidJavaObject t; lock (gate) t = top; if (t == null) return;
                t.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using var c = t.Call<AndroidJavaObject>("getClass"); string name = c.Call<string>("getName");
                        if (name.Contains("UnityPlayer")) return;      // the game itself
                        t.Call(hard ? "finish" : "onBackPressed");
                    }
                    catch (System.Exception e) { Debug.Log("[ThudLoop] leave: " + e.Message); }
                }));
            }
        }
        TopScreen screens; int leaves; volatile bool mayLeave;
        void Back() { screens.Leave(++leaves >= 3); }
        /// <summary>The game stands still while some ads are on top, so this clock runs on its own thread.</summary>
        void Clock(float first, float gap)
        {
            leaves = 0; mayLeave = true; var me = new System.Threading.Thread(() =>
            {
                AndroidJNI.AttachCurrentThread(); System.Threading.Thread.Sleep((int)(first * 1000));
                while (mayLeave) { try { Back(); } catch (System.Exception e) { Debug.Log("[ThudLoop] clock: " + e.Message); } System.Threading.Thread.Sleep((int)(gap * 1000)); }
                AndroidJNI.DetachCurrentThread();
            }); me.Start();
        }

        sealed class UnityInit : AndroidJavaProxy
        {
            public volatile string state = ""; public UnityInit() : base("com.unity3d.ads.IUnityAdsInitializationListener") { }
            public void onInitializationComplete() { state = "ready"; }
            public void onInitializationFailed(AndroidJavaObject error, string message) { state = "failed " + message; }
        }
        sealed class UnityLoad : AndroidJavaProxy
        {
            public volatile string state = ""; public UnityLoad() : base("com.unity3d.ads.IUnityAdsLoadListener") { }
            public void onUnityAdsAdLoaded(string placement) { state = "loaded"; }
            public void onUnityAdsFailedToLoad(string placement, AndroidJavaObject error, string message) { state = "failed " + error?.Call<string>("toString") + " " + message; }
        }
        sealed class UnityShow : AndroidJavaProxy
        {
            public volatile string state = ""; public volatile bool started; public UnityShow() : base("com.unity3d.ads.IUnityAdsShowListener") { }
            public void onUnityAdsShowFailure(string placement, AndroidJavaObject error, string message) { state = "failed " + message; }
            public void onUnityAdsShowStart(string placement) { started = true; }
            public void onUnityAdsShowClick(string placement) { }
            public void onUnityAdsShowComplete(string placement, AndroidJavaObject result) { state = "complete " + result?.Call<string>("toString"); }
        }

        IEnumerator Until(System.Func<bool> ok, float seconds, System.Action every = null, float gap = 5f)
        {
            float end = Time.realtimeSinceStartup + seconds, next = Time.realtimeSinceStartup + gap;
            while (!ok() && Time.realtimeSinceStartup < end) { if (every != null && Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + gap; every(); } yield return null; }
        }

        IEnumerator AdsRun()
        {
            int bad = 0; const string GameId = "6258465"; bool byHand = Extra("thud_byhand") == 1;      // byHand: someone closes the ads
            screens = new TopScreen(); using (var a = Activity()) { using var app = a.Call<AndroidJavaObject>("getApplication"); app.Call("registerActivityLifecycleCallbacks", screens); }
            // Unity Ads itself first, in Unity's test mode (no real ad, nothing earned)
            var init = new UnityInit(); AndroidJavaClass unity = null;
            try { unity = new AndroidJavaClass("com.unity3d.ads.UnityAds"); using var a = Activity(); unity.CallStatic("initialize", a, GameId, true, init); } catch (System.Exception e) { init.state = "failed " + e.Message; }
            yield return Until(() => init.state != "", 40f); Say("unity ads: start-up in test mode " + (init.state == "" ? "no answer" : init.state)); if (init.state != "ready") bad++;
            Services.Start(2);
            yield return Until(() => Ads.I != null && Ads.I.RewardedReady, 5f);
            int rounds = Extra("thud_rounds"); if (rounds == 0) rounds = 4;
            for (int round = 1; round <= rounds; round++)
            {
                leaves = 0; bool rewardGiven = false, back = false, failed = false; Ads.I.WarmRewarded("loop");
                yield return Until(() => Ads.I.RewardedReady, 60f);
                Ads.Watch("loop", () => rewardGiven = true, () => back = true, () => failed = true, () => back = true, null);
                yield return Until(() => back || failed, 90f, () => { if (rewardGiven && !byHand) Back(); }, 4f);
                bool good = rewardGiven && back && !failed; if (!good) bad++;
                Say($"round {round}: rewarded video {(good ? "watched, reward given, back in the game" : $"PROBLEM reward={rewardGiven} back={back} failed={failed}")}");
                yield return Measure("after the video", 8f, Throw);
                Ads.I.Rules.sessionSeconds += 200f; Ads.I.Rules.OnBreak(); Ads.I.WarmInterstitialIfSoon();
#if THUD_ADS
                yield return Until(() => Ads.I.InterstitialReady, 60f);
#endif
                float before = Ads.I.Rules.lastFullscreenAdAt; bool shown = Ads.I.TryInterstitial("loop"); float at = Ads.I.Rules.lastFullscreenAdAt;
                leaves = 0; if (shown) { yield return new WaitForSecondsRealtime(3f); yield return Until(() => Ads.I.Rules.lastFullscreenAdAt > at, 60f, () => { if (!byHand) Back(); }, 4f); }
                good = shown && Ads.I.Rules.lastFullscreenAdAt > at; if (!good) bad++;
                Say($"round {round}: full-screen ad {(good ? "shown and closed" : $"PROBLEM shown={shown}")}");
                yield return Measure("after the full-screen ad", 8f, Throw);
            }
            foreach (var placement in new[] { "Rewarded_Android", "Interstitial_Android" })
            {
                UnityLoad load = null;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    load = new UnityLoad();
                    try { using var o = new AndroidJavaObject("com.unity3d.ads.UnityAdsLoadOptions"); unity.CallStatic("load", placement, o, load); } catch (System.Exception e) { load.state = "failed " + e.Message; }
                    var l = load; yield return Until(() => l.state != "", 40f); if (load.state == "loaded") break; Say($"unity ads test ad {placement}: {load.state}, trying again"); yield return new WaitForSeconds(4f);
                }
                Say($"unity ads test ad {placement}: {(load.state == "" ? "no answer" : load.state)}");
                if (load.state != "loaded") { bad++; continue; }
                var show = new UnityShow(); if (!byHand) Clock(45f, 6f);
                try { using var a = Activity(); using var o = new AndroidJavaObject("com.unity3d.ads.UnityAdsShowOptions"); unity.CallStatic("show", a, placement, o, show); } catch (System.Exception e) { show.state = "failed " + e.Message; }
                yield return Until(() => show.state != "", 90f); mayLeave = false; if (!show.state.StartsWith("complete")) bad++;
                Say($"unity ads test ad {placement}: started={show.started}, {(show.state == "" ? "PROBLEM not closed" : show.state)}");
                yield return new WaitForSeconds(1f); yield return Measure("after the Unity ad", 8f, Throw);
            }
            Say($"memory {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576} MB; ads test finished, problems: {bad}");
            Hand(log.ToString()); yield return new WaitForSeconds(1f); using (var a = Activity()) a.Call("finish");
        }

        static int Scenario() { try { using var i = Intent(); return i.Call<int>("getIntExtra", "scenario", 1); } catch (System.Exception) { return 1; } }

        /// <summary>Second test: 25 minutes of play in one piece, a new map every 75 seconds, things and disasters all the time. One line a minute.</summary>
        IEnumerator Long(ThudGame game, float minutes)
        {
            var things = Catalog.All.Where(d => d.cat != Cat.Disasters).Select(d => d.id).ToArray(); var storms = Catalog.All.Where(d => d.cat == Cat.Disasters).Select(d => d.id).ToArray();
            float t0 = Time.realtimeSinceStartup, nextMap = 0f, nextThing = 0f, nextStorm = 15f, nextThrow = 0f, slowest = 999f; int maps = 0, minute = 0, spawned = 0, thrown = 0, stormsRun = 0;
            ms.Clear(); measuring = true;
            while (true)
            {
                float t = Time.realtimeSinceStartup - t0;
                if (t > nextMap) { nextMap = t + 75f; MapManager.Instance.Load(MapManager.Ids[maps++ % MapManager.Ids.Length]); game.SendMessage("ResetHero"); if (maps % 3 == 0) MapManager.Instance.CycleTime(); if (maps % 2 == 0) MapManager.Instance.CycleWeather(); }
                if (t > nextThing) { nextThing = t + 2.2f; if (Item.All.Count > 45) Item.ClearAll(); var it = Item.Spawn(things[Random.Range(0, things.Length)], new Vector3(Random.Range(-7f, 7f), 0.8f, Random.Range(-7f, 7f)), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)); spawned++; if (it != null && Random.value < 0.6f) it.Activate(); }
                if (t > nextThrow) { nextThrow = t + 5f; Throw(); thrown++; }
                if (t > nextStorm) { nextStorm = t + 32f; Disaster.Begin(storms[stormsRun++ % storms.Length]); }
                if (t > (minute + 1) * 60f)
                {
                    minute++; var s = ms.OrderBy(x => x).ToList(); float fps = 1000f * s.Count / s.Sum(); slowest = Mathf.Min(slowest, fps); ms.Clear();
                    Say($"minute {minute}: {fps:F1} fps, 99% of frames under {s[(int)(s.Count * 0.99f)]:F0} ms, level {AutoQuality.Level}, {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576} MB, {Item.All.Count} things");
                    if (minute >= minutes) break;
                }
                yield return null;
            }
            measuring = false; Say($"long run done: {minute} minutes, {maps} maps, {spawned} things, {thrown} throws, {stormsRun} disasters, slowest minute {slowest:F1} fps");
            Hand(log.ToString()); yield return new WaitForSeconds(1f); using (var a = Activity()) a.Call("finish");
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
