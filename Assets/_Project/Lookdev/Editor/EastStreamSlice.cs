using System;
using System.IO;
using System.Linq;
using Birchfold;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class EastStreamSlice
{
    public const string ScenePath = "Assets/_Project/Scenes/Birchfold_Main.unity", RootName = "Lookdev_EastStream_Slice";
    const string Dir = "Assets/_Project/Lookdev/", Menu = "Sin/Lookdev/";
    static readonly Vector2 Center = new(330, 37);

    public static GameObject Root() => SceneManager.GetActiveScene().GetRootGameObjects().SingleOrDefault(x => x.name == RootName);
    static GameObject Child(GameObject root, string name) { var g = new GameObject(name); g.transform.SetParent(root.transform, false); return g; }
    static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }

    static VolumeProfile Grading()
    {
        string path = Dir + "Autumn Creek.asset";
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (p) return p; // Rebuilding biomes must not reset an artist's grade.
        Check(!File.Exists(path), path);
        p = ScriptableObject.CreateInstance<VolumeProfile>();
        p.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var color = p.Add<ColorAdjustments>(); color.postExposure.Override(.12f); color.contrast.Override(7); color.saturation.Override(-5);
        var bloom = p.Add<Bloom>(); bloom.threshold.Override(1.25f); bloom.intensity.Override(.19f); bloom.scatter.Override(.47f);
        var split = p.Add<SplitToning>(); split.shadows.Override(new Color(.466f,.505f,.52f)); split.highlights.Override(new Color(.535f,.509f,.477f)); split.balance.Override(-5);
        var smh = p.Add<ShadowsMidtonesHighlights>(); smh.shadows.Override(new Vector4(.99f,1,1.012f,-.015f)); smh.midtones.Override(new Vector4(1,1.003f,1,0)); smh.highlights.Override(new Vector4(1.012f,1,.99f,.008f));
        var wheels = p.Add<LiftGammaGain>(); wheels.lift.Override(new Vector4(.997f,1,1.003f,-.006f)); wheels.gamma.Override(new Vector4(1,1.003f,1,.008f)); wheels.gain.Override(new Vector4(1.007f,1,.997f,.012f));
        AssetDatabase.CreateAsset(p, path);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c,p);
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssetIfDirty(p); return p;
    }

    // An optional renderer index leaves the original/default renderer (including its battle DBuffer) alone.
    static UniversalRendererData Renderer()
    {
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        Check(AssetDatabase.GetAssetPath(urp) == "Assets/_Project/Settings/Birchfold_URP.asset" && urp.supportsCameraDepthTexture && urp.supportsCameraOpaqueTexture, "Expected village URP with depth and opaque textures");
        string source = "Assets/_Project/Settings/Birchfold_Renderer.asset", path = Dir + "EastStream Renderer.asset";
        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
        if (!rd) {
            Check(!File.Exists(path) && AssetDatabase.CopyAsset(source,path), "Cannot clone village renderer");
            rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            var ao = rd.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().Single();
            Check(AssetDatabase.GetAssetPath(ao) == path && rd.rendererFeatures.All(f => f && AssetDatabase.GetAssetPath(f) == path), "Expected isolated renderer features");
            using var settings = new SerializedObject(ao);
            settings.FindProperty("m_Settings.AfterOpaque").boolValue = true;
            settings.FindProperty("m_Settings.Radius").floatValue = .32f;
            settings.FindProperty("m_Settings.Intensity").floatValue = .72f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir + "Shaders/Sin_ValleyMist.shader")) { name = "Low valley air", enableInstancing = true };
            AssetDatabase.AddObjectToAsset(mat, rd);
            var fog = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); fog.name = "Valley height fog";
            fog.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents; fog.fetchColorBuffer = false;
            fog.requirements = ScriptableRenderPassInput.Depth; fog.passMaterial = mat;
            AssetDatabase.AddObjectToAsset(fog,rd);
            using var data = new SerializedObject(rd);
            var list = data.FindProperty("m_RendererFeatures"); var map = data.FindProperty("m_RendererFeatureMap");
            Check(list.arraySize == map.arraySize, "Invalid renderer feature map");
            Check(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(fog, out string _, out long id), "Missing height fog feature ID");
            int n = list.arraySize++; map.arraySize++; list.GetArrayElementAtIndex(n).objectReferenceValue = fog; map.GetArrayElementAtIndex(n).longValue = id;
            data.ApplyModifiedPropertiesWithoutUndo(); rd.SetDirty(); AssetDatabase.SaveAssetIfDirty(rd);
        }
        if (rd.copyDepthMode != CopyDepthMode.AfterOpaques) { rd.copyDepthMode = CopyDepthMode.AfterOpaques; EditorUtility.SetDirty(rd); AssetDatabase.SaveAssetIfDirty(rd); }
        using var pipeline = new SerializedObject(urp);
        var slots = pipeline.FindProperty("m_RendererDataList");
        Check(AssetDatabase.GetAssetPath(slots.GetArrayElementAtIndex(pipeline.FindProperty("m_DefaultRendererIndex").intValue).objectReferenceValue) == source, "Default renderer has changed; refusing registration");
        if (!urp.rendererDataList.ToArray().Contains(rd)) { slots.GetArrayElementAtIndex(slots.arraySize++).objectReferenceValue = rd; pipeline.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(urp); }
        return rd;
    }

    static Camera Bookmark(GameObject root, string name, Vector3 eye, Vector3 focus, float fov)
    {
        var cam = Child(root,name).AddComponent<Camera>(); cam.enabled = false; cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        cam.fieldOfView = fov; cam.aspect = 16f/9; cam.nearClipPlane = .15f; cam.farClipPlane = 3000; cam.clearFlags = CameraClearFlags.Skybox;
        var village = BirchfoldSceneTools.World().GetComponentInChildren<BirchfoldTacticalCamera>(true).GetComponent<Camera>();
        cam.backgroundColor = village.backgroundColor;
        var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true;
        return cam;
    }
    static void CheckOwned(GameObject root)
    {
        if (!root) return;
        var look = root.GetComponent<EastStreamLook>();
        Check(look && look.generated != null && root.GetComponentsInChildren<Transform>(true).Except(look.generated).Count() == 0, "样板有未登记的子物体；请先移出，拒绝覆盖。");
    }
    static void CaptureReflection(ReflectionProbe probe)
    {
        const string path = Dir + "EastStream Reflection.exr", label = "EastStreamProbe";
        var existing = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        bool owned = existing && (AssetDatabase.GetLabels(existing).Contains(label) || Root()?.GetComponentInChildren<ReflectionProbe>(true)?.customBakedTexture == existing);
        Check(!File.Exists(path) || owned, "Refusing to overwrite unowned cubemap: " + path);
        Check(Lightmapping.BakeReflectionProbe(probe,path), "Creek reflection capture failed");
        AssetDatabase.ImportAsset(path); probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path); Check(probe.customBakedTexture, "Missing captured HDR cubemap");
        AssetDatabase.SetLabels(probe.customBakedTexture,new[]{label});
    }
    [MenuItem(Menu + "Rebuild EastStream Slice")]
    public static void Rebuild()
    {
        var world = BirchfoldSceneTools.World(); var old = Root(); CheckOwned(old);
        var terrain = world.GetComponentInChildren<Terrain>();
        Vector3 Surface(float x,float z) { var p = new Vector3(x,0,z); p.y = terrain.GetPosition().y + terrain.SampleHeight(p); return p; }
        bool wasOn = old && old.activeSelf;
        var root = new GameObject(RootName + " (staging)"); root.SetActive(false);
        try {
            if (old) old.SetActive(false);
            var look = root.AddComponent<EastStreamLook>(); look.sun = RenderSettings.sun;
            Check(look.sun && look.sun.type == LightType.Directional, "Missing village sun"); look.sliceRenderer = Renderer();
            var volume = Child(root,"Autumn grade").AddComponent<Volume>(); volume.priority = 30; volume.isGlobal = true; volume.sharedProfile = Grading();
            if (!volume.sharedProfile.TryGet(out look.daylight)) {
                look.daylight = volume.sharedProfile.Add<EastStreamDaylight>(true); AssetDatabase.AddObjectToAsset(look.daylight,volume.sharedProfile);
                EditorUtility.SetDirty(volume.sharedProfile); AssetDatabase.SaveAssetIfDirty(volume.sharedProfile);
            }
            var probe = Child(root,"Creek canopy reflection").AddComponent<ReflectionProbe>(); probe.transform.position = Surface(341,42) + Vector3.up*2.4f;
            probe.mode = ReflectionProbeMode.Custom; probe.resolution = 512; probe.hdr = true; probe.size = new Vector3(58,28,52); probe.importance = 4; probe.clearFlags = ReflectionProbeClearFlags.Skybox; probe.farClipPlane = 1000;
            var apv = Child(root,"APV • local bake bounds").AddComponent<ProbeVolume>(); apv.mode = ProbeVolume.Mode.Local; apv.size = new Vector3(40,18,40); apv.transform.position = Surface(Center.x,Center.y)+Vector3.up*5;
            EastStreamWater.Build(root, Center); EastStreamClusterScatterTool.Build(root, Center);
            var focus = Surface(335,39)+Vector3.up; var dir = Quaternion.Euler(45,35,0)*Vector3.forward;
            Bookmark(root,"A • Tactical 45", focus + dir*(23f/dir.y), focus, 45);
            Bookmark(root,"B • Creek eye",Surface(346.8f,42.5f)+Vector3.up*1.45f,Surface(337.6f,44)+Vector3.up*.98f,56);
            look.cameras = world.GetComponentsInChildren<UniversalAdditionalCameraData>(true).Concat(root.GetComponentsInChildren<UniversalAdditionalCameraData>(true)).ToArray();
            look.originalIndices = look.cameras.Select(c => { using var data = new SerializedObject(c); return data.FindProperty("m_RendererIndex").intValue; }).ToArray();
            look.generated = root.GetComponentsInChildren<Transform>(true); root.SetActive(true);
            CaptureReflection(probe);
            if (old) Object.DestroyImmediate(old); root.name = RootName;
            EditorSceneManager.MarkSceneDirty(world.gameObject.scene); SceneView.RepaintAll();
        } catch { Object.DestroyImmediate(root); if (old) old.SetActive(wasOn); throw; }
    }
    [MenuItem(Menu + "Clear EastStream Slice")]
    public static void Clear() { BirchfoldSceneTools.World(); var root = Root(); CheckOwned(root); if (root) Undo.DestroyObjectImmediate(root); }
    [MenuItem(Menu + "Toggle EastStream Slice")]
    public static void Toggle() { var root = Root(); if (!root) return; Undo.RecordObject(root,"Toggle EastStream"); root.SetActive(!root.activeSelf); SceneView.RepaintAll(); }

    // Batch entry only: never replace an interactive editor's unsaved scene.
    public static void InstallBatch()
    {
        Check(Application.isBatchMode,"Batch only"); EditorSceneManager.OpenScene(ScenePath); Rebuild();
        Check(EditorSceneManager.SaveScene(SceneManager.GetActiveScene()),"Could not save slice");
    }
}
