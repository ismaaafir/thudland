// Thudland — the Grumpstump: a grumpy walking tree stump, our own character. One heavy body that hops, two loose arms.
// It sneaks up on Thud (now and then it shuts its eyes and pretends to be an ordinary stump), winds up and bonks him.
// It never steps into the light of the campfire: it waits at the edge and huffs at the fire. A hard hit knocks it over;
// after enough of them it runs for the trees. Grabbed, it wriggles free after a moment. In the fire it takes off like a rocket.
// From the tray it does the same on every map, only without a night to win or lose.
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class Grumpstump : MonoBehaviour, IActivatable, IGrabListener, IKnock
    {
        public Rigidbody body;
        public Rigidbody[] arms;
        public ConfigurableJoint[] armJoints;
        public float[] armSpring;
        public Transform art, mouth;
        public Transform[] eyes;

        public static readonly List<Grumpstump> All = new List<Grumpstump>();
        /// <summary>The night listens to these.</summary>
        public static System.Action<Grumpstump> OnBonk, OnHurt, OnGone;

        public int hits = 3;                     // knocks until it has had enough
        public float pace = 1f, huff = 0.045f, holdTime = 2.6f;
        public bool night;                       // part of a night: runs away for good instead of shaking it off

        public enum Mode { Sneak, Pretend, Windup, Huff, Knocked, Held, Flee, Rocket }
        public Mode State { get; private set; } = Mode.Sneak;
        public bool Fleeing => State == Mode.Flee || State == Mode.Rocket;
        public bool Busy => State == Mode.Knocked || State == Mode.Held || Fleeing;

        float since, until, nextHop, drive = 1f, nextAct, lastVoice, lastHurt = -9f, thrownUntil, stuckAt, dodgeUntil, squash, squashVel = 0f, blinkAt, mouthOpen; int hitsLeft = -1, hopCount; bool grounded, blown, swung;
        Vector3 moveDir, stuckFrom, dodge, eyeSize, mouthSize, artSize; float side, totalMass = -1f;
        static readonly RaycastHit[] rays = new RaycastHit[12];

        public float TotalMass { get { if (totalMass < 0f) { totalMass = body.mass; foreach (var a in arms) totalMass += a.mass; } return totalMass; } }
        float Size => transform.localScale.y;

        void Awake()
        {
            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) for (int j = i + 1; j < cols.Length; j++) Physics.IgnoreCollision(cols[i], cols[j]);
            body.centerOfMass = new Vector3(0f, 0.34f, 0f); moveDir = transform.forward; side = Random.value < 0.5f ? -1f : 1f;
            eyeSize = eyes.Length > 0 ? eyes[0].localScale : Vector3.one; mouthSize = mouth != null ? mouth.localScale : Vector3.one; artSize = art.localScale;
            nextHop = Time.time + Random.Range(0.2f, 0.6f); nextAct = Time.time + Random.Range(2f, 5f); blinkAt = Time.time + Random.Range(1f, 4f); stuckAt = Time.time + 2f;
        }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static Transform Hero => Targets.Hero != null && Targets.Hero.pelvis != null ? Targets.Hero.pelvis.transform : null;
        void Go(Mode m, float seconds) { State = m; since = Time.time; until = Time.time + seconds; }
        void Say(string what, float pitch = 1f, float vol = 0.9f) { if (Time.time - lastVoice < 0.7f) return; lastVoice = Time.time; Fx.Play(what, body.position, vol, pitch / Mathf.Sqrt(Size) * Random.Range(0.94f, 1.06f)); }
        public void Grumble() => Say("grumble_" + Random.Range(0, 3));

        // ---------------- what happens to it ----------------
        /// <summary>Tap: it comes straight at Thud.</summary>
        public void Activate() { if (Busy) return; Grumble(); Go(Mode.Sneak, 0f); nextAct = Time.time + 6f; nextHop = 0f; }

        public void OnGrabbed(bool held, Vector3 v)
        {
            if (held) { if (State != Mode.Rocket) Go(Mode.Held, holdTime); Say("panic", 0.8f, 0.7f); return; }
            if (State != Mode.Held) return;
            body.linearVelocity = Vector3.Lerp(body.linearVelocity, v, 0.8f); foreach (var a in arms) a.linearVelocity = body.linearVelocity;
            if (v.magnitude > 4f) { thrownUntil = Time.time + 2.5f; KnockOut(1.6f); body.AddTorque(Vector3.Cross(Vector3.up, v).normalized * 7f, ForceMode.VelocityChange); }
            else Go(Mode.Sneak, 0f);
        }

        public void Knock(Vector3 dv, float seconds)
        {
            body.AddForce(dv, ForceMode.VelocityChange); foreach (var a in arms) a.AddForce(dv, ForceMode.VelocityChange);
            if (dv.magnitude > 3f) { body.AddTorque(Vector3.Cross(Vector3.up, dv).normalized * Mathf.Min(dv.magnitude, 9f), ForceMode.VelocityChange); Hurt(); }
        }
        /// <summary>A storm has hold of it.</summary>
        public void Stun(float seconds) { if (State == Mode.Held) return; Hurt(); if (!Fleeing) KnockOut(seconds); }

        void KnockOut(float seconds) { State = Mode.Knocked; since = Time.time; until = Mathf.Max(until, Time.time + seconds); drive = 0f; }

        /// <summary>One more knock. Hits in the same moment count once.</summary>
        void Hurt()
        {
            if (Time.time - lastHurt < 0.7f || State == Mode.Rocket) return;
            lastHurt = Time.time; if (hitsLeft < 0) hitsLeft = hits; hitsLeft--;
            Fx.Knock(body.position + Vector3.up * 0.8f * Size, 10f); Fx.Play("bonk", body.position, 0.8f, 0.8f);
            OnHurt?.Invoke(this);
            bool away = State == Mode.Flee; until = 0f; KnockOut(away ? 0.8f : 1.5f);
        }

        /// <summary>It fell into the fire: up and away.</summary>
        public void Rocket()
        {
            if (State == Mode.Rocket) return;
            if (State == Mode.Held && GrabThrow.Instance != null) GrabThrow.Instance.Drop(body);
            Go(Mode.Rocket, 1.5f); drive = 0f; lastVoice = -9f; Say("panic", 1.25f, 1f); Fx.Play("log_burn", body.position, 1f);
            Vector3 away = Flat(body.position - (Campfire.Current != null ? Campfire.Current.transform.position : Vector3.zero)); if (away.sqrMagnitude < 0.01f) away = Random.onUnitSphere;
            body.linearVelocity = Flat(away).normalized * 4.5f + Vector3.up * 10.5f; foreach (var a in arms) a.linearVelocity = body.linearVelocity;
            body.angularVelocity = Random.onUnitSphere * 9f;
            var f = Fx.Stream(body.transform, Vector3.up * 0.15f, Vector3.down, true); Destroy(f.gameObject, 1.4f);
            OnHurt?.Invoke(this);
        }

        /// <summary>It has had enough, or the sun is up.</summary>
        public void RunAway() { if (Fleeing) return; if (State == Mode.Held && GrabThrow.Instance != null) GrabThrow.Instance.Drop(body); lastVoice = -9f; Say("panic"); Go(Mode.Flee, 6.5f); nextHop = 0f; }

        void Leave()
        {
            Fx.Puff(body.position + Vector3.up * 0.5f, UiKit.Hex("#5E9E57"), 12); Fx.Puff(body.position + Vector3.up * 0.9f, UiKit.Hex("#8DBF6A"), 8);
            OnGone?.Invoke(this); enabled = false; var it = GetComponent<Item>(); if (it != null) it.Despawn(); else Destroy(gameObject);
        }

        void OnCollisionEnter(Collision c)
        {
            if (State == Mode.Held || !isActiveAndEnabled) return;
            float s = c.relativeVelocity.magnitude; var o = c.rigidbody; bool floor = o == null && c.contactCount > 0 && c.GetContact(0).normal.y > 0.6f;
            if (floor) s = Mathf.Abs(c.relativeVelocity.y);
            if (Time.time < thrownUntil) { if (s > 5f) { thrownUntil = 0f; Hurt(); var st = o != null ? o.GetComponentInParent<Grumpstump>() : null; if (st != null) st.Hurt(); } return; }
            if (o == null || s < 6f || o.GetComponentInParent<Grumpstump>() != null) return;
            var hero = o.GetComponentInParent<RagdollBody>(); if (hero != null && Time.time - lastBonk < 1.2f) return;      // that was its own bonk
            if (Mathf.Max(o.linearVelocity.magnitude, s - body.linearVelocity.magnitude) < 4f) return;                     // it hopped into something: not a hit
            Hurt();
        }

        // ---------------- what it does ----------------
        static float lastBonk = -9f;
        /// <summary>After a bonk everybody waits a moment, so Thud is never bonked twice before he has landed.</summary>
        static bool MayBonk => Time.time - lastBonk > 2.4f && Hero != null && !Targets.Hero.Frozen;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clean() { lastBonk = -9f; All.Clear(); OnBonk = OnHurt = OnGone = null; }
        float Reach => 1.75f * Mathf.Sqrt(Size);
        float HeroDistance { get { var h = Hero; if (h == null) return 99f; Vector3 d = h.position - body.position; return Mathf.Abs(d.y - 0.6f) > 1.7f ? 99f : Flat(d).magnitude; } }

        void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            // squash and stretch of the body, eyes, mouth
            float want = State == Mode.Windup && !swung ? 0.12f : State == Mode.Huff && !blown ? 0.13f * Mathf.Clamp01((now - since) / 0.8f) : State == Mode.Huff ? -0.1f : !grounded && drive > 0.5f ? 0.06f : 0f;
            squashVel += ((want - squash) * 260f - squashVel * 17f) * Mathf.Min(dt, 0.033f); squash += squashVel * Mathf.Min(dt, 0.033f); squash = Mathf.Clamp(squash, -0.3f, 0.3f);
            art.localScale = Vector3.Scale(artSize, State == Mode.Huff && !blown ? new Vector3(1f + squash, 1f + squash * 0.4f, 1f + squash) : new Vector3(1f - squash * 0.55f, 1f + squash, 1f - squash * 0.55f));
            float lid = State == Mode.Pretend ? 0.08f : State == Mode.Flee || State == Mode.Held || State == Mode.Rocket ? 1.3f : State == Mode.Knocked ? 0.3f : 1f;
            if (now > blinkAt) { lid = Mathf.Min(lid, 0.1f); if (now > blinkAt + 0.12f) blinkAt = now + Random.Range(1.5f, 5f); }
            foreach (var e in eyes) { var z = e.localScale; float y = Mathf.MoveTowards(z.y / eyeSize.y, lid, dt * 9f); e.localScale = new Vector3(eyeSize.x * (y > 1f ? 1f + (y - 1f) * 0.6f : 1f), eyeSize.y * y, eyeSize.z); }
            float open = State == Mode.Huff ? (blown ? 1.5f : 0.35f) : State == Mode.Flee || State == Mode.Held || State == Mode.Rocket ? 1.7f + 0.3f * Mathf.Sin(now * 21f) : State == Mode.Windup ? 1.5f : 1f;
            mouthOpen = Mathf.MoveTowards(mouthOpen, open, dt * 7f); if (mouth != null) mouth.localScale = new Vector3(mouthSize.x * (State == Mode.Huff && blown ? 0.5f : 1f), mouthSize.y * mouthOpen, mouthSize.z);
            if (State == Mode.Huff && blown && now - since < 1.75f && Random.value < dt * 26f) Breath();
            if (State == Mode.Flee || State == Mode.Held) Say("panic", Random.Range(0.9f, 1.2f), 0.6f);
        }

        void Breath()
        {
            var fire = Campfire.Current; if (fire == null) return;
            Vector3 m = mouth != null ? mouth.position : body.position + Vector3.up * 0.5f, to = (fire.transform.position + Vector3.up * 0.5f - m).normalized;
            Fx.Puff(m + to * Random.Range(0.3f, 1.6f), new Color(0.85f, 0.92f, 1f, 0.5f), 1);
        }

        void Arms(float left, float right, float k)
        {
            for (int i = 0; i < armJoints.Length; i++)
            {
                var j = armJoints[i]; if (j == null) continue;
                j.targetRotation = Quaternion.Euler(i == 0 ? left : right, 0f, 0f);
                var d = j.slerpDrive; d.positionSpring = armSpring[i] * k; d.positionDamper = armSpring[i] * 0.05f * Mathf.Max(k, 0.25f); j.slerpDrive = d;
            }
        }

        void FixedUpdate()
        {
            float now = Time.time, dt = Time.fixedDeltaTime;
            bool was = grounded; grounded = Grounded();
            if (grounded && !was && drive > 0.5f) { squash = -0.2f; if (!Fleeing && body.linearVelocity.y < 1f) { Fx.Play("hop_" + (hopCount & 1), body.position, State == Mode.Sneak ? 0.28f : 0.45f, 1f / Mathf.Sqrt(Size)); Fx.Puff(body.position + Vector3.up * 0.06f, UiKit.Hex("#7E9A6C"), 2); } }
            var fire = Campfire.Current; var hero = Hero; float radius = fire != null ? fire.Radius : 0f;
            Vector3 fromFire = fire != null ? Flat(body.position - fire.transform.position) : Vector3.zero; float fd = fire != null ? fromFire.magnitude : 99f; Vector3 outward = fd > 0.05f ? fromFire / fd : Vector3.forward;
            float flail = Mathf.Sin(now * 23f) * 55f;

            switch (State)
            {
                case Mode.Held:
                    Arms(95f + flail, 95f - flail, 1f);
                    body.AddTorque(new Vector3(Mathf.Sin(now * 19f), Mathf.Sin(now * 13f), Mathf.Cos(now * 17f)) * 60f * Mathf.Clamp01((now - since) / holdTime + 0.3f), ForceMode.Acceleration);
                    if (now > until && GrabThrow.Instance != null)
                    {
                        GrabThrow.Instance.Drop(body); Go(Mode.Sneak, 0f); Fx.Play("pop", body.position, 0.8f, 0.7f);
                        Vector3 hop = -Flat(Camera.main != null ? Camera.main.transform.forward : Vector3.forward).normalized; body.linearVelocity = Quaternion.Euler(0f, Random.Range(120f, 240f), 0f) * hop * 3f + Vector3.up * 3.5f;
                    }
                    return;
                case Mode.Rocket:
                    Arms(170f + flail * 0.3f, 170f - flail * 0.3f, 0.6f);
                    if (now > until) { if (night) { Leave(); } else { Go(Mode.Sneak, 0f); KnockOut(2f); hitsLeft = hits; } }
                    return;
                case Mode.Knocked:
                    Arms(20f, 20f, 0.06f);
                    if (now < until || (!grounded && now < until + 3f)) return;
                    if (hitsLeft == 0) { if (night) { Go(Mode.Flee, 6.5f); lastVoice = -9f; Say("panic"); } else { hitsLeft = -1; Go(Mode.Pretend, 4f); } }
                    else { Go(Mode.Sneak, 0f); Grumble(); }
                    nextHop = now + 0.35f; break;
                case Mode.Pretend:
                    Arms(0f, 0f, 1.2f); moveDir = Vector3.zero;
                    if (now > until || (HeroDistance < Reach * 0.9f && MayBonk)) { Go(Mode.Sneak, 0f); nextAct = now + Random.Range(4f, 8f); }
                    break;
                case Mode.Windup:
                    if (hero != null) moveDir = Flat(hero.position - body.position);
                    if (!swung) { float k = Mathf.Clamp01((now - since) / 0.35f); Arms(170f * k, 170f * k, 1.4f); if (now > until) Swing(hero); }
                    else { Arms(35f, 35f, 2.2f); if (now > until) { Go(Mode.Sneak, 0f); nextHop = now + 0.4f; } }
                    break;
                case Mode.Huff:
                    moveDir = -outward; Arms(blown ? -25f : 30f, blown ? -25f : 30f, 1f);
                    if (!blown && now - since > 0.55f && !huffed) { huffed = true; Fx.Play("huff", body.position, 0.9f, 1f / Mathf.Sqrt(Size)); }
                    if (!blown && now - since > 1.05f) { blown = true; fire?.Huff(huff * Size, body.position); }
                    if (fire == null || !fire.Lit || now > until || fd < radius) { Go(Mode.Sneak, 0f); nextAct = now + Random.Range(1.6f, 3.2f) / pace; }
                    break;
                case Mode.Flee:
                    Arms(165f + flail * 0.4f, 165f - flail * 0.4f, 1f);
                    Vector3 exit = fire != null ? outward : Flat(body.position - Targets.Area.center).normalized; moveDir = exit;
                    if (radius > 0f && fd < radius + 1f) moveDir = outward;
                    var a = Targets.Area; if (now > until || body.position.x < a.min.x + 1.2f || body.position.x > a.max.x - 1.2f || body.position.z < a.min.z + 1.2f || body.position.z > a.max.z - 1.2f) { Leave(); return; }
                    break;
                default: Sneak(now, fire, hero, radius, fd, outward); break;
            }
            drive = Mathf.MoveTowards(drive, 1f, dt * 2.2f);
            Stand(now, dt);
        }
        bool huffed;

        void Sneak(float now, Campfire fire, Transform hero, float radius, float fd, Vector3 outward)
        {
            Arms(14f * Mathf.Sin(now * 4f + side), -14f * Mathf.Sin(now * 4f + side), 1f);
            if (hero == null || (CameraRig.Instance != null && CameraRig.Instance.titleMode)) { moveDir = Vector3.zero; Go(Mode.Pretend, 1f); return; }      // on the title it is just a stump
            Vector3 to = Flat(hero.position - body.position); float d = to.magnitude; bool lit = radius > 0f;
            if (lit && fd < radius + 0.15f) { moveDir = outward; Arms(118f, 118f, 1.3f); return; }                          // the light: back, arms over the eyes
            if (HeroDistance < Reach + (Targets.Hero.Seated ? 0.5f : 0f) && MayBonk && grounded && drive > 0.9f) { moveDir = to; swung = false; Go(Mode.Windup, 0.5f / Mathf.Min(pace, 1.3f)); Grumble(); return; }
            Vector3 want = to;
            if (lit)
            {
                // the nearest place in the dark from which he can be reached; on the way there it goes round the light, never through it
                Vector3 h = Flat(hero.position - fire.transform.position); Vector3 spot = (h.magnitude > 0.3f ? h.normalized : outward); spot = Quaternion.Euler(0f, side * 14f * (GetInstanceID() & 3), 0f) * spot;
                float edge = radius + 0.55f; if (h.magnitude < radius) want = Flat(fire.transform.position + spot * edge - body.position);
                if (fd < edge + 1f && Vector3.Dot(want, outward) < 0f) { Vector3 along = Vector3.ProjectOnPlane(want, outward); if (along.magnitude < 0.5f) along = Vector3.Cross(Vector3.up, outward) * side * 0.6f; want = along + outward * (edge - fd) * 1.5f; }
                if (fd < edge + 0.9f && h.magnitude < radius)
                {
                    bool there = want.magnitude < 1.1f || now > nextAct;
                    if (there && grounded && now > nextAct && Campfire.Current.Lit) { blown = huffed = false; Go(Mode.Huff, 1.9f); return; }
                    if (want.magnitude < 0.7f) { moveDir = -outward; nextHop = Mathf.Max(nextHop, now + 0.2f); return; }
                }
            }
            else if (d > 5f && now > nextAct && !night) { Go(Mode.Pretend, Random.Range(0.9f, 1.8f)); return; }
            if (lit && fd > radius + 3f && now > nextAct) { nextAct = now + Random.Range(5f, 9f); if (Random.value < 0.6f) { Go(Mode.Pretend, Random.Range(0.8f, 1.5f)); return; } }
            // stuck behind a rock or the tent: a few hops to the side
            if (now > stuckAt) { if (Flat(body.position - stuckFrom).magnitude < 0.5f) { dodge = Quaternion.Euler(0f, Random.Range(60f, 120f) * (Random.value < 0.5f ? -1f : 1f), 0f) * want; dodgeUntil = now + 1.3f; } stuckFrom = body.position; stuckAt = now + 1.7f; }
            moveDir = now < dodgeUntil ? dodge : want;
            if (d < Reach * 0.8f && !lit) moveDir = to * 0.01f;
        }

        void Swing(Transform hero)
        {
            swung = true; until = Time.time + 0.45f; Fx.Play("whoosh", body.position, 0.7f, 0.8f); squash = -0.24f;
            if (hero == null || HeroDistance > Reach + 0.55f || !MayBonk) return;
            lastBonk = Time.time; Vector3 dir = Flat(hero.position - body.position).normalized; if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            Vector3 v = (dir + Vector3.up * 0.95f).normalized * 11.5f;
            if (DriveMode.Active) DriveMode.Instance.Crash(v); else { Targets.Push(Targets.Hero.pelvis, v); Targets.Hero.SetFace("dizzy", 1.6f); }
            Fx.Play("bonk", hero.position, 1f); Fx.Knock(hero.position + Vector3.up * 0.5f, 11f); Fx.Shake(0.22f); Haptics.Tap(true);
            OnBonk?.Invoke(this);
        }

        bool Grounded()
        {
            int n = Physics.RaycastNonAlloc(body.position + Vector3.up * 0.3f * Size, Vector3.down, rays, 0.3f * Size + 0.14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!rays[i].collider.transform.IsChildOf(transform)) return true;
            return false;
        }

        /// <summary>Keeps upright, turns where it is going and hops there.</summary>
        void Stand(float now, float dt)
        {
            Vector3 tilt = Vector3.Cross(body.transform.up, Vector3.up), av = body.angularVelocity; if (Vector3.Dot(body.transform.up, Vector3.up) < -0.9f) tilt = body.transform.right;
            Vector3 flat = Flat(moveDir); float yaw = flat.sqrMagnitude > 1e-4f ? Vector3.SignedAngle(Flat(body.transform.forward), flat, Vector3.up) * Mathf.Deg2Rad : 0f;
            body.AddTorque((tilt * 150f + Vector3.up * Mathf.Clamp(yaw, -1f, 1f) * 60f - av * 15f) * drive, ForceMode.Acceleration);
            if (!grounded) return;
            body.AddForce(-Flat(body.linearVelocity) * 9f * drive, ForceMode.Acceleration);
            bool still = State == Mode.Pretend || State == Mode.Windup || State == Mode.Huff;
            if (still || flat.sqrMagnitude < 0.02f || now < nextHop || drive < 0.95f) return;
            bool run = State == Mode.Flee, back = Campfire.Current != null && Campfire.Current.Lit && Flat(body.position - Campfire.Current.transform.position).magnitude < Campfire.Current.Radius + 0.15f;
            bool dark = night && Campfire.Current != null && !Campfire.Current.Lit;
            float h = run ? 0.34f : back ? 0.3f : 0.36f, g = -Physics.gravity.y, vy = Mathf.Sqrt(2f * g * h), air = 2f * vy / g, speed = (run ? 5.6f : back ? 3.6f : 2.5f * pace * (dark ? 1.45f : 1f));
            float step = Mathf.Min(speed * air, run || back ? 9f : Mathf.Max(flat.magnitude, 0.35f)); hopCount++;
            body.linearVelocity = flat.normalized * (step / air) + Vector3.up * vy; foreach (var arm in arms) arm.linearVelocity = body.linearVelocity;
            nextHop = now + air + (run || back ? 0.03f : dark ? 0.06f : 0.16f / pace); squash = 0.16f;
        }
    }
}
