// Thudland — gradient sky dome and a ring of soft vinyl clouds that drift slowly. MapManager recolours both with the
// map, time of day and weather. Meshes are generated once (about 4k triangles in total).
using System.Collections.Generic;
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class Sky : MonoBehaviour
    {
        Material skyMat, cloudMat;
        Transform dome, ring;
        Camera cam;

        public static Sky Create(Camera cam)
        {
            var go = new GameObject("Sky"); var s = go.AddComponent<Sky>(); s.cam = cam;
            s.Build(); return s;
        }

        void Build()
        {
            var src = Resources.Load<Material>("Fx/Sky"); var csrc = Resources.Load<Material>("Fx/Cloud");
            if (src != null)
            {
                skyMat = new Material(src);
                dome = Part("Dome", Ico(3, _ => 1f), skyMat); dome.localScale = Vector3.one * 70f;
            }
            ring = new GameObject("Clouds").transform; ring.SetParent(transform, false);
            if (csrc == null) return;
            cloudMat = new Material(csrc);
            var rng = new System.Random(11); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            var meshes = new[] { Cloud(rng, 5), Cloud(rng, 4), Cloud(rng, 6) };
            for (int i = 0; i < 11; i++)
            {
                float a = (i + R(-0.25f, 0.25f)) / 11f * Mathf.PI * 2f, r = i % 2 == 0 ? R(56f, 62f) : R(44f, 58f);      // every second one low enough to be seen from the play camera
                var c = Part("Cloud" + i, meshes[i % 3], cloudMat); c.SetParent(ring, false);
                c.localPosition = new Vector3(Mathf.Cos(a) * r, i % 2 == 0 ? R(5.5f, 9f) : R(11f, 25f), Mathf.Sin(a) * r);
                c.localRotation = Quaternion.LookRotation(-new Vector3(c.localPosition.x, 0, c.localPosition.z));
                c.localScale = Vector3.one * R(2.6f, 4.4f);
            }
        }

        Transform Part(string n, Mesh m, Material mat)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return go.transform;
        }

        /// <summary>Colours for the current light. Returns the horizon colour (use it for the fog and the camera).</summary>
        public Color Apply(Color sky, string time, string weather)
        {
            bool night = time == "night", dusk = time == "dusk";
            Color.RGBToHSV(sky, out float h, out float s, out float v);
            Color top = night ? UiKit.Hex("#131F3F") : dusk ? UiKit.Hex("#6F8FD0") : Color.HSVToRGB(h, Mathf.Clamp01(s * 1.75f + 0.12f), v * 0.93f);
            Color hor = night ? UiKit.Hex("#38508A") : dusk ? UiKit.Hex("#FFC79B") : Color.Lerp(sky, Color.white, 0.55f);
            if (weather == "rain") { top = Color.Lerp(top, UiKit.Hex("#6E8196"), 0.6f); hor = Color.Lerp(hor, UiKit.Hex("#A9B8C6"), 0.6f); }
            else if (weather == "snow" && !night) { top = Color.Lerp(top, UiKit.Hex("#8FB2D6"), 0.45f); hor = Color.Lerp(hor, UiKit.Hex("#DCE8F2"), 0.5f); }
            if (skyMat != null) { skyMat.SetColor("_Top", top); skyMat.SetColor("_Horizon", hor); skyMat.SetFloat("_Stars", night && weather != "rain" ? 1f : 0f);
                Color disc = night ? UiKit.Hex("#FFF4D6") : UiKit.Hex("#FFF0C2"); disc.a = weather != "rain" && (night || dusk) ? 1f : 0f;
                skyMat.SetColor("_Disc", disc);
                skyMat.SetVector("_DiscDir", night ? new Vector4(0.13f, 0.062f, 0.95f, 0.9988f) : new Vector4(-0.22f, 0.13f, 0.95f, 0.9945f));   // moon high right, sun low left of the barn
            }
            if (cloudMat != null)
            {
                Color c = night ? UiKit.Hex("#7486B8") : dusk ? UiKit.Hex("#FFE3D0") : weather == "rain" ? UiKit.Hex("#B4C0CC") : Color.white;
                cloudMat.SetColor("_BaseColor", c); cloudMat.SetColor("_EmissionColor", c * (night ? 0.08f : 0.3f));
            }
            return hor;
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam != null && dome != null) dome.position = cam.transform.position - Vector3.up * 1.5f;
            if (ring != null) ring.Rotate(Vector3.up, 0.35f * Time.deltaTime, Space.World);
        }

        // ---------------- meshes ----------------
        static Mesh Cloud(System.Random rng, int blobs)
        {
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            var parts = new List<CombineInstance>(); var ball = Ico(2, _ => 1f);
            for (int i = 0; i < blobs; i++)
            {
                float k = blobs == 1 ? 0.5f : i / (float)(blobs - 1), mid = 1f - Mathf.Abs(k - 0.5f) * 2f;
                float r = Mathf.Lerp(0.55f, 1.1f, mid) * R(0.9f, 1.1f);
                parts.Add(new CombineInstance { mesh = ball, transform = Matrix4x4.TRS(new Vector3((k - 0.5f) * 3.4f, r * 0.55f, R(-0.25f, 0.25f)), Quaternion.identity, new Vector3(r, r * 0.92f, r * 0.85f)) });
            }
            var m = new Mesh { name = "Cloud" }; m.CombineMeshes(parts.ToArray());
            var vs = m.vertices;                                       // flat-ish bottoms
            for (int i = 0; i < vs.Length; i++) if (vs[i].y < 0f) vs[i].y *= 0.25f;
            m.vertices = vs; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static Mesh Ico(int sub, System.Func<Vector3, float> radius)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3> { new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0), new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t), new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int s = 0; s < sub; s++)
            {
                var mid = new Dictionary<long, int>(); var nf = new List<int>(f.Count * 4);
                int M(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int id)) return id;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized); mid[key] = v.Count - 1; return v.Count - 1;
                }
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = M(f[i], f[i + 1]), b = M(f[i + 1], f[i + 2]), c = M(f[i + 2], f[i]);
                    nf.AddRange(new[] { f[i], a, c, f[i + 1], b, a, f[i + 2], c, b, a, b, c });
                }
                f = nf;
            }
            var m = new Mesh { name = "Ico" }; m.SetVertices(v); m.SetTriangles(f, 0); m.SetNormals(v); m.RecalculateBounds(); return m;
        }
    }
}
