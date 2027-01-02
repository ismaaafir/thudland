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
        Goals goals; NightForest night;
        readonly List<string> waiting = new List<string>();      // unlocked during a night, announced after it
        bool reviewQueued; float playTick;
        Button timeButton, weatherButton, goalButton; bool goalOn;
        readonly List<(Transform t, Vector3 p, Quaternion r)> restPose = new List<(Transform, Vector3, Quaternion)>();
        (float, float, float, Vector3) sandboxView;

        const string AgeKey = "age_group";   // 0 = under 13, 1 = 13–17, 2 = 18+ (the age itself is not stored)

        void Awake()
        {
            Application.targetFrameRate = 60; gameObject.AddComponent<FramePace>();
            Time.fixedDeltaTime = 1f / 60f; Time.maximumDeltaTime = 0.06f;      // a heavy moment slows down for a blink instead of piling up physics steps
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
            Vector3 front = spawn != null ? spawn.forward : Vector3.forward;      // title: a close-up that sways round his front
            sandboxView = (rig.distance, rig.pitch, rig.yaw, rig.offset);
            rig.titleYaw = Mathf.Atan2(-front.x, -front.z) * Mathf.Rad2Deg; rig.distance = 4.6f; rig.pitch = 9f; rig.offset = new Vector3(0f, 0.62f, 0f);
            rig.titleMode = true;
#if THUD_LOOP
            if (LoopTest.Running) { new GameObject("LoopTest").AddComponent<LoopTest>(); ShowTitle(); return; }      // speed test: no age question, no ads
#endif
            int group = PlayerPrefs.GetInt(AgeKey, -1);
            if (group < 0) ShowAge(); else if (group == 0) ShowTooYoung(); else { Services.Start(group); ShowTitle(); }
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
                    else if (k == "OK") { if (digits.Length > 0) { int a = int.Parse(digits); int g = a < 13 ? 0 : a < 18 ? 1 : 2; PlayerPrefs.SetInt(AgeKey, g); PlayerPrefs.Save(); Destroy(ageLayer); if (g == 0) { ShowTooYoung(); return; } Services.Start(g); ShowTitle(); return; } }
                    else if (digits.Length < 2 && !(digits.Length == 0 && k == "0")) digits += k;
                    Refresh();
                }, k.Length > 1 ? 46 : 64);
                if (k == "OK") ok = b;
            }
            Refresh();
        }

        /// <summary>13+ game: under 13 nothing starts (no play, no ads, no SDK), and the answer is kept so the question can't be tried again.</summary>
        void ShowTooYoung()
        {
            state = State.Age;
            ageLayer = new GameObject("TooYoungLayer", typeof(RectTransform)); Stretch(ageLayer.transform);
            var dim = UiKit.Rect("Dim", ageLayer.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900));
            dim.gameObject.AddComponent<Image>().color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.55f);
            var card = UiKit.Panel(ageLayer.transform, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 620));
            UiKit.Label(card.transform, "See you later!", UiKit.UiBlack, 72, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(800, 110));
            UiKit.Label(card.transform, "Sorry, you can't play Thudland right now.", UiKit.UiBlack, 46, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(760, 150));
            UiKit.Button(card.transform, "CLOSE", UiKit.Yellow, new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(420, 150), Application.Quit, 54);
        }

        // ---------- title ----------
        void ShowTitle()
        {
            state = State.Title;
            titleLayer = new GameObject("TitleLayer", typeof(RectTransform)); Stretch(titleLayer.transform);
            var t = titleLayer.transform;
            UiKit.Picture(t, UiKit.Icon("wordmark"), new Vector2(0.5f, 1), new Vector2(0, -240), new Vector2(980, 143));
            UiKit.Label(t, "RAGDOLL SANDBOX 3D", UiKit.UiBlack, 60, UiKit.Cream, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -376), new Vector2(1000, 90), outline: 4f);
            UiKit.Button(t, "PLAY", UiKit.Yellow, new Vector2(0.5f, 0), new Vector2(0, 320), new Vector2(560, 190), StartSandbox, 84);
            NightButton(UiKit.Button(t, Words.T("title"), UiKit.Hex("#3A4E73"), new Vector2(0.5f, 0), new Vector2(0, 520), new Vector2(660, 148), StartNight, 46), 112f);
            UiKit.IconButton(t, "skins", "SKINS", UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 0), new Vector2(-400, 318), () => { Fx.PlayUi("ui_tap"); Skins.ShowPicker(uiRoot, hero, Toast); }, 162f);
            UiKit.IconButton(t, "menu", "MENU", UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 0), new Vector2(400, 318), ShowMenu, 162f);
            hero.Release(Vector3.zero); hero.Wave(3.5f);      // he stands by himself and says hello
            UiKit.Label(t, "v" + Application.version, UiKit.Ui, 30, new Color(1, 1, 1, 0.8f), new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 50), new Vector2(200, 50), TextAnchor.MiddleLeft);
        }

        /// <summary>The night's buttons: dark blue with cream words and the Grumpstump looking out.</summary>
        static void NightButton(Button b, float icon)
        {
            b.name = "Button_NIGHT FOREST"; Words.Fit(b); var t = b.GetComponentInChildren<Text>(); t.color = UiKit.Cream; UiKit.AddIcon(b, "stump", icon); t.rectTransform.offsetMin = new Vector2(icon + 34f, 0f); t.rectTransform.offsetMax = new Vector2(-26f, 4f);
            var i = (RectTransform)b.transform.Find("Face/Icon"); i.anchorMin = i.anchorMax = new Vector2(0f, 0.5f); i.anchoredPosition = new Vector2(icon * 0.5f + 20f, 6f);
        }

        /// <summary>NIGHT FOREST, from the title, the button column or the map picker: to the forest, then the night.</summary>
        void StartNight()
        {
            Fx.PlayUi("ui_tap"); bool fresh = state == State.Title; if (fresh) StartSandbox(); if (state != State.Sandbox || NightForest.Running) return;
            if (hint != null) { Destroy(hint.gameObject); hint = null; }
            if (maps.Current == null || maps.Current.id != NightForest.Map) { if (fresh) { maps.Load(NightForest.Map); ResetHero(); SkyButtons(); } else SwitchMap(NightForest.Map); }
            goals.Stop(false); rig.yaw = sandboxView.Item3; StartCoroutine(OpenNight());
        }
        System.Collections.IEnumerator OpenNight() { yield return null; yield return null; night.Open(); }      // after the map has put out its things

        void StartSandbox()
        {
            if (state != State.Title) return;
            state = State.Sandbox;
            Destroy(titleLayer);
            if (GetComponent<AutoQuality>() == null) gameObject.AddComponent<AutoQuality>();
            rig.titleMode = false; (rig.distance, rig.pitch, rig.yaw, rig.offset) = sandboxView;
            grab.enabled = true;
            hero.Release(new Vector3(0, 1.5f, 0));
            hudLayer = new GameObject("HudLayer", typeof(RectTransform)); Stretch(hudLayer.transform);
            var h = hudLayer.transform;
            // picture buttons in two short columns just above the tray, where the thumbs already are; the middle and the top belong to Thud
            Button Hud(int side, int row, string icon, string label, Color c, System.Action a)
            { var b = UiKit.IconButton(h, icon, label, c, new Vector2(side < 0 ? 0f : 1f, 0), new Vector2(side < 0 ? 88f : -88f, 566f + row * 166f), a, 138f); b.gameObject.AddComponent<HudButton>(); return b; }
            goalButton = Hud(-1, 0, "goal", "GOAL", UiKit.Hex("#FFFFFF"), () => { Fx.PlayUi("ui_tap"); if (NightForest.Running) night.Stop(true); else if (goals.HasBanner) goals.Stop(true); else goals.StartNext(); });      // the same button ends a goal
            Hud(-1, 1, "map", "MAP", UiKit.Hex("#FFFFFF"), ShowMaps);
            Hud(-1, 2, "clear_all", "CLEAR", UiKit.Orange, ClearScene);
            Hud(-1, 3, "menu", "MENU", UiKit.Yellow, ShowMenu);
            var nb = Hud(-1, 4, "stump", Words.T("short"), UiKit.Hex("#3A4E73"), StartNight); nb.name = "Button_NIGHT"; var nw = nb.GetComponentInChildren<Text>(); nw.color = UiKit.Cream; nw.font = Words.Ui;
            Hud(1, 0, "reset", "RESET", UiKit.Teal, ResetHero);
            bar = ItemBar.Build(h, rig.GetComponent<Camera>());
            bar.canvas = uiRoot; bar.toast = Toast;
            ProgressBar.Build(h);
            if (!TryGetComponent(out goals)) goals = gameObject.AddComponent<Goals>();
            goals.canvas = uiRoot; goals.toast = Toast;
            if (!TryGetComponent(out night)) night = gameObject.AddComponent<NightForest>();
            night.canvas = uiRoot; night.toast = Toast; night.rig = rig; night.resetHero = ResetHero; night.skyChanged = SkyButtons; night.ended = free => { SkyButtons(); if (free && waiting.Count > 0) { var ids = waiting.ToArray(); waiting.Clear(); OnUnlocked(ids[ids.Length - 1]); } };
            Progress.OnUnlocked = OnUnlocked;
            boostButton = Hud(1, 3, "boost", "BOOST", UiKit.Yellow, () => Boosts.Show(uiRoot, Toast));
            firstVideoAt = Time.time + 40f;      // the first video is asked for after 40 s, or when an offer opens
            timeButton = Hud(1, 1, "day", "DAY", UiKit.Hex("#FFFFFF"), () => { if (maps == null) return; if (NightForest.Running) { Toast(Words.T("until6")); return; } maps.CycleTime(); SkyButtons(); Fx.PlayUi("ui_tap"); });
            weatherButton = Hud(1, 2, "clear", "SUNNY", UiKit.Hex("#FFFFFF"), () => { if (maps == null) return; maps.CycleWeather(); SkyButtons(); Fx.PlayUi("ui_tap"); });
            SkyButtons();
            var drive = gameObject.GetComponent<DriveMode>();
            if (drive == null) drive = gameObject.AddComponent<DriveMode>();
            drive.hero = hero; drive.rig = rig; drive.grab = grab; drive.hud = hudLayer; drive.canvas = uiRoot;
            drive.restPose = () => restPose; drive.toast = Toast;
            hint = UiKit.Label(h, "Drag Thud. Swing. Let go!", UiKit.UiBlack, 54, UiKit.Cream, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 548), new Vector2(760, 90), outline: 4f);
            toastPill = UiKit.Rect("Toast", uiRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(600, 104));
            var pill = toastPill.gameObject.AddComponent<Image>(); pill.sprite = UiKit.Fill; pill.type = Image.Type.Sliced; pill.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 1f); pill.raycastTarget = false;
            toast = UiKit.Label(toastPill, "", UiKit.UiBlack, 54, UiKit.Cream, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-40, 0)); toast.horizontalOverflow = HorizontalWrapMode.Overflow;
            toastPill.gameObject.SetActive(false);
            grab.OnThrow = _ => { Progress.AddXp(3f); if (hint != null) { Destroy(hint.gameObject); hint = null; } };
            bar.OnSpawned = d =>
            {
                if (hint != null) hint.text = d.cat == Cat.Props ? "Drag it anywhere" : d.cat == Cat.Disasters ? "" : "Tap it to use it!";
                if (d.cat == Cat.Disasters) Toast(d.name.ToUpperInvariant() + "!");
            };
        }

        /// <summary>CLEAR empties the map at once and offers UNDO for a few seconds, so a slip of the thumb costs nothing.</summary>
        const int UndoSlot = 9; GameObject undo;
        void ClearScene()
        {
            int kept = SceneStore.Save(UndoSlot);
            Item.ClearAll(); Fx.PlayUi("pop");
            if (undo != null) Destroy(undo);
            if (kept <= 0) { Toast("Cleared"); return; }
            if (hint != null) hint.text = "";      // UNDO takes its place, below his feet
            var b = UiKit.Button(hudLayer.transform, "UNDO", UiKit.Yellow, new Vector2(0.5f, 0), new Vector2(0, 528), new Vector2(340, 120), () => { SceneStore.Load(UndoSlot); Fx.PlayUi("spawn"); Destroy(undo); }, 48);
            undo = b.gameObject; Destroy(undo, 6f); Toast("Cleared");
        }

        /// <summary>The time and weather buttons show what is on now.</summary>
        void SkyButtons()
        {
            void Set(Button b, string icon, string word) { if (b == null) return; b.transform.Find("Face/Icon").GetComponent<Image>().sprite = UiKit.Icon(icon); b.GetComponentInChildren<Text>().text = word; }
            if (maps == null) return;
            Set(timeButton, maps.TimeOfDay, maps.TimeOfDay.ToUpperInvariant()); Set(weatherButton, maps.Weather, MapManager.WeatherLabel(maps.Weather));
        }

        /// <summary>Map picker: the night forest across the top, four maps below it.</summary>
        void ShowMaps()
        {
            Fx.PlayUi("ui_tap");
            var layer = new GameObject("MapPicker", typeof(RectTransform)); Stretch(layer.transform);
            var lt = layer.transform;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>();
            dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.6f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(layer));
            var card = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(980, 1440));
            UiKit.Label(card.transform, "PICK A MAP", UiKit.Display, 58, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(900, 100));
            for (int i = 0; i < MapManager.Ids.Length; i++)
            {
                string id = MapManager.Ids[i]; bool wide = id == NightForest.Map; int col = i % 2, row = i / 2;      // the forest lies across the top, the other four below it
                var pos = wide ? new Vector2(0, -302) : new Vector2(-232 + col * 464, -692 - row * 450);
                bool current = maps != null && maps.Current != null && maps.Current.id == id;
                var tile = UiKit.Rect("Map_" + id, card.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, wide ? new Vector2(894, 300) : new Vector2(430, 410));
                var face = UiKit.Panel(tile, current ? UiKit.Yellow : UiKit.Hex(wide ? "#3A4E73" : "#FFFFFF"), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var spr = Resources.Load<Sprite>("MapThumbs/" + id);
                if (spr != null)
                {
                    var img = UiKit.Rect("Thumb", face.transform, new Vector2(wide ? 0f : 0.5f, 1), new Vector2(wide ? 0f : 0.5f, 1), new Vector2(wide ? 208 : 0, -150), new Vector2(390, 278)).gameObject.AddComponent<Image>();
                    img.sprite = spr; img.preserveAspect = true; img.raycastTarget = false;
                }
                if (wide)
                {
                    Words.Shrink(UiKit.Label(face.transform, Words.T("title"), Words.Display, 46, current ? UiKit.Navy : UiKit.Cream, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-240, 78), new Vector2(440, 110)));
                    Words.Fit(UiKit.Button(face.transform, Words.T("night", NightForest.Best + 1), UiKit.Orange, new Vector2(1, 0.5f), new Vector2(-240, -58), new Vector2(400, 132), () => { Destroy(layer); StartNight(); }, 42)).name = "Button_MAP_NIGHT";
                }
                else UiKit.Label(face.transform, MapManager.Titles[i].ToUpperInvariant(), UiKit.Display, 34, UiKit.Navy, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 52), new Vector2(-20, 70));
                bool locked = Progress.IsLocked(id);
                if (locked)
                {
                    var shade = UiKit.Rect("Locked", face.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
                    shade.sprite = UiKit.Fill; shade.type = Image.Type.Sliced; shade.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.32f); shade.raycastTarget = false;
                    UiKit.Picture(face.transform, UiKit.Icon("lock"), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(120, 120));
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

        /// <summary>Map change = an interstitial point, like the end of a goal (≥ 3 min into the session, ≥ 90 s after any full-screen ad).</summary>
        void SwitchMap(string id)
        {
            if (maps == null) return;
            if (maps.Current != null && maps.Current.id != id && Ads.I != null) { Ads.I.Rules.OnBreak(); Ads.I.TryInterstitial("map_change"); PlayerPrefs.SetInt("map_changes", PlayerPrefs.GetInt("map_changes", 0) + 1); }
            goals?.Stop(false); night?.Stop(false);
            maps.Load(id);
            ResetHero(); rig.yaw = sandboxView.Item3; rig.pitch = sandboxView.Item2;      // every map opens on its best side
            SkyButtons();
            Toast(MapManager.Titles[System.Array.IndexOf(MapManager.Ids, id)].ToUpperInvariant());
            Fx.PlayUi("chime");
        }

        void OnUnlocked(string id)
        {
            bar?.Refresh();
            if (NightForest.Running) { waiting.Add(id); return; }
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
            yield return new WaitForSeconds(7f); while (NightForest.Running) yield return new WaitForSeconds(2f);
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
            toastPill.anchoredPosition = new Vector2(0, goals != null && goals.HasBanner && FindFirstObjectByType<CelebrationLife>() != null ? -512 : -300);      // clear of the goal line and the unlock card
            toastPill.sizeDelta = new Vector2(Mathf.Min(1020f, toast.preferredWidth + 104f), 124f);
            toastPill.gameObject.SetActive(msg.Length > 0); toastPill.SetAsLastSibling();
        }

        void ResetHero()
        {
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            hero.ResetTo(restPose, SpawnPoint, spawn != null ? spawn.rotation : Quaternion.identity);
        }

        /// <summary>In the forest the campfire has the middle of the map: Thud starts beside it.</summary>
        Vector3 SpawnPoint => maps != null && maps.Current != null && maps.Current.campfire && maps.Current.spawn != null ? maps.Current.spawn.position : spawn != null ? spawn.position : Vector3.zero;

        void PlaceHeroAtSpawn()
        {
            if (spawn == null) return;
            hero.ResetTo(restPose, SpawnPoint, spawn.rotation); hero.Freeze();      // physics and picture move together, or he would fall over when he is let go
        }

        /// <summary>Safety net: whatever still gets out of the map (or under it) is put back inside within half a second.</summary>
        float nextNet, nextWarm, firstVideoAt = float.MaxValue; Button boostButton; string boostText = "BOOST";
        static bool Outside(Vector3 p)
        {
            var a = Targets.Area; const float m = 1.3f;
            return !(p.x > a.min.x - m && p.x < a.max.x + m && p.z > a.min.z - m && p.z < a.max.z + m && p.y > -0.8f && p.y < 16f);      // written so that NaN counts as outside
        }

        /// <summary>Moves a thing made of one or many jointed bodies as one piece, and stops it.</summary>
        public static void Shift(GameObject go, Vector3 by)
        {
            var all = go.GetComponentsInChildren<Rigidbody>(); var to = new Vector3[all.Length];
            for (int i = 0; i < all.Length; i++) to[i] = all[i].position + by;      // read first: moving a parent moves its children
            for (int i = 0; i < all.Length; i++)
            {
                all[i].transform.position = to[i]; all[i].position = to[i];
                if (!all[i].isKinematic) { all[i].linearVelocity = Vector3.zero; all[i].angularVelocity = Vector3.zero; }
            }
        }

        void BringBack()
        {
            if (hero != null && hero.pelvis != null && !hero.Frozen && Outside(hero.pelvis.position)) { ResetHero(); Toast("Thud is back!"); Debug.Log("[Thudland] brought Thud back into the map"); }
            for (int i = Item.All.Count - 1; i >= 0; i--)
            {
                var it = Item.All[i]; var main = it != null ? it.PoseRoot.GetComponent<Rigidbody>() : null;
                if (main == null || main.isKinematic || !Outside(main.position)) continue;
                Vector3 p = main.position, to = float.IsNaN(p.x + p.y + p.z) ? Vector3.zero : Targets.Clamp(p); to.y = 1.6f;
                if (float.IsNaN(p.x + p.y + p.z)) { Destroy(it.gameObject); continue; }
                Shift(it.gameObject, to - p);
            }
        }

        void Update()
        {
            if (state == State.Sandbox && Time.time > nextNet) { nextNet = Time.time + 0.4f; BringBack(); if (Time.time > nextWarm) { nextWarm = Time.time + 12f; if (goals.Running || PlayerPrefs.GetInt("map_changes", 0) > 0 || !Progress.IsLocked("farm")) Ads.I?.WarmInterstitialIfSoon(); if (Time.time > firstVideoAt) { firstVideoAt = float.MaxValue; Ads.I?.WarmRewarded("sandbox"); } } }
            if (boostButton != null) { string b = Boosts.Active ? Boosts.Clock : "BOOST"; if (b != boostText) { boostText = b; boostButton.GetComponentInChildren<Text>().text = b; } }
            if (toast != null && toast.text.Length > 0 && Time.time > toastUntil) { toast.text = ""; toastPill.gameObject.SetActive(false); }
            if (state == State.Sandbox) Progress.AddXp(Time.deltaTime);
            if (goalButton != null && goals != null && (goals.HasBanner || NightForest.Running) != goalOn) { goalOn = goals.HasBanner || NightForest.Running; goalButton.GetComponentInChildren<Text>().text = goalOn ? "STOP" : "GOAL"; }
            if (state == State.Sandbox && (playTick += Time.deltaTime) > 10f) { PlayerPrefs.SetFloat("play_seconds", PlayerPrefs.GetFloat("play_seconds", 0f) + playTick); playTick = 0f; }
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        /// <summary>Android back: closes the top card, then leaves the car, then opens the menu; on the title it leaves the game.</summary>
        void Back()
        {
            for (int i = uiRoot.childCount - 1; i >= 0; i--)
            {
                var c = uiRoot.GetChild(i);
                if (c.gameObject != ageLayer && c.gameObject.activeSelf && c.Find("Dim") != null) { Fx.PlayUi("ui_tap"); Destroy(c.gameObject); return; }
            }
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            else if (state == State.Sandbox) ShowMenu();
            else Application.Quit();
        }

        void OnApplicationFocus(bool on) { if (on) Immersive.Apply(); }

        void Stretch(Transform tr)
        {
            tr.SetParent(uiRoot, false);
            var rt = (RectTransform)tr; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Marks the round picture buttons beside the tray.</summary>
    public sealed class HudButton : MonoBehaviour { }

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
