using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldExplorationSetup
    {
        const string Data="Assets/_Project/Data/", Owner="BirchfoldExploration", RigName="06_Exploration", Hotspot="Investigation hit target";
        static readonly (string site,string obj,string id,string title,string text)[] Notes={
            ("01","POI01_R1_Supply_Basket","R1","守门人补给篮","守门人把干粮和引火木分成了几份。篮底的纸条写着：先看檐下收的雨水，再看引溪水的木槽。"),
            ("02","POI02_Eave_Rain_Barrel","02A","檐下雨水桶","掬起一捧，水清见底，没有异味，也没有沉积。桶接的是屋檐雨水，并不通东溪。"),
            ("02","POI02_Feed_Blighted_Trough","02B","紫壳引水木槽","入水木嘴下凝着紫黑色的硬壳，刮开表层仍有新迹。院里的两处水源，只有从东溪引来的这一处染了色。"),
            ("03","POI03_Fork_Pasture_Gate","03","桦林牧门","门柱上刻着两个方向：低路贴溪，经过湿石缺口；高路攀上后坡，通往冬草棚。若要追查水色，应沿低路溯源。"),
            ("05","05 | Embedded shard 01","05","裂岩洼 · 魔力碎片","上方泉眼仍清。溪水流过这枚嵌在石缝里的碎片才泛出暗紫：牲口院木槽里的沉积，就来自这里。")};

        [MenuItem("Birchfold/4. Setup Exploration MVP",false,4)]
        public static void Setup(){var world=BirchfoldSceneTools.World();ApplyTo(world);BirchfoldSceneTools.Save(world);}
        internal static void RebakeIfInstalled(BirchfoldGeneratedWorld world){if(world.GetComponentInChildren<BirchfoldExplorationSession>(true))ApplyTo(world);}

        static T OwnedAsset<T>(string file,Func<T> create) where T:Object
        {
            string path=Data+file;var asset=AssetDatabase.LoadMainAssetAtPath(path);
            if(asset){if(asset is T existing && AssetDatabase.GetLabels(asset).Contains(Owner))return existing;throw new IOException("保留非本工具资产："+path);}
            if(File.Exists(path))throw new IOException("无法识别现有资产："+path);
            var value=create();AssetDatabase.CreateAsset(value,path);AssetDatabase.SetLabels(value,new[]{Owner});return value;
        }
        static Material Material(string file,Color color,bool unlit=false)
        {
            var shader=Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");if(!shader)throw new InvalidOperationException("URP shader missing");
            return OwnedAsset(file+".mat",()=>{var mat=new Material(shader){enableInstancing=true};mat.SetColor("_BaseColor",color);return mat;});
        }
        static GameObject Child(string name,Transform parent)=>BirchfoldWorldImporter.Group(name,parent).gameObject;
        static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 size,Material mat)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=size;
            Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<MeshRenderer>().sharedMaterial=mat;return go;
        }
        static void MakeRig(BirchfoldExplorationSession session,VisualTreeAsset layout,Terrain terrain)
        {
            var actors=Child("Play Mode",session.transform);actors.SetActive(false);session.actors=actors;
            var avatar=Child("守门人 · 探索者",actors.transform);var t=avatar.transform;
            var cc=avatar.AddComponent<CharacterController>();cc.height=1.75f;cc.radius=.31f;cc.center=Vector3.up*.875f;cc.stepOffset=.28f;cc.slopeLimit=45;cc.minMoveDistance=0;
            var agent=avatar.AddComponent<NavMeshAgent>();agent.radius=cc.radius;agent.height=cc.height;agent.updatePosition=false;agent.updateRotation=false;agent.speed=4.7f;
            var white=Material("Explorer_Chalk",new Color(.78f,.8f,.77f));var gold=Material("Explorer_Gold",new Color(.96f,.72f,.32f),true);
            Shape("旅行斗篷",PrimitiveType.Capsule,t,new Vector3(0,.69f,0),new Vector3(.53f,.66f,.43f),white);
            Shape("头",PrimitiveType.Sphere,t,new Vector3(0,1.52f,0),new Vector3(.39f,.46f,.39f),white);
            Shape("面向标 · 帽檐",PrimitiveType.Cube,t,new Vector3(0,1.59f,.19f),new Vector3(.34f,.07f,.33f),gold);
            var lamp=Shape("提灯",PrimitiveType.Sphere,t,new Vector3(.36f,.8f,.13f),new Vector3(.17f,.22f,.17f),gold);
            var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.70f,.36f);light.intensity=2.1f;light.range=3.6f;light.shadows=LightShadows.None;
            var cam=Child("战术镜头",actors.transform).AddComponent<Camera>();cam.CopyFrom(session.survey);cam.targetTexture=null;cam.enabled=true;cam.usePhysicalProperties=false;cam.lensShift=Vector2.zero;cam.fieldOfView=45;cam.nearClipPlane=.15f;cam.farClipPlane=800;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;session.tactical=cam;
            var ring=Child("落点 · 金环",actors.transform).AddComponent<LineRenderer>();ring.sharedMaterial=gold;ring.loop=true;ring.useWorldSpace=true;ring.startWidth=ring.endWidth=.065f;ring.enabled=false;
            var ui=Child("调查手记",actors.transform);var doc=ui.AddComponent<UIDocument>();doc.panelSettings=OwnedAsset("ExplorationPanel.asset",()=>{var panel=ScriptableObject.CreateInstance<PanelSettings>();panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;panel.referenceResolution=new Vector2Int(1280,720);return panel;});doc.visualTreeAsset=layout;var hud=ui.AddComponent<InvestigationHUD>();
            cam.gameObject.AddComponent<BirchfoldTacticalCamera>().Configure(t,terrain,hud);avatar.AddComponent<PlayerExplorationController>().Configure(cam,terrain,hud,ring);
        }
        static BoxCollider MakeTrigger(Transform prop,BirchfoldGeneratedWorld world)
        {
            var existing=prop.Find(Hotspot);if(existing){if(!existing.TryGetComponent<InteractableClue>(out _)||!existing.TryGetComponent<BoxCollider>(out var box))throw new InvalidOperationException("保留同名非调查物件："+prop.name);return box;}
            var filters=prop.GetComponentsInChildren<MeshFilter>();if(filters.Length!=1||!filters[0].sharedMesh)throw new InvalidDataException("线索模型不唯一："+prop.name);
            var bounds=BirchfoldFoliageRenderer.TransformBounds(prop.worldToLocalMatrix*filters[0].transform.localToWorldMatrix,filters[0].sharedMesh.bounds);
            var go=Child(Hotspot,prop);var trigger=go.AddComponent<BoxCollider>();trigger.center=bounds.center;trigger.size=bounds.size+Vector3.one*.09f;trigger.isTrigger=true;go.AddComponent<InteractableClue>();BirchfoldSceneTools.Own(world,go.transform);return trigger;
        }
        static Vector3 Floor(Terrain terrain,Vector3 p){p.y=terrain.SampleHeight(p)+terrain.transform.position.y;return p;}
        static Vector3 Approach(BoxCollider target,Terrain terrain,Vector3 spawn,NavMeshQueryFilter filter)
        {
            var center=target.bounds.center;var path=new NavMeshPath();
            for(int j=0;j<3;j++)for(int i=0;i<24;i++){
                float a=i*Mathf.PI/12;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var edge=target.ClosestPoint(center+dir*10);
                var probe=Floor(terrain,edge+dir*(.7f+j*.65f));
                if(!NavMesh.SamplePosition(probe,out var hit,1.4f,filter) || Mathf.Abs(hit.position.y-probe.y)>.65f ||
                   Vector3.Distance(target.ClosestPoint(hit.position),hit.position)>2.35f || Vector3.Distance(target.ClosestPoint(hit.position+Vector3.up*.85f),hit.position+Vector3.up*.85f)>2.35f)continue;
                if(NavMesh.CalculatePath(spawn,hit.position,filter,path)&&path.status==NavMeshPathStatus.PathComplete)return hit.position;
            }
            throw new InvalidOperationException("从共用农院找不到距线索 2.5m 内的完整路径："+target.transform.parent.name);
        }
        internal static void ApplyTo(BirchfoldGeneratedWorld world)
        {
            var layout=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/InvestigationHUD.uxml");if(!layout)throw new InvalidDataException("调查 UXML 未正确导入");
            var terrain=world.GetComponentsInChildren<Terrain>(true).Single();var survey=world.transform.Find("05_Lighting").GetComponentsInChildren<Camera>().Single(c=>c.enabled&&c.CompareTag("MainCamera"));
            var props=Notes.Select(c=>world.transform.Find("03_Dioramas/POI_"+c.site+"/"+c.obj)).ToArray();if(props.Any(t=>!t))throw new InvalidDataException("缺少原始调查物件，请先运行菜单 1。");
            var rig=world.transform.Find(RigName);var session=rig?rig.GetComponent<BirchfoldExplorationSession>():null;
            if(rig && !session)throw new InvalidOperationException("保留同名用户节点 "+RigName);
            var surface=world.GetComponent<NavMeshSurface>();if(surface&&!session)throw new InvalidOperationException("保留用户在世界根上的 NavMeshSurface。");
            var newRoots=new List<GameObject>();bool addedSurface=!surface;NavMeshData original=surface?surface.navMeshData:null, baked=null;
            try {
                if(!session){var go=Child(RigName,world.transform);newRoots.Add(go);session=go.AddComponent<BirchfoldExplorationSession>();session.survey=survey;MakeRig(session,layout,terrain);BirchfoldSceneTools.Own(world,go.transform);}
                var theme=AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/_Project/UI/InvestigationTheme.tss");if(!theme)throw new InvalidDataException("调查 UI 主题未导入");
                var doc=session.actors.GetComponentInChildren<UIDocument>(true);doc.panelSettings.themeStyleSheet=theme;EditorUtility.SetDirty(doc.panelSettings);
                var player=session.actors.GetComponentInChildren<PlayerExplorationController>(true);if(!player||session.actors.activeSelf)throw new InvalidOperationException("探索 rig 配置无效：请在 Edit Mode 构建");
                if(world.densityDressing){var lamp=player.transform.Find("提灯").GetComponent<Light>();lamp.intensity=.84f;lamp.range=2.1f;EditorUtility.SetDirty(lamp);}
                var triggers=new BoxCollider[Notes.Length];for(int i=0;i<Notes.Length;i++){bool add=!props[i].Find(Hotspot);triggers[i]=MakeTrigger(props[i],world);if(add)newRoots.Add(triggers[i].gameObject);}
                if(!surface)surface=world.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.ignoreNavMeshAgent=true;
                var bakeOnly=triggers.Cast<Collider>();
                if(world.seamlessInteriorsInstalled){
                    var body=player.GetComponent<CharacterController>();body.stepOffset=.45f;body.slopeLimit=50f;
                    player.ConfigureGroundLayers(LayerMask.GetMask("Terrain","WalkableFloor"));
                    BirchfoldInteriorNavigation.Configure(surface,body);BirchfoldVista.ConfigureCamera(world,session);
                    var doors=world.transform.Find("02_Architecture").GetComponentsInChildren<DoorInteractable>();
                    // Bake with both doors open; the live stationary blockers carve out closed doorways.
                    bakeOnly=bakeOnly.Concat(doors.SelectMany(d=>new Collider[]{d.blocker,d.clickCollider}));
                    bakeOnly=bakeOnly.Concat(world.GetComponentsInChildren<EnterableBuilding>().Select(b=>(Collider)b.interiorVolume));
                    bakeOnly=bakeOnly.Concat(world.GetComponentsInChildren<LockedDoorInteractable>().Select(d=>(Collider)d.GetComponent<BoxCollider>()));
                }
                var temporarilyOff=bakeOnly.Distinct().Where(c=>c && c.enabled).ToArray();
                try{foreach(var c in temporarilyOff)c.enabled=false;Physics.SyncTransforms();surface.BuildNavMesh();}finally{foreach(var c in temporarilyOff)c.enabled=true;Physics.SyncTransforms();}
                baked=surface.navMeshData;if(!baked||baked==original)throw new InvalidOperationException("未生成新的导航数据");
                var filter=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
                var road=Floor(terrain,new Vector3(160.31f,0,51.78f));if(!NavMesh.SamplePosition(road,out var spawn,2.0f,filter)||Mathf.Abs(spawn.position.y-road.y)>.6f)throw new InvalidOperationException("01 村道出生点不可行走");
                var points=triggers.Select(t=>Approach(t,terrain,spawn.position,filter)).ToArray();
                if(world.seamlessInteriorsInstalled)BirchfoldInteriorNavigation.CheckDoors(world,spawn.position,filter);
                baked.name=world.seamlessInteriorsInstalled?"BirchfoldWalkableInteriors":"BirchfoldWalkable";
                var data=OwnedAsset(baked.name+".asset",()=>baked);surface.RemoveData();
                if(data!=baked){EditorUtility.CopySerialized(baked,data);EditorUtility.SetDirty(data);Object.DestroyImmediate(baked);}
                surface.navMeshData=data;surface.AddData();EditorUtility.SetDirty(surface);player.transform.position=spawn.position;player.GetComponent<NavMeshAgent>().agentTypeID=surface.agentTypeID;
                var savedPath=new NavMeshPath();
                for(int i=0;i<Notes.Length;i++){
                    if(!NavMesh.CalculatePath(spawn.position,points[i],filter,savedPath)||savedPath.status!=NavMeshPathStatus.PathComplete)throw new InvalidDataException("已保存导航不可达："+Notes[i].id);
                    var n=Notes[i];var clue=triggers[i].GetComponent<InteractableClue>();clue.Configure(n.id,n.title,n.text,triggers[i],props[i].GetComponentsInChildren<MeshRenderer>(),points[i]);EditorUtility.SetDirty(clue);
                }
                Debug.Log("探索 MVP：01 村道已定位；从出生点到五处调查点均存在完整路径，交互距离 ≤ 2.5m。");
            }catch{
                if(surface){surface.RemoveData();surface.navMeshData=original;surface.AddData();if(addedSurface)Object.DestroyImmediate(surface);}
                if(baked&&!EditorUtility.IsPersistent(baked))Object.DestroyImmediate(baked);
                foreach(var go in newRoots)if(go)Object.DestroyImmediate(go);world.generated=world.generated.Where(t=>t).ToArray();throw;
            }
        }
    }
}
