using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Batch=EastStreamScatterBatch;

internal static class EastStreamWoodland
{
    enum Role { Pine, Autumn, Shrub, Grass, Fern, Sedge, Stone, Wood, Gravel }
    static LookdevBiomePaletteSO Palette()
    {
        var old=AssetDatabase.LoadAssetAtPath<LookdevBiomePaletteSO>(EastStreamV2.Dir+"/Woodland palette.asset");
        if(old)return old;
        var entries=NormalizedFoliageLibrary.Entries().ToDictionary(e=>e.asset_id);
        GameObject[] Models(string names)=>names.Split(' ').Select(id=>EastStreamScatterAssets.Require<GameObject>(entries[id].PathToPrefab)).ToArray();
        var p=ScriptableObject.CreateInstance<LookdevBiomePaletteSO>();
        p.HeroTrees=Models("tv_scots_pine tv_norway_spruce tv_dead_spruce");
        p.AutumnBroadleaves=Models("tv_sugar_maple tv_ginkgo_tree tv_silver_birch tv_aspen tv_rowan");
        p.ShrubsAndSaplings=Models("tv_bilberry_bush tv_heather_clump tv_hazel_shrub tv_juniper_shrub tv_dead_thornbush tv_young_spruce");
        p.ClusterGrass=Models("tv_savanna_grass_patch tv_red_oat_grass_clump tv_meadow_grass_patch ph_grass_medium_01_v01 ph_grass_medium_02_v01");
        p.UnderstoryFerns=Models("tv_bracken_fern tv_lady_fern tv_male_fern ph_fern_02_v01");
        p.BankReeds=Models("tv_sedge_tuft tv_common_reed tv_cattail_clump");
        p.WetBankRocks=Models("ph_rock_moss_set_01_v01 ph_rock_moss_set_02_v01 ph_coast_rocks_05 tv_granite_river_boulder");
        p.FallenBranches=Models("ph_dead_tree_trunk ph_dead_tree_trunk_02 ph_tree_stump_01 ph_tree_stump_02 ph_pine_roots_v01 ph_bark_debris_01_v01 tv_fallen_log tv_dead_branches");
        p.RiverbedPebbles=Models("tv_shore_stones ph_sand_rocks_small_01");
        return EastStreamV2.Store("Woodland palette.asset",p);
    }

