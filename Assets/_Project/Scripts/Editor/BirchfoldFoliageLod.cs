using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Birchfold
{
    internal static class BirchfoldFoliageLod
    {
        // Wide shots keep the actual placement and material of every tuft without submitting 235M triangles.
        internal static Mesh Build(GameObject prefab, string directory)
        {
            var filters = prefab.GetComponentsInChildren<MeshFilter>();
            if (filters.Length != 1 || !filters[0].sharedMesh || filters[0].sharedMesh.subMeshCount != 1) throw new InvalidDataException("Expected a single groundcover atlas: " + prefab.name);
            const string owner = "BirchfoldGeneratedGN";
            string name = prefab.name + "_Distant", path = directory + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (File.Exists(path) && (!existing || Array.IndexOf(AssetDatabase.GetLabels(existing), owner) < 0)) throw new IOException("Refusing to overwrite unrelated LOD asset: " + path);
            var source = filters[0].sharedMesh;
            var meshToRoot = prefab.transform.worldToLocalMatrix * filters[0].transform.localToWorldMatrix;
            var rootToMesh = meshToRoot.inverse;
            var b = BirchfoldFoliageRenderer.TransformBounds(meshToRoot, source.bounds);
            using var read = MeshUtility.AcquireReadOnlyMeshData(source);
            var data = read[0];
            using var sourceUV = new NativeArray<Vector2>(data.vertexCount, Allocator.Temp);
            using var sourceIndices = new NativeArray<int>((int)source.GetIndexCount(0), Allocator.Temp);
            data.GetUVs(0, sourceUV); data.GetIndices(sourceIndices, 0);
            bool fern = prefab.name == "Asset_Fern_Cluster";
            const int blades = 5;
            var vertices = new Vector3[blades * (fern ? 6 : 3)]; var uv = new Vector2[vertices.Length]; var indices = new int[vertices.Length];
            Vector3 root = new Vector3(b.center.x, b.min.y, b.center.z);
            int next = 0;
            for (int i = 0; i < blades; i++)
            {
                float a = i * 2.399963f;
                var radial = new Vector3(Mathf.Cos(a) * b.extents.x, 0, Mathf.Sin(a) * b.extents.z);
                var across = new Vector3(-Mathf.Sin(a) * b.extents.x, 0, Mathf.Cos(a) * b.extents.z) * (fern ? .21f : .075f);
                var start = root + radial * (fern ? .06f : .28f);
                var middle = root + radial * .58f + Vector3.up * (b.size.y * (fern ? .78f : .34f));
                var tip = root + radial * .92f + Vector3.up * (b.size.y * (.63f + .2f * (i % 2)));
                int face = 3 * (i * (sourceIndices.Length / 3) / blades);
                void Triangle(Vector3 p, Vector3 q, Vector3 r)
                {
                    for (int j = 0; j < 3; j++, next++)
                    {
                        vertices[next] = rootToMesh.MultiplyPoint3x4(j == 0 ? p : j == 1 ? q : r);
                        uv[next] = sourceUV[sourceIndices[face + j]]; indices[next] = next;
                    }
                }
                if (fern) { Triangle(start, middle + across, middle - across); Triangle(middle - across, middle + across, tip); }
                else Triangle(start - across, start + across, tip);
            }
            // Reusing real UV islands avoids sampling the mostly black unused atlas background.
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = indices };
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            if (!existing) { AssetDatabase.CreateAsset(mesh, path); AssetDatabase.SetLabels(mesh, new[] { owner }); return mesh; }
            EditorUtility.CopySerialized(mesh, existing); EditorUtility.SetDirty(existing); UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }
    }
}
