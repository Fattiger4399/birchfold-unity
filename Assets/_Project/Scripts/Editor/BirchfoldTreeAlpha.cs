using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Birchfold
{
    // One instance per menu run. Only pass the _BaseMap of a manifest-confirmed canopy slot.
    internal sealed class BirchfoldTreeAlpha
    {
        readonly Dictionary<string, Atlas> atlases = new Dictionary<string, Atlas>(StringComparer.Ordinal);

        sealed class Atlas
        {
            internal readonly int width, height, clipped;
            internal readonly float cutoff;
            internal readonly bool[] below;

            internal Atlas(string path, float cutoff)
            {
                this.cutoff = cutoff;
                var image = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try
                {
                    if (!image.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException("Cannot decode canopy atlas: " + path);
                    width = image.width; height = image.height;
                    var pixels = image.GetPixels32();
                    below = new bool[pixels.Length];
                    for (int i = 0; i < pixels.Length; ++i)
                        if (pixels[i].a < 255f * cutoff) { below[i] = true; clipped++; }
                }
                finally { UnityEngine.Object.DestroyImmediate(image); }
            }
        }

        internal bool Configure(Texture2D atlas, Mesh source, int subMesh, float cutoff, bool spruce)
        {
            if (!atlas || !source || !(cutoff > 0 && cutoff < 1) || subMesh < 0 || subMesh >= source.subMeshCount ||
                source.GetTopology(subMesh) != MeshTopology.Triangles || !source.HasVertexAttribute(VertexAttribute.TexCoord0))
                throw new InvalidDataException("Expected LOD0 canopy triangles, UV0, a base atlas and a cutout threshold.");
            string path = AssetDatabase.GetAssetPath(atlas);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!path.StartsWith(BirchfoldWorldImporter.Art + "/textures/", StringComparison.Ordinal) ||
                !path.EndsWith("_base_color.png", StringComparison.OrdinalIgnoreCase) || !imp ||
                imp.textureType != TextureImporterType.Default || imp.textureShape != TextureImporterShape.Texture2D || !imp.DoesSourceTextureHaveAlpha())
                throw new InvalidDataException("Refusing to configure a non-canopy, special-purpose or alpha-less base atlas: " + path);
            if (!atlases.TryGetValue(path, out var image)) atlases.Add(path, image = new Atlas(path, cutoff));
            if (image.cutoff != cutoff) throw new InvalidDataException("A shared canopy atlas cannot preserve coverage at two cutoffs: " + path);

            var triangles = new HashSet<(Vector2, Vector2, Vector2)>();
            using (var read = MeshUtility.AcquireReadOnlyMeshData(source))
            {
                var data = read[0];
                using var uv = new NativeArray<Vector2>(data.vertexCount, Allocator.Temp);
                using var indices = new NativeArray<int>(checked((int)source.GetIndexCount(subMesh)), Allocator.Temp);
                data.GetUVs(0, uv); data.GetIndices(indices, subMesh);
                for (int i = 0; i < indices.Length; i += 3)
                    triangles.Add((uv[indices[i]], uv[indices[i + 1]], uv[indices[i + 2]]));
            }
            var s = Measure(image.width, image.height, image.below, triangles);
            // Below 2% cutout in the middle of occupied rows is a solid spray, even on a mostly empty atlas.
            bool erode = spruce && s.innerClipped < .02 * s.inner;
            Debug.Log($"Birchfold canopy {source.name}[{subMesh}] {path} cutoff={cutoff:F2}: below cutoff (LOD0 source texel centers) " +
                $"atlas {image.clipped}/{image.below.Length} ({(double)image.clipped / image.below.Length:P2}), " +
                $"UV footprint {s.clipped}/{s.total} ({(double)s.clipped / s.total:P2}), " +
                $"inner {s.innerClipped}/{s.inner} ({(double)s.innerClipped / s.inner:P2}); needle erosion={erode}.");
            bool PreservesCoverage(TextureImporter importer) => importer && importer.mipmapEnabled && importer.mipMapsPreserveCoverage &&
                Mathf.Approximately(importer.alphaTestReferenceValue, cutoff) && importer.alphaIsTransparency && importer.alphaSource == TextureImporterAlphaSource.FromInput;
            if (!PreservesCoverage(imp))
            {
                imp.mipmapEnabled = true;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = true;
                imp.mipMapsPreserveCoverage = true;
                imp.alphaTestReferenceValue = cutoff;
                imp.SaveAndReimport();
                if (!PreservesCoverage(AssetImporter.GetAtPath(path) as TextureImporter))
                    throw new InvalidDataException("Canopy coverage settings did not survive reimport: " + path);
            }
            return erode;
        }

        internal static (int clipped, int total, int innerClipped, int inner) Measure(int w, int h, bool[] below,
            HashSet<(Vector2, Vector2, Vector2)> triangles)
        {
            var covered = new bool[below.Length];
            var size = new Vector2(w, h);
            bool InAtlas(Vector2 p) => p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1;
            double Edge(Vector2 a, Vector2 b, double x, double y) => ((double)b.x - a.x) * (y - a.y) - ((double)b.y - a.y) * (x - a.x);
            foreach (var (u, v, t) in triangles)
            {
                if (!InAtlas(u) || !InAtlas(v) || !InAtlas(t)) throw new InvalidDataException("Expected untiled canopy UV0 within the base atlas.");
                var a = Vector2.Scale(u, size); var b = Vector2.Scale(v, size); var c = Vector2.Scale(t, size);
                double area = Edge(a, b, c.x, c.y);
                if (area == 0) continue;
                if (area < 0) (b, c) = (c, b);
                int left = Mathf.CeilToInt(Mathf.Min(a.x, b.x, c.x) - .5f), right = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) - .5f);
                int bottom = Mathf.CeilToInt(Mathf.Min(a.y, b.y, c.y) - .5f), top = Mathf.FloorToInt(Mathf.Max(a.y, b.y, c.y) - .5f);
                for (int y = bottom; y <= top; ++y)
                    for (int x = left; x <= right; ++x)
                        if (Edge(a, b, x + .5, y + .5) >= 0 && Edge(b, c, x + .5, y + .5) >= 0 && Edge(c, a, x + .5, y + .5) >= 0)
                            covered[y * w + x] = true;
            }

            int total = 0, clipped = 0, inner = 0, innerClipped = 0;
            for (int y = 0; y < h; ++y)
            {
                int row = y * w, first = w, last = -1;
                for (int x = 0; x < w; ++x)
                {
                    if (!covered[row + x]) continue;
                    ++total;
                    if (below[row + x]) { ++clipped; continue; }
                    if (first == w) first = x;
                    last = x;
                }
                if (last < 0) continue;
                // Discard the outer fifth at either end of the visible span: silhouette alone is not needle detail.
                int trim = (last - first + 1) / 5;
                for (int x = first + trim; x <= last - trim; ++x)
                {
                    if (!covered[row + x]) continue;
                    ++inner;
                    if (below[row + x]) ++innerClipped;
                }
            }
            if (inner == 0) throw new InvalidDataException("No visible canopy texels in the LOD0 UV footprint.");
            return (clipped, total, innerClipped, inner);
        }
    }
}
