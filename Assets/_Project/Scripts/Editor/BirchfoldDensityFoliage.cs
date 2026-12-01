using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Birchfold
{
    internal static class BirchfoldDensityFoliage
    {
        const string Prefabs = "Assets/_Project/Prefabs/Environment/", Owner = "BirchfoldDensityFoliage";
        const string Grass = "Asset_Forest_Grass", Fern = "Asset_Fern_Cluster";
        const byte Edge = 1, Wall = 2, Blocked = 3;
        static Vector2 XZ(Vector3 p) => new(p.x,p.z);

        static Shader GroundcoverShader()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Shaders/BirchfoldGroundcover.shader");
            if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Broken groundcover shader");
            return shader;
        }

        static Material MaterialFor(string asset, Shader shader, out Material original)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + asset + ".prefab");
            if (!prefab) throw new InvalidDataException("Missing foliage prefab: " + asset);
            var filter = prefab.GetComponentsInChildren<MeshFilter>().Single();
            original = filter.GetComponent<MeshRenderer>().sharedMaterials.Single();
            if (!original || !original.GetTexture("_BaseMap") || !original.GetTexture("_BumpMap")) throw new InvalidDataException("Missing baked foliage maps: " + asset);
            var toRoot = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var bounds = BirchfoldFoliageRenderer.TransformBounds(toRoot,filter.sharedMesh.bounds);
            if (bounds.size.y <= .001f) throw new InvalidDataException("Empty foliage height range: " + asset);
            var plane = toRoot.GetRow(1); plane.w -= bounds.min.y;
            string path = "Assets/_Project/Data/Density_" + asset + ".mat";
            var mat = new Material(shader) {enableInstancing=true};
            mat.SetTexture("_BaseMap",original.GetTexture("_BaseMap")); mat.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
            mat.SetVector("_HeightPlane",plane / bounds.size.y); mat.SetFloat("_Cutoff",.45f); mat.SetFloat("_Smoothness",.02f);
            return Store(path,mat);
        }

        const string Output = "Assets/_Project/Data/Groundcover_";
        const string Pebbles = "Asset_Stream_Pebbles";

        static T Store<T>(string path, T fresh) where T:UnityEngine.Object
        {
            try {
                var old = AssetDatabase.LoadMainAssetAtPath(path);
                if (old || File.Exists(path)) {
                    if (!(old is T saved) || !AssetDatabase.GetLabels(saved).Contains(Owner)) throw new IOException("Preserving unrelated groundcover asset: " + path);
                    fresh.name = saved.name; EditorUtility.CopySerializedIfDifferent(fresh,saved); AssetDatabase.SaveAssetIfDirty(saved); return saved;
                }
                fresh.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(fresh,path); AssetDatabase.SetLabels(fresh,new[]{Owner}); AssetDatabase.SaveAssetIfDirty(fresh); return fresh;
            } finally { if (!EditorUtility.IsPersistent(fresh)) UnityEngine.Object.DestroyImmediate(fresh); }
        }

        static Material Matte(Material original)
        {
            if (!original || !original.shader || original.shader.name != "Universal Render Pipeline/Lit" ||
                !AssetDatabase.GetAssetPath(original).StartsWith(BirchfoldWorldImporter.Art+"/Generated/Materials/",StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected GPU groundcover source material: " + original);
            var mat = new Material(original) {enableInstancing=true};
            // Lit normally multiplies its scalar by packed gloss or atlas alpha; neither may drive this GPU variant.
            mat.SetTexture("_MetallicGlossMap",null); mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_SmoothnessTextureChannel",0); mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); mat.SetFloat("_Smoothness",.02f);
            return Store(Output+Path.GetFileName(AssetDatabase.GetAssetPath(original)),mat);
        }

        static void InstallGroundcoverLighting(BirchfoldFoliageRenderer gpu)
        {
            var baked = new BirchfoldFoliageRenderer.LightingPrototype[gpu.Sources.Count];
            for (int i=0; i<baked.Length; i++) {
                var prefab = gpu.Sources[i]; string id = prefab.name;
                if (AssetDatabase.GetAssetPath(prefab) != Prefabs+id+".prefab" ||
                    !(BirchfoldFoliageRenderer.IsGrassFern(id) || id == "Asset_Curled_Sedge" || id == "Eco_Dry_Stubble" || id == Pebbles))
                    throw new InvalidDataException("Unexpected GPU groundcover prototype: " + id);
                var filter = prefab.GetComponentsInChildren<MeshFilter>().Single(); var near = filter.sharedMesh; var far = gpu.DistantSources[i];
                if (!near || AssetDatabase.GetAssetPath(near) != BirchfoldWorldImporter.Art+"/models/"+id+".fbx" ||
                    (BirchfoldFoliageRenderer.IsGrassFern(id) && !far) || (far && !AssetDatabase.GetLabels(far).Contains("BirchfoldGeneratedGN")))
                    throw new InvalidDataException("Expected original GPU mesh and registered distant LOD: " + id);
                var toRoot = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var envelope = BirchfoldFoliageRenderer.TransformBounds(toRoot,near.bounds);
                Mesh Bake(Mesh mesh,string lod) => Store(Output+id+lod+".asset",BirchfoldGroundcoverMesh.Build(mesh,toRoot,envelope,id==Pebbles));
                baked[i] = new BirchfoldFoliageRenderer.LightingPrototype {source=prefab, near=Bake(near,"_Near"), distant=far ? Bake(far,"_Distant") : null,
                    materials=filter.GetComponent<MeshRenderer>().sharedMaterials.Select(Matte).ToArray()};
            }
            gpu.InstallGroundcoverLighting(baked); EditorUtility.SetDirty(gpu);
        }

        internal static void UpgradeGroundcoverLighting(BirchfoldGeneratedWorld world)
        {
            var node = world.transform.Find("04_Foliage/Groundcover_GPU");
            if (!node || !world.generated.Contains(node) || !node.TryGetComponent<BirchfoldFoliageRenderer>(out var gpu))
                throw new InvalidDataException("Missing owned GPU groundcover renderer");
            if (gpu.DensityInstalled) {
                var shader = GroundcoverShader(); MaterialFor(Grass,shader,out _); MaterialFor(Fern,shader,out _);
            }
            InstallGroundcoverLighting(gpu); ValidateGroundcoverLighting(gpu);
        }

        internal static void ValidateGroundcoverLighting(BirchfoldFoliageRenderer gpu)
        {
            if (!gpu.GroundcoverLightingInstalled || gpu.GroundcoverLighting.Count != gpu.Sources.Count) throw new InvalidDataException("Incomplete GPU groundcover lighting");
            bool MatteSlot(Material m) => m && m.enableInstancing && m.HasProperty("_Smoothness") && Mathf.Approximately(m.GetFloat("_Smoothness"),.02f) &&
                !m.IsKeywordEnabled("_METALLICSPECGLOSSMAP") && !m.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A") && AssetDatabase.GetLabels(m).Contains(Owner);
            for (int i=0; i<gpu.Sources.Count; i++) {
                var src = gpu.Sources[i]; var b = gpu.GroundcoverLighting[i]; var f = src.GetComponentsInChildren<MeshFilter>().Single();
                var toRoot = src.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var envelope = BirchfoldFoliageRenderer.TransformBounds(toRoot,f.sharedMesh.bounds);
                bool Matches(Mesh original, Mesh smooth, string lod) => !original ? !smooth : smooth && AssetDatabase.GetAssetPath(smooth)==Output+src.name+lod+".asset" &&
                    AssetDatabase.GetLabels(smooth).Contains(Owner) && original.bounds==smooth.bounds && original.vertexCount==smooth.vertexCount && original.subMeshCount==smooth.subMeshCount &&
                    Enumerable.Range(0,original.subMeshCount).All(s=>smooth.GetIndexCount(s)==original.GetIndexCount(s) && smooth.GetTopology(s)==original.GetTopology(s)) &&
                    BirchfoldGroundcoverMesh.NormalsMatch(original,smooth,toRoot,envelope,src.name==Pebbles);
                var slots = f.GetComponent<MeshRenderer>().sharedMaterials;
                if (b.source!=src || !Matches(f.sharedMesh,b.near,"_Near") || !Matches(gpu.DistantSources[i],b.distant,"_Distant") ||
                    b.materials?.Length!=slots.Length || b.materials.Length!=b.near.subMeshCount || !b.materials.All(MatteSlot) ||
                    !slots.Select(m=>Output+Path.GetFileName(AssetDatabase.GetAssetPath(m))).SequenceEqual(b.materials.Select(m=>AssetDatabase.GetAssetPath(m))))
                    throw new InvalidDataException("Invalid GPU mesh/slot lighting: " + src.name);
            }
            if (!gpu.Materials.All(MatteSlot)) throw new InvalidDataException("Active GPU material bypasses matte lighting (including density overrides)");
        }

        static void Stamp(Transform t, GameObject prefab, bool building, RectInt area, byte[] edge)
        {
            var ax = XZ(t.TransformVector(Vector3.right)); var az = XZ(t.TransformVector(Vector3.forward));
            var centre = XZ(t.position); var half = Vector2.zero; Vector2 sill = default, front = default;
            float porchLength = 0, porchWidth = 0;
            if (building)
            {
                var f = BirchfoldGroundUpgrade.Footprint(prefab.name);
                half = f.half; front = (ax*f.front.x + az*f.front.y).normalized;
                sill = centre + ax*f.sill.x + az*f.sill.y;
                porchLength = (ax*(f.tread.x-f.sill.x) + az*(f.tread.y-f.sill.y)).magnitude + 6.5f;
                porchWidth = Mathf.Max(2.7f, f.width*.5f*Mathf.Max(ax.magnitude,az.magnitude)+.65f);
            }
            else
            {
                var filter = prefab.GetComponentsInChildren<MeshFilter>().Single();
                var b = BirchfoldFoliageRenderer.TransformBounds(prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix,filter.sharedMesh.bounds);
                centre += ax*b.center.x + az*b.center.z; half = XZ(b.extents);
            }
            half = Vector2.Scale(half,new Vector2(ax.magnitude,az.magnitude)); ax.Normalize(); az.Normalize();
            float radius = half.magnitude + 2.6f;
            if (building) radius = Mathf.Max(radius,(sill-centre).magnitude+porchLength+porchWidth);
            int x0 = Mathf.Max(area.xMin,Mathf.FloorToInt(centre.x-radius)), x1 = Mathf.Min(area.xMax-1,Mathf.CeilToInt(centre.x+radius));
            int z0 = Mathf.Max(area.yMin,Mathf.FloorToInt(centre.y-radius)), z1 = Mathf.Min(area.yMax-1,Mathf.CeilToInt(centre.y+radius));
            for (int z=z0; z<=z1; z++) for (int x=x0; x<=x1; x++)
            {
                var p = new Vector2(x+.5f,z+.5f); var d = p-centre;
                float dx = Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,ax))-half.x), dz = Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,az))-half.y);
                float distance2 = dx*dx + dz*dz;
                byte zone = distance2 < .22f ? Blocked : distance2 < 2f && building ? Wall : distance2 < 5f ? Edge : (byte)0;
                var door = p-sill; float along = Vector2.Dot(door,front);
                if (building && along >= -.75f && along < porchLength && Mathf.Abs(door.x*front.y - door.y*front.x)<porchWidth) zone = Blocked;
                int i = (z-area.yMin)*area.width + x-area.xMin;
                if (zone > edge[i]) edge[i] = zone;
            }
        }

        internal static void Apply(BirchfoldGeneratedWorld world)
        {
            var owned = world.generated.Where(t=>t && t.gameObject.activeInHierarchy).ToHashSet();
            var gpu = owned.Select(t=>t.GetComponent<BirchfoldFoliageRenderer>()).Single(g=>g);
            var terrain = owned.Select(t=>t.GetComponent<Terrain>()).Single(t=>t);
            if (!gpu.transform.localToWorldMatrix.isIdentity) throw new InvalidOperationException("Groundcover root no longer in survey space");
            var data = terrain.terrainData; var origin = terrain.GetPosition(); var size = data.size;
            if (data.alphamapLayers < 6 || data.terrainLayers[1].name != "Road" || size.x != 500 || size.z != 325)
                throw new InvalidDataException("Missing Birchfold survey/road layer");
            var shader = GroundcoverShader();
            var area = new RectInt(Mathf.RoundToInt(origin.x),Mathf.RoundToInt(origin.z),500,325);
            var edge = new byte[area.width*area.height]; var retention = new byte[edge.Length];
            var handPlaced = new List<(MeshRenderer renderer,string asset)>();
            var architecture = world.transform.Find("02_Architecture");
            foreach (var t in owned)
            {
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                var prefab = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                if (!prefab || AssetDatabase.GetAssetPath(prefab) != Prefabs + prefab.name + ".prefab") continue;
                string id = prefab.name; bool building = t.parent == architecture;
                if (building || id == "Asset_Stone_Wall_Seg" || id.StartsWith("Asset_Wood_Fence_",StringComparison.Ordinal) || id.StartsWith("Asset_Wet_Boulder_",StringComparison.Ordinal))
                    Stamp(t,prefab,building,area,edge);
                if (BirchfoldFoliageRenderer.IsGrassFern(id))
                    foreach (var renderer in t.GetComponentsInChildren<MeshRenderer>().Where(r=>owned.Contains(r.transform))) handPlaced.Add((renderer,id));
            }
            var surveyRoad = AssetDatabase.LoadAssetAtPath<Texture2D>(BirchfoldWorldImporter.Art + "/terrain/road_mask.png");
            if (!surveyRoad || !surveyRoad.isReadable || surveyRoad.width != data.alphamapWidth || surveyRoad.height != data.alphamapHeight)
                throw new InvalidDataException("Original survey road mask missing or misaligned");
            var raw = surveyRoad.GetPixels32(); int w = surveyRoad.width, h = surveyRoad.height;
            var splat = data.GetAlphamaps(0,0,w,h);
            int U(float x) => Mathf.Clamp(Mathf.RoundToInt((x-origin.x)/size.x*(w-1)),0,w-1);
            int V(float z) => Mathf.Clamp(Mathf.RoundToInt((z-origin.z)/size.z*(h-1)),0,h-1);
            int Road(float x,float z) => raw[V(z)*w+U(x)].r;
            var grassVerge = new List<Vector3>(); var fernVerge = new List<Vector3>(); var random = new System.Random(19937);
            for (int z=area.yMin; z<area.yMax; z++) for (int x=area.xMin; x<area.xMax; x++)
            {
                int i = (z-area.yMin)*area.width+x-area.xMin; float px=x+.5f, pz=z+.5f; int u=U(px), v=V(pz);
                // Original roads always win; only the narrow wall strip may reclaim dirt added by the courtyard pass.
                bool wall = edge[i]==Wall;
                if (edge[i]==Blocked || Road(px,pz)>30 || (!wall && splat[v,u,1]>.36f) || splat[v,u,2]>.72f) continue;
                bool verge = Road(px-2,pz)>55 || Road(px+2,pz)>55 || Road(px,pz-2)>55 || Road(px,pz+2)>55;
                float patch = .68f*Mathf.PerlinNoise(px*.23f,pz*.23f) + .32f*Mathf.PerlinNoise(px*.65f+17,pz*.65f+9);
                bool sheltered = edge[i]!=0 || verge;
                float clump = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.39f,.63f,patch));
                retention[i] = (byte)Mathf.RoundToInt(255 * (sheltered ? .43f+.57f*clump : .035f+.81f*clump));
                // GN intentionally excluded the original eaves and road reserve. Plant a few real new roots there, not in the paths themselves.
                if (!(wall || verge) || patch<.49f || splat[v,u,4]>.22f || splat[v,u,5]>.65f || random.NextDouble() > (wall ? .72 : .24)) continue;
                int tufts = random.Next(3,7);
                for (int j=0; j<tufts; j++)
                {
                    float east = px+((float)random.NextDouble()-.5f)*.84f, north = pz+((float)random.NextDouble()-.5f)*.84f;
                    int a=U(east), b=V(north);
                    if (Road(east,north)>30 || (!wall && splat[b,a,1]>.36f) || splat[b,a,4]>.22f || splat[b,a,2]>.72f) continue;
                    float y = origin.y + data.GetInterpolatedHeight((east-origin.x)/size.x,(north-origin.z)/size.z);
                    (random.Next(4)==0 ? fernVerge : grassVerge).Add(new Vector3(east,y-.016f,north));
                }
            }
            if (grassVerge.Count==0 || fernVerge.Count==0 || !edge.Contains(Wall) || !edge.Contains(Blocked)) throw new InvalidDataException("Missing building/road verge clumps");
            var grass = MaterialFor(Grass,shader,out var oldGrass); var fern = MaterialFor(Fern,shader,out var oldFern);
            InstallGroundcoverLighting(gpu);
            gpu.InstallDensity(area,retention,grassVerge.ToArray(),fernVerge.ToArray(),grass,fern);
            ValidateGroundcoverLighting(gpu);
            if (gpu.EffectiveGrassFernCount<=grassVerge.Count+fernVerge.Count || gpu.EffectiveGrassFernCount>=gpu.GrassFernCount)
                throw new InvalidDataException("Clump filtering or source inventory failed");
            foreach (var (renderer,asset) in handPlaced)
            {
                if (renderer.sharedMaterial != (asset==Grass ? oldGrass : oldFern)) continue;
                renderer.sharedMaterial = asset==Grass ? grass : fern;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); EditorUtility.SetDirty(renderer);
            }
            EditorUtility.SetDirty(gpu);
            Debug.Log($"Birchfold habitat: {gpu.GrassFernCount} source → {gpu.EffectiveGrassFernCount} effective grass/ferns, including {grassVerge.Count+fernVerge.Count} new grounded verge tufts. Two shared instanced materials.");
        }
    }
}
