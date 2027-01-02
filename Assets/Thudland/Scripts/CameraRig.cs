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

        float blinkEnd = -1f, blinkNext;
        /// <summary>Time nearly stands still for a blink, so a hard landing is felt.</summary>
        /// <summary>The night shares the picture between Thud and his campfire.</summary>
        public Transform alsoShow;
        public void Blink(float seconds) { if (Time.unscaledTime < blinkNext || NightForest.Paused) return; blinkNext = Time.unscaledTime + 1.1f; blinkEnd = Time.unscaledTime + seconds; Time.timeScale = 0.06f; }
        void Update() { if (blinkEnd > 0f && Time.unscaledTime >= blinkEnd) { blinkEnd = -1f; Time.timeScale = NightForest.Paused ? 0f : 1f; } }
        void OnDisable() { if (blinkEnd > 0f) { blinkEnd = -1f; Time.timeScale = 1f; } }

        Vector3 focus;
        float pulled = 99f;
        public bool clearView = true;          // rise over low scenery that hides Thud
        float wide, lift, liftGoal, liftVel, liftHold, nextLook;
        Bounds[] low = System.Array.Empty<Bounds>();
        GrabThrow grab;
        Vector2 lastScreen;
        bool orbiting;
        float pinchStart, distStart;

        Camera cam;
        void Awake() { Instance = this; cam = GetComponent<Camera>(); if (cam == null) cam = Camera.main; }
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
        /// <summary>A storm has thrown Thud past the camera's shoulder: swing round until the storm is behind him again. The player's own turn wins for the rest of that storm.</summary>
        Disaster steered; float swing;
        void TurnToStorm()
        {
            if (Disaster.Current == null || orbiting) steered = Disaster.Current;
            if (steered == Disaster.Current || followYawOf != null || turn != 0f || target == null) { swing = 0f; return; }
            Vector3 to = Disaster.Point - target.position; to.y = 0f;
            float off = to.magnitude < 2f ? 0f : Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            float want = Mathf.Abs(off) < (Mathf.Abs(swing) > 5f ? 10f : 28f) ? 0f : Mathf.Clamp(off * 2.2f, -115f, 115f);
            swing = Mathf.MoveTowards(swing, want, 260f * Time.deltaTime); yaw += swing * Time.deltaTime;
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
            for (int i = 0; i < 5; i++) { need = i * 10f; if (!Hidden(need)) break; if (i == 4) { need = 20f; TurnToHim(); } }      // nothing is fully clear: from above is still better than flat
            if (need >= liftGoal) { if (need > liftGoal || need > 0f) liftHold = Time.time + 0.9f; liftGoal = need; }
            else if (Time.time > liftHold) liftGoal = need;
        }

        /// <summary>He stands right behind something tall: swing round to the nearest side he can be seen from.</summary>
        float turn;
        void TurnToHim()
        {
            if (followYawOf != null || Mathf.Abs(turn) > 0.5f) return;
            foreach (float by in new[] { 40f, -40f, 75f, -75f, 115f, -115f, 180f }) if (!Hidden(10f, by)) { turn = by; return; }
        }

        bool Hidden(float extra, float side = 0f)
        {
            Vector3 cam = focus - Quaternion.Euler(Mathf.Min(pitch + extra, Mathf.Max(pitch, maxPitch)), yaw + side, 0f) * Vector3.forward * distance;
            cam.y = Mathf.Max(cam.y, 0.4f);
            return Blocked(target.position + Vector3.up * 0.1f, cam) || Blocked(new Vector3(target.position.x, Mathf.Max(0.3f, target.position.y - 0.6f), target.position.z), cam);
        }

        bool Blocked(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; float len = d.magnitude; var ray = new Ray(from, d / len);
            // from the camera's side, so Thud's own body is met last
            if (Physics.Raycast(to, -d / len, out var hit, len - 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && (hit.rigidbody == null || (followYawOf == null && hit.rigidbody.GetComponentInParent<Vehicle>() != null))) return true;      // a parked truck hides him as well as a wall does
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
            if (orbiting || titleMode || followYawOf != null) turn = 0f;
            else if (turn != 0f) { float step = Mathf.Clamp(turn, -170f * Time.deltaTime, 170f * Time.deltaTime); yaw += step; turn -= step; }
            Vector3 goal = (target != null ? target.position : Vector3.zero) + offset;
            goal.y = Mathf.Max(goal.y, 0.6f);
            // a tornado or black hole shares the picture with Thud: look between them from a little further away
            bool show = !titleMode && clearView && Disaster.Showing;
            if (show) TurnToStorm(); else swing = 0f;
            bool hole = show && Disaster.Overhead;
            if (show) { Vector3 to = Disaster.Point - goal; to.y *= 0.5f; goal += Vector3.ClampMagnitude(to * (hole ? 0.6f : 0.45f), hole ? 4f : 3.2f); }
            if (!show && alsoShow != null && !titleMode && followYawOf == null) { Vector3 to = alsoShow.position - goal; to.y = 0f; goal += Vector3.ClampMagnitude(to * 0.5f, 2.6f); }
            wide = Mathf.MoveTowards(wide, hole ? 4.5f : show ? 3f : 0f, 3.5f * Time.deltaTime);
            focus = Vector3.Lerp(focus, goal, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            if (clearView && !titleMode) {
                Vector3 off = Vector3.ClampMagnitude(focus - goal, 1.6f), across = transform.right; float s = Vector3.Dot(off, across);
                focus = goal + off - across * (s - Mathf.Clamp(s, -0.75f, 0.75f));      // sideways less: the buttons live there
            }      // however fast he flies, he stays in view
            lift = titleMode || !clearView ? 0f : Mathf.SmoothDamp(lift, liftGoal, ref liftVel, 0.45f);
            if (Time.time >= nextLook) { nextLook = Time.time + 0.15f; LookForClearView(); }
            var rot = Quaternion.Euler(Mathf.Min(pitch + lift, Mathf.Max(pitch, maxPitch)), yaw, 0f);
            if (clearView && !titleMode && target != null && cam != null)
            {
                // whatever the view is busy with, Thud stays between the two button columns and above the tray
                Vector3 him = focus - (target.position + offset), across = rot * Vector3.right, ahead = Vector3.Cross(across, Vector3.up);
                float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect * (distance + wide) * (show ? 0.42f : 0.3f), s = Vector3.Dot(him, across), f = Vector3.Dot(him, ahead);
                if (!show) focus.y = Mathf.Min(focus.y, target.position.y + offset.y + 0.45f);      // falling fast: the picture falls with him, or he ends up behind the tray
                focus -= across * (s - Mathf.Clamp(s, -half, half)) + ahead * (f - Mathf.Clamp(f, hole ? -4f : -2.4f, show ? 1.2f : 0.45f));
            }
            Vector3 pos = focus - rot * Vector3.forward * (distance + wide);
            // something solid in the way: the view first rises over it (LookForClearView); only then it comes a little closer, never into Thud's face
            Vector3 back = pos - focus; float want = back.magnitude;
            if (want > 0.5f && Physics.SphereCast(focus, 0.35f, back / want, out var hit, want, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.rigidbody == null)
            {
                float d = Mathf.Max(hit.distance - 0.2f, titleMode || !clearView ? minDist * 0.6f : Mathf.Min(want, 5f));
                pulled = Mathf.MoveTowards(Mathf.Min(pulled, want), d, Time.deltaTime * (titleMode || !clearView ? 99f : 7f));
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
