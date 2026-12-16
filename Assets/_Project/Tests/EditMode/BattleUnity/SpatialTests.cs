using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sin.BattleCore;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using static Sin.BattleUnity.UnitySpatialQuery;

namespace Sin.BattleUnity.Tests
{
    public class SpatialIntegrationTests
    {
        static readonly Vector3 Origin = new Vector3(850, 50, 850);
        GameObject root;
        NavMeshAgent agent;
        NavMeshData data;
        NavMeshDataInstance instance;

        [SetUp] public void CreateFixture()
        {
            root = new GameObject("Combat spatial fixture");
            var obj = new GameObject("Surveyed agent");
            obj.SetActive(false);
            obj.transform.SetParent(root.transform);
            agent = obj.AddComponent<NavMeshAgent>();
            var profile = Enumerable.Range(0, NavMesh.GetSettingsCount()).Select(NavMesh.GetSettingsByIndex)
                .Single(s => NavMesh.GetSettingsNameFromID(s.agentTypeID) == "Birchfold Interior Explorer");
            agent.agentTypeID = profile.agentTypeID;
        }

        [TearDown] public void CleanUp()
        {
            if (instance.valid) instance.Remove();
            if (data) Object.DestroyImmediate(data);
            if (root) Object.DestroyImmediate(root);
        }

        BoxCollider Solid(Vector3 local, Vector3 size)
        {
            var obj = new GameObject("Fixture solid");
            obj.transform.SetParent(root.transform);
            obj.transform.position = Origin + local;
            var collider = obj.AddComponent<BoxCollider>();
            collider.size = size;
            Physics.SyncTransforms();
            return collider;
        }

