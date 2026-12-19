// Thudland — the hero ragdoll: segment bodies, pose freeze/release, face expressions, impact feedback.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class RagdollBody : MonoBehaviour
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
            foreach (var n in new[] { "grin", "wow", "ouch", "dizzy" })
            {
                var t = Resources.Load<Texture2D>("Faces/face_" + n);
                if (t != null) faces[n] = t;
            }
            foreach (var rb in bodies)
            {
                var relay = rb.gameObject.GetComponent<ImpactRelay>() ?? rb.gameObject.AddComponent<ImpactRelay>();
                relay.owner = this;
            }
            SetFace(idleFace);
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
            SetFace("wow", 1.2f);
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
            idleFace = grabbed ? "wow" : "grin";
            if (faceUntil <= 0f) SetFace(idleFace);
        }

        void Update()
        {
            if (faceUntil > 0f && Time.time > faceUntil) { faceUntil = 0f; SetFace(idleFace); }
        }

        internal void OnImpact(Collision c)
        {
            if (Frozen) return;
            float speed = c.relativeVelocity.magnitude;
            if (speed < 3f || Time.time - lastThud < 0.12f) return;
            lastThud = Time.time;
            if (voice != null && thuds != null && thuds.Length > 0)
            {
                voice.pitch = Random.Range(0.9f, 1.12f);
                voice.PlayOneShot(thuds[Random.Range(0, thuds.Length)], Mathf.Clamp01(speed / 14f));
            }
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
