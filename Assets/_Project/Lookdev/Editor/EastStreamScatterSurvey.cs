using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// World-space survey, read without changing any source importer or colliding with the roof/water above a root.
internal sealed class EastStreamScatterSurvey
{
    const string TerrainFiles = "Assets/_Project/Art/worlds/birchfold/terrain/", Extra = "Assets/_Project/Lookdev/ScatterSurvey/";
    readonly Terrain terrain;
    readonly TerrainCollider collider;
    readonly Vector3 origin,size;
    readonly Vector2 center;
    readonly Mask road,bed,bank,exclusion;
    readonly List<(Transform frame,Vector2 half)> buildings = new();
    internal readonly List<(Vector2 point,string kind)> contacts = new();
    internal readonly List<Vector2> trunks = new();
    internal int treeCount, buildingCount, fencePosts;

    sealed class Mask {
        readonly int w,h; readonly Color32[] pixels;
        internal Mask(string path,int width,int height) {
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try {
                if (!ImageConversion.LoadImage(tex,File.ReadAllBytes(path)) || tex.width!=width || tex.height!=height) throw new InvalidDataException("Invalid stream survey: "+path);
                w=tex.width; h=tex.height; pixels=tex.GetPixels32();
            } finally { Object.DestroyImmediate(tex); }
        }
        internal float At(Vector2 uv,int channel=0) {
            float x=uv.x*(w-1), z=uv.y*(h-1); int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(z);
            int ix=Math.Min(i+1,w-1),jz=Math.Min(j+1,h-1);
            int C(int u,int v)=>channel==0?pixels[v*w+u].r:pixels[v*w+u].g;
            return Mathf.Lerp(Mathf.Lerp(C(i,j),C(ix,j),x-i),Mathf.Lerp(C(i,jz),C(ix,jz),x-i),z-j)/255f;
        }
    }
    internal EastStreamScatterSurvey(GameObject root, Vector2 center) {
        this.center=center;
        var roots=root.scene.GetRootGameObjects();
        terrain=roots.SelectMany(o=>o.GetComponentsInChildren<Terrain>()).Single(t=>t.name=="Terrain_Surface");
        origin=terrain.GetPosition(); size=terrain.terrainData.size; collider=terrain.GetComponent<TerrainCollider>();
        if (!collider || collider.terrainData!=terrain.terrainData || terrain.transform.rotation!=Quaternion.identity || terrain.transform.lossyScale!=Vector3.one || Mathf.Abs(origin.x)+Mathf.Abs(origin.z)>.001f || size.x!=500 || size.z!=325 || center.x<20 || center.y<20 || center.x>480 || center.y>305) throw new InvalidDataException("East Stream terrain does not match the survey");
        road=new Mask(TerrainFiles+"road_mask.png",1024,1024); bank=new Mask(TerrainFiles+"stream_bank_mask.png",1024,1024);
        bed=new Mask(Extra+"stream_bed_mask.png",2048,1332); exclusion=new Mask(Extra+"scatter_exclusion_mask.png",2048,1332);
        // The road probe is from the original independent south-first survey (not a point fitted to this pilot).
        if (road.At(new Vector2(540/1023f,402/1023f))<.95f || bed.At(new Vector2(407.5f/500,262.5f/325))<.97f) throw new InvalidDataException("Stream survey orientation/coverage mismatch");
        foreach (var t in roots.SelectMany(o=>o.GetComponentsInChildren<Transform>())) {
            Vector2 p=XZ(t.position);
            if (Mathf.Abs(p.x-center.x)>34 || Mathf.Abs(p.y-center.y)>34 || t.IsChildOf(root.transform) || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
            var src=PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject); if (!src) continue;
            string id=src.name;
            if (id.StartsWith("Asset_Birch_") || id.StartsWith("Asset_Spruce_")) {
                if (Inside(p,0)) { contacts.Add((p,"Tree")); trunks.Add(p); treeCount++; }
            } else if (id.StartsWith("Asset_Wood_Fence_") || id=="Asset_Pasture_Gate") {
                bool gate=id=="Asset_Pasture_Gate";
                foreach(int side in new[]{-1,1}) { var point=XZ(t.TransformPoint(side*(gate?1.32f:.97f),0,gate?.664f:.056f)); if (Inside(point,0)) { contacts.Add((point,"Post")); fencePosts++; } }
            } else if (id.StartsWith("Asset_Farmhouse_") || id=="Asset_Wooden_Church" || id=="Asset_Hay_Shed" || id=="Asset_Timber_Church_Enterable") {
                id=id=="Asset_Timber_Church_Enterable"?"Asset_Wooden_Church":id.Replace("_Enterable","");
                var half=Birchfold.BirchfoldGroundUpgrade.Footprint(id).half; buildings.Add((t,half)); buildingCount++;
                foreach (int side in new[]{-1,1}) foreach(float along in new[]{-.7f,0,.7f}) {
                    void Wall(float x,float z) { var point=XZ(t.TransformPoint(x,0,z)); if (Inside(point,0)) contacts.Add((point,"Wall")); }
                    Wall(half.x*side,half.y*along); Wall(half.x*along,half.y*side);
                }
            }
        }
    }
    internal static Vector2 XZ(Vector3 p)=>new(p.x,p.z);
    Vector2 UV(Vector2 p)=>new((p.x-origin.x)/size.x,(p.y-origin.z)/size.z);
    bool Inside(Vector2 p,float inset)=>Mathf.Abs(p.x-center.x)<=20-inset && Mathf.Abs(p.y-center.y)<=20-inset;
    internal float Bank(Vector2 p)=>bank.At(UV(p));
    internal float Bed(Vector2 p)=>bed.At(UV(p));
    static readonly Vector2[] Surround={Vector2.zero,Vector2.right,Vector2.up,Vector2.left,Vector2.down,new(.7071f,.7071f),new(-.7071f,.7071f),new(.7071f,-.7071f),new(-.7071f,-.7071f)};
    internal bool Clear(Vector2 p,bool tree,float radius) {
        if (!Inside(p,radius)) return false;
        foreach(var d in Surround) {
            var q=p+d*radius; var uv=UV(q);
            if (road.At(uv)>.035f || exclusion.At(uv,tree?0:1)>.001f || bed.At(uv)>=.5f) return false;
            foreach(var b in buildings) {
                var local=b.frame.InverseTransformPoint(new Vector3(q.x,b.frame.position.y,q.y));
                if (Mathf.Abs(local.x)<b.half.x && Mathf.Abs(local.z)<b.half.y) return false;
            }
        }
        return true;
    }
    internal bool Ground(Vector2 p,out RaycastHit hit) {
        var ray=new Ray(new Vector3(p.x,origin.y+size.y+2,p.y),Vector3.down);
        return collider.Raycast(ray,out hit,size.y+4) && hit.normal.y>.52f;
    }
}