        void Bake()
        {
            var sources = new List<NavMeshBuildSource> {
                new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(24, .5f, 24),
                    transform = Matrix4x4.Translate(Origin + Vector3.down * .25f) },
                new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, size = new Vector3(1, 4, 4),
                    transform = Matrix4x4.Translate(Origin), area = NavMesh.GetAreaFromName("Not Walkable") }
            };
            data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(agent.agentTypeID), sources,
                new Bounds(Origin, new Vector3(26, 10, 26)), Vector3.zero, Quaternion.identity);
            Assert.That(data, Is.Not.Null);
            instance = NavMesh.AddNavMeshData(data);
            Assert.That(instance.valid, Is.True);
        }

        [Test] public void TrajectoriesUsePhysicalFenceAndIndependentCutRoof()
        {
            var fence = Solid(new Vector3(0, .7f, 0), new Vector3(.2f, 1.4f, 2));
            var roof = Solid(new Vector3(0, 2.8f, 0), new Vector3(1.5f, .4f, 2));
            var from = Core(Origin - 3 * Vector3.right);
            var to = Core(Origin + 3 * Vector3.right);
            var unfenced = new UnitySpatialQuery(agent, Array.Empty<Collider>());
            roof.enabled = false;
            Assert.That(unfenced.CheckLineOfSight(from, to, TrajectoryType.Linear), Is.False);
            Assert.That(unfenced.CheckLineOfSight(from, to, TrajectoryType.Parabolic), Is.True);
            fence.enabled = false;
            var query = new UnitySpatialQuery(agent, new[] { roof });
            foreach (bool visible in new[] { true, false }) {
                roof.enabled = visible;
                Physics.SyncTransforms();
                Assert.That(query.CheckLineOfSight(from, to, TrajectoryType.Parabolic), Is.False);
                Assert.That(query.CheckLineOfSight(from, to, TrajectoryType.Linear), Is.True);
                Assert.That(query.CheckLineOfSight(from + new Vec3(0,1.65,0), to + new Vec3(0,1.65,0), TrajectoryType.Linear), Is.False);
            }
        }

        [Test] public void ChurchPreviewCutsTheRealMeshColliderButNeverCombatSight()
        {
            const string path = "Assets/_Project/Prefabs/architecture/Asset_Timber_Church_Enterable.prefab";
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null);
            var church = Object.Instantiate(prefab, Origin, Quaternion.identity, root.transform);
            var roof = church.GetComponentsInChildren<MeshCollider>().Single(c => c.name == "EXT_UpperWalls_Roof");
            Physics.SyncTransforms();
            var box = roof.bounds;
            var probe = new Ray(new Vector3(box.center.x, box.max.y + 1, box.center.z), Vector3.down);
            Assert.That(roof.Raycast(probe, out var hit, box.size.y + 2), Is.True, "Expected the church roof beneath its centre");
            var from = Core(hit.point + Vector3.up * .7f);
            var to = Core(hit.point - Vector3.up * 1.35f);
            var building = church.GetComponents<MonoBehaviour>().Single(b => b.GetType().Name == "EnterableBuilding");
            var sceneOnly = new UnitySpatialQuery(agent, Array.Empty<Collider>());
            var combat = new UnitySpatialQuery(agent, new[] { roof });
            // The bridge assembly is intentionally not a test dependency. Invoke the actual public preview API.
            using ((IDisposable)building.GetType().GetMethod("PreviewInterior").Invoke(building, null)) {
                Assert.That(roof.enabled, Is.False);
                foreach (TrajectoryType type in Enum.GetValues(typeof(TrajectoryType))) {
                    Assert.That(sceneOnly.CheckLineOfSight(from, to, type), Is.True, "Fixture must isolate the cut roof");
                    Assert.That(combat.CheckLineOfSight(from, to, type), Is.False);
                }
            }
            Assert.That(roof.enabled, Is.True);
        }

        [Test] public void RealPathDetoursButKnockbackStopsAtFirstEdge()
        {
            Bake();
            var q = new UnitySpatialQuery(agent, Array.Empty<Collider>());
            Assert.That(q.TrySnap(Origin - 3 * Vector3.right, .5f, out var start));
            Assert.That(q.TrySnap(Origin + 3 * Vector3.right, .5f, out var end));
            var walk = q.CalculateMovePath(Core(start), Core(end));
            Assert.That(walk.Complete, Is.True);
            Assert.That(walk.Points[0], Is.EqualTo(Core(start)));
            Assert.That(walk.Points.Count, Is.GreaterThan(2));
            Assert.That(walk.Meters, Is.GreaterThan(6));
            var stop = World(q.ClampDisplacement(Core(start), Core(end), .31));
            Assert.That(stop.x, Is.GreaterThan(start.x + .5f).And.LessThan(Origin.x));
            Assert.That(stop.z, Is.EqualTo(start.z).Within(.02f));
        }

        [Test] public void SpiritStaysInReachableRearSectorAndAvoidsWallHazardsAndBodies()
        {
            Bake();
            var q = new UnitySpatialQuery(agent, Array.Empty<Collider>());
            Assert.That(q.TrySnap(Origin + new Vector3(4, 0, 4), 1, out var hero));
            var rear = Vector3.back;
            var enemies = hero - rear * 3;
            var hazard = new SurfaceGraph();
            var bodies = new List<SpatialUnit>();
            bool Find(out Vector3 p) => BattleDeployPlanner.TryFind(q, hero, enemies, .35f, bodies, hazard, out p);
            Assert.That(Find(out var original));
            Solid((hero + original) * .5f - Origin + Vector3.up * .8f, new Vector3(1.25f, 1.6f, .22f));
            Assert.That(q.CheckLineOfSight(Core(hero), Core(original), TrajectoryType.Linear), Is.False);
            Assert.That(Find(out var clear));
            Assert.That(Vector3.Distance(original, clear), Is.GreaterThan(.4f));
            hazard.Add(new SurfaceNode("flames", SurfaceKind.Fire, SpatialShape.Circle(Core(clear), .8), null, 3));
            Assert.That(Find(out var dry));
            bodies.Add(new SpatialUnit("ally", Core(dry), .5));
            Assert.That(Find(out var final));
            Assert.That(Vector3.Dot(final - hero, rear), Is.GreaterThanOrEqualTo(0));
            Assert.That(Vec3.DistanceXZ(Core(hero), Core(final)), Is.InRange(1.999,4.501));
            Assert.That(Vec3.DistanceXZ(Core(final), Core(dry)), Is.GreaterThan(.85));
            Assert.That(hazard.Nodes[0].Shape.Covers(Core(final), .35), Is.False);
            Assert.That(q.CalculateMovePath(Core(hero), Core(final)).Complete, Is.True);
            hazard.Add(new SurfaceNode("unsafe", SurfaceKind.ElectrifiedWater, SpatialShape.Circle(Core(hero), 6), null, 2));
            Assert.That(Find(out _), Is.False);
        }
    }
}
