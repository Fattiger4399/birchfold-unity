using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Birchfold
{
    public static partial class BirchfoldCh2World
    {
        static Vector2 XZ(Vector3 p)=>new(p.x,p.z);
        static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
        {
            var ab=b-a;
            return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.00001f))).magnitude;
        }
        static float Ground(Vector2 p)=>land.GetPosition().y+land.terrainData.GetInterpolatedHeight(p.x/1000,p.y/650);
        static float[] Clearance(Texture2D mask)
        {
            int w=mask.width,h=mask.height; var values=mask.GetPixels32();
            var d=new float[w*h]; float dx=1000f/w,dz=650f/h,diag=Mathf.Sqrt(dx*dx+dz*dz);
            for(int i=0;i<d.Length;i++) d[i]=values[i].r>16?0:2000;
            for(int pass=0;pass<2;pass++)
            {
                int s=pass==0?1:-1;
                for(int iy=0;iy<h;iy++) for(int ix=0;ix<w;ix++)
                {
                    int x=s>0?ix:w-1-ix,y=s>0?iy:h-1-iy,i=y*w+x;
                    if(ix>0)d[i]=Mathf.Min(d[i],d[i-s]+dx);
                    if(iy==0)continue;
                    d[i]=Mathf.Min(d[i],d[i-s*w]+dz);
                    if(ix>0)d[i]=Mathf.Min(d[i],d[i-s*(w+1)]+diag);
                    if(ix+1<w)d[i]=Mathf.Min(d[i],d[i-s*(w-1)]+diag);
                }
            }
            return d;
        }
        // Cluster in model space, retaining the source material indices for the shared instanced renderer.
        static Mesh DistantMesh(string key,Mesh near,int bins)
        {
            Vector3 min=near.bounds.min;
            float step=Mathf.Max(near.bounds.size.x,near.bounds.size.y,near.bounds.size.z)/bins;
            var verts=near.vertices; var uv=near.uv;
            var cells=new Dictionary<Vector3Int,int>(); var mapped=new int[verts.Length];
            var pos=new List<Vector3>(); var tex=new List<Vector2>(); var count=new List<int>();
            for(int i=0;i<verts.Length;i++)
            {
                var cell=Vector3Int.FloorToInt((verts[i]-min)/step);
                if(!cells.TryGetValue(cell,out int index))
                {index=cells.Count;cells.Add(cell,index);pos.Add(Vector3.zero);tex.Add(Vector2.zero);count.Add(0);}
                pos[index]+=verts[i]; if(uv.Length==verts.Length)tex[index]+=uv[i];
                count[index]++; mapped[i]=index;
            }
            for(int i=0;i<pos.Count;i++){pos[i]/=count[i];tex[i]/=count[i];}
            var mesh=new Mesh(); mesh.SetVertices(pos); mesh.SetUVs(0,tex); mesh.subMeshCount=near.subMeshCount;
            for(int s=0;s<near.subMeshCount;s++)
            {
                var tri=near.GetTriangles(s); var ix=new List<int>(); var used=new HashSet<(int,int,int)>();
                for(int i=0;i<tri.Length;i+=3)
                {
                    int a=mapped[tri[i]],b=mapped[tri[i+1]],c=mapped[tri[i+2]];
                    if(a==b||b==c||a==c)continue;
                    if(b<a&&b<c)(a,b,c)=(b,c,a); else if(c<a&&c<b)(a,b,c)=(c,a,b);
                    if(used.Add((a,b,c)))ix.AddRange(new[]{a,b,c});
                }
                mesh.SetTriangles(ix,s);
            }
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return Store("Assets/_Project/Art/"+ModelType(key)+"/meshes/"+key+"_Far.asset",mesh);
        }
        static void Scatter(Transform root)
        {
            string[] keys={"ch2_snow_pine","ch2_charred_pine","ch2_canyon_rock"};
            int[] targets={3252,419,15830}; // Stage 5 census; the handoff supplies prototypes, not scatter transforms.
            var roads=Clearance(masks["roads"]); var river=Clearance(masks["river"]);
            int w=masks["roads"].width,h=masks["roads"].height;
            var poi=manifest["pois"].ToDictionary(r=>(string)r["site_id"],r=>XZ(V(r["position"])));
            var corridors=manifest["pois"].Select(r=>(poi[(string)r["site_id"]],poi[(string)r["sight_target_site"]])).ToArray();
            var foundations=manifest["buildings"].Select(r=>(XZ(V(r["position"])),V(r["scale"]).x*8f)).ToArray();
            var cameraPoints=manifest["cameras"].Skip(1).Select(r=>XZ(V(r["position"]))).ToArray();
            var rand=new System.Random(140317); float Next()=>(float)rand.NextDouble();
            var far=new Mesh[keys.Length];
            using var buffer=new MemoryStream();
            using(var wr=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true))
            {
                wr.Write(BirchfoldFoliageRenderer.BinaryVersion); wr.Write(keys.Length);
                for(int p=0;p<keys.Length;p++)
                {
                    string key=keys[p]; var cells=new SortedDictionary<int,List<Vector3>>();
                    far[p]=DistantMesh(key,models[key].GetComponentInChildren<MeshFilter>().sharedMesh,p==2?4:p==0?8:16);
                    var occupied=new HashSet<Vector2Int>();
                    for(int accepted=0,attempt=0;accepted<targets[p];attempt++)
                    {
                        Check(attempt<2000000,"Exhausted scatter habitat for "+key);
                        var q=new Vector2(1+998*Next(),1+648*Next()); float u=q.x/1000,v=q.y/650;
                        int i=Math.Min(h-1,(int)(v*h))*w+Math.Min(w-1,(int)(u*w));
                        if(roads[i]<6.5f || river[i]<10.5f || foundations.Any(f=>(q-f.Item1).sqrMagnitude<f.Item2*f.Item2)
                            || corridors.Any(line=>SegmentDistance(q,line.Item1,line.Item2)<7.6f) ||
                            cameraPoints.Any(c=>(q-c).sqrMagnitude<90)) continue;
                        float burn=Mask("cinder",u,v), slope=land.terrainData.GetSteepness(u,v);
                        float patch=Mathf.PerlinNoise(q.x*.014f,q.y*.014f);
                        if(p==0 && (burn>.33f || slope>48 || patch<.36f || (u>.72f && Next()<.68f)))continue;
                        if(p==1 && (burn<.22f && (u<.59f||patch>.39f)))continue;
                        if(p==2 && slope<16 && Next()<.77f)continue;
                        if(!occupied.Add(Vector2Int.FloorToInt(q/(p==2?1.3f:4.4f))))continue;
                        int cell=(int)(q.y/44)*32+(int)(q.x/44);
                        if(!cells.TryGetValue(cell,out var points))cells.Add(cell,points=new List<Vector3>());
                        points.Add(new Vector3(q.x,Ground(q)-(p==2?.08f:.04f),q.y)); accepted++;
                    }
                    wr.Write(key);wr.Write(cells.Count);
                    foreach(var cell in cells.Values)
                    {
                        wr.Write(cell.Count);
                        foreach(var q in cell)
                        {
                            float size=p==2?.28f+Next()*1.12f:.60f+.62f*Next();
                            wr.Write(q.x);wr.Write(q.z);wr.Write(q.y);
                            wr.Write(0f);wr.Write(0f);wr.Write(Next()*2*Mathf.PI);
                            wr.Write(size);wr.Write(size);wr.Write(size*(.9f+.2f*Next()));
                        }
                    }
                }
            }
            string path=Art+"/Scatter/BlackanvilEcology.bytes";
            File.WriteAllBytes(path,buffer.ToArray());AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var gpu=Child(root,"Winter Ecology").gameObject.AddComponent<BirchfoldFoliageRenderer>();
            gpu.Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(path),keys.Select(k=>models[k]).ToArray(),far);
            var settings=new SerializedObject(gpu);settings.FindProperty("castShadows").boolValue=false;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
