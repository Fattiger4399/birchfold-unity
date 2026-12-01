using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldTerrain
    {
        const string Art = BirchfoldWorldImporter.Art;
        internal const string Output = Art + "/Generated/Terrain";
        internal const string DryLayer = "Meadow_Dry.terrainlayer";
        const string Owner = "BirchfoldTerrainGenerated";
        const int HeightRes = 513, MaskRes = 1024, TileRes = 256;
        static readonly string[] Layers = { "Meadow", "Road", "Farmland", "Blight", "StreamBank", "SlopeRock" };
        static readonly string[] Masks = { "road_mask", "farmland_mask", "blight_mask", "stream_bank_mask", "slope_rock_mask" };
        // Independent surveyed mask interiors, in south-first texels (x,z). Other masks are below 5% at each probe.
        static readonly Vector2Int[] Probes = { new(540,402), new(573,92), new(798,798), new(727,6), new(755,707) };
        static readonly float[] Metres = { 2.8f, 2.4f, 9f, 2.3f, 2f, 3.2f };
        static readonly Color32[] Dark = { new(70,94,53,255), new(109,90,66,255), new(152,121,74,255), new(62,39,58,255), new(64,58,48,255), new(68,66,69,255) };
        static readonly Color32[] Light = { new(165,181,100,255), new(191,165,127,255), new(225,203,147,255), new(139,90,126,255), new(148,143,127,255), new(158,155,143,255) };

        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidDataException("Birchfold terrain: " + reason);
        }

        static Vector3 XYZ(JToken value) => new((float)value[0], (float)value[1], (float)value[2]);

        internal static T Owned<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null && !File.Exists(path) && !File.Exists(path + ".meta") && !Directory.Exists(path)) return null;
            Check(asset is T && AssetDatabase.GetLabels(asset).Contains(Owner), "refusing to overwrite unowned asset: " + path);
            return (T)asset;
        }

        internal static T Asset<T>(string name, Func<T> create) where T : Object
        {
            string path = Output + "/" + name;
            var asset = Owned<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SetLabels(asset, new[] { Owner });
            return asset;
        }

        static float[,] Heights(JObject meta)
        {
            Check((int)meta["resolution"] == HeightRes && (string)meta["raw_dtype"] == "<u2" &&
                  (string)meta["raw_rows"] == "south_to_north" && (string)meta["raw_file"] == "terrain/terrain_carved_513.raw", "unexpected RAW layout");
            byte[] raw = File.ReadAllBytes(Art + "/terrain/terrain_carved_513.raw");
            Check(raw.Length == 2 * HeightRes * HeightRes, "wrong RAW byte count");
            var h = new float[HeightRes, HeightRes];
            for (int z = 0, i = 0; z < HeightRes; z++)
                for (int x = 0; x < HeightRes; x++, i += 2) h[z,x] = (raw[i] | raw[i + 1] << 8) / 65535f;
            return h;
        }

        // The offset has a 1.8–2.8 metre radius, not 1.8–2.8 texels on the non-square survey.
        static int FieldCoverage(Texture2D field, int x, int z, Vector2 spacing, Vector3 origin)
        {
            float east = origin.x + x * spacing.x, north = origin.z + z * spacing.y;
            float angle = 4 * Mathf.PI * Mathf.PerlinNoise(east * .19f, north * .19f);
            float radius = Mathf.Lerp(1.8f, 2.8f, Mathf.PerlinNoise(east * .09f + 23, north * .09f + 41));
            float u = (x + .5f + radius * Mathf.Cos(angle) / spacing.x) / MaskRes;
            float v = (z + .5f + radius * Mathf.Sin(angle) / spacing.y) / MaskRes;
            return Mathf.RoundToInt(255 * field.GetPixelBilinear(u, v).r);
        }

        internal static float[,,] Weights(JObject meta, bool warpField = false, byte[] yards = null)
        {
            var masks = new Color32[Masks.Length][];
            Texture2D field = null;
            var size = XYZ(meta["unity_size"]); var origin = XYZ(meta["unity_origin"]);
            var spacing = new Vector2(size.x, size.z) / (MaskRes - 1);
            for (int k = 0; k < Masks.Length; k++)
            {
                string file = "terrain/" + Masks[k] + ".png";
                Check((string)meta["masks"][Masks[k]] == file, "unexpected mask path: " + Masks[k]);
                string path = Art + "/" + file;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Check(importer != null, "missing " + path);
                if (importer.textureType != TextureImporterType.Default || importer.sRGBTexture || !importer.isReadable ||
                    importer.wrapMode != TextureWrapMode.Clamp || importer.mipmapEnabled || importer.maxTextureSize < MaskRes ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false; importer.isReadable = true; importer.mipmapEnabled = false;
                    importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = MaskRes;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Check(tex != null && tex.width == MaskRes && tex.height == MaskRes, "expected 1024²: " + file);
                // GetPixels32 already changes PNG north-first file rows to Unity bottom-first texels.
                masks[k] = tex.GetPixels32();
                if (k == 1) field = tex;
                for (int p = 0; p < Probes.Length; p++)
                {
                    byte r = masks[k][Probes[p].y * MaskRes + Probes[p].x].r;
                    Check(p == k ? r >= 245 : r <= 12, $"{file} missing or misplaced at reference {p}: {r}");
                }
            }
            int changed = 0;
            var w = new float[MaskRes, MaskRes, Layers.Length + (yards == null ? 0 : 1)];
            // Each independent map covers part of the remaining substrate. Allocate whole 8-bit alpha codes so even the stored sum is one.
            int[] topDown = { 5, 4, 1, 2, 3 }; // cliff, wet bank, road, field, litter; remainder is turf
            for (int z = 0; z < MaskRes; z++)
                for (int x = 0; x < MaskRes; x++)
                {
                    int remaining = 255, i = z * MaskRes + x;
                    float east = origin.x + x * spacing.x, north = origin.z + z * spacing.y;
                    foreach (int k in topDown)
                    {
                        int coverage = masks[k - 1][i].r;
                        if (yards != null && k == 1)
                        {
                            float r = coverage / 255f;
                            // Only disturb the surveyed feather; neither meadow interiors nor the road centre move.
                            if (coverage > 0 && coverage < 235)
                                r += 2.6f * r * (1-r) * (Mathf.PerlinNoise(east * .65f, north * .65f) - .5f);
                            coverage = Mathf.Max(yards[i], Mathf.RoundToInt(255 * Mathf.Clamp01(r)));
                        }
                        if (warpField && k == 2 && remaining > 0)
                        {
                            int warped = FieldCoverage(field, x, z, spacing, origin);
                            if (Mathf.Abs(warped - coverage) > 20) changed++;
                            coverage = warped;
                        }
                        int codes = (remaining * coverage + 127) / 255;
                        w[z,x,k] = codes / 255f;
                        remaining -= codes;
                    }
                    if (yards != null && remaining > 0)
                    {
                        float patch = .72f * Mathf.PerlinNoise(east/42f + 13f, north/42f) + .28f * Mathf.PerlinNoise(east/18f, north/18f + 29f);
                        int dry = Mathf.RoundToInt(remaining * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, .70f, patch)));
                        w[z,x,Layers.Length] = dry / 255f;
                        remaining -= dry;
                    }
                    w[z,x,0] = remaining / 255f;
                }
            Check(!warpField || changed > 1000, "field boundary did not move");
            return w;
        }

        static void CheckTerrain(TerrainData data, Vector3 origin)
        {
            var survey = JObject.Parse(File.ReadAllText(Art + "/data/unity_import_check.json"));
            var samples = (JArray)survey["terrain"]["samples"];
            Check(samples.Count >= 2, "missing height survey");
            foreach (var s in samples)
            {
                float worldY = origin.y + data.GetHeight((int)s["gridX"], (int)s["gridZ"]);
                Check(Mathf.Abs(worldY - (float)s["blenderGridM"]) < 0.004f, "RAW orientation/height at " + s["landmark"]);
            }
            CheckAlphas(data);
        }

        internal static void CheckAlphas(TerrainData data)
        {
            for (int k = 0; k < Probes.Length; k++)
                Check(data.GetAlphamaps(Probes[k].x, Probes[k].y, 1, 1)[0,0,k + 1] > 0.9f, Layers[k+1] + " splat displaced");
            for (int row = 0; row < MaskRes; row += 32)
            {
                var actual = data.GetAlphamaps(0, row, MaskRes, 32);
                int rows = actual.GetLength(0), cols = actual.GetLength(1), count = actual.GetLength(2);
                for (int z = 0; z < rows; z++)
                    for (int x = 0; x < cols; x++)
                    {
                        float sum = 0;
                        for (int k = 0; k < count; k++) sum += actual[z,x,k];
                        if (!(Mathf.Abs(sum - 1f) < 0.001f)) throw new InvalidDataException($"Unnormalized splat at ({x},{z + row}): {sum}");
                    }
            }
        }

        // Wrapped lattice coordinates make the albedo, relief derivatives and roughness tile together across every edge.
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 0x9e3779b9u ^ (uint)y * 0x85ebca77u ^ (uint)(seed + 1) * 0xc2b2ae3du;
                h = (h ^ (h >> 16)) * 0x7feb352du; h = (h ^ (h >> 15)) * 0x846ca68bu;
                return ((h ^ (h >> 16)) & 65535u) / 65535f;
            }
        }

        static float Noise(float u, float v, int nx, int ny, int seed)
        {
            float x = Mathf.Repeat(u, 1) * nx, y = Mathf.Repeat(v, 1) * ny;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float a = Mathf.SmoothStep(0, 1, x - ix), b = Mathf.SmoothStep(0, 1, y - iy);
            ix %= nx; iy %= ny;
            int jx = (ix + 1) % nx, jy = (iy + 1) % ny;
            return Mathf.Lerp(Mathf.Lerp(Hash(ix,iy,seed), Hash(jx,iy,seed), a), Mathf.Lerp(Hash(ix,jy,seed), Hash(jx,jy,seed), a), b);
        }

        static float Pebbles(float u, float v, int seed)
        {
            const int n = 16;
            float x = u * n, y = v * n; int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            float best = 0;
            for (int j = cy-1; j <= cy+1; j++) for (int i = cx-1; i <= cx+1; i++)
            {
                int a = (i+n)%n, b = (j+n)%n;
                float dx = (i + 0.15f + 0.7f * Hash(a,b,seed) - x) * 1.2f;
                float dy = j + 0.15f + 0.7f * Hash(a,b,seed+1) - y;
                float radius = 0.18f + 0.43f * Hash(a,b,seed+2);
                best = Mathf.Max(best, 1f - (dx*dx + dy*dy) / (radius*radius));
            }
            return best;
        }

        internal static Texture2D Texture(string name, Color32[] pixels, bool normal, bool linear, int width = TileRes, int height = TileRes, string recipe = null, Action prepare = null)
        {
            string path = Output + "/" + name + ".png";
            bool create = !Owned<Texture2D>(path);
            if (create || recipe == null || AssetImporter.GetAtPath(path).userData != recipe)
            {
                prepare?.Invoke();
                var temp = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
                byte[] png;
                try { temp.SetPixels32(pixels); temp.Apply(); png = temp.EncodeToPNG(); }
                finally { Object.DestroyImmediate(temp); }
                if (create || !File.ReadAllBytes(path).SequenceEqual(png))
                {
                    File.WriteAllBytes(path, png);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (create || importer.textureType != type || importer.sRGBTexture == linear || importer.wrapMode != TextureWrapMode.Repeat ||
                !importer.mipmapEnabled || importer.filterMode != FilterMode.Trilinear || importer.anisoLevel != 8 ||
                importer.maxTextureSize < Mathf.Max(width,height) || normal && (importer.convertToNormalmap || importer.flipGreenChannel) ||
                linear && !normal && (importer.alphaSource != TextureImporterAlphaSource.FromInput || importer.alphaIsTransparency) ||
                recipe != null && importer.userData != recipe)
            {
                if (recipe != null) importer.userData = recipe;
                importer.textureType = type; importer.sRGBTexture = !linear; importer.wrapMode = TextureWrapMode.Repeat;
                importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, Mathf.NextPowerOfTwo(Mathf.Max(width,height)));
                if (normal) { importer.convertToNormalmap = false; importer.flipGreenChannel = false; }
                if (linear && !normal) { importer.alphaSource = TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency = false; }
                importer.mipmapEnabled = true; importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            var result = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Check(result != null, "cannot import tile " + path);
            if (create) AssetDatabase.SetLabels(result, new[] { Owner });
            return result;
        }

        internal static TerrainLayer BuildLayer(int k, bool gravelRoad = false)
        {
            int n = TileRes;
            var relief = new float[n*n]; var albedo = new Color32[n*n]; var normals = new Color32[n*n]; var packed = new Color32[n*n];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                int i = z*n+x; float u = (x+0.5f)/n, v = (z+0.5f)/n;
                float patch = Noise(u,v,5,5,k), grain = Noise(u,v,96,96,k+7);
                float detail = Noise(u + patch*0.028f,v,24,24,k+4), feature, rough;
                switch (k)
                {
                    case 0: feature = Noise(u + detail*0.02f,v,75,22,k); rough = 0.85f; break; // grass fibrils
                    case 1: float stones = Pebbles(u,v,k); feature = gravelRoad ? .22f*grain + .78f*stones : .62f*grain + .38f*stones; rough = .81f; break;
                    case 2: feature = 0.5f + 0.5f*Mathf.Cos((u*9 + v + patch*0.19f)*Mathf.PI*2); rough = 0.88f; break; // furrows
                    case 3: feature = detail * 0.65f + Noise(u,v,62,33,k)*0.35f; rough = 0.76f; break; // broken peat and litter
                    case 4: feature = Pebbles(u,v,k); rough = 0.32f; break;
                    default: feature = Mathf.Clamp01(Mathf.Abs(Mathf.Sin((v*4 + u*2 + patch*0.55f)*Mathf.PI)) * 2.2f) * (0.5f+0.5f*detail); rough = 0.7f; break; // shale partings
                }
                float tone = 0.25f*patch + 0.14f*detail + 0.17f*grain + 0.44f*feature;
                float h = 0.17f*patch + 0.18f*detail + 0.09f*grain + 0.56f*feature;
                relief[i] = h;
                albedo[i] = Color32.Lerp(Dark[k], Light[k], Mathf.Clamp01((tone-0.5f)*(gravelRoad ? 2.55f : 1.55f)+0.5f));
                packed[i] = new Color(0, 0.76f + 0.24f*h, h, 1-Mathf.Clamp01(rough + (grain-0.5f)*0.18f - (feature-0.5f)*0.13f));
            }
            float gain = n * 0.065f / (2*Metres[k]);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                float dx = relief[z*n+(x+1)%n] - relief[z*n+(x+n-1)%n];
                float dz = relief[((z+1)%n)*n+x] - relief[((z+n-1)%n)*n+x];
                var normal = new Vector3(-dx*gain, -dz*gain, 1).normalized;
                normals[z*n+x] = new Color(normal.x*0.5f+0.5f, normal.y*0.5f+0.5f, normal.z*0.5f+0.5f, 1);
            }
            string name = Layers[k]; var layer = Asset(name + ".terrainlayer", () => new TerrainLayer());
            layer.tileSize = Vector2.one * Metres[k];
            if (k == 0 || k == 2) layer.diffuseRemapMax = Vector4.one;
            if (gravelRoad) name = "GravelRoad";
            layer.diffuseTexture = Texture(name + "_Albedo", albedo, false, false);
            layer.normalMapTexture = Texture(name + "_Normal", normals, true, true);
            layer.maskMapTexture = Texture(name + "_Mask", packed, false, true);
            layer.normalScale = 1; layer.maskMapRemapMin = Vector4.zero; layer.maskMapRemapMax = Vector4.one;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        static void CheckLayers(TerrainLayer[] layers)
        {
            Check(layers.Length == Layers.Length || (layers.Length == Layers.Length + 1 && layers[Layers.Length] &&
                layers[Layers.Length] == Owned<TerrainLayer>(Output + "/" + DryLayer)), "unexpected terrain layer set");
            for (int k = 0; k < Layers.Length; k++)
                Check(layers[k] && layers[k] == Owned<TerrainLayer>(Output + "/" + Layers[k] + ".terrainlayer"), "unexpected layer: " + Layers[k]);
        }

        internal static JObject CheckSource(Terrain terrain)
        {
            var data = terrain.terrainData;
            Check(data && data == Owned<TerrainData>(Output + "/BirchfoldTerrain.asset") && data.alphamapResolution == MaskRes, "unexpected terrain data");
            CheckLayers(data.terrainLayers);
            var meta = JObject.Parse(File.ReadAllText(Art + "/terrain/terrain_meta.json"));
            Check((terrain.GetPosition() - XYZ(meta["unity_origin"])).sqrMagnitude < .0001f && (data.size - XYZ(meta["unity_size"])).sqrMagnitude < .0001f &&
                (terrain.transform.lossyScale - Vector3.one).sqrMagnitude < 1e-8f && terrain.transform.rotation == Quaternion.identity, "terrain no longer aligned to source masks");
            return meta;
        }

        internal static void Polish(Terrain terrain)
        {
            var meta = CheckSource(terrain);
            var data = terrain.terrainData;
            var layers = data.terrainLayers;
            var weights = Weights(meta, true);
            if (layers.Length != Layers.Length) data.terrainLayers = layers.Take(Layers.Length).ToArray();
            data.SetAlphamaps(0, 0, weights);
            // Absolute URP/Lit tint: measured mean linear Rec.709 Y is 81% of the original tile.
            layers[2].diffuseRemapMax = new Vector4(.98f, .76f, .45f, 1);
            layers[0].tileSize = Vector2.one * 5.6f;
            layers[5].tileSize = Vector2.one * 5.2f;
            data.SetBaseMapDirty();
            terrain.Flush();
            CheckAlphas(data);
            foreach (int k in new[] { 0, 2, 5 }) { EditorUtility.SetDirty(layers[k]); AssetDatabase.SaveAssetIfDirty(layers[k]); }
            EditorUtility.SetDirty(data); AssetDatabase.SaveAssetIfDirty(data);
        }

        static void CheckWater(GameObject water, JObject meta)
        {
            var filters = water.GetComponentsInChildren<MeshFilter>();
            Check(filters.Length == 1 && filters[0].sharedMesh != null, "expected one stream mesh");
            var mesh = filters[0].sharedMesh;
            var renderer = filters[0].GetComponent<MeshRenderer>();
            Check(renderer != null && renderer.sharedMaterial != null && renderer.sharedMaterial.shader.name == "Birchfold/StreamWater", "missing URP stream material");
            var verts = mesh.vertices; var colors = mesh.colors;
            Check(colors.Length == verts.Length && verts.Length > 0, "stream vertex colors missing");
            for (int i = 0; i < verts.Length; i++) verts[i] = filters[0].transform.TransformPoint(verts[i]);
            var probes = (JObject)meta["water"]["probes"];
            foreach (string name in new[] { "spring", "site_05", "transition_05", "deepest", "site_02", "outlet" })
            {
                var p = probes[name]; Vector3 point = XYZ(p["unity_xyz"]);
                int closest = 0;
                for (int i = 1; i < verts.Length; i++) if ((verts[i]-point).sqrMagnitude < (verts[closest]-point).sqrMagnitude) closest = i;
                Check((verts[closest]-point).sqrMagnitude < 0.002f*0.002f && Mathf.Abs(colors[closest].r - (float)p["red"]) <= 1f/255f + 0.00001f,
                    "stream position or vertex Color.R at " + name);
            }
        }

        internal static Terrain Build(Transform parent, GameObject waterPrefab)
        {
            Check(parent != null && waterPrefab != null && (parent.lossyScale - Vector3.one).sqrMagnitude < 1e-8f, "missing terrain parent/prefab or scaled terrain root");
            var meta = JObject.Parse(File.ReadAllText(Art + "/terrain/terrain_meta.json"));
            Vector3 origin = XYZ(meta["unity_origin"]), size = XYZ(meta["unity_size"]);
            Check(size.x == 500 && size.z == 325 && size.y > 0 && !float.IsInfinity(size.y) && Mathf.Abs(origin.y - (float)meta["min_height"]) < 0.001f, "invalid Unity terrain bounds");
            var previous = Owned<TerrainData>(Output + "/BirchfoldTerrain.asset");
            if (previous) CheckLayers(previous.terrainLayers); // Never drop an artist's layer during a full sync either.
            var heights = Heights(meta); var weights = Weights(meta);
            if (!AssetDatabase.IsValidFolder(Art + "/Generated")) AssetDatabase.CreateFolder(Art, "Generated");
            if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder(Art + "/Generated", "Terrain");
            var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            Check(shader != null, "URP Terrain/Lit missing");
            var mat = Asset("BirchfoldTerrain.mat", () => new Material(shader));
            mat.shader = shader; mat.enableInstancing = true;
            mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_MASKMAP"); mat.EnableKeyword("_TERRAIN_INSTANCED_PERPIXEL_NORMAL");
            EditorUtility.SetDirty(mat);
            var data = Asset("BirchfoldTerrain.asset", () => new TerrainData());
            var layers = new TerrainLayer[Layers.Length];
            for (int k = 0; k < layers.Length; k++) layers[k] = BuildLayer(k);
            data.heightmapResolution = HeightRes; data.size = size; data.SetHeights(0, 0, heights);
            data.terrainLayers = layers; data.alphamapResolution = MaskRes; data.SetAlphamaps(0, 0, weights);
            CheckTerrain(data, origin); EditorUtility.SetDirty(data);

            var node = parent.Find("Terrain_Surface");
            Terrain terrain;
            if (node == null)
            {
                var go = Terrain.CreateTerrainGameObject(data); go.name = "Terrain_Surface"; go.transform.SetParent(parent, false);
                terrain = go.GetComponent<Terrain>();
            }
            else { terrain = node.GetComponent<Terrain>(); Check(terrain != null && terrain.terrainData == data, "occupied Terrain_Surface node"); }
            terrain.transform.SetPositionAndRotation(origin, Quaternion.identity); terrain.transform.localScale = Vector3.one;
            terrain.materialTemplate = mat; terrain.drawInstanced = true; terrain.heightmapPixelError = 1; terrain.basemapDistance = 650;
            var stream = parent.Find("Stream_Water");
            if (!stream)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(waterPrefab, parent);
                go.name = "Stream_Water"; stream = go.transform;
            }
            else Check(PrefabUtility.GetCorrespondingObjectFromSource(stream.gameObject) == waterPrefab, "occupied Stream_Water node");
            stream.SetPositionAndRotation(Vector3.zero, Quaternion.identity); stream.localScale = Vector3.one;
            CheckWater(stream.gameObject, meta);
            Debug.Log("Birchfold terrain: RAW survey, 5 independent mask landmarks, 1,048,576 normalized terrain texels, and 6 world-space water/R probes passed.");
            return terrain;
        }
    }
}
