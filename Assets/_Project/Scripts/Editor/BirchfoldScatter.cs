using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace Birchfold
{
    internal static class BirchfoldScatter
    {
        const string DirectoryName = "Assets/_Project/Data";
        const string Binary = DirectoryName + "/Birchfold_GN.bytes";

        sealed class Export { public Header header { get; set; } public Group[] groups { get; set; } }
        sealed class Header { public int version { get; set; } public int count { get; set; } public int group_count { get; set; } public string[] columns { get; set; } }
        sealed class Group { public string asset { get; set; } public int count { get; set; } public float[][] instances { get; set; } }

        static bool IsLandmark(string id) => id.StartsWith("Asset_Birch_", StringComparison.Ordinal) || id.StartsWith("Asset_Spruce_", StringComparison.Ordinal) || id.StartsWith("Asset_Wet_Boulder_", StringComparison.Ordinal);

        internal static void Build(Transform foliageParent, Dictionary<string,GameObject> prefabs)
        {
            if (foliageParent.Find("Trees_Rocks") || foliageParent.Find("Groundcover_GPU")) throw new InvalidOperationException("Scatter requires a fresh generated foliage root");
            using var input = File.OpenText(BirchfoldWorldImporter.Art + "/data/unity_scatter_instances.json");
            using var json = new JsonTextReader(input);
            var doc = JsonSerializer.CreateDefault().Deserialize<Export>(json);
            if (doc?.header?.version != 1 || doc.groups == null || doc.header.group_count != doc.groups.Length || doc.header.columns == null || string.Join(",", doc.header.columns) != "x,y,z,rx,ry,rz,sx,sy,sz")
                throw new InvalidDataException("Unknown GN scatter format");
            var ids = new HashSet<string>(); int total = 0;
            foreach (var g in doc.groups)
            {
                if (g == null || string.IsNullOrEmpty(g.asset) || !ids.Add(g.asset) || !prefabs.TryGetValue(g.asset, out var prefab) || !prefab || g.count <= 0 || g.instances?.Length != g.count)
                    throw new InvalidDataException("Missing prefab, duplicate or incomplete GN group: " + g?.asset);
                foreach (var r in g.instances)
                {
                    if (r?.Length != 9 || r[6] == 0 || r[7] == 0 || r[8] == 0) throw new InvalidDataException("Malformed GN TRS: " + g.asset);
                    foreach (float v in r) if (float.IsNaN(v) || float.IsInfinity(v)) throw new InvalidDataException("Non-finite GN TRS: " + g.asset);
                }
                total = checked(total + g.count);
            }
            if (total != doc.header.count) throw new InvalidDataException("GN header count differs from actual records");

            if (File.Exists(Binary))
            {
                using var previous = new BinaryReader(File.OpenRead(Binary));
                if (previous.BaseStream.Length < 8 || previous.ReadInt32() != BirchfoldFoliageRenderer.BinaryVersion) throw new IOException("Refusing to overwrite unrelated binary: " + Binary);
            }
            if (!AssetDatabase.IsValidFolder(DirectoryName)) AssetDatabase.CreateFolder("Assets/_Project", "Data");
            var gpu = doc.groups.Where(g => !IsLandmark(g.asset)).ToArray();
            var sources = gpu.Select(g => prefabs[g.asset]).ToArray();
            var lods = new Mesh[gpu.Length];
            for (int i = 0; i < gpu.Length; i++)
                if (BirchfoldFoliageRenderer.IsGrassFern(gpu[i].asset)) lods[i] = BirchfoldFoliageLod.Build(sources[i], DirectoryName);

            string tmp = Path.Combine("Library", "BirchfoldGN-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var w = new BinaryWriter(File.Create(tmp)))
                {
                    w.Write(BirchfoldFoliageRenderer.BinaryVersion); w.Write(gpu.Length);
                    foreach (var g in gpu)
                    {
                        var cells = g.instances.GroupBy(r => BirchfoldFoliageRenderer.CellAt(r[0], r[1])).ToArray();
                        w.Write(g.asset); w.Write(cells.Length);
                        var random = new System.Random(1729);
                        foreach (var cell in cells)
                        {
                            // Blender orders points spatially; shuffle once so a density LOD prefix covers the whole cell.
                            var rows = cell.ToArray(); w.Write(rows.Length);
                            for (int i = rows.Length - 1; i >= 1; --i) { int j = random.Next(i + 1); (rows[i], rows[j]) = (rows[j], rows[i]); }
                            foreach (var row in rows) foreach (float v in row) w.Write(v);
                        }
                    }
                }
                if (File.Exists(Binary)) File.Replace(tmp, Binary, null); else File.Move(tmp, Binary);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
            AssetDatabase.ImportAsset(Binary, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var trees = BirchfoldWorldImporter.Group("Trees_Rocks", foliageParent);
            foreach (var g in doc.groups.Where(g => IsLandmark(g.asset)))
                foreach (var r in g.instances)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[g.asset], trees);
                    instance.transform.SetLocalPositionAndRotation(BirchfoldSpace.BlenderToUnityPos(r[0], r[1], r[2]), BirchfoldSpace.Rotation(r[3], r[4], r[5]));
                    instance.transform.localScale = BirchfoldSpace.BlenderToUnityPos(r[6], r[7], r[8]);
                }
            var renderer = BirchfoldWorldImporter.Group("Groundcover_GPU", foliageParent).gameObject.AddComponent<BirchfoldFoliageRenderer>();
            renderer.Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(Binary), sources, lods);
            foreach (var g in gpu) if (renderer.CountFor(g.asset) != g.count) throw new InvalidDataException("GN binary round trip: " + g.asset);
            if (renderer.InstanceCount + trees.childCount != total) throw new InvalidDataException("GN instance inventory mismatch");
            Debug.Log($"GN: {doc.groups.Length} prototypes, {trees.childCount} tree/boulder prefab roots, {renderer.InstanceCount} GPU instances, {renderer.GrassFernCount} grass+fern");
        }
    }
}
