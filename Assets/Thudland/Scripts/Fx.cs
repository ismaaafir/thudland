// Thudland — juice: pooled one-shot particle bursts (confetti, puff, splash, boom, sparkle), looping emitters
// for blowers/rockets, pooled 3D sounds from Resources/Sfx, and camera shake. Everything is built in code from
// one URP particle material (Resources/Fx/Particle) so the shader is guaranteed to be in the build.
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public static class Fx
    {
        static Material solid, soft, blob, star;
        static readonly Color[] Party = { UiKit.Orange, UiKit.Teal, UiKit.Yellow, UiKit.Hex("#FF5F2E"), UiKit.Cream };
        static readonly Dictionary<string, Queue<ParticleSystem>> pools = new Dictionary<string, Queue<ParticleSystem>>();

        public static Material SoftMaterial { get { EnsureMats(); return soft; } }
        public static Material SolidMaterial { get { EnsureMats(); return solid; } }
        /// <summary>Crisp round blob with a light-blue lower edge (foam).</summary>
        public static Material BlobMaterial
        {
            get
            {
                EnsureMats(); if (blob != null) return blob;
                blob = new Material(solid); const int N = 96; var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * N / 2f) / (N / 2f), l = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N * 0.46f, N * 0.6f)) / (N / 2f);
                    var c = Color.Lerp(Color.white, UiKit.Hex("#BFE6F7"), Mathf.SmoothStep(0f, 1f, (l - 0.72f) * 4f)); c.a = Mathf.Clamp01((0.96f - d) * 24f); px[y * N + x] = c;
                }
                tex.SetPixels32(px); tex.Apply(true, true); blob.SetTexture("_BaseMap", tex); blob.mainTexture = tex; return blob;
            }
        }

        /// <summary>Round-cornered five-point star with a darker rim (hard knocks).</summary>
        static Material StarMaterial
        {
            get
            {
                EnsureMats(); if (star != null) return star;
                star = new Material(solid); const int N = 96; var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - N / 2f, y + 0.5f - N / 2f) / (N / 2f);
                    float a = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(p.x, p.y) / (Mathf.PI * 0.4f) + 0.5f, 1f) - 0.5f) * Mathf.PI * 0.4f;      // angle from the nearest point of the star
                    Vector2 q = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * p.magnitude, tip = new Vector2(0f, 0.86f), dent = new Vector2(Mathf.Sin(0.6283f), Mathf.Cos(0.6283f)) * 0.42f, e = dent - tip;
                    float d = (e.x * (q.y - tip.y) - e.y * (q.x - tip.x)) / e.magnitude;      // under 0: outside the edge
                    var c = Color.Lerp(UiKit.Hex("#D98A1E"), Color.white, Mathf.Clamp01((-d - 0.05f) * 16f)); c.a = Mathf.Clamp01((-d + 0.06f) * 24f); px[y * N + x] = c;
                }
                tex.SetPixels32(px); tex.Apply(true, true); star.SetTexture("_BaseMap", tex); star.mainTexture = tex; return star;
            }
        }

        static void EnsureMats()
        {
            if (solid != null) return;
            var baseMat = Resources.Load<Material>("Fx/Particle");
            solid = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            soft = new Material(solid);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)) / 32f;
                px[y * 64 + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(1f - d * d) * Mathf.Clamp01((1f - d) * 3f)));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            soft.SetTexture("_BaseMap", tex); soft.mainTexture = tex;
        }

        static ParticleSystem Make(string kind)
        {
            EnsureMats();
            var go = new GameObject("Fx_" + kind);
            Object.DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200; main.stopAction = ParticleSystemStopAction.Callback;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0;
            var shape = ps.shape; shape.enabled = true;
            var col = ps.colorOverLifetime; col.enabled = true;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = kind == "confetti" ? solid : kind == "star" ? StarMaterial : soft;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            var fade = new Gradient(); fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                                                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = fade;
            switch (kind)
            {
                case "confetti":
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f); main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
                    main.startSize3D = true; main.startSizeX = new ParticleSystem.MinMaxCurve(0.07f, 0.12f); main.startSizeY = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
                    main.startSizeZ = 1f; main.startRotation3D = true; main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
                    main.gravityModifier = 0.55f;
                    var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
                    rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
                    var noise = ps.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 0.6f;
                    var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 2.2f;
                    shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 28f; shape.radius = 0.08f;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.8f));
                    break;
                case "puff":
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); main.gravityModifier = -0.05f;
                    shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.2f;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.5f, 1, 1.4f));
                    break;
                case "splash":
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f); main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f); main.gravityModifier = 1.1f;
                    shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = 0.15f;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.3f));
                    break;
                case "boom":
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f); main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); main.gravityModifier = -0.1f;
                    shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.4f;
                    var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.drag = 4f;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.6f, 1, 1.6f));
                    break;
                case "star":
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f); main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 4.6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.46f); main.gravityModifier = 0.5f; main.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                    shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = 0.25f;
                    var turn = ps.rotationOverLifetime; turn.enabled = true; turn.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
                    var slow = ps.limitVelocityOverLifetime; slow.enabled = true; slow.drag = 3f;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.18f, 1.15f), new Keyframe(0.7f, 1f), new Keyframe(1, 0f)));
                    break;
                case "sparkle":
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                    shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.1f;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
                    break;
            }
            go.AddComponent<FxReturn>().Init(kind);
            return ps;
        }

        internal static void Return(string kind, ParticleSystem ps)
        {
            ps.gameObject.SetActive(false);
            if (!pools.TryGetValue(kind, out var q)) pools[kind] = q = new Queue<ParticleSystem>();
            q.Enqueue(ps);
        }

        static ParticleSystem Get(string kind)
        {
            if (pools.TryGetValue(kind, out var q) && q.Count > 0) { var p = q.Dequeue(); if (p != null) { p.gameObject.SetActive(true); return p; } }
            return Make(kind);
        }

        static void Burst(string kind, Vector3 pos, Vector3 dir, int count, Color a, Color b)
        {
            var ps = Get(kind);
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.up));
            var main = ps.main; main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            ps.Emit(count);
            ps.Play();
        }

        public static void Confetti(Vector3 pos, Vector3 dir, int count = 70)
        {
            var ps = Get("confetti");
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.up));
            var main = ps.main;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Party[0], 0f), new GradientColorKey(Party[1], 0.33f), new GradientColorKey(Party[2], 0.66f), new GradientColorKey(Party[3], 1f) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            ps.Emit(count); ps.Play();
        }

        public static void Puff(Vector3 pos, Color c, int count = 10) => Burst("puff", pos, Vector3.up, count, c, Color.Lerp(c, Color.white, 0.5f));
        public static void Splash(Vector3 pos) => Burst("splash", pos, Vector3.up, 34, UiKit.Teal, UiKit.Hex("#BFEAFF"));
        public static void Sparkle(Vector3 pos, Color c) => Burst("sparkle", pos, Vector3.up, 8, c, Color.white);
        /// <summary>Thud lands or is hit: dust, and with a hard knock stars, a kick of the camera and a blink of slow motion.</summary>
        static float lastKnock = -9f;
        public static void Knock(Vector3 pos, float speed)
        {
            Burst("puff", pos + Vector3.up * 0.1f, Vector3.up, speed > 9f ? 7 : 3, UiKit.Cream, Color.white);
            if (speed < 7f || Time.unscaledTime - lastKnock < 0.35f) return;
            lastKnock = Time.unscaledTime;
            Burst("star", pos + Vector3.up * 0.25f, Vector3.up, speed > 11f ? 8 : 5, UiKit.Yellow, UiKit.Hex("#FFE98A"));
            Shake(Mathf.Clamp((speed - 5f) * 0.018f, 0.04f, 0.2f));
            if (speed > 11f && Disaster.Current == null && CameraRig.Instance != null) CameraRig.Instance.Blink(0.06f);
        }

        public static void Boom(Vector3 pos)
        {
            Burst("boom", pos, Vector3.up, 26, UiKit.Yellow, UiKit.Orange);
            Burst("puff", pos, Vector3.up, 16, UiKit.Cream, UiKit.Hex("#EADFC9"));
            Confetti(pos + Vector3.up * 0.2f, Vector3.up, 110);
        }

        /// <summary>Continuous stream (blower air, rocket flame) parented to a transform; stop with Destroy.</summary>
        public static ParticleSystem Stream(Transform parent, Vector3 localPos, Vector3 localDir, bool flame)
        {
            EnsureMats();
            var go = new GameObject(flame ? "Flame" : "Air");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos; go.transform.localRotation = Quaternion.LookRotation(localDir);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = false;
            main.startLifetime = flame ? 0.35f : 0.5f; main.startSpeed = flame ? 7f : 12f;
            main.startSize = new ParticleSystem.MinMaxCurve(flame ? 0.25f : 0.12f, flame ? 0.5f : 0.28f);
            main.startColor = flame ? new ParticleSystem.MinMaxGradient(UiKit.Yellow, UiKit.Orange)
                                    : new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, 0.55f), new Color(0.75f, 0.92f, 1f, 0.45f));
            var em = ps.emission; em.rateOverTime = flame ? 60 : 45;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = flame ? 10f : 16f; sh.radius = 0.05f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var fade = new Gradient(); fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                                                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = fade;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, flame ? 1f : 0.6f, 1, flame ? 0.2f : 1.6f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = soft;
            ps.Play();
            return ps;
        }

        // ---------------- sound ----------------
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource[] voices;
        static int next;
        public static float Volume = 1f;

        public static AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var c)) clips[name] = c = Resources.Load<AudioClip>("Sfx/" + name);
            return c;
        }

        public static void Play(string name, Vector3 pos, float vol = 1f, float pitch = 1f)
        {
            var c = Clip(name); if (c == null || Volume <= 0f) return;
            if (voices == null)
            {
                var host = new GameObject("FxVoices"); Object.DontDestroyOnLoad(host);
                voices = new AudioSource[10];
                for (int i = 0; i < voices.Length; i++)
                {
                    var g = new GameObject("v" + i); g.transform.SetParent(host.transform);
                    var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0.35f; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Linear; s.maxDistance = 60f;
                    voices[i] = s;
                }
            }
            var v = voices[next = (next + 1) % voices.Length];
            v.transform.position = pos; v.pitch = pitch * Random.Range(0.95f, 1.05f); v.volume = vol * Volume; v.clip = c; v.Play();
        }

        public static void PlayUi(string name) { var cam = Camera.main; Play(name, cam != null ? cam.transform.position : Vector3.zero, 0.8f); }

        /// <summary>Looping sound on an object; returns the source so the caller can stop it.</summary>
        public static AudioSource Loop(GameObject host, string name, float vol = 0.8f)
        {
            var c = Clip(name); if (c == null) return null;
            var s = host.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.spatialBlend = 0.4f; s.volume = vol * Volume; s.dopplerLevel = 0f; s.Play();
            return s;
        }

        public static void Shake(float amount) { if (CameraRig.Instance != null) CameraRig.Instance.Shake(amount); }
    }

    sealed class FxReturn : MonoBehaviour
    {
        string kind; ParticleSystem ps;
        public void Init(string k) { kind = k; ps = GetComponent<ParticleSystem>(); }
        void OnParticleSystemStopped() { Fx.Return(kind, ps); }
    }
}
