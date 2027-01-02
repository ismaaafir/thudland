// Thudland — per-map data (lives on each map prefab; own file so Unity can serialise it).
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class MapInfo : MonoBehaviour
    {
        public string id, title;
        public Transform spawn;
        public Vector3 areaSize = new Vector3(34f, 28f, 34f);
        public Color sky = new Color(0.62f, 0.89f, 0.97f), ambientSky = new Color(0.75f, 0.92f, 1f), ambientEquator = new Color(0.66f, 0.87f, 0.94f), ambientGround = new Color(0.91f, 0.84f, 0.74f);
        public Color keyColor = new Color(1f, 0.93f, 0.84f);
        public float keyIntensity = 1.35f;
        public string weather = "clear";
        public string time = "";                   // the forest opens at night; the other maps keep the time that was on
        public bool campfire;                      // stands in the middle of the map
        public Vector2 nightFog = new Vector2(30f, 85f);
        public Bounds[] lowScenery = System.Array.Empty<Bounds>();   // see CameraRig.SetScenery
        public Vector4[] lamps = System.Array.Empty<Vector4>();      // lit at dusk and at night: position and the size of the pool of light
        [TextArea] public string defaults = "";      // "id:x,z,yaw;id:x,z,yaw"
    }
}
