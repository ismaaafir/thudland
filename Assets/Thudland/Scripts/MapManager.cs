// Thudland — maps (Toy Park, Farm, Beach Town, Snow Town), time of day and weather.
// Each map is a prefab in Resources/Maps/<id> built by Editor/ThudlandMaps.cs with a MapInfo describing its
// play area, spawn, colours and starting props. Switching clears spawned items, stops any disaster or drive,
// re-lights the scene and drops the map's starting props. Time of day: day → dusk → night. Weather: clear →
// rain → snow (camera-following particles). The choice of map is remembered.
using System.Collections;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class MapManager : MonoBehaviour
    {
        public static MapManager Instance { get; private set; }
        public static readonly string[] Ids = { "toy_park", "farm", "beach_town", "snow_town" };
        public static readonly string[] Titles = { "Toy Park", "Farm", "Beach Town", "Snow Town" };

        public MapInfo Current { get; private set; }
        public string TimeOfDay { get; private set; } = "day";
        public string Weather { get; private set; } = "clear";
        public System.Action<MapInfo> OnLoaded;

        GameObject mapGo;
        Light key, rim;
        Camera cam;
        ParticleSystem weatherPs;
        Sky skyDome;

        void Awake()
        {
            Instance = this;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) { if (l.name == "KeyLight") key = l; else if (l.name == "RimLight") rim = l; }
            cam = Camera.main;
        }

        public static string Saved => PlayerPrefs.GetString("map", "toy_park");

        public void Load(string id, bool spawnDefaults = true)
        {
            var prefab = Resources.Load<GameObject>("Maps/" + id);
            if (prefab == null) { Debug.LogWarning("[Thudland] no map " + id); return; }
            if (DriveMode.Active) DriveMode.Instance.Exit(false);
            if (Disaster.Current != null) Disaster.Current.Stop(false);
            Item.ClearAll();
            if (mapGo != null) Destroy(mapGo);
            mapGo = Instantiate(prefab);
            mapGo.name = "Map_" + id;
            Current = mapGo.GetComponent<MapInfo>();
            if (CameraRig.Instance != null) CameraRig.Instance.SetScenery(Current.lowScenery);
            Targets.Area = new Bounds(mapGo.transform.position, Current.areaSize);
            PlayerPrefs.SetString("map", id); PlayerPrefs.Save();
            SetWeather(Current.weather);
            ApplyLight();
            if (spawnDefaults) StartCoroutine(SpawnDefaults(Current.defaults));
            OnLoaded?.Invoke(Current);
        }

        IEnumerator SpawnDefaults(string list)
        {
            yield return null;   // after the old items are gone
            if (string.IsNullOrEmpty(list)) yield break;
            foreach (var entry in list.Split(';'))
            {
                var e = entry.Trim(); if (e.Length == 0) continue;
                int c = e.IndexOf(':'); if (c < 0) continue;
                var v = e.Substring(c + 1).Split(',');
                if (v.Length < 3) continue;
                float x = float.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture), z = float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture),
                      yaw = float.Parse(v[2], System.Globalization.CultureInfo.InvariantCulture);
                float y = v.Length > 3 ? float.Parse(v[3], System.Globalization.CultureInfo.InvariantCulture) : 0.05f;
                Item.Spawn(e.Substring(0, c), new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), pop: false);
            }
        }

        public string CycleTime()
        {
            TimeOfDay = TimeOfDay == "day" ? "dusk" : TimeOfDay == "dusk" ? "night" : "day";
            ApplyLight();
            return TimeOfDay;
        }

        public string CycleWeather()
        {
            SetWeather(Weather == "clear" ? "rain" : Weather == "rain" ? "snow" : "clear");
            return Weather;
        }

        public static string WeatherLabel(string w) => w == "clear" ? "SUNNY" : w.ToUpperInvariant();

        void ApplyLight()
        {
            if (Current == null) return;
            Color sky = Current.sky, aSky = Current.ambientSky, aEq = Current.ambientEquator, aGr = Current.ambientGround, kc = Current.keyColor;
            float ki = Current.keyIntensity * 1.08f, ri = 1.15f, keyPitch = 52f;
            if (TimeOfDay == "dusk")
            {
                sky = Color.Lerp(sky, UiKit.Hex("#FFB98A"), 0.6f); aSky = Color.Lerp(aSky, UiKit.Hex("#FFC9A8"), 0.5f); aEq = Color.Lerp(aEq, UiKit.Hex("#F5B89A"), 0.5f);
                kc = UiKit.Hex("#FFB070"); ki *= 1.05f; keyPitch = 27f; ri = 0.85f;
            }
            else if (TimeOfDay == "night")
            {
                sky = UiKit.Hex("#22345C"); aSky = UiKit.Hex("#8E9AC4"); aEq = UiKit.Hex("#8787A6"); aGr = UiKit.Hex("#57566C");
                kc = UiKit.Hex("#D3DBFF"); ki = 0.95f; keyPitch = 56f; ri = 1.05f;      // bright moon: Thud keeps his orange
            }
            if (Weather != "clear") { sky = Color.Lerp(sky, UiKit.Hex("#9FB3C8"), Weather == "rain" ? 0.45f : 0.25f); ki *= Weather == "rain" ? 0.7f : 0.85f; }
            if (cam == null) cam = Camera.main;
            if (skyDome == null && cam != null) skyDome = Sky.Create(cam);
            if (skyDome != null) sky = skyDome.Apply(sky, TimeOfDay, Weather);   // the horizon colour: fog and far ground melt into it
            if (cam != null) cam.backgroundColor = sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            const float amb = 0.72f;   // softer fill: pale grounds read as colour, not white
            RenderSettings.ambientSkyColor = aSky * amb; RenderSettings.ambientEquatorColor = aEq * amb; RenderSettings.ambientGroundColor = aGr * amb;
            RenderSettings.fog = true; RenderSettings.fogColor = sky; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 30f; RenderSettings.fogEndDistance = 85f;
            if (key != null) { key.color = kc; key.intensity = ki; var e = key.transform.eulerAngles; key.transform.rotation = Quaternion.Euler(keyPitch, e.y, 0); }
            if (rim != null) rim.intensity = ri;
        }

        void SetWeather(string w)
        {
            Weather = w;
            if (weatherPs != null) Destroy(weatherPs.gameObject);
            weatherPs = null;
            if (w != "clear" && cam != null) weatherPs = MakeWeather(w == "rain");
            ApplyLight();
        }

        ParticleSystem MakeWeather(bool rain)
        {
            var go = new GameObject(rain ? "Rain" : "Snow");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0, 6f, 6f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = rain ? 900 : 500;
            main.startLifetime = rain ? 1.1f : 4.5f;
            main.startSpeed = 0f;
            main.startSize = rain ? new ParticleSystem.MinMaxCurve(0.04f, 0.075f) : new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = rain ? new Color(0.85f, 0.95f, 1f, 0.72f) : new Color(1f, 1f, 1f, 0.95f);
            var em = ps.emission; em.rateOverTime = rain ? 700 : 110;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 1f, 26f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(rain ? -1f : -0.6f, rain ? -0.5f : 0.6f);
            vel.y = new ParticleSystem.MinMaxCurve(rain ? -16f : -1.6f, rain ? -14f : -1.0f);
            vel.z = new ParticleSystem.MinMaxCurve(rain ? 0f : -0.5f, rain ? 0f : 0.5f);
            if (!rain) { var n = ps.noise; n.enabled = true; n.strength = 0.6f; n.frequency = 0.4f; }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Fx.SoftMaterial;
            if (rain) { r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 0f; r.velocityScale = 0.06f; }
            ps.Play();
            return ps;
        }
    }
}
