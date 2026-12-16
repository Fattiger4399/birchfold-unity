using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class EastStreamWater
{
    const string Base = "Assets/_Project/Lookdev", Folder = Base + "/Generated/Water", Label = "EastStreamWaterOwned";
    static float Radius(Vector2 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y));
    static Vector2 XZ(Vector3 p) => new Vector2(p.x,p.z);
    static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    static T Store<T>(string file, T value, bool preserve = false) where T : Object
    {
        string path = Folder + "/" + file;
        try {
            value.name = Path.GetFileNameWithoutExtension(file);
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset is T old && AssetDatabase.GetLabels(old).Contains(Label)) {
                if (!preserve) { EditorUtility.CopySerializedIfDifferent(value,old); AssetDatabase.SaveAssetIfDirty(old); }
                return old;
            }
            Check(!asset && !File.Exists(path) && !File.Exists(path+".meta"), "Refusing to replace unowned water asset: " + path);
            AssetDatabase.CreateAsset(value,path); AssetDatabase.SetLabels(value,new[]{Label}); return value;
        } finally { if (!EditorUtility.IsPersistent(value)) Object.DestroyImmediate(value); }
    }

    // A periodic, linear XY slope tile; both physical scales use independent advection and mip filtering.
    static Texture2D Ripples()
    {
        const int n = 128;
        var tex = new Texture2D(n,n,TextureFormat.RGBA32,true,true) { wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Trilinear, anisoLevel=4 };
        var p = new Color32[n*n];
        for (int k=0;k<p.Length;k++) {
            float x=(k%n+.5f)*2*Mathf.PI/n, y=(k/n+.5f)*2*Mathf.PI/n;
            float bend=2*x+.73f*Mathf.Sin(y), a=Mathf.Cos(3*y+1.35f*Mathf.Sin(bend)), b=Mathf.Cos(5*y-x+1.2f*Mathf.Sin(x+y));
            float u=.18f*a*Mathf.Cos(bend)+.082f*b*(-1+1.2f*Mathf.Cos(x+y));
            float v=.21f*a+.11f*b+.043f*Mathf.Cos(7*y+2*x);
            p[k]=new Color(.5f+.5f*u,.5f+.5f*v,1,1);
        }
        tex.SetPixels32(p); tex.Apply(true); return Store("Stream ripple slopes.asset",tex,true);
    }

    static Material Surface(string file, string shaderFile, Texture waves = null)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Base+"/Shaders/"+shaderFile+".shader");
        Check(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "Missing or broken lookdev shader: "+shaderFile);
        var m = new Material(shader) { enableInstancing=true }; if (waves) m.SetTexture("_WaveNormal",waves);
        var saved = Store(file,m,true);
        Check(saved.shader == shader && (!waves || saved.GetTexture("_WaveNormal")), "Invalid owned water material: "+file); return saved;
    }

    static Mesh Portion(List<int> tris, Vector3[] p, Vector3[] normals, Vector2[] flow, Vector2[] delta, Color[] colors)
    {
        var ids=tris.Distinct().ToArray(); var map=new int[p.Length]; for (int k=0;k<ids.Length;k++) map[ids[k]]=k;
        var mesh=new Mesh { vertices=ids.Select(k=>p[k]).ToArray(), normals=ids.Select(k=>normals[k]).ToArray(), uv=ids.Select(k=>flow[k]).ToArray(),
            uv2=ids.Select(k=>delta[k]).ToArray(), colors=ids.Select(k=>colors[k]).ToArray() };
        mesh.SetTriangles(tris.Select(k=>map[k]).ToArray(),0); return mesh;
    }

    static Mesh Bank(TerrainCollider land, Vector2 center, Vector3[] world, Vector2[] flow, Matrix4x4 toLocal)
    {
        var vertices=new List<Vector3>(); var normals=new List<Vector3>(); var uv=new List<Vector2>(); var delta=new List<Vector2>(); var tris=new List<int>();
        var stations=Enumerable.Range(0,flow.Length).Where(k=>flow[k].x<.001f || flow[k].x>.999f).GroupBy(k=>flow[k].y).OrderBy(s=>s.Key).ToArray();
        float top=land.bounds.max.y+1;
        RaycastHit Ground(Vector3 p) {
            Check(land.Raycast(new Ray(new Vector3(p.x,top,p.z),Vector3.down),out var hit,land.bounds.size.y+2),"Wet bank missed surveyed TerrainCollider at "+p);
            return hit;
        }
        for (int side=0;side<2;side++) {
            int previous=-1;
            foreach (var row in stations) {
                Vector3 a=world[row.First(k=>flow[k].x<.001f)], b=world[row.First(k=>flow[k].x>.999f)], edge=side==0?a:b;
                if (Radius(XZ(edge)-center)>22.6f) { previous=-1; continue; }
                var axis=edge-(a+b)*.5f; axis.y=0; axis.Normalize();
                // The RAW triangulation differs slightly from the source FBX survey. Solve its actual waterline first.
                float low=-.65f, high=.9f;
                for (int j=0;j<7;j++) { float d=(low+high)*.5f; if (Ground(edge+axis*d).point.y<edge.y+.012f) low=d; else high=d; }
                float width=Mathf.Lerp(.6f,1.5f,Mathf.PerlinNoise(edge.x*.41f,edge.z*.41f)); int first=vertices.Count;
                for (int j=0;j<=4;j++) {
                    float t=j*.25f; var hit=Ground(edge+axis*(high+Mathf.Lerp(-.12f,width,t)));
                    var uvGround=hit.point-land.transform.position; var size=land.terrainData.size;
                    var normal=land.terrainData.GetInterpolatedNormal(uvGround.x/size.x,uvGround.z/size.z);
                    vertices.Add(toLocal.MultiplyPoint3x4(hit.point)); normals.Add(toLocal.inverse.transpose.MultiplyVector(normal).normalized);
                    uv.Add(new Vector2(t,row.Key)); delta.Add(XZ(hit.point)-center);
                    if (j!=0 && previous>=0) { int p=previous+j,q=first+j; tris.AddRange(new[]{p-1,q-1,p,p,q-1,q}); }
                }
                previous=first;
            }
        }
        Check(tris.Count>=12, "Slice has no surveyed wet banks");
        var mesh=new Mesh(); mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0,uv); mesh.SetUVs(1,delta); mesh.SetTriangles(tris,0); return mesh;
    }

    static MeshRenderer Draw(GameObject group, string name, Mesh mesh, Material material, MeshRenderer original)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.transform.SetParent(group.transform,false); go.layer=original.gameObject.layer;
        go.GetComponent<MeshFilter>().sharedMesh=mesh; var r=go.GetComponent<MeshRenderer>(); r.sharedMaterial=material;
        r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=original.receiveShadows; r.sortingLayerID=original.sortingLayerID; r.sortingOrder=original.sortingOrder; return r;
    }

    public static void Build(GameObject root, Vector2 center)
    {
        Check(root && root.scene.IsValid() && !EditorApplication.isPlayingOrWillChangePlaymode && float.IsFinite(center.x) && float.IsFinite(center.y), "Expected an Edit Mode scene root and finite world X/Z");
        Check(!root.transform.Find("Water"),"Build water into a fresh staging root, not an occupied Water node");
        var terrainRoot=root.scene.GetRootGameObjects().Single(x=>x.name=="Birchfold_Generated").transform.Find("01_Terrain");
        var r=terrainRoot.Find("Stream_Water").GetComponentsInChildren<MeshRenderer>(true).Single(x=>AssetDatabase.GetAssetPath(x.GetComponent<MeshFilter>()?.sharedMesh)==Birchfold.BirchfoldLibraryPaths.Art("models/Stream_Water.fbx"));
        var src=r.GetComponent<MeshFilter>().sharedMesh; var land=terrainRoot.Find("Terrain_Surface").GetComponent<TerrainCollider>();
        Check(land && r.enabled && r.sharedMaterials.Length==1 && r.sharedMaterial && r.sharedMaterial.shader.name=="Birchfold/StreamWater" && src.isReadable && src.subMeshCount==1, "Expected original readable stream and surveyed land");
        foreach (string dir in new[]{Base+"/Generated",Folder}) if (!AssetDatabase.IsValidFolder(dir)) Check(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(dir.Substring(0,dir.LastIndexOf('/')),Path.GetFileName(dir))),"Cannot create "+dir);
        var flow=src.uv; var colors=src.colors; var world=src.vertices.Select(r.transform.TransformPoint).ToArray(); var delta=world.Select(v=>XZ(v)-center).ToArray();
        var local=root.transform.worldToLocalMatrix; var p=world.Select(local.MultiplyPoint3x4).ToArray(); var normalMatrix=(local*r.localToWorldMatrix).inverse.transpose;
        var normals=src.normals.Select(n=>normalMatrix.MultiplyVector(n).normalized).ToArray();
        Check(flow.Length==p.Length && colors.Length==p.Length && normals.Length==p.Length,"Stream FBX lost its flow, dye or normals");
        var outside=new List<int>(); var inside=new List<int>(); var all=src.triangles;
        for (int k=0;k<all.Length;k+=3) {
            int a=all[k],b=all[k+1],c=all[k+2]; var u=delta[a]; var v=delta[b]; var w=delta[c];
            if (Radius(u)>18 || Radius(v)>18 || Radius(w)>18) { outside.Add(a); outside.Add(b); outside.Add(c); }
            Vector2 lo=Vector2.Min(u,Vector2.Min(v,w)),hi=Vector2.Max(u,Vector2.Max(v,w));
            if (lo.x<=20 && lo.y<=20 && hi.x>=-20 && hi.y>=-20) { inside.Add(a); inside.Add(b); inside.Add(c); }
        }
        Check(inside.Count>0 && outside.Count>0 && inside.Count+outside.Count>=all.Length,"Stream cut lost geometry or missed the 40m slice");
        var bank=Store("Wet banks.asset",Bank(land,center,world,flow,local));
        var waterMesh=Store("Local stream.asset",Portion(inside,p,normals,flow,delta,colors));
        var restMesh=Store("Original stream remainder.asset",Portion(outside,p,normals,flow,delta,colors));
        var waterMat=Surface("Local stream.mat","Sin_RealisticStreamWater",Ripples()); var wetMat=Surface("Wet banks.mat","Sin_WaterWetBank");
        var group=new GameObject("Water"); group.transform.SetParent(root.transform,false);
        var rest=Draw(group,"Original water outside slice",restMesh,r.sharedMaterial,r);
        var water=Draw(group,"Shallow stream",waterMesh,waterMat,r); var shore=Draw(group,"Wet shore",bank,wetMat,r);
        var scope=group.AddComponent<EastStreamWaterVisibility>(); scope.source=r; scope.replacements=new[]{rest,water,shore};
    }
}
