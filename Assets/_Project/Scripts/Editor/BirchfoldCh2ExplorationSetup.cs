using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Birchfold.Chapter2;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Birchfold
{
    public static class BirchfoldCh2ExplorationSetup
    {
        const string SceneFile="Assets/_Project/Scenes/Blackanvil_Main.unity";
        const string NavPath="Assets/_Project/Scripts/Runtime/Chapter2/BlackanvilWalkable.asset";
        const string RootName="Blackanvil Playable Exploration";
        static Vector3 V(JToken a)=>new((float)a[0],(float)a[1],(float)a[2]);
        static void Check(bool ok,string message) { if (!ok) throw new InvalidDataException(message); }

        [MenuItem("Sin/World/Setup Chapter 2 Playable Exploration")]
        public static void Setup()
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage()==null,"请在场景编辑模式装配。");
            for (int i=0;i<SceneManager.sceneCount;i++) Check(!SceneManager.GetSceneAt(i).isDirty,"请先保存打开场景中的改动。");
            var manifest=JObject.Parse(File.ReadAllText(BirchfoldCh2World.Art+"/ch2_unity_manifest.json"));
            var registry=JObject.Parse(File.ReadAllText("../00_studio/contracts/ch2_poi_registry.json"));
            var gazetteer=JObject.Parse(File.ReadAllText("../00_studio/world_bible/chapter2/locations/blackanvil_gazetteer.json"));
            var scene=SceneManager.GetActiveScene();
            if (scene.path!=SceneFile) scene=EditorSceneManager.OpenScene(SceneFile);
            var world=scene.GetRootGameObjects().Single(o=>o.name=="Blackanvil_World").transform;
            var terrain=world.GetComponentInChildren<Terrain>();
            var existing=scene.GetRootGameObjects().SingleOrDefault(o=>o.name==RootName);
            Check(!existing || existing.GetComponent<BlackanvilExploration>(), "同名节点属于其他工具。");
            var rig=existing ? existing.GetComponent<BlackanvilExploration>() : new GameObject(RootName).AddComponent<BlackanvilExploration>();
            rig.terrain=terrain;
            rig.survey=world.Find("Survey Cameras").GetComponentsInChildren<Camera>(true);
            Check(rig.survey.Length==6,"缺少验收相机。");
            rig.walkable=Bake(world,terrain);
            var nav=NavMesh.AddNavMeshData(rig.walkable);
            try
            {
                var collider=terrain.GetComponent<TerrainCollider>();
                Vector3 Ground(Vector3 p)
                {
                    var ray=new Ray(new Vector3(p.x,250,p.z),Vector3.down);
                    Check(collider.Raycast(ray,out var hit,260),"地形射线未命中 "+p);
                    return hit.point;
                }
                // Search outward on the *ground* to avoid selecting a roof or a distant navigation island.
                Vector3 Landing(Vector3 p)
                {
                    for (int ring=0;ring<=20;ring++)
                    for (int k=0;k<(ring==0?1:24);k++)
                    {
                        float angle=2*Mathf.PI*k/24;
                        var q=Ground(p+ring*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)));
                        if (NavMesh.SamplePosition(q,out var hit,.75f,NavMesh.AllAreas) &&
                            Mathf.Abs(hit.position.y-q.y)<.65f) return Ground(hit.position);
                    }
                    throw new InvalidDataException("找不到可步行落点 "+p);
                }
                var pois=manifest["pois"].ToDictionary(p=>(string)p["site_id"]);
                rig.sites=registry["sites"].Select(row=>{
                    string id=(string)row["site_id"];
                    var p=V(pois[id]["position"]); var xy=row["blender_xy"];
                    Check(Mathf.Abs(p.x-(float)xy[0])+Mathf.Abs(p.z-(float)xy[1])<.1f,"POI 坐标不符 "+id);
                    return new Landmark{id=id,name=(string)pois[id]["name"],ground=Landing(p)};
                }).ToArray();
                var points=new List<FieldPoint>();
                void Add(SiteAction action,string id,string site,string name,string body,Vector3 p)
                {
                    Check(!string.IsNullOrWhiteSpace(body) && points.All(q=>q.id!=id),"交互数据无效 "+id);
                    points.Add(new FieldPoint{action=action,id=id,site=site,name=name,note=body,ground=Landing(p)});
                }
                Vector3 Site(string id)=>V(pois[id]["position"]);
                foreach (var row in registry["clues"])
                {
                    string id=(string)row["clue_id"],site=(string)row["site_id"];
                    var field=gazetteer["deduction_chain"].Single(q=>q["clue_ids"].Values<string>().Contains(id));
                    var prop=world.Find((string)row["scene_object"]);
                    Vector3 p=prop ? prop.position : Site(site);
                    // Twin ledgers, the winch lever and the memorial encounter must each remain selectable.
                    if (id=="C2_02A") p.x-=2;
                    if (id=="C2_02B" || id=="C2_08") p.x+=3.2f;
                    Add(SiteAction.Clue,id,site,(string)row["title"],
                        field["question"]+"\n\n"+field["evidence"]+"\n\n"+field["deduction"],p);
                }
                var interiorSites=new[]{"02","03","04","09","14","17"};
                var interiors=gazetteer["enterable_interiors"].ToDictionary(p=>(string)p["id"]);
                foreach(var row in manifest["interior_anchors"])
                {
                    string id=(string)row["id"]; var data=interiors[id]; Vector3 p=V(row["position"]);
                    var anchor=registry["enterable_anchors"].Single(a=>(string)a["id"]==id);
                    Check(Vector2.Distance(new Vector2(p.x,p.z),new Vector2((float)anchor["blender_xy"][0],(float)anchor["blender_xy"][1]))<.1f,id);
                    int index=Array.IndexOf(new[]{"inn_slag_01","office_assay_02","chapel_cinder_03","mine_shaft_05","forge_watermill_04","furnace_blackanvil_06"},id);
                    string site=interiorSites[index];
                    string lead=(string)gazetteer["sites"].Single(s=>(string)s["site_id"]==site)["field_note_summary"];
                    Add(SiteAction.Interior,id,site,(string)data["name"],data["atmosphere"]+"\n\n"+data["role"]+"\n"+lead,p);
                }
                rig.cables=manifest["cables"].Select(row=>new Cable{west=(string)row["from_site"],terminal=(string)row["to_site"],
                    samples=row["strands"][0]["points"].Select(V).ToArray()}).ToArray();
                foreach(var site in rig.cables.SelectMany(l=>new[]{l.west,l.terminal}).Distinct())
                    Add(SiteAction.Winch,"winch_"+site,site,"悬崖绞盘 · 调度台","拉下制动杆，踏上吊篮。"+(site=="05"?"按 E 发车至东岸熔渣口，或选择北崖终点。":"按 E 返回西岸绞盘塔。"),
                        Site(site)+(site=="05"?new Vector3(-3.2f,0,-1):Vector3.zero));
                var combat=JObject.Parse(Resources.Load<TextAsset>("Combat/Blackanvil").text);
                foreach(var row in registry["encounters"])
                {
                    string id=(string)row["encounter_id"],site=(string)row["site_id"];
                    var data=gazetteer["encounters"].Single(e=>(string)e["encounter_id"]==id && (string)e["site_id"]==site);
                    Check(combat["encounters"][id]!=null,id);
                    Add(SiteAction.Encounter,id,site,(string)data["name"],(string)data["summary"],Site(site));
                }
                rig.points=points.ToArray();
                Check(rig.sites.Length==18 && points.Count==23 && rig.cables.Length==2 && rig.cables.All(c=>c.samples.Length==97),"第二章交互契约数量不符。");
                if (!existing) BuildActors(rig);
                foreach (var cable in rig.cables)
                    FitRidgeGuide(rig,cable,Ground);
                if (!rig.transform.Find("Architectural camera colliders"))
                    BuildCameraColliders(rig,world);
                rig.traveler.position=rig.sites.Single(s=>s.id=="01").ground;
                rig.markerMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Data/Explorer_Gold.mat");
                Check(rig.markerMaterial,"缺少调查标记材质。");
                EditorUtility.SetDirty(rig);
                EditorSceneManager.MarkSceneDirty(scene);
                Check(EditorSceneManager.SaveScene(scene),"无法保存 Blackanvil_Main。");
            }
            finally { nav.Remove(); }
        }

        static void FitRidgeGuide(BlackanvilExploration rig,Cable cable,Func<Vector3,Vector3> ground)
        {
            var p=cable.samples;
            var lift=cable.ridgeLift=new float[p.Length];
            // A section of the exported north strand runs through solid terrain. The local bypass
            // keeps its horizontal alignment and ties into the unchanged cable on either side.
            for(int i=0;i<p.Length-1;i++)
            {
                float required=0;
                for(int j=0;j<=8;j++)
                {
                    var q=Vector3.Lerp(p[i],p[i+1],j/8f);
                    required=Mathf.Max(required,ground(q).y+2.05f+.38f-q.y);
                }
                lift[i]=Mathf.Max(lift[i],required);
                lift[i+1]=Mathf.Max(lift[i+1],required);
            }
            for(int pass=0;pass<3;pass++)
            {
                var previous=(float[])lift.Clone();
                for(int i=1;i<lift.Length-1;i++)
                    lift[i]=Mathf.Max(previous[i],(previous[i-1]+2*previous[i]+previous[i+1])*.25f);
            }
            string name="Ridge guide "+cable.terminal;
            var holder=rig.winchControls.Find(name);
            int first=Array.FindIndex(lift,a=>a>0),last=Array.FindLastIndex(lift,a=>a>0);
            if (first<0) { if(holder) holder.gameObject.SetActive(false); return; }
            if (!holder) holder=Child(rig.winchControls,name);
            holder.gameObject.SetActive(true);
            if (!holder.TryGetComponent<LineRenderer>(out var rail)) rail=holder.gameObject.AddComponent<LineRenderer>();
            first=Math.Max(0,first-1); last=Math.Min(p.Length-1,last+1);
            rail.useWorldSpace=true; rail.generateLightingData=true;
            rail.startWidth=rail.endWidth=.135f; rail.positionCount=last-first+1;
            rail.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(BirchfoldCh2World.PaletteArt+"/Materials/MAT_BA_iron.mat");
            rail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int i=first;i<=last;i++) rail.SetPosition(i-first,cable.Rail(i));
        }

        static NavMeshData Bake(Transform world,Terrain terrain)
        {
            var settings=NavMesh.GetSettingsByIndex(0);
            settings.agentRadius=.31f; settings.agentHeight=1.75f; settings.agentSlope=55; settings.agentClimb=.42f;
            settings.overrideVoxelSize=true; settings.voxelSize=.22f;
            var size=terrain.terrainData.size;
            var bounds=new Bounds(terrain.GetPosition()+size*.5f,size+Vector3.one*6);
            var sources=new List<NavMeshBuildSource>{
                new(){shape=NavMeshBuildSourceShape.Terrain,sourceObject=terrain.terrainData,transform=terrain.transform.localToWorldMatrix}};
            foreach(var group in new[]{"Buildings","Cable Terminals","Broken Bridge"})
                foreach(var mf in world.Find(group).GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh) sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,
                        sourceObject=mf.sharedMesh,transform=mf.transform.localToWorldMatrix,area=1});
            var asset=AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);
            if (!asset) { asset=new NavMeshData(settings.agentTypeID); AssetDatabase.CreateAsset(asset,NavPath); }
            Check(NavMeshBuilder.UpdateNavMeshData(asset,settings,sources,bounds),"导航烘焙失败。");
            EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); return t;
        }

        static void BuildCameraColliders(BlackanvilExploration rig,Transform world)
        {
            var holder=Child(rig.transform,"Architectural camera colliders");
            foreach(var group in new[]{"Buildings","Cable Terminals","Broken Bridge"})
                foreach(var model in world.Find(group).GetComponentsInChildren<MeshFilter>())
                {
                    if (!model.sharedMesh) continue;
                    var proxy=Child(holder,model.name);
                    proxy.SetPositionAndRotation(model.transform.position,model.transform.rotation);
                    proxy.localScale=model.transform.lossyScale;
                    proxy.gameObject.AddComponent<MeshCollider>().sharedMesh=model.sharedMesh;
                }
        }

        static void BuildActors(BlackanvilExploration rig)
        {
            rig.gameObject.AddComponent<BlackanvilJournal>();
            var t=rig.traveler=Child(rig.transform,"守门人");
            var basket=rig.carriage=Child(rig.transform,"矿运吊篮");
            Material Mat(string id)=>AssetDatabase.LoadAssetAtPath<Material>(BirchfoldCh2World.PaletteArt+"/Materials/MAT_BA_"+id+".mat");
            Transform Shape(Transform parent,string name,PrimitiveType shape,Vector3 pos,Vector3 scale,string mat)
            {
                var go=GameObject.CreatePrimitive(shape);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=scale;
                var renderer=go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=Mat(mat); Check(renderer.sharedMaterial,mat);
                renderer.shadowCastingMode=parent.IsChildOf(t)?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
                return go.transform;
            }
            var gait=t.gameObject.AddComponent<BlackanvilTraveler>();
            foreach(int side in new[]{-1,1})
            {
                var leg=Child(t,side<0?"左腿":"右腿");
                leg.localPosition=new Vector3(side*.15f,.77f,0);
                Shape(leg,"绑腿",PrimitiveType.Capsule,new(0,-.29f,0),new(.20f,.28f,.20f),"soot");
                Shape(leg,"靴面",PrimitiveType.Capsule,new(0,-.65f,.06f),new(.22f,.12f,.35f),"tar");
                var arm=Child(t,side<0?"左臂":"右臂");
                arm.localPosition=new Vector3(side*.29f,1.32f,0);
                Shape(arm,"袖管",PrimitiveType.Capsule,new(0,-.21f,0),new(.21f,.24f,.23f),"blue");
                Shape(arm,"皮手套",PrimitiveType.Sphere,new(0,-.44f,.03f),new(.17f,.21f,.18f),"oak");
                if (side<0) { gait.leftLeg=leg; gait.leftArm=arm; }
                else { gait.rightLeg=leg; gait.rightArm=arm; }
            }
            var coat=Child(t,"雪地旅行斗篷");
            coat.gameObject.AddComponent<MeshFilter>().sharedMesh=CoatMesh();
            coat.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat("blue");
            Shape(t,"肩巾",PrimitiveType.Sphere,new(0,1.30f,0),new(.76f,.23f,.49f),"red");
            Shape(t,"兜帽",PrimitiveType.Sphere,new(0,1.55f,0),new(.46f,.53f,.44f),"blue");
            Shape(t,"面庞",PrimitiveType.Sphere,new(0,1.51f,.14f),new(.31f,.33f,.25f),"bone");
            Shape(t,"斜背带",PrimitiveType.Cube,new(.01f,1.1f,-.235f),new(.078f,.59f,.055f),"oak").localRotation=Quaternion.Euler(0,0,35);
            Shape(t,"皮囊",PrimitiveType.Cube,new(.19f,.89f,-.25f),new(.30f,.25f,.14f),"oak");
            Shape(t,"黄铜搭扣",PrimitiveType.Cube,new(.19f,.94f,-.33f),new(.08f,.06f,.025f),"bronze");
            Shape(gait.leftArm,"提灯",PrimitiveType.Cylinder,new(0,-.64f,.06f),new(.15f,.10f,.15f),"glass");
            foreach(float y in new[]{-.53f,-.75f}) Shape(gait.leftArm,"铜灯盖",PrimitiveType.Cylinder,new(0,y,.06f),new(.19f,.018f,.19f),"bronze");
            rig.winchControls=Child(rig.transform,"Winch controls");
            foreach(var point in rig.points.Where(p=>p.action==SiteAction.Winch))
            {
                var lever=Child(rig.winchControls,point.id+" · 制动杆"); lever.position=point.ground;
                Shape(lever,"绞盘基座",PrimitiveType.Cube,new(0,.28f,0),new(.48f,.56f,.46f),"iron");
                Shape(lever,"拉杆",PrimitiveType.Cylinder,new(0,.75f,.07f),new(.09f,.27f,.09f),"bronze").localRotation=Quaternion.Euler(20,0,0);
                Shape(lever,"把手",PrimitiveType.Capsule,new(0,.99f,.15f),new(.12f,.17f,.12f),"red").localRotation=Quaternion.Euler(0,0,90);
            }
            rig.winchControls.gameObject.SetActive(false);
            Shape(basket,"吊篮底",PrimitiveType.Cube,new(0,-.09f,0),new(1.42f,.15f,1.25f),"oak");
            foreach(float side in new[]{-.66f,.66f})
            {
                Shape(basket,"扶栏",PrimitiveType.Cube,new(side,.65f,0),new(.08f,.08f,1.24f),"bronze");
                Shape(basket,"吊杆",PrimitiveType.Cube,new(side,.98f,0),new(.065f,2.05f,.065f),"iron");
            }
            Shape(basket,"索轮梁",PrimitiveType.Cube,new(0,2.02f,0),new(1.38f,.12f,.2f),"iron");
            basket.gameObject.SetActive(false); t.gameObject.SetActive(false);
            var cam=rig.tactical=Child(rig.transform,"战术相机").gameObject.AddComponent<Camera>();
            cam.CopyFrom(rig.survey.Single(c=>c.CompareTag("MainCamera")));
            cam.enabled=true; cam.orthographic=false; cam.usePhysicalProperties=false; cam.ResetProjectionMatrix();
            cam.ResetAspect(); cam.fieldOfView=54; cam.lensShift=Vector2.zero; cam.nearClipPlane=.08f;
            cam.farClipPlane=1600; cam.targetTexture=null;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            cam.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            cam.gameObject.SetActive(false);
        }

        static Mesh CoatMesh()
        {
            const string path="Assets/_Project/Scripts/Runtime/Chapter2/TravelerCoat.asset";
            var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored) return stored;
            const int sides=12;
            var rings=new[]{new Vector3(.40f,.50f,.285f),new Vector3(.30f,.94f,.24f),
                new Vector3(.38f,1.27f,.235f),new Vector3(.18f,1.43f,.14f)};
            var vertices=new List<Vector3>(); var uv=new List<Vector2>(); var triangles=new List<int>();
            for(int row=0;row<rings.Length;row++)
                for(int j=0;j<=sides;j++)
                {
                    float u=j/(float)sides,a=2*Mathf.PI*u;
                    var r=rings[row];
                    vertices.Add(new Vector3(r.x*Mathf.Sin(a),r.y+(row==0?.045f*Mathf.Cos(3*a):0),r.z*Mathf.Cos(a)));
                    uv.Add(new Vector2(u,row/(float)(rings.Length-1)));
                    if (row==rings.Length-1 || j==sides) continue;
                    int i=vertices.Count-1,next=i+sides+1;
                    triangles.AddRange(new[]{i,i+1,next,i+1,next+1,next});
                }
            var mesh=new Mesh{name="TravelerCoat"};
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
    }
}
