// Thudland — bootstrap and flow: neutral age screen (first launch) → title → sandbox room with the item bar
// (spawn toys, animals, cars, props), save/load slots, clear and reset.
// Ads (AdMob + UMP) initialise only after the age screen; no ad is shown before the ad milestone.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed class ThudGame : MonoBehaviour
    {
        public RagdollBody hero;
        public CameraRig rig;
        public GrabThrow grab;
        public Transform spawn;
        public string version = "0.0.1";

        enum State { Age, Title, Sandbox }
        State state;
        Canvas ui; RectTransform uiRoot;
        GameObject ageLayer, titleLayer, hudLayer;
        Text hint, toast; RectTransform toastPill;
        float toastUntil;
        ItemBar bar;
        MapManager maps;
        Goals goals;
        bool reviewQueued; float playTick;
        Text timeLabel, weatherLabel;
        readonly List<(Transform t, Vector3 p, Quaternion r)> restPose = new List<(Transform, Vector3, Quaternion)>();
        float titleTime;

        const string AgeKey = "age_group";   // 0 = under 13, 1 = 13–17, 2 = 18+ (the age itself is not stored)

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60f;
            Physics.defaultSolverIterations = 12;
            Physics.defaultSolverVelocityIterations = 4;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Targets.Hero = hero;
            PlayerPrefs.SetInt("sessions", PlayerPrefs.GetInt("sessions", 0) + 1);
            foreach (var rb in hero.GetComponentsInChildren<Rigidbody>(true))
                restPose.Add((rb.transform, rb.transform.localPosition, rb.transform.localRotation));
        }

        void Start()
        {
            ui = UiKit.MakeCanvas("UI", 10); uiRoot = UiKit.SafeRoot(ui); Immersive.Apply();
            maps = GetComponent<MapManager>();
            if (maps != null) maps.Load(MapManager.Saved);
            Skins.Apply(hero, Skins.Current);
            Settings.OpenSkins = () => Skins.ShowPicker(uiRoot, hero, Toast);
            hero.Freeze();
            PlaceHeroAtSpawn();
            grab.enabled = false;
            rig.titleMode = true;
            int group = PlayerPrefs.GetInt(AgeKey, -1);
            if (group < 0) ShowAge(); else { Services.Start(group); ShowTitle(); }
        }

        // ---------- age screen (neutral: no default, no hint which answer unlocks what) ----------
        void ShowAge()
        {
            state = State.Age;
            ageLayer = new GameObject("AgeLayer", typeof(RectTransform)); Stretch(ageLayer.transform);
            var dim = UiKit.Rect("Dim", ageLayer.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900));
            dim.gameObject.AddComponent<Image>().color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.55f);
            var card = UiKit.Panel(ageLayer.transform, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(860, 1240));
            var ct = card.transform;
            UiKit.Label(ct, "How old are you?", UiKit.UiBlack, 66, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(760, 100));
            var shown = UiKit.Label(ct, "–", UiKit.Display, 120, UiKit.Orange, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(500, 160), outline: 4f);
            string digits = "";
            Button ok = null;
            void Refresh() { shown.text = digits.Length == 0 ? "–" : digits; if (ok != null) ok.interactable = digits.Length > 0; }
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "DEL", "0", "OK" };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                int col = i % 3, row = i / 3;
                var pos = new Vector2(-250 + col * 250, -440 - row * 190);
                Color c = k == "OK" ? UiKit.Yellow : k == "DEL" ? UiKit.Teal : UiKit.Hex("#FFFFFF");
                var b = UiKit.Button(ct, k, c, new Vector2(0.5f, 1), pos, new Vector2(220, 160), () =>
                {
                    if (k == "DEL") { if (digits.Length > 0) digits = digits.Substring(0, digits.Length - 1); }
                    else if (k == "OK") { if (digits.Length > 0) { int a = int.Parse(digits); int g = a < 13 ? 0 : a < 18 ? 1 : 2; PlayerPrefs.SetInt(AgeKey, g); PlayerPrefs.Save(); Destroy(ageLayer); Services.Start(g); ShowTitle(); return; } }
                    else if (digits.Length < 2 && !(digits.Length == 0 && k == "0")) digits += k;
                    Refresh();
                }, k.Length > 1 ? 46 : 64);
                if (k == "OK") ok = b;
            }
            Refresh();
        }

        // ---------- title ----------
        void ShowTitle()
        {
            state = State.Title; titleTime = 0f;
            titleLayer = new GameObject("TitleLayer", typeof(RectTransform)); Stretch(titleLayer.transform);
            var t = titleLayer.transform;
            UiKit.Label(t, "THUDLAND", UiKit.Display, 124, UiKit.Orange, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(1040, 220), outline: 7f);
            UiKit.Label(t, "RAGDOLL SANDBOX", UiKit.UiBlack, 58, UiKit.Cream, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -400), new Vector2(1000, 90), outline: 4f);
            UiKit.Button(t, "PLAY", UiKit.Yellow, new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(620, 180), StartSandbox, 78);
            UiKit.Label(t, "v" + Application.version, UiKit.Ui, 30, new Color(1, 1, 1, 0.8f), new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 50), new Vector2(200, 50), TextAnchor.MiddleLeft);
        }

        void StartSandbox()
        {
            if (state != State.Title) return;
            state = State.Sandbox;
            Destroy(titleLayer);
            rig.titleMode = false;
            grab.enabled = true;
            hero.Release(new Vector3(0, 1.5f, 0));
            hudLayer = new GameObject("HudLayer", typeof(RectTransform)); Stretch(hudLayer.transform);
            var h = hudLayer.transform;
            UiKit.Button(h, "RESET", UiKit.Teal, new Vector2(1, 1), new Vector2(-170, -150), new Vector2(260, 132), ResetHero, 40);
            UiKit.Button(h, "CLEAR", UiKit.Orange, new Vector2(1, 1), new Vector2(-170, -310), new Vector2(260, 132), () => { Item.ClearAll(); Fx.PlayUi("pop"); Toast("Cleared"); }, 40);
            UiKit.Button(h, "MENU", UiKit.Yellow, new Vector2(0, 1), new Vector2(170, -150), new Vector2(260, 132), ShowMenu, 40);
            UiKit.Button(h, "GOAL", UiKit.Yellow, new Vector2(0, 1), new Vector2(170, -310), new Vector2(260, 132), () => { Fx.PlayUi("ui_tap"); goals.StartNext(); }, 40);
            bar = ItemBar.Build(h, rig.GetComponent<Camera>());
            bar.canvas = uiRoot; bar.toast = Toast;
            ProgressBar.Build(h);
            if (!TryGetComponent(out goals)) goals = gameObject.AddComponent<Goals>();
            goals.canvas = uiRoot; goals.toast = Toast;
            Progress.OnUnlocked = OnUnlocked;
            Ads.I?.WarmRewarded("sandbox");      // locked tiles with a video offer are visible from the first second
            UiKit.Button(h, "MAP", UiKit.Teal, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(300, 132), ShowMaps, 44);
            var tb = UiKit.Button(h, Upper(maps != null ? maps.TimeOfDay : "day"), UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 1), new Vector2(-112, -310), new Vector2(204, 112), () =>
                { if (maps == null) return; timeLabel.text = Upper(maps.CycleTime()); Fx.PlayUi("ui_tap"); }, 30);
            timeLabel = tb.GetComponentInChildren<Text>();
            var wb = UiKit.Button(h, MapManager.WeatherLabel(maps != null ? maps.Weather : "clear"), UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 1), new Vector2(112, -310), new Vector2(204, 112), () =>
                { if (maps == null) return; weatherLabel.text = MapManager.WeatherLabel(maps.CycleWeather()); Fx.PlayUi("ui_tap"); }, 30);
            weatherLabel = wb.GetComponentInChildren<Text>();
            var drive = gameObject.GetComponent<DriveMode>();
            if (drive == null) drive = gameObject.AddComponent<DriveMode>();
            drive.hero = hero; drive.rig = rig; drive.grab = grab; drive.hud = hudLayer; drive.canvas = uiRoot;
            drive.restPose = () => restPose; drive.toast = Toast;
            hint = UiKit.Label(h, "Drag Thud. Swing. Let go!", UiKit.UiBlack, 54, UiKit.Cream, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 520), new Vector2(1000, 90), outline: 4f);
            toastPill = UiKit.Rect("Toast", uiRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -478), new Vector2(600, 104));
            var pill = toastPill.gameObject.AddComponent<Image>(); pill.sprite = UiKit.Fill; pill.type = Image.Type.Sliced; pill.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.92f); pill.raycastTarget = false;
            toast = UiKit.Label(toastPill, "", UiKit.UiBlack, 54, UiKit.Cream, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-40, 0)); toast.horizontalOverflow = HorizontalWrapMode.Overflow;
            toastPill.gameObject.SetActive(false);
            grab.OnThrow = _ => { Progress.AddXp(3f); if (hint != null) { Destroy(hint.gameObject); hint = null; } };
            bar.OnSpawned = d =>
            {
                if (hint != null) hint.text = d.cat == Cat.Props ? "Drag it anywhere" : d.cat == Cat.Disasters ? "" : "Tap it to use it!";
                if (d.cat == Cat.Disasters) Toast(d.name.ToUpperInvariant() + "!");
            };
        }

        static string Upper(string s) => s.ToUpperInvariant();

        /// <summary>Map picker: four cards with a render of each map.</summary>
        void ShowMaps()
        {
            Fx.PlayUi("ui_tap");
            var layer = new GameObject("MapPicker", typeof(RectTransform)); Stretch(layer.transform);
            var lt = layer.transform;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>();
            dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.6f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(layer));
            var card = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(980, 1120));
            UiKit.Label(card.transform, "PICK A MAP", UiKit.Display, 58, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(900, 100));
            for (int i = 0; i < MapManager.Ids.Length; i++)
            {
                string id = MapManager.Ids[i]; int col = i % 2, row = i / 2;
                var pos = new Vector2(-232 + col * 464, -380 - row * 450);
                bool current = maps != null && maps.Current != null && maps.Current.id == id;
                var tile = UiKit.Rect("Map_" + id, card.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, new Vector2(430, 410));
                var face = UiKit.Panel(tile, current ? UiKit.Yellow : UiKit.Hex("#FFFFFF"), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var spr = Resources.Load<Sprite>("MapThumbs/" + id);
                if (spr != null)
                {
                    var img = UiKit.Rect("Thumb", face.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(390, 278)).gameObject.AddComponent<Image>();
                    img.sprite = spr; img.preserveAspect = true; img.raycastTarget = false;
                }
                UiKit.Label(face.transform, MapManager.Titles[i].ToUpperInvariant(), UiKit.Display, 34, UiKit.Navy, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 52), new Vector2(-20, 70));
                bool locked = Progress.IsLocked(id);
                if (locked)
                {
                    var shade = UiKit.Rect("Locked", face.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
                    shade.sprite = UiKit.Fill; shade.type = Image.Type.Sliced; shade.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.5f); shade.raycastTarget = false;
                    var pill = UiKit.Panel(face.transform, UiKit.Yellow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(150, 80));
                    UiKit.Label(pill.transform, "AD", UiKit.Display, 40, UiKit.Navy, Vector2.zero, Vector2.one, new Vector2(0, 2), Vector2.zero);
                }
                var b = tile.gameObject.AddComponent<Button>(); b.targetGraphic = face; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    Destroy(layer);
                    if (maps == null) return;
                    if (Progress.IsLocked(id)) { Progress.ShowOffer(uiRoot, id, Toast, () => SwitchMap(id)); return; }
                    SwitchMap(id);
                });
            }
            Ads.I?.WarmInterstitialIfSoon();
        }

        /// <summary>Map change = the only interstitial point (≥ 3 min into the session, ≥ 90 s after any full-screen ad).</summary>
        void SwitchMap(string id)
        {
            if (maps == null) return;
            if (maps.Current != null && maps.Current.id != id && Ads.I != null) { Ads.I.Rules.OnMapChanged(); Ads.I.TryInterstitial("map_change"); }
            goals?.Stop(false);
            maps.Load(id);
            ResetHero();
            if (timeLabel != null) timeLabel.text = Upper(maps.TimeOfDay);
            if (weatherLabel != null) weatherLabel.text = MapManager.WeatherLabel(maps.Weather);
            Toast(MapManager.Titles[System.Array.IndexOf(MapManager.Ids, id)].ToUpperInvariant());
            Fx.PlayUi("chime");
        }

        void OnUnlocked(string id)
        {
            bar?.Refresh();
            UnlockCelebration.Show(uiRoot, id, () =>
            {
                if (System.Array.IndexOf(MapManager.Ids, id) >= 0) SwitchMap(id);
                else { var d = Catalog.Get(id); if (d != null) bar.Spawn(d); }
            });
            // in-app review ask: once, from the 3rd session and ten minutes of real play, after a good moment, never right after a full-screen ad
            if (!reviewQueued && PlayerPrefs.GetInt("sessions", 0) >= 3 && PlayerPrefs.GetFloat("play_seconds", 0f) >= 600f && PlayerPrefs.GetInt("review_asked", 0) == 0 && (Ads.I == null || Ads.I.Rules.ReviewAllowed()))
            { reviewQueued = true; StartCoroutine(AskReviewLater()); }
        }

        System.Collections.IEnumerator AskReviewLater()
        {
            yield return new WaitForSeconds(7f);
            PlayerPrefs.SetInt("review_asked", 1); PlayerPrefs.Save();
            Settings.AskReview(uiRoot);
        }

        void ShowMenu()
        {
            Fx.PlayUi("ui_tap");
            Settings.Show(uiRoot, Toast);
        }

        void Toast(string msg)
        {
            if (toast == null) return;
            toast.text = msg; toastUntil = Time.time + 1.8f;
            toastPill.anchoredPosition = new Vector2(0, DriveMode.Active ? -308 : -478);   // no HUD rows while driving
            toastPill.sizeDelta = new Vector2(Mathf.Min(1020f, toast.preferredWidth + 104f), 124f);
            toastPill.gameObject.SetActive(msg.Length > 0); toastPill.SetAsLastSibling();
        }

        void ResetHero()
        {
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            hero.ResetTo(restPose, spawn != null ? spawn.position : Vector3.zero, spawn != null ? spawn.rotation : Quaternion.identity);
        }

        void PlaceHeroAtSpawn()
        {
            if (spawn == null) return;
            hero.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
        }

        void Update()
        {
            if (toast != null && toast.text.Length > 0 && Time.time > toastUntil) { toast.text = ""; toastPill.gameObject.SetActive(false); }
            if (state == State.Sandbox) Progress.AddXp(Time.deltaTime);
            if (state == State.Sandbox && (playTick += Time.deltaTime) > 10f) { PlayerPrefs.SetFloat("play_seconds", PlayerPrefs.GetFloat("play_seconds", 0f) + playTick); playTick = 0f; }
            if (state == State.Title && hero.Frozen && hero.pelvis != null)
            {
                titleTime += Time.deltaTime;   // idle bob while posed on the title screen
                hero.transform.position = spawn.position + Vector3.up * (0.05f + 0.05f * Mathf.Sin(titleTime * 2.2f));
            }
        }

        void OnApplicationFocus(bool on) { if (on) Immersive.Apply(); }

        void Stretch(Transform tr)
        {
            tr.SetParent(uiRoot, false);
            var rt = (RectTransform)tr; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>SDKs that start after the age screen. Ads/IAP code compiles only in CI release builds
    /// (THUD_ADS / THUD_IAP defines; the packages are injected there), so local builds stay SDK-free.</summary>
    public static class Services
    {
        public static int AgeGroup { get; private set; } = -1;   // 0 = under 13, 1 = 13–17, 2 = 18+
        public static bool Child => AgeGroup == 0;
        public static void Start(int ageGroup)
        {
            AgeGroup = ageGroup;
            Ads.Begin(ageGroup);
#if THUD_IAP
            Store.Init();
#endif
        }
    }
}
