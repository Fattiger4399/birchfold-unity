using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sin.BattleUnity;
using Sin.BattleVfx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Sin.Combat.Editor
{
    public static class BattleGymBuilder
    {
        const string Data="Assets/_Project/CombatData";
        const string Folder=Data+"/Scenes";
        public const string ScenePath=Folder+"/BattleGym.unity";
        const string Generated="Assets/_Project/BattleVFX/Generated/";
        const string Menu="Sin/Combat/1. Build Standalone BattleGym Scene";

        [MenuItem(Menu)]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("保存 BattleGym 需要 Edit Mode。");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Data,"Scenes");
            var active=SceneManager.GetActiveScene();
            if(File.Exists(ScenePath)) {
                var existing=SceneManager.GetSceneByPath(ScenePath);
                bool opened=!existing.isLoaded;
                if(opened)existing=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
                try {
                    var gym=existing.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BattleGym>(true)).Single();
                    var roster=Load<TextAsset>(Data+"/V04Roster/Resources/V04Roster/Roster.json");
                    var classes=BattleGym.ClassIds(JObject.Parse(roster.text));
                    if(gym.v04Roster!=roster || !(gym.rosterClasses??Array.Empty<string>()).SequenceEqual(classes)) {
                        if(existing.isDirty)throw new InvalidOperationException("请先保存训练场中的编辑，再更新演武数据引用。");
                        gym.v04Roster=roster;gym.rosterClasses=classes;EditorSceneManager.MarkSceneDirty(existing);Validate(existing);
                        if(!EditorSceneManager.SaveScene(existing))throw new IOException(ScenePath);
                    } else Validate(existing);
                } finally {if(opened)EditorSceneManager.CloseScene(existing,true);}
                return;
            }
            bool untitled=string.IsNullOrEmpty(active.path);
            if(untitled && (active.isDirty || SceneManager.sceneCount!=1))
                throw new InvalidOperationException("请先保存未命名场景，再生成训练场。");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,untitled ? NewSceneMode.Single : NewSceneMode.Additive);
            try {
                SceneManager.SetActiveScene(scene);
                var root=new GameObject("BattleGym");
                var gym=root.AddComponent<BattleGym>();
                GameObject Child(string name) {var go=new GameObject(name);go.transform.SetParent(root.transform,false);return go;}
                var board=Child("Arena · metre grid").transform;
                Material Finish(string name, Color color) {
                    var path=Folder+"/"+name+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(!mat) {
                        mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};
                        mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.18f);
                        AssetDatabase.CreateAsset(mat,path);
                    }
                    return mat;
                }
                var floor=Finish("Slate",new Color(.20f,.30f,.31f));
                var fine=Finish("Metre",new Color(.32f,.43f,.43f));
                var brass=Finish("FiveMetres",new Color(.66f,.55f,.34f));
                var cover=Finish("Cover",new Color(.48f,.37f,.27f));
                var sources=new List<NavMeshBuildSource>();
                void Box(string name,Vector3 center,Vector3 size,Material mat,bool collider=false,int area=0) {
                    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name=name;go.transform.SetParent(board,false);go.transform.localPosition=center;go.transform.localScale=size;
                    go.GetComponent<Renderer>().sharedMaterial=mat;
                    if(!collider) {UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return;}
                    if(area==0)go.layer=LayerMask.NameToLayer("WalkableFloor");
                    sources.Add(new NavMeshBuildSource {shape=NavMeshBuildSourceShape.Box,
                        size=size,transform=Matrix4x4.TRS(center,Quaternion.identity,Vector3.one),area=area});
                }
                Box("Platform",new Vector3(0,-.2f,0),new Vector3(24,.4f,16),floor,true);
                for(int i=-12;i<=12;i++)Box("X "+i,new Vector3(i,.004f,0),new Vector3(i%5==0?.045f:.016f,.008f,16),i%5==0?brass:fine);
                for(int i=-8;i<=8;i++)Box("Z "+i,new Vector3(0,.009f,i),new Vector3(24,.008f,i%5==0?.045f:.016f),i%5==0?brass:fine);
                Box("West barricade",new Vector3(-5,.72f,-1),new Vector3(.65f,1.44f,2.6f),cover,true,1);
                Box("East barricade",new Vector3(2,.72f,3.6f),new Vector3(2.2f,1.44f,.6f),cover,true,1);
                var settings=NavMesh.GetSettingsByIndex(0);
                var nav=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(Vector3.zero,new Vector3(28,8,20)),Vector3.zero,Quaternion.identity);
                if(!nav)throw new InvalidOperationException("BattleGym navigation bake failed.");
                string navPath=Folder+"/BoardNavigation.asset";
                var prior=AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
                if(prior) {EditorUtility.CopySerialized(nav,prior);UnityEngine.Object.DestroyImmediate(nav);EditorUtility.SetDirty(prior);AssetDatabase.SaveAssetIfDirty(prior);}
                else AssetDatabase.CreateAsset(nav,navPath);
                gym.boardNavigation=Load<NavMeshData>(navPath);
                gym.queryAgent=Child("Navigation filter").AddComponent<NavMeshAgent>();gym.queryAgent.enabled=false;
                gym.queryAgent.agentTypeID=settings.agentTypeID;
                var cam=Child("Tactical camera").AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=8.7f;
                cam.transform.position=new Vector3(0,20,-14);cam.transform.LookAt(new Vector3(0,0,1));
                cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.068f,.098f,.11f);
                gym.tacticalCamera=cam;
                var sun=Child("North light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.7f;
                sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(48,-32,0);
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.61f,.63f);RenderSettings.fog=false;
                gym.document=Child("Battle HUD").AddComponent<UIDocument>();gym.document.panelSettings=Load<PanelSettings>("Assets/_Project/Data/ExplorationPanel.asset");
                gym.v04Roster=Load<TextAsset>(Data+"/V04Roster/Resources/V04Roster/Roster.json");
                gym.rosterClasses=BattleGym.ClassIds(JObject.Parse(gym.v04Roster.text));
                gym.encounter=Load<TextAsset>(Data+"/BattleGymEncounter.json");
                var d=Child("Battle").AddComponent<BattleDirector>();gym.director=d;
                d.hudLayout=Load<VisualTreeAsset>("Assets/_Project/UI/BattleHUD/BattleHud.uxml");
                d.actorMaterial=Load<Material>(Generated+"PracticeTarget.mat");d.spiritMaterial=Load<Material>(Generated+"Spirit.mat");
                d.GetComponent<BattleVfxPlayer>().registry=Load<PresentationRegistrySO>(Generated+"PresentationRegistry.asset");
                Validate(scene);
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException(ScenePath);
            } finally {
                if(!untitled){if(active.isLoaded)SceneManager.SetActiveScene(active);if(scene.isLoaded)EditorSceneManager.CloseScene(scene,true);}
            }
        }
        static T Load<T>(string path) where T:UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        static void Validate(Scene scene)
        {
            var roots=scene.GetRootGameObjects();
            var gym=roots.SelectMany(r=>r.GetComponentsInChildren<BattleGym>(true)).Single();
            if(!gym.director || !gym.tacticalCamera || !gym.encounter || !gym.queryAgent || !gym.document || !gym.boardNavigation ||
                !gym.v04Roster || !gym.director.hudLayout || !gym.director.GetComponent<BattleVfxPlayer>().registry ||
                roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Any(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)!=0))
                throw new InvalidDataException("BattleGym 组件或脚本引用缺失。");
        }
        public static void VerifyMenu()
        {
            if(!EditorApplication.ExecuteMenuItem(Menu) || !File.Exists(ScenePath))throw new InvalidOperationException(Menu);
            var content=File.ReadAllBytes(ScenePath);
            if(!EditorApplication.ExecuteMenuItem(Menu) || !content.SequenceEqual(File.ReadAllBytes(ScenePath)))
                throw new IOException("重复执行改变了场景。");
            Debug.Log("BattleGym build and repeat validation passed");
        }
    }
}
