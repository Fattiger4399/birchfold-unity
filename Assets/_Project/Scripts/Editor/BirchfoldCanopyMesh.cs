using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
#endif

namespace Birchfold
{
    internal static class BirchfoldCanopyMesh
    {
        // Multi-renderer donors share one crown in root space; a branch card is not a separate tree.
        internal static Mesh Build(Mesh source, Matrix4x4 meshToRoot, bool[] leafSlots, Bounds? crownBounds = null)
        {
            if (!source || leafSlots == null || leafSlots.Length != source.subMeshCount)
                throw new ArgumentException("Expected one canopy flag per source submesh.");
            string path = AssetDatabase.GetAssetPath(source);
            if (!string.IsNullOrEmpty(path) && !(AssetImporter.GetAtPath(path) is ModelImporter) && (!crownBounds.HasValue || path.StartsWith(BirchfoldWorldImporter.Art+"/Generated/",StringComparison.Ordinal) || path.StartsWith(BirchfoldWorldImporter.Art+"/SmoothedMeshes/",StringComparison.Ordinal)))
                throw new InvalidDataException("Expected an original model mesh, not a derived mesh: " + path);
            if (source.blendShapeCount != 0 || source.HasVertexAttribute(VertexAttribute.BlendWeight))
                throw new InvalidDataException("Expected a static tree mesh: " + source.name);
            float determinant = meshToRoot.determinant;
            if (determinant == 0 || !float.IsFinite(determinant))
                throw new InvalidDataException("Cannot transform canopy normals through a singular matrix.");
            var rootToMesh = meshToRoot.inverse;

            using var read = MeshUtility.AcquireReadOnlyMeshData(source);
            var data = read[0];
            const VertexAttribute normal = VertexAttribute.Normal, color = VertexAttribute.Color;
            bool hasColor = data.HasVertexAttribute(color);
            var colorFormat = hasColor ? data.GetVertexAttributeFormat(color) : VertexAttributeFormat.UNorm8;
            if (!data.HasVertexAttribute(normal) || data.GetVertexAttributeFormat(normal) != VertexAttributeFormat.Float32 ||
                data.GetVertexAttributeDimension(normal) < 3 || (hasColor && colorFormat != VertexAttributeFormat.UNorm8 && colorFormat != VertexAttributeFormat.Float32))
                throw new InvalidDataException("Expected FBX Float32 normals and byte/float colors: " + source.name);

            int count = data.vertexCount, outputCount = count;
            using var local = new NativeArray<Vector3>(count, Allocator.Temp);
            using var normals = new NativeArray<Vector3>(count, Allocator.Temp);
            data.GetVertices(local); data.GetNormals(normals);
            var positions = new Vector3[count];
            for (int i = 0; i < count; i++) positions[i] = meshToRoot.MultiplyPoint3x4(local[i]);
            var indices = new int[leafSlots.Length][];
            var usage = new byte[count]; // 1 = rigid, 2 = leaf, 3 = shared
            var leafIndex = new int[count];
            Vector3 moment = Vector3.zero;
            float area = 0, low = float.PositiveInfinity, high = float.NegativeInfinity;
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                float twiceArea = Vector3.Cross(b - a, c - a).magnitude;
                area += twiceArea; moment += (a + b + c) * (twiceArea / 3f);
            }
            for (int s = 0; s < indices.Length; s++)
            {
                var sub = data.GetSubMesh(s);
                using var raw = new NativeArray<int>(sub.indexCount, Allocator.Temp);
                data.GetIndices(raw, s, true); // absolute vertex IDs, including the FBX baseVertex
                var ids = indices[s] = raw.ToArray();
                foreach (int i in ids) usage[i] |= (byte)(leafSlots[s] ? 2 : 1);
                if (!leafSlots[s]) continue;
                int stride = sub.topology == MeshTopology.Quads ? 4 : 3;
                if (sub.topology != MeshTopology.Triangles && sub.topology != MeshTopology.Quads)
                    throw new InvalidDataException("A canopy slot must contain faces: " + source.name);
                for (int j = 0; j < ids.Length; j += stride)
                {
                    Face(positions[ids[j]], positions[ids[j + 1]], positions[ids[j + 2]]);
                    if (stride == 4) Face(positions[ids[j]], positions[ids[j + 2]], positions[ids[j + 3]]);
                }
            }
            if (!(area > 0) || !float.IsFinite(area)) throw new InvalidDataException("Empty or invalid canopy surface: " + source.name);
            for (int i = 0; i < count; i++)
            {
                if (usage[i] < 2) continue;
                leafIndex[i] = usage[i] == 3 ? outputCount++ : i;
                low = Mathf.Min(low, positions[i].y); high = Mathf.Max(high, positions[i].y);
            }
            Vector3 origin = moment / area - Vector3.up * (.15f * (high - low));
            float Radius(Vector3 p) => new Vector2(p.x - origin.x, p.z - origin.z).magnitude;
            float maxRadius = 0, minWeight = float.PositiveInfinity, maxWeight = float.NegativeInfinity;
            if(crownBounds is Bounds crown){
                low=crown.min.y; high=crown.max.y; origin=crown.center-Vector3.up*(.15f*crown.size.y);
                maxRadius=Mathf.Max(crown.extents.x,crown.extents.z);
                if(!(high>low && maxRadius>0))throw new InvalidDataException("Invalid shared crown bounds: "+source.name);
            } else for (int i = 0; i < count; i++) if (usage[i] >= 2) maxRadius = Mathf.Max(maxRadius, Radius(positions[i]));
            var weights = new float[count];
            var baked = new Vector3[count];
            var toRootNormal = rootToMesh.transpose;
            var toMeshNormal = meshToRoot.transpose;
            for (int i = 0; i < count; i++)
            {
                if (usage[i] < 2) continue;
                Vector3 p = positions[i], outward = (p - origin).normalized;
                Vector3 n = toRootNormal.MultiplyVector(normals[i]).normalized;
                if (n == Vector3.zero) throw new InvalidDataException("Missing leaf normal: " + source.name);
                baked[i] = outward == Vector3.zero ? normals[i] : toMeshNormal.MultiplyVector(Vector3.Slerp(n, outward, .45f)).normalized;
                float w = .65f * Mathf.InverseLerp(low, high, p.y) + .35f * Mathf.InverseLerp(0, maxRadius, Radius(p));
                weights[i] = w; minWeight = Mathf.Min(minWeight, w); maxWeight = Mathf.Max(maxWeight, w);
            }
            if(!crownBounds.HasValue)for (int i = 0; i < count; i++) if (usage[i] >= 2) weights[i] = Mathf.InverseLerp(minWeight, maxWeight, weights[i]);

