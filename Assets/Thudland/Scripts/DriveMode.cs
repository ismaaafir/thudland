// Thudland — drive mode. Tapping a car seats Thud in it (pelvis pinned with a breakable joint, legs folded,
// collisions between him and the car ignored), hides the item tray and shows a one-thumb stick:
// put a finger down anywhere and drag — up/down is throttle, left/right steers. A hard crash breaks the
// joint and Thud flies out (drive mode ends with a toast); EXIT hops him out gently.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed class DriveMode : MonoBehaviour
    {
        public static DriveMode Instance { get; private set; }
        public static bool Active => Instance != null && Instance.car != null;

        // wired by ThudGame
        public RagdollBody hero;
        public CameraRig rig;
        public GrabThrow grab;
        public GameObject hud;
        public Transform canvas;
        public System.Func<IReadOnlyList<(Transform t, Vector3 p, Quaternion r)>> restPose;
        public System.Action<string> toast;

        Vehicle car;
        FixedJoint seat;
        readonly List<(Collider a, Collider b)> ignored = new List<(Collider, Collider)>();
        GameObject layer;
        RectTransform stickBase, stickKnob;
        int finger = -1;
        Vector2 origin, input;
        Transform prevTarget; float prevDist, prevPitch;
        const float StickRadius = 150f;

        readonly List<FixedJoint> straps = new List<FixedJoint>();
        const int SeatedLayer = 9;              // while seated Thud only touches the car, so dangling legs never drag on the floor
        readonly List<(GameObject go, int layer)> layers = new List<(GameObject, int)>();

        void Awake()
        {
            Instance = this;
            for (int l = 0; l < 32; l++) Physics.IgnoreLayerCollision(SeatedLayer, l, true);
        }

        public void Enter(Vehicle v)
        {
            if (Active || hero == null) return;
            car = v;
            var vrb = v.GetComponent<Rigidbody>();
            // seat point: kart/rocket in the cockpit, monster truck in the open back behind the cab
            var b = Bounds(v.gameObject);
            Vector3 seatLocal = v.kind == Vehicle.Kind.Truck
                ? v.transform.InverseTransformPoint(b.center) + new Vector3(0f, b.extents.y * 0.38f, -b.extents.z * 0.52f)
                : v.transform.InverseTransformPoint(b.center) + new Vector3(0f, b.extents.y * 0.15f, -b.extents.z * 0.18f);
            Vector3 seatWorld = v.transform.TransformPoint(seatLocal);
            // collisions off between Thud and the car before he appears inside it
            foreach (var hc in hero.GetComponentsInChildren<Collider>())
                foreach (var vc in v.GetComponentsInChildren<Collider>()) { Physics.IgnoreCollision(hc, vc, true); ignored.Add((hc, vc)); }
            float pelvisLocalY = hero.pelvis.transform.position.y - hero.transform.position.y;
            hero.ResetTo(restPose(), seatWorld - Vector3.up * Mathf.Max(0.3f, pelvisLocalY * 0.8f), Quaternion.LookRotation(Flat(v.transform.forward)), SitPose);
            layers.Clear();
            foreach (var hc in hero.GetComponentsInChildren<Collider>()) { layers.Add((hc.gameObject, hc.gameObject.layer)); hc.gameObject.layer = SeatedLayer; }
            seat = hero.pelvis.gameObject.AddComponent<FixedJoint>();
            seat.connectedBody = vrb;   // unbreakable: ejection is decided by impact speed (Crash), not joint stress spikes
            // hold the sitting pose (hips, chest, legs); head and arms keep flopping
            hero.Seated = true;
            foreach (var n in new[] { "Chest", "UpperLeg.L", "UpperLeg.R", "LowerLeg.L", "LowerLeg.R" })
            {
                var t = Find(hero.transform, n); if (t == null) continue;
                var fj = t.gameObject.AddComponent<FixedJoint>(); fj.connectedBody = vrb; straps.Add(fj);
            }
            hero.SetFace("grin");
            v.SetDriver(true, hero.TotalMass);
            // camera: chase the car
            prevTarget = rig.target; prevDist = rig.distance; prevPitch = rig.pitch;
            rig.target = v.transform; rig.followYawOf = v.transform; rig.distance = v.kind == Vehicle.Kind.Truck ? 9.5f : 7.5f; rig.pitch = 24f;
            grab.enabled = false;
            hud.SetActive(false);
            BuildUi();
            Fx.PlayUi("spawn");
            toast?.Invoke("Drag to drive!");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds;
            foreach (var r in rs) bb.Encapsulate(r.bounds); return bb;
        }

        /// <summary>Folded legs so Thud sits rather than stands through the floor.</summary>
        void SitPose()
        {
            foreach (var side in new[] { "L", "R" })
            {
                var ul = Find(hero.transform, "UpperLeg." + side); var ll = Find(hero.transform, "LowerLeg." + side);
                if (ul != null) ul.localRotation = ul.localRotation * Quaternion.Euler(-80f, 0, 0);
                if (ll != null) ll.localRotation = ll.localRotation * Quaternion.Euler(45f, 0, 0);
                var ua = Find(hero.transform, "UpperArm." + side);
                if (ua != null) ua.localRotation = ua.localRotation * Quaternion.Euler(-40f, 0, 0);   // hands toward the wheel
            }
        }

        static Transform Find(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var f = Find(c, n); if (f != null) return f; }
            return null;
        }

        void BuildUi()
        {
            layer = new GameObject("DriveLayer", typeof(RectTransform));
            var lt = (RectTransform)layer.transform; lt.SetParent(canvas, false);
            lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = lt.offsetMax = Vector2.zero;
            UiKit.Button(lt, "EXIT", UiKit.Orange, new Vector2(1, 1), new Vector2(-170, -150), new Vector2(260, 132), () => Exit(false), 40);
            stickBase = UiKit.Rect("StickBase", lt, Vector2.zero, Vector2.zero, new Vector2(540, 420), new Vector2(StickRadius * 2.2f, StickRadius * 2.2f));
            var bi = stickBase.gameObject.AddComponent<Image>(); bi.sprite = Circle(); bi.color = new Color(1, 1, 1, 0.35f); bi.raycastTarget = false;
            stickKnob = UiKit.Rect("Knob", stickBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
            var ki = stickKnob.gameObject.AddComponent<Image>(); ki.sprite = Circle(); ki.color = UiKit.Yellow; ki.raycastTarget = false;
            var ring = UiKit.Rect("Ring", stickKnob, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            ring.sprite = Circle(true); ring.color = UiKit.Navy; ring.raycastTarget = false;
        }

        static Sprite circle, circleRing;
        static Sprite Circle(bool ringOnly = false)
        {
            if (ringOnly ? circleRing != null : circle != null) return ringOnly ? circleRing : circle;
            const int S = 128; var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f));
                float a = Mathf.Clamp01(S / 2f - d);
                if (ringOnly) a *= Mathf.Clamp01(d - (S / 2f - 9f));
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
            if (ringOnly) circleRing = sp; else circle = sp;
            return sp;
        }

        void Update()
        {
            if (!Active) return;
            if (seat == null) { Exit(true); return; }               // the joint broke: crash!
            if (overrideUntil > Time.time) input = overrideInput; else ReadStick();
            car.DriveInput(input.y, input.x);
        }

        void ReadStick()
        {
            float scale = Screen.width / 1080f;
            bool down = false; Vector2 pos = default;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.touchCount == 0)
            {
                if (Input.GetMouseButtonDown(0) && !UiKit.PointerOverUi(Input.mousePosition)) { finger = -2; origin = Input.mousePosition; }
                if (finger == -2) { if (Input.GetMouseButton(0)) { down = true; pos = Input.mousePosition; } else finger = -1; }
            }
