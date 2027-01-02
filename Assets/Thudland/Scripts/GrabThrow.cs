// Thudland — one-finger grab, swing and throw. A kinematic anchor follows the finger on a camera-facing plane
// through the grab point; a spring joint pulls the grabbed body to it. Releasing keeps the swing velocity plus
// a throw boost from the finger's recent motion. A short press without dragging is a tap: the thing does its
// own trick (Item.Activate / IActivatable). Touches that miss a body go to the camera rig (orbit/zoom).
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class GrabThrow : MonoBehaviour
    {
        public Camera cam;
        public CameraRig rig;
        public float spring = 900f, damper = 45f, throwBoost = 1.35f, maxThrowSpeed = 26f, grabRadius = 0.45f;
        public LayerMask grabMask = Physics.DefaultRaycastLayers;   // skips the invisible play walls (Ignore Raycast)

        public static GrabThrow Instance { get; private set; }
        public bool IsGrabbing => joint != null;
        public RagdollBody HeldHero => IsGrabbing ? heldRagdoll : null;
        /// <summary>Opens the hand: the thing has wriggled free, burnt or jumped. Null drops whatever is held; otherwise only that thing.</summary>
        public void Drop(Rigidbody what)
        {
            if (!IsGrabbing || (what != null && held != what && (held == null || held.transform.root != what.transform.root))) return;
            fingerVel = Vector3.zero; downTime = -99f; End();
        }
        public System.Action<Rigidbody> OnGrab, OnThrow;

        Rigidbody anchor, held;
        ConfigurableJoint joint;
        Plane dragPlane;
        Vector3 lastAnchor, fingerVel;
        int fingerId = -1;
        RagdollBody heldRagdoll;
        IGrabListener listener;
        float downTime; Vector2 downPos, lastPos;
        const float TapTime = 0.24f, TapSlopPx = 28f;

        void Awake()
        {
            Instance = this;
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
            downTime = Time.unscaledTime; downPos = lastPos = screen;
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
            // heavy things (trucks, the bull) get a stronger hand so they can still be lifted
            float m = Mathf.Max(1f, rb.mass);
            var d = new JointDrive { positionSpring = spring * m, positionDamper = damper * m, maximumForce = Mathf.Max(4000f, 260f * m) };
            joint.xDrive = joint.yDrive = joint.zDrive = d;
            joint.targetPosition = Vector3.zero;
            if (heldRagdoll != null) heldRagdoll.SetGrabbed(true);
            GrabFx.Hold(rb, point);
            listener = rb.GetComponentInParent<IGrabListener>();
            listener?.OnGrabbed(true, Vector3.zero);
            OnGrab?.Invoke(rb);
        }

        void Move(Vector2 screen)
        {
            if (!IsGrabbing) { if (rig != null) rig.Orbit(screen); return; }
            lastPos = screen;
            var ray = cam.ScreenPointToRay(screen);
            if (!dragPlane.Raycast(ray, out float enter)) return;
            Vector3 p = ray.GetPoint(enter);
            p = Targets.Clamp(p); p.y = Mathf.Clamp(p.y, 0.15f, 12.5f);      // never below the floor, through a wall or the ceiling
            float dt = Mathf.Max(Time.deltaTime, 1e-3f);
            fingerVel = Vector3.Lerp(fingerVel, (p - lastAnchor) / dt, 0.35f);
            lastAnchor = p;
            anchor.MovePosition(p);
            GrabFx.Move(p);
        }

        void End()
        {
            if (IsGrabbing)
            {
                var rb = held; GrabFx.Release();
                Destroy(joint); joint = null; held = null;
                float slop = TapSlopPx * Screen.width / 1080f;
                if (Time.unscaledTime - downTime < TapTime && (lastPos - downPos).magnitude < slop && rb != null)
                {
                    if (heldRagdoll != null) heldRagdoll.SetGrabbed(false);
                    listener?.OnGrabbed(false, rb.linearVelocity);
                    var item = rb.GetComponentInParent<Item>();
                    if (item != null) item.Activate();
                    else rb.GetComponentInParent<IActivatable>()?.Activate();
                    heldRagdoll = null; listener = null; fingerId = -1;
                    return;
                }
                Vector3 v = Vector3.ClampMagnitude(fingerVel * throwBoost * Boosts.ThrowFactor, maxThrowSpeed * Boosts.ThrowFactor);
                if (heldRagdoll != null)
                {
                    foreach (var b in heldRagdoll.Bodies) b.linearVelocity = Vector3.Lerp(b.linearVelocity, v, 0.7f);
                    heldRagdoll.SetGrabbed(false);
                    if (v.magnitude > 8f) heldRagdoll.SetFace("shock", 1.4f);
                }
                else if (rb != null && listener == null) rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, v, 0.8f);
                listener?.OnGrabbed(false, v);
                if (v.magnitude > 7f && rb != null) GrabFx.Trail(heldRagdoll != null && heldRagdoll.pelvis != null ? heldRagdoll.pelvis : rb, 0.9f);
                if (v.magnitude > 7f && rb != null) Fx.Play("whoosh", rb.position, Mathf.Clamp01(v.magnitude / 20f));
                OnThrow?.Invoke(rb);
                heldRagdoll = null; listener = null;
            }
            else if (rig != null) rig.EndOrbit();
            fingerId = -1;
        }
    }
}
