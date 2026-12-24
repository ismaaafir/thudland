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
        public static string Trailer() => StartSuite("trailer");          // 9:16 frames
        public static string TrailerWide() => StartSuite("trailerwide");  // 16:9 frames
        public static string StoreShots() => StartSuite("storeshots");    // bursts for the store screenshots
        public static string StoreTarget() => StartSuite("storetarget");
        public static string FaceDiag() => StartSuite("facediag");
        public static string Balance() => StartSuite("balance");
        public static string Bodies() => StartSuite("bodies");           // are Thud and the animals in one piece?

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
            if (suite != "maps" && MapManager.Instance != null) { MapManager.Instance.Load("toy_park", false); yield return new WaitForSeconds(0.6f); }   // same ground every run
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
            if (suite == "trailer" || suite == "trailerwide") yield return TrailerRun(suite == "trailerwide");
            if (suite == "storeshots" || suite == "storetarget") yield return StoreShotsRun();
            if (suite == "balance" || suite == "all") yield return BalanceRun();
            if (suite == "bodies") yield return BodiesRun();
            if (suite == "facediag") { SetUi(false); yield return FaceScene("toy_park", 4f, 5f, 0f); Skins.Apply(Targets.Hero, 5); yield return new WaitForSeconds(0.3f); Shot("face_a"); CameraRig.Instance.yaw += 180f; yield return new WaitForSeconds(1.2f); Shot("face_b"); Skins.Apply(Targets.Hero, 0); SetUi(true); }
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

        /// <summary>Every toy on its own: spawned 2.8 m from Thud, tapped once. Does Thud get hit, how far does he go, does he get up?</summary>
        IEnumerator ToysRun()
        {
            var toys = Catalog.All.Where(d => d.cat == Cat.Toys).ToArray();
            for (int i = 0; i < toys.Length; i++)
            {
                var d = toys[i];
                Item.ClearAll(); ResetHero(); yield return new WaitForSeconds(0.5f);
                Vector3 h0 = HeroPos; Vector3 at = Quaternion.Euler(0, -60f + (i % 5) * 30f, 0) * Vector3.forward * 2.8f;
                var it = Item.Spawn(d.id, new Vector3(h0.x, 0, h0.z) + at + Vector3.up * 1.2f, Quaternion.Euler(0, i * 30, 0));
                yield return new WaitForSeconds(1.2f);
                bool stood = Targets.Hero.Standing; h0 = HeroPos;
                it.Activate();
                float maxMove = 0f, maxUp = 0f;
                for (float t = 0; t < 3f; t += 0.1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    maxMove = Mathf.Max(maxMove, (HeroPos - h0).magnitude); maxUp = Mathf.Max(maxUp, HeroPos.y);
                    if (Mathf.Abs(t - 0.6f) < 0.05f) Shot("toys_" + d.id);
                }
                float up = 0f; while (up < 5f && !Targets.Hero.Standing) { up += 0.1f; yield return new WaitForSeconds(0.1f); }
                report.Add($"{(maxMove > 0.5f ? "ok  " : "MISS")} {d.id}: stood {stood}, moved {maxMove:F1} m, peak {maxUp:F1} m, up again {(Targets.Hero.Standing ? "yes" : "NO")} after {3f + up:F1} s");
            }
        }

        IEnumerator BalanceRun()
        {
            Item.ClearAll(); ResetHero();
            yield return new WaitForSeconds(3f);
            var h = Targets.Hero; var head = h.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            report.Add($"standing 3 s: {h.Standing}, hips {HeroPos.y:F2}, head up {head.up.y:F2}, drift {new Vector2(HeroPos.x, HeroPos.z).magnitude:F2} m"); Shot("balance_stand");
            CameraRig.Instance.yaw += 120f; yield return new WaitForSeconds(2.5f);
            Vector3 toCam = Camera.main.transform.position - HeroPos; toCam.y = 0;
            report.Add($"turns to the player: facing error {Vector3.Angle(toCam, Vector3.ProjectOnPlane(head.forward, Vector3.up)):F0}°"); Shot("balance_turned");
            CameraRig.Instance.yaw -= 120f;
            Targets.Push(h.pelvis, new Vector3(5f, 6f, 0f)); yield return new WaitForSeconds(0.45f); Shot("balance_hit");
            float up = 0.45f; while (up < 9f && !h.Standing) { yield return new WaitForSeconds(0.1f); up += 0.1f; if (Mathf.Abs(up - 2.6f) < 0.05f) Shot("balance_rising"); }
            report.Add($"knocked over, standing again after {up:F1} s, head up {head.up.y:F2}"); Shot("balance_again");
        }

        IEnumerator AnimalsRun()
        {
            foreach (var id in new[] { "bull", "goat", "ostrich" })
            {
                float best = 0f, peak = 0f; int hits = 0; string end = "";
                for (int round = 0; round < 3; round++)
                {
                    Item.ClearAll(); ResetHero(); yield return new WaitForSeconds(0.4f);
                    Vector3 h0 = HeroPos; h0.y = 0; Vector3 at = Quaternion.Euler(0, -50f + round * 50f, 0) * Vector3.forward * 4f;
                    var it = Item.Spawn(id, h0 + at + Vector3.up * 0.15f, Quaternion.LookRotation(-at));
                    yield return new WaitForSeconds(1.5f);
                    if (round == 0) Shot("animals_" + id + "_stand");
                    h0 = HeroPos; it.Activate();
                    float move = 0f;
                    for (float t = 0; t < 4f; t += 0.1f) { yield return new WaitForSeconds(0.1f); move = Mathf.Max(move, (HeroPos - h0).magnitude); peak = Mathf.Max(peak, HeroPos.y); if (round == 0 && Mathf.Abs(t - 0.8f) < 0.05f) Shot("animals_" + id + "_act"); }
                    if (move > 1f) hits++; best = Mathf.Max(best, move);
                    var a = it.GetComponentInChildren<AnimalBody>();
                    end = $"up·Y {Vector3.Dot(a.body.transform.up, Vector3.up):F2}, height {a.body.position.y:F2} (stand {a.standHeight:F2})";
                }
                report.Add($"{(hits >= 2 ? "ok  " : "WEAK")} {id}: hit Thud {hits}/3, best {best:F1} m, peak {peak:F1} m, afterwards {end}");
            }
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
                for (float t = 0; t < 0.9f; t += 0.1f) { yield return new WaitForSeconds(0.1f); vmax = Mathf.Max(vmax, rb.linearVelocity.magnitude); if (Mathf.Abs(t - 0.5f) < 0.05f || Mathf.Abs(t - 1.2f) < 0.05f) { } }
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

        // ---------------- trailer capture ----------------
        // Frame-locked capture (Time.captureFramerate = 30): every rendered frame is 1/30 s of game time, written as
        // JPEG to Bridge/trailer/<wide|tall>/<shot>/0000.jpg. The cut, captions and end card are put together outside.
        int capW, capH; string capDir; bool capUi;

        IEnumerator Clip(string shot, float seconds, System.Action<int> perFrame = null)
        {
            string dir = Path.Combine(capDir, shot); Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "*.jpg")) File.Delete(f);
            int n = Mathf.RoundToInt(seconds * 30f);
            for (int i = 0; i < n; i++)
            {
                perFrame?.Invoke(i);
                yield return new WaitForEndOfFrame();
                Frame(Path.Combine(dir, i.ToString("0000") + ".jpg"));
            }
            report.Add($"clip {shot}: {n} frames");
        }

        void Frame(string path)
        {
            var cam = Camera.main; if (cam == null) return;
            if (lockFace != null) Targets.Hero.SetFace(lockFace, 1f);
            var rt = RenderTexture.GetTemporary(capW, capH, 24, RenderTextureFormat.ARGB32);
            Canvas[] canvases = capUi ? FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray() : new Canvas[0];
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.5f; }
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.aspect = capW / (float)capH;
            if (capUi) Canvas.ForceUpdateCanvases();
            cam.Render();
            var tex = new Texture2D(capW, capH, TextureFormat.RGB24, false);
            var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, capW, capH), 0, 0); tex.Apply(); RenderTexture.active = old;
            cam.targetTexture = prev; cam.ResetAspect();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToJPG(92));
            Destroy(tex);
        }

        void SetUi(bool on)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas && c.gameObject.name != "Skins") c.enabled = on;
        }

        Transform heroFollow, focusT;
        void Focus(Vector3 p)
        {
            if (focusT == null) focusT = new GameObject("ShotFocus").transform;
            focusT.position = p; CameraRig.Instance.target = focusT;
        }

        IEnumerator Scene(string map, float dist, float pitch, float yawOff = 0f)
        {
            if (heroFollow == null) heroFollow = CameraRig.Instance.target;
            CameraRig.Instance.target = heroFollow;
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            MapManager.Instance.Load(map, false);
            yield return null;
            ResetHero();
            var rig = CameraRig.Instance; rig.distance = dist; rig.pitch = pitch; rig.yaw = trailerYaw + yawOff;
            yield return new WaitForSeconds(1.2f);
        }
        float trailerYaw;

        Vector3 CamFwd { get { var f = Camera.main.transform.forward; f.y = 0; return f.normalized; } }
        Vector3 CamRight { get { var r = Camera.main.transform.right; r.y = 0; return r.normalized; } }

        IEnumerator TrailerRun(bool wide)
        {
            capW = wide ? 1920 : 1080; capH = wide ? 1080 : 1920; capUi = false;
            capDir = Path.Combine(BridgeDir, "trailer2", wide ? "wide" : "tall");
            Directory.CreateDirectory(capDir);
            PlayerPrefs.SetString("unlocked", string.Join(",", Progress.Order)); int reviewAsked = PlayerPrefs.GetInt("review_asked", 0); PlayerPrefs.SetInt("review_asked", 1); PlayerPrefs.Save();
            typeof(Progress).GetField("unlocked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
            FindFirstObjectByType<ItemBar>()?.Refresh();
            Skins.Apply(Targets.Hero, 0);
            HideHint(); SetUi(false); TopHud(false);
            var rig = CameraRig.Instance; float d0 = rig.distance, p0 = rig.pitch; trailerYaw = rig.yaw;
            float k = wide ? 0.66f : 1f; Vector3 hp;
            Time.captureFramerate = 30; Random.InitState(5);

            // 1. hook: face to face, then the spring glove knocks him through a wall of blocks
            yield return FaceScene("toy_park", 4.4f * k, 5f, 8f);
            hp = HeroPos; hp.y = 0;
            var glove = Item.Spawn("spring_glove", hp + CamRight * 1.75f + Vector3.up * 1.0f, Quaternion.LookRotation(CamFwd) * Quaternion.Euler(0, 0, 90f), false);
            glove.GetComponent<Rigidbody>().isKinematic = true;
            for (int y = 0; y < 4; y++) for (int z = 0; z < 3; z++) Put((y + z) % 3 == 0 ? "crate" : "foam_block", hp - CamRight * (wide ? 2.6f : 1.75f) + CamFwd * (z + (wide ? 0.15f : -0.6f)) * 0.72f + Vector3.up * (0.35f + y * 0.7f), CamRight);
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(0.9f);
            yield return Clip("01_punch", 2.4f, f => { if (f == 9) glove.Activate(); });

            // 2. the bull: charges from behind the camera's subject, straight through him
            yield return FaceScene("farm", 5.6f * k, 8f, 20f);
            hp = HeroPos; hp.y = 0;
            var bull = Put("bull", hp + CamFwd * 5.2f + CamRight * 1.4f + Vector3.up * 0.1f, -CamFwd - CamRight * 0.25f);
            Put("goat", hp + CamFwd * 1.8f - CamRight * 1.9f + Vector3.up * 0.1f, -CamFwd + CamRight * 0.4f);
            Put("ostrich", hp + CamFwd * 2.6f + CamRight * 2.6f + Vector3.up * 0.1f, -CamFwd - CamRight * 0.5f);
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(1.0f);
            yield return Clip("02_bull", 2.8f, f => { if (f == 3) bull.Activate(); });

            // 3. go-kart into a wall of crates
            yield return FaceScene("toy_park", 7f * k, 18f, 180f);
            hp = HeroPos; hp.y = 0; Vector3 go = CamFwd;
            var kart = Put("go_kart", hp + Vector3.up * 0.15f, go);
            for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) Put((x + y) % 2 == 0 ? "crate" : "foam_block", hp + go * 10f + CamRight * (x - 1.5f) * 0.82f + Vector3.up * (0.4f + y * 0.8f), go);
            Targets.Hero.transform.position += Vector3.up * 40f;
            yield return new WaitForSeconds(0.8f);
            Targets.Hero.transform.position -= Vector3.up * 40f;
            kart.Activate(); yield return new WaitForSeconds(0.7f);
            rig.distance = 7f * k; rig.pitch = 18f;
            DriveMode.Instance.SetInput(new Vector2(0f, 1f), 6f);
            yield return Clip("03_kart", 3.0f);
            if (DriveMode.Active) DriveMode.Instance.Exit(false);

            // 4-7. the four disasters, Thud loose in all of them
            string[] dis = { "tornado", "meteor_rain", "black_hole", "tsunami" };
            string[] dmap = { "toy_park", "snow_town", "farm", "beach_town" };
            float[] yaws = { 18f, 18f, 62f, 18f };
            string[] clip = { "04_tornado", "05_meteors", "06_blackhole", "07_tsunami" };
            float[] wait = { 0.5f, 0.35f, 0.3f, 1.3f }, len = { 3.0f, 2.8f, 2.8f, 1.7f }, dist = { 8f, 7f, wide ? 13f : 10f, wide ? 10f : 7.5f };
            for (int n = 0; n < 4; n++)
            {
                yield return FaceScene(dmap[n], dist[n] * k, 9f, yaws[n]);
                hp = HeroPos; hp.y = 0;
                string[] stuff = { "crate", "beach_ball", "barrel", "foam_block", "present", "beach_ball", "crate", "present" };
                for (int i = 0; i < stuff.Length; i++) Put(stuff[i], hp + CamFwd * (0.8f + (i % 4) * 0.8f) + CamRight * ((i % 2 == 0 ? -1f : 1f) * (0.9f + (i / 2) * 0.45f)) + Vector3.up * 0.6f, CamFwd);
                Targets.Hero.Release(Vector3.zero);
                yield return new WaitForSeconds(0.7f);
                Disaster.Begin(dis[n]);
                if (n == 0) Disaster.Current.transform.position = hp + CamFwd * 3.6f + CamRight * 0.6f;
                if (n == 2) Disaster.Current.transform.position = hp + CamFwd * 1.6f + Vector3.up * 3.2f;
                if (n > 1) Focus(hp + Vector3.up * (n == 2 ? 3f : wide ? 1.3f : 1.7f));
                yield return new WaitForSeconds(wait[n]);
                yield return Clip(clip[n], len[n]);
                if (Disaster.Current != null) Disaster.Current.Stop(false);
            }

            // 8. skins: a hat change on every beat
            yield return FaceScene("beach_town", 3.6f * k, 4f, 6f);
            hp = HeroPos; hp.y = 0; Focus(hp + Vector3.up * 1.15f);
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(0.6f);
            int[] looks = { 1, 7, 5, 8, 6, 4 };
            yield return Clip("08_skins", 2.4f, f => { if (f % 12 == 0 && f / 12 < looks.Length) { Skins.Apply(Targets.Hero, looks[f / 12]); Fx.Sparkle(HeroPos + Vector3.up * 1.1f, UiKit.Yellow); } });
            Skins.Apply(Targets.Hero, 0);

            // 9. the real screen: pick a toy from the tray, tap it
            yield return FaceScene("toy_park", d0 * k, p0, 0f);
            if (heroFollow != null) rig.target = heroFollow;
            Targets.Hero.Release(Vector3.zero);
            TopHud(true); SetUi(true); HideHint(); capUi = true; ShowTab(Cat.Toys);
            yield return new WaitForSeconds(0.6f);
            Item spawned = null; hp = HeroPos; hp.y = 0;
            yield return Clip("09_ui", 3.0f, f =>
            {
                if (f == 8) { spawned = Item.Spawn("toy_hammer", hp + CamRight * 1.7f + CamFwd * 0.4f + Vector3.up * 1.3f, Quaternion.identity); }
                if (f == 34) spawned?.Activate();
            });
            capUi = false;

            Time.captureFramerate = 0;
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            if (heroFollow != null) rig.target = heroFollow;
            TopHud(true); SetUi(true);
            rig.distance = d0; rig.pitch = p0; rig.yaw = trailerYaw;
            PlayerPrefs.DeleteKey("unlocked"); PlayerPrefs.SetInt("review_asked", reviewAsked); PlayerPrefs.Save();
        }

        // ---------------- store screenshot bursts ----------------
        // One burst per listing slot: 1600x2560 (tablet 10" size, 0.625) frames every 0.1 s around the action, no HUD.
        // Phone (9:16) and 7" crops are cut from these outside, so all three sizes show the same real frame.
        IEnumerator Burst(string slot, float before, int frames, System.Action start = null, int every = 3)
        {
            string dir = Path.Combine(capDir, slot); Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "*.jpg")) File.Delete(f);
            start?.Invoke();
            for (int i = 0; i < Mathf.RoundToInt(before * 30f); i++) yield return null;
            for (int k = 0; k < frames; k++)
            {
                for (int i = 0; i < every - 1; i++) yield return null;
                yield return new WaitForEndOfFrame();
                Frame(Path.Combine(dir, k.ToString("00") + ".jpg"));
            }
            report.Add($"burst {slot}: {frames}");
        }

        void Throw(Vector3 to, float t)
        {
            Vector3 from = HeroPos;
            Vector3 v = (to - from - 0.5f * Physics.gravity * t * t) / t;
            Targets.Hero.Release(v);
            foreach (var rb in Targets.Hero.GetComponentsInChildren<Rigidbody>()) rb.angularVelocity = Random.insideUnitSphere * 4f;
        }

        /// <summary>Largest gap between neighbouring parts (m): 0 = touching or overlapping. Uses real mesh vertices.</summary>
        static float WorstGap(Transform root, out string where)
        {
            float worst = 0f; where = "-";
            foreach (var j in root.GetComponentsInChildren<Joint>())
            {
                if (j.connectedBody == null) continue;
                var a = j.GetComponent<MeshFilter>(); var b = j.connectedBody.GetComponent<MeshFilter>();
                if (a == null || b == null) continue;
                Vector3 pivot = j.transform.position;                 // the joint must lie on (or in) the parent's surface
                var lp = b.transform.InverseTransformPoint(pivot);
                float inside = Vector3.Distance(b.sharedMesh.bounds.ClosestPoint(lp), lp) * b.transform.lossyScale.x;
                if (inside > worst) { worst = inside; where = j.name + " off " + j.connectedBody.name; }
            }
            return worst;
        }

        IEnumerator BodiesRun()
        {
            SetUi(false);
            yield return FaceScene("toy_park", 4.2f, 6f, 20f);
            var hb = Targets.Hero.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            report.Add($"Thud height {hb.size.y:F2} width {hb.size.x:F2} gap {WorstGap(Targets.Hero.transform, out var w0):F3} ({w0})");
            Shot("thud_front"); CameraRig.Instance.yaw += 90f; yield return new WaitForSeconds(1.2f); Shot("thud_side");
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(2f); report.Add($"after falling: gap {WorstGap(Targets.Hero.transform, out var w1):F3} ({w1})"); Shot("thud_fallen");
            Targets.Push(Targets.Hero.pelvis, Vector3.up * 8f + CamRight * 3f);
            yield return new WaitForSeconds(0.45f); report.Add($"in flight: gap {WorstGap(Targets.Hero.transform, out var w2):F3} ({w2})"); Shot("thud_flying");
            foreach (var id in new[] { "bull", "goat", "ostrich" })
            {
                yield return FaceScene("farm", 5.5f, 10f, 25f);
                Vector3 p = HeroPos; p.y = 0;
                var it = Item.Spawn(id, p + CamFwd * 1.2f + CamRight * 1.6f, Quaternion.LookRotation(-CamFwd + CamRight * 0.7f));
                Focus(p + CamRight * 0.8f + Vector3.up * 0.9f);
                yield return new WaitForSeconds(1.5f);
                var ab = it.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                report.Add($"{id}: size {ab.size:F2} lowest {ab.min.y:F2} gap {WorstGap(it.transform, out var wa):F3} ({wa}) up {it.GetComponentInChildren<AnimalBody>().body.transform.up.y:F2}");
                Shot("animal_" + id);
                Targets.Hero.Release(Vector3.zero); it.Activate(); yield return new WaitForSeconds(1.0f); Shot("animal_" + id + "_act");
            }
            if (heroFollow != null) CameraRig.Instance.target = heroFollow;
            SetUi(true);
        }

        // Camera heading that looks at Thud's face (his face points along the Head's local +Z; rig.yaw is the camera heading).
        float FaceYaw()
        {
            var head = Targets.Hero.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head");
            if (head == null) return trailerYaw;
            var f = head.forward; f.y = 0; if (f.sqrMagnitude < 1e-4f) return trailerYaw;
            return Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg;
        }

        IEnumerator FaceScene(string map, float dist, float pitch, float yawOff, int timeCycles = 0)
        {
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            if (heroFollow == null) heroFollow = CameraRig.Instance.target;
            CameraRig.Instance.target = heroFollow; CameraRig.Instance.followYawOf = null;
            MapManager.Instance.Load(map, false);
            yield return null;
            ResetHero(); Targets.Hero.Freeze(); StandUp();   // rest pose, frozen, soles on the ground until the action starts
            for (int c = 0; c < timeCycles; c++) MapManager.Instance.CycleTime();
            var rig = CameraRig.Instance; rig.distance = dist; rig.pitch = pitch;
            yield return null;
            rig.yaw = FaceYaw() + yawOff;
            yield return new WaitForSeconds(1.1f);
        }

        /// <summary>Puts the frozen, standing hero's soles on the ground.</summary>
        void StandUp()
        {
            var t = Targets.Hero.transform;
            float minY = t.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y);
            t.position += Vector3.up * (0.01f - minY);
            Physics.SyncTransforms();
        }

        void ResetDay() { int guard = 0; while (MapManager.Instance.TimeOfDay != "day" && guard++ < 3) MapManager.Instance.CycleTime(); }

        void HideHint()
        {
            var t = typeof(ThudGame).GetField("hint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (t?.GetValue(game) is Text h && h != null) h.gameObject.SetActive(false);
        }

        void ShowTab(Cat c)
        {
            var bar = FindFirstObjectByType<ItemBar>();
            typeof(ItemBar).GetMethod("Show", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(bar, new object[] { c });
        }

        string lockFace;                                 // expression held during a burst
        /// <summary>A real throw: Thud is launched so he passes `to` after t seconds, rolling in the picture plane with his arms up.</summary>
        void FlyTo(Vector3 to, float t, float roll = 0f)
        {
            var h = Targets.Hero; Vector3 from = HeroPos;
            Vector3 v = (to - from - 0.5f * Physics.gravity * t * t) / t, w = CamFwd * roll;
            h.Release(v); h.GoLimp(3f);
            foreach (var rb in h.Bodies)
            {
                rb.linearVelocity = v + Vector3.Cross(w, rb.worldCenterOfMass - from); rb.angularVelocity = w;
                float side = rb.name.EndsWith("L") ? 1f : -1f; Vector3 lr = h.transform.right * -side;
                if (rb.name.StartsWith("LowerArm")) rb.linearVelocity += Vector3.up * 5f - lr * 3.5f;
                if (rb.name.StartsWith("LowerLeg")) rb.linearVelocity += -lr * 2f * (rb.name.EndsWith("L") ? 1f : 0.4f) - CamFwd * 1.5f;
            }
        }

        void TopHud(bool on)
        {
            foreach (var btn in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var rt = (RectTransform)btn.transform;
                if (rt.anchorMin.y > 0.99f && rt.parent != null && rt.parent.GetComponentInParent<Canvas>() != null && rt.parent.name.ToLowerInvariant().Contains("hud")) btn.gameObject.SetActive(on);
            }
            var pb = FindFirstObjectByType<ProgressBar>(FindObjectsInactive.Include); if (pb != null) pb.gameObject.SetActive(on);
        }

        Item Put(string id, Vector3 at, Vector3 face) => Item.Spawn(id, at, Quaternion.LookRotation(face), false);

        IEnumerator StoreShotsRun()
        {
            bool featureOnly = suite == "storetarget";
            capW = 1600; capH = 2560; capUi = false;
            capDir = Path.Combine(BridgeDir, "store4");
            Directory.CreateDirectory(capDir);
            PlayerPrefs.SetString("unlocked", string.Join(",", Progress.Order)); int reviewAsked = PlayerPrefs.GetInt("review_asked", 0); PlayerPrefs.SetInt("review_asked", 1); PlayerPrefs.Save();
            typeof(Progress).GetField("unlocked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
            FindFirstObjectByType<ItemBar>()?.Refresh();
            Skins.Apply(Targets.Hero, 0);
            HideHint(); SetUi(false); TopHud(false);
            var rig = CameraRig.Instance; float d0 = rig.distance, p0 = rig.pitch; trailerYaw = rig.yaw;
            Time.captureFramerate = 30; Random.InitState(7);
            Vector3 hp; lockFace = "wow";

            var wall = new List<Item>();
            if (!featureOnly)
            {
            // 1. GRAB, SWING & THROW: Thud bursts out of a block wall toward the player
            yield return FaceScene("toy_park", 4.6f, 3f, 14f);
            hp = HeroPos; hp.y = 0;
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) wall.Add(Put((x + y) % 3 == 0 ? "crate" : "foam_block", hp + CamFwd * 1.5f + CamRight * (x - 1.5f) * 0.72f + Vector3.up * (0.35f + y * 0.7f), CamFwd));
            Focus(hp + Vector3.up * 1.75f + CamFwd * 0.3f);
            yield return new WaitForSeconds(1.2f);
            yield return Burst("01_throw", 0.06f, 16, () =>
            {
                FlyTo(hp + Vector3.up * 1.75f + CamRight * 0.25f, 0.42f, 1.5f);
                foreach (var it in wall) { var rb = it != null ? it.GetComponent<Rigidbody>() : null; if (rb == null) continue; Vector3 o = rb.position - (hp + CamFwd * 1.2f + Vector3.up * 1.1f); rb.linearVelocity = o.normalized * 3.6f + Vector3.up * 3.2f - CamFwd * 0.8f; rb.angularVelocity = Random.insideUnitSphere * 7f; }
            }, 2);

            // 2. FOUR DISASTERS, one map each
            string[] dis = { "tornado", "tsunami", "meteor_rain", "black_hole" };
            string[] dmap = { "farm", "beach_town", "snow_town", "toy_park" };
            float[] wait = { 1.0f, 2.1f, 1.4f, 0.9f };
            for (int k = 0; k < 4; k++)
            {
                yield return FaceScene(dmap[k], 6.2f, 5f, 18f);
                hp = HeroPos; hp.y = 0;
                string[] stuff = { "crate", "beach_ball", "barrel", "foam_block", "present", "beach_ball" };
                for (int i = 0; i < stuff.Length; i++) Put(stuff[i], hp + CamFwd * (1.4f + (i % 3) * 0.8f) + CamRight * ((i % 2 == 0 ? -1f : 1f) * (0.9f + (i / 2) * 0.4f)) + Vector3.up * 0.6f, CamFwd);
                Focus(hp + Vector3.up * 2.0f);
                yield return new WaitForSeconds(0.6f);
                Disaster.Begin(dis[k]);
                if (k == 0) Disaster.Current.transform.position = hp + CamFwd * 3.4f + CamRight * 1.1f;
                if (k == 3) Disaster.Current.transform.position = hp + CamFwd * 1.9f + CamRight * 0.7f + Vector3.up * 3.3f;
                yield return new WaitForSeconds(wait[k]);
                yield return Burst("02_" + dis[k], 0.05f, 14, () =>
                {
                    FlyTo(hp + Vector3.up * 1.5f - CamRight * 0.55f, 0.42f, k % 2 == 0 ? 1.4f : -1.4f);
                    if (k == 2)     // two rocks timed for the picture: one just landing behind him, one on its way down
                    {
                        var fall = typeof(Disaster).GetMethod("Meteor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        Disaster.Current.StartCoroutine((IEnumerator)fall.Invoke(Disaster.Current, new object[] { hp + CamFwd * 2.6f + CamRight * 0.9f }));
                        Disaster.Current.StartCoroutine((IEnumerator)fall.Invoke(Disaster.Current, new object[] { hp + CamFwd * 4.5f - CamRight * 1.0f }));
                    }
                }, 2);
                if (Disaster.Current != null) Disaster.Current.Stop(false);
            }

            // 3. MAPS, DAY & NIGHT: one flight per map, dressed for the place
            string[] maps = { "toy_park", "farm", "beach_town", "snow_town" };
            int[] cycles = { 0, 1, 0, 2 }, skins = { 1, 5, 2, 3 };
            for (int m = 0; m < maps.Length; m++)
            {
                yield return FaceScene(maps[m], 6.4f, 4f, m == 2 ? -20f : 20f, cycles[m]);
                Skins.Apply(Targets.Hero, skins[m]);
                hp = HeroPos; hp.y = 0; float sd = m % 2 == 0 ? 1f : -1f;
                Focus(hp + CamRight * 0.2f * sd + Vector3.up * 1.7f);
                yield return new WaitForSeconds(0.5f);
                yield return Burst("06_map_" + m, 0.1f, 12, () => FlyTo(hp + CamRight * 0.9f * sd + Vector3.up * 1.6f, 0.45f, -1.6f * sd), 2);
                ResetDay();
            }
            Skins.Apply(Targets.Hero, 0);

            // 4. THREE ANIMALS: the bull has just tossed Thud, goat and ostrich look on
            yield return FaceScene("farm", 6.0f, 7f, 18f);
            hp = HeroPos; hp.y = 0;
            Put("bull", hp + CamFwd * 1.3f + CamRight * 0.35f + Vector3.up * 0.1f, -CamFwd - CamRight * 0.35f);
            Put("goat", hp + CamFwd * 0.5f - CamRight * 1.25f + Vector3.up * 0.1f, -CamFwd + CamRight * 0.55f);
            Put("ostrich", hp + CamFwd * 2.9f + CamRight * 1.75f + Vector3.up * 0.1f, -CamFwd - CamRight * 0.45f);
            Targets.Hero.transform.position += Vector3.up * 40f;             // out of the way while they settle
            Focus(hp + CamFwd * 0.9f + Vector3.up * 1.7f);
            yield return new WaitForSeconds(1.1f);
            Targets.Hero.transform.position -= Vector3.up * 39f; Physics.SyncTransforms();
            yield return Burst("03_animals", 0.05f, 16, () => FlyTo(hp + Vector3.up * 2.55f - CamRight * 0.25f + CamFwd * 0.3f, 0.4f, 1.9f), 2);

            // 5. TOY WEAPONS: tray on screen, a whole set of toys tossed up around Thud
            yield return FaceScene("beach_town", 7.3f, 6f, 12f);
            hp = HeroPos; hp.y = 0;
            string[] toys = { "toy_hammer", "spring_glove", "foam_bat", "party_bomb", "confetti_cannon", "chicken_flail", "pillow_mace", "bubble_wand" };
            var set = new List<Item>();
            for (int i = 0; i < toys.Length; i++)
            {
                float an = Mathf.Lerp(-115f, 115f, i / (toys.Length - 1f)) * Mathf.Deg2Rad;
                set.Add(Item.Spawn(toys[i], hp + CamRight * Mathf.Sin(an) * 0.92f + CamFwd * 0.7f + Vector3.up * (1.35f + Mathf.Cos(an) * 0.85f), Quaternion.LookRotation(CamFwd) * Quaternion.Euler(0, 0, -an * Mathf.Rad2Deg), false));
            }
            foreach (var it in set) it.GetComponent<Rigidbody>().isKinematic = true;
            Focus(hp + Vector3.up * 1.05f);
            yield return new WaitForSeconds(1.0f);
            SetUi(true); capUi = true; ShowTab(Cat.Toys); HideHint();
            yield return Burst("04_toys", 0.05f, 12, () =>
            {
                foreach (var it in set) { var rb = it.GetComponent<Rigidbody>(); rb.isKinematic = false; rb.linearVelocity = Vector3.up * 2.6f; rb.angularVelocity = CamFwd * Random.Range(-1.6f, 1.6f); }
                FlyTo(hp + Vector3.up * 1.25f, 0.35f, 0.5f);
            }, 2);
            capUi = false; SetUi(false);

            // 6. THREE VEHICLES: Thud drives the kart at the player, truck and rocket cart behind
            yield return FaceScene("farm", 6.0f, 9f, 24f);
            hp = HeroPos; hp.y = 0; float yaw6 = rig.yaw; Vector3 cf = CamFwd, cr = CamRight;
            var kart = Put("go_kart", hp + cf * 0.6f + Vector3.up * 0.15f, -cf - cr * 0.2f);
            Put("monster_truck", hp + cf * 4.2f + cr * 1.7f + Vector3.up * 0.2f, -cf - cr * 0.3f);
            Put("rocket_cart", hp + cf * 3.6f - cr * 1.9f + Vector3.up * 0.15f, -cf + cr * 0.45f);
            Targets.Hero.transform.position += Vector3.up * 40f;
            yield return new WaitForSeconds(1.2f);
            Targets.Hero.transform.position -= Vector3.up * 40f;
            kart.Activate(); yield return new WaitForSeconds(0.1f);
            rig.followYawOf = null; rig.distance = 6.4f; rig.pitch = 9f; rig.yaw = yaw6; Focus(hp + cf * 1.3f + Vector3.up * 1.25f);
            yield return new WaitForSeconds(1.0f);
            DriveMode.Instance.SetInput(new Vector2(0f, 0.5f), 3f); lockFace = "wow";
            yield return Burst("05_vehicles", 0.15f, 12, () => { rig.followYawOf = null; }, 2);
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            lockFace = "wow";

            // 7. BUILD, SAVE & SMASH IT: props tray, a domino run into a tower
            yield return FaceScene("snow_town", 6.8f, 16f, 25f);
            hp = HeroPos; hp.y = 0;
            Vector3 dir = (CamFwd * 0.85f + CamRight * 0.5f).normalized; Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < 14; i++) Put("domino", hp + dir * (0.9f + i * 0.48f) + side * Mathf.Sin(i * 0.45f) * 0.7f, dir);
            Vector3 t2 = hp + dir * 8.0f;
            for (int y = 0; y < 3; y++) for (int x = 0; x < 2; x++) Put("foam_block", t2 + side * (x - 0.5f) * 0.66f + Vector3.up * (0.33f + y * 0.66f), dir);
            Focus(hp + dir * 2.4f + Vector3.up * 0.55f);
            yield return new WaitForSeconds(1.2f);
            SetUi(true); capUi = true; ShowTab(Cat.Props); HideHint();
            yield return Burst("07_dominoes", 0.05f, 16, () => FlyTo(hp + dir * 0.9f + Vector3.up * 1.35f, 0.4f, -1.2f), 2);
            capUi = false; SetUi(false);

            // 8. AIM, THROW, HIT THE TARGET
            yield return FaceScene("beach_town", 4.8f, 4f, -8f);
            hp = HeroPos; hp.y = 0;
            Vector3 tgt = hp + CamRight * 2.6f + CamFwd * 1.2f;
            Put("target_board", tgt, (-CamRight * 0.45f - CamFwd).normalized);
            Focus(Vector3.Lerp(hp, tgt, 0.62f) + Vector3.up * 1.5f);
            yield return new WaitForSeconds(1.4f);
            yield return Burst("08_target", 0.05f, 16, () => FlyTo(tgt - CamRight * 1.0f + Vector3.up * 1.5f, 0.45f, -1.5f), 2);

            }

            // 9. FEATURE GRAPHIC: a wide frame, room for the logo on the left
            capW = 2048; capH = 1000;
            yield return FaceScene("toy_park", 3.3f, 2f, 12f);
            hp = HeroPos; hp.y = 0; wall.Clear();
            for (int y = 0; y < 4; y++) for (int x = 0; x < 5; x++) wall.Add(Put((x + y) % 3 == 0 ? "crate" : "foam_block", hp + CamFwd * 1.6f + CamRight * (x - 0.9f) * 0.74f + Vector3.up * (0.35f + y * 0.7f), CamFwd));
            Focus(hp - CamRight * 1.55f + Vector3.up * 1.45f);
            yield return new WaitForSeconds(1.0f);
            Disaster.Begin("tornado");
            yield return Burst("09_feature", 0.06f, 16, () =>
            {
                Disaster.Current.transform.position = hp + CamFwd * 5f + CamRight * 2.3f;
                FlyTo(hp + Vector3.up * 1.6f + CamRight * 0.1f, 0.42f, 1.5f);
                foreach (var it in wall) { var rb = it != null ? it.GetComponent<Rigidbody>() : null; if (rb == null) continue; Vector3 o = rb.position - (hp + CamFwd * 1.2f + Vector3.up * 1.0f); rb.linearVelocity = o.normalized * 3.4f + Vector3.up * 2.6f - CamFwd * 0.6f; rb.angularVelocity = Random.insideUnitSphere * 7f; }
            }, 2);
            if (Disaster.Current != null) Disaster.Current.Stop(false);

            Time.captureFramerate = 0; lockFace = null;
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            if (heroFollow != null) rig.target = heroFollow;
            TopHud(true); SetUi(true);
            rig.distance = d0; rig.pitch = p0; rig.yaw = trailerYaw;
            PlayerPrefs.DeleteKey("unlocked"); PlayerPrefs.SetInt("review_asked", reviewAsked); PlayerPrefs.Save();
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
