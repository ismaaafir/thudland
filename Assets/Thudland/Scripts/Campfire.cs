// Thudland — the campfire of the Night Forest map. Its fuel sets the size of the flames, of the one real light and of the safe
// circle on the ground, which are always the same size. Logs that touch it burn; Grumpstumps huff at it; Thud hops out of it.
// In free play it burns steadily; during a night it shrinks, and when it is out only a log brings it back.
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class Campfire : MonoBehaviour
    {
        public static Campfire Current { get; private set; }
        public const float LogFuel = 0.3f, Cosy = 0.6f;
        public float Fuel { get; private set; } = Cosy;
        public bool Lit => Fuel > 0f;
        /// <summary>Metres of light around the fire: what you see is what protects.</summary>
        public float Radius => Lit ? Mathf.Lerp(1.7f, 6.4f, Mathf.Pow(Fuel, 0.85f)) : 0f;
        public float drain;                              // per second, set by the night; 0 = free play
        public System.Action OnLog, OnOut;
        public Light Lamp { get; private set; }

        Transform flames; Transform[] tongues; Vector3[] tongueSize; Transform ring, glow; Material ringMat, glowMat;
        float shown, lean, flare, nextSpark, hotUntil; Vector3 leanDir; AudioSource crackle, crickets; Camera cam;

        public static Campfire Build(Transform map, Vector3 at)
        {
            var go = new GameObject("Campfire"); go.transform.SetParent(map, false); go.transform.localPosition = at; return go.AddComponent<Campfire>();
        }

        void Awake()
        {
            Current = this; cam = Camera.main;
            var prefab = Resources.Load<GameObject>("Disasters/campfire");
            if (prefab != null)
            {
                var v = Instantiate(prefab, transform).transform; flames = new GameObject("Flames").transform; flames.SetParent(transform, false); flames.localPosition = Vector3.up * 0.12f;
                var list = new System.Collections.Generic.List<Transform>(); foreach (var t in v.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Fire_Flame")) list.Add(t);
                foreach (var t in list) { t.SetParent(flames, true); foreach (var r in t.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; } }
                tongues = list.ToArray(); tongueSize = System.Array.ConvertAll(tongues, t => t.localScale);
            }
            else { flames = new GameObject("Flames").transform; flames.SetParent(transform, false); tongues = new Transform[0]; tongueSize = new Vector3[0]; }
            var col = gameObject.AddComponent<SphereCollider>(); col.center = new Vector3(0f, -0.35f, 0f); col.radius = 0.85f;
            var lg = new GameObject("FireLight"); lg.transform.SetParent(transform, false); lg.transform.localPosition = Vector3.up * 1.9f;
            Lamp = lg.AddComponent<Light>(); Lamp.type = LightType.Point; Lamp.color = UiKit.Hex("#FF9E52"); Lamp.shadows = LightShadows.None; Lamp.renderMode = LightRenderMode.ForcePixel;
            glow = Disc("Glow", 0.016f, Fx.SoftMaterial, out glowMat); ring = Ring(out ringMat);
            crackle = Fx.Loop(gameObject, "fire", 0.5f); crickets = Fx.Loop(gameObject, "night_loop", 0.28f); if (crickets != null) crickets.spatialBlend = 0f;
            shown = Radius; Show(0f);
        }
        void OnDestroy() { if (Current == this) Current = null; if (ringMat != null) Destroy(ringMat); if (glowMat != null) Destroy(glowMat); }

        Transform Disc(string n, float y, Material src, out Material m)
        {
            var go = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * y;
            var mesh = new Mesh { name = n }; mesh.SetVertices(new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) }); mesh.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0); mesh.RecalculateBounds(); go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>(); m = new Material(src); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return go.transform;
        }

        /// <summary>The edge of the safe circle: a dashed warm line.</summary>
        Transform Ring(out Material m)
        {
            const int N = 36; var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < N; i++)
            {
                const int S = 4; int b = v.Count;
                for (int k = 0; k <= S; k++) { float a = (i + 0.62f * k / S) / N * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v.Add(d * 0.985f); v.Add(d * 1.015f); }
                for (int k = 0; k < S; k++) { int q = b + k * 2; t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
            }
            var go = new GameObject("Edge", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.03f;
            var mesh = new Mesh { name = "Edge" }; mesh.SetVertices(v); mesh.SetUVs(0, new Vector2[v.Count]); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>(); m = new Material(Fx.SolidMaterial); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return go.transform;
        }

        public void Set(float fuel) { Fuel = Mathf.Clamp01(fuel); }

        /// <summary>A Grumpstump blows: the flames lean away and the fire gets smaller. In free play it only flickers.</summary>
        public void Huff(float amount, Vector3 from)
        {
            leanDir = transform.position - from; leanDir.y = 0f; leanDir.Normalize(); lean = 1f;
            if (drain > 0f) Burn(amount);
        }

        void Burn(float amount)
        {
            if (!Lit) return; Fuel = Mathf.Max(0f, Fuel - amount); if (Lit) return;
            Fx.Play("fire_out", transform.position, 1f); Fx.Puff(transform.position + Vector3.up * 0.7f, UiKit.Hex("#A7B0BC"), 16); OnOut?.Invoke();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (drain > 0f)
            {
                float storm = Disaster.Current != null && Disaster.Current.BlowsOut ? 0.045f : 0f;      // wind and water are bad for a fire
                Burn((drain + storm) * dt);
            }
            else Fuel = Mathf.MoveTowards(Fuel, Cosy, dt * 0.02f);
            Feed(); Show(dt);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        void Feed()
        {
            Vector3 c = transform.position;
            for (int i = Item.All.Count - 1; i >= 0; i--)
            {
                var it = Item.All[i]; if (it == null || it.id != "log") continue;
                Vector3 p = it.GetComponent<Rigidbody>().worldCenterOfMass; if (Flat(p - c).magnitude > 1.25f || p.y > 2f) continue;
                if (GrabThrow.Instance != null) GrabThrow.Instance.Drop(it.GetComponent<Rigidbody>());
                it.Despawn(0.3f); Fuel = Mathf.Min(1f, Fuel + LogFuel); flare = 1f; Fx.Play("log_burn", c, 1f); Haptics.Tap(false);
                for (int k = 0; k < 4; k++) Fx.Sparkle(c + Vector3.up * (0.6f + 0.3f * k) + Random.insideUnitSphere * 0.4f, k % 2 == 0 ? UiKit.Orange : UiKit.Yellow);
                Progress.AddXp(2f); OnLog?.Invoke();
            }
            if (!Lit) return;
            for (int i = Grumpstump.All.Count - 1; i >= 0; i--) { var s = Grumpstump.All[i]; if (s != null && s.State != Grumpstump.Mode.Rocket && Flat(s.body.position - c).magnitude < 0.85f && s.body.position.y < 1.1f) s.Rocket(); }
            var hero = Targets.Hero;      // a hot seat: up he goes, no harm done
            if (hero != null && hero.pelvis != null && !hero.Frozen && !hero.Seated && Time.time > hotUntil && Flat(hero.pelvis.position - c).magnitude < 0.8f && hero.pelvis.position.y < 1.25f)
            {
                hotUntil = Time.time + 1.2f; Vector3 away = Flat(hero.pelvis.position - c); if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                if (GrabThrow.Instance != null) GrabThrow.Instance.Drop(null);
                Targets.Push(hero.pelvis, (away.normalized * 0.75f + Vector3.up).normalized * 8f); hero.SetFace("shock", 1.4f); Fx.Play("boing", c, 0.8f, 1.2f); Fx.Puff(hero.pelvis.position, UiKit.Hex("#6F7A8A"), 8);
            }
        }

        void Show(float dt)
        {
            shown = Mathf.Lerp(shown, Radius, 1f - Mathf.Exp(-5f * dt)); flare = Mathf.MoveTowards(flare, 0f, dt * 1.6f); lean = Mathf.MoveTowards(lean, 0f, dt * 1.1f);
            float t = Time.time, k = Mathf.InverseLerp(0f, 6.4f, shown), size = Lit ? Mathf.Lerp(0.42f, 1.28f, k) + flare * 0.35f : Mathf.Max(0f, k * 0.5f);
            for (int i = 0; i < tongues.Length; i++)
            {
                float w = Mathf.Sin(t * (7f + i * 2.3f) + i * 2f), h = Mathf.Sin(t * (9f + i * 1.7f) + i);
                tongues[i].localScale = Vector3.Scale(tongueSize[i], new Vector3(size * (1f + 0.07f * w), size * (1f + 0.13f * h), size * (1f - 0.07f * w)));
            }
            if (cam == null) cam = Camera.main;
            if (cam != null)      // the bright tongues always sit on the player's side; the whole flame leans with the wind
            {
                Vector3 f = Flat(cam.transform.position - transform.position); Quaternion face = f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(f) : Quaternion.identity;
                flames.rotation = Quaternion.AngleAxis((lean * 48f + 4f * Mathf.Sin(t * 3.1f)) * (lean > 0f ? 1f : 0.6f), Vector3.Cross(Vector3.up, lean > 0f && leanDir.sqrMagnitude > 0.1f ? leanDir : Vector3.right)) * face;
            }
            bool day = MapManager.Instance != null && MapManager.Instance.TimeOfDay == "day"; float flick = 1f + 0.07f * Mathf.Sin(t * 11f) + 0.05f * Mathf.Sin(t * 17.3f);
            Lamp.range = Mathf.Max(0.1f, shown * 1.75f + 1.2f); Lamp.intensity = shown < 0.05f ? 0f : (5f + 15f * k + flare * 8f) * flick * (day ? 0.25f : 1f); Lamp.enabled = shown > 0.05f;
            glow.localScale = Vector3.one * shown * 1.32f; glowMat.SetColor("_BaseColor", new Color(1f, 0.62f, 0.24f, (day ? 0.12f : 0.42f) * Mathf.Clamp01(shown)));
            ring.localScale = Vector3.one * Mathf.Max(0.01f, shown); ring.localRotation = Quaternion.Euler(0f, t * 4f, 0f); ringMat.SetColor("_BaseColor", new Color(1f, 0.8f, 0.42f, Lit ? drain > 0f ? 0.85f : 0.32f : 0f));
            if (crackle != null) crackle.volume = Lit ? 0.25f + 0.45f * k : 0f; if (crickets != null) crickets.volume = day ? 0f : 0.28f;
            if (Lit && t > nextSpark) { nextSpark = t + Random.Range(0.15f, 0.5f); Fx.Sparkle(transform.position + Vector3.up * (0.7f + size * 0.7f) + Random.insideUnitSphere * 0.25f, UiKit.Orange); }
        }
    }
}
