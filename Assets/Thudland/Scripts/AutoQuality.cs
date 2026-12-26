// Thudland — keeps the game smooth on weak phones. While the player is in the sandbox the frame rate is measured in
// short windows; when it stays low the picture steps down one level (post effects, then resolution and edge
// smoothing, then shadows) and that level is remembered. The last level swaps live shadows for soft spots on the ground. Nothing in the game itself changes. Editor: does nothing.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Vibeskill.Thudland
{
    public sealed class AutoQuality : MonoBehaviour
    {
        const string Key = "gfx_level", GoodKey = "gfx_good"; const int Last = 4; const float LowFps = 48f, Window = 3f;
        public static int Level { get; private set; }
        float time, wait = 4f, baseDistance; int frames, good, low;
        UniversalRenderPipelineAsset urp;

        void Start()
        {
            if (Application.isEditor) { enabled = false; return; }
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) { enabled = false; return; }
            baseDistance = urp.shadowDistance; me = this;
            int forced = Forced();
            int start = PlayerPrefs.GetInt(Key, Guess());
            if (start > 0 && PlayerPrefs.GetInt(GoodKey, 0) == 1) { start--; PlayerPrefs.SetInt(Key, start); PlayerPrefs.SetInt(GoodKey, 0); PlayerPrefs.Save(); }
            Apply(Mathf.Clamp(forced >= 0 ? forced : start, 0, Last));
            if (forced >= 0) { held = true; if (forced == 5) urp.renderScale = 0.3f; if (forced == 6) Camera.main.cullingMask = 0;      // 5: is it fill-bound? 6: what does this device do with an empty scene?
                Debug.Log("[Thudland] quality level fixed at " + Level); }
        }

        /// <summary>Test switch: adb shell am start ... --ei thud_gfx 0..4 holds one level so each can be measured.</summary>
        static int Forced()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = act.Call<AndroidJavaObject>("getIntent");
                return intent.Call<int>("getIntExtra", "thud_gfx", -1);
            }
            catch (System.Exception) { }
