// Thudland — one-finger grab, swing and throw. A kinematic anchor follows the finger on a camera-facing plane
// through the grab point; a spring joint pulls the grabbed body to it. Releasing keeps the swing velocity plus
// a throw boost from the finger's recent motion. Touches that miss a body go to the camera rig (orbit/zoom).
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class GrabThrow : MonoBehaviour
    {
        public Camera cam;
        public CameraRig rig;
        public float spring = 900f, damper = 45f, throwBoost = 1.35f, maxThrowSpeed = 26f, grabRadius = 0.45f;
        public LayerMask grabMask = ~0;

        public bool IsGrabbing => joint != null;
        public System.Action<Rigidbody> OnGrab, OnThrow;

        Rigidbody anchor, held;
        ConfigurableJoint joint;
        Plane dragPlane;
        Vector3 lastAnchor, fingerVel;
        int fingerId = -1;
        RagdollBody heldRagdoll;

        void Awake()
        {
            var go = new GameObject("GrabAnchor");
            anchor = go.AddComponent<Rigidbody>();
            anchor.isKinematic = true;
            if (cam == null) cam = Camera.main;
        }

        void Update()
        {
            if (cam == null) return;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.touchCount == 0)
            {
                if (Input.GetMouseButtonDown(0)) Begin(-2, Input.mousePosition);
                else if (Input.GetMouseButton(0) && fingerId == -2) Move(Input.mousePosition);
                else if (Input.GetMouseButtonUp(0) && fingerId == -2) End();
                return;
            }
#endif
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && fingerId == -1 && Input.touchCount == 1) Begin(t.fingerId, t.position);
                else if (t.fingerId == fingerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) Move(t.position);
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) End();
                }
            }
            if (Input.touchCount > 1 && IsGrabbing) End();   // second finger = camera gesture
        }

        void Begin(int id, Vector2 screen)
        {
            if (UiKit.PointerOverUi(screen)) return;
            var ray = cam.ScreenPointToRay(screen);
            Rigidbody rb = null; Vector3 point = default;
            if (Physics.Raycast(ray, out var hit, 200f, grabMask, QueryTriggerInteraction.Ignore) && hit.rigidbody != null && !hit.rigidbody.isKinematic)
            { rb = hit.rigidbody; point = hit.point; }
            else if (Physics.SphereCast(ray, grabRadius, out var sh, 200f, grabMask, QueryTriggerInteraction.Ignore) && sh.rigidbody != null && !sh.rigidbody.isKinematic)
            { rb = sh.rigidbody; point = sh.point; }
            if (rb == null) { if (rig != null) rig.BeginOrbit(screen); fingerId = id; return; }

            fingerId = id;
            held = rb;
            heldRagdoll = rb.GetComponentInParent<RagdollBody>();
            dragPlane = new Plane(-cam.transform.forward, point);
            anchor.position = point; lastAnchor = point; fingerVel = Vector3.zero;
            joint = rb.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = anchor;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = rb.transform.InverseTransformPoint(point);
            joint.connectedAnchor = Vector3.zero;
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Free;
            var d = new JointDrive { positionSpring = spring * Mathf.Max(1f, rb.mass), positionDamper = damper * Mathf.Max(1f, rb.mass), maximumForce = 4000f };
            joint.xDrive = joint.yDrive = joint.zDrive = d;
            joint.targetPosition = Vector3.zero;
            if (heldRagdoll != null) heldRagdoll.SetGrabbed(true);
            OnGrab?.Invoke(rb);
        }

        void Move(Vector2 screen)
        {
            if (!IsGrabbing) { if (rig != null) rig.Orbit(screen); return; }
            var ray = cam.ScreenPointToRay(screen);
            if (!dragPlane.Raycast(ray, out float enter)) return;
            Vector3 p = ray.GetPoint(enter);
            p.y = Mathf.Max(p.y, 0.15f);                       // never drag below the floor
            float dt = Mathf.Max(Time.deltaTime, 1e-3f);
            fingerVel = Vector3.Lerp(fingerVel, (p - lastAnchor) / dt, 0.35f);
            lastAnchor = p;
            anchor.MovePosition(p);
        }

        void End()
        {
            if (IsGrabbing)
            {
                var rb = held;
                Destroy(joint); joint = null; held = null;
                Vector3 v = Vector3.ClampMagnitude(fingerVel * throwBoost, maxThrowSpeed);
                if (heldRagdoll != null)
                {
                    foreach (var b in heldRagdoll.Bodies) b.linearVelocity = Vector3.Lerp(b.linearVelocity, v, 0.7f);
                    heldRagdoll.SetGrabbed(false);
                    if (v.magnitude > 8f) heldRagdoll.SetFace("wow", 1.0f);
                }
                else if (rb != null) rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, v, 0.8f);
                OnThrow?.Invoke(rb);
                heldRagdoll = null;
            }
            else if (rig != null) rig.EndOrbit();
            fingerId = -1;
        }
    }
}
