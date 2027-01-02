// Thudland — builds the four map prefabs (Resources/Maps/<id>) and their picker thumbnails (Resources/MapThumbs/<id>)
// from the scenery art (Art/Scenery, CC0 kits repainted + our own pieces) and generated ground textures (Art/Ground).
// Layouts are written out here so every build produces the same maps. The camera starts looking toward +Z,
// so each map's landmark sits at the back (+Z) behind Thud; the play area is 34 x 34 m with invisible walls.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vibeskill.Thudland.EditorTools
{
    public static class ThudlandMaps
    {
        const string Root = "Assets/Thudland", Scenery = Root + "/Art/Scenery", Ground = Root + "/Art/Ground",
                     MapsDir = Root + "/Resources/Maps", ThumbDir = Root + "/Resources/MapThumbs", MatDir = Root + "/Materials/Ground";
        const float Half = 17f, Clearing = 13f;      // the forest is a smaller place
        static float wall = Half;
        static readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();

        public static string Build()
        {
            Log.Clear();
            foreach (var d in new[] { MapsDir, ThumbDir, MatDir }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            ImportScenery(); ImportGround();
            int n = 0;
            foreach (var id in MapManager.Ids)
            {
                try
                {
                    var go = BuildMap(id);
                    if (go == null) continue;
                    n++;
                    // the committed pictures are in-game captures (DevTest mapthumbs); a build machine must not repaint them
                    if (!File.Exists(ThumbDir + "/" + id + ".png")) Thumb(id, go);
                }
                catch (System.Exception e) { Log.Append($"{id} failed: {e.Message} @ {e.StackTrace?.Split('\n')[0]}; "); }
            }
            AssetDatabase.SaveAssets();
            return $"maps {n}/{MapManager.Ids.Length}; " + Log;
        }

        static void ImportScenery()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Scenery }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var mi = AssetImporter.GetAtPath(p) as ModelImporter; if (mi == null) continue;
                bool dirty = false;
                if (!mi.isReadable) { mi.isReadable = true; dirty = true; }
                if (mi.importAnimation || mi.importCameras || mi.importLights) { mi.importAnimation = mi.importCameras = mi.importLights = false; dirty = true; }
                if (mi.materialName != ModelImporterMaterialName.BasedOnMaterialName) { mi.materialName = ModelImporterMaterialName.BasedOnMaterialName; dirty = true; }
                if (dirty) mi.SaveAndReimport();
            }
        }

        static void ImportGround()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Ground }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null || ti.wrapMode == TextureWrapMode.Repeat) continue;
                ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.maxTextureSize = 1024; ti.anisoLevel = 4; ti.SaveAndReimport();
            }
        }

        static readonly Dictionary<Material, float> tileMetres = new Dictionary<Material, float>();
        static Material GroundMat(string tex, float metresPerTile, float smooth = 0.15f, float alpha = 1f, float tint = 1f)
        {
            string path = MatDir + "/G_" + tex + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Ground + "/" + tex + ".png");
            m.SetTexture("_BaseMap", t); m.mainTexture = t; m.SetColor("_BaseColor", new Color(tint, tint, tint, alpha)); m.color = new Color(tint, tint, tint, alpha);   // tint < 1 keeps pale grounds from clipping
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            tileMetres[m] = metresPerTile;                       // Plane() turns this into tiling for its size
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- placing ----------------
        static Transform root;
        static int seed;
        static float R() { seed = seed * 1103515245 + 12345; return ((seed >> 8) & 0xFFFF) / 65535f; }
        static float R(float a, float b) => a + (b - a) * R();

        static GameObject Place(string piece, float x, float z, float yaw = 0f, float scale = 1f, bool collide = true, float y = 0f)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(piece.StartsWith("Assets/") ? piece : Scenery + "/" + piece + ".fbx");
            if (model == null) { Log.Append("missing " + piece + "; "); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * go.transform.localRotation;
            go.transform.localScale = go.transform.localScale * scale;
            ThudlandItems.Remap(go);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            if (collide)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
            return go;
        }

        static void Swap(GameObject go, string from, string to)
        {
            var dst = ThudlandItems.KitMaterial(to); if (go == null || dst == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++) if (arr[i] != null && arr[i].name == from) arr[i] = dst;
                r.sharedMaterials = arr;
            }
        }

        /// <summary>Several swaps at once, so a colour that was just put on is not swapped again.</summary>
        static void Recolor(GameObject go, Dictionary<string, string> map)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++) if (arr[i] != null && map.TryGetValue(arr[i].name, out var to)) { var dst = ThudlandItems.KitMaterial(to); if (dst != null) arr[i] = dst; }
                r.sharedMaterials = arr;
            }
        }

        static readonly List<Vector4> lamps = new List<Vector4>();
        static void Lamp(float x, float z)
        {
            var l = Place("sc_lantern", x, z, 0f, 1.9f, false); Swap(l, "K_warm", "K_window"); Swap(l, "K_yellowdk", "K_window"); lamps.Add(new Vector4(x, 1.86f, z, 3.4f));
        }

        /// <summary>Two rings of low rolling hills far outside the play area, so the world ends in a landscape and not in a line.</summary>
        static void Hills(string near, string far, int seedling, bool sea = false)
        {
            foreach (var (mat, radius, height, k) in new[] { (far, 54f, 7.6f, 1), (near, 45f, 4.8f, 0) })
            {
                const int N = 96; var v = new List<Vector3>(); var t = new List<int>(); float ph = seedling * 1.7f + k * 2.3f;
                for (int i = 0; i <= N; i++)
                {
                    float a = i * Mathf.PI * 2f / N; Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    float h = 0.52f + 0.30f * Mathf.Sin(a * 3f + ph) + 0.20f * Mathf.Sin(a * 7f + ph * 2.1f) + 0.10f * Mathf.Sin(a * 13f + ph * 0.7f);
                    h = Mathf.Max(0.12f, h) * height; if (sea) h *= Mathf.Clamp01((0.55f - d.z) * 2.2f) + (k == 1 ? 0.55f * Mathf.Max(0f, Mathf.Sin(a * 5f + 0.8f)) * Mathf.Clamp01(d.z * 3f) : 0f);      // open water ahead, with a few islands
                    v.Add(d * (radius - 7f) + Vector3.up * -0.6f); v.Add(d * (radius - 3.5f) + Vector3.up * (h * 0.62f - 0.3f)); v.Add(d * radius + Vector3.up * (h - 0.3f)); v.Add(d * (radius + 4f) + Vector3.up * -0.6f);
                    if (i == 0) continue;
                    for (int q = 0; q < 3; q++) { int p = (i - 1) * 4 + q, r = i * 4 + q; t.AddRange(new[] { p, p + 1, r, r, p + 1, r + 1 }); }
                }
                var m = Finish(v, t); var ns = m.normals; if (ns[2].y < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
                var go = new GameObject("Hills" + k, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root, false); go.isStatic = true;
                go.GetComponent<MeshFilter>().sharedMesh = m; go.GetComponent<MeshRenderer>().sharedMaterial = ThudlandItems.KitMaterial(mat);
            }
        }

        /// <summary>A hanging string of coloured bulbs between two lanterns.</summary>
        static void FairyLights(Vector3 a, Vector3 b, float top = 2.22f, float sag = 0.42f, int bulbs = 9)
        {
            string[] colours = { "K_bulbo", "K_bulby", "K_bulbt", "K_bulbb" };
            Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.up * (top - sag * 4f * t * (1f - t));
            void Part(string n, Mesh m, string mat) { var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root, false); g.GetComponent<MeshFilter>().sharedMesh = m; g.GetComponent<MeshRenderer>().sharedMaterial = ThudlandItems.KitMaterial(mat); g.isStatic = true; }
            var wire = new List<Vector3>(); for (int i = 0; i <= 12; i++) wire.Add(At(i / 12f));
            Part("Wire", Tube(wire, 0.018f, 4), "K_navy");
            for (int i = 0; i < bulbs; i++) Part("Bulb", Bulb(At((i + 0.5f) / bulbs), 0.1f), colours[i % colours.Length]);
        }

        static Mesh Tube(List<Vector3> path, float radius, int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 d = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, side = Vector3.Cross(Vector3.up, d).normalized, up = Vector3.Cross(d, side);
                for (int k = 0; k < sides; k++) { float an = k * Mathf.PI * 2f / sides; v.Add(path[i] + (side * Mathf.Cos(an) + up * Mathf.Sin(an)) * radius); }
                if (i == 0) continue;
                for (int k = 0; k < sides; k++) { int p = (i - 1) * sides + k, q = (i - 1) * sides + (k + 1) % sides; t.AddRange(new[] { p, p + sides, q, q, p + sides, q + sides }); }
            }
            return Finish(v, t);
        }

        /// <summary>Drop-shaped bulb, eight sides, hanging from the given point.</summary>
        static Mesh Bulb(Vector3 at, float r)
        {
            const int N = 8; var v = new List<Vector3>(); var t = new List<int>();
            (float y, float w)[] rings = { (0f, 0.35f), (-0.55f, 0.75f), (-1.25f, 1f), (-1.95f, 0.72f), (-2.35f, 0.05f) };
            foreach (var (y, w) in rings) for (int k = 0; k < N; k++) { float an = k * Mathf.PI * 2f / N; v.Add(at + new Vector3(Mathf.Cos(an) * w, y, Mathf.Sin(an) * w) * r); }
            for (int i = 1; i < rings.Length; i++) for (int k = 0; k < N; k++) { int p = (i - 1) * N + k, q = (i - 1) * N + (k + 1) % N; t.AddRange(new[] { p, q, p + N, q, q + N, p + N }); }
            return Finish(v, t);
        }

        static Mesh Finish(List<Vector3> v, List<int> t)
        {
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, new Vector2[v.Count]); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        static void Plane(string name, Material m, Vector3 centre, Vector2 size, bool collide)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = name; go.transform.SetParent(root, false);
            go.transform.localPosition = centre; go.transform.localScale = new Vector3(size.x / 10f, 1, size.y / 10f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            var tiles = size / (tileMetres.TryGetValue(m, out float tm) ? tm : 8f);   // a Unity plane maps its texture once over the whole plane
            m.SetTextureScale("_BaseMap", tiles); m.mainTextureScale = tiles; EditorUtility.SetDirty(m);
            go.isStatic = true;
            if (!collide) Object.DestroyImmediate(go.GetComponent<Collider>());
            else go.GetComponent<MeshCollider>().sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Root + "/Settings/Prop.asset");
        }

        static void Bounds(float height = 14f)
        {
            var b = new GameObject("PlayBounds").transform; b.SetParent(root, false);
            void W(string n, Vector3 c, Vector3 s) { var w = new GameObject(n, typeof(BoxCollider)) { layer = 2 }; w.transform.SetParent(b, false); w.transform.localPosition = c; w.GetComponent<BoxCollider>().size = s; }
            const float T = 8f;      // thick: nothing thrown hard can step through in one physics tick
            float L = wall * 2 + 2f * T, H = height + 2f * T, y = height / 2;
            W("BoundL", new Vector3(-wall - T / 2, y, 0), new Vector3(T, H, L));
            W("BoundR", new Vector3(wall + T / 2, y, 0), new Vector3(T, H, L));
            W("BoundF", new Vector3(0, y, -wall - T / 2), new Vector3(L, H, T));
            W("BoundB", new Vector3(0, y, wall + T / 2), new Vector3(L, H, T));
            W("Ceiling", new Vector3(0, height + T / 2, 0), new Vector3(L, T, L));
        }

        /// <summary>Scenery ring just outside the play walls so the edges read as a place, not a cliff.</summary>
        static void Ring(string[] pieces, float dist, int count, float jitter, bool collide = false, float scaleMin = 0.9f, float scaleMax = 1.25f)
        {
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count * 4f; int side = (int)t; float u = (t - side) * 2f - 1f;
                float d = dist + R(-jitter, jitter); float along = u * (Half + 2f) + R(-1f, 1f);
                Vector3 p = side switch { 0 => new Vector3(along, 0, d), 1 => new Vector3(d, 0, -along), 2 => new Vector3(-along, 0, -d), _ => new Vector3(-d, 0, along) };
                if (side == 2) p.z -= 9f;      // behind the starting camera: far enough back never to block the view
                Place(pieces[i % pieces.Length], p.x, p.z, R(0, 360), R(scaleMin, scaleMax), collide);
            }
        }

        static MapInfo Begin(string id, string title, int s)
        {
            seed = s; wall = id == "night_forest" ? Clearing : Half;
            var go = new GameObject("Map_" + id);
            root = go.transform;
            var info = go.AddComponent<MapInfo>(); info.id = id; info.title = title;
            var sp = new GameObject("Spawn").transform; sp.SetParent(root, false); sp.localPosition = new Vector3(0, 0.02f, 0);
            info.spawn = sp;
            info.areaSize = new Vector3(wall * 2 - 1f, 28f, wall * 2 - 1f);
            return info;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static GameObject BuildMap(string id)
        {
            MapInfo info;
            switch (id)
            {
                case "toy_park":
                    info = Begin(id, "Toy Park", 101);
                    Plane("Ground", GroundMat("ground_grass", 6f, 0.1f), Vector3.zero, new Vector2(90, 90), true);
                    Plane("PlayFloor", GroundMat("ground_toypark", 12f, 0.2f, 1f, 0.8f), new Vector3(0, 0.012f, 0), new Vector2(37, 37), false);
                    Place("sc_slide", -8f, 9f, 90f); Place("sc_swings", 8f, 10f, 0f); Place("sc_pedestal", 0f, 8f, 0f, 1.3f);
                    Place("sc_bench", -12f, 2f, 90f); Place("sc_bench", 12f, 2f, -90f);
                    Place("sc_tree_round", -13f, 13f, 20f, 1.1f); Place("sc_tree_round", 13f, 14f, 120f, 1.2f); Place("sc_tree_fat", 0f, 15f, 0f, 1.1f);
                    for (int i = 0; i < 8; i++) Place(i % 2 == 0 ? "sc_bush" : "sc_flowers", R(-15f, 15f), R(11f, 15.5f), R(0, 360), R(0.8f, 1.2f), false);
                    // chunky foam wall all the way round in palette colours (low, so the camera sees over it)
                    string[] foam = { "K_teal", "K_yellow", "K_orange", "K_cream" };
                    for (int i = 0; i < 19; i++)      // a step outside the play walls: Thud never hangs over it
                    {
                        float fa = -18f + i * 2f;
                        foreach (var (px, pz, yaw) in new[] { (fa, 18.4f, 0f), (-18.4f, fa, 90f), (18.4f, fa, 90f), (fa, -18.4f, 0f) })
                        {
                            var w = Place("Assets/Thudland/Art/Props/foam_block.fbx", px, pz, yaw, 1f);
                            if (w == null) continue;
                            w.transform.localScale = Vector3.Scale(w.transform.localScale, new Vector3(3.3f, 1.4f, 1f));
                            Swap(w, "K_orange", foam[(i + (int)(yaw / 90f)) % foam.Length]);
                        }
                    }
                    Place("sc_slide", 10f, -4f, -90f); Place("sc_pedestal", -10f, -3f, 0f, 1f);
                    Lamp(-5.5f, 16f); Lamp(5.5f, 16f); Lamp(-16f, 4f); Lamp(16f, 4f); Lamp(-16f, -9f); Lamp(16f, -9f); Hills("K_hillg", "K_hillgf", 1);
                    Ring(new[] { "sc_tree_round", "sc_bush", "sc_tree_fat", "sc_bush_small" }, Half + 4f, 34, 1.5f);
                    info.sky = Hex("#9FE3F7"); info.ambientSky = Hex("#BFEAFF"); info.ambientEquator = Hex("#A9DDF0"); info.ambientGround = Hex("#E8D6BC");
                    info.defaults = "ramp:-5,3,180;trampoline:5,3,0;foam_block:-1.2,11.5,0,0.05;foam_block:0,11.5,0,0.05;foam_block:1.2,11.5,0,0.05;foam_block:-0.6,11.5,0,0.67;foam_block:0.6,11.5,0,0.67;foam_block:0,11.5,0,1.29;beach_ball:3,-3,0";
                    break;
                case "farm":
                    info = Begin(id, "Farm", 202);
                    Plane("Ground", GroundMat("ground_grass", 6f, 0.1f), Vector3.zero, new Vector2(90, 90), true);
                    Plane("Path", GroundMat("ground_dirt", 4f, 0.05f), new Vector3(0, 0.01f, 3f), new Vector2(4f, 20f), false);
                    Place("sc_barn", 0f, 14.5f, 180f);
                    Place("sc_tractor", 9f, 12f, -40f); Place("sc_log_stack", -9f, 14.5f, 0f);
                    for (int i = 0; i < 5; i++) for (int j = 0; j < 8; j++) Place("sc_corn", -14.5f + i * 1.3f, -2f + j * 1.4f, R(0, 360), R(0.9f, 1.1f), false);
                    for (int i = 0; i < 5; i++) for (int j = 0; j < 7; j++) Place("sc_wheat", 9.5f + i * 1.1f, -1f + j * 1.2f, R(0, 360), R(0.9f, 1.15f), false);
                    for (int i = 0; i < 7; i++) Place("sc_pumpkin", R(-6f, 6f), R(9f, 11.5f), R(0, 360), R(0.8f, 1.3f), false);
                    Lamp(-2.7f, 9.6f); Lamp(2.7f, 9.6f); Hills("K_hillg", "K_hillgf", 3);
                    // fence all the way round
                    for (int i = 0; i < 17; i++) { float fa = -16f + i * 2f; Place("sc_fence", fa, 16.3f, 0f); Place("sc_fence", -16.3f, fa, 90f); Place("sc_fence", 16.3f, fa, 90f); Place("sc_fence", fa, -16.3f, 0f); }
                    Ring(new[] { "sc_tree_oak", "sc_tree_round", "sc_bush" }, Half + 4f, 28, 2f);
                    info.sky = Hex("#A8E6FF"); info.ambientSky = Hex("#C6ECFF"); info.ambientEquator = Hex("#B5DDB0"); info.ambientGround = Hex("#B8C98E");
                    info.keyColor = Hex("#FFEBCF");
                    info.defaults = "hay_bale:-3,7,10;hay_bale:3,7,-15;hay_bale:0,8.6,0,0.6;crate:-5,4,20;crate:5.5,5,0;goat:-4,0,160";
                    break;
                case "beach_town":
                    info = Begin(id, "Beach Town", 303);
                    Plane("Ground", GroundMat("ground_sand", 7f, 0.1f, 1f, 0.82f), new Vector3(0, 0, -10f), new Vector2(90, 70), true);
                    Plane("Sea", GroundMat("ground_water", 10f, 0.85f), new Vector3(0, 0.03f, 42f), new Vector2(120, 50), false);
                    for (int i = 0; i < 5; i++)
                    {
                        var hut = Place("sc_beach_hut", -12f + i * 6f, 14.5f, 180f); string[] roof = { "K_yellow", "K_orange", "K_blush", "K_yellow", "K_orange" }, stripe = { "K_teal", "K_yellow", "K_teal", "K_blush", "K_tealdk" };
                        Recolor(hut, new Dictionary<string, string> { ["K_yellow"] = roof[i], ["K_teal"] = stripe[i] });
                    }
                    for (int i = 0; i < 4; i++) Lamp(-9f + i * 6f, 12.4f);
                    for (int i = 0; i < 3; i++) FairyLights(new Vector3(-9f + i * 6f, 0f, 12.4f), new Vector3(-3f + i * 6f, 0f, 12.4f));
                    Hills("K_hillb", "K_hillbf", 9, sea: true);
                    for (int i = 0; i < 6; i++) Place("sc_umbrella", R(-14f, 14f), R(4f, 11f), R(0, 360), 1f, false);
                    for (int i = 0; i < 9; i++)
                    {
                        float px = R(5f, 16f) * (i % 2 == 0 ? -1f : 1f), pz = R(-5f, 13f);      // keep the middle and the camera side clear
                        Place(i % 3 == 0 ? "sc_palm_bend" : i % 3 == 1 ? "sc_palm" : "sc_palm_short", px, pz, R(0, 360), R(0.9f, 1.2f));
                    }
                    // houses line the two sides, facing the beach
                    var h1 = Place("sc_house_a", -19.5f, -8f, 90f); var h2 = Place("sc_house_c", -19.5f, 2f, 90f);
                    var h3 = Place("sc_house_b", 19.5f, -8f, -90f); var h4 = Place("sc_house_d", 19.5f, 2f, -90f);
                    Ring(new[] { "sc_palm", "sc_palm_short", "sc_bush" }, Half + 4f, 22, 2f);
                    info.sky = Hex("#8FDCF5"); info.ambientSky = Hex("#BFEAFF"); info.ambientEquator = Hex("#BDE6EE"); info.ambientGround = Hex("#F0DCB4");
                    info.keyColor = Hex("#FFF0D6"); info.keyIntensity = 1.45f;
                    info.defaults = "beach_ball:-3,4,0;beach_ball:4,7,0;trampoline:0,8.5,0;target_board:-8,11,180";
                    break;
                case "night_forest":
                    info = Begin(id, "Night Forest", 505);
                    Plane("Ground", GroundMat("ground_forest", 8f, 0.08f), Vector3.zero, new Vector2(90, 90), true);
                    var pine = new Dictionary<string, string> { ["K_snow"] = "K_leaf", ["K_sky"] = "K_leafdk", ["K_leaf"] = "K_leafdk", ["K_leafdk"] = "K_pinedk" };
                    var dusky = new Dictionary<string, string> { ["K_grass"] = "K_leafdk", ["K_leaf"] = "K_leafdk", ["K_leafdk"] = "K_pinedk" };
                    // camp: tent, seats, firewood and lanterns; the middle and the camera side stay clear
                    Swap(Place("sc_tent", -6.4f, 6.6f, 140f, 1.25f), "K_creamdk", "K_orange"); Place("sc_log_stack", 7.2f, 7.4f, -25f, 0.9f); Place("sc_rock_large", 8.8f, 1.2f, 40f, 0.9f); Place("sc_rock_small", -8.6f, -1.6f, 10f, 1.2f); Place("sc_stump", -9.2f, 3.4f, 0f, 0.9f); Place("sc_stump", 9.4f, -4.6f, 70f, 0.8f);
                    Lamp(-9.4f, 9.4f); Lamp(10.2f, 10.2f);
                    for (int i = 0; i < 9; i++) Place(i % 3 == 0 ? "sc_flowers" : "sc_grass", R(4f, 10f) * (i % 2 == 0 ? 1f : -1f), R(2f, 10f), R(0, 360), R(0.8f, 1.2f), false);
                    // the wall of trees: dark pines with gaps through which the Grumpstumps come
                    // they stand just outside the play walls, which are closer here: nobody is ever lost behind a tree; the camera side stays open
                    for (int i = 0; i < 34; i++)
                    {
                        float t = i / 34f * 4f; int side = (int)t; float u = (t - side) * 2f - 1f, o = Clearing + 1.9f + R(0f, 1.3f), along = u * (Clearing + 1.5f) + R(-0.5f, 0.5f);
                        float px = side == 0 ? along : side == 1 ? o : side == 2 ? -along : -o, pz = side == 0 ? o : side == 1 ? -along : side == 2 ? -o - 8f : along; bool big = i % 6 == 2 && side != 2;
                        var tree = Place(big ? "sc_tree_oak" : i % 2 == 0 ? "sc_pine_snow_a" : "sc_pine_snow_b", px, pz, R(0, 360), R(0.95f, 1.35f)); Recolor(tree, big ? dusky : pine);
                        if (i % 2 == 1 && side != 2) Place(i % 4 == 1 ? "sc_rock_small" : "sc_grass", px * 0.86f + R(-0.9f, 0.9f), pz * 0.86f + R(-0.9f, 0.9f), R(0, 360), i % 4 == 1 ? R(0.7f, 1.1f) : R(1.3f, 1.9f), false);
                    }
                    for (int k = 0; k < 2; k++) for (int i = 0; i < 30; i++)
                    {
                        float a = (i + k * 0.5f) / 30f * 360f + R(-4f, 4f), r = 21.5f + k * 5f + R(-1.4f, 1.4f); float px = Mathf.Sin(a * Mathf.Deg2Rad) * r, pz = Mathf.Cos(a * Mathf.Deg2Rad) * r; if (pz < -10f) pz -= 8f;
                        Recolor(Place(i % 2 == 0 ? "sc_pine_snow_a" : "sc_pine_snow_b", px, pz, R(0, 360), R(1.2f, 1.75f), false), pine);
                    }
                    Hills("K_hilln", "K_hillnf", 7);
                    info.spawn.localPosition = new Vector3(0.9f, 0.02f, -1.9f); info.campfire = true; info.time = "night"; info.nightFog = new Vector2(16f, 52f);
                    info.sky = Hex("#A9D3CF"); info.ambientSky = Hex("#BFE0DC"); info.ambientEquator = Hex("#9FC4AE"); info.ambientGround = Hex("#7F9A72"); info.keyColor = Hex("#FFEFD2"); info.keyIntensity = 1.2f;
                    info.defaults = "log:3.4,-2.6,40;log:-3.8,-1.2,-20;log:4.6,2.4,80;log:-3.2,3.6,10;crate:-5.2,-3.4,20;grumpstump:5.5,6.5,210";
                    break;
                default:
                    info = Begin(id, "Snow Town", 404);
                    Plane("Ground", GroundMat("ground_snow", 8f, 0.35f, 1f, 0.84f), Vector3.zero, new Vector2(90, 90), true);
                    var s1 = Place("sc_house_a", -9f, 19f, 180f); var s2 = Place("sc_house_c", 0f, 19.5f, 180f); var s3 = Place("sc_house_d", 9f, 19f, 180f);
                    var s4 = Place("sc_house_b", -19.5f, 5f, 90f); var s5 = Place("sc_house_a", 19.5f, 5f, -90f);
                    string[] walls = { "K_warm", "K_teal", "K_yellowdk", "K_blush", "K_tealdk" };
                    var snowHouses = new[] { s1, s2, s3, s4, s5 };
                    for (int i = 0; i < snowHouses.Length; i++)      // coloured walls, snow on the roof, lit windows
                        Recolor(snowHouses[i], new Dictionary<string, string> { ["K_snow"] = walls[i], ["K_teal"] = "K_snow", ["K_orange"] = "K_snow", ["K_yellowdk"] = "K_snow",
                            ["K_warm"] = "K_snow", ["K_yellow"] = "K_snow", ["K_tealdk"] = "K_creamdk", ["K_sky"] = "K_window" });
                    for (int i = 0; i < 5; i++) FairyLights(new Vector3(-12.5f + i * 5f, 0f, 13f), new Vector3(-7.5f + i * 5f, 0f, 13f));
                    Place("sc_tree_decorated", 0f, 11f, 0f, 1.2f);
                    for (int i = 0; i < 3; i++) Place("sc_snowman", -10f + i * 10f, 7f + (i % 2) * 2f, 180f + R(-20, 20), R(0.9f, 1.1f));
                    for (int i = 0; i < 6; i++) Lamp(-12.5f + i * 5f, 13f);
                    Hills("K_hills", "K_hillsf", 5);
                    Place("sc_sled", -6f, 3f, 30f); Place("sc_sled", 7f, 1f, -50f); Place("sc_rocks_snow", 13f, 11f, 0f); Place("sc_rocks_snow", -14f, -6f, 90f);
                    Ring(new[] { "sc_pine_snow_a", "sc_pine_snow_b" }, Half + 3.5f, 32, 2f, false, 0.9f, 1.3f);
                    info.sky = Hex("#C9E9F6"); info.ambientSky = Hex("#DDF2FF"); info.ambientEquator = Hex("#CFE6F2"); info.ambientGround = Hex("#E9F1F7");
                    info.keyColor = Hex("#FFF6EA"); info.keyIntensity = 1.05f; info.weather = "snow";
                    info.defaults = "present:-3,5,20;present:2.5,6,-10;present:0,9.5,0;foam_block:-5,0,0,0.05;foam_block:-5,0,0,0.67;tree_pine_snow:8,-6,0";
                    break;
            }
            Bounds();
            info.lowScenery = LowScenery(); info.lamps = lamps.ToArray(); lamps.Clear();
            Merge(id);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, MapsDir + "/" + id + ".prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        /// <summary>Bushes and other knee-to-head-high pieces without a collider: the camera rises over these when they hide Thud.</summary>
        static Bounds[] LowScenery()
        {
            var list = new List<Bounds>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var b = r.bounds;
                if (r.GetComponent<Collider>() != null || b.size.y < 0.5f || b.size.y > 3f || b.size.x > 5f || b.size.z > 5f) continue;
                b.size *= 0.8f; list.Add(b);
            }
            return list.ToArray();
        }

        /// <summary>Draws the scenery in a few big pieces instead of hundreds: everything that shares a material becomes one mesh
        /// (inside the play area and outside it apart, so the outside is skipped by the shadow pass when it is out of range).
        /// Colliders stay on the original objects. The only lights are directional, so no per-object light limit is hit.</summary>
        static void Merge(string id)
        {
            var groups = new Dictionary<(Material, bool), List<CombineInstance>>();
            int before = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || r.name == "Ground" || r.name == "PlayFloor") continue;
                var c = r.bounds.center; bool outside = Mathf.Abs(c.x) > Half + 1f || Mathf.Abs(c.z) > Half + 1f || r.name.StartsWith("Hills");
                var mats = r.sharedMaterials;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                {
                    var mat = mats[Mathf.Min(s, mats.Length - 1)]; if (mat == null) continue;
                    if (!groups.TryGetValue((mat, outside), out var l)) groups[(mat, outside)] = l = new List<CombineInstance>();
                    l.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = r.localToWorldMatrix }); before++;
                }
                Object.DestroyImmediate(r); Object.DestroyImmediate(mf);
            }
            string path = MapsDir + "/" + id + "_art.asset"; AssetDatabase.DeleteAsset(path);
            MapInfo holder = root.GetComponent<MapInfo>(); bool first = true; int after = 0;
            var art = new GameObject("Art").transform; art.SetParent(root, false);
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = kv.Key.Item1.name + (kv.Key.Item2 ? "_out" : "_in"), indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true, false);
                if (mesh.vertexCount < 65000) { var tri = mesh.triangles; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16; mesh.triangles = tri; }
                mesh.colors = null; mesh.uv2 = null; mesh.RecalculateBounds(); MeshUtility.Optimize(mesh);
                if (first) { AssetDatabase.CreateAsset(mesh, path); first = false; } else AssetDatabase.AddObjectToAsset(mesh, path);
                var so = new SerializedObject(mesh); var rd = so.FindProperty("m_IsReadable"); if (rd != null) { rd.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(art, false); go.isStatic = true;
                go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = kv.Key.Item1; after++;
            }
            AssetDatabase.SaveAssets();
            Log.Append($"{id}: {before} pieces drawn as {after}, {holder.lowScenery.Length} low; ");
        }

        /// <summary>Picker card: a 512x384 render of the map from the starting camera angle, raised.</summary>
        static void Thumb(string id, GameObject prefab)
        {
            var map = (GameObject)Object.Instantiate(prefab);
            var info = map.GetComponent<MapInfo>();
            var camGo = new GameObject("ThumbCam"); var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = info.sky; cam.fieldOfView = 50f; cam.farClipPlane = 150f;
            camGo.transform.position = new Vector3(0, 17f, -22f); camGo.transform.rotation = Quaternion.Euler(36f, 0, 0);
            var lightGo = new GameObject("ThumbKey"); var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.color = info.keyColor; l.intensity = info.keyIntensity;
            l.shadows = LightShadows.Soft; lightGo.transform.rotation = Quaternion.Euler(52f, 32f, 0f);
            var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = info.ambientSky * 0.82f; RenderSettings.ambientEquatorColor = info.ambientEquator * 0.82f; RenderSettings.ambientGroundColor = info.ambientGround * 0.82f; RenderSettings.fog = false;   // same fill as MapManager
            var rt = new RenderTexture(512, 384, 24); cam.targetTexture = rt; cam.Render();
            var tex = new Texture2D(512, 384, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 512, 384), 0, 0); tex.Apply(); RenderTexture.active = null;
            string p = ThumbDir + "/" + id + ".png";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); Object.DestroyImmediate(map);
            (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog) = amb;
            AssetDatabase.ImportAsset(p);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
        }
    }
}
