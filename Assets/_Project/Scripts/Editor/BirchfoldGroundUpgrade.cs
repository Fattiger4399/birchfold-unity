using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldGroundUpgrade
    {
        const string Sources = "Assets/_Project/Art/TerrainPBR";
        static readonly string[] Soil = { "grass", "dirt", "farmland" };
        static readonly string[] Channels = { "Color", "NormalGL", "Roughness" };
        static readonly string[] Outputs = { "_Albedo", "_Normal", "_Mask" };
        static readonly float[] ScanMetres = { 2f, 2.17f, 2f };

        // Foundation, first accessible tread, outward direction, sill and clear width from stage 4's surveyed FORM, in local Unity XZ.
        internal static (Vector2 half, Vector2 tread, Vector2 front, Vector2 sill, float width) Footprint(string asset) => asset switch
        {
            "Asset_Farmhouse_A" => (new(4,5), new(-1.63f,-7.55f), Vector2.down, new(-1.68f,-5), 1.65f),
            "Asset_Farmhouse_B" => (new(6,3.5f), new(2.78f,-3.82f), Vector2.down, new(2.78f,-3.5f), 3.04f),
            "Asset_Farmhouse_C" => (new(3.5f,3), new(-1.25f,-4.38f), Vector2.down, new(-1.25f,-3), 1.62f),
            "Asset_Hay_Shed" => (new(4,3), new(0,-3.32f), Vector2.down, new(0,-3), 6.9f),
            "Asset_Wooden_Church" => (new(8.12f,4.79f), new(-12.43f,0), Vector2.left, new(-8,0), 3.25f),
            _ => throw new InvalidDataException("Unknown surveyed building: " + asset)
        };

        static Vector2 XZ(Vector3 p) => new(p.x,p.z);
        static byte[] Courtyards(Transform[] buildings, Terrain terrain)
        {
            int n = terrain.terrainData.alphamapResolution;
            var map = new byte[n*n]; var origin = XZ(terrain.GetPosition()); var step = XZ(terrain.terrainData.size)/(n-1);
            foreach (var b in buildings)
            {
                var prefab = PrefabUtility.GetCorrespondingObjectFromSource(b.gameObject);
                if (!prefab || AssetDatabase.GetAssetPath(prefab) != "Assets/_Project/Prefabs/Environment/" + prefab.name + ".prefab")
                    throw new InvalidDataException("Expected surveyed environment prefab: " + b.name);
                var form = Footprint(prefab.name);
                var centre = XZ(b.position); var ax = XZ(b.TransformVector(Vector3.right)); var az = XZ(b.TransformVector(Vector3.forward));
                var half = Vector2.Scale(form.half, new Vector2(ax.magnitude,az.magnitude));
                var tread = centre + ax*form.tread.x + az*form.tread.y;
                var front = (ax*form.front.x + az*form.front.y).normalized;
                ax.Normalize(); az.Normalize();
                float bounds = Mathf.Max(half.magnitude, (tread-centre).magnitude) + 6.5f;
                var p = centre - origin;
                int x0 = Mathf.Max(0,Mathf.FloorToInt((p.x-bounds)/step.x)), x1 = Mathf.Min(n-1,Mathf.CeilToInt((p.x+bounds)/step.x));
                int z0 = Mathf.Max(0,Mathf.FloorToInt((p.y-bounds)/step.y)), z1 = Mathf.Min(n-1,Mathf.CeilToInt((p.y+bounds)/step.y));
                int frontCore = 0;
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                {
                    var point = origin + new Vector2(x*step.x,z*step.y); var d = point-centre;
                    float side = Mathf.Max(0, Mathf.Abs(Vector2.Dot(d,ax))-half.x);
                    float end = Mathf.Max(0, Mathf.Abs(Vector2.Dot(d,az))-half.y);
                    var porch = point-tread;
                    float along = Vector2.Dot(porch,front), across = porch.x*front.y-porch.y*front.x;
                    int codes = YardCodes(side,end,along,across,Mathf.PerlinNoise(point.x*.61f,point.y*.61f));
                    if (along >= 1 && along <= 3 && Mathf.Abs(across) <= 1 && codes > 215) frontCore++;
                    int i = z*n+x; map[i] = (byte)Math.Max(map[i],codes);
                }
                if (frontCore < 8) throw new InvalidDataException("Missing directional door apron: " + b.name);
            }
            return map;
        }

        static int YardCodes(float side,float end,float along,float across,float noise)
        {
            noise = Mathf.Clamp01(noise);
            float skirt = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.1f,3.5f+noise,Mathf.Sqrt(side*side+end*end)));
            float radial = Mathf.Sqrt((along-1.5f)*(along-1.5f) + 2f*across*across);
            float apron = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.2f,4f+noise,radial));
            return Mathf.RoundToInt(255*Mathf.Max(.88f*skirt,.97f*apron));
        }

        sealed class Scan
        {
            public int width, height;
            public readonly Color32[][] pixels = new Color32[3][];
            public readonly string[] stamp = new string[3];
        }

        static Scan[] ReadScans()
        {
            var scans = new Scan[Soil.Length];
            var files = (Directory.Exists(Sources) ? Directory.EnumerateFiles(Sources,"*",SearchOption.AllDirectories) : Enumerable.Empty<string>())
                .Where(p => new[]{".jpg",".jpeg",".png"}.Contains(Path.GetExtension(p),StringComparer.OrdinalIgnoreCase))
                .ToLookup(Path.GetFileNameWithoutExtension,StringComparer.OrdinalIgnoreCase);
            using var sha = SHA256.Create();
            for (int k=0; k<scans.Length; k++)
            {
                try
                {
                    var scan = new Scan();
                    for (int c=0; c<Channels.Length; c++)
                    {
                        string name = Soil[k] + "_" + Channels[c]; var paths = files[name].ToArray();
                        if (paths.Length != 1) throw new InvalidDataException($"Expected one {name} JPG/PNG; found {paths.Length}.");
                        var tex = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                        try
                        {
                            var bytes = File.ReadAllBytes(paths[0]);
                            if (!tex.LoadImage(bytes) || tex.width < 2 || tex.height < 2)
                                throw new InvalidDataException("Unreadable scan: " + paths[0]);
                            if (c == 0) { scan.width = tex.width; scan.height = tex.height; }
                            if (tex.width != scan.width || tex.height != scan.height) throw new InvalidDataException("Scan dimensions disagree: " + paths[0]);
                            scan.pixels[c] = tex.GetPixels32();
                            scan.stamp[c] = "BirchfoldGround/v1/" + name + "/" + BitConverter.ToString(sha.ComputeHash(bytes));
                        }
                        finally { Object.DestroyImmediate(tex); }
                    }
                    scans[k] = scan;
                }
                catch (Exception e) when (e is InvalidDataException || e is IOException || e is UnauthorizedAccessException || e is UnityException)
                {
                    Debug.LogWarning($"Birchfold ground: using the procedural {Soil[k]} layer. {e.Message}");
                }
            }
            return scans;
        }

        static byte ClampByte(int value) => (byte)Math.Max(0,Math.Min(255,value));
        static void PebbleContrast(Scan scan)
        {
            var colour = scan.pixels[0]; int w = scan.width, h = scan.height;
            var luma = new byte[colour.Length];
            for (int i=0; i<colour.Length; i++) luma[i] = (byte)((2*colour[i].r+5*colour[i].g+colour[i].b)/8);
            int dx = Math.Max(1,w/128), dz = Math.Max(1,h/128);
            for (int y=0; y<h; y++) for (int x=0; x<w; x++)
            {
                int i=y*w+x;
                // Subtract a wrapped 1.7 cm neighbourhood, not a global brightness multiplier.
                int lift=(4*luma[i]-luma[y*w+(x+dx)%w]-luma[y*w+(x-dx+w)%w]-luma[((y+dz)%h)*w+x]-luma[((y-dz+h)%h)*w+x])/12;
                var c=colour[i]; colour[i]=new Color32(ClampByte(c.r+lift),ClampByte(c.g+lift),ClampByte(c.b+lift),255);
            }
        }

        static void PackRoughness(Color32[] pixels)
        {
            for (int i=0; i<pixels.Length; i++) pixels[i] = new Color32(0,255,128,(byte)(255-pixels[i].r)); // nonmetal, full AO, neutral height, smoothness
        }

        internal static void Apply(BirchfoldGeneratedWorld world)
        {
            var owned = world.generated.ToHashSet();
            Transform Child(Transform parent,string name) => parent.Cast<Transform>().Single(t => owned.Contains(t) && t.name == name);
            var terrain = Child(Child(world.transform,"01_Terrain"),"Terrain_Surface").GetComponent<Terrain>();
            if (!terrain) throw new InvalidDataException("Missing generated terrain.");
            var meta = BirchfoldTerrain.CheckSource(terrain); var data = terrain.terrainData;
            var buildings = Child(world.transform,"02_Architecture").Cast<Transform>().Where(owned.Contains).ToArray();
            if (buildings.Length != 16) throw new InvalidDataException("Expected sixteen surveyed building roots.");
            var yards = Courtyards(buildings,terrain);
            var scans = ReadScans(); // Decode all nine before touching any TerrainLayer, importer or output file.
            string[] prefixes = { scans[0] == null ? "Meadow" : "ScanGrass", scans[1] == null ? "GravelRoad" : "ScanDirt", scans[2] == null ? "Farmland" : "ScanFarmland" };
            foreach (string prefix in prefixes) foreach (string suffix in Outputs)
                BirchfoldTerrain.Owned<Texture2D>(BirchfoldTerrain.Output + "/" + prefix + suffix + ".png");
            BirchfoldTerrain.Owned<TerrainLayer>(BirchfoldTerrain.Output + "/" + BirchfoldTerrain.DryLayer);
            bool polished = owned.Any(t => t && t.GetComponent<BirchfoldPolishSet>());
            var weights = BirchfoldTerrain.Weights(meta,polished,yards);
            var layers = data.terrainLayers; Array.Resize(ref layers,7);
            for (int k=0; k<Soil.Length; k++)
            {
                var layer = layers[k];
                var scan = scans[k];
                if (scan == null) BirchfoldTerrain.BuildLayer(k,k==1);
                else
                {
                    Texture2D Tile(int c) => BirchfoldTerrain.Texture(prefixes[k]+Outputs[c],scan.pixels[c],c==1,c!=0,scan.width,scan.height,scan.stamp[c], () =>
                    {
                        if (c==0 && k==1) PebbleContrast(scan);
                        if (c==2) PackRoughness(scan.pixels[c]);
                    });
                    layer.diffuseTexture = Tile(0); layer.normalMapTexture = Tile(1); layer.maskMapTexture = Tile(2);
                    layer.normalScale = 1; layer.tileSize = Vector2.one*ScanMetres[k];
                    layer.maskMapRemapMin = Vector4.zero; layer.maskMapRemapMax = Vector4.one;
                }
            }
            var grass = layers[0]; if (scans[0] == null) { grass.tileSize = Vector2.one*16; grass.normalScale = .22f; }
            grass.diffuseRemapMax = new Vector4(.70f,.80f,.72f,1);
            layers[2].diffuseRemapMax = polished ? new Vector4(.98f,.76f,.45f,1) : Vector4.one;
            var dry = layers[6] = BirchfoldTerrain.Asset(BirchfoldTerrain.DryLayer, () => new TerrainLayer());
            dry.diffuseTexture = grass.diffuseTexture; dry.normalMapTexture = grass.normalMapTexture; dry.maskMapTexture = grass.maskMapTexture;
            dry.tileSize = grass.tileSize; dry.tileOffset = grass.tileSize*.43f; dry.normalScale = grass.normalScale;
            dry.maskMapRemapMin = Vector4.zero; dry.maskMapRemapMax = Vector4.one; dry.diffuseRemapMax = new Vector4(1,.94f,.61f,1);
            data.terrainLayers = layers; data.SetAlphamaps(0,0,weights); data.SetBaseMapDirty(); terrain.Flush();
            BirchfoldTerrain.CheckAlphas(data);
            foreach (int k in new[]{0,1,2,6}) { EditorUtility.SetDirty(layers[k]); AssetDatabase.SaveAssetIfDirty(layers[k]); }
            EditorUtility.SetDirty(data); AssetDatabase.SaveAssetIfDirty(data);
            Debug.Log($"Birchfold ground: {string.Join(", ",prefixes)}; 16 surveyed aprons, seven normalized layers from {(polished ? "polished field warp" : "raw masks")}.");
        }
    }
}
