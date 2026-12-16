using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldTreeUpgrader
    {
        const string Art = BirchfoldWorldImporter.Art, Owner = "BirchfoldTreeCanopy";
        const string ShaderName = "Birchfold/Tree Foliage";
        internal const float SpruceCutoff = .60f;
        static readonly string[] Names = (from kind in new[]{"Birch_Autumn", "Spruce_Healthy", "Spruce_Blighted"}
                                          from variant in "ABC" select "Asset_"+kind+"_"+variant).ToArray();
        internal static bool IsSpruceAtlas(string path) => Names.Any(n=>n.StartsWith("Asset_Spruce_",StringComparison.Ordinal) && path==BirchfoldLibraryPaths.Art("textures/"+n+"/Leaf_base_color.png"));
        internal static bool Installed => Names.Any(n=>{var m=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(n));return m && AssetDatabase.GetLabels(m).Contains(Owner);});
        static string MeshPath(string name) => BirchfoldLibraryPaths.Art("SmoothedMeshes/"+name+"_Smoothed.asset");
        static void Require(bool ok,string reason) { if(!ok) throw new InvalidDataException("乔木升级："+reason); }
        static T Owned<T>(string path) where T:Object
        {
            var obj=AssetDatabase.LoadMainAssetAtPath(path);
            Require(obj ? obj is T && AssetDatabase.GetLabels(obj).Contains(Owner) : !File.Exists(path),"保留非本工具的同名资产："+path);
            return obj as T;
        }
        static T Store<T>(T fresh,T old,string path) where T:Object
        {
            fresh.name=Path.GetFileNameWithoutExtension(path);
            try {
                if(old){EditorUtility.CopySerializedIfDifferent(fresh,old);AssetDatabase.SaveAssetIfDirty(old);return old;}
                AssetDatabase.CreateAsset(fresh,path);AssetDatabase.SetLabels(fresh,new[]{Owner});AssetDatabase.SaveAssetIfDirty(fresh);return fresh;
            } finally {if(!EditorUtility.IsPersistent(fresh))Object.DestroyImmediate(fresh);}
        }
        struct Tree
        {
            public string name, sourcePath, prefabPath, atlasPath, materialPath;
            public int slot;
            public bool birch,blight;
        }
        static MeshFilter SourceFilter(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshFilter>(true).Single();
        static MeshFilter TreeFilter(GameObject prefab,MeshFilter source)
        {
            var model=prefab.transform.Find("Model");Require(model,"缺少链接模型："+prefab.name);
            return model.GetComponentsInChildren<MeshFilter>(true).Single(f=>PrefabUtility.GetCorrespondingObjectFromOriginalSource(f)==source);
        }
        static Tree Inspect(string name,JToken model)
        {
            string sourcePath=BirchfoldMaterials.Source((string)model["fbx"],"models");
            Require(sourcePath==BirchfoldLibraryPaths.Art("models/"+name+".fbx"),"非预期乔木 FBX："+sourcePath);
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);var prefabPath=BirchfoldLibraryPaths.Prefab(name);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Require(src && prefab && (AssetImporter.GetAtPath(prefabPath).userData??"").StartsWith("BirchfoldPrefab1:",StringComparison.Ordinal),"未找到生成的树 Prefab："+name);
            var srcFilter=SourceFilter(sourcePath);var dst=TreeFilter(prefab,srcFilter);
            var foliage=model["materials"].Single(s=>(bool)s["alpha_clip"] && (string)s["alpha_mode"]=="CLIP");
            var original=AssetDatabase.LoadAssetAtPath<Material>(BirchfoldLibraryPaths.Art("Generated/Materials/"+((string)foliage["name"]).TrimEnd()+".mat"));
            var atlasPath=BirchfoldMaterials.Source((string)foliage["base_color"],"textures");
            Require(atlasPath==BirchfoldLibraryPaths.Art("textures/"+name+"/Leaf_base_color.png"),"不修改其它用途的图集："+atlasPath);
            var materials=srcFilter.GetComponent<MeshRenderer>().sharedMaterials; var mesh=srcFilter.sharedMesh;
            Require(mesh && mesh.subMeshCount==materials.Length && original && materials.Count(m=>m==original)==1 && original.GetTexture("_BaseMap") && AssetDatabase.GetAssetPath(original.GetTexture("_BaseMap"))==atlasPath,"叶片槽与原始贴图不一致："+name);
            var slot=Array.IndexOf(materials,original);var materialPath=BirchfoldLibraryPaths.Art("SmoothedMeshes/"+name+"_Canopy.mat");
            var previous=Owned<Mesh>(MeshPath(name));var canopy=Owned<Material>(materialPath);var bound=dst.GetComponent<MeshRenderer>().sharedMaterials;
            Require(dst.sharedMesh==mesh || (previous && dst.sharedMesh==previous),"不替换自定义网格："+name);
            Require(bound.Length==materials.Length && (bound[slot]==original || (canopy && bound[slot]==canopy)),"不替换自定义树冠材质："+name);
            return new Tree{name=name,sourcePath=sourcePath,prefabPath=prefabPath,atlasPath=atlasPath,materialPath=materialPath,slot=slot,
                birch=name.StartsWith("Asset_Birch_",StringComparison.Ordinal),blight=name.StartsWith("Asset_Spruce_Blighted_",StringComparison.Ordinal)};
        }

        static Mesh Smoothed(Tree t,Mesh source,Matrix4x4 meshToRoot)
        {
            string path=MeshPath(t.name);var old=Owned<Mesh>(path);
            var hash=AssetDatabase.GetAssetDependencyHash(t.sourcePath);hash.Append(t.slot);
            for(int i=0;i<16;i++) hash.Append(meshToRoot[i]);
            string recipe="TreeNormals2:"+hash;
            if(old && AssetImporter.GetAtPath(path).userData==recipe)return old;
            var leaves=new bool[source.subMeshCount];leaves[t.slot]=true;
            var result=Store(BirchfoldCanopyMesh.Build(source,meshToRoot,leaves),old,path);
            var importer=AssetImporter.GetAtPath(path);importer.userData=recipe;AssetDatabase.WriteImportSettingsIfDirty(path);
            return result;
        }
        static Color RGB(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        internal static void ConfigureLeaf(Material mat,Texture2D atlas,bool birch,bool blight,float cutoff,bool erode)
        {
            mat.enableInstancing=true;mat.doubleSidedGI=true;
            mat.SetTexture("_BaseMap",atlas);mat.SetFloat("_Cutoff",cutoff);
            Color first=RGB(birch?0xe5b94c:blight?0x5c2f5e:0x2c4f38),last=RGB(birch?0xb8ae4e:blight?0x7a5378:0x1f3d32);
            mat.SetColor("_TintA",first);mat.SetColor("_TintB",last);mat.SetColor("_TintMiddle",birch?RGB(0xd18a3b):Color.Lerp(first,last,.5f));
            mat.SetFloat("_ThreeTints",birch?1:0);mat.SetFloat("_NeedleErosion",erode?1:0);mat.SetFloat("_WaxStrength",birch?.2f:1f);
            mat.SetColor("_TranslucencyColor",RGB(birch?0xffcf82:blight?0xb18888:0xd4c08b));mat.SetFloat("_TranslucencyPower",birch?2.6f:3.4f);
        }
        static void UpgradeTree(Tree t, Shader shader,BirchfoldTreeAlpha alpha)
        {
            float cutoff=t.birch ? .45f : SpruceCutoff;
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(t.atlasPath);
            bool erode=alpha.Configure(atlas,SourceFilter(t.sourcePath).sharedMesh,t.slot,cutoff,!t.birch);
            // Texture reimport can reload the FBX and invalidate previously loaded asset objects.
            var src=SourceFilter(t.sourcePath);var root=PrefabUtility.LoadPrefabContents(t.prefabPath);
            try {
                var f=TreeFilter(root,src);var r=f.GetComponent<MeshRenderer>();var slots=r.sharedMaterials;
                var smoothed=Smoothed(t,src.sharedMesh,root.transform.worldToLocalMatrix*f.transform.localToWorldMatrix);
                var mat=new Material(shader);
                ConfigureLeaf(mat,AssetDatabase.LoadAssetAtPath<Texture2D>(t.atlasPath),t.birch,t.blight,cutoff,erode);
                var leaf=Store(mat,Owned<Material>(t.materialPath),t.materialPath);
                if(f.sharedMesh!=smoothed || slots[t.slot]!=leaf){
                    f.sharedMesh=smoothed;slots[t.slot]=leaf;r.sharedMaterials=slots;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(f);PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    PrefabUtility.SaveAsPrefabAsset(root,t.prefabPath,out bool ok);Require(ok,"保存失败："+t.prefabPath);
                }
            } finally {PrefabUtility.UnloadPrefabContents(root);}
        }
        [MenuItem("Birchfold/6. Upgrade Tree Foliage & Normals", false, 6)]
        public static void Upgrade()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage()!=null)
                throw new InvalidOperationException("请退出 Play Mode 与 Prefab 编辑模式后升级乔木。");
            try {
                Apply();
                if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==BirchfoldWorldImporter.ScenePath && UnityEngine.SceneManagement.SceneManager.sceneCount==1){
                    var world=BirchfoldSceneTools.World();ApplySceneLighting(world);BirchfoldSceneTools.Save(world);
                }
                SceneView.RepaintAll();
            } finally {EditorUtility.ClearProgressBar();}
        }
        internal static void ApplySceneLighting(BirchfoldGeneratedWorld world)
        {
            BirchfoldDensityFoliage.UpgradeGroundcoverLighting(world);
            BirchfoldViews.LinearFog(world);
        }
        internal static void Apply()
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Shaders/BirchfoldFoliage.shader");
            Require(shader && shader.name==ShaderName && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"树冠 Shader 未正确导入："+ShaderName);
            var probe=new Material(shader);
            try {foreach(string pass in new[]{"UniversalForward","ShadowCaster","DepthOnly","DepthNormals"})Require(probe.FindPass(pass)>=0,"缺少 Shader Pass："+pass);}
            finally {Object.DestroyImmediate(probe);}
            var manifest=JObject.Parse(File.ReadAllText(Art+"/material_manifest.json"));Require((int)manifest["version"]==1,"未知移交格式");
            var trees=Names.Select(n=>Inspect(n,manifest["models"].Single(m=>(string)m["name"]==n))).ToArray();
            foreach (var path in trees.Select(t=>t.materialPath.Substring(0,t.materialPath.LastIndexOf('/'))).Distinct()) BirchfoldMaterials.Folder(path);
            var alpha=new BirchfoldTreeAlpha();
            for(int i=0;i<trees.Length;i++){
                EditorUtility.DisplayProgressBar("桦坡村 · 乔木树冠",trees[i].name,(float)i/trees.Length);
                UpgradeTree(trees[i],shader,alpha);
            }
            foreach(var t in trees){var f=TreeFilter(AssetDatabase.LoadAssetAtPath<GameObject>(t.prefabPath),SourceFilter(t.sourcePath));var leaf=f.GetComponent<MeshRenderer>().sharedMaterials[t.slot];
                Require(AssetDatabase.GetAssetPath(f.sharedMesh)==MeshPath(t.name) && AssetDatabase.GetAssetPath(leaf)==t.materialPath && leaf.shader==shader && leaf.enableInstancing,"保存后的树冠绑定错误："+t.name);}
            Debug.Log("乔木升级完成：9 / 9，树干与树枝沿用原材质和法线。落叶/针叶 Alpha 统计见 Console。");
        }
    }
}
