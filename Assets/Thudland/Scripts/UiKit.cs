// Thudland — runtime UI kit following style bible v1 §8: rounded rects (radius 32 @1080), 6 px navy stroke,
// 10 px navy drop, 28 % white gloss band; Unbounded Black for display, Nunito for UI. Sprites are generated
// procedurally (9-sliced) so nothing depends on Unity's default UI sprites.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public static class UiKit
    {
        public static readonly Color Orange = Hex("#FF7A1A"), Teal = Hex("#22B8E0"), Yellow = Hex("#FFD23F"),
                                     Navy = Hex("#1B2A4A"), Cream = Hex("#FFF4E2");

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static Sprite fill, ring;
        static Font display, ui, uiBlack, thai;
        static readonly List<RaycastResult> hits = new List<RaycastResult>();

        public static Font Display => display ? display : (display = Resources.Load<Font>("Fonts/Unbounded-Black"));
        public static Font Ui => ui ? ui : (ui = Resources.Load<Font>("Fonts/Nunito-ExtraBold"));
        public static Font UiBlack => uiBlack ? uiBlack : (uiBlack = Resources.Load<Font>("Fonts/Nunito-Black"));

        /// <summary>White rounded rect (radius 32 of 96 px), 9-sliced.</summary>
        public static Sprite Fill => fill ? fill : (fill = RoundSprite(false));
        /// <summary>White rounded ring (6 px stroke), 9-sliced; tinted navy.</summary>
        public static Sprite Ring => ring ? ring : (ring = RoundSprite(true));

        static Sprite RoundSprite(bool ringOnly)
        {
            const int S = 96, R = 32; const float stroke = 6f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)); // distance to inner rect
                    float outer = Mathf.Clamp01(R - d + 0.5f);                                       // inside rounded rect
                    float a = ringOnly ? outer * Mathf.Clamp01(d - (R - stroke) + 0.5f) : outer;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
        }

        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1080, 1920);
            s.matchWidthOrHeight = Screen.width * 16 <= Screen.height * 9 ? 0f : 1f;      // tall phones: fit the width, so no button hangs over the edge; tablets: fit the height
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return c;
        }

        /// <summary>Full-screen root inside the canvas that stays clear of camera cut-outs and rounded corners.</summary>
        public static RectTransform SafeRoot(Canvas c)
        {
            var rt = Rect("Safe", c.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UnityEngine.Rect a = Screen.safeArea; float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            if (a.width > w * 0.5f && a.height > h * 0.5f) { rt.anchorMin = new Vector2(a.xMin / w, a.yMin / h); rt.anchorMax = new Vector2(a.xMax / w, a.yMax / h); }
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, Color c, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, bool stroke = true)
        {
            // Drop shadow and body are siblings under a plain root: a child Image draws after its parent,
            // so a drop parented to the body covered the whole card (0.0.1 age screen showed navy on navy).
            var rt = Rect("Panel", parent, anchorMin, anchorMax, pos, size);
            if (stroke) { var sh = Rect("Drop", rt, Vector2.zero, Vector2.one, new Vector2(0, -10), Vector2.zero); Img(sh, Fill, Navy); }
            var bodyRt = Rect("Body", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var body = Img(bodyRt, Fill, c); body.raycastTarget = true;    // a panel stops touches: tiles inside answer them, the backdrop does not
            if (stroke) { var r = Rect("Stroke", bodyRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Img(r, Ring, Navy); }
            return body;
        }

        static Image Img(RectTransform rt, Sprite s, Color c)
        {
            var i = rt.gameObject.AddComponent<Image>(); i.sprite = s; i.type = Image.Type.Sliced; i.color = c; i.raycastTarget = false;
            return i;
        }

        public static Text Label(Transform parent, string text, Font f, int size, Color c, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 box,
                                 TextAnchor align = TextAnchor.MiddleCenter, float outline = 0f)
        {
            var rt = Rect("Label", parent, anchorMin, anchorMax, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = f; t.fontSize = size; t.color = c; t.text = text; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline > 0f)
            {
                var o = rt.gameObject.AddComponent<Outline>(); o.effectColor = Navy; o.effectDistance = new Vector2(outline, -outline);
                var s = rt.gameObject.AddComponent<Shadow>(); s.effectColor = Navy; s.effectDistance = new Vector2(0, -outline * 2.2f);
            }
            return t;
        }

        /// <summary>Style-bible button: navy drop, coloured body, navy stroke, gloss band, display-font label.
        /// Height ≥ 132 px at 1080 width (48 dp).</summary>
        public static Button Button(Transform parent, string label, Color body, Vector2 anchor, Vector2 pos, Vector2 size, System.Action onClick, int fontSize = 56)
        {
            var root = Rect("Button_" + label, parent, anchor, anchor, pos, size);
            var drop = Rect("Drop", root, Vector2.zero, Vector2.one, new Vector2(0, -10), Vector2.zero); Img(drop, Fill, Navy);
            var face = Rect("Face", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bodyImg = Img(face, Fill, body); bodyImg.raycastTarget = true;
            var gloss = Rect("Gloss", face, new Vector2(0, 0.62f), new Vector2(1, 0.92f), Vector2.zero, new Vector2(-28, 0));
            Img(gloss, Fill, new Color(1, 1, 1, 0.28f));
            var stroke = Rect("Stroke", face, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Img(stroke, Ring, Navy);
            Label(face, label, Display, fontSize, Navy, Vector2.zero, Vector2.one, new Vector2(0, 2), Vector2.zero);
            var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = bodyImg; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => onClick?.Invoke());
            root.gameObject.AddComponent<PressScale>().face = face;
            return b;
        }

        public static Sprite Icon(string name) => Resources.Load<Sprite>("Icons/" + name);

        /// <summary>Picture inside a parent, never catches taps.</summary>
        public static Image Picture(Transform parent, Sprite s, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var i = Rect("Icon", parent, anchor, anchor, pos, size).gameObject.AddComponent<Image>();
            i.sprite = s; i.preserveAspect = true; i.raycastTarget = false; return i;
        }

        /// <summary>Square button: a picture with a small word under it.</summary>
        public static Button IconButton(Transform parent, string icon, string label, Color body, Vector2 anchor, Vector2 pos, System.Action onClick, float size = 134f)
        {
            var b = Button(parent, label, body, anchor, pos, new Vector2(size, size + 14f), onClick, 26);
            var face = b.transform.Find("Face");
            face.Find("Gloss").gameObject.SetActive(false);
            Picture(face, Icon(icon), new Vector2(0.5f, 1f), new Vector2(0, -size * 0.40f), Vector2.one * size * 0.62f);
            var t = face.GetComponentInChildren<Text>(); t.font = UiBlack; t.fontSize = Mathf.RoundToInt(size * 0.215f); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(1f, 0f); rt.anchoredPosition = new Vector2(0, size * 0.175f); rt.sizeDelta = new Vector2(0, size * 0.26f);
            return b;
        }

        /// <summary>Puts a picture left of a wide button's word.</summary>
        public static void AddIcon(Button b, string icon, float size)
        {
            var face = b.transform.Find("Face"); var t = face.GetComponentInChildren<Text>();
            float w = Mathf.Min(t.preferredWidth, ((RectTransform)b.transform).sizeDelta.x - size - 60f);
            t.rectTransform.anchoredPosition += new Vector2(size * 0.5f + 6f, 0);
            Picture(face, Icon(icon), new Vector2(0.5f, 0.5f), new Vector2(-w * 0.5f - 6f, 0), Vector2.one * size);
        }

        public static bool PointerOverUi(Vector2 screen)
        {
            var es = EventSystem.current; if (es == null) return false;
            hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, hits);
            return hits.Count > 0;
        }
    }

    /// <summary>Press feedback: face sinks onto the drop and scales to 0.96 (ui-interactions skill).</summary>
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform face;
        bool down;
        public void OnPointerDown(PointerEventData e) { down = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }
        public void OnPointerExit(PointerEventData e) { down = false; }
        void Update()
        {
            if (face == null) return;
            float k = 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime);
            face.localScale = Vector3.Lerp(face.localScale, Vector3.one * (down ? 0.96f : 1f), k);
            face.anchoredPosition = Vector2.Lerp(face.anchoredPosition, new Vector2(0, down ? -7f : 0f), k);
        }
    }
}
