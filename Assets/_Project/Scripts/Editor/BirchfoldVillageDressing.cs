using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Birchfold.BirchfoldVillageDressing.Kind;

namespace Birchfold
{
    internal static class BirchfoldVillageDressing
    {
        internal enum Kind { Crate, Lamp, Wood, Sacks, Barrel, Hay, Cart, Fence, BirchA, BirchB, BirchC, Rock, Pebbles, Fern }
        static readonly string[] Names = { "Pine crate", "Tin lantern", "Split firewood", "Grain sacks", "Asset_Rain_Barrel", "Bound sheaves", "Handcart", "Asset_Wood_Fence_Intact", "Asset_Birch_Autumn_A", "Asset_Birch_Autumn_B", "Asset_Birch_Autumn_C", "Asset_Wet_Boulder_B", "Asset_Stream_Pebbles", "Asset_Fern_Cluster" };
        readonly struct Seat
        {
            internal readonly Kind kind;
            internal readonly Vector2 xz;
            internal readonly float yaw, scale;
            internal Seat(Kind kind, float x, float z, float yaw, float scale = 1) { this.kind=kind; xz=new(x,z); this.yaw=yaw; this.scale=scale; }
        }

        // Surveyed local metres for each occupied house; yaw is east towards north in the source survey.
        static readonly Seat[][] Households = {
            new Seat[]{new(Lamp,3.42f,6.66f,0), new(Wood,1.37f,6.67f,3), new(Barrel,1.37f,8.35f,6), new(Sacks,4.79f,7.38f,-6)},
            new Seat[]{new(Crate,-5.35f,-4.73f,97), new(Wood,-6.21f,-2.93f,85), new(Sacks,-7.33f,-1.13f,88)},
            new Seat[]{new(Crate,-3.89f,-6.82f,-1), new(Cart,-5.84f,-7.1f,2), new(Fence,-8.16f,-5.95f,95), new(Hay,-8.71f,-2.29f,83)},
            new Seat[]{new(Crate,-5.39f,1.87f,96), new(Sacks,-5.42f,3.67f,84), new(Wood,-5.41f,-0.53f,87)},
            new Seat[]{new(Crate,5.77f,-8.04f,88), new(Sacks,6.5f,-6.06f,91), new(Wood,7.41f,-4.09f,94)},
            new Seat[]{new(Crate,-1.95f,-6.69f,5), new(Cart,-3.89f,-6.93f,-7), new(Fence,-6.81f,-6.61f,-4), new(Wood,-8.04f,-5.22f,89), new(Sacks,-8.05f,-3.76f,92)},
            new Seat[]{new(Crate,4.1f,-6.08f,-3), new(Barrel,2.34f,-6.21f,0), new(Sacks,5.48f,-2.93f,93)},
            new Seat[]{new(Lamp,5.35f,-4.73f,94), new(Wood,5.37f,-2.93f,97), new(Sacks,3.51f,-6.01f,-5)},
            new Seat[]{new(Crate,7.6f,-5.95f,86), new(Cart,8.53f,-3.76f,89), new(Fence,10.11f,-4.49f,92), new(Hay,9.56f,-0.83f,95), new(Barrel,9.19f,2.1f,83)},
            new Seat[]{new(Crate,-5.92f,-8.04f,93), new(Wood,2.05f,-9.09f,6), new(Barrel,4.79f,-9.18f,-6)},
            new Seat[]{new(Lamp,-8.98f,2.84f,85), new(Wood,-9,0.86f,88), new(Barrel,-10.52f,4.82f,91)},
            new Seat[]{new(Crate,5.43f,-4.13f,92), new(Sacks,4.1f,-6.09f,5), new(Wood,7.5f,-4.73f,83)},
            new Seat[]{new(Crate,6.81f,-8.27f,-6), new(Cart,7.85f,-5.95f,87), new(Fence,8.96f,-3.03f,90), new(Hay,10.57f,-3.76f,93), new(Wood,11.32f,-5.95f,96)},
            new Seat[]{new(Lamp,3.51f,-6.15f,1), new(Barrel,7.83f,-4.13f,94), new(Sacks,7.73f,-2.33f,97)}
        };
        // World XZ seats along walklow, 3.55–3.94m from the surveyed centreline (~2m beyond its 3.2m FWHM).
        static readonly Seat[] Verge = {
            new(BirchA,94.74f,43.74f,269,.85f), new(BirchA,109.57f,38.88f,199,.89f), new(BirchC,129.14f,48.33f,118,.91f),
            new(BirchA,145.29f,44.27f,228,.89f), new(BirchC,138.54f,50.55f,267,.79f), new(BirchA,205.61f,50.03f,161,.84f),
            new(BirchA,213.4f,47.59f,233,.86f), new(BirchA,223.46f,43.44f,170,.82f), new(BirchA,246.24f,46.72f,234,.83f),
            new(BirchA,258.54f,47.67f,317,.84f), new(BirchA,285.12f,46.62f,349,.81f), new(BirchB,237.74f,47.72f,358,.85f),
            new(Fern,85.64f,33.14f,90,1.48f), new(Fern,101.59f,37.65f,192,1.74f), new(Fern,112.7f,46.34f,28,1.32f),
            new(Fern,124.91f,39.88f,109,1.55f), new(Fern,135.59f,41.95f,260,1.28f), new(Fern,146.42f,52.48f,190,1.38f),
            new(Fern,163.72f,56.91f,55,1.58f), new(Fern,181.1f,52.91f,307,1.23f), new(Fern,180.83f,60.46f,294,1.72f),
            new(Fern,190.31f,52.76f,79,1.46f), new(Fern,208.51f,56.91f,192,1.63f), new(Fern,215.07f,54.96f,307,1.45f),
            new(Fern,226.01f,50.59f,340,1.33f), new(Fern,236.65f,40.08f,288,1.65f), new(Fern,250.25f,46.85f,164,1.2f),
            new(Fern,253.5f,47.33f,206,1.41f), new(Fern,271.58f,50.79f,282,1.4f), new(Fern,281.27f,45.27f,82,1.71f),
            new(Fern,288.37f,55.41f,237,1.66f), new(Fern,304.68f,54.42f,169,1.35f), new(Rock,83.99f,32.41f,283,.44f),
            new(Rock,106,38.34f,297,.4f), new(Rock,123.18f,47.17f,126,.44f), new(Rock,139.56f,43.02f,191,.51f),
            new(Rock,161.04f,56.33f,234,.34f), new(Rock,182.77f,52.85f,273,.48f), new(Rock,188.62f,52.7f,31,.52f),
            new(Rock,209,48.85f,100,.44f), new(Rock,222.43f,51.83f,304,.39f), new(Rock,241.53f,47.02f,109,.48f),
            new(Rock,255.12f,39.71f,17,.32f), new(Rock,273.45f,51.13f,349,.32f), new(Rock,279.24f,44.93f,326,.44f),
            new(Rock,302.88f,53.52f,297,.44f), new(Pebbles,96.69f,36.4f,275,1.32f), new(Pebbles,106.65f,46.13f,210,1.52f),
            new(Pebbles,122.76f,39.85f,140,1.31f), new(Pebbles,140.92f,43.45f,71,1.64f), new(Pebbles,148.01f,52.55f,253,1.33f),
            new(Pebbles,183.58f,60.55f,284,1.29f), new(Pebbles,186.95f,52.91f,101,1.63f), new(Pebbles,202.18f,50.87f,262,1.39f),
            new(Pebbles,223.88f,51.36f,32,1.55f), new(Pebbles,234.94f,40.28f,275,1.54f), new(Pebbles,266.23f,41.36f,14,1.57f),
            new(Pebbles,269.84f,50.09f,302,1.63f), new(Pebbles,291.05f,56.19f,228,1.58f), new(Pebbles,301.05f,52.7f,257,1.57f)
        };

