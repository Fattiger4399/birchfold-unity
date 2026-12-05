using System;
using System.IO;
using System.Linq;
using Birchfold;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class EastStreamV2
{
    internal const string Dir="Assets/_Project/Lookdev/Generated/EastStream_V2";
    public const string ScenePath="Assets/_Project/Lookdev/EastStream_V2.unity";
    const string Owner="EastStreamV2", Habitat="Normalized woodland";
    internal static readonly string[] Names={"01_Ref01_AutumnPath","02_Ref02_PineCreek","03_Ref03_ForestFloor","04_Tactical_45deg"};
    internal static T Store<T>(string file,T value) where T:Object {
        string path=Dir+"/"+file; value.name=Path.GetFileNameWithoutExtension(file);
        try {
            var old=AssetDatabase.LoadAssetAtPath<T>(path);
            if(old && AssetDatabase.GetLabels(old).Contains(Owner)) {
                EditorUtility.CopySerializedIfDifferent(value,old); AssetDatabase.SaveAssetIfDirty(old); return old;
            }
            NormalizedFoliageLibrary.Require(!File.Exists(path),"Unowned "+path);
            AssetDatabase.CreateAsset(value,path); AssetDatabase.SetLabels(value,new[]{Owner});return value;
        } finally { if(!EditorUtility.IsPersistent(value)) Object.DestroyImmediate(value); }
    }
    static void Open()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||PrefabStageUtility.GetCurrentPrefabStage()!=null||SceneManager.sceneCount!=1)
            throw new InvalidOperationException("Open one saved scene in Edit Mode.");
        var current=SceneManager.GetActiveScene();
        if(current.isDirty)throw new InvalidOperationException("Save current scene edits before building the isolated V2 slice.");
        if(!File.Exists(ScenePath)) {
            NormalizedFoliageLibrary.Require(AssetDatabase.CopyAsset(EastStreamSlice.ScenePath,ScenePath),"Cannot create review scene.");
            AssetDatabase.SetLabels(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath),new[]{Owner});
        }
        NormalizedFoliageLibrary.Require(AssetDatabase.GetLabels(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)).Contains(Owner),"Unowned V2 scene.");
        if(current.path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);
    }
    [MenuItem("Sin/Lookdev/2. Build EastStream V2 Slice")]
    public static void Build()
    {
        Open();
        if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets/_Project/Lookdev/Generated","EastStream_V2");
        var root=EastStreamSlice.Root(); var look=root.GetComponent<EastStreamLook>();
        NormalizedFoliageLibrary.Require(look && root.GetComponentsInChildren<Transform>(true).Except(look.generated).Count()==0,"Unregistered children in slice root.");
        var terrain=Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).Single(t=>t.name=="Terrain_Surface");
        var old=root.transform.Find(Habitat);
        var stage=new GameObject(Habitat+" (staging)");stage.transform.SetParent(root.transform,false);stage.SetActive(false);
        try {
            Physics.SyncTransforms();
            var survey=new EastStreamScatterSurvey(root,new Vector2(330,37));
            EastStreamScannedGround.Build(stage,terrain,survey); EastStreamClusterScatterTool.BuildNormalized(stage,survey);
            LocalCover(stage,root);
            var sky=Store("Cloud sky.mat",new Material(Shader.Find("Sin/Lookdev/East Stream Cloud Sky")){enableInstancing=true});
            var water=root.transform.Find("Water/Shallow stream").GetComponent<MeshRenderer>();
            var template=EastStreamScatterAssets.Require<Material>("Assets/_Project/Lookdev/Generated/Water/Local stream.mat");
            var waterMat=new Material(template){enableInstancing=true};
            waterMat.SetFloat("_Clarity",.94f); waterMat.SetFloat("_NormalStrength",.24f); waterMat.SetFloat("_DepthRange",.68f);
            waterMat.SetFloat("_Refraction",.0045f); waterMat.SetFloat("_Foam",.046f);
            waterMat.SetColor("_Shallow",new Color(.49f,.46f,.32f));waterMat.SetColor("_Deep",new Color(.27f,.36f,.28f));
            var surface=Store("Clear shallow stream.mat",waterMat);
            var prototype=root.GetComponentsInChildren<Camera>(true).Single(c=>c.name.StartsWith("B "));
            Vector3 Surface(float x,float z,float above) {var p=new Vector3(x,0,z);p.y=terrain.SampleHeight(p)+terrain.GetPosition().y+above;return p;}
            void View(int i,Vector3 pos,Vector3 focus,float fov) {
                var g=Object.Instantiate(prototype.gameObject,stage.transform);g.name=Names[i]; g.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(focus-pos));
                var c=g.GetComponent<Camera>();c.enabled=false;c.fieldOfView=fov;c.aspect=16f/9;c.nearClipPlane=.065f;
                if(!g.TryGetComponent<Skybox>(out var skybox))skybox=g.AddComponent<Skybox>(); skybox.material=sky;
                var cameraData=c.GetUniversalAdditionalCameraData();cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                cameraData.antialiasingQuality=AntialiasingQuality.High;
            }
            View(0,Surface(320,28.3f,1.28f),Surface(341,33,1.25f),55);
            View(1,Surface(330,53.8f,2),Surface(340.7f,42.4f,1.8f),65);
            View(2,Surface(339.9f,48.3f,2.15f),Surface(342,51.1f,.22f),56);
            var ford=Surface(335.5f,44.1f,.22f);
            var tacticalDirection=Quaternion.Euler(45,130,0)*Vector3.forward;
            View(3,ford-tacticalDirection*15.5f,ford,42);
            if(old)Object.DestroyImmediate(old.gameObject);
            var legacy=root.GetComponentsInChildren<EastStreamScatterBatch>(true).First(b=>!b.transform.IsChildOf(stage.transform)).transform;
            while(legacy.parent!=root.transform)legacy=legacy.parent;
            legacy.gameObject.SetActive(false);
            stage.name=Habitat;stage.SetActive(true);root.SetActive(true);look.cloudSky=sky;water.sharedMaterial=surface;
            // Include the new cameras in the reversible renderer switch, keeping the old indices for existing cameras.
            var added=stage.GetComponentsInChildren<UniversalAdditionalCameraData>(true); 
            var indices=look.cameras.Zip(look.originalIndices,(c,index)=>(c,index)).Where(x=>x.c).ToArray();
            look.cameras=indices.Select(x=>x.c).Concat(added).ToArray();
            look.originalIndices=indices.Select(x=>x.index).Concat(added.Select(_=>-1)).ToArray();
            look.generated=root.GetComponentsInChildren<Transform>(true);
            var probe=root.GetComponentInChildren<ReflectionProbe>();
            string path=Dir+"/Creek reflection.exr";
            NormalizedFoliageLibrary.Require(!File.Exists(path)||AssetDatabase.GetLabels(AssetDatabase.LoadMainAssetAtPath(path)).Contains(Owner),"Unowned "+path);
            NormalizedFoliageLibrary.Require(Lightmapping.BakeReflectionProbe(probe,path),"V2 reflection bake failed.");
            AssetDatabase.ImportAsset(path); probe.customBakedTexture=EastStreamScatterAssets.Require<Cubemap>(path); AssetDatabase.SetLabels(probe.customBakedTexture,new[]{Owner});
            var scene=root.scene; EditorSceneManager.MarkSceneDirty(scene);
            NormalizedFoliageLibrary.Require(scene.path==ScenePath && EditorSceneManager.SaveScene(scene),"Cannot save V2 review scene.");
        } catch { EditorSceneManager.OpenScene(ScenePath); throw; }
    }
    public static void BuildAndCapture() { NormalizedFoliageLibrary.Sync(); Build(); EastStreamV2Capture.Capture(); }
    static void LocalCover(GameObject stage,GameObject root)
    {
        var source=root.scene.GetRootGameObjects().Where(g=>g!=root).SelectMany(g=>g.GetComponentsInChildren<BirchfoldFoliageRenderer>(true)).Single();
        var node=new GameObject("Village cover outside sample"); node.transform.SetParent(stage.transform,false);
        var outside=node.AddComponent<BirchfoldFoliageRenderer>(); EditorUtility.CopySerialized(source,outside);
        var state=root.GetComponentInChildren<EastStreamCoverSwitch>(true);
        var scope=node.AddComponent<EastStreamCoverSwitch>();scope.original=source;scope.originalEnabled=state?state.originalEnabled:source.enabled;
        using var data=new SerializedObject(outside); var retention=data.FindProperty("retention");var rect=data.FindProperty("habitat").rectIntValue;
        var instances=data.FindProperty("instances");
        instances.objectReferenceValue=OutsideStonesAndSedge((TextAsset)instances.objectReferenceValue);
        for(int z=17;z<57;z++)for(int x=310;x<350;x++)
            if(rect.Contains(new Vector2Int(x,z)))retention.GetArrayElementAtIndex((z-rect.yMin)*rect.width+x-rect.xMin).intValue=0;
        foreach(string name in new[]{"grassVerge","fernVerge"}) {
            var verge=data.FindProperty(name);
            for(int i=verge.arraySize-1;i>=0;i--) {
                var p=verge.GetArrayElementAtIndex(i).vector3Value;
                if(p.x>=310&&p.x<350&&p.z>=17&&p.z<57)verge.DeleteArrayElementAtIndex(i);
            }
        }
        data.ApplyModifiedPropertiesWithoutUndo(); outside.enabled=scope.originalEnabled;
    }
    static TextAsset OutsideStonesAndSedge(TextAsset source)
    {
        // Preserve grass/fern records and their RNG order. Their retention map handles the slice.
        using var input=new BinaryReader(new MemoryStream(source.bytes));
        using var stream=new MemoryStream(); using var output=new BinaryWriter(stream);
        int version=input.ReadInt32(),groups=input.ReadInt32();
        NormalizedFoliageLibrary.Require(version==BirchfoldFoliageRenderer.BinaryVersion,"Unknown scatter format");
        output.Write(version);output.Write(groups);
        for(int g=0;g<groups;g++) {
            string id=input.ReadString();output.Write(id);int cells=input.ReadInt32(),written=0;
            long header=stream.Position;output.Write(0);
            for(int i=0;i<cells;i++) {
                int n=input.ReadInt32();var bytes=input.ReadBytes(checked(n*36));
                NormalizedFoliageLibrary.Require(bytes.Length==n*36,"Incomplete scatter cell");
                if(!BirchfoldFoliageRenderer.IsGrassFern(id)) {
                    int used=0;
                    for(int j=0;j<n;j++) {
                        float x=BitConverter.ToSingle(bytes,j*36),z=BitConverter.ToSingle(bytes,j*36+4);
                        if(x>=310&&x<350&&z>=17&&z<57)continue;
                        Buffer.BlockCopy(bytes,j*36,bytes,used++*36,36);
                    }
                    n=used;
                }
                if(n==0)continue;output.Write(n);output.Write(bytes,0,n*36);written++;
            }
            long end=stream.Position;stream.Position=header;output.Write(written);stream.Position=end;
        }
        string path=Dir+"/Village cover outside slice.bytes";
        byte[] result=stream.ToArray();
        if(!File.Exists(path)||!File.ReadAllBytes(path).SequenceEqual(result)){File.WriteAllBytes(path,result);AssetDatabase.ImportAsset(path);}
        return EastStreamScatterAssets.Require<TextAsset>(path);
    }
    internal static void OpenReview()=>Open();
}
