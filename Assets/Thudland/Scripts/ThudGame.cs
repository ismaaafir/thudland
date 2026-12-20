// Thudland — bootstrap and flow for build 0.0.1: neutral age screen (first launch) → title → sandbox room.
// Ads (AdMob + UMP, test IDs) initialise only after the age screen; no ad is shown in this build.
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
        Canvas ui;
        GameObject ageLayer, titleLayer, hudLayer;
        Text hint;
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
            foreach (var rb in hero.GetComponentsInChildren<Rigidbody>(true))
                restPose.Add((rb.transform, rb.transform.localPosition, rb.transform.localRotation));
        }

        void Start()
        {
            ui = UiKit.MakeCanvas("UI", 10);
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
            var dim = UiKit.Rect("Dim", ageLayer.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
            UiKit.Label(t, "v" + version, UiKit.Ui, 30, new Color(1, 1, 1, 0.8f), new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 50), new Vector2(200, 50), TextAnchor.MiddleLeft);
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
            UiKit.Button(hudLayer.transform, "RESET", UiKit.Teal, new Vector2(1, 1), new Vector2(-170, -150), new Vector2(260, 132), ResetHero, 40);
            hint = UiKit.Label(hudLayer.transform, "Drag Thud. Swing. Let go!", UiKit.UiBlack, 54, UiKit.Cream, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 260), new Vector2(1000, 90), outline: 4f);
            grab.OnThrow = _ => { if (hint != null) { Destroy(hint.gameObject); hint = null; } };
        }

        void ResetHero()
        {
            hero.Freeze();
            foreach (var (tr, p, r) in restPose) { tr.localPosition = p; tr.localRotation = r; }
            PlaceHeroAtSpawn();
            hero.Release(Vector3.zero);
        }

        void PlaceHeroAtSpawn()
        {
            if (spawn == null) return;
            hero.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
        }

        void Update()
        {
            if (state == State.Title && hero.Frozen && hero.pelvis != null)
            {
                titleTime += Time.deltaTime;   // idle bob while posed on the title screen
                hero.transform.position = spawn.position + Vector3.up * (0.05f + 0.05f * Mathf.Sin(titleTime * 2.2f));
            }
        }

        void Stretch(Transform tr)
        {
            tr.SetParent(ui.transform, false);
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
#if THUD_ADS
            AdsService.Init(ageGroup);
#endif
#if THUD_IAP
            Store.Init();
#endif
        }
    }
}
