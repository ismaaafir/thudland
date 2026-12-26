// Thudland — one-call project setup (runs locally through the editor bridge and in CI before every build).
// Builds everything from source assets so the project never depends on hand-edited scenes:
// player identity, URP asset, materials (style bible v1), the hero ragdoll prefab, the room prefab, the main scene,
// launcher icons. Release AABs are built only in GitHub Actions (BuildReleaseCI).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Vibeskill.Thudland.EditorTools
{
    public static class ThudlandSetup
    {
        public const string Package = "online.vibeskill.ragdoll.sandbox";
        public const string ProductName = "Thudland";
        const string Root = "Assets/Thudland";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string HeroFbx = Root + "/Art/Hero/thud.fbx";
        const string RoomFbx = Root + "/Art/Room/room.fbx";
        const string MatDir = Root + "/Materials", PrefabDir = Root + "/Prefabs", SettingsDir = Root + "/Settings";
        static string Bridge => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge"));
        static readonly System.Text.StringBuilder Notes = new System.Text.StringBuilder();

        [MenuItem("Thudland/Setup Project")]
        public static string Setup()
        {
            Notes.Clear();
            PlayerIdentity();
            UseLegacyInput();
            EnsureUrp();
            ImportSettings();
            var mats = BuildMaterials();
            Notes.Append(ThudlandItems.Build()).Append("; ");
            var heroPrefab = BuildHeroPrefab(mats);
            Notes.Append(ThudlandSkins.Build(heroPrefab, HeroFbx)).Append("; ");
            var roomPrefab = BuildRoomPrefab(mats);           // the 0.0.x room; 1.0 plays on the four maps
            Notes.Append(ThudlandMaps.Build()).Append("; ");
            BuildScene(heroPrefab, roomPrefab);
            Notes.Append(ConfigureIcons()).Append("; ");
            bool androidModule = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            if (androidModule && EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            AssetDatabase.SaveAssets();
            string r = "setup done; android_module=" + androidModule + "; " + Notes;
            Debug.Log("[Thudland] " + r);
            return r;
        }

        // ---------------- identity ----------------
        static void PlayerIdentity()
        {
            PlayerSettings.companyName = "Vibeskill LLC";
            PlayerSettings.productName = ProductName;
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, Package);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25; // Unity 6.3 minimum
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion.StartsWith("0."))
                PlayerSettings.bundleVersion = "1.0.0";
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x1B, 0x2A, 0x4A, 0xFF);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.blitType = AndroidBlitType.Auto;
            PlayerSettings.runInBackground = true;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;           // the HUD keeps clear of the cut-out itself (UiKit.SafeRoot)
            // OpenGL ES 3 first: same picture on every phone we can test; Vulkan stays as the fallback
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
            // launch picture instead of a blank screen, and no Unity splash on top of it
            PlayerSettings.SplashScreen.show = false;
            var launch = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Launch/launch.png");
            var psa = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (launch != null && psa != null)
            {
                var pso = new SerializedObject(psa); var lp = pso.FindProperty("androidSplashScreen"); if (lp != null) lp.objectReferenceValue = launch;
                pso.ApplyModifiedPropertiesWithoutUndo(); PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFill;
            } else Notes.Append("no launch picture; ");
        }

        static void UseLegacyInput()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps);
            var p = so.FindProperty("activeInputHandler");
            if (p != null && p.intValue != 0) { p.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); Notes.Append("input=legacy; "); }
        }

        // ---------------- URP ----------------
        static void EnsureUrp()
        {
            Directory.CreateDirectory(SettingsDir);
            string urpPath = SettingsDir + "/URP_Mobile.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (urp == null)
            {
                var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, SettingsDir + "/URP_Renderer.asset");
                urp = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(urp, urpPath);
            }
            // post-processing data (a renderer made from code has none, and then the pass silently does nothing)
            var rend = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(SettingsDir + "/URP_Renderer.asset");
            var ppd = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (rend != null && ppd != null) { rend.postProcessData = ppd; EditorUtility.SetDirty(rend); } else Notes.Append("no post data; ");
            var so = new SerializedObject(urp);
            void Set(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
            void SetB(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
            void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
            Set("m_MSAA", 4); SetB("m_SupportsHDR", false); SetF("m_ShadowDistance", 26f); SetF("m_RenderScale", 1f);
            SetB("m_MainLightShadowsSupported", true); Set("m_MainLightShadowmapResolution", 2048);
            SetB("m_SoftShadowsSupported", true); Set("m_ShadowCascadeCount", 2); SetF("m_Cascade2Split", 0.38f);
            SetF("m_ShadowDepthBias", 0.5f); SetF("m_ShadowNormalBias", 0.45f); Set("m_SoftShadowQuality", 3);   // shadows touch the feet, no saw-tooth edges
            Set("m_AdditionalLightsRenderingMode", 1); Set("m_AdditionalLightsPerObjectLimit", 2);
            SetB("m_UseSRPBatcher", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = urp;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; }
            QualitySettings.SetQualityLevel(cur, false);
            EditorUtility.SetDirty(urp);
            Notes.Append("urp ok; ");
        }

        /// <summary>Colour grade, soft glow and vignette used by every map (see PostFx.cs for which phones run it).</summary>
        static VolumeProfile PostProfile()
        {
            string path = SettingsDir + "/Post.asset";
            var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (vp == null) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(vp, path); }
            T Get<T>() where T : VolumeComponent { if (!vp.TryGet<T>(out var c)) { c = vp.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, vp); } return c; }
            var ca = Get<ColorAdjustments>(); ca.postExposure.Override(0.04f); ca.contrast.Override(14f); ca.saturation.Override(9f);
            var wb = Get<WhiteBalance>(); wb.temperature.Override(5f); wb.tint.Override(0f);
            var bl = Get<Bloom>(); bl.threshold.Override(0.93f); bl.intensity.Override(0.28f); bl.scatter.Override(0.62f); bl.highQualityFiltering.Override(false); bl.downscale.Override(BloomDownscaleMode.Quarter);
            var vg = Get<Vignette>(); vg.color.Override(Hex("#1B2A4A")); vg.intensity.Override(0.2f); vg.smoothness.Override(0.5f);
            EditorUtility.SetDirty(vp); AssetDatabase.SaveAssets();
            return vp;
        }

        // ---------------- import ----------------
        static void ImportSettings()
        {
            foreach (var path in new[] { HeroFbx, RoomFbx })
            {
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) { Notes.Append("missing " + path + "; "); continue; }
                bool dirty = false;
                if (!mi.useFileScale) { mi.useFileScale = true; dirty = true; }
                if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
                if (mi.importCameras || mi.importLights) { mi.importCameras = mi.importLights = false; dirty = true; }
                bool readable = path == RoomFbx;   // room mesh colliders are cooked from mesh data
                if (mi.isReadable != readable) { mi.isReadable = readable; dirty = true; }
                if (dirty) mi.SaveAndReimport();
            }
            var texDirs = new[] { Root + "/Art", Root + "/Resources/Faces" }.Where(AssetDatabase.IsValidFolder).ToArray();
            foreach (var guid in texDirs.Length == 0 ? new string[0] : AssetDatabase.FindAssets("t:Texture2D", texDirs))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (ti == null || ti.maxTextureSize == 1024) continue;
                ti.maxTextureSize = 1024; ti.mipmapEnabled = true; ti.SaveAndReimport();
            }
        }

        // ---------------- materials (style bible v1) ----------------
        static Dictionary<string, Material> BuildMaterials()
        {
            Directory.CreateDirectory(MatDir);
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var faceTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/Faces/face_grin.png");
            var chestTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Hero/chest.png");
            var spec = new (string name, string hex, float smooth, Texture2D tex)[]
            {
                ("Thud_Orange", "#FF7A1A", 0.62f, null), ("Thud_Cream", "#FFF4E2", 0.58f, null), ("Thud_Teal", "#22B8E0", 0.6f, null),
                ("Thud_Navy", "#1B2A4A", 0.5f, null), ("Thud_Face", "#FFFFFF", 0.56f, faceTex), ("Thud_Chest", "#FFFFFF", 0.62f, chestTex),
                ("Room_Floor", "#FFF4E2", 0.3f, null), ("Room_FloorLine", "#F2DFC4", 0.3f, null), ("Room_Wall", "#22B8E0", 0.4f, null),
                ("Room_WallPad", "#7FD8F0", 0.45f, null), ("Prop_Yellow", "#FFD23F", 0.5f, null), ("Prop_Navy", "#1B2A4A", 0.45f, null),
                ("Prop_Cream", "#FFF4E2", 0.5f, null), ("Prop_Teal", "#22B8E0", 0.5f, null),
            };
            var d = new Dictionary<string, Material>();
            foreach (var (name, hex, smooth, tex) in spec)
            {
                string p = MatDir + "/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
                m.shader = shader;
                ColorUtility.TryParseHtmlString(hex, out var c);
                m.SetColor("_BaseColor", c); m.color = c;
                m.SetFloat("_Smoothness", smooth); m.SetFloat("_Glossiness", smooth); m.SetFloat("_Metallic", 0f);
                if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                d[name] = m;
            }
            return d;
        }

        static void Remap(GameObject go, Dictionary<string, Material> mats)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    string n = arr[i] != null ? arr[i].name.Replace(" (Instance)", "") : "";
                    if (mats.TryGetValue(n, out var m)) arr[i] = m;
                    else Notes.Append("unmapped material '" + n + "' on " + r.name + "; ");
                }
                r.sharedMaterials = arr;
            }
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
            return null;
        }

        static GameObject Instance(string fbx)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            return go;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        // ---------------- hero ragdoll ----------------
        static readonly (string name, string parent, float mass)[] Segments =
        {
            ("Pelvis", null, 4f), ("Chest", "Pelvis", 5f), ("Head", "Chest", 2.5f),
            ("UpperArm.L", "Chest", 1.1f), ("LowerArm.L", "UpperArm.L", 0.9f), ("UpperArm.R", "Chest", 1.1f), ("LowerArm.R", "UpperArm.R", 0.9f),
            ("UpperLeg.L", "Pelvis", 2.2f), ("LowerLeg.L", "UpperLeg.L", 1.6f), ("UpperLeg.R", "Pelvis", 2.2f), ("LowerLeg.R", "UpperLeg.R", 1.6f),
        };

        static GameObject BuildHeroPrefab(Dictionary<string, Material> mats)
        {
            Directory.CreateDirectory(PrefabDir);
            var go = Instance(HeroFbx);
            // Normalise size: Thud is 1.55 m tall (style bible §3). Fix the importer scale once if units came in wrong.
            float h = WorldBounds(go).size.y;
            if (Mathf.Abs(h - 1.55f) > 0.15f)
            {
                Object.DestroyImmediate(go);
                var mi = (ModelImporter)AssetImporter.GetAtPath(HeroFbx);
                mi.globalScale *= 1.55f / Mathf.Max(h, 1e-4f); mi.SaveAndReimport();
                go = Instance(HeroFbx);
                Notes.Append($"hero rescaled from {h:F3} m; ");
            }
            go.name = "Thud";
            Remap(go, mats);
            var heroMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(SettingsDir + "/Hero.asset") ?? NewPhysicsMaterial("Hero", 0.6f, 0.18f);
            var rbs = new Dictionary<string, Rigidbody>();
            foreach (var (name, parent, mass) in Segments)
            {
                var t = Find(go.transform, name);
                if (t == null) { Notes.Append("hero segment missing: " + name + "; "); continue; }
                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = mass; rb.linearDamping = 0.05f; rb.angularDamping = 0.5f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.solverIterations = 14; rb.maxAngularVelocity = 25f;
                AddSegmentCollider(t, name, heroMat);
                rbs[name] = rb;
            }
            foreach (var (name, parent, _) in Segments)
            {
                if (parent == null || !rbs.ContainsKey(name) || !rbs.ContainsKey(parent)) continue;
                var j = rbs[name].gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = rbs[parent];
                j.anchor = Vector3.zero;
                j.enableProjection = true; j.enablePreprocessing = false;
                (Vector3 axis, Vector3 swing, float lo, float hi, float s1, float s2) cfg = name switch
                {
                    "Chest" => (Vector3.right, Vector3.forward, -25f, 35f, 20f, 25f),
                    "Head" => (Vector3.right, Vector3.forward, -35f, 35f, 35f, 35f),
                    "UpperArm.L" or "UpperArm.R" => (Vector3.up, Vector3.forward, -60f, 60f, 155f, 95f),
                    "LowerArm.L" or "LowerArm.R" => (Vector3.right, Vector3.forward, -135f, 5f, 8f, 25f),
                    "UpperLeg.L" or "UpperLeg.R" => (Vector3.right, Vector3.forward, -100f, 35f, 40f, 20f),
                    _ => (Vector3.right, Vector3.forward, -5f, 135f, 6f, 6f),   // knees
                };
                j.axis = cfg.axis; j.swingAxis = cfg.swing;
                j.lowTwistLimit = new SoftJointLimit { limit = cfg.lo }; j.highTwistLimit = new SoftJointLimit { limit = cfg.hi };
                j.swing1Limit = new SoftJointLimit { limit = cfg.s1 }; j.swing2Limit = new SoftJointLimit { limit = cfg.s2 };
                j.twistLimitSpring = j.swingLimitSpring = new SoftJointLimitSpring { spring = 0f, damper = 0f };
            }
            var body = go.AddComponent<RagdollBody>();
            body.pelvis = rbs.TryGetValue("Pelvis", out var pel) ? pel : null;
            var head = Find(go.transform, "Head");
            body.headRenderer = head != null ? head.GetComponent<Renderer>() : null;
            var src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0.4f; src.dopplerLevel = 0f;
            body.voice = src;
            body.thuds = (AssetDatabase.IsValidFolder(Root + "/Audio/Thud") ? AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio/Thud" }) : new string[0])
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c != null).ToArray();
            string path = PrefabDir + "/Thud.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            Notes.Append($"hero prefab ({rbs.Count} bodies, {body.thuds.Length} thud clips); ");
            return prefab;
        }

        static void AddSegmentCollider(Transform t, string name, PhysicsMaterial pm)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var b = mf.sharedMesh.bounds;
            Collider c;
            if (name == "Head")
            {
                var s = t.gameObject.AddComponent<SphereCollider>();
                s.center = b.center; s.radius = Mathf.Min(b.extents.x, b.extents.y, b.extents.z) * 1.02f; c = s;
            }
            else if (name == "Pelvis")
            {
                var bx = t.gameObject.AddComponent<BoxCollider>(); bx.center = b.center; bx.size = b.size * 0.95f; c = bx;
            }
            else
            {
                var cap = t.gameObject.AddComponent<CapsuleCollider>();
                int axis = b.size.y >= b.size.x && b.size.y >= b.size.z ? 1 : (b.size.x >= b.size.z ? 0 : 2);
                cap.direction = axis; cap.center = b.center;
                float len = b.size[axis];
                float rad = axis == 1 ? Mathf.Min(b.extents.x, b.extents.z) : axis == 0 ? Mathf.Min(b.extents.y, b.extents.z) : Mathf.Min(b.extents.x, b.extents.y);
                if (name == "Chest") rad *= 0.95f;
                cap.radius = rad; cap.height = Mathf.Max(len, rad * 2f); c = cap;
            }
            c.sharedMaterial = pm;
        }

        static PhysicsMaterial NewPhysicsMaterial(string name, float friction, float bounce, bool maxBounce = false)
        {
            var pm = new PhysicsMaterial(name) { dynamicFriction = friction, staticFriction = friction, bounciness = bounce,
                bounceCombine = maxBounce ? PhysicsMaterialCombine.Maximum : PhysicsMaterialCombine.Average };
            AssetDatabase.CreateAsset(pm, SettingsDir + "/" + name + ".asset");
            return pm;
        }

        // ---------------- room ----------------
        static GameObject BuildRoomPrefab(Dictionary<string, Material> mats)
        {
            var go = Instance(RoomFbx);
            go.name = "Room";
            Remap(go, mats);
            var ball = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(SettingsDir + "/Ball.asset") ?? NewPhysicsMaterial("Ball", 0.4f, 0.82f, true);
            var prop = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(SettingsDir + "/Prop.asset") ?? NewPhysicsMaterial("Prop", 0.55f, 0.12f);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var t = r.transform; string n = t.name;
                var mesh = t.GetComponent<MeshFilter>().sharedMesh;
                if (n.StartsWith("FloorLine")) { t.gameObject.isStatic = true; continue; }
                if (n == "Floor" || n.StartsWith("Wall") || n.StartsWith("Pad"))
                {
                    var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = mesh.bounds.center; bc.size = mesh.bounds.size; bc.sharedMaterial = prop;
                    t.gameObject.isStatic = true;
                }
                else if (n.StartsWith("Block"))
                {
                    var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = mesh.bounds.center; bc.size = mesh.bounds.size; bc.sharedMaterial = prop;
                    var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = n == "BlockC" ? 2f : 3f; rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                }
                else if (n == "Ball")
                {
                    var sc = t.gameObject.AddComponent<SphereCollider>(); sc.center = mesh.bounds.center; sc.radius = mesh.bounds.extents.x; sc.sharedMaterial = ball;
                    var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = 0.8f; rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                }
                else if (n == "Ramp") { var mc = t.gameObject.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMaterial = prop; t.gameObject.isStatic = true; }
                else if (n == "Trampoline")
                {
                    // box from mesh bounds: the round frame is over the 256-poly convex limit
                    var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = mesh.bounds.center; bc.size = mesh.bounds.size;
                    var tr = t.gameObject.AddComponent<Trampoline>(); tr.mat = Find(t, "TrampolineMat");
                }
            }
            // invisible bounds: tall walls and a ceiling so throws stay in the play space
            var fb = WorldBounds(go);
            var bounds = new GameObject("PlayBounds").transform; bounds.SetParent(go.transform, false);
            // invisible walls sit on Ignore Raycast so taps, drops and meteors never hit them
            void Wall(string n, Vector3 c, Vector3 s) { var w = new GameObject(n, typeof(BoxCollider)) { layer = 2 }; w.transform.SetParent(bounds, false); w.transform.position = c; w.GetComponent<BoxCollider>().size = s; }
            float W = fb.size.x, D = fb.size.z, H = 9f;
            Wall("BoundL", new Vector3(fb.min.x - 0.5f, H / 2, fb.center.z), new Vector3(1, H, D + 2));
            Wall("BoundR", new Vector3(fb.max.x + 0.5f, H / 2, fb.center.z), new Vector3(1, H, D + 2));
            Wall("BoundF", new Vector3(fb.center.x, H / 2, fb.min.z - 0.5f), new Vector3(W + 2, H, 1));
            Wall("BoundB", new Vector3(fb.center.x, H / 2, fb.max.z + 0.5f), new Vector3(W + 2, H, 1));
            Wall("Ceiling", new Vector3(fb.center.x, H + 0.5f, fb.center.z), new Vector3(W + 2, 1, D + 2));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Room.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ---------------- scene ----------------
        static void BuildScene(GameObject heroPrefab, GameObject roomPrefab)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            float yaw = 0f;   // maps put their landmark at +Z, behind Thud

            var spawn = new GameObject("Spawn").transform; spawn.position = new Vector3(0, 0.02f, 0); spawn.rotation = Quaternion.Euler(0, 180f, 0);   // face to the camera
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
            hero.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#BFEAFF"); RenderSettings.ambientEquatorColor = Hex("#A9DDF0"); RenderSettings.ambientGroundColor = Hex("#E8D6BC");
            RenderSettings.skybox = null;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex("#9FE3F7");
            RenderSettings.fogStartDistance = 18f; RenderSettings.fogEndDistance = 45f;

            var key = new GameObject("KeyLight", typeof(Light)).GetComponent<Light>();
            key.type = LightType.Directional; key.color = new Color(1f, 0.93f, 0.84f); key.intensity = 1.35f;
            key.shadows = LightShadows.Soft; key.shadowStrength = 0.9f; key.shadowBias = 0.02f; key.shadowNormalBias = 0.3f;
            key.transform.rotation = Quaternion.Euler(52f, yaw + 32f, 0f);
            var rim = new GameObject("RimLight", typeof(Light)).GetComponent<Light>();
            rim.type = LightType.Directional; rim.color = new Color(0.72f, 0.9f, 1f); rim.intensity = 0.85f; rim.shadows = LightShadows.None;
            rim.transform.rotation = Quaternion.Euler(28f, yaw + 180f + 35f, 0f);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#9FE3F7"); cam.fieldOfView = 52f;   // 40 gave a ~24° horizontal view in portrait
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 80f;
            camGo.AddComponent<PostFx>();
            var vol = new GameObject("Post", typeof(Volume)).GetComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = PostProfile();
            var rig = camGo.AddComponent<CameraRig>();
            var body = hero.GetComponent<RagdollBody>();
            rig.target = body != null && body.pelvis != null ? body.pelvis.transform : hero.transform;
            rig.yaw = yaw; rig.pitch = 26f; rig.distance = 7.5f;   // higher and wider: the item tray covers the bottom fifth
            var grab = camGo.AddComponent<GrabThrow>(); grab.cam = cam; grab.rig = rig;

            var gameGo = new GameObject("Game");
            gameGo.AddComponent<MapManager>();
            var game = gameGo.AddComponent<ThudGame>();
            game.hero = body; game.rig = rig; game.grab = grab; game.spawn = spawn;
            game.version = PlayerSettings.bundleVersion;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // ---------------- icons ----------------
        public static string ConfigureIcons()
        {
            const string dir = Root + "/Icons/";
            var tex = new Dictionary<string, Texture2D>();
            foreach (var n in new[] { "launcher_bg", "launcher_fg", "launcher_legacy", "launcher_round" })
            {
                string p = dir + n + ".png";
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) return "icon missing: " + p;
                if (imp.mipmapEnabled || imp.npotScale != TextureImporterNPOTScale.None || !imp.alphaIsTransparency
                    || imp.textureCompression != TextureImporterCompression.Uncompressed || !imp.isReadable)
                {
                    imp.textureType = TextureImporterType.Default; imp.mipmapEnabled = false; imp.npotScale = TextureImporterNPOTScale.None;
                    imp.alphaIsTransparency = true; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.isReadable = true;
                    imp.maxTextureSize = 1024; imp.SaveAndReimport();
                }
                tex[n] = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            var t = NamedBuildTarget.Android;
            var adaptive = PlayerSettings.GetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (var ic in adaptive) ic.SetTextures(tex["launcher_bg"], tex["launcher_fg"]);
            PlayerSettings.SetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);
            var round = PlayerSettings.GetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Round);
            foreach (var ic in round) ic.SetTexture(tex["launcher_round"]);
            PlayerSettings.SetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Round, round);
            var legacy = PlayerSettings.GetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Legacy);
            foreach (var ic in legacy) ic.SetTexture(tex["launcher_legacy"]);
            PlayerSettings.SetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Legacy, legacy);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex["launcher_legacy"] }, IconKind.Any);
            return "icons set";
        }

        // ---------------- builds ----------------
        const string CiReport = "build/ci-report.txt";

        /// <summary>CI only (GitHub Actions, GameCI): signed release AAB with ads + IAP. Arguments from GameCI:
        /// -customBuildPath -androidVersionCode -buildVersion -androidKeystoreName/-Pass -androidKeyaliasName/-Pass;
        /// -thudX86 adds x86_64 for emulator test builds (never uploaded).</summary>
        public static void BuildReleaseCI()
        {
            var log = new System.Text.StringBuilder();
            Application.LogCallback collect = (msg, stack, type) =>
            {
                if (type == LogType.Log && !msg.Contains("[Thudland]")) return;
                lock (log) { if (log.Length < 400_000) log.Append('[').Append(type).Append("] ").AppendLine(msg); }
            };
            Application.logMessageReceivedThreaded += collect;
            int exit = 1; string summary = "not started";
            try { exit = BuildReleaseInner(out summary); }
            catch (System.Exception e) { summary = "exception: " + e; }
            finally
            {
                Application.logMessageReceivedThreaded -= collect;
                Directory.CreateDirectory("build");
                lock (log) File.WriteAllText(CiReport, "exit=" + exit + "\n" + summary + "\n\n" + log);
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
            }
            EditorApplication.Exit(exit);
        }

        static string Arg(string name, string fallback = null)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-" + name) return a[i + 1];
            return fallback;
        }

        /// <summary>Test builds only: lets Google's device lab start the self-playing speed test (LoopTest).</summary>
        static void TestLabManifest()
        {
            string p = "Assets/Plugins/Android/ThudlandManifest.androidlib/src/main/AndroidManifest.xml", s = File.ReadAllText(p);
            if (s.Contains("TEST_LOOP")) return;
            File.WriteAllText(p, s.Replace("</manifest>", @"    <application>
        <meta-data android:name=""com.google.test.loops"" android:value=""1"" />
        <activity android:name=""com.unity3d.player.UnityPlayerGameActivity"" android:exported=""true"">
            <intent-filter>
                <action android:name=""com.google.intent.action.TEST_LOOP"" />
                <category android:name=""android.intent.category.DEFAULT"" />
                <data android:mimeType=""application/javascript"" />
            </intent-filter>
        </activity>
    </application>
</manifest>")); AssetDatabase.ImportAsset(p);
        }

        static int BuildReleaseInner(out string summary)
        {
            summary = "setup";
            Setup();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            bool x86 = Arg("thudX86", "false") == "true";
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7 | (x86 ? AndroidArchitecture.X86_64 : 0);
            if (x86) TestLabManifest();
            string version = Arg("buildVersion", PlayerSettings.bundleVersion);
            if (!string.IsNullOrEmpty(version) && char.IsDigit(version[0])) PlayerSettings.bundleVersion = version;
            if (int.TryParse(Arg("androidVersionCode", ""), out int code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;
            string ks = Arg("androidKeystoreName");
            if (string.IsNullOrEmpty(ks) || !File.Exists(ks)) { summary = "release keystore missing on the runner"; return 2; }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(ks);
            PlayerSettings.Android.keystorePass = Arg("androidKeystorePass");
            PlayerSettings.Android.keyaliasName = Arg("androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = Arg("androidKeyaliasPass");
            if (!SetAdMobAppId()) { summary = "AdMob app id could not be set"; return 3; }
            ResolveAndroidDependencies();
            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.Android.minifyRelease = false;   // GMA's WorkManager is built by reflection (Engine Simulator 1.0.0 launch crash)
            string outPath = Arg("customBuildPath", "Builds/Thudland.aab");
            if (!outPath.EndsWith(".aab")) outPath = Path.Combine(outPath, "Thudland.aab");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = outPath, target = BuildTarget.Android, options = BuildOptions.None,
                extraScriptingDefines = x86 ? new[] { "THUD_ADS", "THUD_LOOP" } : new[] { "THUD_ADS" },   // THUD_IAP off until Unity IAP ships Billing 8+ (Play blocks Billing 6.2.1)
            };
            summary = "building";
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            float mb = File.Exists(outPath) ? new FileInfo(outPath).Length / 1048576f : 0f;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"result={s.result} errors={s.totalErrors} warnings={s.totalWarnings} aab_mb={mb:F1} time={s.totalTime} version={PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}) x86={x86}");
            sb.AppendLine(Notes.ToString());
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) sb.AppendLine("step '" + step.name + "': " + m.content);
            summary = sb.ToString();
            Debug.Log("[Thudland] release " + summary);
            return s.result == BuildResult.Succeeded && mb > 0f && mb < 120f ? 0 : 1;
        }

        static void ResolveAndroidDependencies()
        {
            System.Type t = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                if ((t = asm.GetType("GooglePlayServices.PlayServicesResolver")) != null) break;
            var m = t?.GetMethod("ResolveSync", new[] { typeof(bool) });
            if (m == null) { Debug.LogWarning("[Thudland] EDM4U resolver not found"); return; }
            Debug.Log("[Thudland] Android dependencies resolved: " + m.Invoke(null, new object[] { true }));
        }

        [System.Serializable] sealed class AdAppId { public string appId; }

        static bool SetAdMobAppId()
        {
            const string idsPath = Root + "/Resources/AdIds.json";
            string appId = File.Exists(idsPath) ? JsonUtility.FromJson<AdAppId>(File.ReadAllText(idsPath))?.appId : null;
            if (string.IsNullOrEmpty(appId)) appId = "ca-app-pub-3940256099942544~3347511713";   // Google's sample app ID (test builds)
            System.Type t = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                if ((t = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings")) != null) break;
            if (t == null) { Debug.LogError("[Thudland] GoogleMobileAdsSettings not found"); return false; }
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
            var inst = t.GetMethod("LoadInstance", any)?.Invoke(null, null);
            var prop = t.GetProperty("GoogleMobileAdsAndroidAppId", any);
            if (inst == null || prop == null) { Debug.LogError("[Thudland] GMA settings API changed"); return false; }
            prop.SetValue(inst, appId);
            EditorUtility.SetDirty((Object)inst); AssetDatabase.SaveAssets();
            Debug.Log("[Thudland] AdMob app id set (" + (appId.StartsWith("ca-app-pub-3940256099942544") ? "Google sample" : "real") + ")");
            return true;
        }

        /// <summary>Local emulator APK (x86_64 + ARM64, no SDKs) through the bridge: exec:Vibeskill.Thudland.EditorTools.ThudlandSetup.BuildEmuApk</summary>
        public static string BuildEmuApk()
        {
            Setup();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android)) return "no android module";
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Builds/Thudland-emu.apk", target = BuildTarget.Android });
            var s = report.summary;
            string msg = $"result={s.result} errors={s.totalErrors} size_mb={s.totalSize / 1048576f:F1} time={s.totalTime}";
            Directory.CreateDirectory(Bridge);
            File.WriteAllText(Path.Combine(Bridge, "build.txt"), msg + "\n" + string.Join("\n", report.steps.SelectMany(st => st.messages)
                .Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => "E " + m.content).Take(40)));
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            return msg;
        }
    }
}
