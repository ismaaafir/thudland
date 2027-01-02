// Thudland — every spawned thing carries an Item on its root: id for save/load, the live registry,
// tap-to-activate routing and a soft pop-in / shrink-out. Also: aim targets and small shared interfaces.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    /// <summary>A tap (short press without dragging) on the thing calls Activate.</summary>
    public interface IActivatable { void Activate(); }

    /// <summary>Told when the finger grabs or lets go (animals go limp; vehicles stop driving).</summary>
    public interface IGrabListener { void OnGrabbed(bool held, Vector3 throwVelocity); }

    /// <summary>A living thing that toys, blasts and storms can knock over (animals, the Grumpstump).</summary>
    public interface IKnock { float TotalMass { get; } void Knock(Vector3 dv, float seconds); void Stun(float seconds); }

    public sealed class Item : MonoBehaviour
    {
        public string id;
        public int variant;                       // tint index for foam blocks, saved with the scene
        public bool saved = true;                 // projectiles and debris are not saved
        public bool stays;                        // part of a running night: CLEAR and LOAD leave it alone

        public static readonly List<Item> All = new List<Item>();

        /// <summary>The transform whose pose is saved: the animal's body, otherwise the root (which carries the rigidbody).</summary>
        public Transform PoseRoot
        {
            get { var a = GetComponent<AnimalBody>(); return a != null && a.body != null ? a.body.transform : transform; }
        }
        public const int MaxItems = 60;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Activate()
        {
            Progress.AddXp(2f);
            foreach (var a in GetComponentsInChildren<IActivatable>()) a.Activate();
        }

        public static Item Spawn(string id, Vector3 pos, Quaternion rot, bool pop = true, int variant = -1)
        {
            var prefab = Resources.Load<GameObject>("Items/" + id);
            if (prefab == null) { Debug.LogWarning("[Thudland] no prefab for " + id); return null; }
            var go = Instantiate(prefab, pos, rot);
            go.name = id;
            var item = go.TryGetComponent<Item>(out var existing) ? existing : go.AddComponent<Item>();
            item.id = id;
            var tint = go.GetComponent<Tint>();
            if (tint != null) item.variant = tint.Apply(variant);
            if (pop) item.StartCoroutine(item.PopIn());
            // keep the scene light on phones: drop the oldest saved item past the cap
            int count = 0; Item oldest = null;
            foreach (var it in All) if (it.saved) { count++; if (oldest == null) oldest = it; }
            if (count > MaxItems && oldest != null && oldest != item) oldest.Despawn();
            return item;
        }

        IEnumerator PopIn()
        {
            var t = transform; Vector3 s = t.localScale;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.22f)
            {
                float e = 1f + 0.22f * Mathf.Sin(k * Mathf.PI) * (1f - k);     // overshoot squash
                t.localScale = s * Mathf.Lerp(0.2f, 1f, Mathf.SmoothStep(0, 1, k)) * e;
                yield return null;
            }
            t.localScale = s;
        }

        public void Despawn(float shrink = 0.18f)
        {
            if (!isActiveAndEnabled) { Destroy(gameObject); return; }
            All.Remove(this);
            StartCoroutine(ShrinkOut(shrink));
        }

        IEnumerator ShrinkOut(float time)
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            var t = transform; Vector3 s = t.localScale;
            for (float k = 0; k < 1f; k += Time.deltaTime / Mathf.Max(time, 0.01f)) { t.localScale = s * (1f - k); yield return null; }
            Destroy(gameObject);
        }

        public static void ClearAll(bool everything = false)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count) continue; var it = All[i]; if (it != null && it.stays && !everything) continue;
                All.RemoveAt(i); if (it != null) Destroy(it.gameObject);      // off the list first: destroying it takes it off as well
            }
        }
    }

    public static class Hit
    {
        /// <summary>First contact point, or the midpoint of the two bodies when Unity reports no contacts.</summary>
        public static Vector3 Point(Collision c)
        {
            if (c.contactCount > 0) return c.GetContact(0).point;
            var a = c.collider != null ? c.collider.bounds.center : Vector3.zero;
            return c.body is Rigidbody r ? Vector3.Lerp(a, r.worldCenterOfMass, 0.5f) : a;
        }
    }

    /// <summary>What toys aim at: Thud's chest when he is close, otherwise straight ahead.</summary>
    public static class Targets
    {
        public static RagdollBody Hero;
        /// <summary>The walkable play space of the current map (x/z); disasters and spawns stay inside it.</summary>
        public static Bounds Area = new Bounds(Vector3.zero, new Vector3(11f, 20f, 11f));
        public static Vector3 Clamp(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, Area.min.x, Area.max.x); p.z = Mathf.Clamp(p.z, Area.min.z, Area.max.z);
            return p;
        }
        static readonly Dictionary<Object, float> lastPush = new Dictionary<Object, float>();

        public static Vector3 Aim(Vector3 from, Vector3 fallbackDir)
        {
            if (NightForest.Foe(from, out var foe)) return foe;      // during a night the toys are on Thud's side
            if (Hero != null && Hero.pelvis != null)
            {
                Vector3 p = Hero.pelvis.position + Vector3.up * 0.35f;
                if ((p - from).sqrMagnitude < 26f * 26f) return p;
            }
            fallbackDir.y = 0f;
            if (fallbackDir.sqrMagnitude < 1e-4f) fallbackDir = Vector3.forward;
            return from + fallbackDir.normalized * 6f + Vector3.up * 0.6f;
        }

        /// <summary>Kick anything by a velocity change. Heavy things move less (Δv scales with (25 kg / mass)^0.5 above 25 kg).
        /// A ragdoll segment spreads most of the kick over the whole body so it flies as one piece.</summary>
        public static void Push(Rigidbody rb, Vector3 dv, bool knock = true)
        {
            if (rb == null || rb.isKinematic) return;
            var hero = rb.GetComponentInParent<RagdollBody>();
            // one push per body per moment: a blast overlapping 11 ragdoll segments must not kick 11 times
            var living = hero == null ? rb.GetComponentInParent<IKnock>() : null;
            Object key = hero != null ? hero : living as Component; if (key == null) key = rb;
            if (lastPush.TryGetValue(key, out float tLast) && Time.time - tLast < 0.06f) return;
            lastPush[key] = Time.time;
            if (lastPush.Count > 256) lastPush.Clear();
            if (hero != null)
            {
                hero.GoLimp(1.8f);
                // up and over instead of a long slide out of the picture
                Vector3 flat = new Vector3(dv.x, 0f, dv.z) * 0.72f;
                dv = new Vector3(flat.x, Mathf.Max(dv.y, flat.magnitude * 0.75f), flat.z);
                hero.AddImpulse(dv * hero.TotalMass * 0.8f);
                rb.AddForce(dv * rb.mass * 0.6f, ForceMode.Impulse);
                if (knock) hero.SetFace(dv.magnitude > 11f ? "dizzy" : "ouch", 1.2f);
                return;
            }
            float m = living != null ? living.TotalMass : rb.mass;
            float k = m > 25f ? Mathf.Sqrt(25f / m) : 1f;
            if (living != null) { living.Knock(dv * k, knock ? 2.2f : 0f); return; }
            rb.AddForce(dv * k * rb.mass, ForceMode.Impulse);
        }
    }
}
