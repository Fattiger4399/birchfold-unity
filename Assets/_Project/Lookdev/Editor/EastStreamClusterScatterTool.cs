using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Batch = EastStreamScatterBatch;
using Survey = EastStreamScatterSurvey;

public static class EastStreamClusterScatterTool
{
    internal static void BuildNormalized(GameObject root, EastStreamScatterSurvey survey) => EastStreamWoodland.Build(root,survey);
    sealed class Prototype
    {
        internal Batch.Part[] parts;
        internal float span, radius;
        internal bool fineReed, curledSedge;
    }
    static Prototype PrototypeFor(GameObject prefab,int role,int index,Shader shader) {
        var filters=prefab.GetComponentsInChildren<MeshFilter>().Where(f=>f.TryGetComponent<MeshRenderer>(out var r) && r.enabled).ToArray();
        // Do not render all three imported LODs on top of one another.
        var lower=prefab.GetComponentsInChildren<LODGroup>().SelectMany(g=>g.GetLODs().Skip(1)).SelectMany(l=>l.renderers).ToHashSet();
        var near=prefab.GetComponentsInChildren<LODGroup>().SelectMany(g=>g.GetLODs().Take(1)).SelectMany(l=>l.renderers).ToHashSet();
        filters=filters.Where(f=>!lower.Contains(f.GetComponent<Renderer>()) || near.Contains(f.GetComponent<Renderer>())).ToArray();
        if(filters.Length==0) throw new InvalidDataException("Expected static mesh renderer(s) in palette: "+prefab.name);
        string asset=AssetDatabase.GetAssetPath(prefab);
        bool SurveyAsset(string name) => asset==Birchfold.BirchfoldLibraryPaths.Prefab("Asset_"+name);
        bool dampStone=SurveyAsset("Stream_Pebbles") || SurveyAsset("Wet_Boulder_A") || SurveyAsset("Wet_Boulder_B");
        var proto=new Prototype{parts=new Batch.Part[filters.Length],fineReed=asset==EastStreamScatterAssets.Folder+"/"+EastStreamScatterReed.File,curledSedge=SurveyAsset("Curled_Sedge")}; var box=new Bounds();
        for(int j=0;j<filters.Length;j++) {
            var f=filters[j]; var mesh=f.sharedMesh; var mats=f.GetComponent<MeshRenderer>().sharedMaterials;
            if(!mesh || mesh.vertexCount==0 || mats.Length!=mesh.subMeshCount || mats.Any(m=>!m)) throw new InvalidDataException("Incomplete stream prefab: "+prefab.name);
            var local=prefab.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
            var bound=Birchfold.BirchfoldFoliageRenderer.TransformBounds(local,mesh.bounds); if(j==0)box=bound;else box.Encapsulate(bound);
            proto.parts[j]=new Batch.Part{mesh=mesh,materials=mats,toAnchor=local};
        }
        if (box.size.y<.001f) throw new InvalidDataException("Palette prototype has no height: "+prefab.name);
        proto.span=Mathf.Max(box.size.x,box.size.y,box.size.z); proto.radius=new Vector2(box.extents.x,box.extents.z).magnitude;
        var bottom=new Vector3(box.center.x,box.min.y,box.center.z);
        // Transferred crown normals and tree bark/leaf slot assignments remain those of the source prefab.
        if(role==6) bottom=new Vector3(0,box.min.y,0);
        for(int j=0;j<filters.Length;j++) {
            ref var part=ref proto.parts[j]; var plane=part.toAnchor.GetRow(1); plane.w-=bottom.y; plane/=box.size.y;
            for(int k=0;k<part.materials.Length;k++) {
                var source=part.materials[k]; string key=$"{LookdevBiomePaletteSO.Roles[role]}_{index}_{j}_{k}";
                part.materials[k]=role>=2 && role<=4?EastStreamScatterAssets.Vegetation(source,role,plane,key,shader):EastStreamScatterAssets.Instanced(source,key,dampStone);
            }
            part.toAnchor=Matrix4x4.Translate(-bottom)*part.toAnchor;
        }
        return proto;
    }
    static GameObject Child(string name,Transform parent) { var o=new GameObject(name); o.transform.SetParent(parent,false); return o; }

