// Thudland — spawn menu: a cream tray at the bottom with four tabs (TOYS, ANIMALS, CARS, PROPS) and a
// sideways-scrolling row of item tiles. A tap drops the item into the play space in front of the camera.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed class ItemBar : MonoBehaviour
    {
        Camera cam;
        RectTransform content;
        readonly Dictionary<Cat, Image> tabFaces = new Dictionary<Cat, Image>();
        Cat current = Cat.Toys;
        public System.Action<ItemDef> OnSpawned;
        public Transform canvas;
        public System.Action<string> toast;
        public void Refresh() => Show(current);
        GameObject more; RectTransform view;
        void LateUpdate()
        {
            if (more == null || content == null) return;
            bool on = content.sizeDelta.x + content.anchoredPosition.x > view.rect.width + 30f; if (more.activeSelf != on) more.SetActive(on);
        }

        public static ItemBar Build(Transform hud, Camera cam)
        {
            var tray = UiKit.Panel(hud, UiKit.Cream, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 213), new Vector2(-28, 394));
            var bar = tray.transform.parent.gameObject.AddComponent<ItemBar>();
            bar.cam = cam;
            var t = tray.transform;
            // tabs
            var cats = new[] { Cat.Toys, Cat.Animals, Cat.Vehicles, Cat.Props, Cat.Disasters };
            for (int i = 0; i < cats.Length; i++)
            {
                var c = cats[i];
                float w = c == Cat.Disasters ? 236f : c == Cat.Animals ? 210f : 176f;
                float x = -508f + new[] { 0f, 186f, 406f, 592f, 778f }[i] + w / 2f;
                var tab = UiKit.Rect("Tab_" + c, t, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, -74), new Vector2(w, 128));
                var tabFace = UiKit.Rect("Face", tab, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var face = tabFace.gameObject.AddComponent<Image>(); face.sprite = UiKit.Fill; face.type = Image.Type.Sliced; face.color = UiKit.Cream; face.raycastPadding = new Vector4(-5f, -6f, -5f, -10f);
                var stroke = UiKit.Rect("Stroke", tabFace, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var si = stroke.gameObject.AddComponent<Image>(); si.sprite = UiKit.Ring; si.type = Image.Type.Sliced; si.color = UiKit.Navy; si.raycastTarget = false;
                UiKit.Label(tabFace, Catalog.Label(c), UiKit.UiBlack, 34, UiKit.Navy, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var b = tab.gameObject.AddComponent<Button>(); b.targetGraphic = face; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { Fx.PlayUi("ui_tap"); bar.Show(c); });
                tab.gameObject.AddComponent<PressScale>().face = tabFace;
                bar.tabFaces[c] = face;
            }
            // scrolling row
            var view = UiKit.Rect("View", t, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 132), new Vector2(-36, 236));
            view.gameObject.AddComponent<RectMask2D>();
            var vimg = view.gameObject.AddComponent<Image>(); vimg.color = new Color(1, 1, 1, 0.001f);   // catches drags
            bar.content = UiKit.Rect("Content", view, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(100, 236));
            bar.content.pivot = new Vector2(0, 0.5f);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = bar.content; sr.horizontal = true; sr.vertical = false; sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 30f; sr.decelerationRate = 0.12f;
            // an arrow on the edge while there is more to the right; a tap scrolls on
            var more = UiKit.Rect("More", t, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 140), new Vector2(66, 128)); var mi = more.gameObject.AddComponent<Image>(); mi.sprite = UiKit.Fill; mi.type = Image.Type.Sliced; mi.color = UiKit.Navy; mi.raycastPadding = new Vector4(-14f, -6f, -10f, -6f);
            UiKit.Label(more, "›", UiKit.UiBlack, 92, UiKit.Yellow, Vector2.zero, Vector2.one, new Vector2(0, 8), Vector2.zero).raycastTarget = false;
            more.gameObject.AddComponent<Button>().onClick.AddListener(() => { Fx.PlayUi("ui_tap"); sr.velocity = new Vector2(-2600f, 0f); }); bar.more = more.gameObject; bar.view = view;
            bar.Show(Cat.Toys);
            return bar;
        }

        void Show(Cat c)
        {
            current = c;
            foreach (var kv in tabFaces) kv.Value.color = kv.Key == c ? UiKit.Yellow : UiKit.Hex("#FFFFFF");
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            float x = 12f; const float tile = 182f, gap = 12f;      // five and the edge of a sixth, so the row reads as a row that goes on
            foreach (var d in Catalog.All)
            {
                if (d.cat != c) continue;
                var def = d;
                var root = UiKit.Rect("Tile_" + d.id, content, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + tile / 2, 6), new Vector2(tile, 222));
                var drop = UiKit.Rect("Drop", root, Vector2.zero, Vector2.one, new Vector2(0, -8), Vector2.zero);
                var di = drop.gameObject.AddComponent<Image>(); di.sprite = UiKit.Fill; di.type = Image.Type.Sliced; di.color = UiKit.Navy; di.raycastTarget = false;
                var face = UiKit.Rect("Face", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var fi = face.gameObject.AddComponent<Image>(); fi.sprite = UiKit.Fill; fi.type = Image.Type.Sliced; fi.color = UiKit.Hex("#BFEAFF");
                var st = UiKit.Rect("Stroke", face, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var sti = st.gameObject.AddComponent<Image>(); sti.sprite = UiKit.Ring; sti.type = Image.Type.Sliced; sti.color = UiKit.Navy; sti.raycastTarget = false;
                var thumb = Resources.Load<Sprite>("Thumbs/" + d.id);
                if (thumb != null)
                {
                    var ti = UiKit.Rect("Thumb", face, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(122, 122)).gameObject.AddComponent<Image>();
                    ti.sprite = thumb; ti.preserveAspect = true; ti.raycastTarget = false;
                }
                if (Progress.IsLocked(d.id))
                {
                    var shade = UiKit.Rect("Locked", face, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
                    shade.sprite = UiKit.Fill; shade.type = Image.Type.Sliced; shade.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.26f); shade.raycastTarget = false;
                    UiKit.Picture(face, UiKit.Icon("lock"), new Vector2(1, 1), new Vector2(-40, -44), new Vector2(72, 72));
                }
                var lbl = UiKit.Label(face, d.name, UiKit.UiBlack, d.name.Split(' ').Any(w => w.Length > 9) ? 27 : 31, UiKit.Navy, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 40), new Vector2(-12, 80));
                lbl.lineSpacing = 0.82f; lbl.verticalOverflow = VerticalWrapMode.Truncate;
                var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = fi; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    if (Progress.IsLocked(def.id)) { Fx.PlayUi("ui_tap"); Progress.ShowOffer(canvas, def.id, toast, () => { Refresh(); Spawn(def); }); }
                    else Spawn(def);
                });
                root.gameObject.AddComponent<PressScale>().face = face;
                x += tile + gap;
            }
            content.sizeDelta = new Vector2(x + 12f, content.sizeDelta.y);
            content.anchoredPosition = Vector2.zero;
        }

        /// <summary>Where new things land: the floor point a little above screen centre, near Thud.</summary>
        Vector3 DropPoint()
        {
            var ray = cam.ScreenPointToRay(new Vector2(Screen.width * 0.5f, Screen.height * 0.56f));
            Vector3 p;
            if (Physics.Raycast(ray, out var hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.5f) p = hit.point;
            else
            {
                var plane = new Plane(Vector3.up, Vector3.zero);
                p = plane.Raycast(ray, out float e) && e < 30f ? ray.GetPoint(e) : cam.transform.position + Flat(cam.transform.forward) * 6f;
            }
            p += new Vector3(Random.Range(-0.8f, 0.8f), 0, Random.Range(-0.8f, 0.8f));
            p.y = Mathf.Max(p.y, 0f);
            return p;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

        public void Spawn(ItemDef d)
        {
            if (d.cat == Cat.Disasters) { Fx.PlayUi("ui_tap"); Disaster.Begin(d.id); OnSpawned?.Invoke(d); return; }
            Fx.PlayUi("spawn");
            Vector3 p = DropPoint();
            Vector3 camFwd = Flat(cam.transform.forward);
            switch (d.cat)
            {
                case Cat.Animals:
                case Cat.Vehicles:
                    Item.Spawn(d.id, p + Vector3.up * 0.15f, Quaternion.LookRotation(Quaternion.Euler(0, Random.Range(-50f, 50f), 0) * -camFwd));
                    break;
                case Cat.Toys:
                    Item.Spawn(d.id, p + Vector3.up * 1.4f, Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f)));
                    break;
                default:
                    if (d.spawnCount > 1)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, camFwd);
                        Vector3 start = p - side * (d.spawnCount - 1) * 0.31f;
                        for (int i = 0; i < d.spawnCount; i++)
                        {
                            // gentle arc so the chain reads on screen; each slab faces along the line
                            Vector3 q = start + side * i * 0.62f + camFwd * Mathf.Sin(i / (float)(d.spawnCount - 1) * Mathf.PI) * 0.8f;
                            Item.Spawn(d.id, q, Quaternion.LookRotation(side));
                        }
                    }
                    else Item.Spawn(d.id, p + Vector3.up * (d.id.StartsWith("tree") || d.id == "ramp" || d.id == "target_board" ? 0.02f : 0.9f),
                                    Quaternion.LookRotation(d.id == "ramp" || d.id == "target_board" ? -camFwd : Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward));
                    break;
            }
            OnSpawned?.Invoke(d);
        }
    }
}
