// Thudland — editor-only tests of Night Forest (exec:Vibeskill.Thudland.DevTest.Night, NightLook, NightLang, NightBot).
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed partial class DevTest
    {
        public static string Night() => StartSuite("night");            // every rule of the mode, one by one
        public static string NightLook() => StartSuite("nightlook");    // pictures of a night as it is played
        public static string NightLang() => StartSuite("nightlang");    // cards and hints in the seven languages
        public static string NightBot() => StartSuite("nightbot");      // nights played by nobody and by a simple bot: how hard are they?

        public static string NightStore() => StartSuite("nightstore");  // clean frames for the store page, no HUD

        int checks, failed;
        void Is(string what, bool ok, string info = "") { checks++; if (!ok) failed++; report.Add($"{(ok ? "ok    " : "FAILED")} {what}{(info.Length > 0 ? ": " + info : "")}"); }
        static NightForest NF => NightForest.Instance;
        static IEnumerable<Grumpstump> Stumps => Grumpstump.All.Where(s => s != null && s.isActiveAndEnabled);
        static float FromFire(Vector3 p) { p -= Campfire.Current.transform.position; p.y = 0f; return p.magnitude; }
        void Invoke(string m, params object[] a) => typeof(ThudGame).GetMethod(m, Priv).Invoke(game, a);
        void PutHero(Vector3 at) { ResetHero(); ThudGame.Shift(Targets.Hero.gameObject, at - new Vector3(HeroPos.x, 0f, HeroPos.z)); }
        static void Feed() { var l = Item.All.FirstOrDefault(i => i != null && i.id == "log"); if (l == null) { l = Item.Spawn("log", Campfire.Current.transform.position + Vector3.up * 1.2f, Quaternion.identity, false); } var rb = l.GetComponent<Rigidbody>(); rb.position = l.transform.position = Campfire.Current.transform.position + Vector3.up * 1f; rb.linearVelocity = Vector3.zero; }
        static void Clear() { foreach (var s in Stumps.ToArray()) Destroy(s.gameObject); }
        static Grumpstump Put(Vector3 at, bool night = true) { var it = Item.Spawn("grumpstump", at + Vector3.up * 0.1f, Quaternion.LookRotation(-new Vector3(at.x, 0, at.z)), false); var s = it.GetComponent<Grumpstump>(); s.night = night; it.stays = true; it.saved = false; return s; }
        static bool HasCard(string n) => GameObject.Find(n) != null;

        IEnumerator NightSuites()
        {
            PlayerPrefs.DeleteKey("night_best"); PlayerPrefs.SetInt("review_asked", 1); PlayerPrefs.SetInt("stars", 3); HideHint(); Words.Lang = 0;
            if (suite == "nightlook") yield return Look(); else if (suite == "nightlang") yield return Lang(); else if (suite == "nightbot") yield return Bots(); else if (suite == "nightstore") yield return Store(); else yield return Rules();
            Time.timeScale = 1f; PlayerPrefs.DeleteKey("night_best"); report.Add($"CHECKS: {checks - failed} ok, {failed} failed");
        }

        IEnumerator Look()
        {
            report.Add($"draw toy park: {UnityEditor.UnityStats.batches} batches, {UnityEditor.UnityStats.setPassCalls} set-pass, {UnityEditor.UnityStats.triangles / 1000}k tris"); Invoke("ShowMaps"); yield return new WaitForSeconds(0.4f); Shot("01_maps"); Invoke("Back"); yield return null;
            Invoke("StartNight"); yield return new WaitForSeconds(1f); Shot("02_start"); yield return new WaitForSeconds(3f); Shot("03_first_stump"); yield return new WaitForSeconds(1.5f); Feed(); yield return new WaitForSeconds(0.35f); Shot("04_log");
            for (int i = 0; i < 7; i++) { yield return new WaitForSeconds(2f); Shot($"05_play_{i}"); }
            var near = Stumps.OrderBy(s => FromFire(s.body.position)).FirstOrDefault(); if (near != null) { float t = Time.time; while (near != null && near.State != Grumpstump.Mode.Huff && Time.time - t < 12f) yield return null; yield return new WaitForSeconds(1.2f); Shot("06_huff"); }
            PutHero(Campfire.Current.transform.position + new Vector3(0.5f, 0f, -8.5f)); float t1 = Time.time; int h = NF.HitsLeft; while (NF.HitsLeft == h && Time.time - t1 < 25f) yield return null; Shot("07_bonk"); yield return new WaitForSeconds(0.25f); Shot("07_bonk_b"); yield return new WaitForSeconds(0.3f); Shot("07_bonk_c");
            ResetHero(); if (near != null) { near.Knock(new Vector3(3f, 5f, 6f), 2f); yield return new WaitForSeconds(0.25f); Shot("08_knock"); yield return new WaitForSeconds(0.8f); Shot("08_knock_b"); }
            var r = Put(Campfire.Current.transform.position + new Vector3(0.2f, 1.6f, 0.1f)); yield return new WaitForSeconds(0.25f); Shot("09_rocket"); yield return new WaitForSeconds(0.25f); Shot("09_rocket_b");
            Campfire.Current.Set(0.12f); yield return new WaitForSeconds(1.5f); Shot("10_low"); Campfire.Current.Set(0.004f); yield return new WaitForSeconds(2f); Shot("11_out"); Feed(); yield return new WaitForSeconds(1f);
            NF.Clock = NF.Length - 0.3f; yield return new WaitForSeconds(1f); Shot("12_dawn"); yield return new WaitForSeconds(3.2f); Shot("13_won"); Tap("Button_NEXT"); yield return new WaitForSeconds(0.6f); Shot("14_night2"); Tap("Button_START"); yield return new WaitForSeconds(1f);
            NF.Stop(false); NF.Begin(7, false); NF.Clock = 30f; for (int i = 0; i < 5; i++) { NF.SpawnStump(NightForest.For(7)); yield return new WaitForSeconds(0.3f); } yield return new WaitForSeconds(7f); Shot("15_night7"); yield return new WaitForSeconds(3f); Shot("15_night7_b");
            report.Add($"draw night 7: {UnityEditor.UnityStats.batches} batches, {UnityEditor.UnityStats.triangles / 1000}k tris");
            for (int i = 0; i < 5; i++) { var s = Stumps.FirstOrDefault(); if (s != null) Grumpstump.OnBonk?.Invoke(s); } yield return new WaitForSeconds(2f); Shot("16_lost"); Tap("Button_FREE"); yield return new WaitForSeconds(2f); Shot("17_free"); ShowTab(Cat.Animals); yield return new WaitForSeconds(0.3f); Shot("18_tray"); MapManager.Instance.SetTime("day"); yield return new WaitForSeconds(0.4f); Shot("19_day");
        }

        /// <summary>Two moments for the store page (1600x2560, no HUD): the ring of eyes round the fire, and a stump sent flying.</summary>
        IEnumerator Store()
        {
            capW = 1600; capH = 2560; capUi = false; capDir = System.IO.Path.Combine(BridgeDir, "mapthumbs"); System.IO.Directory.CreateDirectory(capDir); SetUi(false); TopHud(false); Time.captureFramerate = 30; Random.InitState(5); var rig = CameraRig.Instance; Skins.Apply(Targets.Hero, 0);
            void Shoot(string n) => Frame(System.IO.Path.Combine(capDir, "store_" + n + ".jpg"));
            void Hide() { var h = GameObject.Find("NightHud"); if (h != null) h.GetComponent<RectTransform>().localScale = Vector3.zero; var e = GameObject.Find("Toast"); if (e != null) e.SetActive(false); foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false; }
            yield return FaceScene(NightForest.Map, 6.2f, 9f, 0f); rig.clearView = false;
            // 1: he stands by a small fire, they come out of the dark
            NF.Begin(6, false); yield return null; Hide(); Targets.Hero.ResetTo(RestPose(), new Vector3(0.95f, 0.02f, -1.5f), Quaternion.Euler(0f, 180f, 0f)); Clear(); rig.alsoShow = null; Campfire.Current.Set(0.34f); Campfire.Current.drain = 0.0001f; foreach (var l in Item.All.ToArray()) if (l != null && l.id == "log") l.Despawn();
            var spots = new[] { new Vector3(-1.75f, 0f, 3.0f), new Vector3(1.55f, 0f, 3.9f), new Vector3(0.0f, 0f, 5.6f), new Vector3(3.1f, 0f, 2.6f), new Vector3(-3.3f, 0f, 2.0f) }; float[] big = { 1.1f, 1f, 1.5f, 1.05f, 0.95f };
            for (int i = 0; i < spots.Length; i++)
            {
                var s = Put(spots[i]); s.transform.rotation = Quaternion.LookRotation(new Vector3(0.3f, 0f, -3.5f) - spots[i]); s.transform.localScale *= big[i]; yield return null; s.enabled = false; s.body.isKinematic = true;      // they hold still for the picture
                for (int a = 0; a < s.armJoints.Length; a++) { var jt = s.armJoints[a]; jt.targetRotation = Quaternion.Euler(105f + 22f * ((i + a) % 3), 0f, 0f); var dr = jt.slerpDrive; dr.positionSpring = 900f; dr.positionDamper = 40f; jt.slerpDrive = dr; }
            }
            lockFace = "shock"; rig.target = null; for (int k = 0; k < 40; k++)
            {
                rig.pitch = 7f; rig.yaw = 2f; rig.distance = 6.4f; Focus(new Vector3(0.15f, 1.55f, -0.6f)); Campfire.Current.Set(0.34f); Targets.Hero.SetFace("shock", 1f);
                for (int q = 0; q < 3; q++) yield return null; if (k >= 12 && k % 3 == 0) Shoot($"a_{k:00}");
            }
            // 2: caught and thrown: one sails over the fire, Thud cheers
            for (int take = 0; take < 2; take++)
            {
                Clear(); yield return null; Campfire.Current.Set(0.6f); Targets.Hero.ResetTo(RestPose(), new Vector3(1.25f, 0.02f, -1.3f), Quaternion.Euler(0f, 180f, 0f)); Put(new Vector3(-4.6f, 0f, 3.2f)); Put(new Vector3(4.8f, 0f, 3.6f)); lockFace = "grin"; Targets.Hero.Wave(6f);
                var fly = Put(take == 0 ? new Vector3(-3.2f, 0.6f, -0.6f) : new Vector3(0.1f, 1.4f, 0.2f)); for (int q = 0; q < 6; q++) yield return null; if (take == 0) { fly.Knock(new Vector3(3.6f, 7.4f, 1.2f), 2f); fly.body.angularVelocity = new Vector3(1f, 0.5f, -3.4f); }
                for (int k = 0; k < 26; k++) { rig.pitch = 5f; rig.yaw = -4f; rig.distance = 6.6f; Focus(new Vector3(0.1f, 1.9f, -0.5f)); Campfire.Current.Set(0.6f); Targets.Hero.SetFace("grin", 1f); yield return null; yield return null; if (k >= 4) Shoot($"{(take == 0 ? "b" : "c")}_{k:00}"); }
            }
            lockFace = null; if (heroFollow != null) rig.target = heroFollow; foreach (var c in Resources.FindObjectsOfTypeAll<Canvas>()) if (c.gameObject.scene.IsValid()) c.enabled = true; SetUi(true); NF.Stop(false);
        }
        IReadOnlyList<(Transform t, Vector3 p, Quaternion r)> RestPose() => (IReadOnlyList<(Transform t, Vector3 p, Quaternion r)>)typeof(ThudGame).GetField("restPose", Priv).GetValue(game);

        IEnumerator Lang()
        {
            MapManager.Instance.Load(NightForest.Map); ResetHero(); PlayerPrefs.SetInt("night_best", 11);
            foreach (var t in Words.Table) Is("words " + t.Key, t.Value.Length == 7 && t.Value.All(x => !string.IsNullOrEmpty(x)) && t.Value.All(x => x.Contains("{0}") == t.Value[0].Contains("{0}")));
            for (int l = 0; l < 7; l++)
            {
                Words.Lang = l; string c = Words.Codes[l]; yield return new WaitForSeconds(0.2f); NF.Open(); yield return new WaitForSeconds(0.3f); Shot(c + "_1_open"); CutText(c + " open"); Tap("Button_FREE"); yield return null;
                PlayerPrefs.DeleteKey("night_best"); NF.Begin(1, false); yield return new WaitForSeconds(2.2f); Shot(c + "_2_hint"); CutText(c + " hint");
                NF.Clock = NF.Length - 0.1f; yield return new WaitForSeconds(4f); Shot(c + "_3_won"); CutText(c + " won"); Tap("Button_FREE"); yield return new WaitForSeconds(0.3f);
                NF.Begin(12, false); yield return new WaitForSeconds(0.3f); var s = Put(new Vector3(9f, 0f, 5f)); for (int i = 0; i < 5; i++) Grumpstump.OnBonk(s); yield return new WaitForSeconds(1.9f); Shot(c + "_4_lost"); CutText(c + " lost"); Tap("Button_FREE"); yield return new WaitForSeconds(0.2f); PlayerPrefs.SetInt("night_best", 11);
            }
            Words.Lang = 0; game.SendMessage("ShowMaps"); yield return null; Invoke("Back");
        }

        /// <summary>Words that do not fit their box.</summary>
        void CutText(string where)
        {
            Canvas.ForceUpdateCanvases(); var bad = new List<string>();
            foreach (var t in FindObjectsByType<Text>(FindObjectsSortMode.None)) { if (!t.resizeTextForBestFit || t.text.Length == 0) continue; var g = t.cachedTextGenerator; if (g.characterCountVisible < t.text.Length) bad.Add($"'{t.text}'"); }
            Is(where + " words fit", bad.Count == 0, string.Join(", ", bad));
        }

        IEnumerator Bots()
        {
            MapManager.Instance.Load(NightForest.Map); yield return new WaitForSeconds(0.5f);
            foreach (int n in new[] { 1, 3, 6, 10 }) foreach (string who in new[] { "nobody", "slow", "good" })
            {
                NF.Begin(n, false); Time.timeScale = 4f; float logAt = 3f, hitAt = 5f; int logs = 0, knocks = 0, most = 0; float low = 1f, every = who == "good" ? 7f : 13f, hit = who == "good" ? 3.5f : 8f; float t0 = Time.realtimeSinceStartup;
                while (NightForest.Running && !HasCard("NightLost") && !NF.Won && Time.realtimeSinceStartup - t0 < 60f)
                {
                    most = Mathf.Max(most, Stumps.Count(s => s.night)); low = Mathf.Min(low, Campfire.Current.Fuel); foreach (var u in FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (u.name.StartsWith("Unlocked_")) Destroy(u.gameObject);
                    if (who != "nobody")
                    {
                        if (NF.Clock > logAt && Campfire.Current.Fuel < 0.7f && Item.All.Any(i => i != null && i.id == "log")) { logAt = NF.Clock + every; Feed(); logs++; }
                        if (NF.Clock > hitAt) { var s = Stumps.Where(x => !x.Busy).OrderBy(x => (x.body.position - HeroPos).sqrMagnitude).FirstOrDefault(); if (s != null && FromFire(s.body.position) < 9f) { hitAt = NF.Clock + hit; Vector3 away = s.body.position - Campfire.Current.transform.position; away.y = 0; s.Knock((away.normalized + Vector3.up * 0.6f) * 7f, 2f); knocks++; } }
                        if (FromFire(HeroPos) > Mathf.Max(2.6f, Campfire.Current.Radius * 0.7f) && Targets.Hero.Standing) ResetHero();
                    }
                    yield return null;
                }
                report.Add($"night {n}, {who}: {(NF.Won ? "WON with " + NF.HitsLeft + " hits left" : $"lost at {NF.Clock:F0} s of {NF.Length:F0}")}, logs {logs}, knocks {knocks}, most stumps {most}, lowest fuel {low:F2}");
                Time.timeScale = 1f; NF.Stop(false); Clear(); yield return new WaitForSeconds(0.5f);
            }
        }

        IEnumerator Rules()
        {
            var w = new WaitForSeconds(0.5f); var mm = MapManager.Instance; var rig = CameraRig.Instance; float d0 = rig.distance, p0 = rig.pitch;
            foreach (int n in new[] { 1, 2, 3, 5, 8, 12 }) { var p = NightForest.For(n); report.Add($"night {n}: {p.length:F0} s, up to {p.most} stumps, one every {p.every:F1} s, {p.hits} knocks, pace {p.pace:F2}, fire burns down in {1f / p.drain:F0} s, huff {p.huff:F3}, {p.logs} logs then one every {p.logEvery:F0} s"); }
            // start from the button column
            string time = mm.TimeOfDay; Tap("Button_NIGHT"); yield return w; yield return w; Is("button starts night 1 in the forest", NightForest.Running && NF.Night == 1 && mm.Current.id == NightForest.Map && mm.TimeOfDay == "night"); AuditTaps("night hud");
            Is("Thud starts in the light", FromFire(HeroPos) < Campfire.Current.Radius - 0.5f, $"{FromFire(HeroPos):F1} m, light {Campfire.Current.Radius:F1} m");
            yield return new WaitForSeconds(3.5f); Is("first stump within 4 s", Stumps.Any()); Is("the time button says no", mm.TimeOfDay == "night"); Tap("Button_DAY"); yield return null; Is("still night after a tap on the time", mm.TimeOfDay == "night");
            // log
            float f = Campfire.Current.Fuel; Feed(); yield return w; Is("a log feeds the fire", Campfire.Current.Fuel > f + 0.2f, $"{f:F2} -> {Campfire.Current.Fuel:F2}");
            // never into the light, over 30 s with a big fire
            Clear(); Campfire.Current.Set(0.8f); for (int i = 0; i < 4; i++) Put(Quaternion.Euler(0, 90 * i + 20, 0) * Vector3.forward * 10f); float inside = 0f, longest = 0f; int huffs = 0; var was = new Dictionary<Grumpstump, Grumpstump.Mode>(); float t0 = Time.time, fuel0 = Campfire.Current.Fuel; int hits0 = NF.HitsLeft;
            while (Time.time - t0 < 30f) { if (Campfire.Current.Fuel < 0.55f) Campfire.Current.Set(0.8f); bool any = false; foreach (var s in Stumps) { if (!s.Busy && FromFire(s.body.position) < Campfire.Current.Radius - 0.2f) any = true; was.TryGetValue(s, out var o); if (o != s.State && s.State == Grumpstump.Mode.Huff) huffs++; was[s] = s.State; } inside = any ? inside + Time.deltaTime : 0f; longest = Mathf.Max(longest, inside); yield return null; }
            Is("stumps leave the light at once when the fire grows", longest < 1.6f, $"longest {longest:F1} s"); Is("they huff at the fire", huffs >= 3, $"{huffs} huffs, fuel {fuel0:F2} -> {Campfire.Current.Fuel:F2}"); Is("nobody bonks Thud beside a big fire", NF.HitsLeft == hits0, $"{hits0} -> {NF.HitsLeft}");
            // bonk
            Clear(); yield return null; PutHero(new Vector3(0f, 0f, -9f)); Put(new Vector3(2.5f, 0f, -11f)); Vector3 h0 = HeroPos; hits0 = NF.HitsLeft; t0 = Time.time; while (NF.HitsLeft == hits0 && Time.time - t0 < 15f) yield return null; float when = Time.time - t0, far = 0f, up = 0f; for (float t = 0; t < 2f; t += Time.deltaTime) { far = Mathf.Max(far, Flat2(HeroPos - h0)); up = Mathf.Max(up, HeroPos.y); yield return null; }
            Is("a bonk outside the light", NF.HitsLeft == hits0 - 1 && far > 1.5f, $"after {when:F1} s, Thud flew {far:F1} m far and {up:F1} m high"); yield return new WaitForSeconds(3.5f); Is("Thud gets up again", Targets.Hero.Standing || HeroPos.y > 0.4f, Probe("")); ResetHero();
            // knock out
            Clear(); yield return null; var k = Put(new Vector3(8f, 0f, 3f)); k.hits = 2; yield return w; Targets.Push(k.body, new Vector3(4f, 5f, 3f)); yield return w; Is("a hard hit knocks it over", k.State == Grumpstump.Mode.Knocked); t0 = Time.time; while (k != null && k.State == Grumpstump.Mode.Knocked && Time.time - t0 < 6f) yield return null; Is("it gets up", k != null && !k.Fleeing, $"{Time.time - t0:F1} s"); yield return w;
            if (k != null) Targets.Push(k.body, new Vector3(4f, 5f, 3f)); t0 = Time.time; bool fled = false; while (k != null && k.isActiveAndEnabled && Time.time - t0 < 12f) { fled |= k.Fleeing; yield return null; } Is("after the second it runs away for good", fled && (k == null || !k.isActiveAndEnabled), $"{Time.time - t0:F1} s");
            // beach ball, crate, car, thrown Thud
            foreach (var what in new[] { "beach_ball", "crate", "go_kart", "foam_bat" })
            {
                Clear(); yield return null; var s = Put(new Vector3(7f, 0f, -5f)); s.hits = 9; s.enabled = true; yield return new WaitForSeconds(0.4f); Vector3 at = s.body.position; var it = Item.Spawn(what, at + new Vector3(-3.5f, 0.7f, 0f), Quaternion.LookRotation(Vector3.right), false); var rb = it.GetComponent<Rigidbody>(); rb.linearVelocity = new Vector3(what == "go_kart" ? 9f : 16f, 1.2f, 0f); bool down = false; for (float t = 0; t < 1.2f; t += Time.deltaTime) { if (s != null && s.State == Grumpstump.Mode.Knocked) down = true; yield return null; } Is(what + " knocks it over", down); if (it != null) it.Despawn();
            }
            Clear(); yield return null; { var s = Put(new Vector3(7f, 0f, -5f)); s.hits = 9; yield return new WaitForSeconds(0.4f); PutHero(s.body.position + new Vector3(-3f, 0f, 0f)); Targets.Hero.Release(new Vector3(13f, 3f, 0f)); bool down = false; for (float t = 0; t < 1.2f; t += Time.deltaTime) { if (s != null && s.State == Grumpstump.Mode.Knocked) down = true; yield return null; } Is("a thrown Thud knocks it over", down); ResetHero(); }
            // toys aim at stumps
            Clear(); yield return null; var aim = Put(new Vector3(6f, 0f, 6f)); yield return null; Is("toys aim at the stump", (Targets.Aim(new Vector3(2f, 1f, 2f), Vector3.back) - aim.body.position).magnitude < 1f);
            // grab and wriggle
            yield return Grab(aim); 
            // rocket
            Clear(); Campfire.Current.Set(0.7f); var rk = Put(new Vector3(0.1f, 1.5f, 0f)); yield return w; float top = 0f; for (float t = 0; t < 1.3f; t += Time.deltaTime) { if (rk != null) top = Mathf.Max(top, rk.body.position.y); yield return null; } Is("in the fire it takes off", top > 3f, $"{top:F1} m high"); yield return new WaitForSeconds(1f); Is("and is gone", rk == null || !rk.isActiveAndEnabled);
            // storm
            NF.Clock = 20f;      // the tests together last longer than one night
            foreach (var id in new[] { "tornado", "tsunami", "meteor_rain", "black_hole" }) { Clear(); NF.Clock = 20f; ResetHero(); Campfire.Current.Set(0.9f); for (int i = 0; i < 3; i++) Put(Quaternion.Euler(0, 120 * i, 0) * Vector3.forward * 9f).hits = 2; f = Campfire.Current.Fuel; Disaster.Begin(id); yield return new WaitForSeconds(id == "tornado" ? 12.5f : id == "tsunami" ? 7f : id == "meteor_rain" ? 10.5f : 8.5f); report.Add($"      {id} in the night: fuel {f:F2} -> {Campfire.Current.Fuel:F2}, hits left {NF.HitsLeft}, stumps left {Stumps.Count()}, Thud {HeroPos:F1}"); Is(id + " in the night", NightForest.Running && Disaster.Current == null); }
            // fire out and back
            NF.Clock = 20f;      // the tests together last longer than one night
            Clear(); ResetHero(); var run = Put(new Vector3(0f, 0f, 11f)); Campfire.Current.Set(0.0001f); yield return w; Is("the fire goes out", !Campfire.Current.Lit && Campfire.Current.Radius == 0f); hits0 = NF.HitsLeft; t0 = Time.time; while (NF.HitsLeft == hits0 && Time.time - t0 < 14f) yield return null; Is("in the dark they come right up to him", NF.HitsLeft < hits0, $"11 m in {Time.time - t0:F1} s"); Feed(); yield return w; Is("a log lights it again", Campfire.Current.Lit); ResetHero();
            // pause
            NF.Clock = 20f;      // the tests together last longer than one night
            Tap("Button_MENU"); yield return new WaitForSecondsRealtime(0.3f); float c0 = NF.Clock; yield return new WaitForSecondsRealtime(1f); Is("the menu pauses the night", NightForest.Paused && Mathf.Abs(NF.Clock - c0) < 0.01f && Time.timeScale == 0f); Invoke("Back"); yield return new WaitForSecondsRealtime(0.6f); Is("closing it goes on", !NightForest.Paused && Time.timeScale == 1f && NF.Clock > c0);
            // clear keeps the night, save leaves it out
            Item.Spawn("crate", new Vector3(5f, 0.5f, -5f), Quaternion.identity); yield return null; int stumps = Stumps.Count(), loose = Item.All.Count(i => i != null && i.saved), saved = SceneStore.Save(8); Is("saving leaves stumps and firewood out", saved == loose && !Item.All.Any(i => i != null && i.saved && (i.id == "log" || i.id == "grumpstump")), $"{saved} saved"); Tap("Button_CLEAR"); yield return w; Is("CLEAR keeps the stumps", Stumps.Count() == stumps && !Item.All.Any(i => i != null && i.id == "crate"));
            // drive
            NF.Clock = 20f;      // the tests together last longer than one night
            Clear(); var kart = Item.Spawn("go_kart", new Vector3(0f, 0.1f, -9f), Quaternion.identity, false); yield return w; DriveMode.Instance.Enter(kart.GetComponent<Vehicle>()); yield return w; var chaser = Put(new Vector3(2f, 0f, -11f)); hits0 = NF.HitsLeft; t0 = Time.time; while (NF.HitsLeft == hits0 && Time.time - t0 < 15f) yield return null; yield return null; Is("a bonk throws him out of a car", NF.HitsLeft < hits0 && !DriveMode.Active, $"{Time.time - t0:F1} s"); if (DriveMode.Active) DriveMode.Instance.Exit(false); yield return new WaitForSeconds(1f); ResetHero();
            // lose, continue once, lose again
            Ads.I.Rules.sessionSeconds = 400f; Ads.I.Rules.lastFullscreenAdAt = -1e9f; yield return Bonks(); Is("five bonks end the night", HasCard("NightLost")); AuditTaps("night lost"); Tap("Button_GO_ON"); yield return w; Is("one video goes on with three hits", NightForest.Running && NF.HitsLeft == 3 && !HasCard("NightLost")); yield return new WaitForSeconds(1f); c0 = NF.Clock; yield return w; Is("the clock runs on", NF.Clock > c0);
            yield return Bonks(); Is("the second time there is no video", HasCard("NightLost") && GameObject.Find("Button_GO_ON") == null); float ad0 = Ads.I.Rules.lastFullscreenAdAt; Tap("Button_AGAIN"); yield return w; Is("TRY AGAIN starts the same night", NightForest.Running && NF.Night == 1 && NF.Clock < 2f && NF.HitsLeft == 5); report.Add($"      ad after the card: {Ads.I.Rules.lastDecision}");
            // win
            int st = Goals.Stars; Ads.I.Rules.lastFullscreenAdAt = -1e9f; NF.Clock = NF.Length - 0.2f; yield return new WaitForSeconds(4.2f); Is("6 AM wins the night", HasCard("NightWon") && NightForest.Best == 1 && Goals.Stars == st + 3, $"best {NightForest.Best}, stars {st} -> {Goals.Stars}"); AuditTaps("night won"); Is("no stump is left at dawn", !Stumps.Any(s => !s.Fleeing));
            Tap("Button_DOUBLE"); yield return w; Is("double stars, and the card stays", Goals.Stars == st + 6 && HasCard("NightWon")); Ads.I.Rules.lastFullscreenAdAt = -1e9f; Tap("Button_NEXT"); yield return w; Is("NEXT NIGHT offers night 2", HasCard("NightStart") && !NightForest.Running); Is("a full-screen ad only now, after the card", Ads.I.Rules.sessionSeconds - Ads.I.Rules.lastFullscreenAdAt < 3f, Ads.I.Rules.lastDecision); AuditTaps("night start");
            Tap("Button_BIGGER"); yield return w; Is("a video starts night 2 with a big fire", NightForest.Running && NF.Night == 2 && Campfire.Current.Fuel > 0.95f, $"fuel {Campfire.Current.Fuel:F2}");
            // stop button
            Tap("Button_GOAL"); yield return w; Is("STOP ends the night", !NightForest.Running && Time.timeScale == 1f && Mathf.Abs(rig.distance - d0) < 0.01f && Mathf.Abs(rig.pitch - p0) < 0.01f && rig.alsoShow == null, $"camera {rig.distance:F1}/{rig.pitch:F0}"); yield return new WaitForSeconds(1f); Is("the fire burns on in free play", Campfire.Current.Lit && Campfire.Current.drain == 0f);
            // leave in the middle
            NF.Begin(2, false); yield return new WaitForSeconds(4f); Progress.Unlock("farm"); foreach (var u in FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (u.name.StartsWith("Unlocked_")) Destroy(u.gameObject); Invoke("SwitchMap", "farm"); yield return new WaitForSeconds(1f); Is("another map ends it", !NightForest.Running && !Stumps.Any() && Campfire.Current == null && mm.TimeOfDay == time && Time.timeScale == 1f && GameObject.Find("NightHud") == null, $"time {mm.TimeOfDay}, stumps {Stumps.Count()}"); Is("best night is kept", PlayerPrefs.GetInt("night_best", 0) == 1);
            // as a toy on another map
            ResetHero(); var toy = Item.Spawn("grumpstump", HeroPos + new Vector3(4f, 0.1f, 3f), Quaternion.identity).GetComponent<Grumpstump>(); h0 = HeroPos; t0 = Time.time; while (Flat2(HeroPos - h0) < 1.2f && Time.time - t0 < 15f) yield return null; Is("from the tray it bonks him on the farm", Time.time - t0 < 15f, $"{Time.time - t0:F1} s"); for (int i = 0; i < 4; i++) { toy.Knock(new Vector3(1f, 5f, 0f), 2f); yield return new WaitForSeconds(3.2f); } Is("as a toy it does not run away", toy != null && toy.isActiveAndEnabled);
            Is("it is saved with a scene", SceneStore.Save(8) >= 1 && SceneStore.Load(8) >= 1 && Stumps.Count() >= 1); yield return w;
            // open, close and restart quickly
            for (int i = 0; i < 6; i++) { Invoke("StartNight"); yield return new WaitForSeconds(0.15f); if (HasCard("NightStart")) Tap("Button_START"); yield return new WaitForSeconds(0.2f); if (i % 2 == 0) NF.Stop(true); else Invoke("SwitchMap", "toy_park"); yield return new WaitForSeconds(0.1f); } Is("six quick starts and stops", !NightForest.Running && Time.timeScale == 1f && mm.Current.id == "toy_park" && FindObjectsByType<Campfire>(FindObjectsSortMode.None).Length == 0);
        }
        static float Flat2(Vector3 v) { v.y = 0f; return v.magnitude; }

        IEnumerator Bonks() { Clear(); yield return null; var s = Put(new Vector3(9f, 0f, 9f)); for (int i = 0; i < 5; i++) Grumpstump.OnBonk?.Invoke(s); yield return new WaitForSeconds(2f); }

        /// <summary>A finger on the stump (the same calls a touch makes), held until it wriggles free; then a throw.</summary>
        IEnumerator Grab(Grumpstump s)
        {
            var g = GrabThrow.Instance; var cam = CameraRig.Instance.GetComponent<Camera>(); System.Type T = typeof(GrabThrow); ResetHero(); CameraRig.Instance.yaw = 0f; s.holdTime = 2f; s.hits = 5;
            float t0 = Time.time; while (Time.time - t0 < 6f) { var v = cam.WorldToViewportPoint(s.body.position + Vector3.up * 0.5f); if (v.z > 0 && v.x > 0.2f && v.x < 0.8f && v.y > 0.35f && v.y < 0.85f && !s.Busy) break; yield return null; }
            Vector2 p = cam.WorldToScreenPoint(s.body.position + Vector3.up * 0.5f); T.GetMethod("Begin", Priv).Invoke(g, new object[] { -2, p }); Is("a finger picks it up", g.IsGrabbing && s.State == Grumpstump.Mode.Held, s.State.ToString()); if (!g.IsGrabbing) yield break;
            t0 = Time.time; while (g.IsGrabbing && Time.time - t0 < 6f) { T.GetMethod("Move", Priv).Invoke(g, new object[] { p + Vector2.up * 120f }); yield return null; } Is("it wriggles free", !g.IsGrabbing && s.State != Grumpstump.Mode.Held, $"{Time.time - t0:F1} s");
            yield return new WaitForSeconds(1.5f); t0 = Time.time; while (Time.time - t0 < 8f) { var v = cam.WorldToViewportPoint(s.body.position + Vector3.up * 0.5f); if (v.z > 0 && v.x > 0.15f && v.x < 0.85f && v.y > 0.3f && v.y < 0.9f && !s.Busy) break; yield return null; }
            p = cam.WorldToScreenPoint(s.body.position + Vector3.up * 0.5f); T.GetMethod("Begin", Priv).Invoke(g, new object[] { -2, p }); if (!g.IsGrabbing) { Is("second grab", false); yield break; }
            for (int i = 0; i < 14; i++) { p += new Vector2(Screen.width * 0.012f, Screen.height * 0.016f); T.GetMethod("Move", Priv).Invoke(g, new object[] { p }); yield return null; } T.GetMethod("End", Priv).Invoke(g, null); float fast = s.body.linearVelocity.magnitude; bool down = false; for (float t = 0; t < 2f; t += Time.deltaTime) { down |= s != null && s.State == Grumpstump.Mode.Knocked; yield return null; } Is("a throw sends it flying", down && fast > 4f, $"{fast:F1} m/s");
        }
    }
}
#endif
