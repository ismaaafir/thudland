// Thudland — picture finish: a light colour grade, soft glow and vignette (URP post-processing).
// Off on small phones so the game keeps its frame rate; the game looks the same, just a little flatter there.
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Vibeskill.Thudland
{
    [RequireComponent(typeof(Camera))]
    public sealed class PostFx : MonoBehaviour
    {
        /// <summary>Phones with less than 3.5 GB of memory or an old graphics API skip the pass.</summary>
        public static bool Capable => SystemInfo.systemMemorySize >= 3500 && SystemInfo.graphicsShaderLevel >= 45;

        void Awake()
        {
            var data = GetComponent<Camera>().GetUniversalAdditionalCameraData();
            data.renderPostProcessing = Capable;
            data.antialiasing = AntialiasingMode.None;          // 4x MSAA already does the edges
        }
    }
}
