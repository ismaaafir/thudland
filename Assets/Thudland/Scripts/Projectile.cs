// Thudland — shots from the launcher toys: water balloon (splash + knock), plunger (sticks to what it hits),
// bubble (drifts to the target, catches the first body it touches and floats it up, then pops).
using System.Collections;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class Projectile : MonoBehaviour
    {
        public enum Kind { Balloon, Plunger, Bubble }
        public Kind kind;

        Rigidbody rb;
        Component owner;
        bool done;
        float born;
        Rigidbody caught;
        SpringJoint leash;

        public static Projectile Fire(string id, Vector3 pos, Vector3 velocity, Component owner)
        {
            var prefab = Resources.Load<GameObject>("Items/" + id);
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, velocity.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(velocity) * Quaternion.Euler(90, 0, 0) : Quaternion.identity);
            var p = go.GetComponent<Projectile>();
            p.owner = owner; p.born = Time.time;
            p.rb = go.GetComponent<Rigidbody>();
            if (p.kind == Kind.Bubble) p.StartCoroutine(p.Drift(velocity));
            else { p.rb.linearVelocity = velocity; }
            // never collide with the toy that fired it
            if (owner != null)
                foreach (var a in go.GetComponentsInChildren<Collider>())
                    foreach (var b in owner.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a, b);
            Destroy(go, p.kind == Kind.Plunger ? 9f : 7f);
            return p;
        }

        void FixedUpdate()
        {
            if (kind == Kind.Plunger && !done && rb != null && !rb.isKinematic && rb.linearVelocity.sqrMagnitude > 1f)
                rb.MoveRotation(Quaternion.LookRotation(rb.linearVelocity) * Quaternion.Euler(90, 0, 0));   // cup (+Y) leads
        }

        void OnCollisionEnter(Collision c)
        {
            if (done || Time.time - born < 0.03f) return;
            Vector3 p = Hit.Point(c);
            switch (kind)
            {
                case Kind.Balloon:
                    done = true;
                    Fx.Splash(p); Fx.Play("splash", p, 1f);
                    if (c.rigidbody != null) Targets.Push(c.rigidbody, (rb.linearVelocity.normalized + Vector3.up * 0.5f).normalized * 9f);
                    Destroy(gameObject);
                    break;
                case Kind.Plunger:
                    done = true;
                    Fx.Play("thwock", p, 1f);
                    if (c.rigidbody != null && !c.rigidbody.isKinematic)
                    {
                        var j = gameObject.AddComponent<FixedJoint>(); j.connectedBody = c.rigidbody; j.breakForce = 2500f;
                        Targets.Push(c.rigidbody, (transform.up + Vector3.up * 0.35f).normalized * 7f);   // the cup (+Y) leads the flight
                    }
                    else rb.isKinematic = true;
                    break;
            }
        }

        // ---------------- bubble ----------------
        IEnumerator Drift(Vector3 v)
        {
            rb.isKinematic = true;
            float t = 0f; Vector3 start = transform.position;
            while (caught == null && t < 4.5f)
            {
                t += Time.fixedDeltaTime;
                var target = Targets.Aim(transform.position, v);
                Vector3 steer = (target - transform.position).normalized * v.magnitude;
                v = Vector3.Lerp(v, steer, 0.04f);
                rb.MovePosition(transform.position + (v + new Vector3(Mathf.Sin(t * 5f), Mathf.Sin(t * 3.7f) * 0.6f, 0) * 0.35f) * Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            if (caught == null) { Pop(); yield break; }
            // carry the catch upward for a few seconds
            float lift = 0f;
            while (lift < 3.2f && caught != null && leash != null)
            {
                lift += Time.fixedDeltaTime;
                rb.MovePosition(transform.position + new Vector3(Mathf.Sin(lift * 2f) * 0.3f, 1.1f, 0) * Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            Pop();
        }

        void OnTriggerEnter(Collider other)
        {
            if (kind != Kind.Bubble || caught != null || done) return;
            var o = other.attachedRigidbody;
            if (o == null || o.isKinematic || o.GetComponent<Projectile>() != null) return;
            if (owner != null && o.transform.IsChildOf(owner.transform)) return;
            caught = o;
            leash = gameObject.AddComponent<SpringJoint>();
            leash.connectedBody = o; leash.autoConfigureConnectedAnchor = false; leash.connectedAnchor = Vector3.zero; leash.anchor = Vector3.zero;
            leash.spring = 400f * Mathf.Max(1f, o.mass); leash.damper = 20f * Mathf.Max(1f, o.mass); leash.maxDistance = 0.1f;
            var hero = o.GetComponentInParent<RagdollBody>(); if (hero != null) { hero.GoLimp(3.5f); hero.SetFace("wow", 3f); }
            Fx.Play("bubble", transform.position, 0.8f, 0.8f);
            transform.localScale *= 1.6f;
        }

        void Pop()
        {
            if (done) return;
            done = true;
            Fx.Play("bubble_pop", transform.position, 0.9f);
            Fx.Sparkle(transform.position, UiKit.Hex("#BFEAFF"));
            Destroy(gameObject);
        }
    }
}
