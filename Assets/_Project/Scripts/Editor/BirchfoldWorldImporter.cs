using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public static class BirchfoldWorldImporter
    {
        public const string Art=BirchfoldLibraryPaths.World;
        public const string ScenePath="Assets/_Project/Scenes/Birchfold_Main.unity";
        const string RootName="Birchfold_Generated";

        internal static Transform Group(string name, Transform parent) {var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        static Vector3 Read3(JToken value) {var a=value?.ToObject<float[]>();if(a==null||a.Length!=3||a.Any(x=>float.IsNaN(x)||float.IsInfinity(x)))throw new InvalidDataException("Invalid Blender world TRS: "+value);return new Vector3(a[0],a[1],a[2]);}
        static void EnsurePipeline()
        {
            if(Application.unityVersion!="6000.0.84f1")throw new NotSupportedException("需要 Unity 6000.0.84f1；当前为 "+Application.unityVersion);
            if(PlayerSettings.colorSpace!=ColorSpace.Linear)PlayerSettings.colorSpace=ColorSpace.Linear;
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)return;
            if(GraphicsSettings.currentRenderPipeline!=null)throw new InvalidOperationException("当前项目不是 URP，不会覆盖其他渲染管线。");
            const string dir="Assets/_Project/Settings";Directory.CreateDirectory(dir);AssetDatabase.Refresh();
            const string path=dir+"/Birchfold_URP.asset";var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(!pipeline){
                string rendererPath=dir+"/Birchfold_Renderer.asset";var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if(!renderer){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();renderer.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");if(!renderer.postProcessData)throw new InvalidOperationException("URP post-processing resources missing");AssetDatabase.CreateAsset(renderer,rendererPath);}
                pipeline=UniversalRenderPipelineAsset.Create(renderer);pipeline.supportsHDR=true;pipeline.shadowDistance=300;pipeline.mainLightShadowmapResolution=2048;pipeline.supportsCameraOpaqueTexture=true;pipeline.supportsCameraDepthTexture=true;
                var settings=new SerializedObject(pipeline);settings.FindProperty("m_SoftShadowsSupported").boolValue=true;settings.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(pipeline,path);
            }
            GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;AssetDatabase.SaveAssets();
        }
        static void CheckAxes()
        {
            var m=BirchfoldSpace.TRS(7,11,13,0,0,Mathf.PI/2,2,3,4);if(Vector3.Distance(m.MultiplyPoint3x4(Vector3.right),new Vector3(7,13,13))>1e-4f||Vector3.Distance(m.MultiplyVector(Vector3.forward),Vector3.left*3)>1e-4f)throw new InvalidOperationException("东/北或 XYZ 弧度换基错误");
        }
        [MenuItem("Birchfold/1. Sync Export & Build World",false,1)]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请退出 Play Mode 后重建。");
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EnsurePipeline();CheckAxes();
            try {
                EditorUtility.DisplayProgressBar("桦坡村","校验并同步移交包",.02f);BirchfoldSync.Run();
                EditorUtility.DisplayProgressBar("桦坡村","生成 PBR 材质与环境 Prefab",.18f);var prefabs=BirchfoldMaterials.Build();
                if(prefabs.Count!=41 || !prefabs.ContainsKey("Stream_Water"))throw new InvalidDataException("Expected 40 asset prefabs and Stream_Water");
                if(BirchfoldTreeUpgrader.Installed)BirchfoldTreeUpgrader.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));AssetDatabase.Refresh();
                Scene scene=SceneManager.GetSceneByPath(ScenePath);if(!scene.IsValid()||!scene.isLoaded)scene=File.Exists(ScenePath)?EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single):EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                SceneManager.SetActiveScene(scene);var old=scene.GetRootGameObjects().SingleOrDefault(g=>g.name==RootName);if(old && !old.GetComponent<BirchfoldGeneratedWorld>())throw new InvalidOperationException("同名根未标记为本工具生成，拒绝覆盖");
                var fresh=new GameObject(RootName);var state=fresh.AddComponent<BirchfoldGeneratedWorld>();bool wasActive=old&&old.activeSelf;bool replacing=false;if(old)old.SetActive(false);
                var moved=new Dictionary<Transform,Transform>();
                try {
                    var t=Group("01_Terrain",fresh.transform);var a=Group("02_Architecture",fresh.transform);var d=Group("03_Dioramas",fresh.transform);var f=Group("04_Foliage",fresh.transform);var l=Group("05_Lighting",fresh.transform);
                    EditorUtility.DisplayProgressBar("桦坡村","重建地形、水体和静态站点",.58f);var terrain=BirchfoldTerrain.Build(t,prefabs["Stream_Water"]);Place(terrain,a,d,f,prefabs,state);
                    EditorUtility.DisplayProgressBar("桦坡村","读取生态实例并建立空间分块",.75f);BirchfoldScatter.Build(f,prefabs);BirchfoldViews.Build(l);
                    state.generated=fresh.GetComponentsInChildren<Transform>(true);
                    if(old){var prior=old.GetComponent<BirchfoldGeneratedWorld>();
                        if(prior.generated.Any(x=>x && x.GetComponent<BirchfoldPolishSet>()))BirchfoldPolish.ApplyTo(state);
                        if(prior.densityDressing)BirchfoldVisualDensityUpgrader.ApplyTo(state);
                        else if(prior.GetComponentInChildren<BirchfoldFoliageRenderer>(true).GroundcoverLightingInstalled)BirchfoldTreeUpgrader.ApplySceneLighting(state);
                        if(prior.externalTreesInstalled)BirchfoldTreeReplacer.Apply(state,prior);
                        if(prior.seamlessInteriorsInstalled)BirchfoldSeamlessSetup.ApplyTo(state);
                        else if(prior.generated.Any(x=>x && x.GetComponent<BirchfoldExplorationSession>()))BirchfoldExplorationSetup.ApplyTo(state);
                    }
                    if(old){KeepUserChildren(old.GetComponent<BirchfoldGeneratedWorld>(),fresh.transform,moved);
                        if(moved.Keys.Any(t=>t.GetComponentsInChildren<Collider>().Length!=0))BirchfoldExplorationSetup.RebakeIfInstalled(state);
                    }
                    AssetDatabase.SaveAssets();
                    if(old) RebindLookdev(scene,old.transform,fresh.transform);
                    replacing=true;if(old)Object.DestroyImmediate(old);EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Could not save "+ScenePath);
                } catch {if(!replacing){foreach(var entry in moved)if(entry.Key)entry.Key.SetParent(entry.Value,true);Object.DestroyImmediate(fresh);if(old)old.SetActive(wasActive);}throw;}
                if(!Application.isBatchMode)Selection.activeObject=fresh;Debug.Log($"桦坡村重建完成：{state.buildings} 栋建筑，{state.stationObjects} 站点物件，{state.staticPlacements} 项静态布点。场景：{ScenePath}");
            } finally {EditorUtility.ClearProgressBar();}
        }
        // The Lookdev slice is a separate scene root. Its survey references must follow the replacement world.
        static void RebindLookdev(Scene scene, Transform old, Transform fresh)
        {
            T Replacement<T>(T source) where T : Component
            {
                if (!source || !source.transform.IsChildOf(old)) return source;
                var path = AnimationUtility.CalculateTransformPath(source.transform,old);
                var node = path.Length == 0 ? fresh : fresh.Find(path);
                var target = node ? node.GetComponent(source.GetType()) as T : null;
                if (!target) throw new InvalidOperationException("Missing rebuilt Lookdev binding: "+path+" ("+source.GetType().Name+")");
                return target;
            }
            var edits = new List<Action>();
            foreach (var root in scene.GetRootGameObjects().Where(go=>go.transform!=old && go.transform!=fresh))
            {
                foreach (var scope in root.GetComponentsInChildren<EastStreamWaterVisibility>(true)) {
                    var source = Replacement(scope.source);
                    edits.Add(()=>{scope.source=source; EditorUtility.SetDirty(scope);});
                }
                foreach (var look in root.GetComponentsInChildren<EastStreamLook>(true)) {
                    var sun = Replacement(look.sun);
                    var cameras = look.cameras?.Select(c=>Replacement(c)).ToArray();
                    edits.Add(()=>{look.sun=sun; look.cameras=cameras; EditorUtility.SetDirty(look);});
                }
                foreach (var cover in root.GetComponentsInChildren<EastStreamCoverSwitch>(true)) {
                    var original = Replacement(cover.original);
                    edits.Add(()=>{cover.original=original; if(original && cover.isActiveAndEnabled) original.enabled=false; EditorUtility.SetDirty(cover);});
                }
            }
            foreach (var edit in edits) edit();
        }
        static void KeepUserChildren(BirchfoldGeneratedWorld old, Transform replacement, Dictionary<Transform,Transform> moved)
        {
            if(old.generated==null||old.generated.Length==0)throw new InvalidOperationException("旧场景缺少对象所有权清单，不会覆盖。请先将其备份并重命名。");
            KeepUserChildren(old.transform,replacement,new HashSet<Transform>(old.generated),moved);
        }
        internal static void KeepUserChildren(Transform old,Transform replacement,HashSet<Transform> owned,Dictionary<Transform,Transform> moved)
        {
            var nodes=old.GetComponentsInChildren<Transform>(true);if(nodes.All(owned.Contains))return;
            var parents=new Dictionary<Transform,Transform>{{old,replacement}};
            foreach(var node in nodes){
                if(node==old || !owned.Contains(node.parent))continue;
                parents.TryGetValue(node.parent,out var parent);
                if(!owned.Contains(node)){moved?.Add(node,node.parent);node.SetParent(parent?parent:replacement,true);continue;}
                if(!parent)continue;
                int ordinal=0;foreach(Transform sibling in node.parent){if(sibling==node)break;if(owned.Contains(sibling)&&sibling.name==node.name)ordinal++;}
                foreach(Transform candidate in parent){if(candidate.name==node.name && ordinal--==0){parents[node]=candidate;break;}}
            }
        }
        static void Place(Terrain terrain,Transform architecture,Transform stations,Transform foliage,Dictionary<string,GameObject> prefabs,BirchfoldGeneratedWorld state)
        {
            var pois=new Dictionary<string,Transform>();for(int i=1;i<=6;i++){string id=i.ToString("00");pois[id]=Group("POI_"+id,stations);}
            var hand=Group("HandPlaced",foliage);var yard=Group("YardProps",foliage);var backdrop=Group("Backdrop",terrain.transform.parent);var categories=new HashSet<string>();var counts=new int[6];
            var rows=(JArray)JObject.Parse(File.ReadAllText(Art+"/data/unity_placements.json"))["placements"];var terrainCollider=terrain.GetComponent<TerrainCollider>();Physics.SyncTransforms();
            foreach(var row in rows){string category=(string)row["category"],asset=(string)row["asset"],name=(string)row["name"],id=(string)row["site_id"];if(!categories.Add(name))throw new InvalidDataException("Duplicate placement: "+name);
                Transform parent;switch(category){case "architecture":parent=architecture;state.buildings++;break;case "diorama":parent=pois[id];counts[int.Parse(id)-1]++;state.stationObjects++;break;case "props":parent=yard;break;case "foliage":parent=hand;break;case "backdrop":parent=backdrop;break;default:throw new InvalidDataException("Unknown placement category: "+category);}
                Vector3 p=Read3(row["position"]),r=Read3(row["rotation_euler_xyz"]),s=Read3(row["scale"]);p=BirchfoldSpace.BlenderToUnityPos(p.x,p.y,p.z);var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[asset],parent);go.name=name;go.transform.SetPositionAndRotation(p,BirchfoldSpace.Rotation(r.x,r.y,r.z));go.transform.localScale=BirchfoldSpace.BlenderToUnityPos(s.x,s.y,s.z);state.staticPlacements++;
                if(category!="backdrop"){
                    var ray=new Ray(new Vector3(p.x,terrain.transform.position.y+terrain.terrainData.size.y+25,p.z),Vector3.down);RaycastHit hit;
                    if(!Physics.Raycast(ray,out hit,200,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||hit.collider!=terrainCollider){if(!terrainCollider.Raycast(ray,out hit,200))throw new InvalidDataException("未命中地形: "+name);}
                    state.groundProbeHits++;float gap=Mathf.Abs(p.y-hit.point.y);if(gap>state.maxPivotToGroundMetres){state.maxPivotToGroundMetres=gap;state.worstPivot=name;}
                }
            }
            if(state.staticPlacements!=439||state.buildings!=16||!counts.SequenceEqual(new[]{35,31,32,121,85,54})||state.groundProbeHits!=438)throw new InvalidDataException("Static placement/ground-probe count mismatch");
            Debug.Log($"Ground validation: {state.groundProbeHits} terrain ray hits; max |pivot−ground|={state.maxPivotToGroundMetres:F3} m ({state.worstPivot}). 包含挂件、桶内物件和刻意埋深；不吸附或移动原始布点。");
        }
    }
}
