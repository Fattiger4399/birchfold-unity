using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class EastStreamTerrainImports : AssetPostprocessor
{
    void OnPreprocessTexture() {
        if (!assetPath.StartsWith(EastStreamScannedGround.Art+"/",StringComparison.Ordinal)) return;
        var t=(TextureImporter)assetImporter;
        t.sRGBTexture=assetPath.EndsWith("_Color.jpg");
        t.textureType=assetPath.EndsWith("_NormalGL.png")?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.flipGreenChannel=false; t.maxTextureSize=4096; t.anisoLevel=8; t.filterMode=FilterMode.Trilinear;
    }
}
public static class EastStreamScannedGround
{
    internal const string Art="Assets/_Project/Art/materials_pbr/EastStream";
    const string Source="../02_assets/materials_pbr/external_terrain_pbr";
    internal static readonly string[] Sets={"pine_needles_floor","muddy_gravel_path","wet_river_pebbles","mossy_woodland_soil"};
    public static void Sync()
    {
        if(!File.Exists(Source+"/manifest.json")) return;
        var sets=JObject.Parse(File.ReadAllText(Source+"/manifest.json"))["sets"];
        foreach(string id in Sets) {
            foreach(var pair in (JObject)sets[id]["maps"]) {
                string file=(string)pair.Value["file"];
                NormalizedFoliageLibrary.Require(file.StartsWith(id+"/"+id+"_") && !file.Contains(".."),file);
                string from=Source+"/"+file, dest=Art+"/"+file, hash=(string)pair.Value["sha256"];
                NormalizedFoliageLibrary.Require(NormalizedFoliageLibrary.Hash(from)==hash,"Terrain source hash: "+file);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if(!File.Exists(dest)||NormalizedFoliageLibrary.Hash(dest)!=hash) File.Copy(from,dest,true);
            }
        }
        foreach(string file in new[]{"manifest.json","LICENSES.md"})
            if(!File.Exists(Art+"/"+file)||NormalizedFoliageLibrary.Hash(Art+"/"+file)!=NormalizedFoliageLibrary.Hash(Source+"/"+file)) File.Copy(Source+"/"+file,Art+"/"+file,true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }
    internal static float PathDistance(Vector2 p) => Mathf.Abs(p.y-(29.9f+2.4f*Mathf.Sin((p.x-322)*.17f)+.09f*(p.x-330)));
    internal static void Build(GameObject root, Terrain terrain, EastStreamScatterSurvey survey)
    {
        Sync();
        if(!File.Exists(Art+"/manifest.json"))return;
        var data=JObject.Parse(File.ReadAllText(Art+"/manifest.json"))["sets"];
        var m=new Material(Shader.Find("Sin/Lookdev/Scanned Ground")){enableInstancing=true};
        for(int i=0;i<Sets.Length;i++) {
            var set=data[Sets[i]];
            foreach(string channel in new[]{"Color","NormalGL","Roughness","AO"})
                m.SetTexture("_"+channel+i,EastStreamScatterAssets.Require<Texture2D>(Art+"/"+(string)set["maps"][channel]["file"]));
            m.SetFloat("_Scale"+i,1000f/(float)set["tile_size_mm"][0]);
        }
        m=EastStreamV2.Store("Scanned ground.mat",m);
        const int side=161;
        var vertices=new Vector3[side*side]; var normals=new Vector3[vertices.Length]; var weights=new Color[vertices.Length];
        var indices=new int[(side-1)*(side-1)*6]; int tri=0;
        var collider=terrain.GetComponent<TerrainCollider>(); var origin=terrain.GetPosition(); var size=terrain.terrainData.size;
        for(int z=0;z<side;z++) for(int x=0;x<side;x++) {
            var p=new Vector2(310+x*.25f,17+z*.25f); int i=z*side+x;
            var ray=new Ray(new Vector3(p.x,origin.y+size.y+1,p.y),Vector3.down);
            NormalizedFoliageLibrary.Require(collider.Raycast(ray,out var hit,size.y+2),"Terrain projection "+p);
            vertices[i]=hit.point+Vector3.up*.027f;
            normals[i]=terrain.terrainData.GetInterpolatedNormal((p.x-origin.x)/size.x,(p.y-origin.z)/size.z);
            float field=Mathf.PerlinNoise(p.x*.39f,p.y*.39f), bank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.61f,survey.Bank(p)+field*.085f));
            float path=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,1.75f,PathDistance(p)+(field-.5f)*.75f));
            path*=Mathf.Lerp(.32f+.45f*field,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.43f,PathDistance(p))));
            float pine=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.79f,field+Mathf.Clamp01((29-p.y)*.17f)*.36f));
            weights[i]=new Color((1-bank)*(1-path)*pine,(1-bank)*path,bank,(1-bank)*(1-path)*(1-pine));
            if(x==0||z==0)continue;
            int a=i-side-1,b=i-side,c=i-1; indices[tri++]=a; indices[tri++]=c; indices[tri++]=b;
            indices[tri++]=b; indices[tri++]=c; indices[tri++]=i;
        }
        var mesh=new Mesh{vertices=vertices,normals=normals,colors=weights,triangles=indices};
        var go=new GameObject("Surveyed 40m ground",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(root.transform,false); go.GetComponent<MeshFilter>().sharedMesh=EastStreamV2.Store("Ground surface.asset",mesh);
        var r=go.GetComponent<MeshRenderer>(); r.sharedMaterial=m; r.shadowCastingMode=ShadowCastingMode.Off;
    }
}