    internal static void Build(GameObject root,EastStreamScatterSurvey survey)
    {
        var palette=Palette();
        GameObject[][] pools={palette.HeroTrees,palette.AutumnBroadleaves,palette.ShrubsAndSaplings,palette.ClusterGrass,palette.UnderstoryFerns,palette.BankReeds,palette.WetBankRocks,palette.FallenBranches,palette.RiverbedPebbles};
        var rng=new System.Random(508041);
        float Range(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
        Vector2 Disk(float radius) {float a=Range(0,Mathf.PI*2);return new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*Mathf.Sqrt(Range(0,1));}
        Vector2 Any()=>new(Range(310.5f,349.5f),Range(17.5f,56.5f));
        var poses=new Dictionary<(Role r,int m,int x,int z),List<Batch.Pose>>();
        var geometry=new Dictionary<GameObject,(Batch.Part[][] levels,Bounds bounds)>();
        foreach(var model in pools.SelectMany(x=>x).Distinct()) {
            var lods=model.GetComponent<LODGroup>().GetLODs();
            var levels=lods.Select(l=>l.renderers.Select(r=>new Batch.Part {mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials,toAnchor=model.transform.worldToLocalMatrix*r.transform.localToWorldMatrix}).ToArray()).ToArray();
            var part=levels[0][0]; var box=Birchfold.BirchfoldFoliageRenderer.TransformBounds(part.toAnchor,part.mesh.bounds);
            geometry.Add(model,(levels,box));
        }
        var trees=new List<Vector2>(); var counts=new int[pools.Length];
        Vector2 forestOpening=new(341.5f,50.2f);
        bool Plant(Role role,int index,Vector2 p,float size,bool featured=false) {
            var model=pools[(int)role][index]; var geo=geometry[model];
            bool tree=role==Role.Pine||role==Role.Autumn;
            bool along=role==Role.Wood||role==Role.Gravel||role==Role.Stone;
            float scale=size/(along?Mathf.Max(geo.bounds.size.x,geo.bounds.size.z):geo.bounds.size.y);
            float radius=Mathf.Max(geo.bounds.extents.x,geo.bounds.extents.z)*scale;
            if(!survey.Clear(p,tree,tree?Mathf.Min(radius,1.3f):Mathf.Min(radius,.65f)) || !survey.Ground(p,out var hit))return false;
            if(p.x-radius<310||p.x+radius>350||p.y-radius<17||p.y+radius>57)return false;
            float path=EastStreamScannedGround.PathDistance(p),bank=survey.Bank(p);
            if(!featured && (tree||role==Role.Shrub&&size>1.4f) && Vector2.Distance(p,forestOpening)<4.4f)return false;
            if((path<.65f+Mathf.Min(radius,tree?2:.48f) && !(featured&&role==Role.Grass)) || (tree && (bank>.42f || trees.Any(t=>Vector2.Distance(t,p)<(role==Role.Pine?2.9f:1.9f)))))return false;
            if(hit.normal.y<(tree?.84f:.60f))return false;
            if(role==Role.Sedge && (bank<.26f||bank>.86f))return false;
            if(role==Role.Gravel && bank<.42f)return false;
            if(role==Role.Grass && bank>.52f)return false;
            if(role==Role.Fern && (bank>.6f||!trees.Any(t=>Vector2.Distance(t,p)<5.5f)))return false;
            if(role==Role.Wood && (path<2.2f||bank>.55f))return false;
            var rot=Quaternion.FromToRotation(Vector3.up,tree?Vector3.up:Vector3.Slerp(Vector3.up,hit.normal,along?.95f:.45f))*Quaternion.Euler(0,Range(0,360),0);
            float sink=role==Role.Stone?size*.12f:role==Role.Gravel?.04f:tree?.075f:.025f;
            var position=hit.point-Vector3.up*sink;
            if(tree) {
                trees.Add(p);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
                instance.transform.SetPositionAndRotation(position,rot); instance.transform.localScale=Vector3.one*scale;
            } else {
                var key=(role,index,Mathf.FloorToInt((p.x-310)/10),Mathf.FloorToInt((p.y-17)/10));
                if(!poses.TryGetValue(key,out var list))poses[key]=list=new List<Batch.Pose>();
                list.Add(new Batch.Pose{position=position,rotation=rot,scale=scale});
            }
            counts[(int)role]++;return true;
        }
        // Stand centres follow the banks. Reserve a curving, grass-fringed opening south of the stream.
        Plant(Role.Pine,0,new(344.1f,52.4f),16,true);
        Plant(Role.Pine,0,new(345.7f,36.6f),13.5f,true);
        Plant(Role.Pine,0,new(336.7f,37.5f),12.5f,true);
        Plant(Role.Pine,1,new(342.7f,34.7f),12.3f,true);
        var stands=new[]{new Vector2(344,51),new(322,53),new(336,23),new(319,22),new(345,34)};
        for(int k=0;k<950 && counts[0]<23;k++) {
            int index=k%11==5?2:k%4==2?1:0;
            Plant(Role.Pine,index,stands[k%stands.Length]+Disk(6.4f),Range(12,20));
        }
        for(int k=0;k<900 && counts[1]<36;k++) {
            var p=Any(); float path=EastStreamScannedGround.PathDistance(p);
            if(path<2.2f || path>8.4f && p.y<48)continue;
            Plant(Role.Autumn,counts[1]%pools[1].Length,p,Range(4.2f,9.4f));
        }
        // Sample mother patches, then place several daughters of the same species at its edge.
        void Patches(Role role,int target,int daughters,float spread,float min,float max) {
            int planted=0;
            for(int k=0;k<target*45 && planted<target;k++) {
                var center=Any(); int model=planted%pools[(int)role].Length;
                if(role==Role.Wood||role==Role.Fern)center=trees[rng.Next(trees.Count)]+Disk(4);
                if(role==Role.Grass && k%2==0)center.y=29.9f+2.4f*Mathf.Sin((center.x-322)*.17f)+.09f*(center.x-330)+Range(-3.8f,3.8f);
                float size=Range(min,max);
                if(role==Role.Wood)size=model==5?Range(.28f,.65f):model==2||model==3?Range(.65f,1.15f):Range(1.1f,3.5f);
                if(role==Role.Shrub && model<2)size=Range(.43f,.97f);
                if(!Plant(role,model,center,size))continue;
                planted++;
                for(int j=1;j<daughters;j++)Plant(role,model,center+Disk(spread),size*Range(.68f,1.13f));
            }
            if(planted==0)throw new InvalidOperationException("No legal patch: "+role);
        }
        Patches(Role.Shrub,66,2,1.4f,.86f,2.3f);
        Patches(Role.Fern,108,4,1.35f,.33f,.71f);
        Patches(Role.Sedge,55,5,1.18f,.37f,.89f);
        Patches(Role.Grass,260,8,1.55f,.24f,.67f);
        Patches(Role.Wood,64,2,1.6f,.5f,2.8f);
        Patches(Role.Stone,50,3,1.9f,.38f,1.15f);
        Patches(Role.Gravel,34,4,1.25f,.38f,.94f);
        // A fallen trunk anchors the fern opening. Use small adjacent plants to break its ground contact.
        Plant(Role.Wood,1,new(342.1f,51.3f),3.15f,true);
        Plant(Role.Wood,2,new(341.1f,53.4f),1.0f,true);
        Plant(Role.Wood,4,new(343.9f,52.0f),1.4f,true);
        for(int k=0;k<24;k++) {
            var p=forestOpening+Disk(3.4f);
            Plant(Role.Fern,k%4,p,Range(.29f,.63f),true);
            Plant(Role.Wood,5,p+Disk(.5f),Range(.21f,.62f),true);
        }
        for(int k=0;k<110;k++) {
            float x=Range(313,347), z=29.9f+2.4f*Mathf.Sin((x-322)*.17f)+.09f*(x-330);
            if(Mathf.PerlinNoise(x*.26f,4)>.48f)Plant(Role.Grass,3+k%2,new(x,z+Range(-.19f,.19f)),Range(.13f,.29f),true);
        }
        // The waterline survey leaves narrow legal shelves on both banks of this bend.
        // Keep openings between rush beds and test every daughter against the bed exclusion.
        var shelves=new[]{new Vector2(327,52),new(333.6f,51.6f),new(328.5f,49.8f),new(336,48.6f),
            new(331.1f,46.5f),new(339.3f,46.0f),new(333.2f,44.5f),new(342.8f,44.1f)};
        for(int i=0;i<shelves.Length;i++) {
            var shelf=shelves[i];
            Plant(Role.Stone,i%3,shelf,Range(.6f,1.15f));
            for(int j=0;j<24;j++) {
                var p=shelf+Disk(1.1f);
                Plant(Role.Sedge,j%7==0?1:0,p,Range(.35f,.7f));
                if(j%4==0)Plant(Role.Gravel,1,p+Disk(.4f),Range(.45f,.9f));
            }
        }
        foreach(var pair in poses) {
            var k=pair.Key; var model=pools[(int)k.r][k.m]; var geo=geometry[model];
            var child=new GameObject($"{k.r}_{model.name}_{k.x}_{k.z}");child.transform.SetParent(root.transform,false);
            var batch=child.AddComponent<Batch>(); batch.Configure(k.r.ToString(),geo.levels[0],pair.Value.ToArray());
            batch.ConfigureLevels(geo.levels[1],geo.levels[2],geo.bounds.size.y*pair.Value.Average(p=>p.scale));
        }
        Debug.Log("East Stream woodland: "+string.Join(", ",Enum.GetValues(typeof(Role)).Cast<Role>().Select(r=>r+"="+counts[(int)r])));
    }
}
