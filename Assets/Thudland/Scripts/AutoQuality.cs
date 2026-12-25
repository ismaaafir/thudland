// Thudland — keeps the game smooth on weak phones. While the player is in the sandbox the frame rate is measured in
// short windows; when it stays low the picture steps down one level (post effects, then resolution and edge
// smoothing, then shadows) and that level is remembered. The last level swaps live shadows for a soft spot under Thud. Nothing in the game itself changes. Editor: does nothing.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Vibeskill.Thudland
{
    public sealed class AutoQuality : MonoBehaviour
    {
        const string Key = "gfx_level"; const int Last = 4; const float LowFps = 45f, Window = 3f;
        public static int Level { get; private set; }
        float time, wait = 4f, baseDistance; int frames, good;
        UniversalRenderPipelineAsset urp;

        void Start()
        {
            if (Application.isEditor) { enabled = false; return; }
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) { enabled = false; return; }
            baseDistance = urp.shadowDistance;
            int forced = Forced();
            Apply(Mathf.Clamp(forced >= 0 ? forced : PlayerPrefs.GetInt(Key, Guess()), 0, Last));
            if (forced >= 0) { held = true; Debug.Log("[Thudland] quality level fixed at " + Level); }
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

        /// <summary>First start: little memory or few cores begin one or two levels down instead of stuttering first.</summary>
        static int Guess()
        {
            int ram = SystemInfo.systemMemorySize, cores = SystemInfo.processorCount;
            return ram < 3300 || cores < 6 ? 2 : ram < 5000 ? 1 : 0;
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
            if (fps >= LowFps || Level == Last) { wait = ++good > 3 ? 20f : 0.5f; return; }
            good = 0; wait = 2f; Apply(Mathf.Min(Last, Level + (fps < 28f ? 2 : 1)));
            PlayerPrefs.SetInt(Key, Level); PlayerPrefs.Save();
            Debug.Log($"[Thudland] quality level {Level} (was {fps:F0} fps)");
        }

        Transform spot; Material spotMat;
        void MakeSpot()
        {
            const int N = 64; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * N * 0.5f) / (N * 0.5f);
                px[y * N + x] = new Color32(27, 42, 74, (byte)(150f * Mathf.SmoothStep(1f, 0f, d)));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            var go = new GameObject("ThudSpot", typeof(SpriteRenderer)); spot = go.transform; spot.rotation = Quaternion.Euler(90f, 0f, 0f);
            var r = go.GetComponent<SpriteRenderer>(); r.sprite = Sprite.Create(tex, new Rect(0, 0, N, N), Vector2.one * 0.5f, N); spotMat = r.material;
        }

        void LateUpdate()
        {
            if (spot == null || !spot.gameObject.activeSelf || Targets.Hero == null || Targets.Hero.pelvis == null) return;
            Vector3 p = Targets.Hero.pelvis.position; float high = Mathf.Max(0f, p.y - 0.6f);
            spot.position = new Vector3(p.x, 0.035f, p.z); spot.localScale = Vector3.one * (1.5f + high * 0.25f);
            spotMat.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - high * 0.12f));
        }

        void Apply(int level)
        {
            Level = level;
            var cam = Camera.main;
            if (cam != null && level > 0) cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            urp.renderScale = level switch { 0 => 1f, 1 => 0.9f, 2 => 0.75f, _ => 0.62f };
            urp.msaaSampleCount = level < 2 ? 4 : 2;
            urp.shadowCascadeCount = level < 2 ? 2 : 1;
            urp.shadowDistance = level < 2 ? baseDistance : level == 2 ? 16f : 12f;
            urp.mainLightShadowmapResolution = level < 2 ? 2048 : 1024;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "KeyLight") l.shadows = level < 4 ? LightShadows.Soft : LightShadows.None;
            if (level == 4 && spot == null) MakeSpot();
            if (spot != null) spot.gameObject.SetActive(level == 4);
        }
    }
}
