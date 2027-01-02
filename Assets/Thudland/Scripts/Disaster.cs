// Thudland — the four disasters (binding launch set). One runs at a time; starting another replaces it.
// Tornado: a candy-striped funnel wanders toward Thud, lifting and spinning everything near it.
// Tsunami: a curling wave sweeps across the play area toward the camera and carries everything along.
// Meteor rain: hot rocks whistle down around (and onto) Thud and blast what they hit.
// Black hole: a spinning disc hovers overhead, pulls everything into orbit, then spits it all out.
// Visual meshes come from Resources/Disasters/<id> (built by Editor/ThudlandItems.cs); forces are accelerations
// on every non-kinematic rigidbody in range, so heavy and light things move alike and nothing is destroyed.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class Disaster : MonoBehaviour
    {
        public enum Kind { Tornado, Tsunami, MeteorRain, BlackHole }
        public static Disaster Current { get; private set; }
        public static System.Action<string> OnStarted;
        /// <summary>For the camera: a tornado or black hole is running, and where its middle is.</summary>
        public static bool Showing => Current != null && (Current.kind == Kind.Tornado || Current.kind == Kind.BlackHole);
        /// <summary>Wind, water and a hole in the sky are bad for a campfire; hot rocks are not.</summary>
        public bool BlowsOut => kind != Kind.MeteorRain;
        public static bool Overhead => Current != null && Current.kind == Kind.BlackHole;
        public static Vector3 Point => Current == null ? Vector3.zero : Current.transform.position + (Current.kind == Kind.Tornado ? Vector3.up * 2f : Vector3.zero);

        Kind kind;
        float started, duration;
        Transform visual;
        AudioSource loop;
        Vector3 dir;                                  // tsunami travel / tornado drift
        static readonly Collider[] buf = new Collider[160];
        const float CrestAhead = 2.2f;                // the wave model's curl sits this far ahead of its origin (x1.2 depth)
        readonly HashSet<Rigidbody> touched = new HashSet<Rigidbody>();
        readonly HashSet<Object> stunned = new HashSet<Object>();

        public static void Begin(string id)
        {
            if (Current != null) Current.Stop(false);
            var go = new GameObject("Disaster_" + id);
            var d = go.AddComponent<Disaster>();
            d.kind = id switch { "tornado" => Kind.Tornado, "tsunami" => Kind.Tsunami, "meteor_rain" => Kind.MeteorRain, _ => Kind.BlackHole };
            Current = d;
            Progress.AddXp(6f);
            OnStarted?.Invoke(id);
        }

        static Vector3 HeroPos => Targets.Hero != null && Targets.Hero.pelvis != null ? Targets.Hero.pelvis.position : Vector3.zero;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }
        static Vector3 CamFwd => Camera.main != null ? Flat(Camera.main.transform.forward) : Vector3.forward;

        Transform Visual(string id)
        {
            var prefab = Resources.Load<GameObject>("Disasters/" + id);
            if (prefab == null) return new GameObject(id).transform;
            return Instantiate(prefab, transform).transform;
        }

        void Start()
        {
            started = Time.time;
            switch (kind)
            {
                case Kind.Tornado:
                    duration = 12f;
                    transform.position = Targets.Clamp(HeroPos + Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * CamFwd * 4.5f);
                    visual = Visual("tornado");
                    Swirl(0.9f, 0.5f, 0.42f, 34, UiKit.Hex("#EADFC9"), Color.white, true);      // dust skirt
                    Swirl(1.7f, 3.0f, 0.15f, 26, UiKit.Hex("#9A6A45"), UiKit.Yellow, false);    // twigs and bits in the funnel
                    loop = Fx.Loop(gameObject, "wind", 0.9f);
                    StartCoroutine(Dust());
                    break;
                case Kind.Tsunami:
                    duration = 6.5f;
                    dir = -CamFwd;                                         // from beyond Thud toward the camera
                    transform.position = Targets.Clamp(HeroPos) - dir * 9f;
                    transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                    transform.rotation = Quaternion.LookRotation(-dir);   // the curl faces the model's -Z
                    visual = Visual("tsunami");
                    visual.localScale = new Vector3(1f, 1.7f, 1.2f);       // taller than Thud: reads as a wall of water
                    Foam(new Vector3(0f, 2.75f, -CrestAhead - 0.3f), 0.62f, 110, 0.12f);    // foam rolling along the lip
                    Foam(new Vector3(0f, 4.35f, -CrestAhead + 1.6f), 0.34f, 60, 0.7f);    // spray off the top
                    Foam(new Vector3(0f, 0.3f, -CrestAhead - 1.15f), 0.8f, 60, 0.15f);    // churn at its foot
                    Fx.Play("wave", HeroPos, 1f);
                    break;
                case Kind.MeteorRain:
                    duration = 10f;
                    transform.position = HeroPos;
                    StartCoroutine(Meteors());
                    break;
                case Kind.BlackHole:
                    duration = 8f;
                    transform.position = Targets.Clamp(HeroPos + CamFwd * 2.5f) + Vector3.up * 3.4f;
                    visual = Visual("black_hole");
                    loop = Fx.Loop(gameObject, "hum", 1f);
                    Fx.Play("implode", transform.position, 0.8f);
                    break;
            }
            if (visual != null) StartCoroutine(Grow(visual));
        }

        /// <summary>Particles that circle the tornado while they climb.</summary>
        void Swirl(float radius, float climb, float size, int rate, Color a, Color b, bool soft)
        {
            var go = new GameObject("Swirl"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * (soft ? size * 0.7f : 0.15f); go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.startLifetime = soft ? 1.3f : 2.1f; main.startSpeed = 0f; main.maxParticles = 120;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.5f); main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius; sh.radiusThickness = 0.35f;
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.orbitalX = v.orbitalY = new ParticleSystem.MinMaxCurve(0f); v.orbitalZ = new ParticleSystem.MinMaxCurve(5.5f); v.radial = new ParticleSystem.MinMaxCurve(soft ? 0.9f : 0.35f);
            v.x = v.y = new ParticleSystem.MinMaxCurve(0f); v.z = new ParticleSystem.MinMaxCurve(climb);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(5f);
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) }); col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = soft ? Fx.SoftMaterial : Fx.SolidMaterial;
            ps.Play();
        }

        /// <summary>A line of white foam blobs across the wave (local position on the wave).</summary>
        void Foam(Vector3 at, float size, int rate, float up)
        {
            var go = new GameObject("Foam"); go.transform.SetParent(transform, false); go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f); main.startSpeed = 0f; main.maxParticles = 160; main.prewarm = true; main.loop = true;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size * 1.25f); main.startColor = new ParticleSystem.MinMaxGradient(Color.white, UiKit.Hex("#D9F4FF"));
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(13f, 0.35f, 0.5f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); v.y = new ParticleSystem.MinMaxCurve(-0.2f, up * 2f); v.z = new ParticleSystem.MinMaxCurve(-1.4f, -0.3f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.35f, 1f), new Keyframe(1, 0.2f)));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Fx.BlobMaterial;
            ps.Play();
        }

        IEnumerator Grow(Transform v)
        {
            Vector3 s = v.localScale;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.6f) { v.localScale = s * Mathf.SmoothStep(0.05f, 1f, k); yield return null; }
            v.localScale = s;
        }

        void Update()
        {
            float t = Time.time - started;
            if (t > duration) { Stop(true); return; }
            float fadeOut = Mathf.Clamp01((duration - t) / 0.6f);
            switch (kind)
            {
                case Kind.Tornado:
                    Vector3 to = Flat(HeroPos - transform.position);
                    Vector3 drift = (to + Quaternion.Euler(0, 90, 0) * to * Mathf.Sin(t * 0.9f)).normalized;
                    transform.position = Targets.Clamp(transform.position + drift * Mathf.Lerp(1.7f, 4.2f, (Vector3.ProjectOnPlane(HeroPos - transform.position, Vector3.up).magnitude - 3f) / 5f) * Time.deltaTime);
                    if (visual != null)
                    {
                        visual.Rotate(Vector3.up, 260f * Time.deltaTime, Space.World);
                        visual.localScale = Vector3.one * fadeOut * (1f + 0.04f * Mathf.Sin(t * 9f));
                        visual.localPosition = new Vector3(Mathf.Sin(t * 2.3f) * 0.15f, 0, Mathf.Cos(t * 1.7f) * 0.15f);
                    }
                    if (loop != null) loop.volume = 0.9f * fadeOut * Fx.Volume;
                    break;
                case Kind.Tsunami:
                    transform.position += dir * 3.3f * Time.deltaTime;
                    if (visual != null) visual.localScale = new Vector3(1f, 1.7f * Mathf.Clamp01((duration - t) / 1.2f), 1.2f);
                    if (Random.value < 0.35f) Fx.Splash(transform.position + transform.right * Random.Range(-6f, 6f) + Vector3.up * 3.6f + dir * (CrestAhead - 0.3f));
                    break;
                case Kind.BlackHole:
                    if (visual != null)
                    {
                        visual.Rotate(Vector3.up, 140f * Time.deltaTime, Space.Self);
                        visual.localScale = Vector3.one * fadeOut * (1f + 0.06f * Mathf.Sin(t * 6f));
                    }
                    if (Random.value < 0.3f) Fx.Sparkle(transform.position + Random.onUnitSphere * 2.2f, UiKit.Yellow);
                    break;
            }
        }

        void FixedUpdate()
        {
            float t = Time.time - started;
            switch (kind)
            {
                case Kind.Tornado: Field(transform.position + Vector3.up * 3f, 6f, TornadoForce); break;
                case Kind.Tsunami: Field(transform.position + Vector3.up * 1.5f + dir * 0.5f, 7.5f, WaveForce); break;
                case Kind.BlackHole: Field(transform.position, 13f, HoleForce); break;
            }
        }

        void Field(Vector3 c, float radius, System.Action<Rigidbody> force)
        {
            int n = Physics.OverlapSphereNonAlloc(c, radius, buf, ~0, QueryTriggerInteraction.Ignore);
            touched.Clear();
            for (int i = 0; i < n; i++)
            {
                var rb = buf[i].attachedRigidbody;
                if (rb == null || rb.isKinematic || !touched.Add(rb)) continue;
                force(rb);
                Stun(rb);
            }
        }

        /// <summary>Animals go floppy and Thud looks amazed while a disaster has hold of them.</summary>
        void Stun(Rigidbody rb)
        {
            var living = rb.GetComponentInParent<IKnock>();
            if (living != null && stunned.Add(living as Component)) living.Stun(duration - (Time.time - started) + 1f);
            var hero = rb.GetComponentInParent<RagdollBody>();
            if (hero != null) hero.GoLimp(1.2f);
            if (hero != null && Random.value < 0.02f) hero.SetFace(Random.value < 0.6f ? "shock" : "dizzy", 1f);
        }

        void TornadoForce(Rigidbody rb)
        {
            Vector3 p = rb.worldCenterOfMass, c = transform.position;
            Vector3 radial = p - c; radial.y = 0; float r = radial.magnitude;
            if (r > 4.8f || p.y > 8f) return;
            float k = 1f - r / 4.8f;
            Vector3 n = r > 0.01f ? radial / r : Vector3.right;
            Vector3 tangent = Vector3.Cross(Vector3.up, n);
            float lift = p.y < 5.5f ? 17f + 6f * k : 4f;                   // carry up to ~6 m, then let it orbit and fling
            float grip = Mathf.Clamp01(k * 1.7f);
            rb.AddForce(tangent * (13f * k + 4f) - n * (12f * grip) + Vector3.up * lift * grip, ForceMode.Acceleration);
            rb.AddTorque(Vector3.up * 3f * k, ForceMode.Acceleration);
        }

        void WaveForce(Rigidbody rb)
        {
            Vector3 p = rb.worldCenterOfMass;
            float s = Vector3.Dot(p - transform.position, dir) - CrestAhead;   // + ahead of the crest, - behind it
            if (s > 0.7f || s < -5f || p.y > 5f) return;
            float crest = Mathf.Clamp01(1f - Mathf.Abs(s + 0.4f) / 2.5f);
            Vector3 v = rb.linearVelocity;
            float along = Vector3.Dot(v, dir);
            Vector3 push = dir * Mathf.Max(0f, 5.2f - along) * 7f + Vector3.up * (9f + 11f * crest);
            rb.AddForce(push, ForceMode.Acceleration);
            rb.linearVelocity = Vector3.Lerp(v, Vector3.Project(v, dir) + Vector3.up * v.y, 0.04f);   // water drag across the wave
        }

        void HoleForce(Rigidbody rb)
        {
            Vector3 to = transform.position - rb.worldCenterOfMass; float d = to.magnitude;
            if (d < 0.01f) return;
            Vector3 n = to / d;
            Vector3 swirl = Vector3.Cross(Vector3.up, n).normalized;
            float pull = d > 1.6f ? 26f * (1f - Mathf.Clamp01(d / 13f)) + 7f : -4f;   // hold things in a ring, don't crush them
            rb.AddForce(n * pull + swirl * 10f * Mathf.Clamp01(1.2f - d / 13f) - Physics.gravity * 0.75f, ForceMode.Acceleration);
            rb.linearVelocity *= 0.995f;
        }

        // ---------------- meteor rain ----------------
        IEnumerator Meteors()
        {
            while (Time.time - started < duration - 1f)
            {
                Vector3 target = Random.value < 0.3f ? HeroPos : Targets.Clamp(HeroPos + CamFwd * Random.Range(-0.5f, 8f) + Vector3.Cross(Vector3.up, CamFwd) * Random.Range(-3.5f, 3.5f));      // where the player is looking
                target.y = 0f;
                StartCoroutine(Meteor(target));
                yield return new WaitForSeconds(Random.Range(0.16f, 0.32f));
            }
        }

        IEnumerator Meteor(Vector3 target)
        {
            Vector3 from = target + new Vector3(Random.Range(-4f, 4f), 8.6f, Random.Range(-4f, 4f));   // under the 9.5 m play ceiling
            var rock = Visual("meteor");
            rock.position = from; rock.rotation = Random.rotation;
            rock.localScale *= Random.Range(0.7f, 1.2f);
            var trail = Fx.Stream(rock, Vector3.zero, Vector3.up, true);
            GrabFx.Comet(rock);
            Fx.Play("whistle", from, 0.45f, Random.Range(0.9f, 1.15f));
            Vector3 v = (target - from) / 0.95f;
            Vector3 spin = Random.onUnitSphere * 360f;
            float t = 0f;
            while (t < 2f)
            {
                t += Time.deltaTime;
                Vector3 step = v * Time.deltaTime;
                if (Physics.Raycast(rock.position, v.normalized, out var hit, step.magnitude + 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { rock.position = hit.point; break; }
                rock.position += step;
                rock.Rotate(spin * Time.deltaTime, Space.World);
                if (rock.position.y < -1f) break;
                yield return null;
            }
            Vector3 c = rock.position;
            if (trail != null) { trail.transform.SetParent(null); trail.Stop(); Destroy(trail.gameObject, 0.6f); }
            Destroy(rock.gameObject);
            Fx.Puff(c, UiKit.Hex("#A7B0BC"), 10); Fx.Sparkle(c, UiKit.Orange); Fx.Sparkle(c + Vector3.up * 0.3f, UiKit.Yellow);
            Fx.Play("impact", c, 0.9f, Random.Range(0.9f, 1.1f)); Fx.Shake(0.18f);
            int n = Physics.OverlapSphereNonAlloc(c, 3f, buf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = buf[i].attachedRigidbody; if (rb == null) continue;
                Vector3 away = rb.worldCenterOfMass - c; float d = Mathf.Max(away.magnitude, 0.3f);
                Targets.Push(rb, (away / d + Vector3.up * 0.9f).normalized * (5f + 7f * (1f - Mathf.Clamp01(d / 3f))));
                buf[i].GetComponentInParent<Breakable>()?.Break(away / d * 5f);
            }
        }

        IEnumerator Dust()
        {
            while (true)
            {
                Fx.Puff(transform.position + Random.insideUnitSphere * 1.2f + Vector3.up * 0.2f, UiKit.Hex("#EADFC9"), 3);
                yield return new WaitForSeconds(0.12f);
            }
        }

        public void Stop(bool natural)
        {
            if (kind == Kind.BlackHole)
            {
                // spit everything out
                int n = Physics.OverlapSphereNonAlloc(transform.position, 6f, buf, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var rb = buf[i].attachedRigidbody; if (rb == null) continue;
                    Vector3 away = rb.worldCenterOfMass - transform.position;
                    Targets.Push(rb, (away.normalized + Vector3.up * 0.3f).normalized * 12f);
                }
                Fx.Boom(transform.position); Fx.Play("implode", transform.position, 1f); Fx.Shake(0.4f);
            }
            if (Current == this) Current = null;
            Destroy(gameObject);
        }
    }
}
