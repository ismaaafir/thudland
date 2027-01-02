// Thudland — builds every spawnable item from the FBX art (called from ThudlandSetup.Setup, so CI and the
// laptop always rebuild the same way): import settings and true-to-game sizes, the shared URP material set
// (style bible colours parsed from the Blender material names), physics, behaviour components, and the
// Resources the game loads at runtime (Items/<id> prefabs, Thumbs/<id> sprites, Sfx/<name> clips, Fx/Particle).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Vibeskill.Thudland.EditorTools
{
    public static class ThudlandItems
    {
        const string Root = "Assets/Thudland";
        const string Art = Root + "/Art", KitMats = Root + "/Materials/Kit", Items = Root + "/Resources/Items",
                     Thumbs = Root + "/Resources/Thumbs", Sfx = Root + "/Resources/Sfx", FxDir = Root + "/Resources/Fx",
                     DisasterDir = Root + "/Resources/Disasters";
        static readonly HashSet<string> Visuals = new HashSet<string> { "tornado", "tsunami", "meteor", "black_hole", "campfire" };

        // style bible v1 palette + derived tints + the desaturated naturals allowed for props (Tools/Blender/kitmat.py)
        static readonly Dictionary<string, string> Colours = new Dictionary<string, string>
        {
            {"orange","#FF7A1A"},{"warm","#FF9A3D"},{"blush","#FF5F2E"},{"teal","#22B8E0"},{"tealdk","#1690B5"},{"sky","#BFEAFF"},
            {"yellow","#FFD23F"},{"window","#FFC94A"},{"bulbo","#FF7A1A"},{"bulby","#FFD23F"},{"bulbt","#22B8E0"},{"bulbb","#FF5F2E"},{"hillg","#86C06A"},{"hillgf","#9CCBA8"},{"hills","#DDEBF6"},{"hillsf","#C2D8EC"},{"hillb","#E2C78F"},{"hillbf","#7DBE8E"},{"yellowdk","#F2B620"},{"navy","#1B2A4A"},{"navylt","#3A4E73"},{"cream","#FFF4E2"},{"creamdk","#EADFC9"},
            {"tongue","#E8452C"},{"grass","#8DBF6A"},{"leaf","#5E9E57"},{"leafdk","#3F7A4A"},{"wood","#B9835A"},{"wooddk","#8A5E40"},
            {"stone","#A7B0BC"},{"stonedk","#6F7A8A"},{"snow","#F4F8FB"},
            {"bark","#96684A"},{"barkdk","#5E4030"},{"glow","#FFE25A"},{"flamea","#FF5F2E"},{"flameb","#FF9A3D"},{"flamec","#FFE08A"},{"pinedk","#2F5F4C"},{"hilln","#4F7F66"},{"hillnf","#6A97A0"},
        };

        // id -> (fbx, largest dimension in metres in game). Toys are oversized (~1.9x real) so they read on a phone next to 1.55 m Thud.
        static readonly Dictionary<string, (string fbx, float size)> Models = new Dictionary<string, (string, float)>
        {
            {"foam_bat",(Art+"/Toys/foam_bat.fbx",1.51f)},{"toy_hammer",(Art+"/Toys/toy_hammer.fbx",1.28f)},{"spring_glove",(Art+"/Toys/spring_glove.fbx",1.38f)},
            {"party_bomb",(Art+"/Toys/party_bomb.fbx",0.84f)},{"confetti_cannon",(Art+"/Toys/confetti_cannon.fbx",1.24f)},{"balloon_slingshot",(Art+"/Toys/balloon_slingshot.fbx",0.92f)},
            {"pillow_mace",(Art+"/Toys/pillow_mace.fbx",1.49f)},{"chicken_flail",(Art+"/Toys/chicken_flail.fbx",1.43f)},{"plunger_launcher",(Art+"/Toys/plunger_launcher.fbx",1.28f)},
            {"bubble_wand",(Art+"/Toys/bubble_wand.fbx",1.69f)},{"magnet_glove",(Art+"/Toys/magnet_glove.fbx",0.81f)},{"leaf_blower",(Art+"/Toys/leaf_blower.fbx",1.19f)},
            {"proj_balloon",(Art+"/Toys/proj_balloon.fbx",0.3f)},{"proj_plunger",(Art+"/Toys/proj_plunger.fbx",0.5f)},{"proj_bubble",(Art+"/Toys/proj_bubble.fbx",0.62f)},
            {"bull",(Art+"/Animals/bull.fbx",2.05f)},{"goat",(Art+"/Animals/goat.fbx",1.24f)},{"ostrich",(Art+"/Animals/ostrich.fbx",1.99f)},{"grumpstump",(Art+"/Animals/grumpstump.fbx",1.46f)},
            {"go_kart",(Art+"/Vehicles/go_kart.fbx",2.4f)},{"monster_truck",(Art+"/Vehicles/monster_truck.fbx",3.3f)},{"rocket_cart",(Art+"/Vehicles/rocket_cart.fbx",2.9f)},
            {"foam_block",(Art+"/Props/foam_block.fbx",0.6f)},{"domino",(Art+"/Props/domino.fbx",1.1f)},{"ramp",(Art+"/Props/ramp.fbx",3.0f)},
            {"trampoline",(Art+"/Props/trampoline.fbx",1.6f)},{"beach_ball",(Art+"/Props/beach_ball.fbx",0.8f)},{"crate",(Art+"/Props/crate.fbx",0.8f)},
            {"barrel",(Art+"/Props/barrel.fbx",1.0f)},{"hay_bale",(Art+"/Props/hay_bale.fbx",1.4f)},{"present",(Art+"/Props/present.fbx",0.7f)},
            {"target_board",(Art+"/Props/target_board.fbx",2.0f)},{"tree",(Art+"/Props/tree.fbx",3.4f)},{"tree_pine_snow",(Art+"/Props/tree_pine_snow.fbx",3.4f)},
            {"log",(Art+"/Props/log.fbx",1.15f)},{"campfire",(Art+"/Disasters/campfire.fbx",1.78f)},
            {"tornado",(Art+"/Disasters/tornado.fbx",7.0f)},{"tsunami",(Art+"/Disasters/tsunami.fbx",13.0f)},{"meteor",(Art+"/Disasters/meteor.fbx",1.0f)},{"black_hole",(Art+"/Disasters/black_hole.fbx",4.2f)},
        };

        static readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        public static string Build()
        {
            Log.Clear(); matCache.Clear();
            foreach (var d in new[] { KitMats, Items, Thumbs, Sfx, FxDir, DisasterDir }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            ImportModels();
            ImportThumbs();
            ImportSfx();
            FxMaterial(); SkyMaterials(); palette.Clear();
            int made = 0;
            foreach (var kv in Models)
            {
                try { if (BuildPrefab(kv.Key, kv.Value.fbx) != null) made++; }
                catch (System.Exception e) { Log.Append($"{kv.Key} failed: {e.Message}; "); }
            }
            SavePalette(); AssetDatabase.SaveAssets();
            return $"items {made}/{Models.Count}; " + Log;
        }

        // ---------------- import ----------------
        static void ImportModels()
        {
            foreach (var kv in Models)
            {
                var path = kv.Value.fbx;
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) { Log.Append("missing " + path + "; "); continue; }
                bool dirty = false;
                if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
                if (mi.importCameras || mi.importLights) { mi.importCameras = mi.importLights = false; dirty = true; }
                if (!mi.isReadable) { mi.isReadable = true; dirty = true; }      // convex colliders are cooked from mesh data
                if (mi.materialName != ModelImporterMaterialName.BasedOnMaterialName) { mi.materialName = ModelImporterMaterialName.BasedOnMaterialName; dirty = true; }
                if (mi.importBlendShapes) { mi.importBlendShapes = false; dirty = true; }
                if (dirty) mi.SaveAndReimport();
                // true-to-game size: scale the importer once so the largest side matches the table
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var tmp = (GameObject)Object.Instantiate(model);
                float size = Bounds(tmp).size.MaxComponent();
                Object.DestroyImmediate(tmp);
                if (size > 1e-4f && Mathf.Abs(size / kv.Value.size - 1f) > 0.03f)
                {
                    mi.globalScale *= kv.Value.size / size; mi.SaveAndReimport();
                    Log.Append($"{kv.Key} x{kv.Value.size / size:F2}; ");
                }
            }
        }

        static void ImportThumbs()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Thumbs, Root + "/Resources/MapThumbs", Root + "/Resources/Icons" }.Where(AssetDatabase.IsValidFolder).ToArray()))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                bool map = p.Contains("/MapThumbs/"); int max = map ? 512 : p.EndsWith("wordmark.png") ? 2048 : 256;
                if (ti == null || (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single && ti.maxTextureSize == max)) continue;   // Unity 6 defaults to Multiple = no sprite
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false; ti.maxTextureSize = max; ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
        }

        static void ImportSfx()
        {
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { Sfx }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var ai = AssetImporter.GetAtPath(p) as AudioImporter;
                if (ai == null || ai.forceToMono) continue;
                ai.forceToMono = true;
                var s = ai.defaultSampleSettings; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f;
                ai.defaultSampleSettings = s; ai.SaveAndReimport();
            }
        }

        static void FxMaterial()
        {
            string p = FxDir + "/Particle.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) { Log.Append("particle shader missing; "); return; }
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh;
            MakeTransparent(m);
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
        }

        static void SkyMaterials()
        {
            var sh = Shader.Find("Thudland/Sky"); var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null || lit == null) { Log.Append("sky shader missing; "); return; }
            string p = FxDir + "/Sky.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh; EditorUtility.SetDirty(m);
            p = FxDir + "/Cloud.mat"; m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, p); }
            m.shader = lit; m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.15f);
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", Color.white * 0.3f);
            EditorUtility.SetDirty(m);
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
        }

        // ---------------- materials from Blender names ----------------
        /// <summary>K_&lt;colour&gt; (kit props), T_&lt;colour&gt;_&lt;rough%&gt;[_glass] (toys), A_&lt;hex&gt;_&lt;rough%&gt; (animals).</summary>
        internal static Material KitMaterial(string importedName)
        {
            string n = importedName.Replace(" (Instance)", "");
            int dot = n.LastIndexOf('.'); if (dot > 0 && n.Length - dot == 4 && char.IsDigit(n[n.Length - 1])) n = n.Substring(0, dot);
            if (matCache.TryGetValue(n, out var cached)) return cached;
            string hex = null; float rough = 0.62f; bool glass = n.EndsWith("_glass");
            var parts = n.Split('_');
            if (parts.Length >= 2)
            {
                if (parts[0] == "K" && Colours.TryGetValue(parts[1], out var h)) { hex = h; rough = parts[1] == "snow" ? 0.75f : parts[1].StartsWith("stone") ? 0.8f : parts[1].StartsWith("wood") ? 0.7f : 0.62f; }
                else if (parts[0] == "T" && Colours.TryGetValue(parts[1], out var h2)) { hex = h2; if (parts.Length > 2 && int.TryParse(parts[2], out int r)) rough = r / 100f; }
                else if (parts[0] == "A" && parts[1].Length == 6) { hex = "#" + parts[1]; if (parts.Length > 2 && int.TryParse(parts[2], out int r)) rough = r / 100f; }
            }
            if (hex == null) return null;
            string path = KitMats + "/" + n + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            ColorUtility.TryParseHtmlString(hex, out var c);
            if (glass) { c.a = 0.38f; MakeTransparent(m); m.SetFloat("_Smoothness", 0.92f); }
            else m.SetFloat("_Smoothness", Mathf.Clamp01(1f - rough));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Metallic", 0f);
            if (n == "K_window" || n.StartsWith("K_bulb")) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c.linear * 0.35f); }      // lit from inside; MapManager turns it up at night
            if (n == "K_glow" || n.StartsWith("K_flame")) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c.linear * (n == "K_glow" ? 0.9f : 0.85f)); }      // the Grumpstump's eyes and the fire shine by themselves
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            matCache[n] = m;
            return m;
        }

        internal static void Remap(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    var m = KitMaterial(arr[i].name);
                    if (m != null) arr[i] = m; else Log.Append($"unmapped '{arr[i].name}'; ");
                }
                r.sharedMaterials = arr;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        // ---------------- prefabs ----------------
        internal static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        static float MaxComponent(this Vector3 v) => Mathf.Max(v.x, Mathf.Max(v.y, v.z));

        static PhysicsMaterial PhysMat(string name, float friction, float bounce, bool maxBounce = false)
        {
            string p = Root + "/Settings/" + name + ".asset";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(p);
            if (pm == null)
            {
                pm = new PhysicsMaterial(name) { dynamicFriction = friction, staticFriction = friction, bounciness = bounce,
                    bounceCombine = maxBounce ? PhysicsMaterialCombine.Maximum : PhysicsMaterialCombine.Average,
                    frictionCombine = friction < 0.1f ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average };
                Directory.CreateDirectory(Root + "/Settings");
                AssetDatabase.CreateAsset(pm, p);
            }
            return pm;
        }

        static GameObject BuildPrefab(string id, string fbx)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) return null;
            var root = new GameObject(id);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, false);
            // sit on the ground at the origin, centred (meteor and black hole: centred on their middle)
            var b = Bounds(root);
            bool middle = id == "meteor" || id == "black_hole";
            inst.transform.position -= new Vector3(b.center.x, middle ? b.center.y : b.min.y, b.center.z);
            Remap(inst); if (id == "grumpstump" || id == "log" || id == "campfire") OneMaterial(inst, id);
            if (Visuals.Contains(id))
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = id == "meteor" || id == "campfire" ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                if (id == "tsunami")      // huts and palms must not print their shadows on a wall of water
                    foreach (var r in root.GetComponentsInChildren<Renderer>())
                    {
                        var ms = r.sharedMaterials;
                        for (int i = 0; i < ms.Length; i++)
                        {
                            if (ms[i] == null) continue;
                            string mp = KitMats + "/" + ms[i].name + "_noshadow.mat"; var nm = AssetDatabase.LoadAssetAtPath<Material>(mp);
                            if (nm == null) { nm = new Material(ms[i]); AssetDatabase.CreateAsset(nm, mp); } else nm.CopyPropertiesFromMaterial(ms[i]);
                            if (ms[i].name.Contains("teal")) { var ws = Shader.Find("Thudland/Wave"); if (ws != null) { nm.shader = ws; EditorUtility.SetDirty(nm); ms[i] = nm; continue; } }      // moving water
                            nm.SetFloat("_ReceiveShadows", 0f); nm.EnableKeyword("_RECEIVE_SHADOWS_OFF"); EditorUtility.SetDirty(nm); ms[i] = nm;
                        }
                        r.sharedMaterials = ms;
                    }
                if (id == "tornado")
                {
                    var fs = Shader.Find("Thudland/Funnel"); string fp = KitMats + "/Funnel.mat"; var fm = AssetDatabase.LoadAssetAtPath<Material>(fp);
                    if (fs != null)
                    {
                        if (fm == null) { fm = new Material(fs); AssetDatabase.CreateAsset(fm, fp); }
                        fm.shader = fs; EditorUtility.SetDirty(fm);
                        foreach (var r in root.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = fm; r.sharedMaterials = ms; }
                    }
                }
                var vp = PrefabUtility.SaveAsPrefabAsset(root, DisasterDir + "/" + id + ".prefab");
                Object.DestroyImmediate(root);
                return vp;
            }
            var def = Catalog.Get(id);
            if (def != null) root.AddComponent<Item>().id = id;

            if (id.StartsWith("proj_")) BuildProjectile(root, id);
            else if (id == "log") { root.AddComponent<Item>().id = id; BuildProp(root, id); }      // firewood: only in the forest, not in the tray
            else if (id == "grumpstump") BuildStump(root, inst);
            else if (def == null) { }
            else if (def.cat == Cat.Toys) BuildToy(root, id);
            else if (def.cat == Cat.Vehicles) BuildVehicle(root, id, inst);
            else if (def.cat == Cat.Animals) BuildAnimal(root, id, inst);
            else BuildProp(root, id);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Items + "/" + id + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------- many colours, one draw: the night's things take their colours from one small texture ----------------
        static readonly List<(string name, Color c, float glow)> palette = new List<(string, Color, float)>();
        static Material PaletteMat()
        {
            string p = KitMats + "/Palette.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            return m;
        }
        static void OneMaterial(GameObject go, string id)
        {
            string path = KitMats + "/" + id + "_mesh.asset"; AssetDatabase.DeleteAsset(path); bool first = true; var mat = PaletteMat();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var src = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); var mats = mr.sharedMaterials; var mesh = Object.Instantiate(src); mesh.name = src.name; var uv = new Vector2[src.vertexCount]; var tri = new List<int>();
                for (int s = 0; s < src.subMeshCount; s++)
                {
                    var mm = mats[Mathf.Min(s, mats.Length - 1)]; int k = palette.FindIndex(x => x.name == mm.name);
                    if (k < 0) { k = palette.Count; palette.Add((mm.name, mm.GetColor("_BaseColor"), mm.name == "K_glow" ? 1f : mm.name.StartsWith("K_flame") ? 0.8f : 0f)); }
                    foreach (int i in src.GetTriangles(s)) { uv[i] = new Vector2((k + 0.5f) / 32f, 0.5f); tri.Add(i); }      // vertices are split between colours: every face keeps its own
                }
                mesh.subMeshCount = 1; mesh.SetTriangles(tri, 0); mesh.uv = uv; mesh.uv2 = null; mesh.RecalculateBounds();
                if (first) { AssetDatabase.CreateAsset(mesh, path); first = false; } else AssetDatabase.AddObjectToAsset(mesh, path);
                mf.sharedMesh = mesh; mr.sharedMaterials = new[] { mat };
                if (mf.name.Contains("_Eye") || mf.name.Contains("_Mouth") || mf.name.Contains("_Flame")) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        static void SavePalette()
        {
            if (palette.Count == 0) return; if (palette.Count > 32) Log.Append("palette full; ");
            Texture2D Save(string n, System.Func<int, Color> at)
            {
                var t = new Texture2D(32, 4, TextureFormat.RGB24, false); for (int x = 0; x < 32; x++) for (int y = 0; y < 4; y++) t.SetPixel(x, y, at(x)); t.Apply(); string p = KitMats + "/" + n + ".png"; File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p);
                var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp; ti.npotScale = TextureImporterNPOTScale.None; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            var m = PaletteMat(); m.shader = Shader.Find("Universal Render Pipeline/Lit"); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.36f); m.SetFloat("_Metallic", 0f); m.enableInstancing = true;
            m.SetTexture("_BaseMap", Save("palette", x => x < palette.Count ? palette[x].c : Color.magenta));
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetTexture("_EmissionMap", Save("palette_glow", x => x < palette.Count && palette[x].glow > 0f ? palette[x].c * palette[x].glow : Color.black)); m.SetColor("_EmissionColor", Color.white * 1.15f); EditorUtility.SetDirty(m);
        }

        static Rigidbody Body(GameObject go, float mass)
        {
            var rb = go.TryGetComponent<Rigidbody>(out var had) ? had : go.AddComponent<Rigidbody>();
            rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearDamping = 0.05f; rb.angularDamping = 0.3f; rb.maxAngularVelocity = 30f;
            return rb;
        }

        static void ConvexColliders(GameObject root, PhysicsMaterial pm)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; mc.sharedMaterial = pm;
            }
        }

        static void BuildToy(GameObject root, string id)
        {
            float mass = id switch { "toy_hammer" => 2.4f, "party_bomb" => 2f, "pillow_mace" => 1.6f, "magnet_glove" => 1.8f, "leaf_blower" => 3f, _ => 2.2f };
            Body(root, mass);
            ConvexColliders(root, PhysMat("Toy", 0.6f, 0.2f));
            var t = root.AddComponent<Thudland.Toy>();
            t.kind = id switch
            {
                "foam_bat" => ToyKind.FoamBat, "toy_hammer" => ToyKind.ToyHammer, "spring_glove" => ToyKind.SpringGlove, "party_bomb" => ToyKind.PartyBomb,
                "confetti_cannon" => ToyKind.ConfettiCannon, "balloon_slingshot" => ToyKind.BalloonSlingshot, "pillow_mace" => ToyKind.PillowMace,
                "chicken_flail" => ToyKind.ChickenFlail, "plunger_launcher" => ToyKind.PlungerLauncher, "bubble_wand" => ToyKind.BubbleWand,
                "magnet_glove" => ToyKind.MagnetGlove, _ => ToyKind.LeafBlower,
            };
            var b = Bounds(root);
            if (id == "leaf_blower") { t.axis = Vector3.forward; t.length = b.max.z - root.transform.position.z; }
            else { t.axis = Vector3.up; t.length = b.max.y - root.transform.position.y; }
        }

        static void BuildProjectile(GameObject root, string id)
        {
            var rb = Body(root, id == "proj_bubble" ? 0.2f : 0.45f);
            var b = Bounds(root);
            var p = root.AddComponent<Thudland.Projectile>();
            if (id == "proj_bubble")
            {
                rb.isKinematic = true; rb.useGravity = false;
                var sc = root.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = b.extents.MaxComponent(); sc.center = b.center - root.transform.position;
                p.kind = Thudland.Projectile.Kind.Bubble;
            }
            else
            {
                ConvexColliders(root, PhysMat("Toy", 0.6f, 0.2f));
                p.kind = id == "proj_plunger" ? Thudland.Projectile.Kind.Plunger : Thudland.Projectile.Kind.Balloon;
            }
        }

        static void BuildVehicle(GameObject root, string id, GameObject inst)
        {
            var rb = Body(root, id == "monster_truck" ? 180f : id == "rocket_cart" ? 80f : 70f);
            rb.angularDamping = 1.2f;
            var v = root.AddComponent<Thudland.Vehicle>();
            v.kind = id == "monster_truck" ? Thudland.Vehicle.Kind.Truck : id == "rocket_cart" ? Thudland.Vehicle.Kind.Rocket : Thudland.Vehicle.Kind.Kart;
            var wheelMat = PhysMat("Wheel", 0.05f, 0.15f);
            var bodyMat = PhysMat("Prop", 0.55f, 0.12f);
            var wheels = new List<Transform>();
            float wr = 0.3f;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds;
                if (mf.name.Contains("wheel"))
                {
                    var sc = mf.gameObject.AddComponent<SphereCollider>(); sc.center = mb.center; sc.radius = mb.extents.MaxComponent(); sc.sharedMaterial = wheelMat;
                    wheels.Add(mf.transform);
                    wr = mf.GetComponent<Renderer>().bounds.extents.y;
                }
                else
                {
                    var bc = mf.gameObject.AddComponent<BoxCollider>(); bc.center = mb.center; bc.size = Vector3.Scale(mb.size, new Vector3(0.92f, 0.92f, 0.8f)); bc.sharedMaterial = bodyMat;
                }
            }
            v.wheels = wheels.ToArray(); v.wheelRadius = wr;
            var b = Bounds(root);
            v.exhaust = new Vector3(0f, b.center.y + b.extents.y * 0.3f, b.min.z + 0.1f) - root.transform.position;
        }

        static void BuildProp(GameObject root, string id)
        {
            var prop = PhysMat("Prop", 0.55f, 0.12f);
            float mass = id switch
            {
                "crate" => 8f, "barrel" => 12f, "present" => 3f, "trampoline" => 40f, "ramp" => 60f, "tree" => 90f, "tree_pine_snow" => 90f,
                "foam_block" => 3f, "domino" => 2.5f, "beach_ball" => 0.6f, "target_board" => 15f, "hay_bale" => 18f, "log" => 6f, _ => 5f,
            };
            var rb = Body(root, mass);
            var b = Bounds(root);
            switch (id)
            {
                case "beach_ball":
                    var sc = root.AddComponent<SphereCollider>(); sc.center = b.center - root.transform.position; sc.radius = b.extents.MaxComponent();
                    sc.sharedMaterial = PhysMat("Ball", 0.4f, 0.82f, true);
                    break;
                case "foam_block": case "domino": case "hay_bale": case "crate":
                    var bc = root.AddComponent<BoxCollider>(); bc.center = b.center - root.transform.position; bc.size = b.size * 0.98f; bc.sharedMaterial = prop;
                    break;
                default: ConvexColliders(root, prop); break;
            }
            if (id.StartsWith("tree") || id == "trampoline" || id == "target_board") rb.centerOfMass = new Vector3(0, b.size.y * 0.12f, 0);
            if (id == "crate" || id == "barrel" || id == "present")
            {
                var br = root.AddComponent<Breakable>();
                br.breakSpeed = id == "barrel" ? 10f : id == "present" ? 6f : 7.5f;
                br.gift = id == "present";
                br.pieces = id == "barrel" ? 8 : 7;
            }
            if (id == "trampoline")
            {
                var tr = root.AddComponent<Trampoline>(); tr.mat = root.transform.GetChild(0);
            }
            if (id == "foam_block")
            {
                var t = root.AddComponent<Tint>();
                t.options = new[] { "K_orange", "K_teal", "K_yellow", "K_cream" }.Select(KitMaterial).Where(m => m != null).ToArray();
            }
        }

        // ---------------- the Grumpstump: one body that hops, two loose arms ----------------
        static void BuildStump(GameObject root, GameObject inst)
        {
            var s = root.AddComponent<Grumpstump>(); var pm = PhysMat("Stump", 0.7f, 0.15f); var b = Bounds(root);
            s.body = Body(root, 20f); s.body.angularDamping = 1.5f; s.body.solverIterations = 14;
            var cap = root.AddComponent<CapsuleCollider>(); cap.radius = 0.37f; cap.height = 1.12f; cap.center = new Vector3(0f, 0.56f, 0f); cap.sharedMaterial = pm;
            var art = new GameObject("Art").transform; art.SetParent(root.transform, false); inst.transform.SetParent(art, true); s.art = art;
            var arms = new List<Rigidbody>(); var joints = new List<ConfigurableJoint>(); var springs = new List<float>(); var eyes = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>().ToArray())
            {
                if (t.name.Contains("_Eye")) eyes.Add(t); else if (t.name.Contains("_Mouth")) s.mouth = t;
                if (!t.name.Contains("_Arm")) continue;
                t.SetParent(root.transform, true); var rb = Body(t.gameObject, 1.3f); rb.angularDamping = 1.5f; arms.Add(rb);
                var mb = t.GetComponent<MeshFilter>().sharedMesh.bounds; var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = 1; c.center = mb.center; c.radius = Mathf.Min(mb.extents.x, mb.extents.z) * 0.8f; c.height = mb.size.y; c.sharedMaterial = pm;
                var j = t.gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = s.body; j.anchor = Vector3.zero; j.autoConfigureConnectedAnchor = true; j.axis = Vector3.right; j.secondaryAxis = Vector3.up;
                j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = ConfigurableJointMotion.Free; j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited; j.angularYLimit = j.angularZLimit = new SoftJointLimit { limit = 35f };
                j.rotationDriveMode = RotationDriveMode.Slerp; float k = 420f; j.slerpDrive = new JointDrive { positionSpring = k, positionDamper = k * 0.05f, maximumForce = float.MaxValue }; j.enablePreprocessing = false; j.projectionMode = JointProjectionMode.PositionAndRotation;
                joints.Add(j); springs.Add(k);
            }
            s.arms = arms.ToArray(); s.armJoints = joints.ToArray(); s.armSpring = springs.ToArray(); s.eyes = eyes.ToArray();
            if (arms.Count != 2 || eyes.Count != 2 || s.mouth == null) Log.Append($"grumpstump: {arms.Count} arms, {eyes.Count} eyes; ");
        }

        // ---------------- animals: active ragdolls ----------------
        static void BuildAnimal(GameObject root, string id, GameObject inst)
        {
            var a = root.AddComponent<AnimalBody>();
            a.kind = id == "goat" ? AnimalBody.Kind.Goat : id == "ostrich" ? AnimalBody.Kind.Ostrich : AnimalBody.Kind.Bull;
            a.voice = id;
            float total = id == "bull" ? 60f : id == "goat" ? 22f : 35f;
            var pm = PhysMat("Animal", 0.8f, 0.1f);
            var meshes = root.GetComponentsInChildren<MeshFilter>().Select(m => m.transform).ToList();
            int legSegs = meshes.Count(t => t.name.Contains("Leg"));
            var rbs = new Dictionary<Transform, Rigidbody>();
            foreach (var t in meshes)
            {
                string n = t.name;
                float share = n.EndsWith("_Body") ? 0.5f : n.EndsWith("_Head") ? 0.1f : n.EndsWith("_Neck") ? 0.06f : n.EndsWith("_Tail") ? 0.02f
                            : 0.32f / Mathf.Max(1, legSegs);
                var rb = Body(t.gameObject, total * share);
                rb.angularDamping = 2f; rb.solverIterations = 14;
                rbs[t] = rb;
                // collider from the segment mesh (local bounds include the joint ball at the pivot)
                var mb = t.GetComponent<MeshFilter>().sharedMesh.bounds;
                Collider c;
                if (n.EndsWith("_Head"))
                {
                    var s = t.gameObject.AddComponent<SphereCollider>(); s.center = mb.center; s.radius = Mathf.Min(mb.extents.x, mb.extents.y, mb.extents.z) * 1.1f; c = s;
                }
                else
                {
                    var cap = t.gameObject.AddComponent<CapsuleCollider>();
                    int axis = mb.size.y >= mb.size.x && mb.size.y >= mb.size.z ? 1 : (mb.size.x >= mb.size.z ? 0 : 2);
                    cap.direction = axis; cap.center = mb.center;
                    float rad = axis == 1 ? Mathf.Min(mb.extents.x, mb.extents.z) : axis == 0 ? Mathf.Min(mb.extents.y, mb.extents.z) : Mathf.Min(mb.extents.x, mb.extents.y);
                    cap.radius = rad * 0.92f; cap.height = Mathf.Max(mb.size[axis], rad * 2f); c = cap;
                }
                c.sharedMaterial = pm;
                if (n.EndsWith("_Body")) a.body = rb;
            }
            var joints = new List<ConfigurableJoint>(); var springs = new List<float>();
            var uppers = new List<(ConfigurableJoint j, float ph)>(); var lowers = new List<(ConfigurableJoint j, float ph)>();
            foreach (var t in meshes)
            {
                if (t.name.EndsWith("_Body")) continue;
                var parent = t.parent; while (parent != null && !rbs.ContainsKey(parent)) parent = parent.parent;
                if (parent == null) continue;
                var j = t.gameObject.AddComponent<ConfigurableJoint>();
                j.connectedBody = rbs[parent];
                j.anchor = Vector3.zero; j.autoConfigureConnectedAnchor = true;
                j.axis = Vector3.right; j.secondaryAxis = Vector3.up;
                j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
                j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
                bool leg = t.name.Contains("Leg");
                j.lowAngularXLimit = new SoftJointLimit { limit = leg ? -55f : -35f };
                j.highAngularXLimit = new SoftJointLimit { limit = leg ? 55f : 35f };
                j.angularYLimit = new SoftJointLimit { limit = leg ? 12f : 30f };
                j.angularZLimit = new SoftJointLimit { limit = leg ? 15f : 25f };
                j.rotationDriveMode = RotationDriveMode.Slerp;
                float k = 900f * rbs[t].mass * (leg ? 1.4f : 1f);
                j.slerpDrive = new JointDrive { positionSpring = k, positionDamper = k * 0.06f, maximumForce = float.MaxValue };
                j.enablePreprocessing = false; j.projectionMode = JointProjectionMode.PositionAndRotation;
                joints.Add(j); springs.Add(k);
                if (t.name.EndsWith("_Head")) a.head = j;
                // trot pairs: front-left with back-right; ostrich left/right alternate
                bool left = t.name.EndsWith(".L"); bool front = t.name.Contains("FLeg");
                float ph = a.kind == AnimalBody.Kind.Ostrich ? (left ? 0f : Mathf.PI) : ((front == left) ? 0f : Mathf.PI);
                if (t.name.Contains("LegUpper")) uppers.Add((j, ph));
                else if (t.name.Contains("LegLower")) lowers.Add((j, ph));
            }
            // pair each lower leg with the upper leg of the same side/end, in the same order
            string Key(ConfigurableJoint j) => j.name.Replace("Upper", "").Replace("Lower", "");
            uppers = uppers.OrderBy(u => Key(u.j)).ToList(); lowers = lowers.OrderBy(l => Key(l.j)).ToList();
            a.parts = rbs.Values.ToArray();
            a.joints = joints.ToArray(); a.baseSpring = springs.ToArray();
            a.upperLegs = uppers.Select(u => u.j).ToArray(); a.legPhase = uppers.Select(u => u.ph).ToArray();
            a.lowerLegs = lowers.Select(l => l.j).ToArray();
            a.standHeight = a.body != null ? a.body.transform.position.y - root.transform.position.y : 0.8f;
            if (a.body == null) Log.Append(id + ": no _Body segment; ");
        }
    }
}
