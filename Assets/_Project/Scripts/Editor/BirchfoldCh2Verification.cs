using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Birchfold
{
    public static partial class BirchfoldCh2World
    {
        static string Hash(byte[] bytes)
        {
            using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
        // A clean editor process can inspect the saved deliverable without regenerating any native assets.
        public static void VerifySavedScene()
        {
            Check(Application.isBatchMode,"Use the build menu in an interactive editor.");
            manifest=Read("ch2_unity_manifest.json");terrainMeta=Read((string)manifest["terrain"]);
            palette.Clear();models.Clear();
            foreach(var p in (JObject)manifest["materials"])
                palette.Add(p.Key,AssetDatabase.LoadAssetAtPath<Material>(PaletteArt+"/Materials/"+SafeName(p.Key)+".mat"));
            foreach(var p in (JObject)manifest["assets"])
                models.Add(p.Key,AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefab(p.Key)));
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            Verify(scene);
        }
        static void Verify(Scene scene)
        {
            Directory.CreateDirectory(Output);
            var report=new JObject{["work_order"]="WO-014-HF",["status"]="RUNNING",["scene"]=scene.path,
                ["unity"]=Application.unityVersion,["gpu"]=SystemInfo.graphicsDeviceName,["graphics_api"]=SystemInfo.graphicsDeviceType.ToString(),
                ["utc"]=DateTime.UtcNow.ToString("o"),["manifest_sha256"]=Hash(File.ReadAllBytes(Art+"/ch2_unity_manifest.json"))};
            string reportPath=Path.Combine(Output,"verification_report.json");
            try
            {
                Check(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,"Active renderer must be URP");
                report["urp"]=UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UniversalRenderPipelineAsset).Assembly).version;
                var world=scene.GetRootGameObjects().Single(o=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(o)==AssemblyPath).transform;
                var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
                land=world.GetComponentInChildren<Terrain>();
                var collider=land.GetComponent<TerrainCollider>();Physics.SyncTransforms();
                float RayHeight(Vector3 position)
                {
                    var ray=new Ray(new Vector3(position.x,500,position.z),Vector3.down);
                    Check(collider.Raycast(ray,out var hit,600),"No terrain under "+position); return hit.point.y;
                }
                int missing=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                report["missing_scripts"]=missing;Check(missing==0,"Missing script in saved scene");
                var heights=land.terrainData.GetHeights(0,0,1025,1025);
                float low=1,high=0,maxRaw=0;var raw=File.ReadAllBytes(Art+"/terrain/"+terrainMeta["heightmap"]);
                for(int z=0,k=0;z<1025;z++)for(int x=0;x<1025;x++,k+=2)
                {
                    float actual=heights[z,x];low=Mathf.Min(low,actual);high=Mathf.Max(high,actual);
                    maxRaw=Mathf.Max(maxRaw,185*Mathf.Abs(actual-(raw[k]+256*raw[k+1])/65535f));
                }
                report["terrain"]=new JObject{["size_xyz_m"]=new JArray(land.terrainData.size.x,land.terrainData.size.y,land.terrainData.size.z),
                    ["resolution"]=land.terrainData.heightmapResolution,["minimum_m"]=10+low*185,["maximum_m"]=10+high*185,
                    ["raw_max_error_m"]=maxRaw,["splat_layers"]=land.terrainData.alphamapLayers};
                Check(land.transform.position==V(terrainMeta["terrain_origin"]) && land.terrainData.size==V(terrainMeta["terrain_size"]) &&
                    high-low>.9999f && maxRaw<.007f && land.terrainData.alphamapLayers==6,"Terrain round trip failed");
                var contacts=new JArray(); float error=0;
                foreach(var set in new[]{("Buildings","buildings",44),("Broken Bridge","bridge_parts",4),("Cable Terminals","cable_terminals",2)})
                {
                    var parent=world.Find(set.Item1); Check(parent.childCount==set.Item3,set.Item1+" count");
                    foreach(var row in manifest[set.Item2])
                    {
                        var t=parent.Find((string)row["id"]);
                        Check(t && Vector3.Distance(t.position,V(row["position"]))<.001f && Quaternion.Angle(t.rotation,Q(row["rotation_xyzw"]))<.07f
                            && Vector3.Distance(t.localScale,V(row["scale"]))<.001f,set.Item1+" transform "+row["id"]);
                        if(set.Item2!="buildings")continue;
                        float ground=RayHeight(t.position),delta=t.position.y+(float)row["embed_m"]-ground;
                        contacts.Add(new JObject{["id"]=t.name,["terrain_y_m"]=ground,["embed_adjusted_error_m"]=delta});
                        error=Mathf.Max(error,Mathf.Abs(delta));
                    }
                }
                report["buildings"]=contacts;report["maximum_contact_error_m"]=error; Check(error<.01f,"Terrain contact error "+error);
                var bridge=world.Find("Broken Bridge");var west=bridge.Find("ch2_bridge_west");var east=bridge.Find("ch2_bridge_east");
                // Estimate the travelled deck from the largest upward-facing horizontal surface area at one elevation.
                float DeckY(Transform part)
                {
                    var f=part.GetComponentInChildren<MeshFilter>();var mesh=f.sharedMesh;var verts=mesh.vertices;var tris=mesh.triangles;
                    var areas=new Dictionary<int,float>();
                    for(int i=0;i<tris.Length;i+=3)
                    {
                        Vector3 a=f.transform.TransformPoint(verts[tris[i]]),b=f.transform.TransformPoint(verts[tris[i+1]]),c=f.transform.TransformPoint(verts[tris[i+2]]);
                        var cross=Vector3.Cross(b-a,c-a);if(cross.y<.002f || cross.normalized.y<.97f)continue;
                        int bin=Mathf.RoundToInt((a.y+b.y+c.y)/3*10);
                        areas.TryGetValue(bin,out float area);areas[bin]=area+cross.y*.5f;
                    }
                    return areas.OrderByDescending(k=>k.Value).First().Key/10f;
                }
                float pit=RayHeight((west.position+east.position)*.5f), westDeck=DeckY(west),eastDeck=DeckY(east);
                report["bridge"]=new JObject{["parts"]=bridge.childCount,["midspan_ground_y_m"]=pit,["west_deck_y_m"]=westDeck,["east_deck_y_m"]=eastDeck,
                    ["west_deck_above_midspan_m"]=westDeck-pit,["east_deck_above_midspan_m"]=eastDeck-pit};
                Check(Mathf.Abs(westDeck-pit-45)<.55f && Mathf.Abs(eastDeck-pit-45)<.55f,"Bridge clearance "+report["bridge"]);
                var strands=new JArray();
                foreach(var row in manifest["cables"])
                {
                    var line=world.Find("Haulage/"+row["id"]);Check(line.childCount==2,"Double cable missing");int idx=0;
                    foreach(var src in row["strands"])
                    {
                        var pts=src["points"].Select(V).ToArray();var t=line.GetChild(idx++);var vv=t.GetComponent<MeshFilter>().sharedMesh.vertices;
                        float max=0,rad=0;Check(vv.Length==8*pts.Length && pts.Length==97,"Cable ring count");
                        for(int k=0;k<pts.Length;k++)
                        {
                            Vector3 center=Vector3.zero;
                            for(int j=0;j<8;j++){var p=t.TransformPoint(vv[k*8+j]);center+=p;rad=Mathf.Max(rad,Mathf.Abs(Vector3.Distance(p,pts[k])-(float)src["radius_m"]));}
                            max=Mathf.Max(max,Vector3.Distance(center/8,pts[k]));
                        }
                        Check(max<.001f && rad<.001f,"Strand does not follow handoff: "+t.name);
                        strands.Add(new JObject{["strand"]=t.name,["samples"]=pts.Length,["max_center_error_m"]=max,["max_radius_error_m"]=rad});
                    }
                }
                report["cable_strands"]=strands;
                var lamps=world.Find("Memorial Lights");Check(lamps.childCount==13,"North pit light count");
                foreach(var row in manifest["memorial_lights"]){var t=lamps.Find((string)row["id"]);Check(t && t.GetComponent<Light>().type==LightType.Point
                    && Vector3.Distance(t.position,V(row["position"]))<.001f,"Memorial light "+row["id"]);}
                var counts=new JObject{["buildings"]=contacts.Count,["model_prefabs"]=models.Count,["memorial_point_lights"]=lamps.childCount};
                foreach(var set in new[]{("pois","site_id",18),("interior_anchors","id",6),("monster_zones","zone_id",10),("resource_zones","zone_id",12)})
                {
                    var parent=world.Find(set.Item1);Check(parent.childCount==set.Item3,"Zone count "+set.Item1);
                    foreach(var r in manifest[set.Item1])Check(parent.Find((string)r[set.Item2]),"Zone ID "+r[set.Item2]);
                    counts[set.Item1]=parent.childCount;
                }
                var gpu=world.GetComponentInChildren<BirchfoldFoliageRenderer>();
                bool castShadows=new SerializedObject(gpu).FindProperty("castShadows").boolValue;
                report["winter_ecology_cast_shadows"]=castShadows;
                Check(!castShadows,"Winter Ecology is casting shadows");
                var points=world.GetComponentsInChildren<Light>(true).Where(l=>l.type==LightType.Point).ToArray();
                report["point_lights"]=points.Length;
                report["shadowed_point_lights"]=points.Count(l=>l.shadows!=LightShadows.None);
                Check(points.All(l=>l.shadows==LightShadows.None),"Point light is casting shadows");
                foreach(var p in new[]{("ch2_snow_pine",3252),("ch2_charred_pine",419),("ch2_canyon_rock",15830)})
                {counts[p.Item1]=gpu.CountFor(p.Item1);Check(gpu.CountFor(p.Item1)==p.Item2,p.Item1);}
                report["counts"]=counts;
                string HierarchyRow(Transform t)
                {
                    var names=new Stack<string>();for(var p=t;p;p=p.parent)names.Push(p.name);
                    var types=t.GetComponents<Component>().Select(c=>c.GetType().FullName);
                    return string.Join("/",names)+" | "+string.Join(",",types);
                }
                report["hierarchy_sha256"]=Hash(System.Text.Encoding.UTF8.GetBytes(string.Join("\n",all.Select(HierarchyRow).OrderBy(s=>s,StringComparer.Ordinal))));
                report["scene_transforms"]=all.Length;
                report["scatter_sha256"]=Hash(File.ReadAllBytes(Art+"/Scatter/BlackanvilEcology.bytes"));
                var volume=world.GetComponentInChildren<Volume>();
                Check(volume.sharedProfile.TryGet<Bloom>(out var bloom) && volume.isGlobal && bloom.IsActive() &&
                    RenderSettings.fog && RenderSettings.fogMode==FogMode.Exponential,"Scene atmosphere");
                report["bloom_intensity"]=bloom.intensity.value;report["exponential_fog_density"]=RenderSettings.fogDensity;
                report["bloom_threshold"]=bloom.threshold.value;report["bloom_scatter"]=bloom.scatter.value;report["bloom_clamp"]=bloom.clamp.value;
                Check(bloom.threshold.overrideState && bloom.intensity.overrideState && bloom.scatter.overrideState && bloom.clamp.overrideState &&
                    bloom.threshold.value==1.25f && bloom.intensity.value==.22f && bloom.scatter.value==.46f && bloom.clamp.value==4f,"Bloom settings drifted");
                var views=new JArray();report["views"]=views;
                var staticViews=new JArray();report["static_views"]=staticViews;
                bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
                try
                {
                    var systems=world.GetComponentsInChildren<ParticleSystem>();
                    int expectedPlumes=manifest["buildings"].Sum(b=>(string)b["prefab_key"] switch
                    {
                        "ch2_hydro_foundry"=>1, "ch2_main_furnace"=>2, _=>0
                    })+manifest["cameras"].Count(c=>(string)c["projection"]!="ORTHO");
                    Check(systems.Length==expectedPlumes && systems.All(ps=>ps.GetComponent<ParticleSystemRenderer>()),
                        $"Expected {expectedPlumes} particle systems with renderers, found {systems.Length}. Check the built-in Particle System module.");
                    foreach(var ps in systems)ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    var cameras=new List<Camera>();
                    foreach(var row in manifest["cameras"])
                    {
                        var cam=world.Find("Survey Cameras/"+row["id"]).GetComponent<Camera>();
                        Check(Vector3.Distance(cam.transform.position,V(row["position"]))<.001f && Quaternion.Angle(cam.transform.rotation,Q(row["rotation_xyzw"]))<.07f
                            && Mathf.Abs((cam.orthographic?cam.orthographicSize:cam.fieldOfView)-(float)row[cam.orthographic?"orthographic_size_m":"vertical_fov_deg"])<.001f
                            && Mathf.Approximately(cam.nearClipPlane,(float)row["near_m"]) && Mathf.Approximately(cam.farClipPlane,(float)row["far_m"]),
                            "Capture camera drift: "+cam.name);
                        cameras.Add(cam);
                        staticViews.Add(Photo(cam,gpu,false));
                    }
                    var liveParticles=new JObject();
                    foreach(var ps in systems)
                    {
                        ps.Simulate(5f,true,true);
                        liveParticles[ps.name]=ps.particleCount;
                        Check(ps.particleCount>0,"Empty simulated plume: "+ps.name);
                    }
                    report["particle_simulation_seconds"]=5;
                    report["live_particles"]=liveParticles;
                    foreach(var cam in cameras)views.Add(Photo(cam,gpu,true));
                }
                finally {ShaderUtil.allowAsyncCompilation=async;}
                var mats=all.SelectMany(t=>t.GetComponents<Renderer>()).SelectMany(r=>r.sharedMaterials).Concat(gpu.Materials)
                    .Concat(palette.Values).Append(land.materialTemplate).Append(RenderSettings.skybox).Distinct().ToArray();
                var bad=mats.Where(m=>!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("ErrorShader")).ToArray();
                report["materials_checked"]=mats.Length;report["invalid_materials"]=bad.Length;
                Check(bad.Length==0,"Invalid materials "+string.Join(", ",bad.Select(m=>m?m.name:"NULL")));
                Check(views.Count==6 && models.Count==21,"Incomplete delivery");
                // Edit Mode can simulate freshly built components that Unity strips on entering Play Mode.
                bool particleModule=UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                    .Any(package=>package.name=="com.unity.modules.particlesystem");
                report["particle_module_registered"]=particleModule;
                Check(particleModule,"Play Mode requires the built-in Particle System module (com.unity.modules.particlesystem).");
                report["status"]="PASS";
            }
            catch(Exception ex){report["status"]="FAIL";report["error"]=ex.ToString();throw;}
            finally{File.WriteAllText(reportPath,report.ToString());}
        }
        static JObject Photo(Camera cam,BirchfoldFoliageRenderer gpu,bool saveImage)
        {
            const int w=1920,h=1080; var previous=RenderTexture.active;var original=cam.targetTexture;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);bool fog=RenderSettings.fog;
            try
            {
                // The survey plate looks vertically through 1.2 km of air. Remove atmospheric extinction for this map exposure.
                if(cam.orthographic)RenderSettings.fog=false;
                cam.targetTexture=rt; var request=new RenderPipeline.StandardRequest{destination=rt};
                Check(RenderPipeline.SupportsRenderRequest(cam,request),"URP lost render requests");
                RenderPipeline.SubmitRenderRequest(cam,request);RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0,false);tex.Apply(false);
                var rgb=tex.GetPixels32(); double sum=0,sq=0;int pink=0,white=0;
                foreach(var c in rgb){double y=(.2126*c.r+.7152*c.g+.0722*c.b)/255;sum+=y;sq+=y*y;
                    if(c.r>=250 && c.g>=250 && c.b>=250)white++;
                    int rb=Math.Min(c.r,c.b);if(rb>=175&&c.g*2.5<rb&&Math.Abs(c.r-c.b)<=55)pink++;}
                double mean=sum/rgb.Length,sd=Math.Sqrt(Math.Max(0,sq/rgb.Length-mean*mean));
                double whiteFraction=(double)white/rgb.Length;
                Check(whiteFraction<.015,cam.name+" overexposed white fraction: "+whiteFraction);
                Check(pink==0 && sd>.035 && mean>.04 && mean<.94,cam.name+" exposure or magenta pixels: "+mean+" / "+sd+" / "+pink);
                Check(gpu.LastCameraId==cam.GetInstanceID() && gpu.LastSubmittedCount>0,cam.name+" missing GPU ecology");
                var result=new JObject{["camera"]=cam.name,["width"]=w,["height"]=h,["white_pixels"]=white,["white_fraction"]=whiteFraction,["luminance_mean"]=mean,
                    ["luminance_sd"]=sd,["error_magenta_pixels"]=pink,["submitted_ecology_instances"]=gpu.LastSubmittedCount,["fog_during_capture"]=RenderSettings.fog};
                if(saveImage)
                {
                    var bytes=tex.EncodeToPNG();string filename=cam.name+".png";
                    File.WriteAllBytes(Path.Combine(Output,filename),bytes);
                    result["file"]=filename;result["sha256"]=Hash(bytes);
                }
                return result;
            }
            finally {RenderSettings.fog=fog;cam.targetTexture=original;RenderTexture.active=previous;Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);}
        }
    }
}
