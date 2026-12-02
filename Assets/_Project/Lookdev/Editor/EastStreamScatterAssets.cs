using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class EastStreamScatterAssets
{
    internal const string Folder = "Assets/_Project/Lookdev/Generated/Scatter";
    const string Owner = "EastStreamScatterOwned", Source = "Assets/_Project/Prefabs/Environment/";
    internal static T Require<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
    static void MakeFolder(string path) {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = path.Substring(0,path.LastIndexOf('/')); MakeFolder(parent);
        if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent,Path.GetFileName(path)))) throw new IOException("Cannot create " + path);
    }
    internal static T Owned<T>(string file) where T : Object {
        var path = Folder + "/" + file;
        var asset = AssetDatabase.LoadMainAssetAtPath(path);
        if (!asset && !File.Exists(path) && !File.Exists(path+".meta")) return null;
        if (asset is T typed && AssetDatabase.GetLabels(typed).Contains(Owner)) return typed;
        throw new IOException("Refusing to replace unowned scatter asset: " + path);
    }
    internal static T Store<T>(string file,T value) where T : Object {
        try {
            var old = Owned<T>(file); value.name = Path.GetFileNameWithoutExtension(file);
            if (old) { EditorUtility.CopySerializedIfDifferent(value,old); AssetDatabase.SaveAssetIfDirty(old); return old; }
            AssetDatabase.CreateAsset(value,Folder+"/"+file); AssetDatabase.SetLabels(value,new[]{Owner}); AssetDatabase.SaveAssetIfDirty(value); return value;
        } finally { if (!EditorUtility.IsPersistent(value)) Object.DestroyImmediate(value); }
    }
    internal static LookdevBiomePaletteSO Palette() {
        MakeFolder(Folder);
        var palette = Owned<LookdevBiomePaletteSO>("Palette.asset");
        if (!palette) {
            GameObject[] Sources(params string[] ids) => ids.Select(id=>Require<GameObject>(Source+id+".prefab")).ToArray();
            palette = ScriptableObject.CreateInstance<LookdevBiomePaletteSO>();
            palette.RiverbedPebbles = Sources("Asset_Stream_Pebbles"); palette.WetBankRocks = Sources("Asset_Wet_Boulder_A","Asset_Wet_Boulder_B");
            palette.BankReeds = new[]{EastStreamScatterReed.Build(),Sources("Asset_Curled_Sedge")[0]}; palette.UnderstoryFerns = Sources("Asset_Fern_Cluster"); palette.ClusterGrass = Sources("Asset_Forest_Grass");
            palette.FallenBranches = new[]{Branch()}; palette.HeroTrees = Sources("Asset_Birch_Autumn_B");
            palette = Store("Palette.asset",palette);
        }
        if (palette.Slots.Any(list=>list==null || list.Length==0 || list.Any(p=>!p || !EditorUtility.IsPersistent(p)))) throw new InvalidDataException("All seven stream palette slots require model/prefab assets.");
        return palette;
    }
    static GameObject Branch() {
        const string file = "FallenBranch.prefab"; var previous = Owned<GameObject>(file); if (previous) return previous;
        // Wind-fallen fork with broken tips, not a stacked firewood prop.
        var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>(); var colors = new List<Color32>();
        void Limb(Vector3 from,Vector3 to,float a,float b) {
            int first = vertices.Count; var axis = (to-from).normalized; var side = Vector3.Cross(axis,Vector3.up).normalized; var up = Vector3.Cross(axis,side);
            for (int k=0;k<2;k++) for (int j=0;j<8;j++) {
                var angle=j*Mathf.PI*.25f; var radius=(k==0?a:b)*(1+.08f*Mathf.Sin(3*angle));
                vertices.Add((k==0?from:to)+radius*(side*Mathf.Cos(angle)+up*Mathf.Sin(angle)));
                uv.Add(new Vector2(j/8f,k)); colors.Add(Color.Lerp(new Color(.27f,.19f,.115f),new Color(.48f,.37f,.24f),.5f+.5f*Mathf.Sin(angle*3)));
            }
            for (int j=0;j<8;j++) { int h=first+j,n=first+(j+1)%8; tris.AddRange(new[]{h,n,n+8,h,n+8,h+8}); }
            for (int j=1;j<7;j++) tris.AddRange(new[]{first,first+j+1,first+j,first+8,first+8+j,first+9+j});
        }
        var fork=new Vector3(.05f,.065f,.04f); var knee=new Vector3(.39f,.07f,-.03f);
        Limb(new Vector3(-.71f,.07f,.03f),fork,.065f,.049f); Limb(fork,knee,.049f,.035f); Limb(knee,new Vector3(.72f,.042f,.08f),.035f,.018f);
        Limb(fork,new Vector3(.28f,.18f,.28f),.031f,.016f); Limb(new Vector3(.28f,.18f,.28f),new Vector3(.46f,.15f,.48f),.016f,.006f);
        Limb(knee,new Vector3(.5f,.115f,-.26f),.021f,.006f);
        var mesh=new Mesh(); mesh.SetVertices(vertices); mesh.SetTriangles(tris,0); mesh.SetUVs(0,uv); mesh.SetColors(colors); mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        mesh=Store("FallenBranch.asset",mesh);
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){enableInstancing=true}; mat.SetColor("_BaseColor",new Color(.33f,.235f,.155f)); mat.SetFloat("_Smoothness",.15f); mat=Store("FallenBranch.mat",mat);
        return MeshPrefab(file,mesh,mat);
    }
    internal static GameObject MeshPrefab(string file,Mesh mesh,Material mat) {
        var temp=new GameObject(Path.GetFileNameWithoutExtension(file),typeof(MeshFilter),typeof(MeshRenderer));
        try {
            temp.GetComponent<MeshFilter>().sharedMesh=mesh; temp.GetComponent<MeshRenderer>().sharedMaterial=mat;
            var result=PrefabUtility.SaveAsPrefabAsset(temp,Folder+"/"+file); if (!result) throw new IOException(file);
            AssetDatabase.SetLabels(result,new[]{Owner}); return result;
        } finally { Object.DestroyImmediate(temp); }
    }
    internal static void ConnectEcology(GameObject sceneRoot) {
        const string file="EastStream Ecology.prefab";
        var old=Owned<GameObject>(file);
        var prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(sceneRoot,Folder+"/"+file,InteractionMode.AutomatedAction);
        if (!prefab) throw new IOException("Cannot save ecology prefab");
        if (!old) AssetDatabase.SetLabels(prefab,new[]{Owner});
    }
    internal static Material Instanced(Material source,string key,bool dampSurveyStone) {
        if (!source || !source.shader || source.shader.name=="Hidden/InternalErrorShader" || ShaderUtil.ShaderHasError(source.shader)) throw new InvalidDataException("Missing or broken scatter source material: "+key);
        if (dampSurveyStone && source.shader.name=="Universal Render Pipeline/Lit") {
            // Keep the rock's roughness pattern and normal map, but compress the original full-strength packed gloss.
            var wet=new Material(source){enableInstancing=true}; wet.SetFloat("_Metallic",0); wet.SetFloat("_Smoothness",.32f); return Store(key+".mat",wet);
        }
        return source.enableInstancing ? source : Store(key+".mat",new Material(source){enableInstancing=true});
    }
    internal static Material Vegetation(Material source,int role,Vector4 height,string key,Shader shader) {
        var mat=new Material(shader){enableInstancing=true};
        if (source.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap",source.GetTexture("_BaseMap")); mat.SetTextureScale("_BaseMap",source.GetTextureScale("_BaseMap")); mat.SetTextureOffset("_BaseMap",source.GetTextureOffset("_BaseMap")); }
        else if (source.mainTexture) mat.SetTexture("_BaseMap",source.mainTexture);
        if (source.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));
        Color32[] cool={new(109,117,66,255),new(94,119,65,255),new(125,130,66,255)}, dry={new(172,153,91,255),new(149,142,78,255),new(188,165,90,255)};
        mat.SetFloat("_AtlasLift",AssetDatabase.GetAssetPath(source).StartsWith("Assets/_Project/Art/Birchfold/Generated/Materials/",StringComparison.Ordinal)?1:0);
        mat.SetColor("_Tint",cool[role-2]); mat.SetColor("_DryTint",dry[role-2]); mat.SetVector("_HeightPlane",height); mat.SetFloat("_Wind",role==2?.042f:.025f);
        return Store(key+".mat",mat);
    }
    internal static Material Decal(bool leaves) {
        var shared=Require<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Decal.mat");
        var mat=new Material(shared){enableInstancing=true}; const int size=128;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear}; var pixels=new Color32[size*size];
        for (int z=0;z<size;z++) for (int x=0;x<size;x++) {
            var p=new Vector2((x+.5f)/size-.5f,(z+.5f)/size-.5f); var c=new Color(.23f,.184f,.127f,0);
            float grain=Mathf.PerlinNoise(x*.125f+23,z*.14f), field=Mathf.PerlinNoise(x*.05f,z*.067f);
            if (leaves) {
                for (int k=0;k<18;k++) {
                    float a=k*2.4f,r=.078f*Mathf.Sqrt(k); var q=p-new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    float l=(q.x*Mathf.Cos(a*2)-q.y*Mathf.Sin(a*2))/.064f, w=(q.x*Mathf.Sin(a*2)+q.y*Mathf.Cos(a*2))/.027f;
                    float edge=1-l*l-Mathf.Abs(w); if (edge<=0) continue;
                    c=Color.Lerp(new Color(.28f,.18f,.075f),new Color(.65f,.48f,.22f),.27f+.48f*grain+.20f*Mathf.Exp(-Mathf.Abs(w)*8)); c.a=Mathf.Clamp01(edge*4)*.88f;
                }
            } else { c=Color.Lerp(new Color(.14f,.116f,.09f),new Color(.33f,.274f,.18f),grain*.75f); c.a=.61f*Mathf.SmoothStep(0,1,Mathf.Clamp01((.48f-p.magnitude+(field-.5f)*.3f)*6))*(.55f+.45f*grain); }
            pixels[z*size+x]=c;
        }
        tex.SetPixels32(pixels); tex.Apply(true); string name=leaves?"LeafLitter":"WetMud";
        mat.SetTexture("Base_Map",Store(name+"Stamp.asset",tex)); mat.SetFloat("Normal_Blend",0); return Store(name+"Decal.mat",mat);
    }
}
