using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Birchfold
{
    public static partial class BirchfoldCh2World
    {
        static string SafeName(string raw) => raw.Replace("BA | weathered ","Weathered_").Replace(' ','_');

        // Bilinearly crossfade four noise domains so the two edges of a repeating tile meet.
        static float TileNoise(float x,float y,float sx,float sy,float seed)
        {
            float u=x*sx+seed, v=y*sy+seed*.67f;
            float ax=Mathf.SmoothStep(0,1,x), ay=Mathf.SmoothStep(0,1,y);
            return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(u,v),Mathf.PerlinNoise(u-sx,v),ax),
                Mathf.Lerp(Mathf.PerlinNoise(u,v-sy),Mathf.PerlinNoise(u-sx,v-sy),ax),ay);
        }
        static Texture2D Texture(string id,int size,Func<float,float,Color> sample,string root=Art)
        {
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,false) {wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            var colors=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) colors[y*size+x]=sample((float)x/size,(float)y/size);
            tex.SetPixels32(colors); tex.Apply(true);
            return Store(root+"/Textures/"+id+".asset",tex);
        }
        static Color Ramp(JToken[] keys,float n)
        {
            for(int i=1;i<keys.Length;i++) if(n<(float)keys[i]["position"])
                return Color.Lerp(RGB(keys[i-1]["rgba_linear"]),RGB(keys[i]["rgba_linear"]),
                    Mathf.InverseLerp((float)keys[i-1]["position"],(float)keys[i]["position"],n));
            return RGB(keys[keys.Length-1]["rgba_linear"]);
        }
        static Material Lit(string id,Color color,float smooth)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name=id,enableInstancing=true};
            m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",smooth);
            return m;
        }
        static void Transparent(Material m)
        {
            m.SetFloat("_Surface",1); m.SetFloat("_Blend",0);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite",0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType","Transparent"); m.renderQueue=(int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster",false);
        }
        static void BuildAssets()
        {
            foreach(var pair in (JObject)manifest["materials"])
            {
                string id=pair.Key, file=SafeName(id); var row=pair.Value;
                var mat=Lit(id,RGB(row["base_color_linear"]).gamma,1-(float)row["roughness"]);
                mat.SetFloat("_Metallic",(float)row["metallic"]);
                var keys=row["color_ramp"]?.ToArray();
                if(keys!=null && keys.Length>1)
                {
                    bool grain=id.Contains("oak")||id.Contains("Bark")||id.Contains("cut")||id.Contains("tar");
                    var tex=Texture(file,128,(x,y)=>{
                        float n=.55f*TileNoise(x,y,grain?18:4,grain?2:4,2)+.30f*TileNoise(x,y,25,grain?4:25,23)+.15f*TileNoise(x,y,92,80,51);
                        return Ramp(keys,Mathf.Clamp01(.50f+(n-.50f)*1.85f)).gamma;
                    },PaletteArt);
                    mat.SetTexture("_BaseMap",tex); mat.SetColor("_BaseColor",Color.white);
                }
                float emission=(float)row["emission_strength"];
                if(emission>0)
                {
                    mat.EnableKeyword("_EMISSION");
                    Color glow=RGB(row["emission_color_linear"])*(emission*(id=="MAT_BA_lava"?2.1f:1.4f));
                    if(id=="MAT_BA_glass") mat.SetColor("_BaseColor",new Color(1,.72f,.52f));
                    mat.SetColor("_EmissionColor",glow);
                    mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                if(id=="MAT_BA_quench_vapour") {Transparent(mat);mat.SetColor("_BaseColor",Color.clear);}
                if(id.Contains("needles")||id.Contains("Pine faces"))
                {
                    mat.SetFloat("_Cull",(float)CullMode.Off); mat.SetFloat("_AlphaClip",1);
                    mat.SetFloat("_Cutoff",.45f); mat.EnableKeyword("_ALPHATEST_ON"); mat.doubleSidedGI=true;
                    mat.renderQueue=(int)RenderQueue.AlphaTest; mat.SetOverrideTag("RenderType","TransparentCutout");
                }
                palette[id]=Store(PaletteArt+"/Materials/"+file+".mat",mat);
            }
            foreach(var pair in (JObject)manifest["assets"])
            {
                string key=pair.Key, path=HandoffPath((string)pair.Value["fbx"]);
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.bakeAxisConversion=true; importer.useFileScale=true; importer.globalScale=1;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
                importer.importCameras=false; importer.importLights=false; importer.importAnimation=false;
                importer.isReadable=key.Contains("pine")||key.Contains("rock")||key.Contains("bridge");
                var mapped=importer.GetExternalObjectMap();
                var embedded=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(m=>m.name)
                    .Concat(mapped.Keys.Where(k=>k.type==typeof(Material)).Select(k=>k.name)).ToHashSet();
                foreach(string slot in pair.Value["materials"])
                {
                    // ModelImporter replaces reserved filename characters in embedded FBX slot names on Windows.
                    string clean=slot.Replace('|','_');
                    string actual=embedded.Contains(clean)?clean:slot;
                    var source=new AssetImporter.SourceAssetIdentifier(typeof(Material),actual);
                    var rawSource=new AssetImporter.SourceAssetIdentifier(typeof(Material),slot);
                    if(actual!=slot && mapped.ContainsKey(rawSource)) importer.RemoveRemap(rawSource);
                    importer.AddRemap(source,palette[slot]);
                }
                importer.SaveAndReimport();
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var wrapper=new GameObject(key);
                try
                {
                    var child=(GameObject)PrefabUtility.InstantiatePrefab(model,wrapper.transform);
                    var expected=new HashSet<Material>(pair.Value["materials"].Select(m=>palette[(string)m]));
                    var found=new HashSet<Material>(child.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials));
                    Check(found.Count > 0 && found.IsSubsetOf(expected),key+" FBX slots: "+string.Join(", ",found.Select(m=>m?m.name:"NULL")));
                    string prefabPath=ModelPrefab(key);
                    Folder(prefabPath.Substring(0,prefabPath.LastIndexOf('/')));
                    models[key]=PrefabUtility.SaveAsPrefabAsset(wrapper,prefabPath,out bool ok);
                    Check(ok,"Prefab save failed: "+key);
                }
                finally {Object.DestroyImmediate(wrapper);}
            }
            foreach(string id in new[]{"cinder","roads","river"})
            {
                string path=Art+"/terrain/"+id+"_mask.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.sRGBTexture=false; importer.isReadable=true; importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp; importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                masks[id]=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }
        static float Mask(string id,float u,float v)=>masks[id].GetPixelBilinear(u,v).r;
        static Terrain TerrainWorld(Transform root)
        {
            int n=(int)terrainMeta["resolution"];
            Vector3 size=V(terrainMeta["terrain_size"]), origin=V(terrainMeta["terrain_origin"]);
            var raw=File.ReadAllBytes(Art+"/terrain/"+terrainMeta["heightmap"]);
            Check(n==1025 && raw.Length==2*n*n && size==new Vector3(1000,185,650) && origin==new Vector3(0,10,0),"Terrain dimensions");
            var h=new float[n,n];
            for(int z=0,k=0;z<n;z++) for(int x=0;x<n;x++,k+=2) h[z,x]=(raw[k]+256*raw[k+1])/65535f;
            // Update in place to preserve the native terrain's alphamap subasset references.
            string path=Art+"/TerrainData/Blackanvil.asset";
            var data=AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if(!data) {data=new TerrainData();AssetDatabase.CreateAsset(data,path);}
            data.heightmapResolution=n; data.size=size; data.SetHeights(0,0,h);
            var layers=new List<TerrainLayer>();
            void Layer(string id,Color low,Color high,float tile,float smooth,float sx,float sy)
            {
                var layer=new TerrainLayer {tileSize=Vector2.one*tile,smoothness=smooth};
                layer.diffuseTexture=Texture("Ground_"+id,256,(x,y)=>{
                    float f=.49f*TileNoise(x,y,sx,sy,17)+.29f*TileNoise(x,y,26,20,42)+.22f*TileNoise(x,y,110,87,23);
                    return Color.Lerp(low,high,Mathf.Clamp01(.5f+2.8f*(f-.5f)));
                });
                layers.Add(Store(Art+"/TerrainData/"+id+".terrainlayer",layer));
            }
            Layer("WindSnow",new Color(.55f,.62f,.66f),new Color(.84f,.89f,.92f),6,.16f,4,10);
            Layer("Basalt",new Color(.10f,.14f,.17f),new Color(.40f,.45f,.47f),5,.14f,3,12);
            Layer("PitShale",new Color(.16f,.18f,.20f),new Color(.44f,.48f,.50f),4,.23f,6,18);
            Layer("Cinder",new Color(.17f,.15f,.16f),new Color(.35f,.29f,.28f),3,.12f,5,7);
            Layer("HaulRoad",new Color(.22f,.21f,.20f),new Color(.49f,.44f,.38f),5,.15f,3,16);
            Layer("BlueIce",new Color(.12f,.25f,.34f),new Color(.48f,.69f,.74f),9,.85f,4,16);
            data.terrainLayers=layers.ToArray();
            int res=1024; data.alphamapResolution=res; data.baseMapResolution=1024;
            var splat=new float[res,res,layers.Count];
            for(int z=0;z<res;z++) for(int x=0;x<res;x++)
            {
                float u=(x+.5f)/res,v=(z+.5f)/res;
                float y=data.GetInterpolatedHeight(u,v)+origin.y, slope=data.GetSteepness(u,v);
                float detail=.65f*Mathf.PerlinNoise(117*u,83*v)+.35f*Mathf.PerlinNoise(27*u,26*v);
                float rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(16,57,slope+48*(detail-.48f)));
                float pit=(1-Mathf.InverseLerp(18,75,y))*(.42f+.45f*detail);
                float ice=Mask("river",u,v);
                float r=Mask("roads",u,v);
                float shoulder=(Mask("roads",u+.002f,v)+Mask("roads",u-.002f,v)+Mask("roads",u,v+.003f)+Mask("roads",u,v-.003f))*.25f;
                float road=(.58f*r+.42f*shoulder)*(.62f+.27f*detail)*(1-ice);
                float bare=1-ice-road;
                float ash=Mask("cinder",u,v)*.40f;
                for(int j=0;j<6;j++)
                {
                    float a=j*Mathf.PI/3,offset=7+8*detail;
                    ash+=.10f*Mask("cinder",u+Mathf.Cos(a)*offset/1000,v+Mathf.Sin(a)*offset/650);
                }
                float cinder=Mathf.Clamp01(ash*(.72f+.36f*detail));
                splat[z,x,0]=bare*(1-cinder)*(1-pit)*(1-rock);
                splat[z,x,1]=bare*(1-cinder)*(1-pit)*rock;
                splat[z,x,2]=bare*(1-cinder)*pit; splat[z,x,3]=bare*cinder;
                splat[z,x,4]=road; splat[z,x,5]=ice;
            }
            data.SetAlphamaps(0,0,splat); Dirty(data);
            var go=Terrain.CreateTerrainGameObject(data); go.name="Blackanvil Terrain";
            go.transform.SetParent(root,false);go.transform.position=origin;
            var t=go.GetComponent<Terrain>(); t.heightmapPixelError=2; t.basemapDistance=1200;
            // Terrain holes support and all splat passes use the project's URP terrain shader.
            t.materialTemplate=Store(Art+"/Materials/BlackanvilTerrain.mat",new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")){enableInstancing=true});
            t.drawInstanced=true; t.Flush();
            return t;
        }
    }
}
