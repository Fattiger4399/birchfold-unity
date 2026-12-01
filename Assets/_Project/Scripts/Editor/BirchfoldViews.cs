using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldViews
    {
        const int Width = 1280, Height = 720;
        const float Aspect = (float)Width / Height;
        const string North = "00_north_up_ortho", Vista = "01_plate02_church_ridge_vista";
        const string Grass = "Asset_Forest_Grass", Fern = "Asset_Fern_Cluster";
        static readonly string[] Views = { North, Vista, "02_bg3_tactical_village", "04_hero_rift_hollow_05" };
        static JObject Data(string name) => JObject.Parse(File.ReadAllText(BirchfoldWorldImporter.Art + "/data/" + name + ".json"));
        static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
        static JToken Named(JToken rows, string name) => rows.Single(r => (string)r["name"] == name);
        static Vector2 Pair(JToken t) => new Vector2((float)t[0], (float)t[1]);
        static Vector3 Column(JToken obj, int i)
        {
            var m = obj["matrix_blender"];
            return BirchfoldSpace.BlenderToUnityPos((float)m[0][i], (float)m[1][i], (float)m[2][i]);
        }
        static Quaternion Pose(JToken src)
        {
            var rot = Quaternion.LookRotation(-Column(src, 2), Column(src, 1));
            // Stage 5.5 added +10° around Blender world Z; the handedness change makes that a Unity left pan.
            return (string)src["name"] == Vista ? Quaternion.AngleAxis(-10, Vector3.up) * rot : rot;
        }
        static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        internal static void LinearFog(BirchfoldGeneratedWorld world = null)
        {
            bool vista = world && world.seamlessInteriorsInstalled;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = vista ? 75f : 55f;
            RenderSettings.fogEndDistance = vista ? 680f : 260f;
            if (vista) RenderSettings.fogColor = BirchfoldVista.Horizon;
        }

        internal static void Build(Transform lightingParent)
        {
            var scene = SceneManager.GetActiveScene();
            Require(lightingParent && lightingParent.gameObject.scene == scene && lightingParent.name == "05_Lighting" &&
                    (scene.path == BirchfoldWorldImporter.ScenePath || scene.path == ""), "Refusing to change lighting outside the Birchfold build scene.");
            Require(lightingParent.childCount == 0, "Build expects a fresh 05_Lighting under the generated root.");
            var terrain = lightingParent.parent.GetComponentsInChildren<Terrain>(true).Single();
            var reference = Data("scene_reference");
            Require(Mathf.Approximately((float)reference["aspect"][0] / (float)reference["aspect"][1], Aspect), "Unexpected reference aspect ratio.");
            foreach (var name in Views)
            {
                var cam = Child(lightingParent, name).AddComponent<Camera>();
                cam.enabled = name == Vista;
                if (cam.enabled) cam.tag = "MainCamera";
                cam.aspect = Aspect;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(.72f, .78f, .82f);
                cam.allowHDR = true;
                var cameraData = cam.GetUniversalAdditionalCameraData();
                cameraData.renderPostProcessing = true;
                cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                if (name == North)
                {
                    var size = terrain.terrainData.size;
                    var origin = terrain.GetPosition();
                    cam.transform.SetPositionAndRotation(origin + new Vector3(size.x / 2, size.y + 55, size.z / 2),
                        Quaternion.LookRotation(Vector3.down, Vector3.forward));
                    cam.orthographic = true;
                    cam.orthographicSize = .52f * Mathf.Max(size.z, size.x / Aspect);
                    cam.farClipPlane = size.y + 200;
                    continue;
                }
                var src = Named(reference["cameras"], name);
                Require((string)src["type"] == "PERSP" && (string)src["sensor_fit"] == "HORIZONTAL", "Unsupported source gate: " + name);
                cam.transform.SetPositionAndRotation(Column(src, 3), Pose(src));
                cam.nearClipPlane = (float)src["clip_m"][0];
                cam.farClipPlane = (float)src["clip_m"][1];
                cam.usePhysicalProperties = true;
                cam.sensorSize = Pair(src["sensor_mm"]);
                cam.gateFit = Camera.GateFitMode.Horizontal;
                cam.focalLength = (float)src["lens_mm"];
                // Blender shifts both axes in sensor widths; Unity specifies each in its own sensor dimension.
                var shift = Pair(src["shift"]);
                cam.lensShift = new Vector2(shift.x, shift.y * cam.sensorSize.x / cam.sensorSize.y);
            }

            var lights = reference["lights"];
            var sunSource = Named(lights, "Low sun · southwest");
            var sun = Child(lightingParent, (string)sunSource["name"]).AddComponent<Light>();
            sun.type = LightType.Directional;
            var horizontal = Vector3.ProjectOnPlane(-Column(sunSource, 2), Vector3.up).normalized;
            sun.transform.rotation = Quaternion.LookRotation(horizontal + Vector3.down * Mathf.Tan(15 * Mathf.Deg2Rad));
            sun.color = Mathf.CorrelatedColorTemperatureToRGB((float)sunSource["temperature_K"]);
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .75f;
            sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.High;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.73f, .83f, .96f);
            RenderSettings.ambientEquatorColor = new Color(.50f, .56f, .61f);
            RenderSettings.ambientGroundColor = new Color(.29f, .26f, .23f);
            LinearFog();
            RenderSettings.fogColor = new Color(.72f, .72f, .67f);
            var prefabLights = lightingParent.parent.GetComponentsInChildren<Light>(true);
            foreach (var src in lights.Where(l => (string)l["type"] == "POINT"))
            {
                var position = Column(src, 3);
                // The church prefab already carries a porch lamp 2.3 cm from the source narthex light.
                if (prefabLights.Any(l => l.isActiveAndEnabled && l.type == LightType.Point && Vector3.Distance(l.transform.position, position) < .1f)) continue;
                var light = Child(lightingParent, (string)src["name"]).AddComponent<Light>();
                light.transform.position = position;
                light.type = LightType.Point;
                var kelvin = (float?)src["temperature_K"];
                var rgb = src["color_linear"];
                light.color = kelvin.HasValue ? Mathf.CorrelatedColorTemperatureToRGB(kelvin.Value) :
                    new Color((float)rgb[0], (float)rgb[1], (float)rgb[2]).gamma;
                light.intensity = kelvin.HasValue ? 3.6f : .8f;
                light.range = kelvin.HasValue ? 6 : 3;
                light.GetUniversalAdditionalLightData();
            }
            var volume = Child(lightingParent, "Global Volume · Early Autumn").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5;
            // Non-asset ScriptableObjects referenced by a scene are serialized in that scene, not a shared asset.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Birchfold · Early Autumn";
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(.16f);
            bloom.scatter.Override(.55f);
            var adjust = profile.Add<ColorAdjustments>();
            adjust.postExposure.Override(.39f);
            adjust.contrast.Override(2);
            adjust.saturation.Override(-4);
            volume.sharedProfile = profile;
        }

        static bool Tree(string id) => id.StartsWith("Asset_Birch_", StringComparison.Ordinal) || id.StartsWith("Asset_Spruce_", StringComparison.Ordinal);
        static string SourceKey(Transform t)
        {
            var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            Require(src && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject), "Expected a linked prefab root: " + t.name);
            Require(t.gameObject.activeInHierarchy, "Inactive placement: " + t.name);
            return src.name;
        }
        static string Group(JToken p)
        {
            switch ((string)p["category"])
            {
                case "architecture": return "02_Architecture";
                case "diorama": return "03_Dioramas/POI_" + (string)p["site_id"];
                case "foliage": return "04_Foliage/HandPlaced";
                case "props": return "04_Foliage/YardProps";
                case "backdrop": return "01_Terrain/Backdrop";
                default: throw new InvalidDataException("Unknown placement category: " + p["category"]);
            }
        }
        static void Counts(Transform root, BirchfoldFoliageRenderer gpu, JObject report, List<string> errors)
        {
            int buildings = 0, handTrees = 0, handGrass = 0, handFern = 0, placed = 0;
            float maxError = 0;
            foreach (var g in Data("unity_placements")["placements"].GroupBy(Group))
            {
                var folder = root.Find(g.Key);
                Require(folder, "Missing placement group: " + g.Key);
                var expected = g.ToDictionary(p => (string)p["name"]);
                var sourceChildren = folder.Cast<Transform>().Where(t => !(g.Key == "03_Dioramas/POI_05" && t.GetComponent<BirchfoldPolishSet>())).ToArray();
                if (expected.Count != sourceChildren.Length) errors.Add($"{g.Key}: {sourceChildren.Length} source placements, expected {expected.Count}");
                var seen = new HashSet<string>();
                foreach (Transform t in sourceChildren)
                {
                    var asset = SourceKey(t);
                    if (!expected.TryGetValue(t.name, out var row) || !seen.Add(t.name) || (string)row["asset"] != asset)
                    { errors.Add($"Unexpected placement: {g.Key}/{t.name} → {asset}"); continue; }
                    var pos = row["position"];
                    maxError = Mathf.Max(maxError, Vector3.Distance(t.position, new Vector3((float)pos[0], (float)pos[2], (float)pos[1])));
                    placed++;
                    if (g.Key == "02_Architecture") buildings++;
                    if (Tree(asset)) handTrees++;
                    if (asset == Grass) handGrass++;
                    if (asset == Fern) handFern++;
                }
            }
            var large = root.Find("04_Foliage/Trees_Rocks");
            Require(large && gpu.isActiveAndEnabled && SystemInfo.supportsInstancing, "Missing active instanced vegetation or instancing support.");
            var linked = large.Cast<Transform>().Select(SourceKey).GroupBy(n => n).ToDictionary(g => g.Key, g => g.Count());
            var qa = Data("qa_stage7");
            var perAsset = new JObject();
            foreach (var expected in ((JObject)qa["instances_per_asset"]).Properties())
            {
                int actual = (linked.TryGetValue(expected.Name, out var n) ? n : 0) + gpu.CountFor(expected.Name);
                perAsset[expected.Name] = actual;
                if (actual != (int)expected.Value) errors.Add($"{expected.Name}: {actual} scatter instances, expected {expected.Value}");
            }
            int scatterTrees = linked.Where(kv => Tree(kv.Key)).Sum(kv => kv.Value);
            int scatterCount = large.childCount + gpu.InstanceCount;
            if (scatterCount != (int)qa["instances"] || placed != (int)qa["static_total"] || buildings != 16 || maxError > .02f)
                errors.Add($"Counts/axis registration: scatter={scatterCount}, static={placed}, buildings={buildings}, maximum placement error={maxError:F4}m");
            var additions = root.GetComponentsInChildren<BirchfoldPolishSet>(true).SelectMany(set=>set.GetComponentsInChildren<MeshFilter>(true)).Select(filter=>PrefabUtility.GetOutermostPrefabInstanceRoot(filter.gameObject)).Where(instance=>instance).Distinct().Select(instance=>PrefabUtility.GetCorrespondingObjectFromSource(instance).name).ToArray();
            int extraFern = additions.Count(name=>name==Fern);
            var world = root.GetComponent<BirchfoldGeneratedWorld>();
            if(world.externalTreesInstalled){
                var owned=world.generated.ToHashSet();int visible=0;
                foreach(Transform t in large){if(!owned.Contains(t))continue;var v=BirchfoldTreeReplacer.Visual(t,owned);if(!v)continue;
                    if(!v.gameObject.activeInHierarchy || !v.TryGetComponent<LODGroup>(out var lod) || !lod.enabled || t.Find("Model").GetComponentsInChildren<MeshRenderer>().Any(r=>owned.Contains(r.transform) && r.enabled))errors.Add("外部树缺失 LOD 或重复绘制旧树："+t.name);
                    visible++;
                }
                if(visible==0)errors.Add("外部乔木已标记安装，但未找到任何实例。");report["externalScatterTrees"]=visible;
            }
            int yardTrees=0, yardFerns=0;
            if (world.densityDressing) {
                var owned=new HashSet<Transform>(world.generated);
                var assets=world.densityDressing.GetComponentsInChildren<Transform>().Where(t=>owned.Contains(t) && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)).Select(t=>SourceKey(t)).ToArray();
                yardTrees=assets.Count(Tree); yardFerns=assets.Count(n=>n==Fern);
                int lamps=world.densityDressing.GetComponentsInChildren<Light>().Count(l=>owned.Contains(l.transform) && l.type==LightType.Point && l.isActiveAndEnabled && l.intensity>0);
                if(!gpu.DensityInstalled || yardTrees<10 || yardTrees>15 || lamps<3 || lamps>4)errors.Add($"Density setup: trees={yardTrees}, lanterns={lamps}, foliage={gpu.DensityInstalled}");
                report["villageDensity"]=JObject.FromObject(new {linkedProps=assets.Length, shadeTrees=yardTrees, warmLamps=lamps, groundCoverAfterClumping=gpu.EffectiveGrassFernCount});
            }
            if(gpu.EffectiveGrassFernCount<=0 || (gpu.DensityInstalled ? gpu.EffectiveGrassFernCount>=gpu.GrassFernCount : gpu.EffectiveGrassFernCount!=gpu.GrassFernCount))errors.Add("Invalid post-clumping ground cover count.");
            report["counts"] = JObject.FromObject(new { buildings, staticPlacements = placed, maxStaticPositionErrorM = maxError,
                polishBoulders = additions.Count(name=>name=="Asset_Wet_Boulder_A"), polishFerns = extraFern,
                scatterInstances = scatterCount, gpuInstances = gpu.InstanceCount, scatterTrees, handTrees, treesTotal = scatterTrees + handTrees + yardTrees,
                grassTotal = gpu.CountFor(Grass) + handGrass, fernTotal = gpu.CountFor(Fern) + handFern + extraFern + yardFerns, handGrass, handFern,
                scatterGrassFern = gpu.GrassFernCount, grassFernTotal = gpu.GrassFernCount + handGrass + handFern + extraFern + yardFerns,
                visibleGrassFernBeforeLod = gpu.EffectiveGrassFernCount + handGrass + handFern + extraFern + yardFerns });
            report["scatterPerAsset"] = perAsset;
            report["terrainRaycasts"] = JObject.FromObject(new { hits = world.groundProbeHits, maxPivotDistanceM = world.maxPivotToGroundMetres, placement = world.worstPivot });
        }

        static void Materials(Transform root, BirchfoldFoliageRenderer gpu, JObject report, List<string> errors)
        {
            var unique = new HashSet<Material>();
            var badShaders = new HashSet<Shader>();
            var gpuSet = gpu.Materials.ToArray();
            if(gpu.GroundcoverLightingInstalled)BirchfoldDensityFoliage.ValidateGroundcoverLighting(gpu);
            void Check(Material mat, string owner)
            {
                if (!mat) { errors.Add("Missing material: " + owner); return; }
                if (!unique.Add(mat)) return;
                var shader = mat.shader;
                var pipelineTag = mat.GetTag("RenderPipeline", false);
                if (!shader || !shader.isSupported || shader.name.Contains("ErrorShader") || pipelineTag != "UniversalPipeline")
                    errors.Add($"Not a supported URP material: {owner} → {mat.name} ({(shader ? shader.name : "null")}; supported={shader && shader.isSupported}, pipeline='{pipelineTag}')");
                if (!mat.enableInstancing) errors.Add("Instancing disabled: " + mat.name);
                if (shader && ShaderUtil.ShaderHasError(shader)) badShaders.Add(shader);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                if (mats.Length == 0 || (r.TryGetComponent<MeshFilter>(out var mf) && (!mf.sharedMesh || mats.Length < mf.sharedMesh.subMeshCount)))
                    errors.Add("Missing mesh or material slot: " + r.name);
                foreach (var mat in mats) Check(mat, r.name);
            }
            var terrain = root.GetComponentsInChildren<Terrain>(true).Single();
            Check(terrain.materialTemplate, terrain.name);
            if (!terrain.materialTemplate || !terrain.materialTemplate.shader || terrain.materialTemplate.shader.name != "Universal Render Pipeline/Terrain/Lit") errors.Add("Terrain is not using URP Terrain/Lit.");
            if (gpuSet.Length == 0) errors.Add("GPU vegetation has no bound materials.");
            if (gpu.DensityInstalled && gpuSet.Count(m => m && m.shader && m.shader.name == "Birchfold/Autumn Groundcover" && m.FindPass("DepthNormalsOnly") >= 0 && Mathf.Approximately(m.GetFloat("_Smoothness"),.02f)) != 2) errors.Add("Expected two matte grass/fern materials with SSAO depth-normal passes.");
            foreach (var m in gpuSet)
            {
                Check(m, "GPU foliage");
                if (m && !m.enableInstancing) errors.Add("GPU instancing disabled on " + m.name);
            }
            foreach (var shader in badShaders) errors.Add("Shader compiler error: " + shader.name);
            report["materials"] = JObject.FromObject(new { uniqueSceneAndGpu = unique.Count, gpuMaterialBindings = gpuSet.Length, terrain = terrain.materialTemplate ? terrain.materialTemplate.name : null });
        }

        static void ValidateCamera(Camera cam, JToken reference, Terrain terrain)
        {
            if (cam.name == North)
            {
                var origin = terrain.GetPosition();
                var size = terrain.terrainData.size;
                var sw = cam.WorldToViewportPoint(origin);
                var ne = cam.WorldToViewportPoint(origin + size);
                Require(cam.orthographic && Vector3.Dot(cam.transform.up, Vector3.forward) > .9999f && Vector3.Dot(cam.transform.right, Vector3.right) > .9999f &&
                        sw.z > 0 && ne.z > 0 && sw.x >= 0 && sw.y >= 0 && ne.x <= 1 && ne.y <= 1 && sw.x < ne.x && sw.y < ne.y,
                        "Orthographic photo must fit the complete survey; north up, east right.");
                return;
            }
            var src = Named(reference["cameras"], cam.name);
            Require(Vector3.Distance(cam.transform.position, Column(src, 3)) < .01f && Quaternion.Angle(cam.transform.rotation, Pose(src)) < .1f,
                "Camera differs from reference pose: " + cam.name);
            var shift = Pair(src["shift"]);
            // Independently project the optical axis and a point one sensor-half-width right at a known depth.
            var principal = cam.WorldToViewportPoint(cam.transform.TransformPoint(Vector3.forward * 10));
            var edge = cam.WorldToViewportPoint(cam.transform.TransformPoint(new Vector3(5 * (float)src["sensor_mm"][0] / (float)src["lens_mm"], 0, 10)));
            Require(Mathf.Abs(principal.x - (.5f - shift.x)) < .001f && Mathf.Abs(principal.y - (.5f - Aspect * shift.y)) < .001f &&
                    Mathf.Abs(edge.x - principal.x - .5f) < .001f, "Physical gate/shift/FOV mismatch: " + cam.name + " principal=" + principal);
        }

        static void Save(string path, byte[] data)
        {
            var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(tmp, data);
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        static void Photograph(Camera cam, string dir, JToken reference, Terrain terrain, BirchfoldFoliageRenderer gpu, JArray photos, List<string> errors, MeshRenderer ridge = null)
        {
            var previous = RenderTexture.active;
            var originalTarget = cam.targetTexture;
            var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = target;
                if (reference != null) ValidateCamera(cam, reference, terrain);
                var request = new RenderPipeline.StandardRequest { destination = target };
                Require(RenderPipeline.SupportsRenderRequest(cam, request), "Active URP cannot submit camera render requests.");
                void Render()
                {
                    RenderPipeline.SubmitRenderRequest(cam, request);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    pixels.Apply(false, false);
                }
                Render();
                double sum = 0, sum2 = 0;
                int pink = 0;
                var rgb = pixels.GetPixels32();
                foreach (var p in rgb)
                {
                    double y = (.2126 * p.r + .7152 * p.g + .0722 * p.b) / 255;
                    sum += y; sum2 += y * y;
                    int rb = Math.Min(p.r, p.b);
                    if (rb >= 175 && p.g * 2.5 < rb && Math.Abs(p.r - p.b) <= 55) pink++;
                }
                int count = Width * Height;
                var stdev = Math.Sqrt(Math.Max(0, sum2 / count - Math.Pow(sum / count, 2)));
                var png = pixels.EncodeToPNG();
                var name = cam.name + ".png";
                Require(png != null && png.Length > 64, "Empty PNG: " + name);
                Save(Path.Combine(dir, name), png);
                var p0 = cam.transform.position; var fwd = cam.transform.forward;
                var photo = JObject.FromObject(new { file = name, width = Width, height = Height, bytes = png.Length, lumaStdDev = stdev,
                    eye = new[]{p0.x,p0.y,p0.z}, forward = new[]{fwd.x,fwd.y,fwd.z}, farClipM = cam.farClipPlane, clearFlags = cam.clearFlags.ToString(),
                    errorMagentaPixels = pink, gpuInstancesSubmitted = gpu.LastSubmittedCount, grassFernSubmitted = gpu.LastGrassFernSubmittedCount, instancedDraws = gpu.LastDrawCallCount });
                photos.Add(photo);
                bool cutaway = cam.name == BirchfoldVistaViews.Cutaway;
                if (!cutaway && (gpu.LastGrassFernSubmittedCount <= 0 || gpu.LastGrassFernSubmittedCount > Math.Min(gpu.LastSubmittedCount,gpu.EffectiveGrassFernCount) || gpu.LastDrawCallCount <= 0)) errors.Add("Invalid instanced vegetation counts: " + name);
                if (stdev < .015 || pink != 0) errors.Add($"{name}: luminance SD={stdev:F4}, error-magenta pixels={pink}");
                if (gpu.LastCameraId != cam.GetInstanceID() || (!cutaway && gpu.LastSubmittedCount <= 0)) errors.Add("No verified GPU foliage submission for " + name);
                if (cutaway)
                {
                    int white = 0, dark = 0, samples = 0;
                    for (int y = Height/3; y < 2*Height/3; y++) for (int x = Width/3; x < 2*Width/3; x++)
                    {
                        var p = rgb[y*Width+x]; samples++;
                        if (Math.Min(p.r,Math.Min(p.g,p.b)) >= 248) white++;
                        if (Math.Max(p.r,Math.Max(p.g,p.b)) < 18) dark++;
                    }
                    photo["clippedWhiteInteriorFraction"] = (double)white/samples; photo["crushedInteriorFraction"] = (double)dark/samples;
                    if (white > samples*.08 || dark > samples*.65) errors.Add("Interior center is blown out or unreadably dark: " + name);
                }
                if (ridge)
                {
                    // Prove that geometry above the true horizon affected the saved pixels, not just the frustum bounds.
                    bool previousOff = ridge.forceRenderingOff;
                    try { ridge.forceRenderingOff = true; Render(); }
                    finally { ridge.forceRenderingOff = previousOff; }
                    var without = pixels.GetPixels32(); int changed = 0;
                    int horizon = Mathf.Clamp(Mathf.CeilToInt(Height*cam.WorldToViewportPoint(p0 + Vector3.ProjectOnPlane(fwd,Vector3.up)*1000).y), 0, Height);
                    for (int i = horizon*Width; i < count; i++)
                    {
                        var a = rgb[i]; var b = without[i];
                        if (Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b))) >= 3) changed++;
                    }
                    photo["visibleRidgePixelsAboveHorizon"] = changed;
                    if (changed < Width) errors.Add("No visible distant mountain band above the horizon: " + name);
                }
            }
            finally
            {
                cam.targetTexture = originalTarget;
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        [MenuItem("Birchfold/2. Capture Verification Views")]
        public static void Capture()
        {
            var scene = SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && scene.path == BirchfoldWorldImporter.ScenePath && SceneManager.sceneCount == 1 &&
                    PrefabStageUtility.GetCurrentPrefabStage() == null, "Open only the built Birchfold scene in Edit Mode to capture it; no other scenes were changed.");
            var dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "VerificationRenders");
            Directory.CreateDirectory(dir);
            var errors = new List<string>();
            var photos = new JArray();
            var report = new JObject { ["status"] = "RUNNING", ["utc"] = DateTime.UtcNow.ToString("o"), ["scene"] = scene.path, ["views"] = photos };
            void SaveReport() => Save(Path.Combine(dir, "verification_report.json"), Encoding.UTF8.GetBytes(report.ToString()));
            SaveReport();
            try
            {
                Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset, "Active quality does not use URP.");
                var root = scene.GetRootGameObjects().Single(o => o.name == "Birchfold_Generated").transform;
                var rig = root.Find("05_Lighting");
                var gpu = root.GetComponentsInChildren<BirchfoldFoliageRenderer>(true).Single();
                var cams = rig.GetComponentsInChildren<Camera>(true);
                Require(cams.Length == 4 && cams.Count(c => c.isActiveAndEnabled) == 1 && cams.Single(c => c.isActiveAndEnabled).CompareTag("MainCamera") &&
                        cams.Single(c => c.isActiveAndEnabled).name == Vista, "Expected one active main vista camera and three disabled verification cameras.");
                var vol = rig.GetComponentsInChildren<Volume>().Single();
                Require(vol.isGlobal && vol.sharedProfile && vol.sharedProfile.TryGet<Tonemapping>(out var tm) && tm.mode.value == TonemappingMode.ACES &&
                        vol.sharedProfile.TryGet<Bloom>(out var bloom) && bloom.IsActive() && vol.sharedProfile.TryGet<ColorAdjustments>(out var color) && color.IsActive(),
                        "Scene-local ACES/Bloom/ColorAdjustments profile missing.");
                Counts(root, gpu, report, errors);
                var reference = Data("scene_reference");
                var terrain = root.GetComponentsInChildren<Terrain>(true).Single();
                var asyncShaders = ShaderUtil.allowAsyncCompilation;
                try
                {
                    ShaderUtil.allowAsyncCompilation = false;
                    foreach (var name in Views) Photograph(cams.Single(c => c.name == name), dir, reference, terrain, gpu, photos, errors);
                    var world = root.GetComponent<BirchfoldGeneratedWorld>();
                    if (world.seamlessInteriorsInstalled) BirchfoldVistaViews.Capture(world, terrain, cams.Single(c => c.name == Vista), report,
                        (cam,ridge) => Photograph(cam, dir, null, terrain, gpu, photos, errors, ridge));
                }
                finally { ShaderUtil.allowAsyncCompilation = asyncShaders; }
                // A batch editor creates its first URP instance on the first real camera request.
                Materials(root, gpu, report, errors);
            }
            catch (Exception ex) { errors.Add(ex.ToString()); }
            report["status"] = errors.Count == 0 ? "PASS" : "FAIL";
            report["errors"] = JArray.FromObject(errors);
            SaveReport();
            Require(errors.Count == 0, "Birchfold verification failed; see " + dir + "\n" + string.Join("\n", errors.Take(12)));
            Debug.Log("Birchfold verification PASS: " + dir + "\n" + report["counts"]);
        }
    }
}