    public static void Build(GameObject root,Vector2 center) {
        if (!root || !root.scene.IsValid() || !root.scene.isLoaded || root.transform.lossyScale!=Vector3.one || root.transform.rotation!=Quaternion.identity || root.transform.Find("EastStream_Scatter")) throw new InvalidOperationException("Scatter requires a fresh unscaled pilot root in the copied scene.");
        Physics.SyncTransforms(); var survey=new Survey(root,center); var palette=EastStreamScatterAssets.Palette();
        var shader=EastStreamScatterAssets.Require<Shader>("Assets/_Project/Lookdev/Shaders/EastStreamVegetation.shader");
        if(!shader.isSupported || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("East Stream vegetation shader unavailable");
        var slots=palette.Slots.Select((list,i)=>list.Select((p,j)=>PrototypeFor(p,i,j,shader)).ToArray()).ToArray();
        var decals=new[]{EastStreamScatterAssets.Decal(true),EastStreamScatterAssets.Decal(false)};
        var container=Child("EastStream_Scatter",root.transform).transform; var random=new System.Random(41037);
        var groups=new Dictionary<(int role,int model,int x,int z),List<Batch.Pose>>(); int[] counts=new int[slots.Length];
        var groundCounts=new Dictionary<string,int>(); int[] stamps=new int[2]; int wetShelf=0, wetRocks=0;
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        Vector2 Disk(float lo,float hi) { float a=R(0,2*Mathf.PI); return new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Mathf.Sqrt(R(lo*lo,hi*hi)); }
        Vector2 Any()=>center+new Vector2(R(-19.6f,19.6f),R(-19.6f,19.6f));
        bool Habitat(int role,Vector2 p) {
            float bank=survey.Bank(p),bed=survey.Bed(p);
            switch(role) {
                case 0: return bed>.035f && bank>.43f; // Exposed bed feather: all true bed centres fail the hard G exclusion.
                case 1: return bed>.015f && bank>.37f;
                case 2: return bank>.18f && bank<.78f;
                case 3: return bank>.018f && bank<.46f;
                case 4: return bank<.5f;
                case 5: return bank>.025f && bank<.63f;
                case 6: return bank<.16f && Mathf.Max(Mathf.Abs(p.x-center.x),Mathf.Abs(p.y-center.y))>14 && p.y>center.y+6;
                default: throw new ArgumentOutOfRangeException(nameof(role));
            }
        }
        bool Plant(int role,Vector2 p,bool atFoot=false) {
            var pool=slots[role]; int model=role==2 && pool.Length==2 && pool[0].fineReed && pool[1].curledSedge ? (random.Next(9)==0?1:0) : random.Next(pool.Length);
            var proto=pool[model];
            (float min,float max) range=role switch {0=>(.24f,.48f),1=>(.39f,.90f),2=>proto.curledSedge?(.30f,.56f):(.50f,1.34f),3=>(.43f,1.04f),4=>(.31f,.78f),5=>(.8f,1.48f),_=>(5.6f,7.4f)};
            float scale=R(range.min,range.max)/proto.span, radius=scale*proto.radius;
            if ((role==6 && survey.trunks.Any(t=>(p-t).sqrMagnitude<25)) || !survey.Clear(p,role==6,radius) || (!atFoot && !Habitat(role,p)) || !survey.Ground(p,out var hit)) return false;
            float sink=role==1?.07f:role==0?.032f:.018f;
            var n=role==6?Vector3.up:Vector3.Slerp(Vector3.up,hit.normal,role==0||role==1||role==5?1:.48f);
            var rot=Quaternion.FromToRotation(Vector3.up,n)*Quaternion.Euler(0,R(0,360),0);
            int x=Mathf.FloorToInt((p.x-center.x+20)/20),z=Mathf.FloorToInt((p.y-center.y+20)/20); var key=(role,model,x,z);
            if(!groups.TryGetValue(key,out var list)) groups[key]=list=new List<Batch.Pose>();
            list.Add(new Batch.Pose{position=container.InverseTransformPoint(hit.point-Vector3.up*sink),rotation=rot,scale=scale}); counts[role]++;
            if(!atFoot && role==0)wetShelf++; if(!atFoot && role==1)wetRocks++;
            if(role==6){survey.contacts.Add((p,"HeroRoot"));survey.trunks.Add(p);} return true;
        }
        bool Stamp(Vector2 p,int kind) {
            float side=R(.47f,.78f); if(!survey.Clear(p,false,side*.71f) || !survey.Ground(p,out var hit)) return false;
            var go=Child($"GroundContact_{(kind==0?"LeafLitter":"WetMud")}_{stamps[kind]:D2}",container);
            go.transform.SetPositionAndRotation(hit.point,Quaternion.LookRotation(-hit.normal,Quaternion.AngleAxis(R(0,360),hit.normal)*Vector3.ProjectOnPlane(Vector3.forward,hit.normal).normalized));
            var decal=go.AddComponent<DecalProjector>(); decal.material=decals[kind]; decal.pivot=Vector3.zero; decal.size=new Vector3(side,side,.24f); decal.drawDistance=55; stamps[kind]++; return true;
        }
        // First find suitable mother patches; daughter tufts stay correlated but each must pass its own masks and ray.
        int[] patches={11,7,18,10,13,7,2}, daughters={5,2,8,6,12,2,1};
        for(int role=0;role<slots.Length;role++) {
            var centers=new List<Vector2>();
            for(int tryNo=0;tryNo<8500 && centers.Count<patches[role];tryNo++) {
                var p=Any(); float gap=role==6?5.5f:role==2?1.3f:1.05f;
                if(centers.Any(c=>(c-p).sqrMagnitude<gap*gap) || !Plant(role,p))continue;
                centers.Add(p);
                for(int j=1;j<daughters[role];j++) for(int k=0;k<7;k++) { if(Plant(role,p+Disk(.16f,role==0?1.18f:2.15f)))break; }
            }
            if (counts[role]==0) throw new InvalidDataException("No legal patch for "+LookdevBiomePaletteSO.Roles[role]);
        }
        // The atlas can veto entire real wall rings. Never shift a ring outwards just to pass a count.
        foreach(var foot in survey.contacts) {
            foreach(int role in new[]{0,3,4}) for(int j=0;j<4;j++) for(int k=0;k<8;k++) {
                var p=foot.point+Disk(.31f,1.49f); if(!Plant(role,p,true))continue;
                groundCounts.TryGetValue(foot.kind,out int n); groundCounts[foot.kind]=n+1; break;
            }
            for(int kind=0;kind<2;kind++) for(int k=0;k<24;k++) if(Stamp(foot.point+Disk(.43f,1.39f),kind)) break;
        }
        foreach(var pair in groups) {
            var key=pair.Key; string role=LookdevBiomePaletteSO.Roles[key.role]; var part=slots[key.role][key.model].parts;
            for (int j=0;j<pair.Value.Count;j+=511) {
                var o=Child($"{role}_{key.model}_{key.x}_{key.z}_{j/511}",container);
                o.AddComponent<Batch>().Configure(role,part,pair.Value.GetRange(j,Math.Min(511,pair.Value.Count-j)).ToArray());
            }
        }
        if(wetShelf==0 || wetRocks==0 || stamps.Any(n=>n==0) || groundCounts.Values.Sum()==0 || groups.Count==0) throw new InvalidDataException("Missing shore, clusters, or contact stamps");
        EastStreamScatterAssets.ConnectEcology(container.gameObject);
        Debug.Log("East Stream scatter · "+string.Join(", ",LookdevBiomePaletteSO.Roles.Select((s,i)=>s+"="+counts[i]))+
            $"; wet shelf pebbles/rocks={wetShelf}/{wetRocks} (no root in submerged/prohibited core). Detected source trunks/buildings/posts={survey.treeCount}/{survey.buildingCount}/{survey.fencePosts}. Contact instances: "+string.Join(", ",groundCounts.Select(k=>k.Key+"="+k.Value))+
            $"; leaf/mud decals={stamps[0]}/{stamps[1]}. Wall rings may be entirely excluded by the survey's expanded eaves buffer.");
    }
}
