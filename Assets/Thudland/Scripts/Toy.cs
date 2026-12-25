// Thudland — the 12 toy weapons. Drag to swing or throw any of them; a tap makes the toy do its own trick,
// aimed at Thud when he is near (Targets.Aim). The toy's long axis is its local +Y (handle at the origin).
// Melee toys hit harder when swung (relative speed), launchers hop up, turn to the target and fire.
using System.Collections;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public enum ToyKind { FoamBat, ToyHammer, SpringGlove, PartyBomb, ConfettiCannon, BalloonSlingshot, PillowMace, ChickenFlail, PlungerLauncher, BubbleWand, MagnetGlove, LeafBlower }

    [RequireComponent(typeof(Rigidbody))]
    public sealed class Toy : MonoBehaviour, IActivatable
    {
        public ToyKind kind;
        public float length = 1f;                 // tip distance along the axis, set by the editor builder
        public Vector3 axis = Vector3.up;         // local tip axis: +Y for all toys, +Z for the leaf blower's nozzle

        Rigidbody rb;
        bool busy;
        float armedUntil, lastHit;
        static readonly Collider[] hits = new Collider[48];

        /// <summary>The toy's real size, read before anything animates it. Every squash and stretch starts from and ends at this, so hits in quick succession can never make it grow.</summary>
        Vector3 size; bool squashing;
        void Awake() { rb = GetComponent<Rigidbody>(); size = transform.localScale; }

        Vector3 Tip => transform.position + transform.TransformDirection(axis) * length;
        Quaternion Facing(Vector3 dir) => axis == Vector3.forward ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.FromToRotation(axis, dir);

        // ---------------- melee: harder hits when swung, plus each toy's own voice ----------------
        void OnCollisionEnter(Collision c)
        {
            var other = c.rigidbody;
            float speed = c.relativeVelocity.magnitude;
            if (speed < 3.5f || Time.time - lastHit < 0.1f) return;
            lastHit = Time.time;
            bool armed = Time.time < armedUntil;
            float k = kind switch
            {
                ToyKind.ToyHammer => 0.8f, ToyKind.FoamBat => 0.8f, ToyKind.PillowMace => 0.65f, ToyKind.ChickenFlail => 0.9f,
                ToyKind.SpringGlove => 0.6f, _ => 0.25f,
            };
            if (armed) k *= 1.6f;
            if (other != null && other != rb && k > 0.3f)
            {
                Vector3 dir = other.worldCenterOfMass - Hit.Point(c);
                Vector3 swing = rb.linearVelocity; if (swing.sqrMagnitude > 1f) dir = Vector3.Lerp(dir.normalized, swing.normalized, 0.6f);
                dir.y = Mathf.Max(dir.y, 0.25f);
                Targets.Push(other, dir.normalized * Mathf.Min(speed * k, 12f));
            }
            Vector3 p = Hit.Point(c);
            switch (kind)
            {
                case ToyKind.ToyHammer: Fx.Play("squeak_" + Random.Range(0, 3), p, Mathf.Clamp01(speed / 10f)); StartCoroutine(Squash()); break;
                case ToyKind.ChickenFlail: Fx.Play("squawk", p, Mathf.Clamp01(speed / 9f), Random.Range(0.9f, 1.15f)); break;
                case ToyKind.PillowMace: Fx.Puff(p, UiKit.Cream, 8); Fx.Play("whoosh", p, 0.5f, 0.8f); break;
                case ToyKind.PartyBomb: if (speed > 9f && !busy) StartCoroutine(Fuse(0.6f)); break;
            }
            if (speed > 8f) Fx.Shake(0.08f);
        }

        IEnumerator Squash()
        {
            if (squashing) yield break;
            squashing = true;
            Vector3 s = size;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.18f)
            {
                float q = Mathf.Sin(k * Mathf.PI) * 0.22f;
                transform.localScale = new Vector3(s.x * (1 + q), s.y * (1 - q), s.z * (1 + q));
                yield return null;
            }
            transform.localScale = s; squashing = false;
        }

        // ---------------- tap ----------------
        public void Activate()
        {
            if (busy) return;
            switch (kind)
            {
                case ToyKind.FoamBat: case ToyKind.ToyHammer: case ToyKind.PillowMace: case ToyKind.ChickenFlail: Lunge(); break;
                case ToyKind.PartyBomb: StartCoroutine(Fuse(2f)); break;
                case ToyKind.SpringGlove: StartCoroutine(HopAndFire(Punch)); break;
                case ToyKind.ConfettiCannon: StartCoroutine(HopAndFire(Cannon)); break;
                case ToyKind.BalloonSlingshot: StartCoroutine(HopAndFire(Balloon)); break;
                case ToyKind.PlungerLauncher: StartCoroutine(HopAndFire(Plunger)); break;
                case ToyKind.BubbleWand: StartCoroutine(HopAndFire(Bubbles)); break;
                case ToyKind.MagnetGlove: StartCoroutine(Hover(4f, Magnet, "magnet", false)); break;
                case ToyKind.LeafBlower: StartCoroutine(Hover(3.2f, Blow, "blower", true)); break;
            }
        }

        Vector3 AimDir(Vector3 from)
        {
            var cam = Camera.main;
            Vector3 target = Targets.Aim(from, cam != null ? cam.transform.forward : transform.TransformDirection(axis));
            return (target - from).normalized;
        }

        /// <summary>Melee toys leap at the target spinning, and hit 60 % harder on the way.</summary>
        void Lunge()
        {
            Vector3 target = Targets.Aim(transform.position, transform.TransformDirection(axis));
            Vector3 to = target - transform.position;
            float t = Mathf.Clamp(to.magnitude / 11f, 0.35f, 0.9f);
            Vector3 v = to / t; v.y += 0.5f * -Physics.gravity.y * t;   // ballistic
            rb.linearVelocity = Vector3.ClampMagnitude(v, 22f);
            rb.angularVelocity = Vector3.Cross(Vector3.up, to.normalized) * 14f;
            armedUntil = Time.time + t + 0.4f;
            Fx.Play("whoosh", transform.position, 0.8f);
            if (kind == ToyKind.ChickenFlail) Fx.Play("squawk", transform.position, 0.6f, 1.2f);
        }

        /// <summary>Launchers pop up, swing their +Y to the target, run the shot, then drop back to physics.</summary>
        IEnumerator HopAndFire(System.Action<Vector3> fire)
        {
            busy = true;
            bool wasKinematic = rb.isKinematic;
            rb.isKinematic = true;
            Vector3 p0 = transform.position; Quaternion r0 = transform.rotation;
            Vector3 lift = p0 + Vector3.up * 0.7f;
            Vector3 dir = AimDir(lift);
            Quaternion r1 = Facing(dir);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.22f)
            {
                float e = Mathf.SmoothStep(0, 1, k);
                transform.SetPositionAndRotation(Vector3.Lerp(p0, lift, e), Quaternion.Slerp(r0, r1, e));
                yield return null;
            }
            transform.SetPositionAndRotation(lift, r1);
            fire(AimDir(Tip));
            yield return new WaitForSeconds(0.12f);
            rb.isKinematic = wasKinematic;
            if (!rb.isKinematic) rb.linearVelocity = -transform.TransformDirection(axis) * 2.5f + Vector3.up;   // recoil
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }

        void Punch(Vector3 dir)
        {
            // the spring shoots out as far as the target, up to 4 m
            float reach = Mathf.Clamp(Vector3.Distance(Targets.Aim(Tip, dir), Tip) + 0.3f, 1.4f, 4f);
            StartCoroutine(Stretch((length + reach) / Mathf.Max(length, 0.2f)));
            Fx.Play("boing", Tip, 0.8f); Fx.Play("punch", Tip, 1f);
            Vector3 a = Tip, b = Tip + dir * reach;
            int n = Physics.OverlapCapsuleNonAlloc(a, b, 0.45f, hits, ~0, QueryTriggerInteraction.Ignore);
            var done = new System.Collections.Generic.HashSet<Rigidbody>();
            for (int i = 0; i < n; i++)
            {
                var o = hits[i].attachedRigidbody;
                if (o == null || o == rb || !done.Add(o)) continue;
                Targets.Push(o, (dir + Vector3.up * 0.35f).normalized * 13f);
            }
            if (n > 0) Fx.Shake(0.15f);
        }

        IEnumerator Stretch(float amount)
        {
            Vector3 s = size;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.3f)
            {
                float q = k < 0.25f ? k / 0.25f : 1f - (k - 0.25f) / 0.75f;
                float st = 1f + (amount - 1f) * Mathf.SmoothStep(0, 1, q);
                transform.localScale = Vector3.Scale(s, Vector3.one + axis * (st - 1f));
                yield return null;
            }
            transform.localScale = s;
        }

        void Cannon(Vector3 dir)
        {
            Fx.Confetti(Tip, dir, 110); Fx.Play("confetti", Tip, 1f); Fx.Shake(0.12f);
            int n = Physics.OverlapSphereNonAlloc(Tip + dir * 3.5f, 3.6f, hits, ~0, QueryTriggerInteraction.Ignore);
            var done = new System.Collections.Generic.HashSet<Rigidbody>();
            for (int i = 0; i < n; i++)
            {
                var o = hits[i].attachedRigidbody;
                if (o == null || o == rb || !done.Add(o)) continue;
                Vector3 to = o.worldCenterOfMass - Tip;
                if (Vector3.Angle(dir, to) > 40f) continue;
                float f = 1f - Mathf.Clamp01(to.magnitude / 7.5f);
                Targets.Push(o, (dir + Vector3.up * 0.4f).normalized * (5f + 9f * f));
            }
        }

        void Balloon(Vector3 dir)
        {
            Fx.Play("whoosh", Tip, 0.7f, 1.2f);
            var target = Targets.Aim(Tip, dir);
            Projectile.Fire("proj_balloon", Tip + dir * 0.2f, Ballistic(Tip, target, 0.7f), this);
        }

        void Plunger(Vector3 dir)
        {
            Fx.Play("pop", Tip, 0.9f, 0.8f);
            Projectile.Fire("proj_plunger", Tip + dir * 0.3f, dir * 21f + Vector3.up * 1.2f, this);
        }

        void Bubbles(Vector3 dir)
        {
            StartCoroutine(BubbleTrain(dir));
        }

        IEnumerator BubbleTrain(Vector3 dir)
        {
            for (int i = 0; i < 4; i++)
            {
                Fx.Play("bubble", Tip, 0.6f, 1f + i * 0.08f);
                var v = (dir + Random.insideUnitSphere * 0.12f).normalized * 3.2f;
                Projectile.Fire("proj_bubble", Tip + dir * 0.3f, v, this);
                yield return new WaitForSeconds(0.16f);
            }
        }

        static Vector3 Ballistic(Vector3 from, Vector3 to, float time)
        {
            Vector3 d = to - from;
            Vector3 v = d / time; v.y += 0.5f * -Physics.gravity.y * time;
            return v;
        }

        /// <summary>Magnet and blower float in place facing the target while they work.</summary>
        IEnumerator Hover(float seconds, System.Action<Vector3, float> work, string loop, bool stream)
        {
            busy = true;
            rb.isKinematic = true;
            Vector3 p0 = transform.position; Quaternion r0 = transform.rotation;
            Vector3 lift = p0 + Vector3.up * 0.9f;
            var src = Fx.Loop(gameObject, loop, 0.7f);
            ParticleSystem air = null;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                Vector3 dir = AimDir(transform.position);
                float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.25f));
                var rot = Quaternion.Slerp(r0, Facing(dir), e);
                transform.SetPositionAndRotation(Vector3.Lerp(p0, lift, e) + Vector3.up * Mathf.Sin(t * 6f) * 0.04f, rot);
                if (stream && air == null && t > 0.2f) air = Fx.Stream(transform, axis * length, axis, false);
                work(dir, Time.deltaTime);
                yield return null;
            }
            if (src != null) Destroy(src);
            if (air != null) { air.Stop(); Destroy(air.gameObject, 1f); }
            rb.isKinematic = false;
            busy = false;
        }

        void Magnet(Vector3 dir, float dt)
        {
            if (Random.value < 0.25f) Fx.Sparkle(Tip, UiKit.Teal);
            int n = Physics.OverlapSphereNonAlloc(Tip, 7.5f, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var o = hits[i].attachedRigidbody;
                if (o == null || o == rb || o.isKinematic) continue;
                Vector3 to = Tip - o.worldCenterOfMass; float d = to.magnitude;
                if (d < 0.5f) { o.linearVelocity *= 0.85f; continue; }
                float pull = 22f * (1f - Mathf.Clamp01(d / 7.5f)) + 4f;
                var hero = o.GetComponentInParent<RagdollBody>();
                if (hero != null) { hero.GoLimp(0.8f); hero.SetFace("wow", 0.5f); }
                o.AddForce(to / d * pull, ForceMode.Acceleration);
            }
        }

        void Blow(Vector3 dir, float dt)
        {
            int n = Physics.OverlapSphereNonAlloc(Tip + dir * 4f, 4.2f, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var o = hits[i].attachedRigidbody;
                if (o == null || o == rb || o.isKinematic) continue;
                Vector3 to = o.worldCenterOfMass - Tip;
                if (Vector3.Angle(dir, to) > 32f) continue;
                float f = 1f - Mathf.Clamp01(to.magnitude / 8.5f);
                o.GetComponentInParent<RagdollBody>()?.GoLimp(0.8f);
                o.AddForce((dir + Vector3.up * 0.25f).normalized * (12f + 18f * f), ForceMode.Acceleration);
            }
        }

        IEnumerator Fuse(float seconds)
        {
            busy = true;
            var src = Fx.Loop(gameObject, "fuse", 0.6f);
            Vector3 s = size;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float beat = Mathf.Lerp(5f, 16f, t / seconds);
                transform.localScale = s * (1f + 0.08f * Mathf.Abs(Mathf.Sin(t * beat)));
                if (Random.value < 0.4f) Fx.Sparkle(Tip, UiKit.Yellow);
                yield return null;
            }
            if (src != null) Destroy(src);
            Explode();
        }

        void Explode()
        {
            Vector3 c = rb.worldCenterOfMass;
            Fx.Boom(c); Fx.Play("boom", c, 1f); Fx.Shake(0.45f);
            int n = Physics.OverlapSphereNonAlloc(c, 5f, hits, ~0, QueryTriggerInteraction.Ignore);
            var done = new System.Collections.Generic.HashSet<Rigidbody>();
            for (int i = 0; i < n; i++)
            {
                var o = hits[i].attachedRigidbody;
                if (o == null || o == rb || !done.Add(o)) continue;
                Vector3 to = o.worldCenterOfMass - c; float d = Mathf.Max(to.magnitude, 0.3f);
                float f = 1f - Mathf.Clamp01(d / 5f);
                Targets.Push(o, ((to / d) + Vector3.up * 0.8f).normalized * (6f + 14f * f));
                hits[i].GetComponentInParent<Breakable>()?.Break(to / d * 6f);
            }
            var item = GetComponent<Item>();
            if (item != null) item.Despawn(0.01f); else Destroy(gameObject);
        }
    }
}
