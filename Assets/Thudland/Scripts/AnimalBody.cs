// Thudland — animals as active ragdolls (same toy construction as Thud: rigid segments + ball joints).
// Standing: joint drives hold the rest pose, a support force carries the body at its standing height and an
// upright torque keeps it level; legs swing in a trot while it moves. A hard hit, a grab or an explosion
// switches the drives off (floppy) for a moment, then it gets back up. Tap: the bull charges at Thud,
// the goat leaps to headbutt, the ostrich sprints circles around him. Between taps they wander and graze.
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class AnimalBody : MonoBehaviour, IActivatable, IGrabListener, IKnock
    {
        public enum Kind { Bull, Goat, Ostrich }
        public Kind kind;
        public Rigidbody body;
        public Rigidbody[] parts;
        public ConfigurableJoint[] joints;
        public float[] baseSpring;
        public ConfigurableJoint[] upperLegs, lowerLegs;
        public float[] legPhase;
        public ConfigurableJoint head;
        public float standHeight = 0.8f;          // body origin height above the ground when standing
        public string voice = "bull";

        enum Mode { Wander, Act, Knocked, Held }
        Mode mode = Mode.Wander;
        float modeUntil, nextWander, phase, drive = 1f, lastVoice, lastBump;
        Vector3 moveDir; float moveSpeed;
        float totalMass = -1f;

        public float TotalMass
        {
            get { if (totalMass < 0f) { totalMass = 0f; foreach (var p in parts) if (p != null) totalMass += p.mass; } return Mathf.Max(totalMass, 0.1f); }
        }

        void Awake()
        {
            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) for (int j = i + 1; j < cols.Length; j++) Physics.IgnoreCollision(cols[i], cols[j]);
            foreach (var p in parts) if (p != null) (p.TryGetComponent<AnimalPart>(out var ap) ? ap : p.gameObject.AddComponent<AnimalPart>()).owner = this;
            nextWander = Time.time + Random.Range(1f, 3f);
            moveDir = transform.forward;
        }

        // ---------------- control ----------------
        public void Activate()
        {
            if (mode == Mode.Knocked || mode == Mode.Held) return;
            mode = Mode.Act;
            Say(1f);
            Vector3 to = Flat(Targets.Aim(body.position, body.transform.forward) - body.position);
            switch (kind)
            {
                case Kind.Bull: moveDir = to.normalized; moveSpeed = 7.5f; modeUntil = Time.time + 2.6f; break;
                case Kind.Goat:
                    moveDir = to.normalized; moveSpeed = 3.5f; modeUntil = Time.time + 1.3f;
                    float ft = Mathf.Clamp(to.magnitude / 7.5f, 0.3f, 0.75f);                        // a leap that lands on the target
                    Vector3 leap = moveDir * Mathf.Min(to.magnitude / ft, 9f) + Vector3.up * (0.5f * -Physics.gravity.y * ft + 0.3f);
                    foreach (var p in parts) p.AddForce(leap, ForceMode.VelocityChange);
                    break;
                case Kind.Ostrich: moveDir = Vector3.Cross(Vector3.up, to.normalized); moveSpeed = 7f; modeUntil = Time.time + 4.2f; break;
            }
        }

        public void OnGrabbed(bool held, Vector3 throwVel)
        {
            if (held) { mode = Mode.Held; SetDrive(0.25f); return; }
            foreach (var p in parts) p.linearVelocity = Vector3.Lerp(p.linearVelocity, throwVel, 0.7f);
            KnockOut(1.6f);
            if (throwVel.magnitude > 6f) Say(1.15f);
        }

        /// <summary>Velocity kick from toys and blasts; seconds > 0 makes it floppy for a while.</summary>
        public void Knock(Vector3 dv, float seconds)
        {
            foreach (var p in parts) p.AddForce(dv, ForceMode.VelocityChange);
            if (seconds > 0f && dv.magnitude > 3f) { KnockOut(seconds); Say(1.1f); }
        }

        void KnockOut(float seconds) { mode = Mode.Knocked; modeUntil = Mathf.Max(modeUntil, Time.time + seconds); SetDrive(0.12f); }

        /// <summary>Floppy for a while without a kick (a disaster has hold of it).</summary>
        public void Stun(float seconds) { if (mode != Mode.Held) { KnockOut(seconds); Say(1.2f); } }

        internal void OnPartImpact(Collision c)
        {
            float s = c.relativeVelocity.magnitude;
            var hero = c.rigidbody != null ? c.rigidbody.GetComponentInParent<RagdollBody>() : null;
            if (mode == Mode.Act && hero != null && Time.time - lastBump > 0.4f)
            {
                lastBump = Time.time;
                float power = kind == Kind.Bull ? 12f : kind == Kind.Goat ? 9f : 7f;
                Targets.Push(c.rigidbody, (Flat(moveDir).normalized + Vector3.up * 0.75f).normalized * power);
                Fx.Play("punch", Hit.Point(c), 1f, kind == Kind.Bull ? 0.8f : 1.1f);
                Fx.Shake(kind == Kind.Bull ? 0.3f : 0.15f);
                if (kind != Kind.Ostrich) { mode = Mode.Wander; moveSpeed = 0f; }
                return;
            }
            // feet pounding the ground at a run are not a knock: against the floor only the falling speed counts
            if (hero == null && c.contactCount > 0 && Mathf.Abs(c.GetContact(0).normal.y) > 0.6f) s = Mathf.Abs(c.relativeVelocity.y);
            if (hero == null && s > 9f && mode != Mode.Held) { KnockOut(1.8f); Say(1.1f); }
        }

        void Say(float pitch)
        {
            if (Time.time - lastVoice < 0.8f) return;
            lastVoice = Time.time;
            Fx.Play(voice, body.position, 0.9f, pitch * Random.Range(0.95f, 1.05f));
        }

        void SetDrive(float k)
        {
            drive = k;
            for (int i = 0; i < joints.Length; i++)
            {
                var j = joints[i]; if (j == null) continue;
                var d = j.slerpDrive; d.positionSpring = baseSpring[i] * k; d.positionDamper = baseSpring[i] * 0.06f * Mathf.Max(k, 0.3f); j.slerpDrive = d;
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static readonly RaycastHit[] rays = new RaycastHit[12];
        /// <summary>Distance to the nearest surface below that is not part of this animal (-1 if none).</summary>
        float GroundDistance(Vector3 from, float max)
        {
            int n = Physics.RaycastNonAlloc(from, Vector3.down, rays, max, ~0, QueryTriggerInteraction.Ignore);
            float best = -1f;
            for (int i = 0; i < n; i++)
            {
                if (rays[i].collider.transform.IsChildOf(transform)) continue;
                if (best < 0f || rays[i].distance < best) best = rays[i].distance;
            }
            return best;
        }

        // ---------------- physics ----------------
        void FixedUpdate()
        {
            if (body == null) return;
            float now = Time.time, dt = Time.fixedDeltaTime;
            switch (mode)
            {
                case Mode.Held: return;
                case Mode.Knocked:
                    if (now < modeUntil) return;
                    mode = Mode.Wander; nextWander = now + 1.5f; moveSpeed = 0f; break;
                case Mode.Act:
                    if (now > modeUntil) { mode = Mode.Wander; moveSpeed = 0f; nextWander = now + 2f; }
                    else if (kind == Kind.Ostrich)
                    {
                        var c = Targets.Hero != null && Targets.Hero.pelvis != null ? Targets.Hero.pelvis.position : body.position + body.transform.forward * 3f;
                        Vector3 radial = Flat(body.position - c);
                        if (modeUntil - now < 2f) moveDir = -radial.normalized;                     // two laps, then straight at him
                        else moveDir = Vector3.Cross(Vector3.up, radial.normalized) + radial.normalized * (3f - radial.magnitude) * 0.3f;
                    }
                    break;
                case Mode.Wander:
                    if (now > nextWander)
                    {
                        bool walk = Random.value < 0.6f;
                        moveSpeed = walk ? Random.Range(0.8f, 1.5f) : 0f;
                        moveDir = Quaternion.Euler(0, Random.Range(-120f, 120f), 0) * Flat(body.transform.forward);
                        nextWander = now + Random.Range(2f, 4.5f);
                    }
                    break;
            }
            if (drive < 1f) SetDrive(Mathf.MoveTowards(drive, 1f, dt * 1.4f));   // getting back up

            // support: carry the body at standing height while the feet can reach the ground
            float ground = GroundDistance(body.position + Vector3.up * 0.3f, standHeight + 1.2f);
            if (ground >= 0f)
            {
                float h = ground - 0.3f;
                float g = -Physics.gravity.y;
                float a = g + (standHeight - h) * 45f - body.linearVelocity.y * 9f;
                body.AddForce(Vector3.up * Mathf.Clamp(a, 0f, 3f * g) * (TotalMass / body.mass) * drive, ForceMode.Acceleration);
            }
            // upright + heading
            Vector3 tilt = Vector3.Cross(body.transform.up, Vector3.up);
            Vector3 fwd = Flat(body.transform.forward).normalized;
            float yawErr = moveDir.sqrMagnitude > 0.01f ? Vector3.SignedAngle(fwd, Flat(moveDir).normalized, Vector3.up) * Mathf.Deg2Rad : 0f;
            bool runner = kind == Kind.Ostrich;                          // tall and top-heavy: holds itself up harder
            Vector3 torque = tilt * (runner ? 230f : 75f) + Vector3.up * Mathf.Clamp(yawErr, -1f, 1f) * (moveSpeed > 0.1f ? (mode == Mode.Act ? 34f : 12f) : 3f) - new Vector3(body.angularVelocity.x, 0f, body.angularVelocity.z) * (runner ? 18f : 9f) - Vector3.up * body.angularVelocity.y * 9f;
            body.AddTorque(torque * drive, ForceMode.Acceleration);

            // locomotion
            Vector3 want = Flat(moveDir).normalized * moveSpeed;
            if (Mathf.Abs(yawErr) > 1.2f) want *= 0.3f;                     // turn first
            Vector3 dv = want - Flat(body.linearVelocity);
            body.AddForce(Vector3.ClampMagnitude(dv * 6f, 30f) * drive, ForceMode.Acceleration);

            // trot: legs swing with ground speed
            float speed = Flat(body.linearVelocity).magnitude;
            phase += dt * Mathf.Clamp(speed, 0f, 9f) * (kind == Kind.Ostrich ? 2.2f : 3.2f);
            float amp = Mathf.Clamp01(speed / 3f) * (kind == Kind.Ostrich ? 38f : 30f);
            for (int i = 0; i < upperLegs.Length; i++)
            {
                float s = Mathf.Sin(phase + legPhase[i]);
                if (upperLegs[i] != null) upperLegs[i].targetRotation = Quaternion.Euler(s * amp, 0, 0);
                if (i < lowerLegs.Length && lowerLegs[i] != null) lowerLegs[i].targetRotation = Quaternion.Euler(-Mathf.Max(0f, -s) * amp * 1.1f, 0, 0);
            }
            if (head != null) head.targetRotation = mode == Mode.Act && kind == Kind.Bull ? Quaternion.Euler(22f, 0, 0)    // horns down
                : Quaternion.Euler(moveSpeed < 0.1f && kind != Kind.Ostrich ? 14f + 8f * Mathf.Sin(now * 1.3f) : 0f, 0, 0); // graze bob
        }
    }

    /// <summary>Forwards collisions from each animal segment to its AnimalBody.</summary>
    public sealed class AnimalPart : MonoBehaviour
    {
        public AnimalBody owner;
        void OnCollisionEnter(Collision c) { if (owner != null) owner.OnPartImpact(c); }
    }
}
