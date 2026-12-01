using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Birchfold
{
    internal static class BirchfoldGroundcoverMesh
    {
        internal static Vector3[] Smooth(Vector3[] positions, Vector3[] normals, Matrix4x4 meshToRoot, Bounds nearEnvelope, bool pebbles)
        {
            // Each stone keeps its own rounded surface. A tuft (including its LOD) shares one shallow upward dome.
            var summed = new Dictionary<Vector3,Vector3>();
            if (pebbles) for (int i=0; i<positions.Length; i++) {
                summed.TryGetValue(positions[i], out var sum); summed[positions[i]] = sum + normals[i];
            }
            var center = nearEnvelope.center;
            float radius = Mathf.Max(.001f, nearEnvelope.extents.x, nearEnvelope.extents.z);
            // M-transpose converts the dome normal back to mesh space even under a nonuniform FBX transform.
            var east = .45f * (Vector3)meshToRoot.GetRow(0); var up = radius * (Vector3)meshToRoot.GetRow(1); var north = .45f * (Vector3)meshToRoot.GetRow(2);
            for (int i=0; i<positions.Length; i++) {
                var delta = meshToRoot.MultiplyPoint3x4(positions[i]) - center;
                var n = pebbles ? summed[positions[i]] : east*delta.x + up + north*delta.z;
                if (!(n.sqrMagnitude > 1e-10f) || !float.IsFinite(n.sqrMagnitude)) throw new InvalidDataException("Invalid groundcover shading normal");
                normals[i] = n.normalized;
            }
            return normals;
        }

        static Vector3[] FromSource(Mesh.MeshData data, Matrix4x4 meshToRoot, Bounds envelope, bool pebbles)
        {
            using var positions = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            using var normals = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            data.GetVertices(positions); data.GetNormals(normals);
            return Smooth(positions.ToArray(),normals.ToArray(),meshToRoot,envelope,pebbles);
        }

        internal static bool NormalsMatch(Mesh source, Mesh baked, Matrix4x4 toRoot, Bounds envelope, bool pebbles)
        {
            using var read = MeshUtility.AcquireReadOnlyMeshData(source);
            var expected = FromSource(read[0],toRoot,envelope,pebbles); var actual = baked.normals;
            if (actual.Length != expected.Length) return false;
            for (int i=0; i<actual.Length; i++) if (!((actual[i]-expected[i]).sqrMagnitude < 1e-8f)) return false;
            return true;
        }

        internal static Mesh Build(Mesh source, Matrix4x4 meshToRoot, Bounds nearEnvelope, bool pebbles)
        {
            using var read = MeshUtility.AcquireReadOnlyMeshData(source); // FBXs do not need Read/Write enabled at runtime.
            var data = read[0];
            var mesh = new Mesh();
            try {
                mesh.SetVertexBufferParams(data.vertexCount, source.GetVertexAttributes());
                for (int i=0; i<data.vertexBufferCount; i++) {
                    var stream = data.GetVertexData<byte>(i); mesh.SetVertexBufferData(stream,0,0,stream.Length,i);
                }
                void CopyIndices<T>() where T:struct {
                    var indices = data.GetIndexData<T>(); mesh.SetIndexBufferParams(indices.Length, data.indexFormat);
                    mesh.SetIndexBufferData(indices,0,0,indices.Length);
                }
                if (data.indexFormat == IndexFormat.UInt16) CopyIndices<ushort>(); else CopyIndices<uint>();
                mesh.subMeshCount = data.subMeshCount;
                for (int s=0; s<data.subMeshCount; s++) mesh.SetSubMesh(s,data.GetSubMesh(s),MeshUpdateFlags.DontRecalculateBounds);
                mesh.normals = FromSource(data,meshToRoot,nearEnvelope,pebbles);
                mesh.RecalculateTangents(); mesh.bounds = source.bounds;
                return mesh;
            } catch { Object.DestroyImmediate(mesh); throw; }
        }
    }
}
