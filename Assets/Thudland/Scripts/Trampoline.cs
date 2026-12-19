// Thudland — bouncy pad: anything landing on it gets launched up (with a squash on the pad).
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class Trampoline : MonoBehaviour
    {
        public float launchSpeed = 11f;
        public Transform mat;
        float squash;

        void OnCollisionEnter(Collision c)
        {
            var rb = c.rigidbody;
            if (rb == null || rb.isKinematic) return;
            var ragdoll = rb.GetComponentInParent<RagdollBody>();
            if (ragdoll != null)
            {
                foreach (var b in ragdoll.Bodies) { var v = b.linearVelocity; v.y = Mathf.Max(v.y, launchSpeed); b.linearVelocity = v; }
                ragdoll.SetFace("wow", 1.2f);
            }
            else { var v = rb.linearVelocity; v.y = Mathf.Max(v.y, launchSpeed); rb.linearVelocity = v; }
            squash = 1f;
            Haptics.Tap(false);
        }

        void Update()
        {
            if (mat == null) return;
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);
            float s = 1f - 0.35f * Mathf.Sin(squash * Mathf.PI);
            mat.localScale = new Vector3(1f, s, 1f);
        }
    }
}
