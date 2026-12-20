// Thudland — smashable props. A hard enough hit (or a blast) pops the prop into chunky foam pieces in its own
// colours; the present bursts into confetti and drops a random toy instead.
using UnityEngine;

namespace Vibeskill.Thudland
{
    public sealed class Breakable : MonoBehaviour
    {
        public float breakSpeed = 7.5f;
        public int pieces = 7;
        public bool gift;

        bool broken;
        float born;
        static Mesh chunk;

        void Start() { born = Time.time; }

        void OnCollisionEnter(Collision c)
        {
            if (Time.time - born < 0.6f) return;                 // not while popping in
            if (c.relativeVelocity.magnitude >= breakSpeed) Break(c.relativeVelocity * 0.25f);
        }

        public void Break(Vector3 push)
        {
            if (broken) return;
            broken = true;
            var rend = GetComponentInChildren<Renderer>();
            Bounds b = rend != null ? rend.bounds : new Bounds(transform.position, Vector3.one * 0.6f);
            if (gift)
            {
                Fx.Confetti(b.center, Vector3.up, 120); Fx.Play("confetti", b.center, 1f); Fx.Play("chime", b.center, 0.9f);
                var toys = System.Array.FindAll(Catalog.All, d => d.cat == Cat.Toys);
                var pick = toys[Random.Range(0, toys.Length)];
                var it = Item.Spawn(pick.id, b.center + Vector3.up * 0.3f, Quaternion.Euler(0, Random.Range(0, 360), 0));
                if (it != null) foreach (var r in it.GetComponentsInChildren<Rigidbody>()) r.AddForce(Vector3.up * 4f, ForceMode.VelocityChange);
            }
            else
            {
                Fx.Puff(b.center, UiKit.Cream, 12); Fx.Play("pop", b.center, 1f, 0.7f); Fx.Shake(0.1f);
                var mats = rend != null ? rend.sharedMaterials : null;
                float size = Mathf.Max(b.size.x, b.size.y, b.size.z) * 0.32f;
                for (int i = 0; i < pieces; i++)
                {
                    var go = new GameObject("Chunk");
                    go.transform.SetPositionAndRotation(b.center + Vector3.Scale(Random.insideUnitSphere, b.extents * 0.6f), Random.rotation);
                    go.transform.localScale = new Vector3(size * Random.Range(0.6f, 1.2f), size * Random.Range(0.25f, 0.5f), size * Random.Range(0.5f, 1f));
                    go.AddComponent<MeshFilter>().sharedMesh = Chunk();
                    var mr = go.AddComponent<MeshRenderer>();
                    if (mats != null && mats.Length > 0) mr.sharedMaterial = mats[i % mats.Length];
                    go.AddComponent<BoxCollider>();
                    var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.4f; rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.linearVelocity = push + (go.transform.position - b.center).normalized * Random.Range(2f, 5f) + Vector3.up * 2f;
                    rb.angularVelocity = Random.insideUnitSphere * 8f;
                    go.AddComponent<Fade>().life = Random.Range(3.5f, 5f);
                }
            }
            var item = GetComponent<Item>();
            if (item != null) item.Despawn(0.01f); else Destroy(gameObject);
        }

        /// <summary>Unit cube with hard edges, shared by all chunks (they are small and short-lived).</summary>
        static Mesh Chunk()
        {
            if (chunk != null) return chunk;
            const float h = 0.5f;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                int i0 = verts.Count;
                foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    verts.Add(n * h + u * a * h + v * b * h);
                tris.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });   // clockwise seen from outside
            }
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            foreach (var n in axes)
            {
                var u = n == Vector3.up ? Vector3.right : Vector3.up; var v = Vector3.Cross(n, u);
                Face(n, u, v); Face(-n, -u, v);
            }
            chunk = new Mesh { name = "Chunk" };
            chunk.SetVertices(verts); chunk.SetTriangles(tris, 0);
            chunk.RecalculateNormals(); chunk.RecalculateBounds();
            return chunk;
        }
    }

    /// <summary>Shrinks a debris piece away after its life.</summary>
    public sealed class Fade : MonoBehaviour
    {
        public float life = 4f;
        float t; Vector3 s;
        void Start() { s = transform.localScale; }
        void Update()
        {
            t += Time.deltaTime;
            if (t > life) { float k = (t - life) / 0.4f; transform.localScale = s * Mathf.Max(0f, 1f - k); if (k >= 1f) Destroy(gameObject); }
        }
    }
}
