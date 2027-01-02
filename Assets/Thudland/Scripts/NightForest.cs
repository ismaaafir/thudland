// Thudland — Night Forest: keep the campfire lit and Thud safe until 6 AM. One night lasts two to two and a half minutes.
// Grumpstumps come out of the trees; five bonks and the night is over. Each night is a little harder: more of them, tougher,
// faster, less wood. The best night is saved. A night pauses while any card is open or an ad covers the game.
// Ads follow the game's rules (AdRules): a full-screen ad only after the card of a finished night was closed; videos are
// offers: go on once after losing, double the stars, start with a bigger fire.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed class NightForest : MonoBehaviour
    {
        public static NightForest Instance { get; private set; }
        public static bool Running => Instance != null && Instance.run != null;
        public static bool Paused => Instance != null && Instance.paused;
        public const string Map = "night_forest"; public const int MaxHits = 5;

        // wired by ThudGame
        public Transform canvas; public System.Action<string> toast; public System.Action resetHero; public CameraRig rig; public System.Action<bool> ended; public System.Action skyChanged;

        public static int Best { get => PlayerPrefs.GetInt("night_best", 0); private set { PlayerPrefs.SetInt("night_best", value); PlayerPrefs.Save(); } }
        public int Night { get; private set; } = 1;
        public int HitsLeft { get; private set; }
        public float Clock { get; set; }                 // seconds into the night
        public float Length { get; private set; }
        public int StarsWon { get; private set; }
        public bool Won { get; private set; }

        /// <summary>How hard a night is.</summary>
        public struct Plan { public float length, every, pace, drain, huff, logEvery; public int most, hits, logs; }
        public static Plan For(int n) => new Plan
        {
            length = n == 1 ? 120f : n == 2 ? 135f : 150f,
            every = Mathf.Max(5f, 11f - 0.6f * n), most = Mathf.Min(2 + n / 3, 5), hits = n <= 3 ? 2 : n <= 7 ? 3 : 4,
            pace = Mathf.Min(0.84f + 0.05f * n, 1.4f), drain = Mathf.Min(0.0066f + 0.0007f * n, 0.0145f), huff = Mathf.Min(0.022f + 0.004f * n, 0.058f),
            logs = Mathf.Max(3, 7 - n / 3), logEvery = Mathf.Min(8.5f + 0.8f * n, 17f),
        };

        Coroutine run; bool paused, over, continued; GameObject hud, card; RectTransform sunBar; Text clockText, hintText; readonly List<Image> hearts = new List<Image>(); RectTransform heartRow; Image edge; RectTransform arrow;
        float hintFor; float nextStump, nextLog, lastAngle, heldSince, heartPop; bool burnt, hurtOne; (float d, float p) view;

        void Awake() { Instance = this; }
        void OnDestroy() { if (paused) Time.timeScale = 1f; }

        // ---------------- start and stop ----------------
        /// <summary>From the buttons: the first night starts at once, later ones with a small card.</summary>
        public void Open()
        {
            if (Running) return; CloseCard(); int n = Best + 1;
            if (n == 1) { Begin(1, false); return; }
            var ct = Card("NightStart", Words.T("night", n), Words.T("best", Best), !Ads.NoAdsHere && Ads.I != null ? 780f : 600f, null, out var layer);
            bool offer = !Ads.NoAdsHere && Ads.I != null; float y = -320f;
            Words.Fit(UiKit.Button(ct, Words.T("start"), UiKit.Yellow, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(660, 168), () => { Destroy(layer); Begin(n, false); }, 62)).name = "Button_START"; y -= 190f;
            if (offer) { Words.Fit(Progress.VideoButton(ct, layer, Words.T("bigger"), new Vector2(0, y), new Vector2(660, 140), 42, "night_fire", null, () => Begin(n, true), toast)).name = "Button_BIGGER"; Ads.I.WarmRewarded("night_start"); }
            Words.Fit(UiKit.Button(ct, Words.T("free"), UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(480, 120), () => Destroy(layer), 36)).name = "Button_FREE";
        }

        public void Begin(int night, bool bigFire)
        {
            if (Campfire.Current == null) MapManager.Instance.Load(Map, false);
            Stop(false); Night = night; var p = For(night); Length = p.length; Clock = 0f; HitsLeft = MaxHits; over = continued = Won = false; burnt = hurtOne = night > 1; hintFor = 0f; StarsWon = 0;
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            foreach (var s in Grumpstump.All.ToArray()) if (s != null) s.GetComponent<Item>()?.Despawn();
            foreach (var it in Item.All.ToArray()) if (it != null && it.id == "log") it.Despawn();
            if (MapManager.Instance.TimeOfDay != "night") MapManager.Instance.SetTime("night"); skyChanged?.Invoke();
            resetHero?.Invoke(); var fire = Campfire.Current; fire.Set(bigFire ? 1f : night == 1 ? 0.5f : 0.66f); fire.drain = p.drain; fire.OnOut = () => toast?.Invoke(Words.T("fire_out"));
            fire.OnLog = () => burnt = true;
            Grumpstump.OnBonk = Bonked; Grumpstump.OnHurt = s => { hurtOne = true; Progress.AddXp(3f); };
            for (int i = 0; i < p.logs; i++) DropLog(i == 0 ? 158f : 158f + 360f / p.logs * i, i == 0 ? 3.6f : Random.Range(3.6f, 7.5f), 0.4f);
            view = (rig.distance, rig.pitch); rig.distance = 11.5f; rig.pitch = 28f; rig.alsoShow = fire.transform; lastAngle = 0f;
            nextStump = 2.2f; nextLog = p.logEvery; BuildHud(); Debug.Log($"[Thudland] night {night} starts"); Fx.PlayUi("chime"); toast?.Invoke(Words.T("night", night));
            run = StartCoroutine(Play(p));
        }

        /// <summary>Ends the night without a result (the STOP button, another map).</summary>
        public void Stop(bool cancelled)
        {
            bool was = Running; if (run != null) StopCoroutine(run); run = null; CloseCard(); SetPaused(false);
            if (hud != null) Destroy(hud); hud = null; Grumpstump.OnBonk = Grumpstump.OnHurt = null;
            if (!was) return;
            foreach (var it in Item.All) if (it != null) { it.stays = false; if (it.id == "log") it.saved = false; }
            foreach (var s in Grumpstump.All.ToArray()) if (s != null) { s.night = true; s.RunAway(); }
            if (Campfire.Current != null) { Campfire.Current.drain = 0f; Campfire.Current.OnLog = Campfire.Current.OnOut = null; if (!Campfire.Current.Lit) Campfire.Current.Set(0.2f); }
            rig.alsoShow = null; if (view.d > 1f) (rig.distance, rig.pitch) = view;
            if (cancelled) { toast?.Invoke(Words.T("stopped")); Debug.Log("[Thudland] night stopped"); ended?.Invoke(true); }
        }

        /// <summary>What a toy aims at during a night: the nearest Grumpstump that is still up to something.</summary>
        public static bool Foe(Vector3 from, out Vector3 point)
        {
            point = default; if (!Running) return false; float best = 20f * 20f; bool any = false;
            foreach (var s in Grumpstump.All) { if (s == null || s.Fleeing) continue; float d = (s.body.position - from).sqrMagnitude; if (d < best) { best = d; point = s.body.position + Vector3.up * 0.6f; any = true; } }
            return any;
        }

        // ---------------- the night ----------------
        void SetPaused(bool on) { if (paused == on) return; paused = on; Time.timeScale = on ? 0f : 1f; }
        bool CardOpen { get { for (int i = canvas.childCount - 1; i >= 0; i--) { var c = canvas.GetChild(i); if (c.gameObject.activeSelf && c.Find("Dim") != null) return true; } return false; } }

        void Update()
        {
            if (!Running) return;
            SetPaused(!over && (CardOpen || Ads.Covering)); if (paused) return;
            var hero = GrabThrow.Instance != null ? GrabThrow.Instance.HeldHero : null;      // nobody can be held up in the air all night: he slips out of the hand
            if (hero == null) heldSince = Time.time; else if (Time.time - heldSince > 7f) { heldSince = Time.time; GrabThrow.Instance.Drop(null); Fx.Play("pop", hero.pelvis.position, 0.7f); }
            Hud();
        }

        IEnumerator Play(Plan p)
        {
            while (Ads.Covering) yield return null;
            while (true)
            {
                yield return null; if (paused) continue;
                if (HitsLeft <= 0)
                {
                    over = true; yield return new WaitForSeconds(1.5f);
                    int answer = 0; Lost(a => answer = a); while (answer == 0) yield return null;
                    if (answer != 1) yield break;
                    continued = true; over = false; HitsLeft = 3; Campfire.Current.Set(1f); resetHero?.Invoke(); foreach (var s in Grumpstump.All.ToArray()) if (s != null) s.RunAway(); nextStump = Clock + 7f; Fx.PlayUi("chime"); continue;
                }
                Clock += Time.deltaTime; if (Clock >= Length) break;
                int about = 0; foreach (var s in Grumpstump.All) if (s != null && s.night && !s.Fleeing) about++;
                if (Clock > nextStump && Clock < Length - 6f)
                {
                    if (about < (AutoQuality.Level >= 3 ? Mathf.Min(p.most, 4) : p.most) && SpawnStump(p)) nextStump = Clock + p.every * Random.Range(0.8f, 1.2f); else nextStump = Clock + 1f;
                    if (about == 0) nextStump = Mathf.Min(nextStump, Clock + 5f);
                }
                if (Clock > nextLog) { nextLog = Clock + p.logEvery; int lying = 0; foreach (var it in Item.All) if (it != null && it.id == "log") lying++; if (lying < 8) DropLog(Random.Range(0f, 360f), Random.Range(4f, 8.5f), 6f); }
            }
            yield return Dawn();
        }

        static Vector3 At(float angle, float r) { var fire = Campfire.Current != null ? Campfire.Current.transform.position : Vector3.zero; return fire + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * r; }

        void DropLog(float angle, float r, float y)
        {
            Vector3 at = Vector3.zero;
            for (int i = 0; i < 10; i++) { at = At(angle + i * 31f, r); if (!Physics.CheckSphere(at + Vector3.up * 0.75f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) break; }
            var it = Item.Spawn("log", at + Vector3.up * y, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)); if (it == null) return; it.saved = false; it.stays = true;
            if (y > 2f) Fx.Puff(it.transform.position, UiKit.Hex("#5E9E57"), 8);
        }

        public Grumpstump SpawnStump(Plan p)
        {
            for (int i = 0; i < 14; i++)
            {
                float a = Clock < 8f && Night == 1 && i < 4 ? rig.yaw + Random.Range(-22f, 22f) : lastAngle + Random.Range(70f, 290f); Vector3 at = Targets.Clamp(At(a, Random.Range(10.8f, 12.2f)));
                if (Physics.CheckSphere(at + Vector3.up * 0.85f, 0.55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var it = Item.Spawn("grumpstump", at + Vector3.up * 0.1f, Quaternion.LookRotation(Campfire.Current.transform.position - at)); if (it == null) return null;
                it.saved = false; it.stays = true; lastAngle = a; var s = it.GetComponent<Grumpstump>(); s.night = true; s.hits = p.hits; s.pace = p.pace * Random.Range(0.92f, 1.08f); s.huff = p.huff; s.holdTime = Mathf.Max(1.5f, 2.7f - 0.1f * Night);
                if (Night >= 3 && Random.value < 0.25f) { StartCoroutine(Grow(s, 1.28f)); s.hits++; s.pace *= 0.85f; } else if (Night >= 4 && Random.value < 0.3f) { StartCoroutine(Grow(s, 0.74f)); s.hits = Mathf.Max(1, s.hits - 1); s.pace *= 1.25f; }
                Fx.Puff(at + Vector3.up * 0.8f, UiKit.Hex("#5E9E57"), 10); s.Grumble(); return s;
            }
            return null;
        }
        static IEnumerator Grow(Grumpstump s, float k) { yield return new WaitForSeconds(0.3f); if (s != null) s.transform.localScale *= k; }      // after the pop-in

        /// <summary>For the speed test: the night never ends by itself.</summary>
        public void Refill() { HitsLeft = MaxHits; if (Campfire.Current != null) Campfire.Current.Set(0.8f); }

        void Bonked(Grumpstump s)
        {
            if (over || HitsLeft <= 0) return; HitsLeft--; heartPop = 1f; if (HitsLeft == 0) Fx.PlayUi("night_lost");
        }

        IEnumerator Dawn()
        {
            over = true; Won = true; if (Night > Best) Best = Night; StarsWon = 1 + (HitsLeft >= 3 ? 1 : 0) + (HitsLeft >= MaxHits ? 1 : 0); int stars = StarsWon; Goals.AddStars(stars); Progress.AddXp(Mathf.Min(40f + 10f * Night, 100f));
            Debug.Log($"[Thudland] night {Night} survived, hits left {HitsLeft}, stars +{stars}");
            MapManager.Instance.SetTime("dusk"); Fx.PlayUi("rooster"); foreach (var s in Grumpstump.All.ToArray()) if (s != null) s.RunAway();
            yield return new WaitForSeconds(1.1f); MapManager.Instance.SetTime("day");
            var cam = Camera.main; if (cam != null) Fx.Confetti(cam.transform.position + cam.transform.forward * 5f + Vector3.up, Vector3.up, 140); Fx.PlayUi("confetti"); if (Targets.Hero != null) Targets.Hero.Wave(3f);
            yield return new WaitForSeconds(2.2f);
            bool answered = false; int n = Night; System.Action<int> close = a => { if (answered) return; answered = true; Finish(a == 1 ? n + 1 : 0); };
            bool twice = Goals.StarsMatter && !Ads.NoAdsHere && Ads.I != null; var ct = Card("NightWon", Words.T("won"), Words.T("won_line", n), twice ? 960f : 790f, () => close(0), out var layer);
            for (int i = 0; i < 3; i++) UiKit.Picture(ct, UiKit.Icon(i < stars ? "star" : "star_off"), new Vector2(0.5f, 1), new Vector2(-190f + 190f * i, i == 1 ? -318f : -338f), Vector2.one * (i == 1 ? 190f : 160f));
            float y = -520f;
            if (twice)
            {
                Button b = null; b = Words.Fit(Progress.VideoButton(ct, layer, Words.T("double"), new Vector2(0, y), new Vector2(660, 140), 42, "night_double", () => Goals.AddStars(stars), () => { Fx.PlayUi("chime"); toast?.Invoke($"★ {Goals.Stars}"); if (b != null) b.gameObject.SetActive(false); }, toast, keep: true)); b.name = "Button_DOUBLE"; Ads.I.WarmRewarded("night_won"); y -= 170f;
            }
            Words.Fit(UiKit.Button(ct, Words.T("next"), UiKit.Yellow, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(660, 160), () => close(1), 54)).name = "Button_NEXT";
            Words.Fit(UiKit.Button(ct, Words.T("free"), UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(480, 120), () => close(0), 36)).name = "Button_FREE";
        }

        void Lost(System.Action<int> say)
        {
            Debug.Log($"[Thudland] night {Night} lost at {Clock:F0} s"); bool offer = !continued && !Ads.NoAdsHere && Ads.I != null, answered = false; int n = Night;
            void Leave(int then) { if (answered) return; answered = true; say(2); Finish(then); }
            var ct = Card("NightLost", Words.T("lost"), Words.T("lost_line"), offer ? 810f : 640f, () => Leave(0), out var layer); float y = -330f;
            if (offer) { Words.Fit(Progress.VideoButton(ct, layer, Words.T("go_on") + "  +3", new Vector2(0, y), new Vector2(660, 160), 46, "night_continue", () => answered = true, () => say(1), toast, () => Leave(0))).name = "Button_GO_ON"; Ads.I.WarmRewarded("night_lost"); y -= 180f; }
            Words.Fit(UiKit.Button(ct, Words.T("again"), offer ? UiKit.Teal : UiKit.Yellow, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(660, 150), () => Leave(n), 48)).name = "Button_AGAIN";
            Words.Fit(UiKit.Button(ct, Words.T("free"), UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(480, 120), () => Leave(0), 36)).name = "Button_FREE";
        }

        /// <summary>The result card is closed: the one place for a full-screen ad. Then the next night, or free play in the forest.</summary>
        void Finish(int next)
        {
            Stop(false); Goals.Over("night_over"); ended?.Invoke(next == 0);
            if (next > 0) StartCoroutine(Next(next)); else if (MapManager.Instance.TimeOfDay == "day") StartCoroutine(Later());
        }
        IEnumerator Next(int n) { while (Ads.Covering) yield return null; if (Running) yield break; if (n == Best + 1 && n > 1 && Won) Open(); else Begin(n, false); }
        IEnumerator Later() { yield return new WaitForSeconds(6f); if (!Running && MapManager.Instance.Current != null && MapManager.Instance.Current.id == Map && MapManager.Instance.TimeOfDay == "day") { MapManager.Instance.SetTime("night"); ended?.Invoke(true); } }

        // ---------------- cards ----------------
        void CloseCard() { if (card == null) return; var g = card.GetComponent<OnGone>(); if (g != null) g.then = null; Destroy(card); card = null; }

        Transform Card(string name, string title, string line, float height, System.Action gone, out GameObject layer)
        {
            CloseCard(); layer = card = new GameObject(name, typeof(RectTransform)); var lt = (RectTransform)layer.transform; lt.SetParent(canvas, false); lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = lt.offsetMax = Vector2.zero;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>(); dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.5f);
            if (gone != null) layer.AddComponent<OnGone>().then = gone;      // the Android back button closes a card by destroying it
            var ct = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(820, height)).transform;
            Words.Shrink(UiKit.Label(ct, title, Words.Display, 64, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -98), new Vector2(740, 110)));
            Words.Shrink(UiKit.Label(ct, line, Words.Ui, 44, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(740, 70)));
            return ct;
        }

        // ---------------- what the player sees while it runs ----------------
        void BuildHud()
        {
            if (hud != null) Destroy(hud); hearts.Clear(); shownHour = -1;
            var root = UiKit.Rect("NightHud", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); hud = root.gameObject; root.SetAsFirstSibling();
            // a red breath round the screen when the fire is nearly out
            edge = UiKit.Rect("Edge", root, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(400, 400)).gameObject.AddComponent<Image>(); edge.sprite = Vignette(); edge.color = new Color(1f, 0.35f, 0.12f, 0f); edge.raycastTarget = false;
            var bar = UiKit.Rect("Clock", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(760, 104)); var body = UiKit.Panel(bar, UiKit.Hex("#3A4E73"), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); body.raycastTarget = false;
            var fill = UiKit.Rect("Fill", body.transform, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, Vector2.zero); fill.pivot = new Vector2(0, 0.5f); fill.offsetMin = new Vector2(10, 10); fill.offsetMax = new Vector2(74, -10); var fi = fill.gameObject.AddComponent<Image>(); fi.sprite = UiKit.Fill; fi.type = Image.Type.Sliced; fi.color = UiKit.Orange; fi.raycastTarget = false; sunBar = fill;
            UiKit.Picture(body.transform, UiKit.Icon("night"), new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(84, 84)); UiKit.Picture(body.transform, UiKit.Icon("day"), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(88, 88));
            clockText = UiKit.Label(body.transform, "12 AM", UiKit.Display, 46, UiKit.Cream, Vector2.zero, Vector2.one, new Vector2(0, 2), Vector2.zero, TextAnchor.MiddleCenter, 3f);
            heartRow = UiKit.Rect("Hits", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -202), new Vector2(440, 88));
            for (int i = 0; i < MaxHits; i++) hearts.Add(UiKit.Picture(heartRow, UiKit.Icon("heart"), new Vector2(0.5f, 0.5f), new Vector2(-172f + 86f * i, 0), new Vector2(82, 82)));
            hintText = UiKit.Label(root, "", Words.Ui, 54, UiKit.Cream, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 560), new Vector2(720, 130), outline: 4f);
            arrow = UiKit.Rect("Arrow", root, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(96, 96)); var ai = arrow.gameObject.AddComponent<Image>(); ai.sprite = Arrow(); ai.raycastTarget = false; arrow.gameObject.SetActive(false);
        }

        static Sprite vig, arr;
        static Sprite Vignette()
        {
            if (vig != null) return vig; const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = Mathf.Abs(x + 0.5f - N / 2f) / (N / 2f), v = Mathf.Abs(y + 0.5f - N / 2f) / (N / 2f), d = Mathf.Pow(Mathf.Pow(u, 4f) + Mathf.Pow(v, 4f), 0.25f); px[y * N + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.SmoothStep(0f, 1f, (d - 0.62f) / 0.38f))); }
            t.SetPixels32(px); t.Apply(false, true); return vig = Sprite.Create(t, new UnityEngine.Rect(0, 0, N, N), Vector2.one * 0.5f);
        }
        static Sprite Arrow()
        {
            if (arr != null) return arr; const int N = 96; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            float Seg(Vector2 p, Vector2 a, Vector2 b) { Vector2 d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f); float d = Mathf.Min(Seg(p, new Vector2(48, 82), new Vector2(48, 24)), Mathf.Min(Seg(p, new Vector2(48, 18), new Vector2(22, 44)), Seg(p, new Vector2(48, 18), new Vector2(74, 44))));
                Color c = Color.Lerp(UiKit.Yellow, UiKit.Navy, Mathf.Clamp01(d - 8.5f)); c.a = Mathf.Clamp01(15.5f - d); px[y * N + x] = c;
            }
            t.SetPixels32(px); t.Apply(false, true); return arr = Sprite.Create(t, new UnityEngine.Rect(0, 0, N, N), Vector2.one * 0.5f);
        }

        int shownHour = -1;
        void Hud()
        {
            if (hud == null) return; float k = Mathf.Clamp01(Clock / Length); int hour = Mathf.Min(6, (int)(k * 6f));
            sunBar.offsetMax = new Vector2(Mathf.Lerp(84f, ((RectTransform)sunBar.parent).rect.width - 10f, k), -10f);
            if (hour != shownHour) { shownHour = hour; clockText.text = Words.Lang == 0 ? (hour == 0 ? "12" : hour.ToString()) + " AM" : (hour == 0 ? "0" : hour.ToString()) + ":00"; }
            for (int i = 0; i < hearts.Count; i++) { bool full = i < HitsLeft; var want = UiKit.Icon(full ? "heart" : "heart_off"); if (hearts[i].sprite != want) hearts[i].sprite = want; }
            heartPop = Mathf.MoveTowards(heartPop, 0f, Time.deltaTime * 2.2f); float beat = HitsLeft == 1 ? 0.06f * Mathf.Sin(Time.time * 8f) : 0f; heartRow.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(heartPop * Mathf.PI) + beat); heartRow.anchoredPosition = new Vector2(heartPop > 0f ? Mathf.Sin(heartPop * 40f) * 14f * heartPop : 0f, -202f);
            var fire = Campfire.Current; bool low = fire.Fuel < 0.22f; var c = edge.color; c.a = Mathf.MoveTowards(c.a, low ? 0.3f + 0.16f * Mathf.Sin(Time.time * 5f) : 0f, Time.deltaTime * 1.2f); edge.color = c;
            // one line and an arrow, only as long as they are needed
            string say = ""; Vector3? at = null;
            Grumpstump near = null; float best = 99f; foreach (var s in Grumpstump.All) if (s != null && !s.Busy) { float d = (s.body.position - fire.transform.position).magnitude; if (d < best) { best = d; near = s; } }
            if (!hurtOne && hintFor < 14f && near != null && best < fire.Radius + 3.2f) { hintFor += Time.deltaTime; say = Words.T("h_throw"); at = near.body.position + Vector3.up * 1.55f; }
            else if (!burnt || low) { say = burnt ? Words.T(fire.Lit ? "fire_low" : "fire_out") : Words.T("h_log"); var l = NearestLog(); if (l != null && !(GrabThrow.Instance != null && GrabThrow.Instance.IsGrabbing)) at = l.transform.position + Vector3.up * 0.7f; else if (GrabThrow.Instance != null && GrabThrow.Instance.IsGrabbing) at = fire.transform.position + Vector3.up * 1.7f; }
            else if (Night == 1 && Clock > 20f && Clock < 27f) say = Words.T("h_light");
            if (hintText.text != say) hintText.text = say;
            bool on = false; if (at.HasValue && rig != null) { var cam = rig.GetComponent<Camera>(); Vector3 sp = cam.WorldToScreenPoint(at.Value); if (sp.z > 0f) { on = true; RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)hud.transform, sp, null, out var lp); var size = ((RectTransform)hud.transform).rect.size; arrow.anchoredPosition = lp + size * 0.5f + Vector2.up * (46f + 16f * Mathf.Abs(Mathf.Sin(Time.time * 5f))); } }
            if (arrow.gameObject.activeSelf != on) arrow.gameObject.SetActive(on);
        }

        static Item NearestLog()
        {
            Item best = null; float d = 1e9f; var f = Campfire.Current.transform.position; foreach (var it in Item.All) if (it != null && it.id == "log") { float q = (it.transform.position - f).sqrMagnitude; if (q < d) { d = q; best = it; } }
            return best;
        }
    }
}
