using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class EastStreamV2Capture
{
    const string Pending="EastStream.V2.capture", Batch="EastStream.V2.batch", Result="EastStream.V2.result";
    const string Output="VerificationRenders/EastStream_V2";
    const string Staging="Library/EastStreamV2Capture";
    const int Warmup=32, Samples=60;
    static Camera[] views;
    static int view, frame, previousFrame, vsync, fps;
    static double previousTime;
    static readonly List<double> times=new();
    static readonly List<long> draws=new(), batches=new();
    static readonly List<object> results=new();
    static ProfilerRecorder drawCounter, batchCounter;
    static RenderTexture target;
    static double deadline;
    static EastStreamV2Capture() {
        EditorApplication.playModeStateChanged+=State;
        if(SessionState.GetBool(Pending,false))EditorApplication.delayCall+=Resume;
    }
    static void Resume() {
        if(EditorApplication.isPlaying && !EditorApplication.isCompiling)StartSampling();
    }
    [MenuItem("Sin/Lookdev/3. Capture Four V2 Views")]
    public static void Capture() {
        EastStreamV2.OpenReview();
        if(!EastStreamSlice.Root().transform.Find("Normalized woodland"))throw new InvalidOperationException("Build V2 first.");
        var entries=NormalizedFoliageLibrary.Entries();
        foreach(var e in entries)NormalizedFoliageLibrary.Validate(e,EastStreamScatterAssets.Require<GameObject>(e.PathToPrefab));
        SessionState.SetBool(Pending,true);SessionState.SetBool(Batch,Application.isBatchMode);SessionState.SetInt(Result,1);
        EditorApplication.EnterPlaymode();
    }
    static void State(PlayModeStateChange state) {
        if(!SessionState.GetBool(Pending,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=StartSampling;
        if(state==PlayModeStateChange.ExitingPlayMode)Release();
        if(state==PlayModeStateChange.EnteredEditMode) {
            SessionState.EraseBool(Pending);
            if(SessionState.GetBool(Batch,false))EditorApplication.delayCall+=()=>EditorApplication.Exit(SessionState.GetInt(Result,1));
        }
    }
    static void StartSampling() {
        if(target || !Application.isPlaying || !SessionState.GetBool(Pending,false))return;
        try {
            if(SceneManager.GetActiveScene().path!=EastStreamV2.ScenePath) throw new InvalidOperationException("Unexpected capture scene.");
            var root=EastStreamSlice.Root();root.SetActive(true);
            views=EastStreamV2.Names.Select(n=>root.GetComponentsInChildren<Camera>(true).Single(c=>c.name==n)).ToArray();
            foreach(var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))cam.enabled=false;
            vsync=QualitySettings.vSyncCount; fps=Application.targetFrameRate;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);target.Create();
            drawCounter=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            batchCounter=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
            if(!drawCounter.Valid||!batchCounter.Valid)throw new InvalidOperationException("Render counters unavailable.");
            Directory.CreateDirectory(Output);Directory.CreateDirectory(Staging);results.Clear(); view=0; SelectView();
            EditorApplication.update+=Tick;
        } catch(Exception ex){Fail(ex);}
    }
    static void SelectView() {
        var cam=views[view];cam.targetTexture=target;cam.enabled=true;
        frame=0;previousFrame=-1;times.Clear();draws.Clear();batches.Clear(); deadline=EditorApplication.timeSinceStartup+150;
    }
    static void Tick() {
        try {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("No live frames for "+views[view].name);
            if(Time.frameCount==previousFrame)return;
            previousFrame=Time.frameCount;double now=Time.realtimeSinceStartupAsDouble;frame++;
            if(frame>Warmup){times.Add(1000*(now-previousTime));draws.Add(drawCounter.LastValue);batches.Add(batchCounter.LastValue);}
            previousTime=now;
            if(frame<Warmup+Samples)return;
            draws.Sort();batches.Sort();times.Sort();
            if(draws[Samples/2]<=0||batches[Samples/2]<=0)throw new InvalidOperationException("Empty frame counters.");
            var cam=views[view];var old=RenderTexture.active;var img=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try {
                RenderTexture.active=target;img.ReadPixels(new Rect(0,0,1920,1080),0,0);img.Apply();
                var rgb=img.GetRawTextureData<byte>(); int pink=0;
                for(int i=0;i<rgb.Length;i+=3) if(rgb[i]>185&&rgb[i+1]<36&&rgb[i+2]>155)pink++;
                if(pink>0)throw new InvalidDataException(cam.name+" magenta pixels: "+pink);
                File.WriteAllBytes(Path.Combine(Staging,cam.name+".png"),img.EncodeToPNG());
            } finally {RenderTexture.active=old;Object.DestroyImmediate(img);}
            results.Add(new{file=cam.name+".png",frames=Samples,magenta_pixels=0,frame_ms_median=times[Samples/2],frame_ms_p95=times[(int)Math.Ceiling(Samples*.95)-1],draw_calls_median=draws[Samples/2],batches_median=batches[Samples/2]});
            cam.enabled=false;cam.targetTexture=null;view++;
            if(view<views.Length){SelectView();return;}
            var root=EastStreamSlice.Root().transform.Find("Normalized woodland");
            var scatter=root.GetComponentsInChildren<EastStreamScatterBatch>();
            var canopy=root.GetComponentsInChildren<LODGroup>();
            var mats=scatter.SelectMany(b=>b.Parts).SelectMany(p=>p.materials)
                .Concat(root.parent.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials))
                .Append(root.parent.GetComponent<EastStreamLook>().cloudSky).Distinct().ToArray();
            if(mats.Any(m=>!m||!m.shader||m.shader.name=="Hidden/InternalErrorShader"||!m.shader.isSupported||ShaderUtil.ShaderHasError(m.shader)))throw new InvalidDataException("Slice contains invalid material.");
            var entries=NormalizedFoliageLibrary.Entries();
            var conifers=entries.Where(e=>e.category.StartsWith("01")).Select(e=>e.asset_id).ToHashSet();
            var report=new{scene=EastStreamV2.ScenePath,unity=Application.unityVersion,device=SystemInfo.graphicsDeviceName,api=SystemInfo.graphicsDeviceType.ToString(),
                capture="Unity Editor Play Mode; one active URP camera, 32 warmup + 60 sampled player frames per view; wall time between frames; whole-frame render counters",width=1920,height=1080,
                library_prefabs=entries.Length,validated_lod_groups=entries.Length,derived_lod2=entries.Count(e=>e.lod_objects.Length==2),
                validated_material_slots=entries.Sum(e=>e.slots.Count),missing_required_textures=0,invalid_materials=0,terrain_sets=root.Find("Surveyed 40m ground")?EastStreamScannedGround.Sets:Array.Empty<string>(),
                canopy=canopy.Length,tall_conifers=canopy.Count(g=>conifers.Contains(g.name)),autumn_broadleaves=canopy.Count(g=>!conifers.Contains(g.name)),
                scatter_instances=scatter.Sum(b=>b.InstanceCount),scatter_by_role=scatter.GroupBy(b=>b.Role).ToDictionary(g=>g.Key,g=>g.Sum(b=>b.InstanceCount)),views=results};
            foreach(string name in EastStreamV2.Names)File.Copy(Path.Combine(Staging,name+".png"),Path.Combine(Output,name+".png"),true);
            File.WriteAllText(Output+"/report.json",JsonConvert.SerializeObject(report,Formatting.Indented));
            SessionState.SetInt(Result,0);EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        } catch(Exception ex){Fail(ex);}
    }
    static void Fail(Exception ex) { Debug.LogException(ex);EditorApplication.update-=Tick;SessionState.SetInt(Result,1);EditorApplication.ExitPlaymode(); }
    static void Release() {
        EditorApplication.update-=Tick;
        if(target){foreach(var c in views)if(c)c.targetTexture=null;target.Release();Object.DestroyImmediate(target);target=null;}
        drawCounter.Dispose();batchCounter.Dispose();QualitySettings.vSyncCount=vsync;Application.targetFrameRate=fps;
    }
}
