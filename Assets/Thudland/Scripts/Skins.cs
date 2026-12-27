// Thudland — hero skins: a hat (child of Thud's Head) plus shorts and boots colours. 6 are free; 12 unlock with
// goal stars (★2, ★4, ... ★24) or right away with an opt-in rewarded video. Choice and unlocks are saved locally.
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public static class Skins
    {
        public sealed class Skin { public string name, hat, shorts, boots; }
        public static readonly Skin[] All =
        {
            S("Classic", "", "#22B8E0", "#1B2A4A"), S("Party", "hat_party", "#FFD23F", "#1B2A4A"), S("Sporty", "hat_cap", "#22B8E0", "#1B2A4A"),
            S("Cozy", "hat_beanie", "#FF7A1A", "#3A4E73"), S("Chef", "hat_chef", "#FFF4E2", "#1B2A4A"), S("Cowboy", "hat_cowboy", "#B9835A", "#8A5E40"),
            S("Royal", "hat_crown", "#FFD23F", "#F2B620"), S("Viking", "hat_viking", "#3A4E73", "#8A5E40"), S("Whirly", "hat_propeller", "#22B8E0", "#FF7A1A"),
            S("Fancy", "hat_tophat", "#1B2A4A", "#1B2A4A"), S("Golden Party", "hat_party", "#F2B620", "#F2B620"), S("Sunset Cap", "hat_cap", "#FF7A1A", "#FF5F2E"),
            S("Snow Beanie", "hat_beanie", "#FFF4E2", "#22B8E0"), S("Rodeo", "hat_cowboy", "#FF7A1A", "#1B2A4A"), S("Ice King", "hat_crown", "#BFEAFF", "#22B8E0"),
            S("Night Chef", "hat_chef", "#1B2A4A", "#1B2A4A"), S("Sky Whirly", "hat_propeller", "#BFEAFF", "#FFD23F"), S("Gentle Thud", "hat_tophat", "#FFF4E2", "#3A4E73"),
        };
        static Skin S(string n, string h, string s, string b) => new Skin { name = n, hat = h, shorts = s, boots = b };
        public const int FreeCount = 6;

        public static int Current { get => PlayerPrefs.GetInt("skin", 0); private set { PlayerPrefs.SetInt("skin", value); PlayerPrefs.Save(); } }
        public static int StarsNeeded(int i) => i < FreeCount ? 0 : (i - FreeCount + 1) * 2;
        public static bool Unlocked(int i) => i < FreeCount || Goals.Stars >= StarsNeeded(i) || PlayerPrefs.GetInt("skin_ad_" + i, 0) == 1;

        public static void Apply(RagdollBody hero, int i)
        {
            if (hero == null || i < 0 || i >= All.Length) return;
            ApplyTo(hero.gameObject, i, false);
            Current = i;
        }

#if UNITY_EDITOR
        public static void ApplyEditor(GameObject hero, int i) => ApplyTo(hero, i, true);
#endif

        static void ApplyTo(GameObject heroGo, int i, bool editor)
        {
            var hero = heroGo;
            var skin = All[i];
            var head = Find(hero.transform, "Head");
            if (head != null)
            {
                // Destroy() waits for the end of the frame: take every old hat off the head now, or two quick changes stack hats
                for (int c = head.childCount - 1; c >= 0; c--)
                {
                    var old = head.GetChild(c); if (old.name != "Hat") continue;
                    if (editor) { Object.DestroyImmediate(old.gameObject); continue; }
                    old.name = "HatOff"; old.gameObject.SetActive(false); old.SetParent(null); Object.Destroy(old.gameObject);
                }
                if (!string.IsNullOrEmpty(skin.hat))
                {
                    var prefab = Resources.Load<GameObject>("Hats/" + skin.hat);
                    if (prefab != null)
                    {
                        var h = Object.Instantiate(prefab, head, false); h.name = "Hat";
                        // peaked hats sit tipped back round the middle of the head: the play camera looks down on Thud and a level peak hides his eyes
                        var tip = Quaternion.AngleAxis(skin.hat == "hat_cap" ? -14f : skin.hat == "hat_cowboy" ? -13f : skin.hat == "hat_tophat" ? -5f : 0f, Vector3.right);
                        var mf = head.GetComponent<MeshFilter>(); Vector3 mid = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.center : Vector3.zero;
                        h.transform.localPosition = mid - tip * mid; h.transform.localRotation = tip;
                        foreach (var c in h.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                    }
                }
            }
            var block = new MaterialPropertyBlock();
            foreach (var r in hero.GetComponentsInChildren<Renderer>())
            {
                if (head != null && r.transform != head && r.transform.IsChildOf(head)) continue;   // the hat keeps its own colours
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string n = mats[m].name;
                    string hex = n.StartsWith("Thud_Teal") ? skin.shorts : n.StartsWith("Thud_Navy") ? skin.boots : null;
                    if (hex == null) continue;
                    r.GetPropertyBlock(block, m);
                    block.SetColor("_BaseColor", UiKit.Hex(hex));
                    r.SetPropertyBlock(block, m);
                }
            }
        }

        static Transform Find(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var f = Find(c, n); if (f != null) return f; }
            return null;
        }

        /// <summary>Skin picker: 3 columns of portraits; locked ones show the stars needed or a video offer.</summary>
        public static void ShowPicker(Transform canvas, RagdollBody hero, System.Action<string> toast)
        {
            var layer = new GameObject("Skins", typeof(RectTransform));
            var lt = (RectTransform)layer.transform; lt.SetParent(canvas, false);
            lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = lt.offsetMax = Vector2.zero;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>();
            dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.6f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Object.Destroy(layer));
            var card = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(980, 1560));
            var ct = card.transform;
            UiKit.Label(ct, "SKINS  ·  ★ " + Goals.Stars, UiKit.Display, 52, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(900, 90));
            var view = UiKit.Rect("View", ct, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 40), new Vector2(-40, -380));
            view.gameObject.AddComponent<RectMask2D>();
            var vimg = view.gameObject.AddComponent<Image>(); vimg.color = new Color(1, 1, 1, 0.001f);
            var content = UiKit.Rect("Content", view, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 0));
            content.pivot = new Vector2(0.5f, 1);
            var sr = view.gameObject.AddComponent<ScrollRect>(); sr.content = content; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic;
            const float tw = 290f, th = 330f;
            for (int i = 0; i < All.Length; i++)
            {
                int idx = i; int col = i % 3, row = i / 3;
                var tile = UiKit.Rect("Skin" + i, content, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((col - 1) * (tw + 16), -th / 2 - 10 - row * (th + 16)), new Vector2(tw, th));
                bool unlocked = Unlocked(i), current = Current == i;
                var face = UiKit.Panel(tile, current ? UiKit.Yellow : UiKit.Hex("#FFFFFF"), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var spr = Resources.Load<Sprite>($"Skins/skin_{i:00}");
                if (spr != null)
                {
                    var img = UiKit.Rect("Portrait", face.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -126), new Vector2(246, 246)).gameObject.AddComponent<Image>();
                    img.sprite = spr; img.preserveAspect = true; img.raycastTarget = false; if (!unlocked) img.color = new Color(0.80f, 0.86f, 0.94f, 0.80f);
                }
                UiKit.Label(face.transform, All[i].name, UiKit.UiBlack, 30, UiKit.Navy, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 44), new Vector2(-16, 50));
                if (!unlocked)
                {
                    UiKit.Picture(face.transform, UiKit.Icon("lock"), new Vector2(1, 1), new Vector2(-46, -50), new Vector2(76, 76));
                    var pill = UiKit.Panel(face.transform, UiKit.Yellow, new Vector2(0, 1), new Vector2(0, 1), new Vector2(66, -46), new Vector2(108, 62));
                    UiKit.Label(pill.transform, "★" + StarsNeeded(i), UiKit.Display, 28, UiKit.Navy, Vector2.zero, Vector2.one, new Vector2(0, 2), Vector2.zero);
                }
                var b = tile.gameObject.AddComponent<Button>(); b.targetGraphic = face; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    if (Unlocked(idx)) { Apply(hero, idx); Fx.PlayUi("chime"); Object.Destroy(layer); toast?.Invoke(All[idx].name.ToUpperInvariant() + "!"); return; }
                    Object.Destroy(layer);
                    Progress.Offer(canvas, All[idx].name, Resources.Load<Sprite>($"Skins/skin_{idx:00}"), $"Yours at {StarsNeeded(idx)} goal stars (you have {Goals.Stars})",
                                   "skin_" + idx, () => { PlayerPrefs.SetInt("skin_ad_" + idx, 1); PlayerPrefs.Save(); }, () => { Apply(hero, idx); toast?.Invoke(All[idx].name.ToUpperInvariant() + "!"); }, toast);
                });
            }
            content.sizeDelta = new Vector2(0, 20 + ((All.Length + 2) / 3) * (th + 16));
            UiKit.Button(ct, "CLOSE", UiKit.Orange, new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(420, 120), () => Object.Destroy(layer), 40);
            Ads.I?.WarmRewarded("skins");
        }
    }
}
