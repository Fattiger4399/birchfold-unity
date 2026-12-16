using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Birchfold
{
    public static partial class BirchfoldCh2World
    {
        internal const string Art = "Assets/_Project/Art/worlds/blackanvil";
        internal const string PaletteArt = "Assets/_Project/Art/materials_pbr/blackanvil";
        const string Prefabs = "Assets/_Project/Prefabs/worlds/blackanvil";
        const string ScenePath = "Assets/_Project/Scenes/Blackanvil_Main.unity";
        const string AssemblyPath = Prefabs + "/Blackanvil_World.prefab";
        const string Menu = "Sin/World/Build Chapter 2 Blackanvil Scene";
        static JObject manifest, terrainMeta;
        static Terrain land;
        static readonly Dictionary<string, Material> palette = new();
        static readonly Dictionary<string, GameObject> models = new();
        static readonly Dictionary<string, Texture2D> masks = new();
        static string Output => Path.GetFullPath("VerificationRenders/Chapter2_Blackanvil");
        static void Check(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
        static Vector3 V(JToken a) => new((float)a[0], (float)a[1], (float)a[2]);
        static Quaternion Q(JToken a) => new((float)a[0], (float)a[1], (float)a[2], (float)a[3]);
        static Color RGB(JToken a) => new((float)a[0], (float)a[1], (float)a[2]);
        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            if (parent) t.SetParent(parent, false);
            return t;
        }
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            Folder(path.Substring(0,slash));
            AssetDatabase.CreateFolder(path.Substring(0,slash), path.Substring(slash+1));
        }
        static T Store<T>(string path, T value) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            value.name = Path.GetFileNameWithoutExtension(path);
            if (!existing) { AssetDatabase.CreateAsset(value, path); return value; }
            // Update the GPU buffers as well as the serialized data. CopySerialized alone leaves old
            // mesh/texture buffers resident when a second build renders within the same editor.
            if (existing is Mesh mesh && value is Mesh sourceMesh)
            {
                mesh.Clear(false); mesh.indexFormat=sourceMesh.indexFormat; mesh.vertices=sourceMesh.vertices;
                mesh.uv=sourceMesh.uv; mesh.normals=sourceMesh.normals; mesh.subMeshCount=sourceMesh.subMeshCount;
                for(int i=0;i<mesh.subMeshCount;i++) mesh.SetIndices(sourceMesh.GetIndices(i),sourceMesh.GetTopology(i),i,false);
                mesh.RecalculateBounds(); mesh.UploadMeshData(false);
            }
            else if (existing is Texture2D texture && value is Texture2D sourceTexture)
            {
                Check(texture.Reinitialize(sourceTexture.width,sourceTexture.height,sourceTexture.format,sourceTexture.mipmapCount>1),
                    "Unable to update texture "+path);
                texture.LoadRawTextureData(sourceTexture.GetRawTextureData<byte>());
                texture.wrapModeU=sourceTexture.wrapModeU; texture.wrapModeV=sourceTexture.wrapModeV;
                texture.filterMode=sourceTexture.filterMode; texture.anisoLevel=sourceTexture.anisoLevel;
                texture.Apply(false,false);
            }
            else if(existing is Material material && value is Material sourceMaterial)
            {
                material.shader=sourceMaterial.shader;
                material.CopyPropertiesFromMaterial(sourceMaterial);
                material.enableInstancing=sourceMaterial.enableInstancing;
                material.doubleSidedGI=sourceMaterial.doubleSidedGI;
                material.SetShaderPassEnabled("ShadowCaster",sourceMaterial.GetShaderPassEnabled("ShadowCaster"));
            }
            else EditorUtility.CopySerialized(value, existing);
            Object.DestroyImmediate(value);
            Dirty(existing);
            return existing;
        }
        static void Dirty(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }
        static JObject Read(string relative) => JObject.Parse(File.ReadAllText(Art + "/" + relative));
        static string ModelType(string id) => id switch
        {
            "ch2_bell_tower" or "ch2_cinder_chapel" or "ch2_house_v1" or "ch2_house_v2" or
                "ch2_house_v3" or "ch2_slag_inn" => "architecture",
            "ch2_snow_pine" or "ch2_charred_pine" => "foliage/conifer_trees",
            "ch2_canyon_rock" => "foliage/woodland_rocks",
            "ch2_bridge_east" or "ch2_bridge_west" or "ch2_broken_bridge" or "ch2_forge_hall" or
                "ch2_hydro_foundry" or "ch2_main_furnace" or "ch2_mine_headframe" or
                "ch2_terminal_north" or "ch2_terminal_slag" or "ch2_viaduct_east" or
                "ch2_viaduct_west" or "ch2_winch_tower" => "industrial",
            _ => throw new InvalidDataException("Unclassified Blackanvil model: " + id)
        };
        static string HandoffPath(string relative) =>
            relative.StartsWith("meshes/", StringComparison.Ordinal)
                ? "Assets/_Project/Art/" + ModelType(Path.GetFileNameWithoutExtension(relative)) + "/" + relative
                : Art + "/" + relative;
        static string ModelPrefab(string id) => "Assets/_Project/Prefabs/" + ModelType(id) + "/" + id + ".prefab";
        static void Inputs()
        {
            Folder(Art); Folder(Prefabs);
            string source = Environment.GetEnvironmentVariable("BIRCHFOLD_CH2_EXPORT");
            if (string.IsNullOrEmpty(source)) source = Path.GetFullPath("../05_unity_export/ch2_blackanvil");
            string manifestName = "ch2_unity_manifest.json";
            bool upstream = Directory.Exists(source);
            void Sync(string relative)
            {
                string to = HandoffPath(relative);
                Folder(Path.GetDirectoryName(to).Replace('\\','/'));
                if (!upstream) { Check(File.Exists(to), "Missing handoff asset " + to); return; }
                string from = Path.Combine(source, relative);
                Check(File.Exists(from), "Incomplete handoff " + from);
                byte[] bytes = File.ReadAllBytes(from);
                if (!File.Exists(to) || !File.ReadAllBytes(to).SequenceEqual(bytes))
                    File.WriteAllBytes(to, bytes);
            }
            Sync(manifestName); manifest = Read(manifestName);
            string meta = (string)manifest["terrain"]; Sync(meta); terrainMeta = Read(meta);
            Sync("terrain/" + terrainMeta["heightmap"]); Sync("terrain/" + terrainMeta["heightmap_preview"]);
            foreach (string mask in terrainMeta["masks"]) Sync("terrain/" + mask);
            foreach (var pair in (JObject)manifest["assets"]) Sync((string)pair.Value["fbx"]);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string dir in new[]{"Materials","Textures","TerrainData","Geometry","Lighting","Scatter"}) Folder(Art+"/"+dir);
            Folder(PaletteArt + "/Materials");
            Folder(PaletteArt + "/Textures");
        }

        [MenuItem(Menu)]
        public static void Build()
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage()==null,
                "Run in scene Edit Mode.");
            for (int i=0; i<SceneManager.sceneCount; i++)
                Check(!SceneManager.GetSceneAt(i).isDirty, "Save your open scene changes before building Chapter 2.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Inputs();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                {
                    palette.Clear(); models.Clear(); masks.Clear();
                    BuildAssets();
                    var root = Child(null,"Blackanvil_World");
                    land = TerrainWorld(root);
                    Place(root,"Buildings","buildings");
                    Place(root,"Broken Bridge","bridge_parts");
                    Place(root,"Cable Terminals","cable_terminals");
                    BuildCables(root);
                    Markers(root);
                    Scatter(root);
                    Atmosphere(root);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject,AssemblyPath,out bool saved);
                    Check(saved && prefab, "Could not save the world prefab.");
                }
                var scene = File.Exists(ScenePath) ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var owned = scene.GetRootGameObjects().Where(o=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(o)==AssemblyPath).ToArray();
                Check(owned.Length<=1, "Duplicate world prefab in chapter scene.");
                var world = owned.SingleOrDefault() ?? (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssemblyPath),scene);
                SceneLighting(world.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                Check(EditorSceneManager.SaveScene(scene,ScenePath),"Could not save Chapter 2.");
                scene = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                Verify(scene);
                if (scene.isDirty) EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                Debug.Log("WO-014 verified: " + Output);
            }
            catch
            {
                if (!Application.isBatchMode && setup.Length>0 && setup.All(s=>!string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                throw;
            }
        }

        static void Place(Transform root,string group,string rows)
        {
            var parent = Child(root,group);
            foreach (var row in manifest[rows])
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(models[(string)row["prefab_key"]],parent);
                go.name=(string)row["id"];
                go.transform.SetPositionAndRotation(V(row["position"]),Q(row["rotation_xyzw"]));
                go.transform.localScale=V(row["scale"]);
            }
        }
        static void Markers(Transform root)
        {
            foreach (string group in new[]{"pois","interior_anchors","monster_zones","resource_zones"})
            {
                var holder=Child(root,group);
                foreach(var row in manifest[group])
                {
                    var t=Child(holder,(string)(row["site_id"] ?? row["id"] ?? row["zone_id"]));
                    if(row["polygon"]!=null)
                    {
                        var pts=row["polygon"].Select(V).ToArray();
                        t.position=pts.Aggregate(Vector3.zero,(a,b)=>a+b)/pts.Length;
                        var vertices=pts.Select(p=>p-t.position-Vector3.up*2).Concat(pts.Select(p=>p-t.position+Vector3.up*5)).ToArray();
                        var indices=new List<int>();
                        for(int k=0;k<pts.Length;k++)
                        {
                            int next=(k+1)%pts.Length, n=pts.Length;
                            indices.AddRange(new[]{k,next,k+n,next,next+n,k+n});
                            if(k>=2) indices.AddRange(new[]{0,k,k-1,n,n+k-1,n+k});
                        }
                        var mesh=new Mesh {vertices=vertices,triangles=indices.ToArray()}; mesh.RecalculateBounds();
                        var col=t.gameObject.AddComponent<MeshCollider>();
                        col.sharedMesh=Store(Art+"/Geometry/Zone_"+t.name+".asset",mesh);
                        col.convex=true; col.isTrigger=true;
                    }
                    else
                    {
                        t.position=V(row["position"] ?? row["center"]);
                        if(group=="resource_zones" || group=="interior_anchors")
                        {
                            var col=t.gameObject.AddComponent<SphereCollider>();
                            col.isTrigger=true; col.radius=(float?)row["radius_m"] ?? 1.6f;
                        }
                    }
                }
                // One entry has the same contract ID as a building. A nested prefab gives both IDs
                // their own serialization scope when Unity matches existing objects by name.
                if(group=="interior_anchors")
                {
                    PrefabUtility.SaveAsPrefabAssetAndConnect(holder.gameObject,Prefabs+"/interior_anchors.prefab",
                        InteractionMode.AutomatedAction,out bool saved);
                    Check(saved,"Could not save entrance anchors.");
                }
            }
        }
        static void Surface(Transform node, Mesh mesh, params Material[] mats)
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats;
        }
        static void BuildCables(Transform root)
        {
            var group=Child(root,"Haulage");
            foreach(var line in manifest["cables"])
            {
                var t=Child(group,(string)line["id"]); int number=0;
                foreach(var strand in line["strands"])
                {
                    var pts=strand["points"].Select(V).ToArray(); float radius=(float)strand["radius_m"];
                    var v=new Vector3[pts.Length*8]; var ix=new List<int>();
                    for(int k=0;k<pts.Length;k++)
                    {
                        var axis=(pts[Math.Min(k+1,pts.Length-1)]-pts[Math.Max(0,k-1)]).normalized;
                        var right=Vector3.Cross(Vector3.up,axis).normalized;
                        var up=Vector3.Cross(axis,right);
                        for(int j=0;j<8;j++)
                        {
                            float a=j*Mathf.PI/4; int p=k*8+j, q=k*8+(j+1)%8;
                            v[p]=pts[k]+radius*(right*Mathf.Cos(a)+up*Mathf.Sin(a));
                            if(k+1<pts.Length) ix.AddRange(new[]{p,q,p+8,q,q+8,p+8});
                        }
                    }
                    var mesh=new Mesh {vertices=v,triangles=ix.ToArray()}; mesh.RecalculateNormals();
                    string id=t.name+"_"+(++number);
                    Surface(Child(t,id),Store("Assets/_Project/Art/industrial/meshes/"+id+".asset",mesh),palette["MAT_BA_iron"]);
                }
            }
        }
    }
}
