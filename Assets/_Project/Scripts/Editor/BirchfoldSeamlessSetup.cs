using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Birchfold
{
    internal static class BirchfoldSeamlessSetup
    {
        const string OriginalDir="Assets/_Project/Prefabs/Environment/", LockNode="Locked doorway";
        static readonly string[] Lines={"门闩从里面落下了。门边还留着一双沾泥的木鞋。","门上系着一束干桦枝：主人还在冬牧林里。","轻叩两声。隔着厚木板，只听见炉灰里一声轻响。"};

        [MenuItem("Birchfold/8. Setup Seamless Interiors & Vista",false,8)]
        internal static void Setup()
        {
            var baseline=default(UnityEngine.SceneManagement.Scene);
            try {
                var world=BirchfoldSceneTools.World(); var scene=world.gameObject.scene;
                // Only a clean baseline can be restored on failure without discarding the artist's work.
                if (scene.isDirty && (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() || scene.isDirty)) return;
                baseline=scene; ApplyTo(world); BirchfoldSceneTools.Save(world); SceneView.RepaintAll();
            } catch (Exception ex) {
                if (baseline.IsValid() && baseline.isDirty) EditorSceneManager.OpenScene(BirchfoldWorldImporter.ScenePath,OpenSceneMode.Single);
                EditorUtility.ClearProgressBar();
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("室内安装未完成", "本次安装没有保存到场景。\n\n"+ex.Message, "知道了");
                throw;
            }
            finally { EditorUtility.ClearProgressBar(); }
            Debug.Log("菜单 8 完成：2 栋无缝室内、14 处入口提示和远山；出生点到两栋室内及五个调查点均可达。");
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("室内已就绪", "场景已保存。进入 Play 后，左键点教堂木门开门，再点屋内地板进入。", "知道了");
        }

        static int Layer(string name)
        {
            int existing=LayerMask.NameToLayer(name); if(existing>=0)return existing;
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=tags.FindProperty("layers");
            for(int i=8;i<layers.arraySize;i++) {
                var entry=layers.GetArrayElementAtIndex(i); if(entry.stringValue.Length!=0)continue;
                entry.stringValue=name; tags.ApplyModifiedPropertiesWithoutUndo();
                if(LayerMask.NameToLayer(name)!=i)throw new InvalidOperationException("无法注册碰撞层："+name);return i;
            }
            throw new InvalidOperationException("未覆盖已有碰撞层；请为 "+name+" 腾出一个用户层。");
        }

        static void EnableShadows()
        {
            var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(!pipe || !AssetDatabase.GetAssetPath(pipe).StartsWith("Assets/",StringComparison.Ordinal))throw new InvalidOperationException("需要项目内的 URP Asset。");
            var so=new SerializedObject(pipe);
            foreach(var key in new[]{"m_MainLightShadowsSupported","m_AdditionalLightShadowsSupported","m_AnyShadowsSupported","m_SoftShadowsSupported"}) so.FindProperty(key).boolValue=true;
            if(pipe.additionalLightsRenderingMode!=LightRenderingMode.PerPixel) so.FindProperty("m_AdditionalLightsRenderingMode").intValue=(int)LightRenderingMode.PerPixel;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void FitGround(Terrain terrain, EnterableBuilding room, Stack<Action> rollback)
        {
            // Keep the survey and all placements intact. Some terrain triangles poke 54 cm above the boards.
            var data=terrain.terrainData;var box=room.interiorVolume.bounds;var origin=terrain.GetPosition();var step=data.heightmapScale;
            int X(float x)=> Mathf.Clamp(Mathf.FloorToInt((x-origin.x)/step.x),0,data.heightmapResolution-1);
            int Z(float z)=> Mathf.Clamp(Mathf.FloorToInt((z-origin.z)/step.z),0,data.heightmapResolution-1);
            int x0=X(box.min.x), z0=Z(box.min.z), w=X(box.max.x)+2-x0, h=Z(box.max.z)+2-z0;
            if (w<=1 || h<=1 || x0+w>data.heightmapResolution || z0+h>data.heightmapResolution)throw new InvalidDataException("室内地板越过了地形边界。");
            var before=data.GetHeights(x0,z0,w,h); var after=(float[,])before.Clone();bool changed=false;
            float cap=Mathf.Floor((box.min.y-.14f-origin.y)/data.size.y*65535f)/65535f;
            var volume=room.interiorVolume;var margin=volume.transform.InverseTransformVector(new Vector3(step.x,0,step.z)).magnitude;
            for(int z=0;z<h;z++)for(int x=0;x<w;x++) {
                var p=volume.transform.InverseTransformPoint(new Vector3(origin.x+(x0+x)*step.x,box.min.y,origin.z+(z0+z)*step.z))-volume.center;
                if(Mathf.Abs(p.x)>volume.size.x*.5f+margin || Mathf.Abs(p.z)>volume.size.z*.5f+margin || after[z,x]<=cap+.5f/65535f)continue;
                after[z,x]=cap;changed=true;
            }
            if (!changed)return;
            rollback.Push(()=>{data.SetHeights(x0,z0,before);terrain.Flush();EditorUtility.SetDirty(data);});
            data.SetHeights(x0,z0,after);terrain.Flush();EditorUtility.SetDirty(data);
        }

        static void InstallRoom(BirchfoldGeneratedWorld world,Transform anchor, GameObject prefab, HashSet<Transform> owned)
        {
            var anchorSource=PrefabUtility.GetCorrespondingObjectFromSource(anchor.gameObject);var source=AssetDatabase.GetAssetPath(anchorSource);
            var model=anchor.Find("Model");if(!model || !owned.Contains(model))throw new InvalidDataException("原建筑缺少已登记的 Model："+anchor.name);
            var oldRenderers=model.GetComponentsInChildren<MeshRenderer>(true).Where(r=>owned.Contains(r.transform) && PrefabUtility.GetCorrespondingObjectFromSourceAtPath(r,source)).ToArray();
            if(oldRenderers.Length==0)throw new InvalidDataException("无法识别原建筑外壳："+anchor.name);
            var oldColliders=anchor.GetComponentsInChildren<Collider>(true).Where(c=>(c.transform==anchor || c.transform.IsChildOf(model)) && owned.Contains(c.transform) && PrefabUtility.GetCorrespondingObjectFromSourceAtPath(c,source)).ToArray();
            var oldLamps=anchor.GetComponentsInChildren<Light>(true).Where(l=>owned.Contains(l.transform) && PrefabUtility.GetCorrespondingObjectFromSourceAtPath(l,source)).ToArray();
            var child=anchor.Cast<Transform>().SingleOrDefault(t=>t.name==prefab.name);
            if(child && (!owned.Contains(child) || PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject)!=prefab || child.localPosition!=Vector3.zero || child.localRotation!=Quaternion.identity || child.localScale!=Vector3.one))throw new InvalidDataException("保留同名或已移动的室内节点："+anchor.name);
            if(!child){child=((GameObject)PrefabUtility.InstantiatePrefab(prefab,anchor)).transform;child.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);child.localScale=Vector3.one;PrefabUtility.RecordPrefabInstancePropertyModifications(child);BirchfoldSceneTools.Own(world,child);}
            foreach(var r in oldRenderers){r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
            foreach(var c in oldColliders){c.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
            foreach(var l in oldLamps){l.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(l);}
        }

        static void Lock(BirchfoldGeneratedWorld world,Transform anchor,string asset,HashSet<Transform> owned,string line)
        {
            var t=anchor.Cast<Transform>().SingleOrDefault(c=>c.name==LockNode);
            if(t && (!owned.Contains(t) || !t.GetComponent<LockedDoorInteractable>() || !t.GetComponent<BoxCollider>()))throw new InvalidDataException("保留同名用户节点："+anchor.name+"/"+LockNode);
            if(!t){t=BirchfoldWorldImporter.Group(LockNode,anchor);t.gameObject.AddComponent<BoxCollider>();t.gameObject.AddComponent<LockedDoorInteractable>();BirchfoldSceneTools.Own(world,t);}
            var form=BirchfoldGroundUpgrade.Footprint(asset);var box=t.GetComponent<BoxCollider>();
            float height=asset=="Asset_Farmhouse_B" || asset=="Asset_Hay_Shed"?3.15f:2.25f;
            var sill=form.sill+form.front*.22f; t.localPosition=new Vector3(sill.x,.12f+height*.5f,sill.y);
            box.center=Vector3.zero;box.size=new Vector3(asset=="Asset_Hay_Shed"?form.width:Mathf.Min(form.width,3.04f),height,.5f);box.isTrigger=true;
            t.GetComponent<LockedDoorInteractable>().message=line;
        }

        internal static void ApplyTo(BirchfoldGeneratedWorld world)
        {
            var owned=world.generated.ToHashSet();var arch=world.transform.Find("02_Architecture");
            if(!arch || !owned.Contains(arch))throw new InvalidDataException("缺少已登记的村庄建筑，请先运行菜单 1。");
            var homes=new Transform[16];var ids=new string[16];
            for(int i=0;i<homes.Length;i++) {
                string name=i==0?"church_01":$"house_{i:00}"; var t=homes[i]=arch.Cast<Transform>().Single(c=>c.name==name);
                var src=PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);string id=ids[i]=src?src.name:null;
                if(!owned.Contains(t) || !src || AssetDatabase.GetAssetPath(src)!=OriginalDir+id+".prefab" ||
                    !(i==0?id=="Asset_Wooden_Church":i==1?id=="Asset_Farmhouse_A":i==15?id=="Asset_Hay_Shed":id.StartsWith("Asset_Farmhouse_",StringComparison.Ordinal)))throw new InvalidDataException("不替换未知建筑："+name);
            }
            var terrain=world.transform.Find("01_Terrain/Terrain_Surface").GetComponent<Terrain>();BirchfoldTerrain.CheckSource(terrain);
            int floorLayer=Layer("WalkableFloor"),terrainLayer=Layer("Terrain");
            EditorUtility.DisplayProgressBar("桦坡村 · 无缝室内","同步并验证 FBX、URP 材质及 Prefab",.12f);
            var assets=BirchfoldInteriorAssets.Prepare(floorLayer);var rollback=new Stack<Action>();bool wasInstalled=world.seamlessInteriorsInstalled;
            try {
                EditorSceneManager.MarkSceneDirty(world.gameObject.scene);
                InstallRoom(world,homes[0],assets.church,owned);InstallRoom(world,homes[1],assets.farmhouse,owned);
                var rng=new System.Random(19723);for(int i=2;i<16;i++)Lock(world,homes[i],ids[i],owned,i==15?"冬草棚入口拴着绳。守棚人留了木牌：今年的草料已封存。":Lines[rng.Next(Lines.Length)]);
                terrain.gameObject.layer=terrainLayer;Physics.SyncTransforms();
                foreach(var t in homes.Take(2))FitGround(terrain,t.GetComponentsInChildren<EnterableBuilding>().Single(),rollback);
                world.seamlessInteriorsInstalled=true;
                EnableShadows();BirchfoldVista.Apply(world,assets.vista);
                EditorUtility.DisplayProgressBar("桦坡村 · 无缝室内","烘焙探索者导航，检查两处门洞和五条调查路径",.76f);
                BirchfoldExplorationSetup.ApplyTo(world);
                EditorUtility.SetDirty(world);
            } catch {while(rollback.Count>0)rollback.Pop()();world.seamlessInteriorsInstalled=wasInstalled;throw;}
        }
    }
}
