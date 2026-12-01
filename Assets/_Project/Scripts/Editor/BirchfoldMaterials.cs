using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldMaterials
    {
        const string Art = BirchfoldWorldImporter.Art;
        const string Generated = Art + "/Generated";
        const string Prefabs = "Assets/_Project/Prefabs/Environment";
        const float LeafCutoff = .45f;

#pragma warning disable 0649 // Populated from the stage-7 export by Newtonsoft.
        class Manifest { public int version; public Model[] models; public Water water; }
        class Water { public string file, material; }
        class Model { public string name, fbx; public Slot[] materials; public float[][] bounds_blender; public Lamp[] lights; public Origin source; }
        class Origin { public string library; }
        class Lamp { public string name, type; public float[][] matrix_blender; public float[] linear_rgb; public float power_w; }
        class Slot
        {
            public string name, base_color, roughness, normal, metallic_map, emission, alpha, alpha_mode;
            [JsonProperty(Required = Required.Always)] public bool alpha_clip;
            public bool double_sided;
            public float metallic, opacity, emission_strength;
        }
#pragma warning restore 0649

        static void Check(bool condition, string error) { if (!condition) throw new InvalidDataException("Birchfold: " + error); }
        static string Leaf(string name)
        {
            Check(!string.IsNullOrWhiteSpace(name) && name != "." && name != ".." && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0, "invalid asset name: " + name);
            return name;
        }
        internal static string Source(string relative, string folder)
        {
            Check(relative != null && relative.StartsWith(folder + "/", StringComparison.Ordinal) && !relative.Contains('\\'), "invalid " + folder + " path: " + relative);
            foreach (var part in relative.Split('/')) Leaf(part);
            var path = Art + "/" + relative;
            Check(File.Exists(path), "missing source " + path);
            return path;
        }
        internal static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            Folder(parent);
            Check(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(slash + 1))), "could not create " + path);
        }
        static T Asset<T>(string path) where T : Object
        {
            var obj = AssetDatabase.LoadAssetAtPath<T>(path);
            Check(obj, "not imported as " + typeof(T).Name + ": " + path);
            return obj;
        }
        static Shader ShaderNamed(string name)
        {
            var shader = Shader.Find(name);
            Check(shader && !ShaderUtil.ShaderHasError(shader), "missing/broken shader " + name);
            return shader;
        }

        internal static Dictionary<string, GameObject> Build()
        {
            var data = JsonConvert.DeserializeObject<Manifest>(File.ReadAllText(Art + "/material_manifest.json"));
            Check(data?.version == 1 && data.models?.Length == 40 && data.water != null, "expected stage-7 manifest: 40 models + separate water");
            var lit = ShaderNamed("Universal Render Pipeline/Lit");
            var waterShader = ShaderNamed("Birchfold/StreamWater");
            var slots = data.models.SelectMany(m => m.materials).ToArray();
            var water = new Model { name = "Stream_Water", fbx = data.water.file, materials = new[] { new Slot { name = data.water.material } } };
            var models = data.models.Append(water).ToArray();
            Folder(Generated + "/Materials");
            Folder(Prefabs);
            PrepareTextures(slots);
            var materials = new Dictionary<string, Material>(StringComparer.Ordinal);
            foreach (var s in slots) materials.Add(s.name, MakeMaterial(s, lit, false));
            materials.Add(data.water.material, MakeMaterial(water.materials[0], waterShader, true));
            using (new AssetDatabase.AssetEditingScope())
                foreach (var model in models) Remap(model, materials);

            var result = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (var model in models)
            {
                var fbx = Source(model.fbx, "models");
                var mesh = Asset<GameObject>(fbx);
                var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
                Check(importer.bakeAxisConversion && importer.useFileScale && Mathf.Approximately(importer.fileScale, .01f) && importer.globalScale == 1, "unexpected FBX centimetre/metre conversion: " + fbx);
                var expected = model.materials.Select(s => materials[s.name]).ToHashSet();
                var bound = mesh.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).ToArray();
                Check(bound.Length > 0 && bound.All(m => m && m.enableInstancing && expected.Contains(m)), "unmapped FBX renderer slot: " + fbx + " [" + string.Join(", ", bound.Select(m => m ? m.name : "null")) + "]");
                result.Add(model.name, MakePrefab(model, mesh));
            }
            Debug.Log($"Birchfold: {result.Count} environment prefabs, {materials.Count} named materials, {slots.Select(GlossPath).Distinct().Count()} metallic/gloss maps.");
            return result;
        }

        static int MetalByte(Slot s)
        {
            Check(s.metallic >= 0 && s.metallic <= 1, "invalid metallic value on " + s.name);
            return Mathf.RoundToInt(s.metallic * 255f);
        }
        static string GlossPath(Slot s)
        {
            var relative = s.roughness.Substring("textures/".Length);
            var metal = string.IsNullOrEmpty(s.metallic_map) ? MetalByte(s).ToString("D3") : Hash128.Compute(s.metallic_map).ToString();
            return Generated + "/MetallicGloss/" + relative.Substring(0, relative.LastIndexOf('.')) + "_M" + metal + ".bfgloss";
        }
        static void PrepareTextures(Slot[] slots)
        {
            var sources = new HashSet<string>();
            foreach (var s in slots)
            {
                foreach (var required in new[] { s.base_color, s.roughness, s.normal }) sources.Add(Source(required, "textures"));
                foreach (var extra in new[] { s.metallic_map, s.alpha, s.emission }) if (extra != null) sources.Add(Source(extra, "textures"));
                Check(s.emission_strength <= 0 || s.emission != null, "missing emission map on " + s.name);
            }
            var recipes = slots.GroupBy(GlossPath).ToArray();
            foreach (var recipe in recipes) Folder(recipe.Key.Substring(0, recipe.Key.LastIndexOf('/')));
            using (new AssetDatabase.AssetEditingScope())
            {
                foreach (var path in sources)
                {
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    Check(importer, "missing texture importer for " + path);
                    if (ConfigureTexture(importer)) importer.SaveAndReimport();
                }
                foreach (var group in recipes)
                {
                    var s = group.First();
                    var recipe = JsonUtility.ToJson(new BirchfoldGlossImporter.Recipe { roughness = s.roughness, metallicMap = s.metallic_map, metalByte = s.metallic_map == null ? MetalByte(s) : 0 });
                    if (File.Exists(group.Key) && File.ReadAllText(group.Key) == recipe && AssetImporter.GetAtPath(group.Key) is BirchfoldGlossImporter) continue;
                    File.WriteAllText(group.Key, recipe);
                    AssetDatabase.ImportAsset(group.Key);
                }
            }
        }

        internal static bool ConfigureTexture(TextureImporter imp)
        {
            var path = imp.assetPath;
            bool normal = path.EndsWith("_normal.png", StringComparison.OrdinalIgnoreCase);
            bool leaf = path.EndsWith("/Leaf_base_color.png", StringComparison.OrdinalIgnoreCase);
            bool color = path.EndsWith("_base_color.png", StringComparison.OrdinalIgnoreCase) || path.EndsWith("_emission.png", StringComparison.OrdinalIgnoreCase);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            // Keep menu 6's explicit spruce coverage threshold across subsequent texture imports.
            float cutoff = leaf && Mathf.Approximately(imp.alphaTestReferenceValue, BirchfoldTreeUpgrader.SpruceCutoff) && BirchfoldTreeUpgrader.IsSpruceAtlas(path) ? BirchfoldTreeUpgrader.SpruceCutoff : LeafCutoff;
            if (imp.textureType == type && imp.sRGBTexture == color && (!normal || (!imp.convertToNormalmap && !imp.flipGreenChannel)) && (!leaf ||
                (imp.alphaIsTransparency && imp.alphaSource == TextureImporterAlphaSource.FromInput && imp.mipMapsPreserveCoverage && Mathf.Approximately(imp.alphaTestReferenceValue, cutoff)))) return false;
            imp.textureType = type;
            imp.sRGBTexture = color;
            if (normal) { imp.convertToNormalmap = false; imp.flipGreenChannel = false; }
            if (leaf)
            {
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = true;
                imp.mipMapsPreserveCoverage = true;
                imp.alphaTestReferenceValue = cutoff;
            }
            return true;
        }

        static Material MakeMaterial(Slot s, Shader shader, bool water)
        {
            var path = Generated + "/Materials/" + Leaf(s.name.TrimEnd()) + ".mat";
            var mat = new Material(shader) { name = s.name.TrimEnd(), enableInstancing = true };
            try
            {
                if (!water)
                {
                    bool clip = s.alpha_clip, blend = s.alpha_mode == "BLEND";
                    Check(clip == (s.alpha_mode == "CLIP") && (clip || blend || s.alpha_mode == "OPAQUE"), "inconsistent alpha_clip/alpha_mode on " + s.name);
                    var basePath = Source(s.base_color, "textures");
                    if (clip) Check(((TextureImporter)AssetImporter.GetAtPath(basePath)).DoesSourceTextureHaveAlpha(), "missing cutout alpha in " + basePath);
                    mat.SetTexture("_BaseMap", Asset<Texture2D>(basePath));
                    mat.SetColor("_BaseColor", new Color(1, 1, 1, blend ? s.opacity : 1));
                    mat.SetTexture("_BumpMap", Asset<Texture2D>(Source(s.normal, "textures")));
                    mat.SetFloat("_WorkflowMode", (float)LitGUI.WorkflowMode.Metallic);
                    mat.SetTexture("_MetallicGlossMap", Asset<Texture2D>(GlossPath(s)));
                    mat.SetFloat("_Smoothness", 1);
                    mat.SetFloat("_SmoothnessTextureChannel", 0);
                    mat.SetFloat("_Surface", blend ? 1 : 0);
                    mat.SetFloat("_AlphaClip", clip ? 1 : 0);
                    mat.SetFloat("_Cutoff", LeafCutoff);
                    mat.SetFloat("_Cull", clip || s.double_sided ? (float)CullMode.Off : (float)CullMode.Back);
                    if (s.emission != null)
                    {
                        mat.SetTexture("_EmissionMap", Asset<Texture2D>(Source(s.emission, "textures")));
                        mat.SetColor("_EmissionColor", new Color(s.emission_strength, s.emission_strength, s.emission_strength, 1));
                        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    }
                    // Use the same URP surface/queue/blend/pass and keyword setup as the Lit inspector.
                    BaseShaderGUI.SetMaterialKeywords(mat, LitGUI.SetMaterialKeywords);
                    Check(mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP") && mat.IsKeywordEnabled("_NORMALMAP") &&
                        (!clip || mat.IsKeywordEnabled("_ALPHATEST_ON")) && (!blend || mat.renderQueue == (int)RenderQueue.Transparent) &&
                        (s.emission == null || mat.IsKeywordEnabled("_EMISSION")), "inactive Lit inputs on " + s.name);
                }
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing)
                {
                    EditorUtility.CopySerializedIfDifferent(mat, existing);
                    AssetDatabase.SaveAssetIfDirty(existing);
                    return existing;
                }
                Check(!File.Exists(path), "refusing to overwrite non-material: " + path);
                AssetDatabase.CreateAsset(mat, path);
                return mat;
            }
            finally { if (!EditorUtility.IsPersistent(mat)) Object.DestroyImmediate(mat); }
        }

        internal static bool ConfigureModel(ModelImporter imp)
        {
            bool water = Path.GetFileNameWithoutExtension(imp.assetPath) == "Stream_Water";
            if (imp.bakeAxisConversion && imp.useFileScale && imp.globalScale == 1 && !imp.generateSecondaryUV && !imp.swapUVChannels &&
                !imp.importLights && !imp.importCameras && !imp.importAnimation && !imp.addCollider && imp.meshCompression == ModelImporterMeshCompression.Off &&
                imp.materialImportMode == ModelImporterMaterialImportMode.ImportViaMaterialDescription && imp.materialLocation == ModelImporterMaterialLocation.InPrefab &&
                (!water || (imp.isReadable && !imp.optimizeMeshVertices && !imp.optimizeMeshPolygons))) return false;
            imp.bakeAxisConversion = true;
            imp.useFileScale = true;
            imp.globalScale = 1;
            imp.generateSecondaryUV = imp.swapUVChannels = false;
            imp.importLights = imp.importCameras = imp.importAnimation = imp.addCollider = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (water) { imp.isReadable = true; imp.optimizeMeshVertices = imp.optimizeMeshPolygons = false; }
            return true;
        }
        static void Remap(Model model, Dictionary<string, Material> materials)
        {
            var path = Source(model.fbx, "models");
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            Check(imp, "missing ModelImporter: " + path);
            bool changed = ConfigureModel(imp);
            var external = imp.GetExternalObjectMap();
            var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>()
                .Concat(Asset<GameObject>(path).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials))
                .Where(mat => mat && AssetDatabase.GetAssetPath(mat) == path).Select(mat => mat.name).Distinct().ToArray();
            var mapped = external.Keys.Where(id => id.type == typeof(Material)).ToArray();
            foreach (var slot in model.materials)
            {
                // Unity sanitizes three trailing spaces to '_'. The exporter embeds a unique BF7_<asset hash>_<slot>_ key in the name.
                string tag = slot.name.StartsWith("BF7_", StringComparison.Ordinal) ? string.Join("_", slot.name.Split('_').Take(3)) + "_" : null;
                bool Matches(string n) => n == slot.name || (tag != null && n.StartsWith(tag, StringComparison.Ordinal));
                string Resolve(IEnumerable<string> names) => names.Contains(slot.name) ? slot.name : names.SingleOrDefault(Matches);
                var actual = Resolve(embedded) ?? Resolve(mapped.Select(key => key.name)) ?? slot.name;
                var target = materials[slot.name];
                foreach (var stale in mapped.Where(key => Matches(key.name) && key.name != actual && external[key] == target))
                {
                    imp.RemoveRemap(stale);
                    changed = true;
                }
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), actual);
                if (external.TryGetValue(id, out var previous) && previous == target) continue;
                imp.AddRemap(id, target);
                changed = true;
            }
            if (changed) imp.SaveAndReimport();
        }

        static GameObject MakePrefab(Model m, GameObject model)
        {
            var path = Prefabs + "/" + Leaf(m.name) + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var stamp = "BirchfoldPrefab1:" + Hash128.Compute(JsonConvert.SerializeObject(new { m.bounds_blender, m.lights, m.source }) + AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(model)));
            if (prefab)
            {
                var child = prefab.transform.Find("Model");
                Check(child && PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) == model, "refusing to replace unrelated prefab: " + path);
                if (AssetImporter.GetAtPath(path).userData == stamp) return prefab;
            }
            else Check(!File.Exists(path), "refusing to overwrite " + path);
            var scene = prefab ? default : EditorSceneManager.NewPreviewScene();
            var root = prefab ? PrefabUtility.LoadPrefabContents(path) : new GameObject(m.name);
            try
            {
                if (!prefab)
                {
                    SceneManager.MoveGameObjectToScene(root, scene);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                    instance.name = "Model";
                }
                SetCollision(root, m);
                foreach (var lamp in m.lights ?? Array.Empty<Lamp>())
                {
                    Check(lamp.type == "POINT", "unsupported local light: " + lamp.name);
                    var t = root.transform.Find(lamp.name);
                    if (!t) { t = new GameObject(lamp.name).transform; t.SetParent(root.transform, false); }
                    var a = lamp.matrix_blender;
                    t.localPosition = new Vector3(a[0][3], a[2][3], a[1][3]);
                    var light = EnsureComponent<Light>(t.gameObject);
                    light.type = LightType.Point;
                    light.color = new Color(lamp.linear_rgb[0], lamp.linear_rgb[1], lamp.linear_rgb[2]).gamma;
                    light.range = 3.5f;
                    light.intensity = lamp.power_w / 50f;
                    light.shadows = LightShadows.None;
                }
                prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out var ok);
                Check(ok && prefab, "could not save prefab " + path);
                var importer = AssetImporter.GetAtPath(path);
                importer.userData = stamp;
                AssetDatabase.WriteImportSettingsIfDirty(path);
                return prefab;
            }
            finally
            {
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }
        static T EnsureComponent<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var component) ? component : go.AddComponent<T>();
        static void SetCollision(GameObject root, Model m)
        {
            var name = m.name;
            if (name == "Stream_Water" || name.StartsWith("Beyond the survey", StringComparison.Ordinal) || name == "Eco_Dry_Stubble" ||
                name == "Asset_Curled_Sedge" || name == "Asset_Forest_Grass" || name == "Asset_Fern_Cluster" || name == "Asset_Stream_Pebbles") return;
            var a = m.bounds_blender[0]; var b = m.bounds_blender[1];
            var lo = new Vector3(a[0], a[2], a[1]); var hi = new Vector3(b[0], b[2], b[1]);
            var size = hi - lo;
            if (name.StartsWith("Asset_Birch_", StringComparison.Ordinal) || name.StartsWith("Asset_Spruce_", StringComparison.Ordinal))
            {
                var trunk = EnsureComponent<CapsuleCollider>(root);
                trunk.radius = .029f * size.y;
                trunk.height = .55f * size.y;
                trunk.center = new Vector3(0, lo.y + trunk.height / 2, 0);
            }
            else if (m.source.library.StartsWith("arch_", StringComparison.Ordinal))
            {
                // The mesh, not its bounding box, leaves church aisles and gates traversable.
                foreach (var f in root.transform.Find("Model").GetComponentsInChildren<MeshFilter>(true))
                    EnsureComponent<MeshCollider>(f.gameObject).sharedMesh = f.sharedMesh;
            }
            else
            {
                var box = EnsureComponent<BoxCollider>(root);
                box.center = (lo + hi) * .5f;
                box.size = size;
                box.isTrigger = name == "Asset_Hemostasis_Herb";
            }
        }
    }

    internal sealed class BirchfoldArtPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(BirchfoldWorldImporter.Art + "/textures/", StringComparison.Ordinal)) BirchfoldMaterials.ConfigureTexture((TextureImporter)assetImporter);
            else if (assetPath == BirchfoldInteriorSync.Root + "/vista_surround_albedo.png" || assetPath.StartsWith(BirchfoldInteriorSync.Root + "/textures/", StringComparison.Ordinal) && assetPath.EndsWith(".png", StringComparison.Ordinal))
                BirchfoldInteriorMaterials.ConfigureTexture((TextureImporter)assetImporter);
        }
        void OnPreprocessModel()
        {
            const string room = BirchfoldInteriorSync.Root + "/";
            if (assetPath.StartsWith(BirchfoldWorldImporter.Art + "/models/", StringComparison.Ordinal) ||
                assetPath == room + BirchfoldInteriorSync.Church || assetPath == room + BirchfoldInteriorSync.Farm || assetPath == room + BirchfoldInteriorSync.Vista)
                BirchfoldMaterials.ConfigureModel((ModelImporter)assetImporter);
        }
    }
}
