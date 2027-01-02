// Thudland — progression. XP comes from play (1 per second in the sandbox, +3 per throw, +2 per toy trick,
// +6 per disaster, +25 per goal). Locked things unlock in a fixed order: the first within ~25 s, then one every
// ~60–90 s for the first ten minutes. Any locked tile can also be unlocked right away with a rewarded video
// (opt-in, the player taps it). Everything is saved locally (offline). Open from the start: all props, three toys and
// one each of animals, cars and disasters (goat, go-kart, tornado), so every tab has something to play with.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public static class Progress
    {
        /// <summary>Unlock order (binding launch content). Maps use their map ids.</summary>
        public static readonly string[] Order =
        {
            "spring_glove", "bull", "farm", "confetti_cannon", "meteor_rain", "monster_truck", "balloon_slingshot", "beach_town",
            "ostrich", "black_hole", "plunger_launcher", "snow_town", "pillow_mace", "tsunami", "bubble_wand", "rocket_cart",
            "chicken_flail", "magnet_glove", "leaf_blower",
        };
        const string XpKey = "xp", UnlockedKey = "unlocked";
        static HashSet<string> unlocked;
        public static System.Action<string> OnUnlocked;

        public static float Xp { get => PlayerPrefs.GetFloat(XpKey, 0f); private set => PlayerPrefs.SetFloat(XpKey, value); }

        static HashSet<string> Set
        {
            get
            {
                if (unlocked == null) unlocked = new HashSet<string>(PlayerPrefs.GetString(UnlockedKey, "").Split(','));
                return unlocked;
            }
        }

        public static bool IsLocked(string id) => System.Array.IndexOf(Order, id) >= 0 && !Set.Contains(id);

        /// <summary>XP needed for the n-th unlock in the order (0-based): 19 (about 20 s), then +80 each for the first eight (a player who only watches gets one every 80 s, a busy one every ~60 s), then slowly more</summary>
        public static float Threshold(int n) { float t = 19f; for (int i = 1; i <= n; i++) t += (i == 1 ? 86f : 80f) + 9f * Mathf.Max(0, i - 8); return t; }

        public static Sprite Icon(string id)
        {
            var s = Resources.Load<Sprite>("Thumbs/" + id);          // not "??": Unity's missing objects are not C# null
            if (s == null) s = Resources.Load<Sprite>("MapThumbs/" + id);
            return s;
        }

        public static string NextLocked()
        {
            foreach (var id in Order) if (!Set.Contains(id)) return id;
            return null;
        }

        /// <summary>0..1 toward the next unlock, and the XP still needed.</summary>
        public static float Fraction(out float remaining)
        {
            int k = 0; foreach (var id in Order) if (Set.Contains(id)) k++;
            float lo = k == 0 ? 0f : Threshold(k - 1), hi = Threshold(k);
            remaining = Mathf.Max(0f, hi - Xp);
            return Mathf.Clamp01((Xp - lo) / Mathf.Max(1f, hi - lo));
        }

        const float MinGap = 60f; static float lastAt = -999f;      // however busy the play, new things come one at a time
        public static void AddXp(float amount)
        {
            if (NextLocked() == null) return;
            Xp += amount;
            int k = 0; foreach (var id in Order) if (Set.Contains(id)) k++;
            if (Xp >= Threshold(k) && Time.realtimeSinceStartup - lastAt >= MinGap) Unlock(NextLocked());
        }

        /// <summary>quiet: saved now, announced later with Announce (a video is still on the screen).</summary>
        public static void Announce(string id) => OnUnlocked?.Invoke(id);
        public static void Unlock(string id, bool quiet = false)
        {
            if (string.IsNullOrEmpty(id) || !IsLocked(id)) return;
            Set.Add(id); lastAt = Time.realtimeSinceStartup; Debug.Log($"[Thudland] unlock {id}");
            PlayerPrefs.SetString(UnlockedKey, string.Join(",", Set));
            PlayerPrefs.Save();
            if (!quiet) OnUnlocked?.Invoke(id);
        }

        public static string NameOf(string id)
        {
            var d = Catalog.Get(id);
            if (d != null) return d.name;
            int m = System.Array.IndexOf(MapManager.Ids, id);
            return m >= 0 ? MapManager.Titles[m] : id;
        }

        public static string KindOf(string id)
        {
            var d = Catalog.Get(id);
            if (d == null) return "NEW MAP";
            return d.cat switch { Cat.Toys => "NEW TOY", Cat.Animals => "NEW ANIMAL", Cat.Vehicles => "NEW CAR", Cat.Disasters => "NEW DISASTER", _ => "NEW PROP" };
        }

        /// <summary>The offer card for a locked thing: watch a video now, or keep playing.</summary>
        public static void ShowOffer(Transform canvas, string id, System.Action<string> toast, System.Action unlockedNow)
        {
            Fraction(out float rem); bool isNext = NextLocked() == id;
            Offer(canvas, NameOf(id), Icon(id), isNext ? $"Unlocks by itself in about {Mathf.CeilToInt(rem / 1.4f)} s of play" : "Unlocks later as you play",
                  "unlock_" + id, () => Unlock(id, true), () => { Announce(id); unlockedNow?.Invoke(); }, toast);
        }

        /// <summary>The card itself: picture, how it unlocks by playing, and the video choice.</summary>
        public static void Offer(Transform canvas, string title, Sprite spr, string how, string placement, System.Action reward, System.Action done, System.Action<string> toast)
        {
            var layer = new GameObject("UnlockOffer", typeof(RectTransform));
            var lt = (RectTransform)layer.transform; lt.SetParent(canvas, false);
            lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = lt.offsetMax = Vector2.zero;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>();
            dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.55f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Object.Destroy(layer));
            var card = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(820, 900));
            var ct = card.transform;
            UiKit.Label(ct, title.ToUpperInvariant(), UiKit.Display, 52, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(760, 90));
            if (spr != null)
            {
                var img = UiKit.Rect("Thumb", ct, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(380, 320)).gameObject.AddComponent<Image>();
                img.sprite = spr; img.preserveAspect = true; img.raycastTarget = false;
            }
            UiKit.Label(ct, how,
                        UiKit.Ui, 34, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -540), new Vector2(760, 60));
            VideoButton(ct, layer, "WATCH VIDEO", new Vector2(0, -660), new Vector2(620, 150), 44, placement, reward, done, toast);
            UiKit.Button(ct, "KEEP PLAYING", UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 1), new Vector2(0, -810), new Vector2(520, 120), () => Object.Destroy(layer), 34);
            Ads.I?.WarmRewarded("offer_" + placement);
        }

        /// <summary>The yellow video button of every offer: shows the video, or says LOADING for up to 10 s; the card closes when it starts or fails.</summary>
        public static Button VideoButton(Transform parent, GameObject layer, string label, Vector2 pos, Vector2 size, int font, string placement, System.Action reward, System.Action done, System.Action<string> toast, System.Action failed = null, bool keep = false)
        {
            Button b = null; bool busy = false;
            b = UiKit.Button(parent, label, UiKit.Yellow, new Vector2(0.5f, 1), pos, size, () =>
            {
                if (busy) return; busy = true;
                var word = b.GetComponentInChildren<Text>(); word.text = size.x < 400f ? "..." : "LOADING...";
                Ads.Watch(placement, () => { reward?.Invoke(); if (layer != null && !keep) Object.Destroy(layer); }, done, () =>
                {
                    toast?.Invoke("No video right now. Try again soon!"); if (keep) { if (layer != null) { busy = false; word.text = label; } } else if (layer != null) Object.Destroy(layer); failed?.Invoke();
                }, () => { if (layer == null) return; busy = false; word.text = label; }, () => layer != null);
            }, font);
            UiKit.AddIcon(b, "video", size.y * 0.58f);
            return b;
        }
    }

    /// <summary>Thin progress strip above the item tray: the next unlock's thumbnail and how close it is.</summary>
    public sealed class ProgressBar : MonoBehaviour
    {
        Image fill, thumb; Text label; string shownFor;

        public static ProgressBar Build(Transform hud)
        {
            var root = UiKit.Rect("ProgressBar", hud, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 446), new Vector2(760, 64));
            var pb = root.gameObject.AddComponent<ProgressBar>();
            var bg = root.gameObject.AddComponent<Image>(); bg.sprite = UiKit.Fill; bg.type = Image.Type.Sliced; bg.color = UiKit.Cream; bg.raycastTarget = false;
            var fr = UiKit.Rect("Fill", root, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, Vector2.zero);
            fr.pivot = new Vector2(0, 0.5f); fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(0, 1); fr.offsetMin = new Vector2(70, 8); fr.offsetMax = new Vector2(70, -8);
            pb.fill = fr.gameObject.AddComponent<Image>(); pb.fill.sprite = UiKit.Fill; pb.fill.type = Image.Type.Sliced; pb.fill.color = UiKit.Yellow; pb.fill.raycastTarget = false;
            var edge = UiKit.Rect("Edge", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>(); edge.sprite = UiKit.Ring; edge.type = Image.Type.Sliced; edge.color = UiKit.Navy; edge.raycastTarget = false;
            var tr = UiKit.Rect("Thumb", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 4), new Vector2(84, 84));
            pb.thumb = tr.gameObject.AddComponent<Image>(); pb.thumb.preserveAspect = true; pb.thumb.raycastTarget = false;
            pb.label = UiKit.Label(root, "", UiKit.UiBlack, 30, UiKit.Navy, Vector2.zero, Vector2.one, new Vector2(40, 0), Vector2.zero);
            pb.Update();      // picture and text are there from the first frame
            return pb;
        }

        void Update()
        {
            string next = Progress.NextLocked();
            if (next == null) { gameObject.SetActive(false); return; }
            float f = Progress.Fraction(out _);
            float width = ((RectTransform)transform).rect.width - 90f;
            fill.rectTransform.offsetMax = new Vector2(70 + Mathf.Max(48f, width * f), -8);
            if (shownFor != next)
            {
                shownFor = next;
                thumb.sprite = Progress.Icon(next);
                label.text = "NEXT: " + Progress.NameOf(next).ToUpperInvariant();
            }
        }
    }

    /// <summary>"NEW TOY!" card that pops in above Thud, in reach of the thumb, when something unlocks, with a TRY IT button.</summary>
    public static class UnlockCelebration
    {
        public static void Show(Transform canvas, string id, System.Action tryIt)
        {
            bool goal = GameObject.Find("GoalBanner") != null;      // during a goal the middle belongs to the target
            var root = UiKit.Rect("Unlocked_" + id, canvas, new Vector2(0.5f, goal ? 1f : 0f), new Vector2(0.5f, goal ? 1f : 0f), new Vector2(0, goal ? -312 : 1290), new Vector2(760, 252));
            var card = UiKit.Panel(root, UiKit.Yellow, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); card.raycastTarget = false;    // Thud can still be grabbed under it
            UiKit.Label(card.transform, Progress.KindOf(id) + "!", UiKit.Display, 38, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(110, -44), new Vector2(500, 60));
            UiKit.Label(card.transform, Progress.NameOf(id), UiKit.UiBlack, 38, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(110, -92), new Vector2(500, 54));
            var spr = Progress.Icon(id);
            if (spr != null)
            {
                var img = UiKit.Rect("Thumb", card.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(140, 6), new Vector2(190, 190)).gameObject.AddComponent<Image>();
                img.sprite = spr; img.preserveAspect = true; img.raycastTarget = false;
            }
            UiKit.Button(card.transform, "TRY IT", UiKit.Teal, new Vector2(0.5f, 0), new Vector2(110, 72), new Vector2(340, 116), () => { tryIt?.Invoke(); Object.Destroy(root.gameObject); }, 40);
            root.gameObject.AddComponent<CelebrationLife>();
            var cam = Camera.main;
            if (cam != null) Fx.Confetti(cam.transform.position + cam.transform.forward * 4f + Vector3.up * 1.5f, Vector3.up, 90);
            Fx.PlayUi("chime");
        }
    }

    sealed class CelebrationLife : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.unscaledDeltaTime;
            float s = t < 0.25f ? Mathf.SmoothStep(0.3f, 1.05f, t / 0.25f) : t < 0.35f ? Mathf.Lerp(1.05f, 1f, (t - 0.25f) / 0.1f) : 1f;
            transform.localScale = Vector3.one * (t > 4.2f ? Mathf.Max(0f, 1f - (t - 4.2f) / 0.3f) : s);
            if (t > 4.5f) Destroy(gameObject);
        }
    }
}
