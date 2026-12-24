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
            focus = Vector3.Lerp(focus, goal, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos = focus - rot * Vector3.forward * distance;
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
