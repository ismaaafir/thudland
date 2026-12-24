// Thudland — save and load sandbox scenes: three local slots as JSON in the app's private storage
// (offline, nothing leaves the phone). An item's pose is the pose of its main body (Item.PoseRoot).
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public static class SceneStore
    {
        [System.Serializable] public sealed class Entry { public string id; public Vector3 p; public Quaternion r; public int v; }
        [System.Serializable] public sealed class Data { public int version = 1; public string saved; public List<Entry> items = new List<Entry>(); }

        public const int Slots = 3;
        static string PathOf(int slot) => System.IO.Path.Combine(Application.persistentDataPath, $"scene_{slot}.json");

        public static int Count(int slot)
        {
            var d = Read(slot); return d != null ? d.items.Count : -1;
        }

        static Data Read(int slot)
        {
            try { var f = PathOf(slot); return File.Exists(f) ? JsonUtility.FromJson<Data>(File.ReadAllText(f)) : null; }
            catch { return null; }
        }

        public static int Save(int slot)
        {
            var d = new Data { saved = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            foreach (var it in Item.All)
            {
                if (it == null || !it.saved || string.IsNullOrEmpty(it.id)) continue;
                var t = it.PoseRoot;
                d.items.Add(new Entry { id = it.id, p = t.position, r = t.rotation, v = it.variant });
            }
            try { File.WriteAllText(PathOf(slot), JsonUtility.ToJson(d)); } catch (System.Exception e) { Debug.LogWarning("[Thudland] save failed: " + e.Message); return -1; }
            return d.items.Count;
        }

        public static int Load(int slot)
        {
            var d = Read(slot); if (d == null) return -1;
            Item.ClearAll();
            foreach (var e in d.items)
            {
                if (Catalog.Get(e.id) == null) continue;
                var it = Item.Spawn(e.id, e.p, e.r, pop: false, variant: e.v);
                if (it == null) continue;
                // place so that the main body (not the prefab root) ends exactly where it was saved
                var pr = it.PoseRoot;
                if (pr != it.transform)
                {
                    it.transform.rotation = e.r * Quaternion.Inverse(Quaternion.Inverse(it.transform.rotation) * pr.rotation);
                    it.transform.position += e.p - pr.position;
                }
            }
            return d.items.Count;
        }

        // ---------------- slot picker ----------------
        public static void ShowPicker(Transform canvas, bool saving, System.Action<string> toast)
        {
            var layer = new GameObject(saving ? "SavePicker" : "LoadPicker", typeof(RectTransform));
            var lt = (RectTransform)layer.transform; lt.SetParent(canvas, false);
            lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = lt.offsetMax = Vector2.zero;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>();
            dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.55f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Object.Destroy(layer));
            var card = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(820, 860));
            var ct = card.transform;
            UiKit.Label(ct, saving ? "SAVE SCENE" : "LOAD SCENE", UiKit.Display, 58, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(760, 100));
            for (int i = 0; i < Slots; i++)
            {
                int slot = i;
                int n = Count(slot);
                string label = n < 0 ? $"SLOT {slot + 1} · EMPTY" : $"SLOT {slot + 1} · {n} THINGS";
                var b = UiKit.Button(ct, label, n < 0 && !saving ? UiKit.Hex("#EADFC9") : (saving ? UiKit.Teal : UiKit.Yellow),
                                     new Vector2(0.5f, 1), new Vector2(0, -270 - i * 190), new Vector2(700, 150), () =>
                {
                    if (saving) { int c = Save(slot); toast(c >= 0 ? $"Saved {c} things to slot {slot + 1}" : "Could not save"); Fx.PlayUi("chime"); }
                    else
                    {
                        int c = Load(slot);
                        if (c < 0) { toast("That slot is empty"); return; }
                        toast($"Loaded slot {slot + 1}"); Fx.PlayUi("spawn");
                    }
                    Object.Destroy(layer);
                }, 40);
                if (n < 0 && !saving) b.interactable = false;
            }
        }
    }
}
