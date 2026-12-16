using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sin.BattleVfx.Chapter2.Editor
{
    public static class Chapter2Build
    {
        internal const string Root = "Assets/_Project/BattleVFX/Chapter2";
        internal const string Generated = Root + "/Generated/";
        internal const string RegistryPath = Generated + "Chapter2Registry.asset";
        const string Shared = "Assets/_Project/BattleVFX/";
        internal static readonly string[] SurfaceIds = {"ThinIce","LampOil","MoltenSlag","CinderAsh"};
        internal static readonly string[] SpellKeys = {"vfx.wrath_anvil_slam","vfx.oil_flask_toss","vfx.quench_flood"};

        internal static T Require<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new IOException("Missing " + path);

        static T Owned<T>(string filename, Func<T> create) where T : Object
        {
            string path = Generated + filename;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            if (File.Exists(path)) throw new IOException("Unexpected asset type at " + path);
            asset = create();
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }

        static void Save(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        static Texture2D Texture(string name) => Require<Texture2D>(Shared+"Textures/"+name+".png");

        static Material Material(string name, Shader shader)
        {
            var mat = Owned(name+".mat", () => new Material(shader));
            mat.shader = shader;
            mat.enableInstancing = true;
            return mat;
        }

        static Mesh Mesh(string name, Action<Mesh> bake)
        {
            var mesh = Owned(name+".asset", () => new Mesh());
            bake(mesh);
            Save(mesh);
            return mesh;
        }

        static Transform Child(GameObject parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent.transform,false);
            return child;
        }

        static MeshRenderer Model(Transform node, Mesh mesh, Material material)
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        static DecalProjector Projector(GameObject root, Material material, float width)
        {
            var node = Child(root,"Ground projection");
            node.localRotation = Quaternion.Euler(90,0,0);
            var projector = node.gameObject.AddComponent<DecalProjector>();
            projector.material = material;
            projector.size = new Vector3(width,width,.6f);
            projector.pivot = Vector3.zero;
            return projector;
        }

        static GameObject Prefab(Scene scene, string id, Action<GameObject> setup)
        {
            var root = new GameObject(id);
            SceneManager.MoveGameObjectToScene(root,scene);
            try
            {
                setup(root);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root,Generated+id+".prefab",out bool saved);
                if (!saved || !prefab) throw new IOException("Failed to save "+id);
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Chapter2Playback Emitter(GameObject root, string name, Action<FoundryMeshes> create,
            Material material, float duration, bool loop=false)
        {
            var geometry = new FoundryMeshes();
            create(geometry);
            var playback = root.AddComponent<Chapter2Playback>();
            playback.duration = duration;
            playback.loop = loop;
            playback.motes = Model(Child(root,name),Mesh(name,geometry.Bake),material);
            return playback;
        }

        static void Expansion(Chapter2Playback fx, Material material, float start, float rise, float diameter)
        {
            fx.expandingDecal = Projector(fx.gameObject,material,.01f);
            fx.expandingDecal.enabled = false;
            fx.decalStart = start;
            fx.expansionTime = rise;
            fx.diameter = diameter;
        }

        [MenuItem("Sin/VFX/Chapter 2/1. Generate foundry surfaces and spells")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
            if (!AssetDatabase.IsValidFolder(Root+"/Generated"))
                AssetDatabase.CreateFolder(Root,"Generated");
            var decalShader = Require<Shader>(Root+"/Shaders/FoundryDecal.shader");
            var moteShader = Require<Shader>(Root+"/Shaders/FoundryMotes.shader");
            var decals = new Material[5];
            for (int i=0;i<decals.Length;i++)
            {
                string name = i<SurfaceIds.Length ? SurfaceIds[i]+"Decal" : "AnvilShockFront";
                var mat = decals[i] = Material(name,decalShader);
                mat.SetFloat("_SurfaceKind",i);
                mat.SetTexture("_FbmTex",Texture("T_Noise_FBM"));
                mat.SetTexture("_VoronoiTex",Texture("T_Noise_Voronoi"));
                Save(mat);
            }
            Material Motes(string name, float period)
            {
                var mat = Material(name,moteShader);
                mat.SetFloat("_LoopPeriod",period);
                mat.SetTexture("_NoiseTex",Texture("T_Noise_FBM"));
                mat.SetTexture("_SmokeTex",Texture("T_Smoke_Cloud"));
                Save(mat);
                return mat;
            }
            var cinders = Motes("Circulating ash",3);
            var bursts = Motes("Foundry bursts",0);
            var glaze = Material("Flask glaze",Shader.Find("Universal Render Pipeline/Lit"));
            glaze.SetColor("_BaseColor",new Color(.25f,.13f,.055f));
            glaze.SetFloat("_Smoothness",.82f);
            Save(glaze);
            var flask = Mesh("Stoneware flask",FoundryMeshes.Flask);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var surfaces = new GameObject[SurfaceIds.Length];
                for (int i=0;i<surfaces.Length;i++)
                    surfaces[i] = Prefab(scene,SurfaceIds[i],root =>
                    {
                        Projector(root,decals[i],i==1 ? 6 : 5);
                        if (i==3) Emitter(root,"Drifting ash",g=>g.Cinders(),cinders,3,true);
                    });
                var spells = new[]
                {
                    Prefab(scene,SpellKeys[0],root =>
                    {
                        var fx = Emitter(root,"Slag sparks and smoke",g=>g.Slam(),bursts,1.95f);
                        Expansion(fx,decals[4],0,.55f,6.8f);
                    }),
                    Prefab(scene,SpellKeys[1],root =>
                    {
                        var fx = Emitter(root,"Oil splash",g=>g.Oil(),bursts,2.15f);
                        Expansion(fx,decals[1],Chapter2Playback.FlaskImpact,.42f,6);
                        fx.bottle = Child(root,"Oil flask");
                        Model(fx.bottle,flask,glaze);
                        fx.trail = Child(root,"Flight trail").gameObject.AddComponent<LineRenderer>();
                        fx.trail.sharedMaterial = Require<Material>(Shared+"Generated/SpellFX.mat");
                        fx.trail.useWorldSpace = false;
                        fx.trail.positionCount = 16;
                        fx.trail.startWidth = .015f;
                        fx.trail.endWidth = .13f;
                        fx.trail.startColor = new Color(.44f,.26f,.08f,0);
                        fx.trail.endColor = new Color(1,.74f,.34f,.9f);
                        fx.Sample(0);
                    }),
                    Prefab(scene,SpellKeys[2],root => Emitter(root,"Quench jets and steam",g=>g.Flood(),bursts,2.65f))
                };
                var registry = Owned("Chapter2Registry.asset",ScriptableObject.CreateInstance<Chapter2Registry>);
                registry.surfaces = surfaces;
                registry.spells = spells;
                Save(registry);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
