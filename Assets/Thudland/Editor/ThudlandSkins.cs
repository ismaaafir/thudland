// Thudland — hat prefabs for hero skins. Hats are modelled with their origin at Thud's neck pivot (= the Head
// segment's pivot) and exported like thud.fbx, so they get the hero's importer scale and are re-based onto the
// Head transform here; at runtime Skins.Apply drops one under Head at local identity.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vibeskill.Thudland.EditorTools
{
    public static class ThudlandSkins
    {
        const string Root = "Assets/Thudland";
        const string HatArt = Root + "/Art/Hats", HatOut = Root + "/Resources/Hats", Portraits = Root + "/Resources/Skins";

        public static string Build(GameObject heroPrefab, string heroFbx)
        {
            if (!AssetDatabase.IsValidFolder(HatArt)) return "skins: no hat art";
            Directory.CreateDirectory(HatOut);
            var heroImp = (ModelImporter)AssetImporter.GetAtPath(heroFbx);
            int made = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { HatArt }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var mi = (ModelImporter)AssetImporter.GetAtPath(p);
                if (heroImp != null && (Mathf.Abs(mi.globalScale - heroImp.globalScale) > 1e-5f || mi.materialImportMode != ModelImporterMaterialImportMode.ImportStandard))
                { mi.globalScale = heroImp.globalScale; mi.useFileScale = heroImp.useFileScale; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.SaveAndReimport(); }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                string name = Path.GetFileNameWithoutExtension(p);
                // The Head node's local axes are Blender's object axes, converted exactly like the hat root's, and both
                // origins are the neck pivot: the hat sits at local identity under Head (matching world poses of the
                // lying prefab would tilt it 90°).
                var inst = (GameObject)Object.Instantiate(model);
                ThudlandItems.Remap(inst);
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var wrap = new GameObject(name);
                inst.transform.SetParent(wrap.transform, false);
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
                PrefabUtility.SaveAsPrefabAsset(wrap, HatOut + "/" + name + ".prefab");
                Object.DestroyImmediate(wrap);
                made++;
            }
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Portraits }))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
                if (ti == null || (ti.textureType == TextureImporterType.Sprite && ti.maxTextureSize == 256)) continue;
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false; ti.maxTextureSize = 256; ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
            return $"hats {made}";
        }

        public static string Diag()
        {
            var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Thud.prefab");
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
            var head = Find(hero.transform, "Head");
            var hr = head.GetComponent<Renderer>();
            var sb = new System.Text.StringBuilder();
            sb.Append($"head pos {head.position:F3} lossy {head.lossyScale:F3} rot {head.rotation.eulerAngles:F0} bounds c{hr.bounds.center:F3} s{hr.bounds.size:F3}; ");
            var heroImp = (ModelImporter)AssetImporter.GetAtPath(Root + "/Art/Hero/thud.fbx");
            var hatImp = (ModelImporter)AssetImporter.GetAtPath(HatArt + "/hat_viking.fbx");
            sb.Append($"imp hero {heroImp.globalScale} file {heroImp.useFileScale} {heroImp.fileScale}; hat {hatImp.globalScale} file {hatImp.useFileScale} {hatImp.fileScale}; ");
            var hat = (GameObject)Object.Instantiate(Resources.Load<GameObject>("Hats/hat_viking"), head, false);
            foreach (var r in hat.GetComponentsInChildren<Renderer>()) sb.Append($"hat r {r.name} c{r.bounds.center:F3} s{r.bounds.size:F3} headlocal c{head.InverseTransformPoint(r.bounds.center):F3}; ");
            sb.Append($"head mesh local c{head.GetComponent<MeshFilter>().sharedMesh.bounds.center:F3} e{head.GetComponent<MeshFilter>().sharedMesh.bounds.extents:F3}; ");
            Object.DestroyImmediate(hero);
            return sb.ToString();
        }

        /// <summary>Edit-mode lineup of every skin, rendered to Bridge/shots/skins_lineup.png (no physics).</summary>
        public static string Preview(float yaw)
        {
            var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Thud.prefab");
            var root = new GameObject("SkinLineup"); root.transform.position = new Vector3(200, 0, 200);
            int n = Skins.All.Length; const float gap = 2.6f;
            for (int i = 0; i < n; i++)
            {
                var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab, root.transform);
                hero.transform.localPosition = Vector3.zero;
                var head = Find(hero.transform, "Head");
                var q = Quaternion.FromToRotation(head.TransformDirection(Vector3.up), Vector3.up);
                hero.transform.rotation = q * hero.transform.rotation;
                var fwd = Vector3.ProjectOnPlane(head.TransformDirection(Vector3.back), Vector3.up);   // Blender -Y (Thud's face) → head-local -Z
                if (fwd.sqrMagnitude > 1e-4f) hero.transform.rotation = Quaternion.FromToRotation(fwd.normalized, Quaternion.Euler(0, yaw, 0) * Vector3.back) * hero.transform.rotation;
                var b = ThudlandItems.Bounds(hero);
                hero.transform.position += new Vector3((i % 9) * gap, (i / 9) * -3.6f, 0) - new Vector3(b.center.x - hero.transform.position.x, b.min.y - hero.transform.position.y, b.center.z - hero.transform.position.z);
                Skins.ApplyEditor(hero, i);
            }
            var cb = ThudlandItems.Bounds(root);
            var camGo = new GameObject("LineupCam"); var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UiKit.Hex("#22B8E0");
            float dist = cb.size.x / (2f * Mathf.Tan(15f * Mathf.Deg2Rad) * (1800f / 900f)) * 1.15f;
            camGo.transform.position = cb.center + Vector3.back * dist + Vector3.up * 0.4f; camGo.transform.LookAt(cb.center);
            var rt = new RenderTexture(1800, 900, 24); cam.targetTexture = rt; cam.aspect = 2f; cam.Render();
            var tex = new Texture2D(1800, 900, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1800, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
            string outp = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge", "shots", "skins_lineup.png"));
            File.WriteAllBytes(outp, tex.EncodeToPNG());
            cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(camGo); Object.DestroyImmediate(root);
            return "lineup " + outp;
        }
        public static string Preview0() => Preview(0f);
        public static string Preview180() => Preview(180f);

        static Transform Find(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var f = Find(c, n); if (f != null) return f; }
            return null;
        }
    }
}
