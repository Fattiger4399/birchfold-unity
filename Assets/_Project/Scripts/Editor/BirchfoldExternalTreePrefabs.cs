using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldExternalTreePrefabs
    {
        internal static readonly string[] Sources = {
            BirchfoldLibraryPaths.ArtRoot + "/" + BirchfoldLibraryPaths.Conifers,
            BirchfoldLibraryPaths.ArtRoot + "/" + BirchfoldLibraryPaths.Broadleaves
        };
        const string Owner = "BirchfoldExternalTreeVisual";
        internal static bool IsVisualPath(string path, string root) =>
            path.StartsWith(root + "/" + BirchfoldLibraryPaths.Conifers + "/visuals/", StringComparison.Ordinal) ||
            path.StartsWith(root + "/" + BirchfoldLibraryPaths.Broadleaves + "/visuals/", StringComparison.Ordinal);
        const string Version = "ExternalTreeVisual1:";
        static readonly Regex LodName = new Regex(@"lod[\s_.-]*(\d+)(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        internal static void Require(bool ok, string message) { if (!ok) throw new InvalidDataException("External tree: " + message); }

        internal static T Owned<T>(string path) where T : Object
        {
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            Require(main ? main is T && AssetDatabase.GetLabels(main).Contains(Owner) : !File.Exists(path) && !File.Exists(path + ".meta") && !Directory.Exists(path),
                "refusing to overwrite unowned or unimported asset: " + path);
            return main as T;
        }

        internal static void Claim(Object asset) => AssetDatabase.SetLabels(asset, AssetDatabase.GetLabels(asset).Append(Owner).Distinct().ToArray());

        internal static T Store<T>(T fresh, string path) where T : Object
        {
            try
            {
                var old = Owned<T>(path);
                fresh.name = Path.GetFileNameWithoutExtension(path);
                if (old) { EditorUtility.CopySerializedIfDifferent(fresh, old); AssetDatabase.SaveAssetIfDirty(old); return old; }
                AssetDatabase.CreateAsset(fresh, path); Claim(fresh); AssetDatabase.SaveAssetIfDirty(fresh); return fresh;
            }
            finally { if (!EditorUtility.IsPersistent(fresh)) Object.DestroyImmediate(fresh); }
        }

        internal static void Stamp(string path, string value)
        {
            var importer = AssetImporter.GetAtPath(path); importer.userData = value; AssetDatabase.WriteImportSettingsIfDirty(path);
        }

        static string ChildKey(Transform t, Transform sourceRoot) => t == sourceRoot ? "0" : ChildKey(t.parent, sourceRoot) + "_" + t.GetSiblingIndex();
        static Mesh MeshOf(MeshRenderer r)
        {
            var filter = r.GetComponent<MeshFilter>();
            Require(filter && filter.sharedMesh && filter.sharedMesh.subMeshCount == r.sharedMaterials.Length,
                "provide a static MeshFilter and one named material per submesh: " + r.name);
            return filter.sharedMesh;
        }

        static int Triangles(Mesh mesh)
        {
            int n = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var topology = mesh.GetTopology(s); int count = checked((int)mesh.GetIndexCount(s));
                Require(topology == MeshTopology.Triangles || topology == MeshTopology.Quads, "expected triangle or quad mesh: " + mesh.name);
                n = checked(n + (topology == MeshTopology.Quads ? count / 4 * 2 : count / 3));
            }
            return n;
        }

        static bool Active(Transform t, Transform root) => t && t.gameObject.activeSelf && (t == root || Active(t.parent, root));

        static List<MeshRenderer[]> Levels(GameObject src)
        {
            var rs = src.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && Active(r.transform, src.transform)).ToArray();
            Require(rs.Length > 0, "no active static MeshRenderer; convert SpeedTree/skinned or billboard-only donors to FBX/OBJ first: " + src.name);
            var groups = src.GetComponentsInChildren<LODGroup>(true).Where(g => g.enabled && Active(g.transform, src.transform))
                .Select(g => g.GetLODs().Select(l => l.renderers.OfType<MeshRenderer>().Intersect(rs).ToArray()).Where(a => a.Length > 0).ToArray())
                .Where(g => g.Length > 0).ToArray();
            var explicitMembers = groups.SelectMany(g => g.SelectMany(a => a)).ToHashSet();
            int Named(MeshRenderer r)
            {
                for (var t = r.transform; t; t = t == src.transform ? null : t.parent)
                {
                    var m = LodName.Match(t.name);
                    if (m.Success) { Require(int.TryParse(m.Groups[1].Value, out int index) && index < 32, "invalid LOD index: " + t.name); return index; }
                }
                return -1;
            }
            var named = rs.Where(r => !explicitMembers.Contains(r)).ToDictionary(r => r, Named);
            var indices = named.Values.Where(i => i >= 0).Concat(groups.SelectMany(g => Enumerable.Range(0, g.Length))).Distinct().OrderBy(i => i).ToList();
            if (indices.Count == 0) indices.Add(0);
            return indices.Select(i => groups.SelectMany(g => g[Math.Min(i, g.Length - 1)]).Concat(named.Where(k => k.Value < 0 || k.Value == i).Select(k => k.Key)).Distinct().ToArray()).ToList();
        }

        static Matrix4x4 ToDonor(Transform t, Transform root) => (t == root ? Matrix4x4.identity : ToDonor(t.parent, root)) * Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);

        // Use real participating vertices: transforming a rotated mesh's AABB can sink a tree well below its actual base.
        static Bounds Measure(MeshRenderer[] rs, Transform root, BirchfoldExternalTreeMaterials maps, bool? leaves, Matrix4x4 normalize, out float bottomWood, float ceiling = float.PositiveInfinity)
        {
            var b = new Bounds(); bool any = false; bottomWood = float.PositiveInfinity;
            foreach (var r in rs)
            {
                var mesh = MeshOf(r); var toRoot = normalize * ToDonor(r.transform, root);
                using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
                data[0].GetVertices(vertices); var slots = r.sharedMaterials;
                for (int s = 0; s < slots.Length; s++)
                {
                    bool leaf = maps.IsLeaf(slots[s], r); if (leaves.HasValue && leaf != leaves.Value) continue;
                    using var ids = new NativeArray<int>(checked((int)mesh.GetIndexCount(s)), Allocator.Temp);
                    data[0].GetIndices(ids, s, true);
                    foreach (var id in ids)
                    {
                        var p = toRoot.MultiplyPoint3x4(vertices[id]);
                        if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z)) throw new InvalidDataException("Non-finite geometry: " + r.name);
                        if (p.y > ceiling) continue;
                        if (!leaf && p.y < bottomWood) bottomWood = p.y;
                        if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                    }
                }
            }
            Require(any, "no " + (leaves == true ? "named canopy" : leaves == false ? "basal bark" : "tree") + " geometry on " + root.name + "; assign separate bark and leaf/needle slots.");
            return b;
        }

        // Thin whole, disconnected foliage cards only. Never punch holes into bark or a continuous canopy surface.
        internal static int[] Thin(int[] ids, int stride, int vertexCount)
        {
            if (ids.Length / stride < 16) return null;
            var parent = Enumerable.Range(0, vertexCount).ToArray();
            int Root(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
            for (int n = 0; n < ids.Length; n += stride)
                for (int j = 1; j < stride; j++) parent[Root(ids[n + j])] = Root(ids[n]);
            var cards = new Dictionary<int, bool>(); var kept = new List<int>();
            for (int n = 0; n < ids.Length; n += stride)
            {
                int key = Root(ids[n]);
                if (!cards.TryGetValue(key, out bool keep)) { keep = cards.Count % 2 == 0; cards.Add(key, keep); }
                if (keep) for (int j = 0; j < stride; j++) kept.Add(ids[n + j]);
            }
            return cards.Count >= 8 && kept.Count <= ids.Length * .8f ? kept.ToArray() : null;
        }

        static Mesh ThinMesh(Mesh mesh, bool[] leaves, string path)
        {
            Mesh reduced = null;
            try
            {
                for (int s = 0; s < leaves.Length; s++) if (leaves[s])
                {
                    var topology = mesh.GetTopology(s);
                    var ids = Thin(mesh.GetIndices(s), topology == MeshTopology.Quads ? 4 : 3, mesh.vertexCount);
                    if (ids == null) continue;
                    if (!reduced) reduced = Object.Instantiate(mesh);
                    reduced.SetIndices(ids, topology, s, false);
                }
                if (!reduced) return mesh;
                var result = Store(reduced, path); reduced = null; return result;
            }
            finally { if (reduced && !EditorUtility.IsPersistent(reduced)) Object.DestroyImmediate(reduced); }
        }

        static string StampFor(string source, BirchfoldExternalTreeMaterials maps, string prefabPath)
        {
            var hash = AssetDatabase.GetAssetDependencyHash(source);
            foreach (var path in maps.Nearby.Concat(new[] { "BirchfoldExternalTreePrefabs", "BirchfoldExternalTreeMaterials", "BirchfoldTreeUpgrader", "BirchfoldCanopyMesh" }
                .Select(n => "Assets/_Project/Scripts/Editor/" + n + ".cs"))) hash.Append(AssetDatabase.GetAssetDependencyHash(path).ToString());
            foreach (var path in AssetDatabase.GetDependencies(prefabPath, true).Where(p => p != prefabPath).OrderBy(p => p, StringComparer.Ordinal))
                hash.Append(AssetDatabase.GetAssetDependencyHash(path).ToString());
            return Version + hash;
        }

        internal static GameObject Build(string sourcePath, string kind, out int lod0Triangles)
        {
            lod0Triangles = 0;
            Require(kind == "Birch" || kind == "Spruce" || kind == "Blighted", "unknown kind: " + kind);
            Require(sourcePath != null && Sources.Any(folder => sourcePath.StartsWith(folder + "/", StringComparison.Ordinal)) && !sourcePath.Split('/').Any(p => p == ".." || p == "." || p == "") &&
                new[] { ".fbx", ".obj", ".prefab" }.Contains(Path.GetExtension(sourcePath), StringComparer.OrdinalIgnoreCase), "expected a donor FBX/OBJ/prefab under a conifer or broadleaf library: " + sourcePath);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath); string guid = AssetDatabase.AssetPathToGUID(sourcePath);
            Require(src && guid.Length == 32 && AssetDatabase.GetAssetPath(src) == sourcePath, "donor not imported: " + sourcePath);
            string category = kind == "Birch" ? BirchfoldLibraryPaths.Broadleaves : BirchfoldLibraryPaths.Conifers;
            string visual = "/" + category + "/visuals/" + guid + "_";
            var dir = BirchfoldLibraryPaths.ArtRoot + visual + kind;
            var prefabDir = BirchfoldLibraryPaths.PrefabRoot + visual + kind;
            var path = prefabDir + "/Visual.prefab";
            string shared = BirchfoldLibraryPaths.ArtRoot + visual + (kind == "Birch" ? "Birch" : "Spruce");
            var old = Owned<GameObject>(path); var maps = new BirchfoldExternalTreeMaterials(sourcePath, dir, shared, kind);
            if (old && AssetImporter.GetAtPath(path).userData == StampFor(sourcePath, maps, path))
            {
                var group = old.GetComponent<LODGroup>(); Require(group && group.lodCount > 0, "invalid generated LOD group: " + path);
                lod0Triangles = group.GetLODs()[0].renderers.Cast<MeshRenderer>().Sum(r => Triangles(MeshOf(r))); return old;
            }
            var levels = Levels(src); lod0Triangles = levels[0].Sum(r => Triangles(MeshOf(r)));
            var bounds = Measure(levels[0], src.transform, maps, null, Matrix4x4.identity, out float bottomWood);
            // An asymmetric crown is not the trunk axis where the scene keeps its original collider.
            var foot = Measure(levels[0], src.transform, maps, false, Matrix4x4.identity, out _, bottomWood + bounds.size.y * .035f).center;
            Require(bounds.size.y > .001f, "zero-height tree; check source up axis: " + sourcePath);
            float target = Mathf.Clamp(bounds.size.y, kind == "Birch" ? 6f : 9f, kind == "Birch" ? 10f : 15f);
            float scale = target / bounds.size.y;
            var offset = new Vector3(-foot.x * scale, -.12f - bounds.min.y * scale, -foot.z * scale);
            var norm = Matrix4x4.TRS(offset, Quaternion.identity, Vector3.one * scale);
            Require(Mathf.Abs(norm.MultiplyPoint3x4(bounds.min).y + .12f) < .001f && Mathf.Abs(bounds.size.y * scale - target) < .001f, "could not normalize height/base: " + sourcePath);
            BirchfoldMaterials.Folder(dir); BirchfoldMaterials.Folder(shared); BirchfoldMaterials.Folder(prefabDir);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Visual"); SceneManager.MoveGameObjectToScene(root, scene);
                var wrapper = new GameObject("Normalize").transform; wrapper.SetParent(root.transform, false); wrapper.localScale = Vector3.one * scale; wrapper.localPosition = offset;
                var lods = new List<LOD>(); bool tryThin = levels.Count == 1 && lod0Triangles >= 6000;
                var thinned = new Dictionary<MeshRenderer, Mesh>();
                for (int level = 0; level < levels.Count; level++)
                {
                    var rs = levels[level]; bool far = level == 1 && tryThin;
                    var crown = Measure(rs, src.transform, maps, true, norm, out _);
                    var parent = new GameObject("LOD" + level).transform; parent.SetParent(wrapper, false);
                    var nodes = new Dictionary<Transform, Transform>();
                    Transform CopyNode(Transform source)
                    {
                        if (nodes.TryGetValue(source, out var copy)) return copy;
                        copy = new GameObject(source.name + "__L" + level + "_" + ChildKey(source, src.transform)).transform;
                        copy.SetParent(source == src.transform ? parent : CopyNode(source.parent), false);
                        copy.localPosition = source.localPosition; copy.localRotation = source.localRotation; copy.localScale = source.localScale;
                        return nodes[source] = copy;
                    }
                    var renderers = new List<Renderer>();
                    foreach (var r in rs)
                    {
                        var node = CopyNode(r.transform); var mesh = MeshOf(r); var sourceSlots = r.sharedMaterials;
                        var leaves = sourceSlots.Select(s => maps.IsLeaf(s, r)).ToArray();
                        string key = shared + "/Canopy_L" + level + "_" + ChildKey(r.transform, src.transform);
                        if (far) mesh = thinned[r];
                        else if (leaves.Any(v => v))
                        {
                            Require(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0), "canopy requires atlas coordinates in UV0: " + r.name);
                            mesh = Store(BirchfoldCanopyMesh.Build(mesh, norm * ToDonor(r.transform, src.transform), leaves, crown), key + ".asset");
                        }
                        if (level == 0 && tryThin) thinned.Add(r, leaves.Any(v => v) ? ThinMesh(mesh, leaves, key + "_Far.asset") : mesh);
                        node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = node.gameObject.AddComponent<MeshRenderer>(); renderer.sharedMaterials = sourceSlots.Select((s, index) => maps.MaterialFor(s, leaves[index])).ToArray();
                        renderer.shadowCastingMode = r.shadowCastingMode; renderer.receiveShadows = r.receiveShadows;
                        renderer.renderingLayerMask = r.renderingLayerMask; renderer.lightProbeUsage = r.lightProbeUsage; renderer.reflectionProbeUsage = r.reflectionProbeUsage;
                        renderers.Add(renderer);
                    }
                    if (level == 0 && tryThin && thinned.Values.Sum(Triangles) <= lod0Triangles * .85f) levels.Add(rs);
                    float cull = levels.Count == 1 ? (lod0Triangles >= 6000 ? .055f : .03f) : .025f;
                    float transition = level == levels.Count - 1 ? cull : Mathf.Lerp(.34f, cull, (float)level / (levels.Count - 1));
                    lods.Add(new LOD(transition, renderers.ToArray()) { fadeTransitionWidth = .18f });
                }
                var lod = root.AddComponent<LODGroup>(); lod.fadeMode = LODFadeMode.CrossFade; lod.animateCrossFading = false;
                lod.SetLODs(lods.ToArray()); lod.RecalculateBounds();
                var result = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok); Require(ok && result, "failed to save " + path);
                if (!old) Claim(result); Stamp(path, StampFor(sourcePath, maps, path));
                Debug.Log($"External tree {kind}: {sourcePath} → {path}; {target:F2} m, LOD triangles {string.Join("/", lods.Select(l => l.renderers.Cast<MeshRenderer>().Sum(r => Triangles(MeshOf(r)))))}; no donor physics/scripts copied.");
                return result;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }

#if UNITY_INCLUDE_TESTS
    internal sealed class BirchfoldExternalTreeTests
    {
        [NUnit.Framework.Test]
        public void ThinKeepsWholeCardsAndLeavesContinuousSurfacesIntact()
        {
            var ids = Enumerable.Range(0, 12).SelectMany(i => new[] { 4*i, 4*i+1, 4*i+2, 4*i, 4*i+2, 4*i+3 }).ToArray();
            var reduced = BirchfoldExternalTreePrefabs.Thin(ids, 3, 48);
            NUnit.Framework.CollectionAssert.AreEqual(ids.Where(v => (v / 4) % 2 == 0), reduced);
            var connected = ids.Select(v => v % 4 == 0 ? 0 : v).ToArray();
            NUnit.Framework.Assert.IsNull(BirchfoldExternalTreePrefabs.Thin(connected, 3, 48));
        }
    }
#endif
}
