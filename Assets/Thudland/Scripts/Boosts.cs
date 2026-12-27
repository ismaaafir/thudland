// Thudland — boosts: three minutes of moon gravity, super throws or a bouncy Thud. The first one is free, then each costs an
// opt-in video, so there is always something to earn, also when everything is unlocked. The clock starts when the video is closed.
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed class Boosts : MonoBehaviour
    {
        public sealed class Kind { public string id, name, how, icon; }
        public static readonly Kind[] All =
        {
            new Kind { id = "moon", name = "MOON GRAVITY", how = "Everything floats", icon = "night" },
            new Kind { id = "super", name = "SUPER THROW", how = "Throws fly much faster", icon = "boost" },
            new Kind { id = "bouncy", name = "BOUNCY THUD", how = "He bounces like a ball", icon = "bounce" },
        };
        public const float Seconds = 180f;
        static Kind now; static float left; static Boosts runner; static Vector3 gravity; static System.Action<string> say;
        static readonly System.Collections.Generic.Dictionary<Collider, PhysicsMaterial> plain = new System.Collections.Generic.Dictionary<Collider, PhysicsMaterial>();

        public static bool Active => now != null;
        public static float ThrowFactor => now != null && now.id == "super" ? 1.5f : 1f;
        public static string Clock => $"{(int)left / 60}:{(int)left % 60:00}";
        static bool FirstFree => PlayerPrefs.GetInt("boost_used", 0) == 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clean() { now = null; left = 0f; runner = null; plain.Clear(); }

        public static void Begin(Kind k)
        {
            End(false);
            if (runner == null) runner = new GameObject("Boosts").AddComponent<Boosts>();
            now = k; left = Seconds; PlayerPrefs.SetInt("boost_used", 1);
            if (k.id == "moon") { gravity = Physics.gravity; Physics.gravity = gravity * 0.32f; }
            if (k.id == "bouncy" && Targets.Hero != null)
            {
                var rubber = new PhysicsMaterial("Rubber") { bounciness = 0.82f, dynamicFriction = 0.3f, staticFriction = 0.3f, bounceCombine = PhysicsMaterialCombine.Maximum };
                foreach (var c in Targets.Hero.GetComponentsInChildren<Collider>()) { plain[c] = c.sharedMaterial; c.sharedMaterial = rubber; }
            }
            Debug.Log("[Thudland] boost " + k.id); Fx.PlayUi("chime"); say?.Invoke(k.name + "!");
        }

        static void End(bool tell)
        {
            if (now == null) return;
            if (now.id == "moon") Physics.gravity = gravity;
            foreach (var kv in plain) if (kv.Key != null) kv.Key.sharedMaterial = kv.Value;
            plain.Clear(); now = null; left = 0f;
            if (tell) { say?.Invoke("Boost over"); Debug.Log("[Thudland] boost over"); }
        }

        void Update() { if (now != null && (left -= Time.deltaTime) <= 0f) End(true); }
        void OnDestroy() => End(false);

        /// <summary>The BOOST card: three rows, each with its own button.</summary>
        public static void Show(Transform canvas, System.Action<string> toast)
        {
            say = toast; Fx.PlayUi("ui_tap");
            var layer = new GameObject("BoostCard", typeof(RectTransform));
            var lt = (RectTransform)layer.transform; lt.SetParent(canvas, false); lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = lt.offsetMax = Vector2.zero;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>();
            dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.55f); dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(layer));
            var ct = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(980, 1130)).transform;
            UiKit.Label(ct, "BOOST", UiKit.Display, 62, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -86), new Vector2(800, 90));
            bool free = FirstFree || Ads.NoAdsHere;
            UiKit.Label(ct, Active ? $"{now.name}: {Clock} left" : free ? "3 minutes each. This one is free!" : "3 minutes each, for one video", UiKit.Ui, 36, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(860, 60));
            for (int i = 0; i < All.Length; i++)
            {
                var k = All[i]; float y = -310f - i * 246f;
                var row = UiKit.Panel(ct, UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(900, 218)).transform;
                UiKit.Picture(row, UiKit.Icon(k.icon), new Vector2(0, 0.5f), new Vector2(104, 0), new Vector2(150, 150));
                UiKit.Label(row, k.name, UiKit.UiBlack, 40, UiKit.Navy, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(390, 34), new Vector2(390, 60), TextAnchor.MiddleLeft);
                UiKit.Label(row, k.how, UiKit.Ui, 32, UiKit.Navy, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(390, -30), new Vector2(390, 60), TextAnchor.MiddleLeft);
                if (free) UiKit.Button(row, "FREE", UiKit.Teal, new Vector2(1, 0.5f), new Vector2(-156, 0), new Vector2(270, 136), () => { Destroy(layer); Begin(k); }, 42).name = "Button_FREE_" + k.id;
                else Progress.VideoButton(row, layer, "GET", new Vector2(294, -109), new Vector2(270, 136), 42, "boost_" + k.id, null, () => Begin(k), toast).name = "Button_GET_" + k.id;
            }
            UiKit.Button(ct, "CLOSE", UiKit.Orange, new Vector2(0.5f, 0), new Vector2(0, 88), new Vector2(420, 120), () => Destroy(layer), 40);
            if (!free) Ads.I?.WarmRewarded("boost");
        }
    }

    /// <summary>Tells the owner of a card that it was closed, whoever closed it.</summary>
    public sealed class OnGone : MonoBehaviour { public System.Action then; bool quitting; void OnApplicationQuit() => quitting = true; void OnDestroy() { if (!quitting) then?.Invoke(); } }
}