#endif
            return -1;
        }

        /// <summary>First start: phones with little memory begin on a light level instead of stuttering first (measured: a 3 GB moto g play needs 4, a 4 GB Galaxy A32 runs 2).</summary>
        static int Guess()
        {
            int ram = SystemInfo.systemMemorySize, cores = SystemInfo.processorCount;
            return ram < 3300 || cores < 6 ? 4 : ram < 5000 ? 2 : 0;
        }

        static AutoQuality me;
        /// <summary>Speed test: hold one level; -1 lets the game choose again, starting from the given level.</summary>
        public static void Hold(int level, int start = 0)
        {
            if (me == null || me.urp == null) return;
            me.held = level >= 0; me.good = me.low = 0; me.wait = 3f; me.time = 0f; me.frames = 0; me.Apply(Mathf.Clamp(level >= 0 ? level : start, 0, Last));
        }

        bool held;
        void Update()
        {
            if (held) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.4f) { time = 0f; frames = 0; wait = Mathf.Max(wait, 1.5f); return; }      // a map load or a pause, not the frame rate
            if ((wait -= dt) > 0f) return;
            time += dt; frames++;
            if (time < Window) return;
            float fps = frames / time; time = 0f; frames = 0;
            if (fps >= LowFps || Level == Last)
            {
                low = 0; wait = ++good > 3 ? 20f : 0.5f;
                if (fps >= 57f && good == 8 && Level > 0) { PlayerPrefs.SetInt(GoodKey, 1); PlayerPrefs.Save(); }      // runs easily: the next start tries one level better
                return;
            }
            good = 0; if (++low < 2) { wait = 1f; return; }                                                          // one slow moment (loading, an ad, a call) is not a slow phone
            low = 0; wait = 2f; PlayerPrefs.SetInt(GoodKey, 0); Apply(Mathf.Min(Last, Level + (fps < 28f ? 2 : 1)));
            PlayerPrefs.SetInt(Key, Level); PlayerPrefs.Save();
            Debug.Log($"[Thudland] quality level {Level} (was {fps:F0} fps)");
        }

        // last level: soft round spots stand in for shadows, under Thud and under every loose thing (they share one sprite and one material)
        const int MaxSpots = 28;
        struct Caster { public Rigidbody rb; public float size, rest, due; }
        readonly List<SpriteRenderer> spots = new List<SpriteRenderer>(); readonly Dictionary<Item, Caster> casters = new Dictionary<Item, Caster>();
        Sprite spotSprite; int used; float sweep;

        void Spot(Vector3 at, float size, float high)
        {
            if (used >= MaxSpots) return;
            if (used == spots.Count)
            {
                var go = new GameObject("Spot", typeof(SpriteRenderer)); go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var n = go.GetComponent<SpriteRenderer>(); n.sprite = spotSprite; spots.Add(n);
            }
            var r = spots[used++]; if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
            r.transform.position = new Vector3(at.x, 0.035f, at.z); r.transform.localScale = Vector3.one * (size * (1f + high * 0.16f));
            r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - high * 0.12f));
        }

        static Sprite SpotSprite()
        {
            const int N = 64; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * N * 0.5f) / (N * 0.5f);
                px[y * N + x] = new Color32(27, 42, 74, (byte)(150f * Mathf.SmoothStep(1f, 0f, d)));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, N, N), Vector2.one * 0.5f, N);
        }

        void LateUpdate()
        {
            if (Level != Last || spotSprite == null) return;
            used = 0;
            var hero = Targets.Hero;
            if (hero != null && hero.pelvis != null) Spot(hero.pelvis.position, 1.5f, Mathf.Max(0f, hero.pelvis.position.y - 0.6f));
            foreach (var it in Item.All)
            {
                if (it == null) continue;
                if (!casters.TryGetValue(it, out var c)) casters[it] = c = new Caster { due = Time.time + 0.5f };      // things pop in from small: measure them full size
                if (c.due > 0f) { if (Time.time < c.due) continue; casters[it] = c = Measure(it); }
                if (c.rb == null || c.size <= 0f) continue;
                Vector3 at = c.rb.worldCenterOfMass; Spot(at, c.size, Mathf.Max(0f, at.y - c.rest));
            }
            for (int i = used; i < spots.Count; i++) if (spots[i].gameObject.activeSelf) spots[i].gameObject.SetActive(false);
            if (Time.unscaledTime > sweep) { sweep = Time.unscaledTime + 20f; if (casters.Count > Item.All.Count + 20) casters.Clear(); }
        }

        /// <summary>Footprint of a thing the first time it is seen (it has just been put on the ground).</summary>
        static Caster Measure(Item it)
        {
            var c = new Caster { rb = it.GetComponentInChildren<Rigidbody>() }; if (c.rb == null || c.rb.isKinematic) return default;
            Bounds b = default; bool any = false;
            foreach (var r in it.GetComponentsInChildren<MeshRenderer>()) { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } }
            if (!any) return default;
            c.size = Mathf.Clamp((b.size.x + b.size.z) * 0.5f * 1.35f, 0.4f, 5f); c.rest = c.rb.worldCenterOfMass.y - b.min.y;
            return c;
        }

        void Apply(int level)
        {
            Level = level;
            var cam = Camera.main;
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = level == 0 && PostFx.Capable;
            urp.renderScale = level switch { 0 => 1f, 1 => 0.9f, 2 => 0.75f, _ => 0.62f };
            urp.msaaSampleCount = level < 2 ? 4 : 2;
            urp.shadowCascadeCount = level < 2 ? 2 : 1;
            urp.shadowDistance = level < 2 ? baseDistance : level == 2 ? 16f : 12f;
            urp.mainLightShadowmapResolution = level < 2 ? 2048 : 1024;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "KeyLight") l.shadows = level < 4 ? LightShadows.Soft : LightShadows.None;
            if (level == Last && spotSprite == null) spotSprite = SpotSprite();
        }
    }
}