        static Vector3 XYZ(Vector2 xz) => new(xz.x,0,xz.y);
        static Vector2 XZ(Vector3 p) => new(p.x,p.z);
        static Rect Floor(Bounds b) => Rect.MinMaxRect(b.min.x,b.min.z,b.max.x,b.max.z);
        static Rect Pad(Rect r, float v) => Rect.MinMaxRect(r.xMin-v,r.yMin-v,r.xMax+v,r.yMax+v);
        static bool Tree(Kind kind) => kind==BirchA || kind==BirchB || kind==BirchC;
        static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(BirchfoldLibraryPaths.Prefab(name)) ?? throw new InvalidDataException("Missing environment prefab: "+name);
        static void Check(bool ok, string message) { if (!ok) throw new InvalidDataException("Birchfold set dressing: "+message); }

        // The handover merged the three bound sheaves into the shed. Cut the complete straw/twine islands,
        // not the shed, its bulk haystacks or its 166k-triangle shell. Preserve the authored atlas UVs.
        static (Mesh mesh, Material[] materials) Sheaves()
        {
            const string path="Assets/_Project/Data/Birchfold_BoundSheaves.asset", owner="BirchfoldBoundSheaves1";
            var shed=Prefab("Asset_Hay_Shed"); var filter=shed.GetComponentsInChildren<MeshFilter>().Single(); var src=filter.sharedMesh;
            var all=filter.GetComponent<MeshRenderer>().sharedMaterials;
            var slots=Enumerable.Range(0,all.Length).Where(i=>all[i] && all[i].name.Contains("_Hay · ")).OrderBy(i=>all[i].name,StringComparer.Ordinal).ToArray();
            var mats=slots.Select(i=>all[i]).ToArray(); Check(slots.Length==4 && mats.Any(m=>m.name.EndsWith("twine",StringComparison.Ordinal)),"shed straw or binding materials changed");
            string stamp=owner+"_"+AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(src));
            var saved=AssetDatabase.LoadMainAssetAtPath(path);
            if (saved || File.Exists(path))
            {
                Check(saved is Mesh && AssetDatabase.GetLabels(saved).Contains(owner),"refusing to overwrite unowned sheaf cache: "+path);
                if(AssetDatabase.GetLabels(saved).Contains(stamp)) return ((Mesh)saved,mats);
            }
            var matrix=shed.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            using var read=MeshUtility.AcquireReadOnlyMeshData(src); var data=read[0];
            using var pos=new NativeArray<Vector3>(data.vertexCount,Allocator.TempJob);
            using var nor=new NativeArray<Vector3>(data.vertexCount,Allocator.TempJob);
            using var uv=new NativeArray<Vector2>(data.vertexCount,Allocator.TempJob);
            data.GetVertices(pos); data.GetNormals(nor); data.GetUVs(0,uv);
            var vertices=new List<Vector3>(); var normals=new List<Vector3>(); var uvs=new List<Vector2>(); var map=new Dictionary<int,int>();
            var faces=slots.Select(i=>new List<int>()).ToArray();
            bool Inside(Vector3 p) => p.x>.08f && p.x<2f && p.z> -2.35f && p.z<-.45f && p.y>0 && p.y<1.5f;
            for(int sub=0;sub<slots.Length;sub++)
            {
                int slot=slots[sub]; using var indices=new NativeArray<int>((int)src.GetIndexCount(slot),Allocator.TempJob); data.GetIndices(indices,slot);
                for(int t=0;t<indices.Length;t+=3)
                {
                    int mask=0; for(int v=0;v<3;v++) if(Inside(matrix.MultiplyPoint3x4(pos[indices[t+v]]))) mask|=1<<v;
                    if(mask==0) continue; Check(mask==7,"sheaf selection cuts a straw triangle");
                    for(int v=0;v<3;v++) {int i=indices[t+v]; if(!map.TryGetValue(i,out int n)) { n=vertices.Count; map.Add(i,n); vertices.Add(matrix.MultiplyPoint3x4(pos[i])); normals.Add(matrix.MultiplyVector(nor[i]).normalized); uvs.Add(uv[i]); } faces[sub].Add(n);}
                }
            }
            int tris=faces.Sum(f=>f.Count)/3; Check(tris>29500 && tris<=30304 && faces.All(f=>f.Count>0),"expected three complete straw sheaves, found "+tris+" triangles");
            var bounds=new Bounds(vertices[0],Vector3.zero); foreach(var p in vertices) bounds.Encapsulate(p);
            var pivot=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z); for(int i=0;i<vertices.Count;i++) vertices[i]-=pivot;
            var mesh=new Mesh {name=Path.GetFileNameWithoutExtension(path),indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            try {
                mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0,uvs); mesh.subMeshCount=faces.Length;
                for(int i=0;i<faces.Length;i++) mesh.SetTriangles(faces[i],i,false); mesh.RecalculateBounds(); mesh.RecalculateTangents();
                if(saved){EditorUtility.CopySerialized(mesh,saved); EditorUtility.SetDirty(saved);} else {AssetDatabase.CreateAsset(mesh,path); saved=mesh;}
                AssetDatabase.SetLabels(saved,new[]{owner,stamp}); AssetDatabase.SaveAssetIfDirty(saved); return ((Mesh)saved,mats);
            } finally {if(!EditorUtility.IsPersistent(mesh)) UnityEngine.Object.DestroyImmediate(mesh);}
        }

        internal static void Build(BirchfoldGeneratedWorld world, Transform parent)
        {
            Check(world && parent && parent.IsChildOf(world.transform) && parent.childCount==0 && parent.gameObject.activeInHierarchy && (parent.lossyScale-Vector3.one).sqrMagnitude<1e-6f,"expected empty, active, unscaled staging group in the target world");
            var terrain=world.GetComponentsInChildren<Terrain>().Single(); var ground=terrain.GetComponent<TerrainCollider>(); Check(ground && ground.enabled,"terrain has no active collider");
            var architecture=world.transform.Find("02_Architecture"); Check(architecture,"missing surveyed architecture");
            var sources=Names.Where(n=>n!=Names[(int)Hay]).ToDictionary(n=>n,Prefab);
            var metrics=sources.ToDictionary(p=>p.Key,p=>{ var f=p.Value.GetComponentsInChildren<MeshFilter>().Single(); return BirchfoldFoliageRenderer.TransformBounds(p.Value.transform.worldToLocalMatrix*f.transform.localToWorldMatrix,f.sharedMesh.bounds); });
            var hay=Sheaves(); metrics.Add(Names[(int)Hay],hay.mesh.bounds);
            var origin=terrain.GetPosition(); var size=terrain.terrainData.size; var masks=new[]{"road","stream_bank","farmland"}.Select(n=>AssetDatabase.LoadAssetAtPath<Texture2D>(BirchfoldWorldImporter.Art+"/terrain/"+n+"_mask.png")).ToArray();
            Check(masks.All(m=>m && m.isReadable && m.width==1024 && m.height==1024),"expected readable source masks");
            float Mask(int k,Vector3 p) => masks[k].GetPixelBilinear(((p.x-origin.x)/size.x*1023+.5f)/1024,((p.z-origin.z)/size.z*1023+.5f)/1024).r;
            var occupied=new List<(Rect area,string name)>(); var stream=world.transform.Find("01_Terrain/Stream_Water"); var backdrop=world.transform.Find("01_Terrain/Backdrop");var skirt=world.seamlessInteriorsInstalled?world.transform.Find("01_Terrain/Vista_Surround"):null;
            // These renderers split the surveyed ribbon for display. Its bank is tested at each support point below.
            var waterOverlays = world.gameObject.scene.GetRootGameObjects()
                .SelectMany(root=>root.GetComponentsInChildren<EastStreamWaterVisibility>(true))
                .Where(scope=>scope.source && scope.replacements!=null)
                .SelectMany(scope=>scope.replacements).ToHashSet();
            Physics.SyncTransforms();
            foreach(var root in world.gameObject.scene.GetRootGameObjects())
            {
                // During a rebuild the previous world remains in this scene, inactive, until the new one passes QA.
                if (!root.activeInHierarchy) continue;
                foreach(var r in root.GetComponentsInChildren<MeshRenderer>()) if(r.enabled && !waterOverlays.Contains(r) && !(stream && r.transform.IsChildOf(stream)) && !(backdrop && r.transform.IsChildOf(backdrop)) && !(skirt && r.transform.IsChildOf(skirt))) occupied.Add((Floor(r.bounds),AnimationUtility.CalculateTransformPath(r.transform,null)));
                foreach(var c in root.GetComponentsInChildren<Collider>()) if(c.enabled && !(c is TerrainCollider) && !(c is CharacterController)) occupied.Add((Floor(c.bounds),AnimationUtility.CalculateTransformPath(c.transform,null)));
            }
            // The investigation rig (including its triggers) is optional. Protect the five approaches even before a first navmesh bake.
            foreach(string target in new[]{"01/POI01_R1_Supply_Basket","02/POI02_Eave_Rain_Barrel","02/POI02_Feed_Blighted_Trough","03/POI03_Fork_Pasture_Gate","05/05 | Embedded shard 01"})
            {
                var t=world.transform.Find("03_Dioramas/POI_"+target); Check(t,"missing investigation target "+target); foreach(var r in t.GetComponentsInChildren<MeshRenderer>()) occupied.Add((Pad(Floor(r.bounds),2.7f),target));
            }
            var lots=new Transform[Households.Length];
            for(int id=0;id<16;id++)
            {
                var home=architecture.Find(id==0?"church_01":$"house_{id:00}"); Check(home,"missing survey building "+id); var original=PrefabUtility.GetCorrespondingObjectFromSource(home.gameObject); Check(original,"survey building is not a prefab: "+home.name);
                var f=BirchfoldGroundUpgrade.Footprint(original.name); var side=new Vector2(-f.front.y,f.front.x); Vector2 At(Vector2 local)=>XZ(home.TransformPoint(XYZ(local)));
                float step=home.lossyScale.x; Vector2 far=f.tread+f.front*(4/step), span=side*(f.width*.5f+.8f/step);
                var corners=new[]{At(f.sill+span),At(f.sill-span),At(far+span),At(far-span)}; var apron=Rect.MinMaxRect(corners.Min(p=>p.x),corners.Min(p=>p.y),corners.Max(p=>p.x),corners.Max(p=>p.y)); occupied.Add((apron,home.name+" doorway"));
                if(id>0 && id<=Households.Length){ Check(original.name.StartsWith("Asset_Farmhouse_",StringComparison.Ordinal),"wrong farmhouse "+home.name); lots[id-1]=home; }
            }
            var spawn=new Vector2(160.31f,51.78f); var counts=new int[Names.Length]; int probes=0; float worst=0;
            var random=new System.Random(19723); // Survey anchors stay fixed; spin and wick variation never consume gameplay RNG.
            var sites=new Vector2[]{new(174,56),new(313.5f,64.5f),new(246.5f,120.5f),new(369.5f,185.5f),new(402,259),new(123,135)};
            var church=XZ(architecture.Find("church_01").position); var eye01=new Vector2(163.10f,44.95f); var eye06=new Vector2(100.80f,138.15f);
            var vista=world.transform.Find("05_Lighting/01_plate02_church_ridge_vista"); Check(vista,"missing church verification camera");
            var corridors=new List<(Vector2 a,Vector2 b)>(); foreach(var start in new[]{eye01,sites[0],spawn,XZ(vista.position)}) corridors.Add((start,church));
            foreach(var start in new[]{eye06,XZ(vista.position)}) foreach(var end in new Vector2[]{new(163,50),sites[0],new(228,51),new(310,53),new(341,64),new(396,251)}) corridors.Add((start,end));
            corridors.Add((new Vector2(311.02f,45.35f),sites[2]));
            float Height(Vector3 p) { var ray=new Ray(new Vector3(p.x,origin.y+size.y+1,p.z),Vector3.down); Check(ground.Raycast(ray,out var hit,size.y+2) && hit.normal.y>0,"no terrain ray hit at "+p); probes++; return hit.point.y; }
            Transform Make(Kind k,Transform group)
            {
                var name=Names[(int)k]; GameObject go;
                if(k!=Hay) go=(GameObject)PrefabUtility.InstantiatePrefab(sources[name],group);
                else {go=BirchfoldWorldImporter.Group(name,group).gameObject; go.AddComponent<MeshFilter>().sharedMesh=hay.mesh; go.AddComponent<MeshRenderer>().sharedMaterials=hay.materials; var b=go.AddComponent<BoxCollider>(); b.center=hay.mesh.bounds.center; b.size=hay.mesh.bounds.size;}
                foreach(var r in go.GetComponentsInChildren<MeshRenderer>()) {r.shadowCastingMode=k==Fern||k==Pebbles||k==Rock||k==Lamp?ShadowCastingMode.Off:ShadowCastingMode.On; PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
                counts[(int)k]++; return go.transform;
            }
            void Set(Transform t,Vector3 p,Quaternion q,float s) { t.SetPositionAndRotation(p,q); t.localScale=Vector3.one*s; PrefabUtility.RecordPrefabInstancePropertyModifications(t); }
            void Place(Seat seat,Transform group,Transform house,bool doubleCrate)
            {
                var k=seat.kind==Lamp?Crate:seat.kind; var b=metrics[Names[(int)k]]; var pos=house?house.TransformPoint(XYZ(seat.xz)):XYZ(seat.xz); var yaw=(house?house.rotation:Quaternion.identity)*Quaternion.AngleAxis(-seat.yaw+random.Next(-3,4),Vector3.up);
                float s=seat.scale; bool tree=Tree(k), level=tree||k==Crate||k==Barrel; Vector3 ex=b.extents*s;
                if(tree){var trunk=sources[Names[(int)k]].GetComponent<CapsuleCollider>(); ex.x=ex.z=trunk.radius*s;}
                var dx=yaw*Vector3.right*ex.x; var dz=yaw*Vector3.forward*ex.z;
                var foot=new[]{pos-dx-dz,pos+dx-dz,pos-dx+dz,pos+dx+dz,pos,pos-dx,pos+dx,pos-dz,pos+dz}; var heights=new float[foot.Length];
                for(int i=0;i<foot.Length;i++){ var p=foot[i]; Check(Mask(0,p)<.20f && Mask(1,p)<.09f && (house||Mask(2,p)<.32f),$"{group.name}/{k} touches lane, bank or crop at {p}"); heights[i]=Height(p); }
                Vector3 up=Vector3.up;
                if(!level){var across=dx*2+Vector3.up*((heights[1]+heights[3]-heights[0]-heights[2])*.5f); var along=dz*2+Vector3.up*((heights[2]+heights[3]-heights[0]-heights[1])*.5f); up=Vector3.Cross(along,across).normalized; Check(up.y>.95f,"support too steep for "+k);}
                float low=float.PositiveInfinity,high=float.NegativeInfinity;
                for(int i=0;i<foot.Length;i++){float seatY=heights[i]+Vector3.Dot(up,foot[i]-pos)/up.y; low=Mathf.Min(low,seatY); high=Mathf.Max(high,seatY);}
                Check(high-low<.145f,$"{k} sole cannot follow terrain at {pos}: span {high-low:F3}m"); worst=Mathf.Max(worst,high-low);
                pos.y=low-(k==Fence?.08f:k==Rock?.04f:.012f); var rot=Quaternion.FromToRotation(Vector3.up,up)*yaw; var bounds=BirchfoldFoliageRenderer.TransformBounds(Matrix4x4.TRS(pos,rot,Vector3.one*s),b); var rect=Floor(bounds); var clearance=Pad(rect,.18f);
                Vector2 nearest=new(Mathf.Clamp(spawn.x,rect.xMin,rect.xMax),Mathf.Clamp(spawn.y,rect.yMin,rect.yMax)); Check(Vector2.Distance(nearest,spawn)>3,"spawn clearance failed");
                if(!house){
                    // In the original Gaussian masks road width is FWHM. Cross the 50% contour, not an axis-aligned texel band.
                    bool nearEdge=false; for(int i=0;i<32;i++){var dir=Quaternion.AngleAxis(i*11.25f,Vector3.up)*Vector3.forward; Check(Mask(0,pos+dir*1.8f)<.5f,"verge seat is less than 1.8m beyond road"); nearEdge|=Mask(0,pos+dir*4)>=.5f;}
                    Check(nearEdge,"verge seat is more than 4m from road");
                    float radius=tree?rect.size.magnitude*.5f:0; foreach(var pin in sites) Check(Vector2.Distance(XZ(pos),pin)>(tree?10:5)+radius,"survey site clearance failed");
                    if(tree) foreach(var (a,end) in corridors){var line=end-a; var close=a+line*Mathf.Clamp01(Vector2.Dot(XZ(pos)-a,line)/line.sqrMagnitude); Check(Vector2.Distance(XZ(pos),close)>3.8f+radius,"birch crown intrudes on church/POI vista");}}
                foreach(var block in occupied) if(clearance.Overlaps(block.area)) throw new InvalidDataException($"{group.name}/{k} at {XZ(pos)} conflicts with {block.name}");
                occupied.Add((rect,group.name+"/"+k)); var placed=Make(k,group); Set(placed,pos,rot,s);
                if(seat.kind==Lamp || (doubleCrate && k==Crate))
                {
                    // Both soles share the surveyed support column: the upper object sits on the actual level crate lid, not on the ground again.
                    Height(pos); bool light=seat.kind==Lamp; var top=Make(light?Lamp:Crate,group); Set(top,placed.TransformPoint(new Vector3(0,b.max.y,0)),rot*Quaternion.Euler(0,light?13:4,0),light?1:.78f);
                    if(light){var wick=BirchfoldWorldImporter.Group("Warm wick",top); wick.localPosition=Vector3.up*.19f; var lamp=wick.gameObject.AddComponent<Light>(); lamp.type=LightType.Point; lamp.color=new Color(1f,.65f,.33f); lamp.intensity=.82f+.20f*(float)random.NextDouble(); lamp.range=2.6f; lamp.shadows=LightShadows.None;}
                }
            }
            for(int i=0;i<lots.Length;i++)
            {
                var group=BirchfoldWorldImporter.Group(lots[i].name,parent); foreach(var seat in Households[i]) Place(seat,group,lots[i],i==1||i==4||i==9);
                Check(group.childCount>=3,"incomplete furnishing: "+group.name);
                // Cull sub-pixel farm tools by yard, without disabling physics or the tree silhouettes at distance.
                var lod=group.gameObject.AddComponent<LODGroup>(); lod.SetLODs(new[]{new LOD(.035f,group.GetComponentsInChildren<Renderer>())}); lod.RecalculateBounds();
            }
            var lane=BirchfoldWorldImporter.Group("Lane verges",parent); foreach(var seat in Verge) Place(seat,lane,null,false);
            Check(lots.Length==14 && counts[(int)Lamp]==4 && counts[(int)Cart]==4 && counts[(int)Fence]==4 && counts[(int)Hay]>=3 && counts[(int)Rock]+counts[(int)Pebbles]>=24 && counts[(int)Fern]>=16 && counts.Where((_,i)=>Tree((Kind)i)).Sum()==12,"dressing inventory mismatch");
            Debug.Log($"Village dressing: 14 furnished farmhouses, 4 cart/rail yards, 4 warm wicks, 12 shadowed birches; {counts.Sum()} pieces, {probes} terrain hits; worst sole residual {worst:F3}m.");
        }
    }
}
