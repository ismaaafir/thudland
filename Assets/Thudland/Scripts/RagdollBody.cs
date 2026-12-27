// Thudland — the hero ragdoll: segment bodies, pose freeze/release, balance, face expressions, impact feedback.
// Balance: Thud stands by himself (each segment is turned toward its rest pose, a support force carries the hips at
// standing height). A grab, a hit, a blast or a disaster makes him limp; once he lies still he gets back up and turns
// his face to the player.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class RagdollBody : MonoBehaviour, IActivatable
    {
        public Rigidbody pelvis;
        public Renderer headRenderer;
        public AudioSource voice;
        public AudioClip[] thuds;

        readonly List<Rigidbody> bodies = new List<Rigidbody>();
        readonly Dictionary<string, Texture2D> faces = new Dictionary<string, Texture2D>();
        Material headMat;
        float faceUntil, lastThud;
        string idleFace = "grin";

        public IReadOnlyList<Rigidbody> Bodies => bodies;
        public bool Frozen { get; private set; }

        void Awake()
        {
            GetComponentsInChildren(true, bodies);
            if (headRenderer != null) headMat = headRenderer.material;   // instance so expressions don't touch the asset
            foreach (var n in new[] { "grin", "wow", "shock", "ouch", "dizzy" })
            {
                var t = Resources.Load<Texture2D>("Faces/face_" + n);
                if (t != null) faces[n] = t;
            }
            foreach (var rb in bodies)
            {
                var relay = rb.TryGetComponent<ImpactRelay>(out var ir) ? ir : rb.gameObject.AddComponent<ImpactRelay>();
                relay.owner = this;
            }
            SetFace(idleFace);
            float low = float.MaxValue;
            foreach (var r in GetComponentsInChildren<Renderer>()) low = Mathf.Min(low, r.bounds.min.y);
            if (pelvis != null) standHeight = Mathf.Max(0.3f, pelvis.position.y - low);
            var inv = Quaternion.Inverse(transform.rotation);
            foreach (var rb in bodies)
            {
                restRot[rb] = inv * rb.transform.rotation;
                if (pelvis != null) restPos[rb] = inv * (rb.transform.position - pelvis.transform.position);
                if (!rb.name.Contains("Leg") && rb != pelvis) upperMass += rb.mass;
            }
        }

        // ---------------- balance ----------------
        readonly Dictionary<Rigidbody, Quaternion> restRot = new Dictionary<Rigidbody, Quaternion>();
        readonly Dictionary<Rigidbody, Vector3> restPos = new Dictionary<Rigidbody, Vector3>();   // from the hips
        float upperMass, standHeight = 0.6f, limpUntil, strength, heading;
        bool held;
        public bool Seated;                                  // in a vehicle: DriveMode holds the pose
        public bool Standing => strength > 0.95f && !Frozen;

        /// <summary>Floppy for at least this long; afterwards he gets up as soon as he has come to rest.</summary>
        public void GoLimp(float seconds) { strength = 0f; limpUntil = Mathf.Max(limpUntil, Time.time + seconds); }

        float waveFrom, waveUntil, quiet;
        /// <summary>Raises an arm and waves for a moment (only while he stands).</summary>
        public void Wave(float seconds) { waveFrom = Time.time; waveUntil = Time.time + seconds; }

        void StandNow(float yaw) { strength = 1f; limpUntil = 0f; heading = yaw; }

        static readonly RaycastHit[] rays = new RaycastHit[16];
        float GroundDistance(Vector3 from, float max)
        {
            int n = Physics.RaycastNonAlloc(from, Vector3.down, rays, max, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = -1f;
            for (int i = 0; i < n; i++)
            {
                if (rays[i].collider.transform.IsChildOf(transform)) continue;
                if (best < 0f || rays[i].distance < best) best = rays[i].distance;
            }
            return best;
        }

        void FixedUpdate()
        {
            if (Seated && !Frozen && pelvis != null) HoldHead();
            if (Frozen || pelvis == null || Seated || held || Time.time < limpUntil) { strength = 0f; return; }
            float dt = Time.fixedDeltaTime, g = -Physics.gravity.y;
            float ground = GroundDistance(pelvis.position + Vector3.up * 0.2f, standHeight + 0.75f);
            if (ground < 0f) { strength = 0f; down = 0f; return; }       // in the air
            if (strength <= 0f)
            {
                down += dt; float loose = 1f + down * 4f;      // the longer he rolls about on the ground, the less it takes
                if (down < 0.9f && (pelvis.linearVelocity.sqrMagnitude > 2.4f * loose || pelvis.angularVelocity.sqrMagnitude > 16f * loose)) return;   // still tumbling
                down = 0f;
                Vector3 f = pelvis.rotation * Quaternion.Inverse(restRot[pelvis]) * Vector3.forward; f.y = 0f;
                heading = f.sqrMagnitude > 0.01f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : heading;
                SetFace("grin");
            }
            strength = Mathf.MoveTowards(strength, 1f, dt / 0.45f);
            float k = Mathf.SmoothStep(0f, 1f, strength);
            // turn to the player when he is looking away
            var cam = Camera.main;
            if (cam != null && strength > 0.9f)
            {
                Vector3 to = cam.transform.position - pelvis.position; to.y = 0f;
                float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(heading, want)) > 30f) turning = true;
                if (turning) { heading = Mathf.MoveTowardsAngle(heading, want, 160f * dt); if (Mathf.Abs(Mathf.DeltaAngle(heading, want)) < 3f) turning = false; }
            }
            // hips at standing height
            float h = ground - 0.2f, vy = pelvis.linearVelocity.y;
            float lift = Mathf.Clamp(g + (standHeight - h) * 70f - vy * 11f, 0f, 2.6f * g) * k * (TotalMass - upperMass);
            pelvis.AddForce(Vector3.up * lift, ForceMode.Force);
            // every segment toward its rest pose; a slow sway keeps him alive
            var yaw = Quaternion.Euler(0f, heading, 0f);
            float t = Time.time, wv = Mathf.Clamp01((t - waveFrom) / 0.35f) * Mathf.Clamp01((waveUntil - t) / 0.35f);
            foreach (var rb in bodies)
            {
                Quaternion rest = restRot[rb]; float side = restPos[rb].x < 0f ? -1f : 1f;      // which side of him it is on: outward is + on his right
                if (rb.name == "Head") rest = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3f, Mathf.Sin(t * 0.7f) * 7f, Mathf.Sin(t * 0.9f) * 4f) * rest;
                else if (rb.name == "Chest") rest = Quaternion.Euler(Mathf.Sin(t * 1.9f) * 1.5f, 0f, Mathf.Sin(t * 0.9f) * 1.5f) * rest;
                else if (rb.name.StartsWith("UpperArm")) rest = Quaternion.Euler(Mathf.Sin(t * 1.9f + 0.6f) * 5f, 0f, side * 9f) * rest;
                bool waving = wv > 0f && rb.name.Contains("Arm") && rb.name.EndsWith("R");
                if (waving) rest = Quaternion.Euler(0f, 0f, side * wv * (rb.name.StartsWith("Upper") ? 134f + 9f * Mathf.Sin(t * 11f) : 146f + 18f * Mathf.Sin(t * 11f - 0.5f))) * restRot[rb];
                Quaternion err = yaw * rest * Quaternion.Inverse(rb.rotation);
                if (err.w < 0f) err = new Quaternion(-err.x, -err.y, -err.z, -err.w);
                err.ToAngleAxis(out float deg, out Vector3 axis);
                if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) axis = Vector3.up;
                rb.AddTorque((axis * (deg * Mathf.Deg2Rad * 210f) - rb.angularVelocity * 21f) * k, ForceMode.Acceleration);
                Vector3 v = rb.linearVelocity;
                if (rb == pelvis || rb.name.Contains("Leg")) { v.y = 0f; rb.AddForce(-v * 5f * k, ForceMode.Acceleration); continue; }
                // chest, head and arms: weight carried, and drawn to their place above the hips (the head is a third of him)
                Vector3 off = pelvis.position + yaw * restPos[rb] - rb.position;
                if (waving) off *= 1f - wv;
                rb.AddForce((Vector3.up * g + Vector3.ClampMagnitude(off * 130f, 40f) - (v - pelvis.linearVelocity) * 14f) * k, ForceMode.Acceleration);
            }
        }
        bool turning; float down;

        /// <summary>In a car the head stays up and only nods with the ride; it is a third of him and would hang over the side.</summary>
        void HoldHead()
        {
            foreach (var rb in bodies)
            {
                float hold = rb.name == "Head" ? 1f : rb.name.Contains("Arm") ? 0.12f : 0f; if (hold <= 0f) continue;
                Quaternion err = pelvis.rotation * Quaternion.Inverse(restRot[pelvis]) * restRot[rb] * Quaternion.Inverse(rb.rotation);
                if (err.w < 0f) err = new Quaternion(-err.x, -err.y, -err.z, -err.w);
                err.ToAngleAxis(out float deg, out Vector3 axis); if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) continue;
                rb.AddTorque((axis * (deg * Mathf.Deg2Rad * 260f) - (rb.angularVelocity - pelvis.angularVelocity) * 26f) * hold, ForceMode.Acceleration);
                if (rb.name == "Head") rb.AddForce(-Physics.gravity * 0.8f, ForceMode.Acceleration);
            }
        }

        /// <summary>Kinematic, posed (title screen). Release() hands the body to physics.</summary>
        public void Freeze()
        {
            Frozen = true;
            foreach (var rb in bodies) { rb.isKinematic = true; }
        }

        public void Release(Vector3 kick)
        {
            Frozen = false;
            foreach (var rb in bodies)
            {
                rb.isKinematic = false;
                rb.linearVelocity = kick;
                rb.angularVelocity = Vector3.zero;
            }
            if (kick.magnitude > 2.5f) GoLimp(1f); else StandNow(transform.eulerAngles.y);
            SetFace("wow", 1.2f);
        }

        /// <summary>Snap every segment back to its rest pose at a new root position. Physics poses are written
        /// explicitly (and transforms synced) so no joint starts stretched: a stale physics pose made the old
        /// reset explode the ragdoll through the floor.</summary>
        public void ResetTo(IReadOnlyList<(Transform t, Vector3 p, Quaternion r)> rest, Vector3 pos, Quaternion rot, System.Action pose = null)
        {
            Freeze();
            foreach (var (tr, p, r) in rest) { tr.localPosition = p; tr.localRotation = r; }
            pose?.Invoke();
            transform.SetPositionAndRotation(pos, rot);
            Physics.SyncTransforms();
            foreach (var rb in bodies)
            {
                rb.position = rb.transform.position; rb.rotation = rb.transform.rotation;
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            }
            Frozen = false;
            StandNow(rot.eulerAngles.y);
            SetFace("wow", 1.2f);
        }

        /// <summary>Tap on Thud: a surprised hop with a little spin.</summary>
        public void Activate()
        {
            if (Frozen) return;
            GoLimp(0.7f);
            Vector3 dv = Vector3.up * 5.5f + Random.insideUnitSphere * 1.2f;
            AddImpulse(dv * TotalMass);
            if (pelvis != null) pelvis.AddTorque(Random.onUnitSphere * 6f, ForceMode.VelocityChange);
            SetFace("wow", 1f);
            Fx.Play("boing", pelvis != null ? pelvis.position : transform.position, 0.7f, Random.Range(1.1f, 1.3f));
        }

        public void AddImpulse(Vector3 impulse)
        {
            foreach (var rb in bodies) rb.AddForce(impulse * (rb.mass / TotalMass), ForceMode.Impulse);
        }

        float totalMass = -1f;
        public float TotalMass
        {
            get
            {
                if (totalMass < 0f) { totalMass = 0f; foreach (var rb in bodies) totalMass += rb.mass; }
                return Mathf.Max(totalMass, 0.01f);
            }
        }

        public void SetFace(string expr, float seconds = 0f)
        {
            if (headMat == null || !faces.TryGetValue(expr, out var tex)) return;
            headMat.SetTexture("_BaseMap", tex);
            headMat.mainTexture = tex;
            faceUntil = seconds > 0f ? Time.time + seconds : 0f;
        }

        public void SetGrabbed(bool grabbed)
        {
            held = grabbed;
            if (!grabbed) GoLimp(0.7f);
            idleFace = grabbed ? "wow" : "grin";
            if (faceUntil <= 0f) SetFace(idleFace);
        }

        void Update()
        {
            if (faceUntil > 0f && Time.time > faceUntil) { faceUntil = 0f; SetFace(idleFace); }
            if (!Standing || held || Seated) quiet = 0f;                 // left alone for a while: he waves at the player
            else if ((quiet += Time.deltaTime) > 7f) { quiet = Random.Range(-6f, 0f); Wave(2.4f); }
        }

        float lastBounce;
        /// <summary>The floppy body swallows a bounce, so the boost gives it to all parts at once: 78 % of the speed, back along the surface normal.</summary>
        void Bounce(Vector3 n, float into)
        {
            if (into < 3f || Time.time - lastBounce < 0.18f) return;
            lastBounce = Time.time; GoLimp(0.8f);
            foreach (var b in Bodies) if (!b.isKinematic) b.linearVelocity += n * Mathf.Max(0f, into * 0.78f - Vector3.Dot(b.linearVelocity, n));
        }

        internal void OnImpact(Collision c)
        {
            if (Frozen) return;
            float speed = c.relativeVelocity.magnitude;
            if (Boosts.Bouncy && speed > 3.5f && !Seated && c.contactCount > 0) Bounce(c.GetContact(0).normal, Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal)));
            if (speed > 4.5f) GoLimp(speed > 9f ? 0.8f : 0.4f);
            if (speed < 3f || Time.time - lastThud < 0.12f) return;
            lastThud = Time.time;
            if (voice != null && thuds != null && thuds.Length > 0)
            {
                voice.pitch = Random.Range(0.9f, 1.12f);
                voice.PlayOneShot(thuds[Random.Range(0, thuds.Length)], Mathf.Clamp01(speed / 14f));
            }
            if (!Seated) Fx.Knock(Hit.Point(c), speed);
            Haptics.Tap(speed > 10f);
            SetFace(speed > 11f ? "dizzy" : "ouch", speed > 11f ? 1.6f : 0.7f);
        }
    }

    /// <summary>Forwards collisions from each ragdoll segment to the owner.</summary>
    public sealed class ImpactRelay : MonoBehaviour
    {
        public RagdollBody owner;
        void OnCollisionEnter(Collision c) { if (owner != null) owner.OnImpact(c); }
    }

    public static class Haptics
    {
        public static bool Enabled = true;
        static int sdk = -1;
        public static void Tap(bool strong)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Enabled) return;
            try
            {
                if (sdk < 0) using (var v = new AndroidJavaClass("android.os.Build$VERSION")) sdk = v.GetStatic<int>("SDK_INT");
                if (sdk < 26) { Enabled = false; return; }
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vib == null) return;
                    using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var e = effect.CallStatic<AndroidJavaObject>("createOneShot", strong ? 28L : 12L, strong ? 200 : 90))
                        vib.Call("vibrate", e);
                }
            }
            catch { Enabled = false; }
#endif
        }
    }
}