            var mesh = new Mesh { name = source.name + " Canopy" };
            try
            {
                mesh.SetVertexBufferParams(outputCount, source.GetVertexAttributes());
                int ns = data.GetVertexAttributeStream(normal), no = data.GetVertexAttributeOffset(normal);
                int cs = hasColor ? data.GetVertexAttributeStream(color) : -1, co = hasColor ? data.GetVertexAttributeOffset(color) : 0;
                for (int s = 0; s < data.vertexBufferCount; s++)
                {
                    int stride = data.GetVertexBufferStride(s);
                    var src = data.GetVertexData<byte>(s);
                    using var dst = new NativeArray<byte>(outputCount * stride, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                    NativeArray<byte>.Copy(src, dst, count * stride);
                    for (int i = 0; i < count; i++)
                    {
                        if (usage[i] < 2) continue;
                        int at = leafIndex[i] * stride;
                        if (usage[i] == 3) NativeArray<byte>.Copy(src, i * stride, dst, at, stride);
                        if (s == ns) dst.ReinterpretStore(at + no, baked[i]);
                        if (s == cs)
                        {
                            if (colorFormat == VertexAttributeFormat.Float32) dst.ReinterpretStore(at + co, weights[i]);
                            else dst.ReinterpretStore(at + co, (byte)Mathf.RoundToInt(255f * weights[i]));
                        }
                    }
                    mesh.SetVertexBufferData(dst, 0, 0, dst.Length, s);
                }
                if (!hasColor)
                {
                    var colors = new Color32[outputCount];
                    Array.Fill(colors, new Color32(255, 255, 255, 255));
                    for (int i = 0; i < count; i++) if (usage[i] >= 2) colors[leafIndex[i]].r = (byte)Mathf.RoundToInt(255f * weights[i]);
                    mesh.colors32 = colors;
                }
                mesh.indexFormat = outputCount > ushort.MaxValue ? IndexFormat.UInt32 : data.indexFormat;
                mesh.subMeshCount = indices.Length;
                // .020 prefab metres covers the .011 m world-space wind at all surveyed scales (minimum .64).
                var pad = .020f * new Vector3(((Vector3)rootToMesh.GetRow(0)).magnitude, ((Vector3)rootToMesh.GetRow(1)).magnitude, ((Vector3)rootToMesh.GetRow(2)).magnitude);
                var bounds = source.bounds;
                for (int s = 0; s < indices.Length; s++)
                {
                    var ids = indices[s];
                    if (leafSlots[s]) for (int j = 0; j < ids.Length; j++) ids[j] = leafIndex[ids[j]];
                    var sub = data.GetSubMesh(s);
                    mesh.SetIndices(ids, sub.topology, s);
                    var target = mesh.GetSubMesh(s);
                    var b = sub.bounds;
                    if (leafSlots[s] && ids.Length != 0) { b.Expand(2f * pad); bounds.Encapsulate(b); }
                    target.bounds = b;
                    mesh.SetSubMesh(s, target, MeshUpdateFlags.DontRecalculateBounds);
                }
                mesh.bounds = bounds;
                return mesh;
            }
            catch { UnityEngine.Object.DestroyImmediate(mesh); throw; }
        }
    }

#if UNITY_INCLUDE_TESTS
    internal sealed class BirchfoldCanopyMeshTests
    {
        [Test]
        public void SharedLeafKeepsRigidSideAndUsesTheRootSpaceSurfaceNormal()
        {
            var p = new[] { Vector3.zero, Vector3.right, Vector3.forward, new Vector3(1, 2, .5f) };
            var n = new Vector3(.3f, .2f, .7f).normalized;
            var rgba = new Color32(97, 83, 21, 154);
            var uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            var tangent = new Vector4(.5f, -.75f, .25f, -1);
            var src = new Mesh { vertices = p, normals = new[] { n, n, n, n }, colors32 = new[] { rgba, rgba, rgba, rgba },
                uv = uv, uv2 = uv, tangents = new[] { tangent, tangent, tangent, tangent }, subMeshCount = 2 };
            Mesh dst = null;
            try
            {
                src.SetIndices(new[] { 0, 1 }, MeshTopology.Lines, 0);
                src.SetIndices(new[] { 0, 1, 2 }, MeshTopology.Triangles, 1, true, 1); // shared vertex 1
                var trs = Matrix4x4.TRS(new Vector3(9, 4, -2), Quaternion.Euler(23, 37, -11), new Vector3(.7f, 2, 1.3f));
                Vector3 a = trs.MultiplyPoint3x4(p[1]), b = trs.MultiplyPoint3x4(p[2]), c = trs.MultiplyPoint3x4(p[3]);
                Vector3 origin = (a + b + c) / 3f - .15f * (Mathf.Max(a.y, b.y, c.y) - Mathf.Min(a.y, b.y, c.y)) * Vector3.up;
                var toRootNormal = trs.inverse.transpose;
                dst = BirchfoldCanopyMesh.Build(src, trs, new[] { false, true });
                Assert.AreEqual(5, dst.vertexCount);
                Assert.AreEqual(MeshTopology.Lines, dst.GetTopology(0));
                CollectionAssert.AreEqual(new[] { 0, 1 }, dst.GetIndices(0));
                CollectionAssert.AreEqual(new[] { 4, 2, 3 }, dst.GetIndices(1));
                CollectionAssert.AreEqual(new[] { 1, 2, 3 }, src.GetIndices(1));
                Assert.AreEqual(4, src.vertexCount); Assert.AreEqual(n, src.normals[2]); Assert.AreEqual(rgba, src.colors32[2]);
                Assert.AreEqual(p[1], dst.vertices[4]); Assert.AreEqual(uv[1], dst.uv[4]);
                Assert.AreEqual(uv[1], dst.uv2[4]); Assert.AreEqual(tangent, dst.tangents[4]);
                Assert.AreEqual(n, dst.normals[1]);
                Assert.AreEqual(rgba, dst.colors32[1]);
                var colors = dst.colors32;
                Assert.AreEqual(0, Mathf.Min(colors[4].r, colors[2].r, colors[3].r));
                Assert.AreEqual(255, Mathf.Max(colors[4].r, colors[2].r, colors[3].r));
                foreach (int i in dst.GetIndices(1))
                {
                    Vector3 outward = (trs.MultiplyPoint3x4(dst.vertices[i]) - origin).normalized;
                    Vector3 expected = Vector3.Slerp(toRootNormal.MultiplyVector(n).normalized, outward, .45f);
                    Assert.Less((expected - toRootNormal.MultiplyVector(dst.normals[i]).normalized).magnitude, .00001f);
                    Assert.AreEqual(rgba.g, colors[i].g); Assert.AreEqual(rgba.b, colors[i].b); Assert.AreEqual(rgba.a, colors[i].a);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(dst); UnityEngine.Object.DestroyImmediate(src); }
        }
    }
#endif
}