#endif
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (finger < 0 && t.phase == TouchPhase.Began && !UiKit.PointerOverUi(t.position)) { finger = t.fingerId; origin = t.position; }
                if (t.fingerId != finger) continue;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) finger = -1;
                else { down = true; pos = t.position; }
            }
            if (down)
            {
                Vector2 d = Vector2.ClampMagnitude((pos - origin) / scale, StickRadius);
                input = d / StickRadius;
                stickBase.anchoredPosition = origin / scale;
                stickKnob.anchoredPosition = d;
            }
            else { input = Vector2.zero; stickKnob.anchoredPosition = Vector2.zero; }
        }

        /// <summary>Test hook: drive without touches.</summary>
        public void SetInput(Vector2 v, float seconds) { overrideInput = v; overrideUntil = Time.time + seconds; }
        Vector2 overrideInput; float overrideUntil;

        /// <summary>Called by the car on a hard hit: Thud keeps flying at the car's speed before the impact.</summary>
        public void Crash(Vector3 carVelocity)
        {
            if (!Active) return;
            Exit(true);
            hero.AddImpulse((carVelocity * 1.1f + Vector3.up * 4f) * hero.TotalMass);
        }

        public void Exit(bool crashed)
        {
            if (car == null) return;
            car.SetDriver(false);
            if (seat != null) Destroy(seat);
            seat = null;
            foreach (var fj in straps) if (fj != null) Destroy(fj);
            straps.Clear();
            hero.Seated = false; hero.GoLimp(1.5f);
            foreach (var (go, l) in layers) if (go != null) go.layer = l;
            layers.Clear();
            var v = car; car = null;
            if (!crashed)
            {
                hero.AddImpulse((Vector3.up * 5f + v.transform.right * 2.5f) * hero.TotalMass);
                Fx.Play("boing", hero.pelvis.position, 0.8f, 1.2f);
            }
            else { hero.SetFace("dizzy", 2f); Fx.Shake(0.35f); toast?.Invoke("THUD FLEW OUT!"); }
            StartCoroutine(RestoreCollisions());
            rig.target = prevTarget; rig.followYawOf = null; rig.distance = prevDist; rig.pitch = prevPitch;
            grab.enabled = true;
            hud.SetActive(true);
            if (layer != null) Destroy(layer);
            input = Vector2.zero; finger = -1;
        }

        IEnumerator RestoreCollisions()
        {
            var list = new List<(Collider, Collider)>(ignored); ignored.Clear();
            yield return new WaitForSeconds(0.6f);
            foreach (var (a, b) in list) if (a != null && b != null) Physics.IgnoreCollision(a, b, false);
        }
    }
}
