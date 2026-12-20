// Thudland — vehicles. A tap sends the go-kart or monster truck racing forward for a few seconds (the truck
// bounces over things); the rocket cart fires its booster. They keep themselves upright while driving.
// One-thumb steering arrives with the vehicle milestone; this is the "tap to go" toy behaviour.
using System.Collections;
using UnityEngine;

namespace Vibeskill.Thudland
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Vehicle : MonoBehaviour, IActivatable, IGrabListener
    {
        public enum Kind { Kart, Truck, Rocket }
        public Kind kind;
        public Transform[] wheels;
        public float wheelRadius = 0.3f;
        public Vector3 exhaust = new Vector3(0, 0.6f, -1f);    // local point for the rocket flame

        Rigidbody rb;
        float driveUntil;
        bool held;
        AudioSource engine;
        ParticleSystem flame;

        void Awake() { rb = GetComponent<Rigidbody>(); rb.centerOfMass = new Vector3(0, 0.12f, 0); }   // low: stable on turns

        bool hasDriver; float throttle, steer;
        public string dbg;
        public void SetDriver(bool on) { hasDriver = on; throttle = steer = 0f; driveUntil = 0f; if (!on) StopLoops(); }

        /// <summary>One-thumb control from DriveMode: throttle and steer in -1..1.</summary>
        public void DriveInput(float t, float s) { throttle = Mathf.Clamp(t, -1f, 1f); steer = Mathf.Clamp(s, -1f, 1f); }

        void StopLoops()
        {
            if (engine != null) Destroy(engine); engine = null;
            if (flame != null) { flame.Stop(); Destroy(flame.gameObject, 0.6f); } flame = null;
        }

        void FixedUpdate()
        {
            bool grounded = Physics.Raycast(rb.worldCenterOfMass, Vector3.down, 1.2f + wheelRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 fwd = transform.forward, right = transform.right;
            if (grounded)
            {
                // tyres: kill sideways slide, light rolling resistance
                float side = Vector3.Dot(rb.linearVelocity, right);
                rb.AddForce(-right * side * 5f, ForceMode.Acceleration);
            }
            dbg = $"g={grounded} thr={throttle:F2} v={rb.linearVelocity.magnitude:F1} drv={hasDriver} kin={rb.isKinematic} mass={rb.mass:F0} drag={rb.linearDamping:F2}";
            if (!hasDriver) return;
            float vF = Vector3.Dot(rb.linearVelocity, fwd);
            float accel = kind switch { Kind.Kart => 9f, Kind.Truck => 7f, _ => 12f };
            float top = kind switch { Kind.Kart => 9f, Kind.Truck => 7.5f, _ => 13f };
            if (grounded || kind == Kind.Rocket)
            {
                if (throttle > 0.05f && vF < top) rb.AddForce(Flat(fwd) * accel * throttle, ForceMode.Acceleration);
                else if (throttle < -0.05f) rb.AddForce(Flat(fwd) * accel * throttle * (vF > 0.5f ? 1.6f : 0.6f), ForceMode.Acceleration);  // brake, then reverse
                else rb.AddForce(-Flat(fwd) * vF * 0.6f, ForceMode.Acceleration);
            }
            if (grounded)
            {
                // tighter turns when slow, gentler when fast so it doesn't roll over
                float yawRate = steer * Mathf.Lerp(2.2f, 1.1f, Mathf.Clamp01(Mathf.Abs(vF) / top)) * Mathf.Clamp01(Mathf.Abs(vF) / 2.5f) * Mathf.Sign(vF == 0f ? 1f : vF);
                Vector3 av = rb.angularVelocity; av.y = Mathf.Lerp(av.y, yawRate, 0.25f); rb.angularVelocity = av;
            }
            Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
            rb.AddTorque(axis * 32f - new Vector3(rb.angularVelocity.x, 0, rb.angularVelocity.z) * 4f, ForceMode.Acceleration);   // anti-roll
            // sound and flame follow the throttle
            if (engine == null) { engine = Fx.Loop(gameObject, kind == Kind.Rocket ? "rocket" : "engine", 0.7f); if (engine != null && kind == Kind.Truck) engine.pitch = 0.75f; }
            if (engine != null) { engine.pitch = (kind == Kind.Truck ? 0.7f : 0.9f) + Mathf.Abs(vF) / top * 0.6f; engine.volume = (0.35f + 0.5f * Mathf.Abs(throttle)) * Fx.Volume; }
            if (kind == Kind.Rocket)
            {
                if (throttle > 0.2f && flame == null) flame = Fx.Stream(transform, exhaust, Vector3.back, true);
                else if (throttle <= 0.2f && flame != null) { flame.Stop(); Destroy(flame.gameObject, 0.6f); flame = null; }
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

        public void Activate()
        {
            if (held || hasDriver) return;
            if (DriveMode.Instance != null && !DriveMode.Active) { DriveMode.Instance.Enter(this); return; }
            bool starting = Time.time > driveUntil;
            driveUntil = Time.time + (kind == Kind.Rocket ? 2.6f : 3.5f);
            if (starting) StartCoroutine(Drive());
        }

        public void OnGrabbed(bool h, Vector3 v)
        {
            held = h;
            if (h) driveUntil = 0f;
            else if (v.sqrMagnitude > 0.01f) rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, v, 0.8f);
        }

        IEnumerator Drive()
        {
            // face roughly toward Thud so a tap gives a chase
            Vector3 aim = Targets.Aim(transform.position, transform.forward) - transform.position; aim.y = 0;
            engine = Fx.Loop(gameObject, kind == Kind.Rocket ? "rocket" : "engine", kind == Kind.Truck ? 0.9f : 0.7f);
            if (engine != null && kind == Kind.Truck) engine.pitch = 0.75f;
            if (kind == Kind.Rocket) { flame = Fx.Stream(transform, exhaust, Vector3.back, true); Fx.Play("pop", transform.position, 1f, 0.6f); }
            while (Time.time < driveUntil && !held)
            {
                yield return new WaitForFixedUpdate();
                bool grounded = Physics.Raycast(rb.worldCenterOfMass, Vector3.down, 1.2f + wheelRadius, ~0, QueryTriggerInteraction.Ignore);
                Vector3 fwd = transform.forward; Vector3 flat = new Vector3(fwd.x, 0, fwd.z).normalized;
                // steer gently toward the aim while on the ground
                if (grounded && aim.sqrMagnitude > 0.1f)
                {
                    float yawErr = Vector3.SignedAngle(flat, aim.normalized, Vector3.up);
                    rb.AddTorque(Vector3.up * Mathf.Clamp(yawErr * 0.04f, -2f, 2f), ForceMode.VelocityChange);
                    aim = Vector3.Lerp(aim, Vector3.zero, 0.02f);   // stop steering after a second
                }
                float accel = kind switch { Kind.Kart => 14f, Kind.Truck => 10f, _ => 22f };
                float top = kind switch { Kind.Kart => 13f, Kind.Truck => 10f, _ => 20f };
                if ((grounded || kind == Kind.Rocket) && Vector3.Dot(rb.linearVelocity, fwd) < top)
                    rb.AddForce((kind == Kind.Rocket ? fwd : flat) * accel, ForceMode.Acceleration);
                if (kind == Kind.Truck && grounded && Random.value < 0.02f) rb.AddForce(Vector3.up * 4f, ForceMode.VelocityChange);   // monster bounce
                // self-righting
                Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
                rb.AddTorque(axis * 18f - rb.angularVelocity * 2f * (grounded ? 1f : 0.3f), ForceMode.Acceleration);
            }
            if (engine != null) Destroy(engine);
            if (flame != null) { flame.Stop(); Destroy(flame.gameObject, 0.6f); }
        }

        void Update()
        {
            if (wheels == null || wheels.Length == 0) return;
            float v = Vector3.Dot(rb.linearVelocity, transform.forward);
            float deg = v / Mathf.Max(wheelRadius, 0.05f) * Mathf.Rad2Deg * Time.deltaTime;
            foreach (var w in wheels) if (w != null) w.Rotate(Vector3.right, deg, Space.Self);
        }

        Vector3 lastVel;
        void LateUpdate() { if (rb != null) lastVel = rb.linearVelocity; }

        void OnCollisionEnter(Collision c)
        {
            float s = c.relativeVelocity.magnitude;
            // a hard head-on hit with Thud aboard throws him out (floor landings and small bumps don't)
            if (hasDriver && s > 6.5f && (c.rigidbody == null || c.rigidbody.mass > 40f) && c.contactCount > 0 && Mathf.Abs(c.GetContact(0).normal.y) < 0.6f && DriveMode.Active)
            { DriveMode.Instance.Crash(lastVel); return; }
            if (s < 4f || c.rigidbody == null) return;
            if (Time.time < driveUntil)
            {
                Vector3 away = c.rigidbody.worldCenterOfMass - rb.worldCenterOfMass; away.y = 0;
                Targets.Push(c.rigidbody, (away.normalized + Vector3.up * 0.6f).normalized * Mathf.Min(s * 0.8f, 14f));
            }
            if (s > 7f) Fx.Shake(0.12f);
        }
    }
}
