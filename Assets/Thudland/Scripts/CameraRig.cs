// Thudland — third-person orbit camera that follows the hero; drag on empty space orbits, pinch zooms.
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform target;
        public float distance = 7.5f, minDist = 3f, maxDist = 16f;
        public float yaw = 0f, pitch = 26f, minPitch = 6f, maxPitch = 65f;
        public float followSharpness = 4f, orbitSpeed = 0.18f;
        public Vector3 offset = new Vector3(0f, 0.9f, 0f);
        public bool titleMode; public float titleYaw;
        public Transform followYawOf;           // drive mode: swing behind the car

        public static CameraRig Instance { get; private set; }
        float shake;
        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        Vector3 focus;
        float pulled = 99f;
        public bool clearView = true;          // rise over low scenery that hides Thud
        float wide, lift, liftGoal, liftVel, liftHold, nextLook;
        Bounds[] low = System.Array.Empty<Bounds>();
        GrabThrow grab;
        Vector2 lastScreen;
        bool orbiting;
        float pinchStart, distStart;

        void Awake() { Instance = this; }
        void Start() { if (target != null) focus = target.position; }

        public void BeginOrbit(Vector2 screen) { orbiting = true; lastScreen = screen; }
        public void Orbit(Vector2 screen)
        {
            if (!orbiting) return;
            Vector2 d = screen - lastScreen; lastScreen = screen;
            float scale = 1080f / Mathf.Max(1f, Screen.width);
            yaw += d.x * orbitSpeed * scale;
            pitch = Mathf.Clamp(pitch - d.y * orbitSpeed * 0.6f * scale, minPitch, maxPitch);
        }
        public void EndOrbit() { orbiting = false; }

        /// <summary>Bushes, benches and other pieces without a collider; the map hands them over when it loads.</summary>
        public float Lift => lift;
        public void SetScenery(Bounds[] pieces) { low = pieces; lift = liftGoal = 0f; }

        /// <summary>The smallest extra tilt that shows Thud whole. Rests while he is being dragged or the player turns the view.</summary>
        void LookForClearView()
        {
            if (titleMode || !clearView || orbiting || target == null) return;
            if (grab == null) grab = FindFirstObjectByType<GrabThrow>();
            if (grab != null && grab.IsGrabbing) return;
            float need = 0f;
            for (int i = 0; i < 4; i++) { need = i * 11f; if (!Hidden(need)) break; if (i == 3) need = 0f; }      // nothing helps: keep the player's angle
            if (need >= liftGoal) { if (need > liftGoal || need > 0f) liftHold = Time.time + 0.9f; liftGoal = need; }
            else if (Time.time > liftHold) liftGoal = need;
        }

        bool Hidden(float extra)
        {
            Vector3 cam = focus - Quaternion.Euler(Mathf.Min(pitch + extra, Mathf.Max(pitch, maxPitch)), yaw, 0f) * Vector3.forward * distance;
            cam.y = Mathf.Max(cam.y, 0.4f);
            return Blocked(target.position + Vector3.up * 0.1f, cam) || Blocked(new Vector3(target.position.x, Mathf.Max(0.3f, target.position.y - 0.6f), target.position.z), cam);
        }

        bool Blocked(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; float len = d.magnitude; var ray = new Ray(from, d / len);
            // from the camera's side, so Thud's own body is met last
            if (Physics.Raycast(to, -d / len, out var hit, len - 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.rigidbody == null) return true;
            foreach (var b in low) if (!b.Contains(from) && b.IntersectRay(ray, out float at) && at < len - 0.3f) return true;
            return false;
        }

        void LateUpdate()
        {
            if (Input.touchCount == 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float dd = Vector2.Distance(a.position, b.position);
                if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began) { pinchStart = dd; distStart = distance; }
                else if (pinchStart > 1f) distance = Mathf.Clamp(distStart * pinchStart / Mathf.Max(dd, 1f), minDist, maxDist);
            }
#if UNITY_EDITOR || UNITY_STANDALONE
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 0.6f, minDist, maxDist);
#endif
            if (titleMode) yaw = titleYaw + 34f * Mathf.Sin(Time.time * 0.32f);      // sways round his front
            if (followYawOf != null && !orbiting) yaw = Mathf.LerpAngle(yaw, followYawOf.eulerAngles.y, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
            Vector3 goal = (target != null ? target.position : Vector3.zero) + offset;
            goal.y = Mathf.Max(goal.y, 0.6f);
            // a tornado or black hole shares the picture with Thud: look between them from a little further away
            bool show = !titleMode && clearView && Disaster.Showing;
            if (show) { Vector3 to = Disaster.Point - goal; to.y *= 0.5f; goal += Vector3.ClampMagnitude(to * 0.45f, 3.2f); }
            wide = Mathf.MoveTowards(wide, show ? 3f : 0f, 3.5f * Time.deltaTime);
            focus = Vector3.Lerp(focus, goal, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            if (clearView && !titleMode) focus = goal + Vector3.ClampMagnitude(focus - goal, 2.4f);      // however fast he flies, he stays in view
            lift = titleMode || !clearView ? 0f : Mathf.SmoothDamp(lift, liftGoal, ref liftVel, 0.45f);
            if (Time.time >= nextLook) { nextLook = Time.time + 0.15f; LookForClearView(); }
            var rot = Quaternion.Euler(Mathf.Min(pitch + lift, Mathf.Max(pitch, maxPitch)), yaw, 0f);
            Vector3 pos = focus - rot * Vector3.forward * (distance + wide);
            // don't let walls block the view: pull in in front of any static wall between focus and camera
            Vector3 back = pos - focus; float want = back.magnitude;
            if (want > 0.5f && Physics.SphereCast(focus, 0.35f, back / want, out var hit, want, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.rigidbody == null)
            {
                float d = Mathf.Max(hit.distance - 0.2f, minDist * 0.6f);
                pulled = d < pulled ? d : Mathf.MoveTowards(pulled, d, Time.deltaTime * 6f);   // snap in, ease out
            }
            else pulled = Mathf.MoveTowards(pulled, want, Time.deltaTime * 6f);
            pulled = Mathf.Min(pulled, want);
            pos = focus + back.normalized * pulled;
            pos.y = Mathf.Max(pos.y, 0.4f);
            if (shake > 0.001f)
            {
                pos += Random.insideUnitSphere * shake * 0.6f;
                shake *= Mathf.Exp(-9f * Time.deltaTime);
            }
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos, Vector3.up));
        }
    }
}
