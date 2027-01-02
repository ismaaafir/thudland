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
    public sealed partial class DevTest : MonoBehaviour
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
        public static string Ui() => StartSuite("ui");                    // every screen, 9:16 and 20:9
        public static string Cap() => StartSuite("cap");         // more things than the limit, all of them used, in a storm
        public static string Offers() => StartSuite("offers");         // every ad moment: boosts, goal won, time over, interstitial rules
        public static string Land() => StartSuite("land");         // hard landings, frame by frame
        public static string Evidence() => StartSuite("evidence");         // pictures for the reviewers: every effect while it runs
        public static string Abuse() => StartSuite("abuse");
        public static string Edge() => StartSuite("edge");                // is Thud well in view wherever he stands?
        public static string Escape() => StartSuite("escape");
        public static string Taps() => StartSuite("taps");                // presses every button the way a finger does
        public static string MapThumbs() => StartSuite("mapthumbs");      // the map picker's pictures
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
        /// <summary>An editor without a screen has no end of frame.</summary>
        static object FrameEnd => Application.isBatchMode ? null : new WaitForEndOfFrame();

        void Awake() { Application.logMessageReceived += OnLog; }
        void OnDestroy() { Application.logMessageReceived -= OnLog; }
        void OnLog(string msg, string stack, LogType type)
        {
            if ((stack ?? "").Contains("UnityEditor.Search")) return;      // the editor's own search index, without a screen
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add(type + ": " + msg + " | " + (stack ?? "").Split('\n').FirstOrDefault());
            if (type == LogType.Exception && (stack ?? "").Contains("DevTest+<")) { report.Add("ABORTED"); Finish(); }   // the suite's coroutine died
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Path.Combine(BridgeDir, "shots"));
            foreach (var f in Directory.GetFiles(Path.Combine(BridgeDir, "shots"), suite + "_*.png")) File.Delete(f);
            yield return new WaitForSeconds(0.8f);
            game = FindFirstObjectByType<ThudGame>();
            if (suite == "ui")
            {
                PlayerPrefs.DeleteKey("xp"); PlayerPrefs.DeleteKey("unlocked"); typeof(Progress).GetField("unlocked", Priv0)?.SetValue(null, null);
                yield return new WaitForSeconds(0.6f); Shot("ui_01_title"); yield return new WaitForSeconds(0.5f); Shot("ui_02_title_wave"); yield return new WaitForSeconds(6f); Shot("ui_03_title_later");
            }
            var start = typeof(ThudGame).GetMethod("StartSandbox", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (suite == "all" || suite == "taps") AuditTaps("title");
            if (suite.StartsWith("store") || suite.StartsWith("trailer") || suite == "mapthumbs" || suite == "facediag") CameraRig.Instance.clearView = false;   // framed by hand
            start?.Invoke(game, null);
            yield return new WaitForSeconds(2f);
            if (suite != "maps" && MapManager.Instance != null) { MapManager.Instance.Load("toy_park", false); yield return new WaitForSeconds(0.6f); }   // same ground every run
            Shot("00_sandbox");
            if (suite == "ui") yield return UiRun();
            if (suite == "night" || suite == "nightlook" || suite == "nightlang" || suite == "nightbot" || suite == "nightstore") yield return NightSuites();
            if (suite == "all" || suite == "taps") yield return TapsRun();
            if (suite == "all" || suite == "abuse") yield return AbuseRun();
            if (suite == "all" || suite == "edge") yield return EdgeRun();
            if (suite == "cap") yield return CapRun();
            if (suite == "offers") yield return OffersRun();
            if (suite == "land") yield return LandRun();
            if (suite == "evidence") yield return EvidenceRun();
            if (suite == "all" || suite == "escape") yield return EscapeRun();
            if (suite == "mapthumbs") yield return MapThumbsRun();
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
            Finish();
        }

        void Finish()
        {
            Time.captureFramerate = 0;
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
                    float move = 0f; bool shot = false;
                    for (float t = 0; t < 4f; t += 0.1f) { yield return new WaitForSeconds(0.1f); move = Mathf.Max(move, (HeroPos - h0).magnitude); peak = Mathf.Max(peak, HeroPos.y); if (round == 0 && !shot && (move > 0.35f || t > 3f)) { shot = true; Shot("animals_" + id + "_act"); } }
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

        const System.Reflection.BindingFlags Priv0 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;

        IEnumerator UiRun()
        {
            object Call(string m, params object[] a) => typeof(ThudGame).GetMethod(m, Priv).Invoke(game, a);
            Shot("ui_04_sandbox"); Targets.Hero.Wave(2.4f); yield return new WaitForSeconds(0.9f); Shot("ui_05_wave"); yield return new WaitForSeconds(2f);
            foreach (var c in new[] { Cat.Animals, Cat.Vehicles, Cat.Disasters }) { ShowTab(c); yield return new WaitForSeconds(0.3f); Shot("ui_06_tab_" + c); }
            Call("ShowMaps"); yield return new WaitForSeconds(0.3f); Shot("ui_07_maps"); Call("Back"); yield return new WaitForSeconds(0.2f);
            Progress.ShowOffer(FindFirstObjectByType<ItemBar>().canvas, "spring_glove", null, null); yield return new WaitForSeconds(0.3f); Shot("ui_08_offer"); Call("Back"); yield return new WaitForSeconds(0.2f);
            Settings.OpenSkins(); yield return new WaitForSeconds(0.3f); Shot("ui_09_skins"); Call("Back"); yield return new WaitForSeconds(0.2f);
            Call("ShowMenu"); yield return new WaitForSeconds(0.3f); Shot("ui_10_menu"); Call("Back"); yield return new WaitForSeconds(0.2f);
            var goals = FindFirstObjectByType<Goals>(); goals.StartNext(); yield return new WaitForSeconds(0.5f); Progress.Unlock("spring_glove"); Call("Toast", "Saved 20 things to slot 3"); yield return new WaitForSeconds(0.6f); Shot("ui_11_goal_unlock"); goals.Stop(false);
            yield return new WaitForSeconds(6f);
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == "Button_DAY" || b.name == "Button_SUNNY") b.onClick.Invoke();
            yield return new WaitForSeconds(1.2f); Shot("ui_12_dusk_rain");
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == "Button_DAY" || b.name == "Button_SUNNY") b.onClick.Invoke();
            Call("Back"); yield return new WaitForSeconds(1.2f); Shot("ui_13_back_opens_menu"); Call("Back");
            var kart = Item.Spawn("go_kart", HeroPos - Vector3.up * HeroPos.y + CamFwd * 2.5f, Quaternion.LookRotation(CamFwd)); yield return new WaitForSeconds(0.5f); kart.Activate(); yield return new WaitForSeconds(1.2f); Shot("ui_14_drive");
            Call("Back"); yield return new WaitForSeconds(0.6f); report.Add("back leaves the car: " + !DriveMode.Active);
            PlayerPrefs.DeleteKey("unlocked"); PlayerPrefs.DeleteKey("xp"); PlayerPrefs.Save();
        }

        // ---------------- finger tests: every press goes through the same raycast as a real touch ----------------
        int tapsOk, tapsDead;
        static readonly List<UnityEngine.EventSystems.RaycastResult> tapHits = new List<UnityEngine.EventSystems.RaycastResult>();

        static Vector2 TapPoint(RectTransform rt)
        {
            return RectTransformUtility.WorldToScreenPoint(CanvasCam(rt), rt.TransformPoint(rt.rect.center));
        }
        static Camera CanvasCam(RectTransform rt)
        {
            var c = rt.GetComponentInParent<Canvas>().rootCanvas; return c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        }

        static GameObject TapTarget(Vector2 at, out UnityEngine.EventSystems.PointerEventData e)
        {
            var es = UnityEngine.EventSystems.EventSystem.current; e = new UnityEngine.EventSystems.PointerEventData(es) { position = at };
            tapHits.Clear(); es.RaycastAll(e, tapHits);
            return tapHits.Count == 0 ? null : UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(tapHits[0].gameObject);
        }

        static Transform TopLayer()
        {
            var root = FindFirstObjectByType<Canvas>().rootCanvas.transform;
            Transform top = null;
            foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == "Dim") top = t.parent;
            return top;
        }

        /// <summary>Does a tap in the middle of each visible button reach that button?</summary>
        void AuditTaps(string screen)
        {
            var top = TopLayer(); int n = 0; var small = new List<string>();
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (!b.isActiveAndEnabled || !b.interactable || b.name == "Dim" || (top != null && !b.transform.IsChildOf(top))) continue;
                var rt = (RectTransform)b.transform; Vector2 at = TapPoint(rt);
                if (at.x < 0 || at.y < 0 || at.x > Screen.width || at.y > Screen.height) continue;
                var mask = b.GetComponentInParent<RectMask2D>();
                if (mask != null && !RectTransformUtility.RectangleContainsScreenPoint(mask.rectTransform, at, CanvasCam(rt))) continue;
                n++;
                var got = TapTarget(at, out _);
                if (got == b.gameObject) tapsOk++;
                else { tapsDead++; report.Add($"DEAD BUTTON {screen}/{b.name}: the tap lands on {(got == null ? "nothing" : got.name)}"); }
                if (Mathf.Min(rt.rect.width, rt.rect.height) < 110f) small.Add($"{b.name} {rt.rect.width:0}x{rt.rect.height:0}");
            }
            if (top != null)
            {
                // a tap on the card itself, away from its buttons, must not close it
                var card = top.Find("Panel") as RectTransform;
                if (card != null) { var got = TapTarget(TapPoint(card) + new Vector2(0, 0), out _); if (got != null && got.name == "Dim") { tapsDead++; report.Add($"DEAD CARD {screen}: a tap on the card closes it"); } }
            }
            report.Add($"taps {screen}: {n} buttons" + (small.Count > 0 ? ", under 110 units: " + string.Join(", ", small) : ""));
        }

        bool Tap(string name)
        {
            var top = TopLayer();
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (b.name != name || (top != null && !b.transform.IsChildOf(top))) continue;
                var got = TapTarget(TapPoint((RectTransform)b.transform), out var e);
                if (got != b.gameObject) { report.Add($"TAP MISSED {name}: landed on {(got == null ? "nothing" : got.name)}"); return false; }
                UnityEngine.EventSystems.ExecuteEvents.Execute(got, e, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler); return true;
            }
            report.Add("TAP: no button " + name); return false;
        }

        IEnumerator TapsRun()
        {
            object Call(string m, params object[] a) => typeof(ThudGame).GetMethod(m, Priv).Invoke(game, a);
            WaitForSeconds w = new WaitForSeconds(0.35f); bool ok;
            foreach (var id in MapManager.Ids) Progress.Unlock(id);
            PlayerPrefs.SetInt("stars", 2);      // few enough that a locked skin is still locked
            yield return new WaitForSeconds(6.5f);
            foreach (Cat c in System.Enum.GetValues(typeof(Cat))) { ShowTab(c); yield return w; AuditTaps("tray " + c); }
            for (int i = 1; i <= MapManager.Ids.Length; i++)
            {
                string id = MapManager.Ids[i % MapManager.Ids.Length];
                Call("ShowMaps"); yield return w; if (i == 1) AuditTaps("maps");
                Tap("Map_" + id); yield return new WaitForSeconds(1f);
                ok = MapManager.Instance.Current.id == id; report.Add($"tap map {id}: {(ok ? "ok" : "FAILED, still " + MapManager.Instance.Current.id)}"); if (!ok) tapsDead++;
                report.Add($"  draw: {UnityEditor.UnityStats.batches} batches, {UnityEditor.UnityStats.setPassCalls} set-pass, {UnityEditor.UnityStats.triangles / 1000}k tris, {UnityEditor.UnityStats.shadowCasters} shadow casters"); Shot("taps_map_" + id);
            }
            var by = new Dictionary<string, (int r, int m, int s)>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                string k = r.transform.root.name + (r.transform.root.name.StartsWith("Map_") ? "" : "/" + r.GetType().Name); by.TryGetValue(k, out var v);
                by[k] = (v.r + 1, v.m + r.sharedMaterials.Length, v.s + (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off ? 1 : 0));
            }
            report.Add("renderers: " + string.Join("; ", by.OrderByDescending(k => k.Value.m).Take(14).Select(k => $"{k.Key} {k.Value.r} ({k.Value.m} materials, {k.Value.s} shadow)")));
            var rig = CameraRig.Instance; Vector3 toCam = Flat(rig.transform.position - HeroPos);
            rig.SetScenery(new[] { new Bounds(new Vector3(HeroPos.x, 0.5f, HeroPos.z) + toCam * 1.6f, new Vector3(1.2f, 1f, 1.2f)) });
            yield return new WaitForSeconds(1.8f); float up = rig.Lift; rig.SetScenery(new Bounds[0]); yield return new WaitForSeconds(2.5f);
            ok = up > 5f && rig.Lift < 1f; report.Add($"bush in front of Thud: camera rises {up:F0} degrees, then back to {rig.Lift:F1}: {(ok ? "ok" : "FAILED")}");
            Settings.OpenSkins(); yield return w; AuditTaps("skins"); Tap("Skin2"); yield return w;
            ok = Skins.Current == 2; report.Add("tap skin 2: " + (ok ? "ok" : "FAILED")); if (!ok) tapsDead++; Skins.Apply(Targets.Hero, 0);
            Settings.OpenSkins(); yield return w; Tap("Skin8"); yield return w; AuditTaps("skin offer"); Call("Back"); yield return w;
            Call("ShowMenu"); yield return w; AuditTaps("menu"); Tap("Button_SAVE SCENE"); yield return w; AuditTaps("save"); Call("Back"); yield return w;
            Call("ShowMenu"); yield return w; Tap("Button_LOAD SCENE"); yield return w; AuditTaps("load"); Call("Back"); yield return w;
            Settings.AskReview(FindFirstObjectByType<ItemBar>().canvas); yield return w; AuditTaps("review"); Call("Back"); yield return w;
            var goals = FindFirstObjectByType<Goals>(); goals.StartNext(); yield return w; AuditTaps("goal"); goals.Stop(false); yield return w;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) report.Add($"canvas {c.name} {((RectTransform)c.transform).rect.size} scale {c.scaleFactor:F2}");
            report.Add($"TAPS: {tapsOk} reach their button, {tapsDead} do not");
        }

        /// <summary>The map picker's four pictures: the map with Thud in it, as the player sees it.</summary>
        IEnumerator MapThumbsRun()
        {
            string dir = Path.Combine(BridgeDir, "mapthumbs"); Directory.CreateDirectory(dir);
            SetUi(false); capUi = false; altW = 0; lockFace = "wow"; Skins.Apply(Targets.Hero, 0);
            float[] dist = { 6.6f, 7.4f, 7.0f, 7.0f, 7.6f }, yaw = { 14f, 10f, 8f, -10f, 6f };
            for (int i = 0; i < MapManager.Ids.Length; i++)
            {
                capW = 1024; capH = 768;
                yield return FaceScene(MapManager.Ids[i], dist[i], 13f, yaw[i]);
                Vector3 hp = HeroPos; hp.y = 0; Focus(hp + Vector3.up * 1.7f); CameraRig.Instance.pitch = 13f; Targets.Hero.Release(Vector3.zero);
                yield return new WaitForSeconds(1f); Targets.Hero.Wave(2.5f); yield return new WaitForSeconds(0.9f);
                Frame(Path.Combine(dir, MapManager.Ids[i] + ".jpg"));
            }
            lockFace = null; if (heroFollow != null) CameraRig.Instance.target = heroFollow; SetUi(true);
        }

        IEnumerator ProgressRun()
        {
            PlayerPrefs.DeleteKey("xp"); PlayerPrefs.DeleteKey("unlocked"); PlayerPrefs.Save();
            typeof(Progress).GetField("unlocked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
            FindFirstObjectByType<ItemBar>()?.Refresh(); foreach (var uc in FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (uc.name.StartsWith("Unlocked_")) Destroy(uc.gameObject);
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
            Ads.I.Rules.OnBreak();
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
            for (int i = 1; i < 10; i++) { Skins.Apply(Targets.Hero, i); yield return new WaitForSeconds(0.25f); Shot($"skinplay_{i:00}"); }      // from the play camera: are the eyes in view?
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
            int n = Mathf.RoundToInt(seconds * 30f); var rings = new List<string>();
            for (int i = 0; i < n; i++)
            {
                perFrame?.Invoke(i);
                yield return FrameEnd;
                var ringT = GameObject.Find("GrabFx/Ring"); var rc = Camera.main; rc.aspect = capW / (float)capH;
                Vector3 vp = ringT != null ? rc.WorldToViewportPoint(ringT.transform.position) : Vector3.back; rc.ResetAspect();
                rings.Add(vp.z > 0f ? vp.x.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) + " " + vp.y.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) : "-");
                Frame(Path.Combine(dir, i.ToString("0000") + ".jpg"));
            }
            File.WriteAllLines(Path.Combine(capDir, shot + ".rings.txt"), rings);
            report.Add($"clip {shot}: {n} frames");
        }

        int altW, altH; float capRoll;                    // second size rendered from the same instant ("<slot>p"), camera tilt for action shots
        void Frame(string path)
        {
            Snap(path);
            if (altW == 0) return;
            int w = capW, h = capH; capW = altW; capH = altH;
            string d = Path.GetDirectoryName(path) + "p"; Directory.CreateDirectory(d); Snap(Path.Combine(d, Path.GetFileName(path)));
            capW = w; capH = h;
        }

        void Clouds(bool on) { var c = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t => t.name == "Clouds" && t.gameObject.scene.IsValid()); if (c != null) c.gameObject.SetActive(on); }

        void Snap(string path)
        {
            var cam = Camera.main; if (cam == null) return;
            if (lockFace != null) Targets.Hero.SetFace(lockFace, 1f);
            var rt = RenderTexture.GetTemporary(capW, capH, 24, RenderTextureFormat.ARGB32);
            Canvas[] canvases = capUi ? FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray() : new Canvas[0];
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.5f; }
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.aspect = capW / (float)capH; var rot0 = cam.transform.rotation; if (capRoll != 0f) cam.transform.Rotate(0f, 0f, capRoll, Space.Self);
            if (capUi) Canvas.ForceUpdateCanvases();
            cam.Render();
            var tex = new Texture2D(capW, capH, TextureFormat.RGB24, false);
            var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, capW, capH), 0, 0); tex.Apply(); RenderTexture.active = old;
            cam.targetTexture = prev; cam.ResetAspect(); cam.transform.rotation = rot0;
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
            FindFirstObjectByType<ItemBar>()?.Refresh(); foreach (var uc in FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (uc.name.StartsWith("Unlocked_")) Destroy(uc.gameObject);
            Skins.Apply(Targets.Hero, 0);
            HideHint(); SetUi(false); TopHud(false);
            var rig = CameraRig.Instance; float d0 = rig.distance, p0 = rig.pitch; trailerYaw = rig.yaw;
            float k = wide ? 0.66f : 1f; Vector3 hp;
            Time.captureFramerate = 30; Random.InitState(5);

            if (File.Exists(Path.Combine(BridgeDir, "getup_only.txt")) && File.ReadAllText(Path.Combine(BridgeDir, "getup_only.txt")).Trim() == "1") goto getup;
            if (File.Exists(Path.Combine(BridgeDir, "getup_only.txt")) && File.ReadAllText(Path.Combine(BridgeDir, "getup_only.txt")).Trim() == "ui") goto phone;
            // close-up: the ring takes his hand
            yield return FaceScene("toy_park", wide ? 1.35f : 2.4f, 3f, 10f);
            hp = HeroPos; hp.y = 0; Targets.Hero.Release(Vector3.zero); Focus(hp + Vector3.up * (wide ? 1.12f : 1.2f));
            yield return new WaitForSeconds(0.9f);
            {
                Vector3 c0 = Part("LowerArm", "L"); if (Vector3.Dot(c0 - HeroPos, CamRight) < Vector3.Dot(Part("LowerArm", "R") - HeroPos, CamRight)) c0 = Part("LowerArm", "R");
                yield return Clip("00_close", 1.0f, f => { if (f == 4) { Finger("Begin", c0); Targets.Hero.SetFace("shock", 2f); } if (f > 4) { Finger("Move", c0 + (CamRight * 0.35f + Vector3.up * 0.75f) * Mathf.SmoothStep(0f, 1f, (f - 4) / 16f)); KeepFacing(); } });
                Finger("End");
            }

            // 0. the core of the game: a finger grabs his hand, swings him and lets go into a tower
            yield return FaceScene("toy_park", wide ? 3.5f : 4.1f, 5f, 10f);
            hp = HeroPos; hp.y = 0;
            for (int y = 0; y < 5; y++) for (int x = 0; x < 2; x++) for (int z = 0; z < 2; z++) Put((x + y + z) % 3 == 0 ? "crate" : "foam_block", hp + CamRight * (2.5f + x * 0.7f) + CamFwd * (z - 0.4f) * 0.7f + Vector3.up * (0.35f + y * 0.68f), CamFwd);
            Targets.Hero.Release(Vector3.zero);
            Focus(hp + CamRight * (wide ? 0.6f : 0.35f) + Vector3.up * (wide ? 1.2f : 1.6f)); var fc0 = focusT.position;
            yield return new WaitForSeconds(0.9f);
            {
                Vector3 h0 = Part("LowerArm", "L"); if (Vector3.Dot(h0 - HeroPos, CamRight) < Vector3.Dot(Part("LowerArm", "R") - HeroPos, CamRight)) h0 = Part("LowerArm", "R");
                Vector3 R(float x, float y) => hp + CamRight * x + Vector3.up * y;
                Vector3[] path = { h0, R(0.5f, 1.9f), R(-0.3f, 2.5f), R(-0.9f, 2.2f), R(-0.2f, 1.9f), R(0.7f, 2.6f), R(0.3f, 2.9f), R(-0.9f, 2.5f), R(-0.7f, 1.9f), R(0.4f, 2.0f), R(1.7f, 2.7f) };
                yield return Clip("00_grab", 3.0f, f =>
                {
                    if (f == 8) Finger("Begin", h0);
                    if (f > 8 && f < 58) Finger("Move", Arc(path, (f - 8) / 49f));
                    if (f == 58) Finger("End");
                    if (f > 46) focusT.position = Vector3.Lerp(fc0, fc0 + CamRight * (wide ? 0.9f : 1.6f), Mathf.SmoothStep(0, 1, (f - 46) / 16f));
                });
            }

            // 1. hook: face to face, then the spring glove knocks him through a wall of blocks
            yield return FaceScene("toy_park", 3.8f * k, 5f, 8f);
            hp = HeroPos; hp.y = 0;
            var glove = Item.Spawn("spring_glove", hp + CamRight * 1.75f + Vector3.up * 1.0f, Quaternion.LookRotation(CamFwd) * Quaternion.Euler(0, 0, 90f), false);
            glove.GetComponent<Rigidbody>().isKinematic = true;
            for (int y = 0; y < 4; y++) for (int z = 0; z < 3; z++) Put((y + z) % 3 == 0 ? "crate" : "foam_block", hp - CamRight * (wide ? 2.6f : 1.9f) + CamFwd * (z + (wide ? 0.15f : 0.55f)) * 0.72f + Vector3.up * (0.35f + y * 0.7f), CamRight);
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(0.9f);
            yield return Clip("01_punch", 2.4f, f => { if (f == 9) glove.Activate(); });

            // 1b. the confetti cannon, point blank, then the party bomb under his feet
            yield return FaceScene("beach_town", 3.9f * k, 5f, -10f);
            hp = HeroPos; hp.y = 0;
            var can1 = Item.Spawn("confetti_cannon", hp - CamRight * 1.5f + Vector3.up * 1.05f, Quaternion.LookRotation(CamFwd) * Quaternion.Euler(0, 0, -90f), false); can1.GetComponent<Rigidbody>().isKinematic = true;
            Targets.Hero.Release(Vector3.zero); Focus(hp + Vector3.up * 0.25f); yield return new WaitForSeconds(0.9f); float fs0 = rig.followSharpness; rig.followSharpness = 14f;
            void Track(float up, float share) { Vector3 q = HeroPos; focusT.position = hp + CamRight * Vector3.Dot(q - hp, CamRight) * share + Vector3.up * (up + Mathf.Max(0f, q.y - 0.75f) * share); }
            yield return Clip("01_cannon", 1.6f, f =>
            {
                rig.followSharpness = 30f; Track(0.25f, 0.94f);
                if (f == 7) { can1.Activate(); Fx.Confetti(can1.transform.position + CamRight * 0.6f, CamRight + Vector3.up * 0.4f, 90); FlyTo(hp + CamRight * 1.5f + Vector3.up * 2.0f, 0.5f, -2.0f); GrabFx.Trail(Targets.Hero.pelvis, 0.9f); Targets.Hero.SetFace("shock", 2f); }
                if (f > 7) KeepFacing(0.6f);
            });
            yield return FaceScene("snow_town", 4.2f * k, 5f, 12f);
            hp = HeroPos; hp.y = 0; var bomb1 = Put("party_bomb", hp - CamFwd * 0.75f + CamRight * 0.45f + Vector3.up * 0.4f, CamFwd);
            Targets.Hero.Release(Vector3.zero); rig.followSharpness = 14f; Focus(hp + Vector3.up * 0.3f); yield return new WaitForSeconds(0.9f); bomb1.Activate(); yield return new WaitForSeconds(0.75f);
            yield return Clip("01_bomb", 2.4f, f => { KeepFacing(0.7f); Track(0.3f, 0.8f); });
            rig.followSharpness = fs0;

            // 2. the bull: charges from behind the camera's subject, straight through him
            yield return FaceScene("farm", 4.7f * k, 7f, 20f);
            hp = HeroPos; hp.y = 0;
            var bull = Put("bull", hp + CamFwd * 3.0f + CamRight * (wide ? 4.4f : 3.1f) + Vector3.up * 0.1f, -CamFwd * 0.7f - CamRight * 0.72f);
            Put("goat", hp + CamFwd * 1.8f - CamRight * 1.9f + Vector3.up * 0.1f, -CamFwd + CamRight * 0.4f);
            Put("ostrich", hp + CamFwd * 4.4f - CamRight * 0.4f + Vector3.up * 0.1f, -CamFwd - CamRight * 0.5f);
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
            DriveMode.Instance.SetInput(new Vector2(0f, 1f), 6f); float yawK = Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg; Focus(hp);
            yield return Clip("03_kart", 3.0f, f =>
            {
                var rbk = kart.GetComponentInChildren<Rigidbody>();                 // the camera rides ahead of the kart: his face, then the crates fly past
                Vector3 at = DriveMode.Active ? rbk.worldCenterOfMass : HeroPos; rig.followSharpness = 40f; focusT.position = at + go * 0.25f + Vector3.up * (wide ? 0.02f : -0.1f);
                rig.followYawOf = null; rig.yaw = yawK + 180f - 42f; rig.distance = 4.6f * k; rig.pitch = 11f; rig.target = focusT;
            });
            rig.followSharpness = fs0;
            if (DriveMode.Active) DriveMode.Instance.Exit(false);

            // 3b. the rocket cart: a side view, flame and smoke
            yield return FaceScene("beach_town", 7.5f * k, 10f, 200f);
            hp = HeroPos; hp.y = 0; Vector3 rg = CamRight;
            var rock3 = Put("rocket_cart", hp - rg * 5.5f + CamFwd * 1.2f + Vector3.up * 0.25f, rg);
            for (int y = 0; y < 3; y++) Put(y == 1 ? "foam_block" : "crate", hp + rg * 0.6f + CamFwd * 1.2f + Vector3.up * (0.4f + y * 0.72f), rg);
            Targets.Hero.transform.position += Vector3.up * 40f; yield return new WaitForSeconds(0.8f); Targets.Hero.transform.position -= Vector3.up * 40f;
            rock3.Activate(); yield return new WaitForSeconds(0.5f); float yw3 = rig.yaw;
            var tl3 = new GameObject("Tail3").transform; tl3.SetParent(rock3.transform, false); tl3.localPosition = new Vector3(0f, 0.6f, -1.0f); GrabFx.Comet(tl3);
            Focus(hp + CamFwd * 1.2f + Vector3.up * (wide ? 1.2f : 1.5f)); float yaw3 = trailerYaw + 200f;
            DriveMode.Instance.SetInput(new Vector2(0f, 1f), 6f);
            yield return Clip("03_rocket", 2.0f, f =>
            {
                var rb3 = rock3.GetComponentInChildren<Rigidbody>();
                rig.followYawOf = null; rig.yaw = yaw3 - 36f; rig.distance = 5.0f * k; rig.pitch = 8f; rig.target = focusT;
                Vector3 mid3 = hp - rg * 1.6f + CamFwd * 1.2f; float along3 = Vector3.Dot(rb3.worldCenterOfMass - mid3, rg);      // he shoots across the picture
                rig.followSharpness = 40f; focusT.position = mid3 + rg * along3 * 0.80f + Vector3.up * (wide ? 0.42f : 0.25f);
                foreach (var rb in rock3.GetComponentsInChildren<Rigidbody>()) { var v = rb.linearVelocity; float want = Mathf.Min(8.5f, 3f + f * 0.2f); rb.linearVelocity = new Vector3(rg.x * want, v.y, rg.z * want); }
            });
            rig.followSharpness = fs0;
            if (DriveMode.Active) DriveMode.Instance.Exit(false);

            // 4-7. the four disasters, Thud loose in all of them
            string[] dis = { "tornado", "meteor_rain", "black_hole", "tsunami" };
            string[] dmap = { "toy_park", "snow_town", "farm", "beach_town" };
            float[] yaws = { 18f, 18f, 62f, 18f };
            string[] clip = { "04_tornado", "05_meteors", "06_blackhole", "07_tsunami" };
            float[] wait = { 0.7f, 0.1f, 0.3f, 1.35f }, len = { 2.4f, 2.4f, 2.4f, 2.2f }, dist = { wide ? 7.2f : 5.2f, wide ? 7.5f : 6.2f, wide ? 7.2f : 5.7f, wide ? 10f : 7.0f };
            for (int n = 0; n < 4; n++)
            {
                yield return FaceScene(dmap[n], dist[n] * k, n == 1 ? 1f : 9f, yaws[n], n == 1 ? 2 : n == 2 ? 1 : 0);
                hp = HeroPos; hp.y = 0;
                string[] stuff = { "crate", "beach_ball", "barrel", "foam_block", "present", "beach_ball", "crate", "present" };
                for (int i = 0; i < stuff.Length; i++) Put(stuff[i], hp + CamFwd * (0.8f + (i % 4) * 0.8f) + CamRight * ((i % 2 == 0 ? -1f : 1f) * ((n == 3 ? 1.7f : 0.9f) + (i / 2) * 0.45f)) + Vector3.up * 0.6f, CamFwd);
                if (n != 3) Targets.Hero.Release(Vector3.zero);
                yield return new WaitForSeconds(0.7f);
                Disaster.Begin(dis[n]);
                var fallT = typeof(Disaster).GetMethod("Meteor", Priv);
                void RockT(float x, float z) { if (Disaster.Current != null) Disaster.Current.StartCoroutine((IEnumerator)fallT.Invoke(Disaster.Current, new object[] { hp + CamFwd * z + CamRight * x })); }
                if (n == 3) { yield return null; yield return null; rig.yaw += 20f; }
                Vector3 td0 = hp + CamFwd * 2.9f + CamRight * 0.5f;
                if (n == 0) { Disaster.Current.transform.position = td0; Focus(hp + CamFwd * 0.6f + Vector3.up * (wide ? 1.9f : 2.2f)); }
                if (n == 2) Disaster.Current.transform.position = hp + CamFwd * 1.6f + Vector3.up * 3.2f;
                if (n > 0) Focus(hp + Vector3.up * (n == 1 ? (wide ? 1.7f : 2.2f) : n == 2 ? (wide ? 3.1f : 2.5f) : wide ? 1.7f : 2.2f));
                yield return new WaitForSeconds(wait[n]);
                yield return Clip(clip[n], len[n], f => { if (n == 1) { if (f == 2) RockT(1.4f, 2.4f); if (f == 8) RockT(-1.5f, 3.2f); if (f == 14) RockT(0.1f, 0.35f); if (f == 20) RockT(1.8f, 5f); if (f == 27) RockT(-0.6f, 4.4f); if (f == 36) RockT(1.0f, 3f); if (f == 45) RockT(-1.6f, 2.6f); }
                    if (n == 3 && f == 6) FlyTo(hp + Vector3.up * 2.3f - CamFwd * 1.4f, 0.5f, -1.0f);
                    if (n == 0 && f > 3)                              // round and up the funnel, the way the lift carries him
                    {
                        float a = f * 0.17f + 2.6f, rad = 1.15f + f * 0.012f; Vector3 want = td0 + (CamRight * Mathf.Cos(a) - CamFwd * Mathf.Sin(a)) * rad + Vector3.up * (0.9f + f * 0.045f);
                        Vector3 dv = Vector3.ClampMagnitude((want - HeroPos) * 7f, 11f); Targets.Hero.GoLimp(1f);
                        foreach (var b in Targets.Hero.Bodies) b.linearVelocity = Vector3.Lerp(b.linearVelocity, dv, 0.45f);
                    }
                    if (n == 2 && f > 2)                              // Thud circles the hole, then slips in
                    {
                        float a = f * 0.13f + 3.3f, rad = Mathf.Max(0.9f, 1.9f - f * 0.012f); Vector3 want = hp + CamFwd * 1.1f + Vector3.up * 3.0f + (CamRight * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a) * 0.75f) * rad;
                        Vector3 dv = Vector3.ClampMagnitude((want - HeroPos) * 7f, 11f); Targets.Hero.GoLimp(1f);
                        foreach (var b in Targets.Hero.Bodies) b.linearVelocity = Vector3.Lerp(b.linearVelocity, dv, 0.45f);
                    }
                    if (n == 0 && Disaster.Current != null) Disaster.Current.transform.position = td0 + CamRight * Mathf.Sin(f * 0.05f) * 0.5f; });
                if (Disaster.Current != null) Disaster.Current.Stop(false);
                ResetDay();
            }

            // 8. skins: a hat change on every beat
            yield return FaceScene("beach_town", 2.6f * k, 3f, 6f);
            hp = HeroPos; hp.y = 0; Focus(hp + Vector3.up * (wide ? 0.62f : 1.15f));
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(0.6f);
            int[] looks = { 1, 7, 5, 8, 6, 4, 9, 2 };
            yield return Clip("08_skins", 1.7f, f => { if (f % 6 == 0 && f / 6 < looks.Length) { Skins.Apply(Targets.Hero, looks[f / 6]); Fx.Sparkle(HeroPos + Vector3.up * 1.1f, UiKit.Yellow); } });
            Skins.Apply(Targets.Hero, 0);

            // 8b. a goal: Thud into the target, stars
            yield return FaceScene("beach_town", wide ? 3.6f : 4.8f, 4f, -8f);
            hp = HeroPos; hp.y = 0; PlayerPrefs.SetInt("stars", 7);
            Goals.Instance.GetType().GetField("next", Priv).SetValue(Goals.Instance, 1); Goals.Instance.StartNext(); yield return null;
            var tbT = Item.All.Last(x => x != null && x.id == "target_board"); Vector3 tpT = hp + CamRight * 1.4f + CamFwd * 1.8f;
            tbT.transform.SetPositionAndRotation(tpT + Vector3.up * 0.02f, Quaternion.LookRotation((-CamRight * 0.4f - CamFwd).normalized)); Physics.SyncTransforms();
            Focus(hp + CamRight * 0.5f + CamFwd * 0.6f + Vector3.up * (wide ? 1.2f : 1.5f)); Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(0.9f);
            if (!wide) { SetUi(true); TopHud(false); capUi = true; }
            yield return Clip("11_goal", 2.0f, f => { if (f == 8) { FlyTo(tpT + Vector3.up * 1.2f, 0.55f, -1.4f); GrabFx.Trail(Targets.Hero.pelvis, 0.9f); } });
            capUi = false; SetUi(false); Goals.Instance.Stop(false); PlayerPrefs.SetInt("stars", 0);

            phone:
            yield return null; var goalCard = GameObject.Find("GoalCard"); if (goalCard != null) Destroy(goalCard);   // the goal shot leaves its card open
            foreach (var sc in FindObjectsByType<UnityEngine.UI.CanvasScaler>(FindObjectsSortMode.None)) sc.matchWidthOrHeight = wide ? 1f : 0f;
            // 9. the real screen: pick a toy from the tray, tap it
            yield return FaceScene("toy_park", wide ? 4.4f : d0 * k, wide ? 8f : p0, 0f);
            if (wide) { hp = HeroPos; hp.y = 0; Focus(hp + Vector3.up * 0.45f); } else if (heroFollow != null) rig.target = heroFollow;
            Targets.Hero.Release(Vector3.zero);
            TopHud(!wide); SetUi(true); HideHint(); capUi = true; ShowTab(Cat.Toys);
            yield return new WaitForSeconds(0.6f);
            Item spawned = null; hp = HeroPos; hp.y = 0;
            yield return Clip("09_ui", 3.0f, f =>
            {
                if (f == 8) { spawned = Item.Spawn("toy_hammer", hp + CamRight * (wide ? 1.45f : 1.7f) + CamFwd * 0.4f + Vector3.up * 1.3f, Quaternion.identity); }
                if (f == 34 && spawned != null) spawned.Activate();
            });
            // 9b. what is in the tray: one tab, one thing, five times
            yield return FaceScene("toy_park", wide ? 4.4f : 6.2f, wide ? 8f : 12f, 0f);
            hp = HeroPos; hp.y = 0; Focus(hp + Vector3.up * (wide ? 0.45f : 0.75f)); Targets.Hero.Release(Vector3.zero);
            Cat[] tabs = { Cat.Toys, Cat.Animals, Cat.Vehicles, Cat.Props, Cat.Disasters }; string[] one = { "party_bomb", "ostrich", "go_kart", "beach_ball", null }; float[] ox = { -1.05f, 1.2f, -1.7f, 1.0f, 0f }, oz = { 0.2f, 0.9f, 1.8f, -0.4f, 0f };
            ShowTab(Cat.Toys); if (wide) { SetUi(false); capUi = false; Focus(hp + Vector3.up * 1.15f); }
            yield return new WaitForSeconds(0.5f);
            yield return Clip("12_tray", 2.0f, f =>
            {
                if (f % 9 != 0 || f / 9 >= tabs.Length) return; int i = f / 9; ShowTab(tabs[i]);
                if (one[i] != null) { Vector3 at = hp + CamRight * ox[i] * (wide ? 1.35f : 1f) + CamFwd * oz[i] + Vector3.up * 2.3f; var dr = Put(one[i], at, -CamFwd - CamRight * ox[i] * 0.3f); foreach (var rb in dr.GetComponentsInChildren<Rigidbody>()) rb.linearVelocity = Vector3.down * 5f; Fx.Puff(at, UiKit.Cream, 5); }
                else { Disaster.Begin("tornado"); Disaster.Current.transform.position = hp + CamFwd * 3.2f + CamRight * 0.4f; }
            });
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            capUi = false; SetUi(false);

            // 10. and he always gets back up
            getup:
            for (int take = 0; take < 7; take++)                          // the tumble decides which way he faces: keep the take where we see his face
            {
                yield return FaceScene("beach_town", 4.6f * k, 6f, 12f);
                hp = HeroPos; hp.y = 0; Focus(hp + Vector3.up * 0.95f);
                FlyTo(hp + Vector3.up * 0.8f, 0.3f, take % 2 == 0 ? 2.4f : -2.0f); Targets.Hero.GoLimp(1.2f);
                yield return new WaitForSeconds(2.75f);                   // limp for 3 s, then up
                Focus(new Vector3(HeroPos.x, wide ? 0.3f : 0.75f, HeroPos.z)); float off = 180f; bool up = true;
                yield return Clip("10_up", 2.4f, f => { if (f == 26) off = Mathf.Abs(Mathf.DeltaAngle(FaceYaw(), rig.yaw)); if (f == 36) Targets.Hero.Wave(2f); if (f > 34 && f < 64) up &= Targets.Hero.Standing; });
                report.Add($"get-up take {take}: {off:F0} deg from the camera, stays up {up}"); if (off < 40f && up) break;
            }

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
        IEnumerator Burst(string slot, float before, int frames, System.Action start = null, int every = 3, System.Action<int> perFrame = null)
        {
            string dir = Path.Combine(capDir, slot); Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "*.jpg")) File.Delete(f);
            start?.Invoke();
            int tick = 0;
            for (int i = 0; i < Mathf.RoundToInt(before * 30f); i++) { perFrame?.Invoke(tick++); yield return null; }
            for (int k = 0; k < frames; k++)
            {
                for (int i = 0; i < every - 1; i++) { perFrame?.Invoke(tick++); yield return null; }
                perFrame?.Invoke(tick++);
                yield return FrameEnd;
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
            foreach (var ch in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (ch.name.Contains("hunk")) Destroy(ch.gameObject);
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
                if (btn.GetComponent<HudButton>() != null) btn.gameObject.SetActive(on);
            }
            var pb = FindFirstObjectByType<ProgressBar>(FindObjectsInactive.Include); if (pb != null) pb.gameObject.SetActive(on);
        }

        // Drives the real grab code with a scripted finger (world positions on the drag plane).
        static readonly System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        GrabThrow grabber;
        void Finger(string phase, Vector3 world = default)
        {
            if (grabber == null) grabber = FindFirstObjectByType<GrabThrow>(FindObjectsInactive.Include);
            var m = typeof(GrabThrow).GetMethod(phase, Priv);
            Vector2 sp = Camera.main.WorldToScreenPoint(world);
            if (phase == "Begin") m.Invoke(grabber, new object[] { 77, sp }); else if (phase == "Move") m.Invoke(grabber, new object[] { sp }); else m.Invoke(grabber, null);
        }
        void KeepFacing(float keep = 0.25f)
        {
            Vector3 f = CamFwd;
            foreach (var b in Targets.Hero.Bodies) { Vector3 along = Vector3.Project(b.angularVelocity, f); b.angularVelocity = along + (b.angularVelocity - along) * keep; }
        }
        Vector3 Part(string n, string side) => Targets.Hero.Bodies.First(b => b.name.StartsWith(n) && b.name.EndsWith(side)).worldCenterOfMass;
        static Vector3 Arc(Vector3[] p, float t)              // smooth path through points
        {
            float f = Mathf.Clamp01(t) * (p.Length - 1); int i = Mathf.Min((int)f, p.Length - 2); f -= i;
            Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
        }

        Item Put(string id, Vector3 at, Vector3 face, int tint = -1) => Item.Spawn(id, at, Quaternion.LookRotation(face), false, tint);

        /// <summary>Bridge/slots.txt can name the slots to shoot ("1 4 6"); empty or missing = all.</summary>
        bool Want(string slot) { var f = Path.Combine(BridgeDir, "slots.txt"); var t = File.Exists(f) ? File.ReadAllText(f).Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries) : new string[0]; return t.Length == 0 || t.Contains(slot); }

        void ToastOn(bool on)
        {
            var g = FindFirstObjectByType<ThudGame>(); var pill = (RectTransform)typeof(ThudGame).GetField("toastPill", Priv).GetValue(g); var txt = (UnityEngine.UI.Text)typeof(ThudGame).GetField("toast", Priv).GetValue(g);
            if (pill != null && txt.text.Length > 0) pill.gameObject.SetActive(on);
        }

        readonly List<LineRenderer> arcs = new List<LineRenderer>();
        /// <summary>The path he just swung along, drawn like the game's throw ribbon: three tapered arcs around the finger.</summary>
        void SwingArcs(Vector3? pivot, float turn = 1f)
        {
            if (pivot == null) { foreach (var a in arcs) if (a != null) Destroy(a.gameObject); arcs.Clear(); return; }
            if (arcs.Count == 0)
                for (int i = 0; i < 3; i++)
                {
                    var l = new GameObject("SwingArc").AddComponent<LineRenderer>(); l.sharedMaterial = (Material)typeof(GrabFx).GetProperty("Line", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
                    l.positionCount = 24; l.numCapVertices = 4; l.alignment = LineAlignment.View; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
                    l.widthCurve = new AnimationCurve(new Keyframe(0, i == 1 ? 0.26f : 0.15f), new Keyframe(1, 0f));
                    var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(UiKit.Yellow, 1) }, new[] { new GradientAlphaKey(0.95f, 0), new GradientAlphaKey(0.75f, 0.5f), new GradientAlphaKey(0f, 1) }); l.colorGradient = g; arcs.Add(l);
                }
            var feet = Targets.Hero.Bodies.Where(b => b.name.StartsWith("LowerLeg")).Select(b => b.worldCenterOfMass).Aggregate(Vector3.zero, (a, b) => a + b) / 2f;
            Vector3 d = feet - pivot.Value; Vector3 fwd = Camera.main.transform.forward; d -= fwd * Vector3.Dot(d, fwd);
            for (int i = 0; i < arcs.Count; i++)
                for (int k = 0; k < 24; k++)
                    arcs[i].SetPosition(k, pivot.Value + Quaternion.AngleAxis(turn * (6f + k * (i == 1 ? 3.1f : 2.6f)), fwd) * d * (0.72f + i * 0.17f) + CamFwd * 0.3f);
        }

        IEnumerator StoreShotsRun()
        {
            bool featureOnly = suite == "storetarget", feature = Want("9");
            capW = 1600; capH = 2560; capUi = false;
            capDir = Path.Combine(BridgeDir, "store4");
            Directory.CreateDirectory(capDir);
            PlayerPrefs.SetString("unlocked", string.Join(",", Progress.Order)); int reviewAsked = PlayerPrefs.GetInt("review_asked", 0); PlayerPrefs.SetInt("review_asked", 1); PlayerPrefs.Save();
            typeof(Progress).GetField("unlocked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
            FindFirstObjectByType<ItemBar>()?.Refresh(); foreach (var uc in FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (uc.name.StartsWith("Unlocked_")) Destroy(uc.gameObject);
            Skins.Apply(Targets.Hero, 0);
            HideHint(); SetUi(false); TopHud(false);
            var rig = CameraRig.Instance; float d0 = rig.distance, p0 = rig.pitch; trailerYaw = rig.yaw;
            Time.captureFramerate = 30; Random.InitState(7);
            Vector3 hp; lockFace = "shock";

            var wall = new List<Item>();
            if (!featureOnly)
            {
            if (Want("1"))
            {
            // 1. GRAB, SWING & THROW: a real grab by the hand, swung through a block tower
            Clouds(false);
            yield return FaceScene("toy_park", 3.45f, 0f, 14f);
            hp = HeroPos; hp.y = 0;
            Vector3 tw = hp + CamFwd * 3.4f + CamRight * 1.75f;       // the target: a whole tower in the background
            for (int y = 0; y < 4; y++) for (int x = 0; x < 2; x++) wall.Add(Put((x + y) % 2 == 0 ? "foam_block" : "crate", tw + CamRight * (x - 0.5f) * 0.7f + Vector3.up * (0.35f + y * 0.68f), CamFwd, (x + y) % 3));
            Focus(hp + Vector3.up * 1.56f + CamRight * 0.1f); capRoll = -4f;
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(1.0f);
            {
                var arm = Targets.Hero.Bodies.Where(b => b.name.StartsWith("LowerArm")).OrderBy(b => Vector3.Dot(b.worldCenterOfMass, CamRight)).Last();   // the hand nearer the tower
                Vector3 ring1 = Vector3.zero;
                yield return Burst("01_throw", 0.1f, 28, () =>
                {
                    FlyTo(hp + Vector3.up * 1.42f - CamRight * 0.3f, 0.46f, -2.3f);
                    GrabFx.Hold(arm, arm.worldCenterOfMass); GrabFx.Trail(Targets.Hero.pelvis, 0.9f);
                    for (int i = 2; i < wall.Count; i++) { var rb = wall[i] != null ? wall[i].GetComponent<Rigidbody>() : null; if (rb == null) continue; float sx = i % 2 == 0 ? 0.35f : 1f; rb.linearVelocity = CamRight * sx * (0.7f + i * 0.12f) + Vector3.up * (0.6f + i * 0.2f); rb.angularVelocity = Random.insideUnitSphere * 6f; }
                }, 1, f => { KeepFacing(0.4f); arm.linearVelocity += CamRight * 0.42f + Vector3.up * 1.5f; ring1 = arm.worldCenterOfMass + CamRight * 0.26f + Vector3.up * 0.78f; GrabFx.Move(ring1); SwingArcs(ring1); });
                SwingArcs(null);
                GrabFx.Release();
            }
            capRoll = 0f;
            }
            if (Want("2"))
            {
            // 2. FOUR DISASTERS, one map each
            string[] dis = { "tornado", "tsunami", "meteor_rain", "black_hole" };
            string[] dmap = { "farm", "beach_town", "snow_town", "toy_park" };
            float[] wait = { 1.1f, 1.85f, 1.4f, 0.9f };
            for (int k = 0; k < 4; k++)
            {
                yield return FaceScene(dmap[k], k == 1 ? 7.4f : 6.2f, k == 2 ? 1f : 5f, 18f); Clouds(true);
                hp = HeroPos; hp.y = 0;
                string[] stuff = { "crate", "beach_ball", "barrel", "foam_block", "present", "beach_ball" };
                if (k != 1) for (int i = 0; i < stuff.Length; i++) Put(stuff[i], hp + CamFwd * (1.4f + (i % 3) * 0.8f) + CamRight * ((i % 2 == 0 ? -1f : 1f) * (0.9f + (i / 2) * 0.4f)) + Vector3.up * 0.6f, CamFwd);
                Focus(hp + Vector3.up * (k == 1 ? 2.5f : 2.0f));
                yield return new WaitForSeconds(0.6f);
                Disaster.Begin(dis[k]);
                if (k == 1) { Put("barrel", hp + CamFwd * 1.6f - CamRight * 2.6f + Vector3.up * 0.6f, CamFwd); Put("beach_ball", hp + CamFwd * 1.4f + CamRight * 2.4f + Vector3.up * 0.6f, CamFwd); yield return null; yield return null; rig.yaw += 24f; }
                if (k == 0) Disaster.Current.transform.position = hp + CamFwd * 3.4f + CamRight * 1.1f;
                if (k == 3) Disaster.Current.transform.position = hp + CamFwd * 1.9f + CamRight * 0.7f + Vector3.up * 3.3f;
                for (float w = 0f; w < wait[k]; w += Time.deltaTime) { if (k == 0 && Disaster.Current != null) Disaster.Current.transform.position = hp + CamFwd * 3.4f + CamRight * 1.1f; yield return null; }
                var fall = typeof(Disaster).GetMethod("Meteor", Priv);
                void Rock(float x, float z) => Disaster.Current.StartCoroutine((IEnumerator)fall.Invoke(Disaster.Current, new object[] { hp + CamFwd * z + CamRight * x }));
                Vector3 tdk = hp + CamFwd * 3.4f + CamRight * 1.1f;
                if (k == 2) Rock(-1.7f, 1.6f);                                      // lands just before the picture
                yield return Burst("02_" + dis[k], 0.05f, 28, () =>
                {
                    if (k == 1) FlyTo(hp + Vector3.up * 2.35f - CamFwd * 1.5f - CamRight * 0.1f, 0.5f, -1.0f);
                    else FlyTo(hp + Vector3.up * 1.5f - CamRight * 0.55f, 0.42f, k % 2 == 0 ? 1.4f : -1.4f);
                    if (k == 2) { Rock(1.1f, 2.2f); Rock(-0.9f, 4.5f); }
                }, 1, f => { if (k == 0 && Disaster.Current != null) Disaster.Current.transform.position = tdk; if (k == 2 && f == 4) Rock(1.9f, 4.2f); if (k == 2 && f == 7) Rock(0.3f, 5.5f); });
                if (Disaster.Current != null) Disaster.Current.Stop(false);
            }
            }
            if (Want("3"))
            {
            // 3. MAPS, DAY & NIGHT: wide frames with sky, one pose and one time of day each
            string[] maps = { "toy_park", "farm", "beach_town", "snow_town" };
            int[] cycles = { 0, 1, 2, 0 }, skins = { 1, 5, 2, 3 };
            float[] yawM = { 16f, 14f, 6f, -14f }, sideM = { 0.8f, -0.9f, 0.9f, -0.8f }, upM = { 1.35f, 1.15f, 1.5f, 1.2f }, rollM = { -1.7f, 0.5f, -1.3f, 2.4f };
            capW = 1600; capH = 760;
            for (int m = 0; m < maps.Length; m++)
            {
                yield return FaceScene(maps[m], 2.75f, -3f, yawM[m], cycles[m]);
                rig.pitch = -3f;
                Skins.Apply(Targets.Hero, skins[m]);
                hp = HeroPos; hp.y = 0; int mm = m;
                Focus(hp + Vector3.up * 1.42f);
                yield return new WaitForSeconds(0.6f);
                yield return Burst("06_map_" + m, 0.1f, 14, () => FlyTo(hp + CamRight * sideM[mm] + Vector3.up * upM[mm], 0.45f, rollM[mm]), 2);
                ResetDay();
            }
            Skins.Apply(Targets.Hero, 0);
            capW = 1600; capH = 2560;
            }
            if (Want("4"))
            {
            // 4. THREE ANIMALS: a real charge, all three at once
            Clouds(false); capRoll = 4f;
            yield return FaceScene("farm", 5.9f, 1.5f, 18f);
            foreach (var tr4 in FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.ToLowerInvariant().Contains("tractor")).ToList()) if (tr4 != null) tr4.gameObject.SetActive(false);      // parked right behind the ostrich
            hp = HeroPos; hp.y = 0; Vector3 bd = (-CamRight * 0.78f - CamFwd * 0.62f).normalized;      // the charge crosses the picture toward the lower left
            var bull4 = Put("bull", hp + CamRight * 0.4f - bd * 4.2f + Vector3.up * 0.1f, bd);
            var goat4 = Put("goat", hp + CamFwd * 0.9f - CamRight * 1.32f + Vector3.up * 0.1f, CamRight * 0.5f - CamFwd * 0.86f);
            var ost4 = Put("ostrich", hp + CamFwd * 3.3f + CamRight * 1.72f + Vector3.up * 0.1f, -CamRight * 0.75f - CamFwd * 0.66f);
            Focus(hp + CamRight * 0.1f + Vector3.up * 1.5f); rig.distance = 5.9f; rig.pitch = 1.5f;
            Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(1.0f);
            bool tossed = false;
            yield return Burst("03_animals", 0.4f, 44, () => bull4.Activate(), 1, f =>
            {
                if (f == 24) ost4.Activate(); if (f == 30) goat4.Activate();
                if (tossed) KeepFacing(0.4f);
                if (!tossed && Vector3.Dot(hp - bull4.GetComponentInChildren<Rigidbody>().worldCenterOfMass, bd) < 1.25f)
                { tossed = true; FlyTo(hp + Vector3.up * 2.35f - CamRight * 0.05f, 0.42f, 1.2f); GrabFx.Trail(Targets.Hero.pelvis, 0.8f); Fx.Puff(hp - bd * 2.3f + Vector3.up * 0.25f, UiKit.Cream, 8); Fx.Sparkle(hp + Vector3.up * 0.8f, UiKit.Yellow); }
            });
            capRoll = 0f;
            }
            if (Want("5"))
            {
            // 5. TOY WEAPONS: tray on screen, a whole set of toys tossed up around Thud
            Clouds(false); altW = 1440; altH = 2560;
            yield return FaceScene("beach_town", 5.5f, 4f, 12f);
            hp = HeroPos; hp.y = 0;
            // eight toys around him, big enough to read in a small picture; the spring glove lands on his cheek
            (string id, float x, float y, float roll)[] ring = { ("toy_hammer", -1.62f, 0.12f, 999f), ("foam_bat", -1.95f, 1.5f, 999f), ("balloon_slingshot", -1.0f, 2.2f, 16f), ("party_bomb", -0.24f, 2.46f, -8f),
                ("confetti_cannon", 0.62f, 2.28f, -26f), ("chicken_flail", 1.55f, 0.1f, 999f) };      // 999: head toward Thud
            var set = new List<Item>();
            for (int i = 0; i < ring.Length; i++)
            {
                var q = ring[i];
                set.Add(Item.Spawn(q.id, hp + CamRight * q.x + CamFwd * (q.roll > 900f ? 0.1f : 0.45f) + Vector3.up * q.y, Quaternion.LookRotation(CamFwd) * Quaternion.Euler(0, 0, q.roll > 900f ? Mathf.Atan2(q.x, 1.25f - q.y) * Mathf.Rad2Deg : q.roll), false));
                set[i].transform.localScale *= 1.05f; foreach (var col in set[i].GetComponentsInChildren<Collider>()) col.enabled = false;
            }
            var glove5 = Item.Spawn("spring_glove", hp + CamRight * 1.6f + CamFwd * 0.05f + Vector3.up * 1.42f, Quaternion.LookRotation(CamFwd) * Quaternion.Euler(0, 0, 90f), false); glove5.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var it in set) it.GetComponent<Rigidbody>().isKinematic = true;
            Focus(hp + Vector3.up * 1.12f);
            yield return new WaitForSeconds(1.0f);
            SetUi(true); capUi = true; ShowTab(Cat.Toys); HideHint();
            yield return Burst("04_toys", 0.05f, 30, () =>
            {
                FlyTo(hp + Vector3.up * 1.12f, 0.4f, 0.4f);
            }, 1, f => { if (f == 5) { lockFace = "ouch"; glove5.Activate(); } if (f < 16) KeepFacing(0.4f); });
            lockFace = "shock";
            capUi = false; SetUi(false); altW = 0;
            }
            if (Want("6"))
            {
            // 6. THREE VEHICLES: Thud drives the kart through a crate wall toward the camera; truck and rocket cart behind
            Clouds(false); capRoll = -4f;
            yield return FaceScene("toy_park", 6.4f, 3f, 196f);
            hp = HeroPos; hp.y = 0; float yaw6 = rig.yaw; Vector3 cf = CamFwd, cr = CamRight;
            Vector3 h6 = (cr * 0.93f - cf * 0.30f + Vector3.up * 0.30f).normalized, t6 = hp + cf * 8.3f - cr * 1.35f + Vector3.up * 0.62f;      // truck: side on, in the air off a ramp, middle left
            var truck = Put("monster_truck", t6, h6);
            foreach (var rb in truck.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
            Put("ramp", t6 - new Vector3(0f, t6.y - 0.05f, 0f) - cr * 2.2f + cf * 0.6f, new Vector3(h6.x, 0f, h6.z));
            var kart6 = Put("go_kart", hp + cf * 0.35f + cr * 0.05f + Vector3.up * 0.15f, -cf * 0.93f - cr * 0.36f);
            Vector3 rp6 = hp + cf * 5.2f + cr * 1.45f + Vector3.up * 3.55f, rd6 = (cr * 0.86f - cf * 0.50f + Vector3.up * 0.13f).normalized; var rocket6 = Put("rocket_cart", rp6 - rd6 * 5f, rd6);
            foreach (var rb in rocket6.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
            var stack6 = new List<Item>();
            for (int q = 0; q < 3; q++) stack6.Add(Put(q == 1 ? "foam_block" : "crate", hp + cf * (q == 0 ? 2.1f : 2.4f) + cr * (q == 0 ? -1.35f : q == 1 ? 1.4f : -1.2f) + Vector3.up * (q == 2 ? 1.2f : 0.4f), cf, 2));
            Targets.Hero.transform.position += Vector3.up * 40f;
            yield return new WaitForSeconds(1.0f);
            Targets.Hero.transform.position -= Vector3.up * 40f;
            kart6.Activate(); yield return new WaitForSeconds(0.1f);
            Focus(hp + cf * 1.2f + Vector3.up * 1.4f);
            void Hold6() { rig.followYawOf = null; rig.distance = 5.9f; rig.pitch = 8f; rig.yaw = yaw6; rig.target = focusT; }
            Hold6(); yield return new WaitForSeconds(0.7f);
            Fx.Stream(rocket6.transform, new Vector3(0, 0.6f, -1f), Vector3.back, true); Fx.Stream(rocket6.transform, new Vector3(0, 0.6f, -1.15f), Vector3.back, true); var tail6 = new GameObject("Tail6").transform; tail6.SetParent(rocket6.transform, false); tail6.localPosition = new Vector3(0f, 0.6f, -1.0f); GrabFx.Comet(tail6);
            DriveMode.Instance.SetInput(Vector2.zero, 6f);
            yield return Burst("05_vehicles", 0.3f, 44, Hold6, 1, f =>
            {
                Hold6(); rocket6.transform.position = rp6 + rd6 * ((f - 22) * 0.2f);
                foreach (var rb in kart6.GetComponentsInChildren<Rigidbody>()) rb.linearVelocity *= 0.6f;
                truck.transform.position = t6 + h6 * ((f - 14) * 0.05f);
                if (f == 9)                                                 // the kart bursts through a few crates
                {
                    for (int q = 0; q < stack6.Count; q++) { var rb = stack6[q] != null ? stack6[q].GetComponent<Rigidbody>() : null; if (rb == null) continue; rb.linearVelocity = cr * (q == 1 ? 0.5f : -0.3f) + Vector3.up * (1.8f + q * 0.5f); rb.angularVelocity = Random.insideUnitSphere * 7f; }
                    Fx.Puff(hp + cf * 2.2f - cr * 0.9f + Vector3.up * 0.4f, UiKit.Cream, 6); Fx.Puff(hp + cf * 2.2f + cr * 1.0f + Vector3.up * 0.4f, UiKit.Cream, 6);
                }
            });
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            capRoll = 0f;
            }
            if (Want("7"))
            {
            // 7. BUILD, SAVE & SMASH IT: props tray, a domino run into a tower
            capRoll = 0f; Clouds(false); altW = 1440; altH = 2560;
            yield return FaceScene("farm", 6.8f, 14f, -38f);
            Targets.Hero.transform.rotation = Quaternion.LookRotation(-CamFwd); Physics.SyncTransforms();
            hp = HeroPos; hp.y = 0;
            Vector3 dir = (CamFwd * 0.85f + CamRight * 0.5f).normalized; Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < 14; i++) Put("domino", hp + dir * (0.9f + i * 0.48f) + side * Mathf.Sin(i * 0.45f) * 0.7f, dir);
            Vector3 t2 = hp + dir * 8.0f;
            for (int y = 0; y < 3; y++) for (int x = 0; x < 2; x++) Put("foam_block", t2 + side * (x - 0.5f) * 0.66f + Vector3.up * (0.33f + y * 0.66f), dir, (x + y) % 3);
            Focus(hp + dir * 2.3f - CamRight * 0.3f + Vector3.up * 0.62f);
            yield return new WaitForSeconds(1.2f);
            SetUi(true); capUi = true; ShowTab(Cat.Props); HideHint();
            var game = FindFirstObjectByType<ThudGame>();
            typeof(ThudGame).GetMethod("Toast", Priv).Invoke(game, new object[] { $"Saved {SceneStore.Save(2)} things to slot 3" });
            var shade7 = Targets.Hero.GetComponentsInChildren<Renderer>(); foreach (var r7 in shade7) r7.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var run7 = Item.All.Where(x => x != null && x.id == "domino").OrderBy(x => Vector3.Dot(x.transform.position - hp, dir)).ToList();
            var tow7 = Item.All.Where(x => x != null && x.id == "foam_block" && Vector3.Distance(x.transform.position, t2) < 2.5f).ToList();
            yield return Burst("07_dominoes", 0.05f, 40, () => FlyTo(hp + dir * 0.5f - side * 0.25f + Vector3.up * 1.45f, 0.42f, -0.55f), 1, f =>
            {
                KeepFacing(0.8f); ToastOn(f % 2 == 0);
                int k7 = f / 2;                                              // the wave of falling slabs, one every two frames
                if (f % 2 == 0 && k7 < run7.Count) { var rb = run7[k7].GetComponentInChildren<Rigidbody>(); rb.angularVelocity = Vector3.Cross(Vector3.up, dir) * 3.4f; }
                if (f == 12) foreach (var b in tow7) { var rb = b.GetComponent<Rigidbody>(); Vector3 o = rb.position - t2; rb.linearVelocity = side * (Vector3.Dot(o, side) * 5f) + Vector3.up * (1.5f + o.y * 1.6f); rb.angularVelocity = Random.insideUnitSphere * 7f; }
            });
            foreach (var r7 in shade7) r7.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            capUi = false; SetUi(false); altW = 0;
            }
            if (Want("8"))
            {
            // 8. GOALS AND LOOKS: a real goal with its banner and timer, and the looks the stars unlock
            capW = 1600; capH = 2560; Clouds(false); altW = 0;
            yield return FaceScene("beach_town", 5.2f, 4f, -8f);
            hp = HeroPos; hp.y = 0; PlayerPrefs.SetInt("goal_next", 1); PlayerPrefs.SetInt("stars", 7);
            Goals.Instance.GetType().GetField("next", Priv).SetValue(Goals.Instance, 1); Goals.Instance.StartNext(); yield return null;
            var tb8 = Item.All.Last(x => x != null && x.id == "target_board"); Vector3 tp8 = hp + CamRight * 1.35f + CamFwd * 1.6f;
            tb8.transform.SetPositionAndRotation(tp8 + Vector3.up * 0.02f, Quaternion.LookRotation((-CamRight * 0.35f - CamFwd).normalized)); Physics.SyncTransforms();
            Focus(hp + CamRight * 0.45f + CamFwd * 0.6f + Vector3.up * 1.6f); Targets.Hero.Release(Vector3.zero);
            yield return new WaitForSeconds(1.0f);
            SetUi(true); capUi = true; HideHint();
            yield return Burst("08_goal", 0.05f, 30, () => { FlyTo(tp8 - CamRight * 0.75f + Vector3.up * 1.55f - CamFwd * 0.4f, 0.5f, -1.6f); GrabFx.Trail(Targets.Hero.pelvis, 0.9f); }, 1, f => { KeepFacing(0.5f); ToastOn(f % 2 == 0); });
            capUi = false; SetUi(false); Goals.Instance.Stop(false); PlayerPrefs.SetInt("stars", 0);
            capW = 1190; capH = 1004; Clouds(true);
            int[] looks8 = { 6, 7, 8, 9, 10, 13 };
            string[] map8 = { "toy_park", "snow_town", "beach_town", "snow_town", "toy_park", "farm" };
            float[] roll8 = { -0.9f, 0.7f, 0.9f, -0.7f, 0.8f, -0.8f }, yaw8 = { 20f, -16f, -14f, 14f, -26f, 22f };
            string[] face8 = { "grin", "wow", "wow", "grin", "wow", "grin" };
            for (int n = 0; n < looks8.Length; n++)
            {
                yield return FaceScene(map8[n], 1.5f, 2f, yaw8[n]);
                Skins.Apply(Targets.Hero, looks8[n]); lockFace = face8[n]; int nn = n;
                hp = HeroPos; hp.y = 0; Focus(hp + Vector3.up * 1.56f);
                yield return new WaitForSeconds(0.5f);
                yield return Burst("10_skin_" + n, 0.12f, 10, () => FlyTo(hp + Vector3.up * 1.25f, 0.4f, roll8[nn]), 2);
            }
            Skins.Apply(Targets.Hero, 0); lockFace = "shock";
            }
            }

            if (feature)
            {
            // 9. FEATURE GRAPHIC: a wide frame, room for the logo on the left
            capW = 2048; capH = 1000;
            lockFace = "shock";
            Clouds(true); yield return FaceScene("toy_park", 0.72f, 1f, 12f);
            var slides9 = FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.ToLowerInvariant().Contains("slide")).ToList(); foreach (var s9 in slides9) if (s9 != null) s9.gameObject.SetActive(false);
            hp = HeroPos; hp.y = 0; wall.Clear();
            Focus(hp - CamRight * 1.36f + Vector3.up * 1.3f); Item bull9 = null;
            yield return new WaitForSeconds(0.6f);
            Disaster.Begin("tornado");
            Vector3 td = hp + CamFwd * 3.6f + CamRight * 2.55f; Disaster.Current.transform.position = td;
            for (int i = 0; i < 0; i++) wall.Add(Put(i % 2 == 0 ? "crate" : "foam_block", td + Quaternion.Euler(0, i * 71f, 0) * CamRight * (0.8f + (i % 3) * 0.3f) + CamFwd * 0.4f + Vector3.up * (0.5f + i * 0.3f), CamFwd));
            yield return new WaitForSeconds(1.1f);
            Vector3 bd9 = (CamRight * 0.86f - CamFwd * 0.51f).normalized; Transform rock9 = null; Vector3 r9 = hp + CamFwd * 2.6f + CamRight * 1.55f + Vector3.up * 5.0f, rv9 = -CamRight * 1.6f - Vector3.up * 4.2f;
            bull9 = Put("bull", hp + CamFwd * 1.5f - CamRight * 2.55f + Vector3.up * 0.05f, bd9); var vis9 = typeof(Disaster).GetMethod("Visual", Priv);
            yield return null;
            {
                // mid-gallop pose, head up, eyes on Thud
                var ab9 = bull9.GetComponentInChildren<AnimalBody>(); foreach (var rb in bull9.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
                void Pitch(Transform t, float deg) { if (t != null) t.rotation = Quaternion.AngleAxis(deg, Vector3.Cross(Vector3.up, bd9)) * t.rotation; }      // + is nose down
                ab9.enabled = false; Pitch(ab9.body.transform, -9f); ab9.body.transform.position += Vector3.up * 0.12f; Pitch(ab9.head.transform, -30f);
                foreach (var lj in ab9.upperLegs) Pitch(lj.transform, lj.name.Contains("FLeg") ? -34f : 30f);
                foreach (var lj in ab9.lowerLegs) Pitch(lj.transform, lj.name.Contains("FLeg") ? 30f : 22f);
            }
            Vector3 ring9 = Vector3.zero;
            yield return Burst("09_feature", 0.7f, 24, null, 1, f =>
            {
                if (Disaster.Current != null) Disaster.Current.transform.position = td;
                if (f == 13) { FlyTo(hp + Vector3.up * 1.40f + CamRight * 0.06f - CamFwd * 0.42f, 0.42f, 1.5f); GrabFx.Trail(Targets.Hero.pelvis, 0.9f); }
                if (f == 12) { rock9 = (Transform)vis9.Invoke(Disaster.Current, new object[] { "meteor" }); rock9.position = r9 - rv9 * 0.1f; rock9.localScale *= 1.15f; Fx.Stream(rock9, Vector3.zero, Vector3.up, true); GrabFx.Comet(rock9); }
                if (f >= 12) { rock9.position = r9 + rv9 * ((f - 15) / 30f); rock9.Rotate(200f * Time.deltaTime, 90f * Time.deltaTime, 0f, Space.World); }
                if (f >= 13)
                {
                    var arm9 = Targets.Hero.Bodies.Where(b => b.name.StartsWith("LowerArm")).OrderBy(b => Vector3.Dot(b.worldCenterOfMass, CamRight)).First();
                    if (f == 13) GrabFx.Hold(arm9, arm9.worldCenterOfMass);
                    ring9 = arm9.worldCenterOfMass - CamRight * 0.28f + Vector3.up * 0.95f; GrabFx.Move(ring9); SwingArcs(ring9, -1f);
                }
                if (f % 2 == 0) for (int q9 = 0; q9 < 3; q9++) Fx.Puff(bull9.GetComponentInChildren<Rigidbody>().worldCenterOfMass - bd9 * (1.1f + q9 * 0.55f) - Vector3.up * (0.5f - q9 * 0.05f), UiKit.Hex("#EADFC9"), 2);
            });
            }
            SwingArcs(null); GrabFx.Release();
            foreach (var c9 in Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name.StartsWith("meteor") && t.gameObject.scene.IsValid()).ToList()) if (c9 != null) Destroy(c9.gameObject);
            if (Disaster.Current != null) Disaster.Current.Stop(false);

            Time.captureFramerate = 0; lockFace = null;
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            if (heroFollow != null) rig.target = heroFollow;
            TopHud(true); SetUi(true);
            rig.distance = d0; rig.pitch = p0; rig.yaw = trailerYaw;
            PlayerPrefs.DeleteKey("unlocked"); PlayerPrefs.SetInt("review_asked", reviewAsked); PlayerPrefs.Save();
        }

        /// <summary>Every item, used and hit over and over as fast as possible, must still have its own size afterwards.</summary>
        IEnumerator AbuseRun()
        {
            Item.ClearAll(); yield return new WaitForSeconds(0.4f); int bad = 0;
            foreach (var d in Catalog.All.Where(d => d.cat != Cat.Disasters))
            {
                Vector3 want = Resources.Load<GameObject>("Items/" + d.id).transform.localScale;
                var a = Item.Spawn(d.id, new Vector3(0f, 1f, 3f), Quaternion.identity); var b = Item.Spawn(d.id, new Vector3(0.3f, 2.4f, 3f), Quaternion.identity);
                yield return new WaitForSeconds(0.4f); float top = 0f;
                for (int i = 0; i < 24; i++)
                {
                    foreach (var it in new[] { a, b })
                    {
                        if (it == null) continue;
                        if (d.cat != Cat.Vehicles) it.Activate();
                        var toy = it.GetComponent<Toy>(); if (toy != null) toy.StartCoroutine("Squash");
                        top = Mathf.Max(top, it.transform.localScale.magnitude / want.magnitude);
                    }
                    yield return new WaitForSeconds(0.05f);
                }
                yield return new WaitForSeconds(0.6f);
                foreach (var it in new[] { a, b }) if (it != null && (it.transform.localScale - want).magnitude > 0.25f * want.magnitude) { bad++; report.Add($"SIZE FAILED {d.id}: {it.transform.localScale} instead of {want}"); }
                if (top > 2.2f) { bad++; report.Add($"SIZE FAILED {d.id}: grew to x{top:F1}"); }
                Item.ClearAll(); if (DriveMode.Active) DriveMode.Instance.Exit(false);
            }
            report.Add($"abuse: every item tapped 48 times in a second, {bad} wrong sizes"); yield return new WaitForSeconds(0.5f);
        }

        IEnumerator EdgeRun()
        {
            var rig = CameraRig.Instance; float yaw0 = rig.yaw, pitch0 = rig.pitch;
            foreach (var map in MapManager.Ids)
            {
                MapManager.Instance.Load(map); yield return new WaitForSeconds(0.6f);
                float near = 99f; int close = 0, hidden = 0, n = 0; string worst = "";
                for (int i = 0; i < 20; i++)
                {
                    // 12 spots round the edge, 8 inside; four view directions
                    float a = i * 137.5f * Mathf.Deg2Rad, r = i < 12 ? 15.4f : 8f; var spot = new Vector3(Mathf.Clamp(Mathf.Cos(a) * r * 1.3f, -15.6f, 15.6f), 0f, Mathf.Clamp(Mathf.Sin(a) * r * 1.3f, -15.6f, 15.6f));
                    rig.yaw = yaw0 + 90f * (i % 4); rig.pitch = 20f;
                    Targets.Hero.ResetTo((List<(Transform, Vector3, Quaternion)>)typeof(ThudGame).GetField("restPose", Priv).GetValue(game), spot, Quaternion.identity);
                    yield return new WaitForSeconds(1.7f);
                    Vector3 cam = rig.transform.position, p = HeroPos + Vector3.up * 0.2f; float d = Vector3.Distance(cam, p); n++;
                    bool block = Physics.Linecast(cam, p, out var h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null;
                    if (block) { hidden++; worst += $" [{i}:{h.collider.name}]"; }
                    if (d < 4.4f) close++; near = Mathf.Min(near, d);
                    if (i < 12 && i % 4 == 1) Shot($"edge_{map}_{i:00}");
                }
                report.Add($"edge {map}: {n} spots, nearest camera {near:F1} m, too close {close}, covered {hidden}{worst}");
            }
            rig.yaw = yaw0; rig.pitch = pitch0; MapManager.Instance.Load("toy_park"); typeof(ThudGame).GetMethod("ResetHero", Priv).Invoke(game, null); yield return new WaitForSeconds(1f);
        }

        IEnumerator CapRun()
        {
            Skins.Apply(Targets.Hero, 0); HideHint(); Item.ClearAll(); yield return new WaitForSeconds(0.6f); int most = 0, asked = 0; var bar = FindFirstObjectByType<ItemBar>();
            var defs = Catalog.All.Where(d => d.cat != Cat.Disasters).ToArray();
            while (asked < 90) { bar.Spawn(defs[asked % defs.Length]); asked++; most = Mathf.Max(most, Item.All.Count); if (asked == 45) Shot("cap_45"); yield return new WaitForSeconds(0.12f); if (DriveMode.Active) DriveMode.Instance.Exit(false); }
            yield return new WaitForSeconds(1f); Shot("cap_90"); report.Add($"tray tapped {asked} times: at most {most} things alive (limit {Item.MaxItems}), now {Item.All.Count}");
            foreach (var it in Item.All.ToArray()) if (it != null && it.GetComponent<Vehicle>() == null) it.Activate();
            yield return new WaitForSeconds(0.5f); Shot("cap_all_used"); Disaster.Begin("tornado"); yield return new WaitForSeconds(4f); Shot("cap_storm"); yield return new WaitForSeconds(9f);
            float wall = Item.All.Count == 0 ? 0f : Item.All.Max(i => Mathf.Max(Mathf.Abs(i.transform.position.x), Mathf.Abs(i.transform.position.z)));
            report.Add($"after using them all and a tornado: {Item.All.Count} things, farthest {wall:F1} m from the middle (wall at 17), Thud standing {Targets.Hero.Standing}");
        }

        IEnumerator OffersRun()
        {
            Skins.Apply(Targets.Hero, 0); HideHint(); Item.ClearAll(); PlayerPrefs.SetInt("boost_used", 0); PlayerPrefs.SetInt("stars", 3); for (int i = 0; i < Skins.All.Length; i++) PlayerPrefs.DeleteKey("skin_ad_" + i);
            var w = new WaitForSeconds(0.7f); yield return w; Shot("offers_hud");
            float g0 = Physics.gravity.y;
            report.Add("boost button " + Tap("Button_BOOST")); yield return w; Shot("offers_boost_free"); AuditTaps("boost card");
            report.Add("free moon " + Tap("Button_FREE_moon")); yield return w; report.Add($"moon: active {Boosts.Active}, gravity {g0:F1} -> {Physics.gravity.y:F1}, clock {Boosts.Clock}");
            Targets.Hero.Release(new Vector3(1f, 7f, 2f)); yield return new WaitForSeconds(1.2f); Shot("offers_moon"); yield return new WaitForSeconds(5f); report.Add($"moon: standing again {Targets.Hero.Standing}");
            Tap("Button_2"); foreach (var id in new[] { "super", "bouncy" })
            {
                foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == "Button_BOOST") { b.onClick.Invoke(); break; }
                yield return w; Shot("offers_boost_" + id); report.Add(id + " video " + Tap("Button_GET_" + id)); yield return w;
                report.Add($"{id}: active {Boosts.Active}, gravity {Physics.gravity.y:F1}, throw x{Boosts.ThrowFactor}, clock {Boosts.Clock}");
                ResetHero(); yield return w; Targets.Hero.Release(new Vector3(1f, 9f, 2f)); float top = 0f, t0 = Time.time; bool low = false; float again = 0f;
                while (Time.time - t0 < 9f) { float y = HeroPos.y; top = Mathf.Max(top, y); if (Time.time - t0 > 1f && y < 0.7f) low = true; if (low) again = Mathf.Max(again, y); if (low && Targets.Hero.Standing) break; yield return null; }
                report.Add($"{id}: peak {top:F1} m, bounce back to {again:F1} m, standing again after {Time.time - t0:F1} s");
            }
            typeof(Boosts).GetField("left", Priv0).SetValue(null, 0.5f); yield return new WaitForSeconds(1.2f); report.Add($"boost over: active {Boosts.Active}, throw x{Boosts.ThrowFactor}");
            // goal won, doubled
            Ads.I.Rules.sessionSeconds = 400f; Ads.I.Rules.lastFullscreenAdAt = -1e9f; int s0 = Goals.Stars;
            typeof(Goals).GetField("next", Priv).SetValue(Goals.Instance, 0); Goals.Instance.StartNext(); yield return w; ResetHero(); yield return w; Targets.Hero.Release(Vector3.up * 16f); yield return new WaitForSeconds(4.5f);
            Shot("offers_goal_won"); AuditTaps("goal card"); report.Add($"won: stars {s0} -> {Goals.Stars}"); report.Add("double " + Tap("Button_DOUBLE IT  +1")); yield return w; report.Add($"doubled: stars {Goals.Stars}, card open {GameObject.Find("GoalCard") != null}, last rule {Ads.I.Rules.lastDecision}");
            // goal won, card closed: interstitial point
            Ads.I.Rules.lastFullscreenAdAt = -1e9f; typeof(Goals).GetField("next", Priv).SetValue(Goals.Instance, 0); Goals.Instance.StartNext(); yield return w; ResetHero(); yield return w; Targets.Hero.Release(Vector3.up * 16f); yield return new WaitForSeconds(4.5f);
            report.Add("keep playing " + Tap("Button_KEEP PLAYING")); yield return w; report.Add($"after the card: {Ads.I.Rules.lastDecision}, ad {Ads.I.Rules.sessionSeconds - Ads.I.Rules.lastFullscreenAdAt:F1} s ago");
            // time over: 20 s more, then give up
            Time.timeScale = 12f; Goals.Instance.StartNext(); float wait = Time.realtimeSinceStartup; while (GameObject.Find("GoalCard") == null && Time.realtimeSinceStartup - wait < 12f) yield return null; Time.timeScale = 1f; yield return new WaitForSeconds(0.4f);
            Shot("offers_time_over"); report.Add("more time " + Tap("Button_+20 SECONDS")); yield return w; report.Add($"extra time: running {Goals.Instance.Running}, card open {GameObject.Find("GoalCard") != null}");
            Time.timeScale = 12f; yield return new WaitForSeconds(26f); Time.timeScale = 1f; report.Add($"second time over: running {Goals.Instance.Running}, card open {GameObject.Find("GoalCard") != null}, rule {Ads.I.Rules.lastDecision}");
        }

        IEnumerator LandRun()
        {
            Skins.Apply(Targets.Hero, 0); HideHint(); Item.ClearAll(); yield return new WaitForSeconds(1f); int k = 0;
            foreach (var v in new[] { new Vector3(2f, 9f, 5f), new Vector3(-3f, 3f, 14f), new Vector3(1f, 13f, 1f) })
            {
                ResetHero(); yield return new WaitForSeconds(0.8f); Targets.Hero.Release(v * 1.2f); yield return new WaitForSeconds(0.35f);
                float t0 = Time.time, thrown = Time.realtimeSinceStartup; bool hit = false; int n = 0;
                while (Time.time - t0 < 3f && n < 8)
                {
                    if (!hit && GameObject.Find("Fx_star") != null && GameObject.Find("Fx_star").GetComponent<ParticleSystem>().particleCount > 0) { hit = true; report.Add($"throw {k}: stars {Time.time - t0 + 0.35f:F2} s after the throw, time scale {Time.timeScale:F2}"); }
                    if (hit) { Shot($"land_{k}_{n++}"); yield return new WaitForSecondsRealtime(0.09f); } else yield return null;
                }
                while (!Targets.Hero.Standing && Time.time - t0 < 9f) yield return null;
                report.Add($"throw {k}: hit seen {hit}, standing again {Time.time - t0 + 0.35f:F1} s after the throw, time scale {Time.timeScale:F2}"); k++;
            }
        }

        IEnumerator EvidenceRun()
        {
            object Call(string m, params object[] a) => typeof(ThudGame).GetMethod(m, Priv).Invoke(game, a);
            var w = new WaitForSeconds(0.4f); HideHint(); Skins.Apply(Targets.Hero, 0);
            var props = Catalog.All.Where(d => d.cat == Cat.Props).ToList(); Item.ClearAll(); yield return w;
            Vector3 right = Vector3.Cross(Vector3.up, CamFwd); var at = HeroPos; at.y = 0f;
            for (int i = 0; i < props.Count; i++) Item.Spawn(props[i].id, at + right * ((i % 3) - 1f) * 2.7f + CamFwd * (2.4f + (i / 3) * 2.7f), Quaternion.LookRotation(-CamFwd));
            { var rg = CameraRig.Instance; float p0 = rg.pitch, d0 = rg.distance; rg.pitch = 56f; rg.distance = 16f; yield return new WaitForSeconds(2.2f); Shot("ev_props"); rg.pitch = p0; rg.distance = d0; yield return new WaitForSeconds(1f); }
            int n = Item.All.Count; SceneStore.Save(8); Item.ClearAll(); yield return w; Shot("ev_scene_cleared"); SceneStore.Load(8); yield return new WaitForSeconds(1f); Shot("ev_scene_loaded");
            report.Add($"scene: saved {n}, loaded {Item.All.Count}");
            Call("ClearScene"); yield return w; Shot("ev_clear_undo"); report.Add("undo tap " + Tap("Button_UNDO")); yield return w; report.Add($"after undo: {Item.All.Count} things (had {n})");
            foreach (var id in new[] { "crate", "barrel", "present" })
            {
                Item.ClearAll(); yield return w;
                for (int i = 0; i < 3; i++) Item.Spawn(id, at + right * (i - 1f) * 1.3f + CamFwd * 1.5f + Vector3.up * 7f, Quaternion.identity);
                yield return new WaitForSeconds(0.65f);
                foreach (var it in Item.All) foreach (var rb in it.GetComponentsInChildren<Rigidbody>()) rb.linearVelocity = Vector3.down * 14f;
                yield return new WaitForSeconds(0.5f); Shot("ev_break_" + id); yield return new WaitForSeconds(0.8f);
            }
            foreach (var id in new[] { "tornado", "tsunami", "meteor_rain", "black_hole" })
            {
                Item.ClearAll(); Call("ResetHero"); yield return new WaitForSeconds(0.8f);
                at = HeroPos; at.y = 0f; foreach (var (pid, x, z) in new[] { ("crate", -1.6f, 1.5f), ("beach_ball", 1.5f, 1f), ("goat", 2f, 2.6f), ("foam_block", -2.2f, 2.8f) }) Item.Spawn(pid, at + right * x + CamFwd * z, Quaternion.identity);
                yield return new WaitForSeconds(0.8f); Disaster.Begin(id);
                for (int k = 1; k <= 10; k++) { yield return new WaitForSeconds(0.7f); Shot($"ev_{id}_{k:00}"); }
                yield return new WaitForSeconds(4f);
            }
            // weather and light on every map, seen from where the player stands
            foreach (var map in MapManager.Ids)
            {
                Call("SwitchMap", map); yield return new WaitForSeconds(3.2f); Shot("ev_map_" + map);
                Tap("Button_DAY"); yield return new WaitForSeconds(0.6f); Shot("ev_dusk_" + map); Tap("Button_DAY"); yield return new WaitForSeconds(0.6f); Shot("ev_night_" + map); Tap("Button_DAY");
                for (int k = 0; k < 4 && MapManager.Instance.Weather != "rain"; k++) Tap("Button_SUNNY");
                yield return new WaitForSeconds(1.8f); Shot("ev_rain_" + map);
            }
            // a goal played to the end: 8 m fling
            MapManager.Instance.Load("toy_park"); Call("ResetHero"); yield return new WaitForSeconds(1.5f);
            typeof(Goals).GetField("next", Priv).SetValue(Goals.Instance, 0); int stars = Goals.Stars; report.Add("goal tap " + Tap("Button_GOAL")); yield return new WaitForSeconds(0.7f); Shot("ev_goal_1_start");
            Targets.Hero.AddImpulse(Vector3.up * 16f * Targets.Hero.TotalMass);
            for (float t = 0; t < 3f && Goals.Instance.Running; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.25f); Shot("ev_goal_2_done"); yield return new WaitForSeconds(0.5f); Shot("ev_goal_3_done"); report.Add($"goal: stars {stars} -> {Goals.Stars}, running {Goals.Instance.Running}");
            yield return new WaitForSeconds(3f);
            Item.ClearAll(); Call("ResetHero"); yield return new WaitForSeconds(1f);
            Call("ShowTooYoung"); yield return w; Shot("ev_under13"); Destroy(GameObject.Find("TooYoungLayer")); yield return w;
            Call("ShowAge"); yield return w; Shot("ev_age"); Destroy(GameObject.Find("AgeLayer"));
        }

        IEnumerator EscapeRun()
        {
            Item.ClearAll(); yield return new WaitForSeconds(0.5f);
            foreach (var far in new[] { new Vector3(60f, 1f, 0f), new Vector3(0f, -9f, 0f), new Vector3(3f, 40f, -50f) })
            {
                foreach (var id in new[] { "crate", "bull", "go_kart" }) Item.Spawn(id, new Vector3(3f, 0.5f, 3f), Quaternion.identity);
                yield return new WaitForSeconds(0.8f);
                Vector3 move = far - HeroPos;
                ThudGame.Shift(Targets.Hero.gameObject, move); foreach (var it in Item.All) ThudGame.Shift(it.gameObject, move);
                yield return new WaitForSeconds(2.5f);
                bool In(Vector3 p) => Mathf.Abs(p.x) < 18f && Mathf.Abs(p.z) < 18f && p.y > -0.3f && p.y < 6f;
                bool h = In(HeroPos), all = Item.All.All(i => In(i.PoseRoot.position));
                report.Add($"escape to {far}: Thud back {(h ? "ok" : "FAILED " + HeroPos)}, {Item.All.Count} things back {(all ? "ok" : "FAILED " + string.Join(" ", Item.All.Select(i => i.id + i.PoseRoot.position)))}");
                Item.ClearAll(); yield return new WaitForSeconds(0.4f);
            }
            // thrown as hard as the game allows at every wall
            foreach (var dir in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up })
            {
                Targets.Hero.AddImpulse((dir * 45f + Vector3.up * 4f) * Targets.Hero.TotalMass); float worst = 0f;
                for (float t = 0; t < 2.2f; t += Time.deltaTime) { worst = Mathf.Max(worst, Mathf.Abs(HeroPos.x), Mathf.Abs(HeroPos.z)); yield return null; }
                report.Add($"45 m/s {dir}: farthest {worst:F1} m (wall at 17), peak ok {HeroPos.y > -0.3f}");
            }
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
