// Thudland — grab feedback: a touch ring under the finger, an elastic band from the ring to the grabbed spot, and a
// ribbon behind anything that is thrown fast. All drawn with the shared particle material (vertex colours).
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class GrabFx : MonoBehaviour
    {
        static GrabFx i;
        Transform ring; SpriteRenderer ringR, dotR;
        LineRenderer band;
        Rigidbody body; Vector3 local; Vector3 finger;
        float shown;                                          // 0..1, for the pop in and out

        static GrabFx I
        {
            get
            {
                if (i == null) { i = new GameObject("GrabFx").AddComponent<GrabFx>(); i.Build(); }
                return i;
            }
        }

        public static void Hold(Rigidbody rb, Vector3 point) { var f = I; f.body = rb; f.local = rb.transform.InverseTransformPoint(point); f.finger = point; f.shown = Mathf.Max(f.shown, 0.05f); }
        public static void Move(Vector3 fingerWorld) { if (i != null) i.finger = fingerWorld; }
        public static void Release() { if (i != null) i.body = null; }

        /// <summary>Ribbon behind a thrown body for a moment.</summary>
        public static void Trail(Rigidbody rb, float seconds)
        {
            if (rb == null) return;
            var go = new GameObject("ThrowTrail"); go.transform.SetParent(rb.transform, false);
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = Line; t.time = 0.38f; t.minVertexDistance = 0.08f; t.numCapVertices = 4; t.alignment = LineAlignment.View;
            t.widthCurve = new AnimationCurve(new Keyframe(0, 0.42f), new Keyframe(1, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(UiKit.Cream, 0), new GradientColorKey(UiKit.Yellow, 1) }, new[] { new GradientAlphaKey(0.75f, 0), new GradientAlphaKey(0f, 1) });
            t.colorGradient = g; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.receiveShadows = false;
            Destroy(go, seconds + 0.4f);
            go.AddComponent<TrailStop>().at = Time.time + seconds;
        }

        /// <summary>Fire tail for a falling meteor.</summary>
        public static void Comet(Transform rock)
        {
            var t = rock.gameObject.AddComponent<TrailRenderer>();
            t.sharedMaterial = Line; t.time = 0.34f; t.minVertexDistance = 0.1f; t.numCapVertices = 4; t.alignment = LineAlignment.View;
            t.widthCurve = new AnimationCurve(new Keyframe(0, 1.0f), new Keyframe(0.35f, 0.7f), new Keyframe(1, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(UiKit.Yellow, 0), new GradientColorKey(UiKit.Orange, 0.45f), new GradientColorKey(UiKit.Hex("#FF5F2E"), 1) }, new[] { new GradientAlphaKey(0.95f, 0), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1) });
            t.colorGradient = g; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.receiveShadows = false;
        }

        static Material line;
        static Material Line { get { if (line == null) { line = new Material(Fx.SoftMaterial); line.SetTexture("_BaseMap", Texture2D.whiteTexture); line.mainTexture = Texture2D.whiteTexture; } return line; } }

        void Build()
        {
            ring = new GameObject("Ring").transform; ring.SetParent(transform, false);
            ringR = ring.gameObject.AddComponent<SpriteRenderer>(); ringR.sprite = Disc(0.66f, 0.86f); ringR.color = UiKit.Yellow; ringR.sortingOrder = 5;
            var d = new GameObject("Outline").transform; d.SetParent(ring, false);
            dotR = d.gameObject.AddComponent<SpriteRenderer>(); dotR.sprite = Disc(0.58f, 0.96f); dotR.color = UiKit.Navy; dotR.sortingOrder = 4;
            var b = new GameObject("Band"); b.transform.SetParent(transform, false);
            band = b.AddComponent<LineRenderer>(); band.sharedMaterial = Line; band.positionCount = 2; band.numCapVertices = 5; band.alignment = LineAlignment.View;
            band.startColor = band.endColor = UiKit.Yellow; band.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; band.receiveShadows = false;
        }

        static Sprite Disc(float inner, float outer)
        {
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * N / 2f) / (N / 2f), e = 2f / N;
                px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01((r - inner) / e) * Mathf.Clamp01((outer - r) / e)));
            }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, N, N), Vector2.one * 0.5f, N);
        }

        void LateUpdate()
        {
            shown = Mathf.MoveTowards(shown, body != null ? 1f : 0f, Time.deltaTime * 7f);
            bool on = shown > 0.01f; ring.gameObject.SetActive(on); band.enabled = on && body != null;
            var cam = Camera.main; if (!on || cam == null) return;
            Vector3 toCam = (cam.transform.position - finger).normalized;
            float d = Vector3.Distance(cam.transform.position, finger);
            ring.position = finger + toCam * Mathf.Min(0.7f, d * 0.3f); ring.rotation = cam.transform.rotation;   // in front of the thing being held
            ring.localScale = Vector3.one * d * 0.105f * Mathf.SmoothStep(0.4f, 1f, shown);
            ringR.color = new Color(UiKit.Yellow.r, UiKit.Yellow.g, UiKit.Yellow.b, shown); dotR.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, shown * 0.9f);
            if (body == null) return;
            Vector3 p = body.transform.TransformPoint(local) + toCam * 0.3f; float stretch = Vector3.Distance(p, ring.position);
            band.SetPosition(0, p); band.SetPosition(1, ring.position); band.enabled = stretch > d * 0.045f;
            band.startWidth = d * 0.012f; band.endWidth = d * 0.018f;
        }
    }

    sealed class TrailStop : MonoBehaviour
    {
        public float at;
        void LateUpdate()
        {
            var cam = Camera.main;                       // the ribbon runs behind the body, never across his legs
            if (cam != null && transform.parent != null) transform.position = transform.parent.position + cam.transform.forward * 0.55f;
            if (Time.time > at) { var t = GetComponent<TrailRenderer>(); if (t != null) t.emitting = false; }
        }
    }
}
