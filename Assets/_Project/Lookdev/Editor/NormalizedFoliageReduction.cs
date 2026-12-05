using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// The 27 two-level scans contain small, disconnected leaf cards. Collapse short edges
// within each submesh, keeping the surviving vertex's authored atlas UV and normal.
internal static class NormalizedFoliageReduction
{
    internal static Mesh Reduce(Mesh source)
    {
        var mesh=Object.Instantiate(source); var vertices=source.vertices;
        for(int sub=0;sub<source.subMeshCount;sub++) {
            var indices=source.GetTriangles(sub); var edges=new HashSet<(int a,int b)>();
            for(int i=0;i<indices.Length;i+=3) for(int j=0;j<3;j++) {
                int a=indices[i+j], b=indices[i+(j+1)%3]; edges.Add(a<b?(a,b):(b,a));
            }
            var parents=Enumerable.Range(0,vertices.Length).ToArray();
            int Root(int i) { while(parents[i]!=i){parents[i]=parents[parents[i]]; i=parents[i];} return i; }
            var triangles=new List<int>(indices.Length);
            foreach (var edge in edges.OrderBy(e=>(vertices[e.a]-vertices[e.b]).sqrMagnitude).ThenBy(e=>e.a).ThenBy(e=>e.b)) {
                int a=Root(edge.a), b=Root(edge.b); if(a==b) continue; parents[b]=a;
                triangles.Clear();
                for(int i=0;i<indices.Length;i+=3) {
                    int u=Root(indices[i]),v=Root(indices[i+1]),w=Root(indices[i+2]);
                    if(u==v||v==w||u==w) continue; triangles.Add(u);triangles.Add(v);triangles.Add(w);
                }
                if(triangles.Count<=Mathf.Max(3,indices.Length*.48f) && triangles.Count>0) break;
            }
            NormalizedFoliageLibrary.Require(triangles.Count>0 && triangles.Count<indices.Length,source.name+" LOD reduction");
            mesh.SetTriangles(triangles,sub,false);
        }
        mesh.Optimize(); mesh.RecalculateBounds(); return mesh;
    }
}
