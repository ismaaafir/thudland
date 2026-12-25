// Thudland — keeps the game smooth on weak phones. While the player is in the sandbox the frame rate is measured in
// short windows; when it stays low the picture steps down one level (post effects, then resolution and edge
// smoothing, then shadows) and that level is remembered. Nothing in the game itself changes. Editor: does nothing.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Vibeskill.Thudland
{
    public sealed class AutoQuality : MonoBehaviour
    {
        const string Key = "gfx_level"; const int Last = 3; const float LowFps = 45f, Window = 3f;
        public static int Level { get; private set; }
        float time, wait = 4f, baseDistance; int frames, good;
        UniversalRenderPipelineAsset urp;

        void Start()
        {
            if (Application.isEditor) { enabled = false; return; }
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) { enabled = false; return; }
            baseDistance = urp.shadowDistance;
            Apply(Mathf.Clamp(PlayerPrefs.GetInt(Key, Guess()), 0, Last));
        }

        /// <summary>First start: little memory or few cores begin one or two levels down instead of stuttering first.</summary>
        static int Guess()
        {
            int ram = SystemInfo.systemMemorySize, cores = SystemInfo.processorCount;
            return ram < 3300 || cores < 6 ? 2 : ram < 5000 ? 1 : 0;
        }

        void Update()
        {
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

        void Apply(int level)
        {
            Level = level;
            var cam = Camera.main;
            if (cam != null && level > 0) cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            urp.renderScale = level switch { 0 => 1f, 1 => 0.9f, 2 => 0.75f, _ => 0.62f };
            urp.msaaSampleCount = level < 2 ? 4 : 2;
            urp.shadowCascadeCount = level < 2 ? 2 : 1;
            urp.shadowDistance = level < 2 ? baseDistance : level == 2 ? 16f : 12f;
        }
    }
}
