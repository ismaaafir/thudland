// Thudland — editor-only play test driven through the bridge (exec:Vibeskill.Thudland.DevTest.Start).
// Enters play mode, skips age/title, spawns and fires every item, captures 1080x1920 frames (3D + UI) to
// Bridge/shots and writes Bridge/devtest.txt with checks and any errors. Never compiled into players.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed class DevTest : MonoBehaviour
    {
        static string BridgeDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge"));
        const string Key = "thud_devtest";
        readonly List<string> report = new List<string>();
        readonly List<string> errors = new List<string>();

        /// <summary>exec entries: start play mode and run a suite. The suite name survives the domain reload in SessionState.</summary>
        public static string Run() => StartSuite("all");
        public static string Toys() => StartSuite("toys");
        public static string Animals() => StartSuite("animals");
        public static string Vehicles() => StartSuite("vehicles");
        public static string Props() => StartSuite("props");
        public static string Diag() => StartSuite("diag");
        public static string Disasters() => StartSuite("disasters");
        public static string Maps() => StartSuite("maps");
        public static string ProgressSuite() => StartSuite("progress");
        public static string SkinsSuite() => StartSuite("skins");

        static string StartSuite(string suite)
        {
            PlayerPrefs.SetInt("age_group", 2); PlayerPrefs.Save();
            if (UnityEditor.EditorApplication.isPlaying) { Launch(suite); return "running " + suite; }
            UnityEditor.SessionState.SetString(Key, suite);
            UnityEditor.EditorApplication.isPlaying = true;
            return "entering play mode for " + suite;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var s = UnityEditor.SessionState.GetString(Key, "");
            if (s.Length == 0) return;
            UnityEditor.SessionState.EraseString(Key);
            Launch(s);
        }

        static void Launch(string suite)
        {
            var go = new GameObject("DevTest"); go.AddComponent<DevTest>().suite = suite;
        }

        string suite;
        ThudGame game;

        void Awake() { Application.logMessageReceived += OnLog; }
        void OnDestroy() { Application.logMessageReceived -= OnLog; }
        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add(type + ": " + msg + " | " + (stack ?? "").Split('\n').FirstOrDefault());
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Path.Combine(BridgeDir, "shots"));
            foreach (var f in Directory.GetFiles(Path.Combine(BridgeDir, "shots"), suite + "_*.png")) File.Delete(f);
            yield return new WaitForSeconds(0.8f);
            game = FindFirstObjectByType<ThudGame>();
            var start = typeof(ThudGame).GetMethod("StartSandbox", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            start?.Invoke(game, null);
            yield return new WaitForSeconds(2f);
            Shot("00_sandbox");
            if (suite == "diag") yield return DiagRun();
            if (suite == "all" || suite == "toys") yield return ToysRun();
            if (suite == "all" || suite == "animals") yield return AnimalsRun();
            if (suite == "all" || suite == "vehicles") yield return VehiclesRun();
            if (suite == "all" || suite == "props") yield return PropsRun();
            if (suite == "all" || suite == "disasters") yield return DisastersRun();
            if (suite == "all" || suite == "maps") yield return MapsRun();
            if (suite == "progress") yield return ProgressRun();
            if (suite == "skins") yield return SkinsRun();
            report.Add($"errors: {errors.Count}");
            report.AddRange(errors.Distinct().Take(40));
            File.WriteAllText(Path.Combine(BridgeDir, "devtest.txt"), string.Join("\n", report) + "\n");
            Debug.Log("[Thudland] devtest done: " + suite + ", errors " + errors.Count);
            UnityEditor.EditorApplication.isPlaying = false;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }
        Vector3 HeroPos => Targets.Hero != null && Targets.Hero.pelvis != null ? Targets.Hero.pelvis.position : Vector3.zero;

        Vector3 Ring(int i, int n, float r)
        {
            var cam = Camera.main.transform; Vector3 f = cam.forward; f.y = 0; f.Normalize();
            float a = Mathf.Lerp(-70f, 70f, n <= 1 ? 0.5f : i / (float)(n - 1));
            Vector3 d = Quaternion.Euler(0, a, 0) * f;      // behind Thud, toward the back wall: in view and on the floor
            Vector3 p = HeroPos + d * r; p.y = 0f;
            return p;
        }

        void ResetHero()
        {
            typeof(ThudGame).GetMethod("ResetHero", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(game, null);
        }

        string Probe(string tag)
        {
            var hp = Targets.Hero != null && Targets.Hero.pelvis != null ? Targets.Hero.pelvis : null;
            string ray = Physics.Raycast(new Vector3(0, 5, 0), Vector3.down, out var h, 20f) ? $"{h.collider.name}@{h.point.y:F2}" : "none";
            return $"{tag}: pelvis {(hp != null ? hp.position.ToString("F2") : "-")} v {(hp != null ? hp.linearVelocity.ToString("F1") : "-")} kin {(hp != null && hp.isKinematic)} root {(Targets.Hero != null ? Targets.Hero.transform.position.ToString("F2") : "-")} ray {ray}";
        }

        IEnumerator DiagRun()
        {
            report.Add(Probe("start"));
            var floor = FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("Floor") || c.name.StartsWith("Bound")).Select(c => $"{c.name}:{c.enabled}:{c.bounds.min.y:F2}..{c.bounds.max.y:F2}");
            report.Add("colliders: " + string.Join(", ", floor));
            for (int k = 0; k < 3; k++)
            {
                ResetHero();
                for (int i = 0; i < 8; i++) { yield return new WaitForSeconds(0.25f); report.Add(Probe($"reset{k} t{i * 0.25f + 0.25f:F2}")); }
            }
            var g = Item.Spawn("goat", new Vector3(0, 0.15f, 3f), Quaternion.identity);
            var a = g.GetComponent<AnimalBody>();
            for (int i = 0; i < 8; i++) { yield return new WaitForSeconds(0.25f); report.Add($"goat t{i * 0.25f + 0.25f:F2}: body {a.body.position:F2} v {a.body.linearVelocity:F1}"); }
            var kart = Item.Spawn("go_kart", new Vector3(-3, 0.2f, 2f), Quaternion.identity);
            var krb = kart.GetComponent<Rigidbody>();
            for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.25f); report.Add($"kart t{i * 0.25f + 0.25f:F2}: {krb.position:F2} v {krb.linearVelocity:F1}"); }
            Shot("diag");
        }

        IEnumerator ToysRun()
        {
            Item.ClearAll(); ResetHero();
            var toys = Catalog.All.Where(d => d.cat == Cat.Toys).ToArray();
            for (int i = 0; i < toys.Length; i++) Item.Spawn(toys[i].id, Ring(i, toys.Length, 3.2f) + Vector3.up * 1.2f, Quaternion.Euler(0, i * 30, 0));
            yield return new WaitForSeconds(2.5f);
            Shot("toys_01_spawned");
            report.Add($"toys spawned: {Item.All.Count}");
            foreach (var d in toys)
            {
                ResetHero(); yield return new WaitForSeconds(0.6f);
                var it = Item.All.FirstOrDefault(x => x != null && x.id == d.id);
                if (it == null) { report.Add($"{d.id}: missing"); continue; }
                Vector3 h0 = HeroPos;
                it.Activate();
                float maxMove = 0f;
                for (float t = 0; t < 2.2f; t += 0.1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    maxMove = Mathf.Max(maxMove, (HeroPos - h0).magnitude);
                    if (Mathf.Abs(t - 0.6f) < 0.05f) Shot("toys_" + d.id);
                }
                report.Add($"{d.id}: hero moved up to {maxMove:F2} m");
            }
        }

        IEnumerator AnimalsRun()
        {
            Item.ClearAll(); ResetHero();
            var ids = new[] { "bull", "goat", "ostrich" };
            for (int i = 0; i < ids.Length; i++) Item.Spawn(ids[i], Ring(i, 3, 3.6f) + Vector3.up * 0.15f, Quaternion.LookRotation(HeroPos - Ring(i, 3, 3.6f)));
            yield return new WaitForSeconds(3f);
            Shot("animals_01_standing");
            foreach (var a in FindObjectsByType<AnimalBody>(FindObjectsSortMode.None))
                report.Add($"{a.kind}: body y {a.body.position.y:F2} (stand {a.standHeight:F2}), up·Y {Vector3.Dot(a.body.transform.up, Vector3.up):F2}");
            foreach (var id in ids)
            {
                ResetHero(); yield return new WaitForSeconds(0.5f);
                var it = Item.All.FirstOrDefault(x => x != null && x.id == id); if (it == null) continue;
                Vector3 h0 = HeroPos; it.Activate();
                float maxMove = 0f;
                for (float t = 0; t < 3f; t += 0.1f) { yield return new WaitForSeconds(0.1f); maxMove = Mathf.Max(maxMove, (HeroPos - h0).magnitude); if (Mathf.Abs(t - 1f) < 0.05f) Shot("animals_" + id); }
                report.Add($"{id} act: hero moved up to {maxMove:F2} m");
            }
            yield return new WaitForSeconds(3f);
            foreach (var a in FindObjectsByType<AnimalBody>(FindObjectsSortMode.None))
                report.Add($"{a.kind} after: body y {a.body.position.y:F2}, up·Y {Vector3.Dot(a.body.transform.up, Vector3.up):F2}");
            Shot("animals_02_after");
        }

        IEnumerator VehiclesRun()
        {
            Item.ClearAll(); ResetHero();
            var ids = new[] { "go_kart", "monster_truck", "rocket_cart" };
            for (int i = 0; i < ids.Length; i++) Item.Spawn(ids[i], Ring(i, 3, 3.8f) + Vector3.up * 0.2f, Quaternion.LookRotation(Flat(HeroPos - Ring(i, 3, 3.8f))));   // face the open floor
            yield return new WaitForSeconds(2f);
            Shot("vehicles_01");
            foreach (var id in ids)
            {
                ResetHero(); yield return new WaitForSeconds(0.5f);
                var it = Item.All.FirstOrDefault(x => x != null && x.id == id); if (it == null) continue;
                var rb = it.GetComponent<Rigidbody>(); Vector3 p0 = rb.position;
                it.Activate();                                   // tap: Thud gets in
                yield return new WaitForSeconds(0.3f);
                bool entered = DriveMode.Active;
                DriveMode.Instance.SetInput(new Vector2(0f, 0.7f), 0.9f);
                float vmax = 0f;
                var veh = it.GetComponent<Vehicle>();
                for (float t = 0; t < 0.9f; t += 0.1f) { yield return new WaitForSeconds(0.1f); vmax = Mathf.Max(vmax, rb.linearVelocity.magnitude); if (Mathf.Abs(t - 0.5f) < 0.05f || Mathf.Abs(t - 1.2f) < 0.05f) report.Add("  " + id + " " + veh.dbg + " contacts " + Physics.OverlapBox(rb.worldCenterOfMass, Vector3.one * 1.2f).Length); }
                Shot("vehicles_" + id);
                DriveMode.Instance.SetInput(new Vector2(1f, 0.45f), 1.4f);
                float yaw0 = rb.rotation.eulerAngles.y;
                yield return new WaitForSeconds(1.4f);
                float turned = Mathf.Abs(Mathf.DeltaAngle(yaw0, rb.rotation.eulerAngles.y));
                bool still = DriveMode.Active;
                report.Add($"{id}: entered {entered}, top speed {vmax:F1} m/s, moved {(rb.position - p0).magnitude:F1} m, turned {turned:F0}°, still seated {still}, up·Y {Vector3.Dot(rb.transform.up, Vector3.up):F2}");
                if (DriveMode.Active) DriveMode.Instance.Exit(false);
                yield return new WaitForSeconds(0.8f);
            }
            // crash test: full speed into the back wall
            ResetHero(); yield return new WaitForSeconds(0.4f);
            var kart = Item.All.FirstOrDefault(x => x != null && x.id == "go_kart");
            if (kart != null)
            {
                var krb = kart.GetComponent<Rigidbody>();
                var f = Camera.main.transform.forward; f.y = 0; f.Normalize();
                krb.position = HeroPos - f * 1f + Vector3.up * 0.3f; krb.rotation = Quaternion.LookRotation(f); krb.linearVelocity = Vector3.zero;
                yield return new WaitForSeconds(0.3f);
                kart.Activate(); yield return new WaitForSeconds(0.3f);
                DriveMode.Instance.SetInput(new Vector2(0f, 1f), 4f);
                bool ejected = false;
                for (float t = 0; t < 4f; t += 0.1f) { yield return new WaitForSeconds(0.1f); if (!DriveMode.Active) { ejected = true; break; } }
                Shot("vehicles_crash");
                report.Add($"crash into wall: Thud thrown out {ejected}");
                if (DriveMode.Active) DriveMode.Instance.Exit(false);
            }
        }

        IEnumerator PropsRun()
        {
            Item.ClearAll(); ResetHero();
            var bar = FindFirstObjectByType<ItemBar>();
            foreach (var d in Catalog.All.Where(x => x.cat == Cat.Props)) { bar.Spawn(d); yield return new WaitForSeconds(0.15f); }
            yield return new WaitForSeconds(2.5f);
            Shot("props_01");
            report.Add($"props items: {Item.All.Count}");
            int s = SceneStore.Save(0); Item.ClearAll(); yield return null;
            int l = SceneStore.Load(0); yield return new WaitForSeconds(1f);
            report.Add($"save/load: saved {s}, loaded {l}, live {Item.All.Count}");
            Shot("props_02_loaded");
            // bomb among the props
            var bomb = Item.Spawn("party_bomb", HeroPos + Vector3.up, Quaternion.identity);
            yield return new WaitForSeconds(0.5f); bomb.Activate();
            yield return new WaitForSeconds(2.3f); Shot("props_03_boom");
            yield return new WaitForSeconds(1.5f);
            report.Add($"after bomb: {Item.All.Count} items, chunks {FindObjectsByType<Fade>(FindObjectsSortMode.None).Length}");
        }

        IEnumerator ProgressRun()
        {
            PlayerPrefs.DeleteKey("xp"); PlayerPrefs.DeleteKey("unlocked"); PlayerPrefs.Save();
            typeof(Progress).GetField("unlocked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
            FindFirstObjectByType<ItemBar>()?.Refresh();
            yield return new WaitForSeconds(0.5f);
            int locked = Catalog.All.Count(d => Progress.IsLocked(d.id)) + MapManager.Ids.Count(Progress.IsLocked);
            report.Add($"locked at start: {locked} (order {Progress.Order.Length}), next {Progress.NextLocked()}");
            Shot("progress_01_start");
            float t0 = Time.time; string first = Progress.NextLocked();
            while (Progress.IsLocked(first) && Time.time - t0 < 40f) yield return null;
            report.Add($"first unlock '{first}' after {Time.time - t0:F1} s of idle play (xp {Progress.Xp:F0})");
            yield return new WaitForSeconds(0.4f);
            Shot("progress_02_unlocked");
            // the next unlocks, sped up: report the XP gaps
            var gaps = new List<string>();
            for (int k = 1; k < 8; k++) gaps.Add($"{Progress.Threshold(k) - Progress.Threshold(k - 1):F0}");
            report.Add("xp gaps (1 xp/s idle, more with play): " + string.Join(", ", gaps));
            // rewarded unlock through the stub
            string id = "black_hole"; bool before = Progress.IsLocked(id);
            Ads.I.ShowRewarded("unlock_" + id, () => Progress.Unlock(id));
            report.Add($"rewarded unlock {id}: locked before {before}, after {Progress.IsLocked(id)}");
            // interstitial rules at a map change
            Ads.I.Rules.OnMapChanged();
            report.Add($"interstitial at {Ads.I.Rules.sessionSeconds:F0}s: {Ads.I.Rules.ShouldShowInterstitial()} ({Ads.I.Rules.lastDecision})");
            // goals
            var goals = FindFirstObjectByType<Goals>();
            for (int g = 0; g < 5; g++)
            {
                ResetHero(); yield return new WaitForSeconds(0.5f);
                int stars0 = Goals.Stars;
                goals.StartNext(); yield return new WaitForSeconds(1.2f);
                Shot("progress_goal_" + g);
                // help it along: big kick up and away
                Targets.Hero.AddImpulse((Vector3.up * 16f + Camera.main.transform.forward * 9f) * Targets.Hero.TotalMass);
                foreach (var it in Item.All.ToArray()) if (it != null && (it.id == "domino" || it.id == "foam_block")) { var rb = it.GetComponent<Rigidbody>(); if (rb) rb.AddForce(Random.onUnitSphere * 6f + Vector3.up * 4f, ForceMode.VelocityChange); }
                float maxY = 0f;
                for (float t = 0; t < 4f; t += 0.05f) { yield return new WaitForSeconds(0.05f); maxY = Mathf.Max(maxY, HeroPos.y); }
                report.Add($"goal {g}: completed {Goals.Stars > stars0}, running {goals.Running}, hero max y {maxY:F1}");
                goals.Stop(false);
            }
            var menu = typeof(ThudGame).GetMethod("ShowMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            menu?.Invoke(game, null); yield return new WaitForSeconds(0.4f); Shot("progress_menu");
        }

        IEnumerator SkinsRun()
        {
            PlayerPrefs.SetInt("stars", 5); PlayerPrefs.DeleteKey("skin_ad_9"); PlayerPrefs.Save();
            int unlocked = Enumerable.Range(0, Skins.All.Length).Count(Skins.Unlocked);
            report.Add($"skins: {Skins.All.Length}, unlocked with 5 stars: {unlocked} (expect 6 free + 2)");
            Settings.OpenSkins?.Invoke(); yield return new WaitForSeconds(0.5f); Shot("skins_picker");
            var picker = GameObject.Find("Skins"); if (picker != null) Destroy(picker);
            var rig = CameraRig.Instance; float d0 = rig.distance, p0 = rig.pitch, y0 = rig.yaw; rig.distance = 3.4f; rig.pitch = 10f;
            report.Add($"hero frozen at spawn: {Targets.Hero.Frozen}");   // the suite runs before any throw: Thud still stands at spawn
            foreach (int i in new[] { 1, 2, 3, 5, 6, 7, 8, 9, 14 })
            {
                Skins.Apply(Targets.Hero, i);
                var hat = Targets.Hero.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Hat");
                string hatInfo = hat != null ? $"hat at {hat.position.y - Targets.Hero.pelvis.position.y:F2} m above pelvis" : "no hat";
                report.Add($"skin {i} {Skins.All[i].name}: {hatInfo}, current {Skins.Current}");
                rig.yaw = y0; yield return new WaitForSeconds(1.2f); Shot($"skin_{i:00}a");
                rig.yaw = y0 + 180f; yield return new WaitForSeconds(1.2f); Shot($"skin_{i:00}b");
            }
            rig.yaw = y0; Targets.Hero.Release(Vector3.zero);
            // a hat must stay on through a hard fling
            Targets.Hero.AddImpulse((Vector3.up * 14f + Vector3.right * 8f) * Targets.Hero.TotalMass);
            yield return new WaitForSeconds(2.5f);
            var h2 = Targets.Hero.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Hat");
            report.Add($"after fling: hat still on {h2 != null}");
            // locked skin through the rewarded stub
            bool lockedBefore = !Skins.Unlocked(16);
            Ads.I.ShowRewarded("skin_16", () => { PlayerPrefs.SetInt("skin_ad_16", 1); Skins.Apply(Targets.Hero, 16); });
            report.Add($"rewarded skin 16: locked before {lockedBefore}, unlocked after {Skins.Unlocked(16)}, current {Skins.Current}");
            Skins.Apply(Targets.Hero, 0); PlayerPrefs.DeleteKey("skin_ad_16"); PlayerPrefs.SetInt("stars", 0); PlayerPrefs.Save();
            rig.distance = d0; rig.pitch = p0;
        }

        IEnumerator MapsRun()
        {
            var mm = MapManager.Instance;
            foreach (var id in MapManager.Ids)
            {
                mm.Load(id); ResetHero();
                yield return new WaitForSeconds(2.5f);
                Shot("map_" + id);
                report.Add($"{id}: items {Item.All.Count}, area {Targets.Area.size}, weather {mm.Weather}, hero y {HeroPos.y:F2}");
            }
            mm.CycleTime(); yield return new WaitForSeconds(0.5f); Shot("map_snow_dusk");
            mm.CycleTime(); mm.CycleWeather(); yield return new WaitForSeconds(1.5f); Shot("map_snow_night_clear");
            mm.CycleTime(); mm.Load("farm"); mm.CycleWeather(); yield return new WaitForSeconds(1.5f); Shot("map_farm_rain");
            mm.Load("toy_park");
        }

        IEnumerator DisastersRun()
        {
            foreach (var id in new[] { "tornado", "tsunami", "meteor_rain", "black_hole" })
            {
                Item.ClearAll(); ResetHero(); yield return new WaitForSeconds(0.6f);
                for (int i = 0; i < 4; i++) Item.Spawn(i % 2 == 0 ? "crate" : "foam_block", Ring(i, 4, 2.5f) + Vector3.up * 0.4f, Quaternion.identity, false);
                Item.Spawn("goat", Ring(1, 3, 4f) + Vector3.up * 0.1f, Quaternion.identity, false);
                yield return new WaitForSeconds(0.8f);
                Vector3 h0 = HeroPos; float maxUp = 0f, maxMove = 0f;
                Disaster.Begin(id);
                float dur = id == "tornado" ? 12f : id == "tsunami" ? 6.5f : id == "meteor_rain" ? 10f : 8f;
                for (float t = 0; t < dur + 1f; t += 0.1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    maxUp = Mathf.Max(maxUp, HeroPos.y); maxMove = Mathf.Max(maxMove, (HeroPos - h0).magnitude);
                    if (Mathf.Abs(t - dur * 0.45f) < 0.05f) Shot("disaster_" + id);
                }
                report.Add($"{id}: hero max height {maxUp:F1} m, moved {maxMove:F1} m, still running {(Disaster.Current != null)}, items {Item.All.Count}");
            }
        }

        /// <summary>1080x1920 frame of the main camera with the UI drawn on top (overlay canvases switched to camera space for the capture).</summary>
        void Shot(string name)
        {
            var cam = Camera.main; if (cam == null) return;
            const int W = 1080, H = 1920;
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var scalers = canvases.Select(c => c.GetComponent<CanvasScaler>()).ToArray();
            foreach (var s in scalers) if (s != null) s.enabled = false;
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.5f; c.scaleFactor = 1f; }
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.aspect = W / (float)H;   // portrait phone frustum, not the editor window's
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = old;
            cam.targetTexture = prev; cam.ResetAspect();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
            foreach (var s in scalers) if (s != null) s.enabled = true;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(BridgeDir, "shots", suite + "_" + name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
#endif
