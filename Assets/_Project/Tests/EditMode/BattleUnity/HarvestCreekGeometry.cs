using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sin.BattleCore;
using UnityEditor;
using UnityEngine;
using static Sin.BattleUnity.UnitySpatialQuery;

namespace Sin.BattleUnity.Tests
{
    internal static class HarvestCreekGeometry
    {
        internal static void AssertSite(BattleDirector director)
        {
            var state = director.Engine.State;
            var terrain = Terrain.activeTerrain;
            var world = terrain.transform.parent.parent;
            var walls = world.Find("02_Architecture").GetComponentsInChildren<MeshRenderer>();
            var feet = state.Units.Select(u => World(u.Position)).ToArray();
            Assert.That(feet.Length, Is.EqualTo(5));
            Assert.That(walls, Is.Not.Empty);
            foreach (var u in state.Units) {
                var p = World(u.Position);
                Assert.That(Mathf.Abs(p.y - terrain.SampleHeight(p) - terrain.GetPosition().y), Is.LessThan(.35f), u.Id + " 不在土地上");
                Assert.That(director.Spatial.CalculateMovePath(state.Unit("protagonist").Position, u.Position).Complete, Is.True, u.Id + " 不在共同导航区");
                foreach (var wall in walls) {
                    var box = wall.bounds;
                    var level = new Vector3(p.x, box.center.y, p.z);
                    Assert.That(box.SqrDistance(level), Is.GreaterThan((float)(u.Radius * u.Radius)), u.Id + " 在建筑投影下：" + wall.name);
                    for (int yaw = 0; yaw < 360; yaw += 15) {
                        var ray = new Ray(p + Vector3.up * .8f, Quaternion.Euler(-32, yaw, 0) * Vector3.forward);
                        Assert.That(box.IntersectRay(ray), Is.False, $"{u.Id} 镜头方位 {yaw}° 被 {wall.name} 遮挡");
                    }
                }
            }
            var rails = world.GetComponentsInChildren<Transform>()
                .Where(t => t.name.Contains("Wood_Fence")).SelectMany(t => t.GetComponentsInChildren<MeshRenderer>())
                .Where(r => r.enabled).Distinct().OrderBy(r => feet.Min(p => r.bounds.SqrDistance(p))).ToArray();
            Assert.That(rails, Is.Not.Empty);
            var rail = rails[0]; var localMesh = rail.GetComponent<MeshFilter>();
            Assert.That(feet.Min(p => rail.bounds.SqrDistance(p)), Is.LessThan(13f * 13f), $"最近牧栏：{rail.name} {rail.bounds}");
            // The rail follows a slope: measure its height locally, not the world AABB of its tilted full length.
            Assert.That(localMesh.sharedMesh.bounds.size.y * Mathf.Abs(rail.transform.lossyScale.y), Is.LessThan(2.3f), $"{rail.name} 不是低栏");

            var water = world.Find("01_Terrain/Stream_Water").GetComponentInChildren<MeshFilter>();
            var probe = new GameObject("Temporary water survey") { hideFlags = HideFlags.DontSave, layer = 2 };
            try {
                probe.transform.SetParent(water.transform, false);
                var mesh = probe.AddComponent<MeshCollider>(); mesh.sharedMesh = water.sharedMesh;
                Physics.SyncTransforms();
                var nodes = state.Surfaces.Nodes.Where(n => n.IsStatic && n.Kind == SurfaceKind.Water).ToArray();
                Assert.That(nodes.Length, Is.EqualTo(3));
                foreach (var n in nodes) {
                    var p = World(n.Shape.A);
                    Assert.That(mesh.Raycast(new Ray(p + Vector3.up * 3, Vector3.down), out var hit, 6), Is.True, n.Id + " 不在主场景溪水网格内");
                    Assert.That(Mathf.Abs(hit.point.y - p.y), Is.LessThan(.4f), n.Id + " 不是浅滩");
                }
            } finally { Object.DestroyImmediate(probe); }

            var gpu = world.Find("04_Foliage/Groundcover_GPU").GetComponent("BirchfoldFoliageRenderer");
            var binary = (TextAsset)new SerializedObject(gpu).FindProperty("instances").objectReferenceValue;
            var stubble = Stubble(binary);
            var farmland = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/worlds/birchfold/terrain/farmland_mask.png");
            var wheat = state.Surfaces.Nodes.Where(n => n.IsStatic && n.Kind == SurfaceKind.DryWheat).ToArray();
            Assert.That(wheat.Length, Is.EqualTo(2));
            foreach (var n in wheat) foreach (var p in new[] { World(n.Shape.A), World(n.Shape.B) }) {
                var offset = p - terrain.GetPosition(); var size = terrain.terrainData.size;
                Assert.That(farmland.GetPixelBilinear(offset.x / size.x, offset.z / size.z).r, Is.GreaterThan(.5f), n.Id + " 不在耕地内");
                Assert.That(stubble.Min(s => Vector2.Distance(s, new Vector2(p.x, p.z))), Is.LessThanOrEqualTo(n.Shape.Radius), n.Id + " 附近无真实麦茬实例");
            }
        }

        static List<Vector2> Stubble(TextAsset instances)
        {
            var points = new List<Vector2>();
            using var stream = new MemoryStream(instances.bytes, false);
            using var reader = new BinaryReader(stream);
            Assert.That(reader.ReadInt32(), Is.EqualTo(0x31474642));
            int groups = reader.ReadInt32();
            for (int i = 0; i < groups; i++) {
                string name = reader.ReadString(); int cells = reader.ReadInt32();
                for (int j = 0; j < cells; j++) {
                    int count = reader.ReadInt32();
                    if (name != "Eco_Dry_Stubble") { stream.Position += count * 36L; continue; }
                    for (int k = 0; k < count; k++) {
                        points.Add(new Vector2(reader.ReadSingle(), reader.ReadSingle()));
                        stream.Position += 28;
                    }
                }
            }
            Assert.That(points, Is.Not.Empty); return points;
        }
    }
}
