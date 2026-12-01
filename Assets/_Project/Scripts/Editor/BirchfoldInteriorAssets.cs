using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static Birchfold.BirchfoldInteriorSync;

namespace Birchfold
{
    internal static class BirchfoldInteriorAssets
    {
        const string Prefabs="Assets/_Project/Prefabs/Environment";
        internal static (GameObject church,GameObject farmhouse,GameObject vista) Prepare(int walkableLayer)
        {
            Check(walkableLayer>=0 && walkableLayer<32 && LayerMask.LayerToName(walkableLayer)=="WalkableFloor", "WalkableFloor layer is required");
            var (manifest,files)=Sync(); var materials=BirchfoldInteriorMaterials.Build(manifest,files); BirchfoldMaterials.Folder(Prefabs);
            GameObject Build(JToken row,bool vista) {
                string file=(string)row["fbx"];
                var names=vista ? new[]{(string)row["material"]} : row["materials"].Select(s=>(string)s["name"]).ToArray();
                var model=BirchfoldInteriorMaterials.Model(file,names,materials);
                return Prefab(model,row,vista,walkableLayer);
            }
            return (Build(manifest["buildings"]["church"],false), Build(manifest["buildings"]["farmhouse"],false), Build(manifest["vista"],true));
        }
        static Vector3 V(JToken t)
        {
            var a=t?.ToObject<float[]>(); Check(a!=null && a.Length==3 && a.All(float.IsFinite),"invalid manifest vector: "+t); return new Vector3(a[0],a[1],a[2]);
        }
        static Vector3 Blender(JToken t) { var v=V(t); return BirchfoldSpace.BlenderToUnityPos(v.x,v.y,v.z); }
        static Transform Named(GameObject root,string name) => root.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
        static T Add<T>(Transform t) where T:Component => t.gameObject.AddComponent<T>();
        static Bounds WorldBounds(MeshFilter f) => BirchfoldFoliageRenderer.TransformBounds(f.transform.localToWorldMatrix,f.sharedMesh.bounds);
        static MeshCollider Solid(Transform t) { var c=Add<MeshCollider>(t); c.sharedMesh=t.GetComponent<MeshFilter>().sharedMesh; return c; }
        static void NotWalkable(Transform t) { var mod=Add<NavMeshModifier>(t); mod.overrideArea=true; mod.area=1; }
        static void Layer(Transform t,int layer) { t.gameObject.layer=layer; PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject); }
        static GameObject Prefab(GameObject model,JToken row,bool vista,int layer)
        {
            string name=Path.GetFileNameWithoutExtension((string)row["fbx"]), path=Prefabs+"/"+name+".prefab";
            string stamp=Hash128.Compute("Prefab1:"+row+":"+layer+":"+AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(model))).ToString();
            string prefabStamp=(string)row["fbx"]==Farm ? Hash128.Compute(stamp+":threshold-link").ToString() : stamp;
            if (Current(path,prefabStamp)) {
                var previous=BirchfoldInteriorMaterials.Load<GameObject>(path);
                if (previous.GetComponentsInChildren<MeshCollider>(true).All(c=>c.sharedMesh)) return previous;
            }
            var scene=EditorSceneManager.NewPreviewScene();
            try {
                var root=new GameObject(name); SceneManager.MoveGameObjectToScene(root,scene);
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
                var all=obj.GetComponentsInChildren<MeshFilter>(true);
                var roles=vista ? new[]{name} : new[]{"EXT_Foundation_Floor","EXT_LowerWalls","EXT_UpperWalls_Roof","INT_Props","INT_Door_Pivot","COL_StairRamp"};
                var found=all.Select(f=>f.name).ToArray();
                Check(all.Length==roles.Length && roles.All(found.Contains) && all.All(f=>f.sharedMesh && f.GetComponent<MeshRenderer>()),
                    $"unexpected imported mesh hierarchy: {name}; expected {string.Join(", ",roles)}; got {string.Join(", ",found)}");
                var filters=all.Where(f=>f.name!="COL_StairRamp").ToArray();
                obj.name="Model"; PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                // Some Unity FBX imports flip X instead of Z; only apply the half-turn when the authored survey requires it.
                var limits=row[vista?"bounds_blender":"source_bounds_blender"]; Vector3 lo=Blender(limits[0]), hi=Blender(limits[1]);
                bool Aligned() {
                    var b=WorldBounds(filters[0]); foreach (var f in filters.Skip(1)) b.Encapsulate(WorldBounds(f));
                    return Vector3.Distance(b.min,lo)<.025f && Vector3.Distance(b.max,hi)<.025f &&
                        (vista || Vector3.Distance(Named(obj,"INT_Door_Pivot").position,V(row["hinge_local_position"]))<.005f);
                }
                if (!Aligned()) { obj.transform.localRotation=Quaternion.AngleAxis(180,Vector3.up)*obj.transform.localRotation;
                    Check(Aligned(),"imported bounds/hinge do not match the metre survey under either production basis: "+name);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform); }
                if (vista) {
                    var r=filters[0].GetComponent<MeshRenderer>(); r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r); Add<NavMeshModifier>(obj.transform).ignoreFromBuild=true;
                    Check(!obj.GetComponentInChildren<Collider>(true),"vista must not affect physics");
                } else Building(root,obj,row,layer,stamp);
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,path,out var ok); Check(ok && prefab,"failed to save "+path); Stamp(path,prefabStamp); return prefab;
            } finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        static void Building(GameObject root, GameObject obj,JToken row,int layer,string stamp)
        {
            var wall=Named(obj,"EXT_LowerWalls"); var roof=Named(obj,"EXT_UpperWalls_Roof"); var props=Named(obj,"INT_Props");
            var floor=Named(obj,"EXT_Foundation_Floor"); var ramp=Named(obj,"COL_StairRamp"); var hinge=Named(obj,"INT_Door_Pivot");
            Check(ramp.parent==floor && Vector3.Dot(hinge.up,Vector3.down)>.999f,"incorrect stair hierarchy or hinge local Y: "+root.name);
            Solid(wall); NotWalkable(wall);
            var runner=row["furnishing"]["component_bounds"]["Madder_Runner"];
            if (runner!=null) {
                // The 15 mm textile is walkable. Marking it as solid furniture cuts the entire nave out of the bake.
                var rug=new Bounds(); rug.SetMinMax(Blender(runner[0]),Blender(runner[1])); rug.Expand(.004f);
                Add<MeshCollider>(props).sharedMesh=Filtered(root.name+"_Props",props,stamp,(s,lo,hi)=>rug.Contains(lo) && rug.Contains(hi));
            } else Solid(props);
            NotWalkable(props);
            var building=root.AddComponent<EnterableBuilding>(); building.roofColliders=new Collider[]{Solid(roof)}; NotWalkable(roof);
            building.roofRenderers=new Renderer[]{roof.GetComponent<MeshRenderer>()}; building.interiorVolume=root.AddComponent<BoxCollider>();
            building.interiorVolume.center=V(row["interior_bounds"]["center"]); building.interiorVolume.size=V(row["interior_bounds"]["size"]); building.interiorVolume.isTrigger=true;
            Solid(ramp); Layer(ramp,layer); var rr=ramp.GetComponent<MeshRenderer>(); rr.enabled=false; PrefabUtility.RecordPrefabInstancePropertyModifications(rr);
            // Keep every plank; in the ramp footprint remove foundation faces including vertical stair risers.
            var deck=Add<MeshCollider>(floor); var footprint=WorldBounds(ramp.GetComponent<MeshFilter>()); footprint.Expand(.01f);
            int planks=Array.FindIndex(floor.GetComponent<MeshRenderer>().sharedMaterials,m=>m && m.name=="BF8_INT_walnut"); Check(planks>=0,"authored plank slot missing: "+root.name);
            deck.sharedMesh=Filtered(root.name+"_Foundation",floor,stamp,(s,lo,hi)=>s!=planks && hi.x>=footprint.min.x && lo.x<=footprint.max.x && hi.z>=footprint.min.z && lo.z<=footprint.max.z);
            building.floor=deck; Layer(floor,layer);
            building.interiorLights=((JObject)row["light_anchors"]).Properties().Select(p=>{
                var anchor=Named(obj,p.Name); var point=V(p.Value);
                if (Vector3.Distance(anchor.position,point)>.005f) { anchor.position=point; PrefabUtility.RecordPrefabInstancePropertyModifications(anchor); }
                Check(Vector3.Distance(anchor.position,point)<.005f,"misplaced FBX anchor: "+p.Name);
                var l=Add<Light>(anchor); l.type=LightType.Point; l.useColorTemperature=true; l.colorTemperature=2500; l.color=Color.white;
                l.range=7.25f; l.intensity=.17f; l.shadows=LightShadows.Soft; l.shadowStrength=.45f; l.enabled=true; return l;
            }).ToArray();
            var door=root.AddComponent<DoorInteractable>(); door.hinge=hinge;
            var local=hinge.GetComponent<MeshFilter>().sharedMesh.bounds; var hit=Add<BoxCollider>(hinge); hit.center=local.center; hit.size=local.size; hit.isTrigger=true;
            door.clickCollider=hit; Add<NavMeshModifier>(hinge).ignoreFromBuild=true;
            var shell=row["shell"]; Vector3 inward=Blender(shell["inward_blender"]), opening=Blender(shell["opening_center_blender"]); float width=(float)shell["door_width_m"];
            Vector3 closed=hinge.TransformPoint(local.center); var rest=hinge.localRotation;
            try { hinge.localRotation=rest*Quaternion.AngleAxis(100,Vector3.up);
                Check(Vector3.Dot(hinge.TransformPoint(local.center)-closed,inward)>.35f*width,"positive hinge rotation does not open inward: "+root.name); }
            finally { hinge.localRotation=rest; }
            var shut=BirchfoldWorldImporter.Group("Closed doorway",root.transform); shut.localPosition=closed; shut.localRotation=Quaternion.LookRotation(inward);
            door.blocker=Add<BoxCollider>(shut); door.blocker.size=new Vector3(width,WorldBounds(hinge.GetComponent<MeshFilter>()).size.y,.18f);
            Add<NavMeshModifier>(shut).ignoreFromBuild=true;
            bool church=(string)row["fbx"]==Church;
            if (!church) {
                // Follow the surveyed clear strip, not the diagonal between the two door interaction points (it cuts the jamb).
                var start=BirchfoldWorldImporter.Group("Threshold outside",root.transform); start.localPosition=new Vector3(-1.60f,.124f,-5.80f);
                var end=BirchfoldWorldImporter.Group("Threshold inside",root.transform); end.localPosition=new Vector3(-1.60f,0,-3.85f);
                var link=door.thresholdLink=Add<NavMeshLink>(root.transform); link.enabled=false;
                link.startTransform=start; link.endTransform=end;
            }
            door.outsideApproach=BirchfoldWorldImporter.Group("Outside approach",root.transform);
            Vector3 outside=opening-inward*1.65f;
            // Use the measured ramp profile; a prefab preview scene need not have a live physics world.
            float along=Vector3.Dot(outside,inward); var stations=shell["ramp_stations_blender_axis_z"].ToObject<float[][]>();
            int i=Array.FindIndex(stations,s=>s[0]>=along); Check(i>0,"outside approach beyond the exported ramp");
            outside.y=Mathf.Lerp(stations[i-1][1],stations[i][1],Mathf.InverseLerp(stations[i-1][0],stations[i][0],along));
            var rampBounds=WorldBounds(ramp.GetComponent<MeshFilter>()); rampBounds.Expand(.01f); Check(rampBounds.Contains(outside),"ramp FBX does not cover outside approach");
            door.outsideApproach.localPosition=outside;
            door.insideApproach=BirchfoldWorldImporter.Group("Inside approach",root.transform);
            door.insideApproach.localPosition=opening+inward*(Vector3.Dot(hinge.position-opening,inward)+(church?2.60f:1.74f))+(church?Vector3.zero:.72f*Vector3.right);
        }
        static Mesh Filtered(string name,Transform node,string stamp,Func<int,Vector3,Vector3,bool> omit)
        {
            string path=Output+"/"+name+".asset"; if (Current(path,stamp)) return BirchfoldInteriorMaterials.Load<Mesh>(path);
            var mesh=node.GetComponent<MeshFilter>().sharedMesh;
            using var read=MeshUtility.AcquireReadOnlyMeshData(mesh); var data=read[0]; using var local=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp); data.GetVertices(local);
            var world=local.ToArray(); var matrix=node.localToWorldMatrix; for(int i=0;i<world.Length;i++) world[i]=matrix.MultiplyPoint3x4(world[i]);
            var tri=new List<int>(); int removed=0;
            for(int s=0;s<data.subMeshCount;s++) {
                var sub=data.GetSubMesh(s); Check(sub.topology==MeshTopology.Triangles,"non-triangular collision source: "+name);
                using var ids=new NativeArray<int>(sub.indexCount,Allocator.Temp); data.GetIndices(ids,s,true);
                for(int j=0;j<ids.Length;j+=3) {
                    int a=ids[j],b=ids[j+1],c=ids[j+2]; var lo=Vector3.Min(world[a],Vector3.Min(world[b],world[c])); var hi=Vector3.Max(world[a],Vector3.Max(world[b],world[c]));
                    if(omit(s,lo,hi)) { removed++; continue; }
                    tri.Add(a);tri.Add(b);tri.Add(c);
                }
            }
            Check(removed>0 && tri.Count>0,"collision separation failed: "+name);
            var result=new Mesh {name=name,indexFormat=mesh.indexFormat,vertices=local.ToArray(),triangles=tri.ToArray()};
            try { var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (old) { EditorUtility.CopySerialized(result,old); EditorUtility.SetDirty(old); AssetDatabase.SaveAssetIfDirty(old); }
                else AssetDatabase.CreateAsset(result,path);
                Stamp(path,stamp); return BirchfoldInteriorMaterials.Load<Mesh>(path);
            } finally { if(!EditorUtility.IsPersistent(result)) Object.DestroyImmediate(result); }
        }
    }
}
