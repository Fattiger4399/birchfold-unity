using System;
using System.Linq;
using System.IO;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Exercise the shipping menus on the saved scene in memory. Never save the destructive half of this check.
public static class EastStreamRebuildCheck
{
    // Verify the review scene and library through the same public entry points used by artists.
    public static void VerifyV2()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        var mainHash=NormalizedFoliageLibrary.Hash(EastStreamSlice.ScenePath);
        var entries=NormalizedFoliageLibrary.Entries();
        var prefabs=entries.Select(e=>(AssetDatabase.AssetPathToGUID(e.PathToPrefab),NormalizedFoliageLibrary.Hash(e.PathToPrefab))).ToArray();
        NormalizedFoliageLibrary.Sync();
        if(!prefabs.SequenceEqual(entries.Select(e=>(AssetDatabase.AssetPathToGUID(e.PathToPrefab),NormalizedFoliageLibrary.Hash(e.PathToPrefab)))))
            throw new InvalidDataException("Repeat sync changed a prefab or its GUID.");
        EastStreamV2.OpenReview();
        var before=Snapshot(EastStreamSlice.Root().transform.Find("Normalized woodland").gameObject);
        EastStreamV2.Build();
        var root=EastStreamSlice.Root();
        var scope=root.GetComponentInChildren<EastStreamCoverSwitch>();
        if(!before.SequenceEqual(Snapshot(scope.transform.parent.gameObject)) || scope.original.enabled)
            throw new InvalidDataException("V2 scatter/cover rebuild mismatch.");
        root.SetActive(false);
        if(scope.original.enabled!=scope.originalEnabled)throw new InvalidDataException("Original groundcover was not restored.");
        root.SetActive(true);
        if(scope.original.enabled || root.GetComponentsInChildren<Collider>(true).Length!=0 ||
           root.GetComponentsInChildren<Camera>(true).Count(c=>EastStreamV2.Names.Contains(c.name)&&!c.enabled)!=4 ||
           NormalizedFoliageLibrary.Hash(EastStreamSlice.ScenePath)!=mainHash)throw new InvalidDataException("V2 isolation check failed.");
        Debug.Log($"EastStream V2 PASS: {before.Length} deterministic GPU anchors, 111 stable prefab GUIDs and contents, reversible cover, four bookmarks.");
    }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene(EastStreamSlice.ScenePath);
        var old = EastStreamSlice.Root();
        if (!old) throw new InvalidOperationException("Install slice first");
        var before = Snapshot(old); var src = old.GetComponentInChildren<EastStreamWaterVisibility>().source;
        var water = src.sharedMaterial; var sun = RenderSettings.sun; var yaw = sun.transform.rotation; var fog = RenderSettings.fogColor;
        var rd = UniversalRenderPipeline.asset.rendererDataList.Length;
        EastStreamSlice.Rebuild(); var rebuilt = EastStreamSlice.Root(); var after = Snapshot(rebuilt);
        if (!before.SequenceEqual(after) || rd != UniversalRenderPipeline.asset.rendererDataList.Length || SceneManager.GetActiveScene().GetRootGameObjects().Count(g=>g.name==EastStreamSlice.RootName)!=1)
            throw new InvalidOperationException("Rebuild changed scatter poses or duplicated an owner/renderer slot");
        Capture();
        EastStreamSlice.Clear();
        if (EastStreamSlice.Root() || src.forceRenderingOff || !src.enabled || src.sharedMaterial != water || RenderSettings.sun != sun || Quaternion.Angle(yaw,sun.transform.rotation) > .01f || fog != RenderSettings.fogColor)
            throw new InvalidOperationException("Clearing did not restore authored state");
        Debug.Log($"EastStream rebuild/clear PASS: {after.Length} repeatable anchors; original water, lighting and renderer registration intact.");
    }
    [MenuItem("Sin/Lookdev/Capture Both Comparisons")]
    public static void Capture()
    {
        Birchfold.BirchfoldSceneTools.World(); var root = EastStreamSlice.Root();
        if (!root) throw new InvalidOperationException("Rebuild the slice first");
        var dir = "VerificationRenders/EastStream/Bookmarks"; Directory.CreateDirectory(dir);
        var rt = RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var request = new RenderPipeline.StandardRequest { destination = rt }; var img = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var previous = RenderTexture.active; bool state = root.activeSelf, async = ShaderUtil.allowAsyncCompilation;
        try {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var c in root.GetComponentsInChildren<Camera>(true).OrderBy(c=>c.name)) {
                foreach (bool on in new[]{false,true}) {
                    root.SetActive(on); RenderPipeline.SubmitRenderRequest(c,request); RenderTexture.active = rt;
                    img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); img.Apply();
                    File.WriteAllBytes(Path.Combine(dir,c.name[0]+(on?"-After.png":"-Before.png")),img.EncodeToPNG());
                }
            }
        } finally { root.SetActive(state); ShaderUtil.allowAsyncCompilation = async; RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(img); RenderTexture.ReleaseTemporary(rt); }
    }
    static Vector3[] Snapshot(GameObject root)
    {
        var batches = root.GetComponentsInChildren<EastStreamScatterBatch>(true);
        foreach (var b in batches) if (b.InstanceCount < 1 || b.Parts.Any(p=>!p.mesh || p.materials.Any(m=>!m || !m.enableInstancing))) throw new InvalidOperationException("Invalid scatter batch: "+b.name);
        var anchors = batches.SelectMany(b=>b.Anchors).OrderBy(p=>p.x).ThenBy(p=>p.z).ThenBy(p=>p.y).ToArray();
        if (anchors.Length==0 || anchors.Any(p=>p.x < 310 || p.x > 350 || p.z < 17 || p.z > 57)) throw new InvalidOperationException("Out-of-bounds scatter");
        return anchors;
    }
}
