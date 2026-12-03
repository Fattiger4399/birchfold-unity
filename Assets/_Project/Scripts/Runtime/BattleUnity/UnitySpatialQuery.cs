using System;
using System.Collections.Generic;
using System.Linq;
using Sin.BattleCore;
using Sin.BattleVfx;
using UnityEngine;
using UnityEngine.AI;

namespace Sin.BattleUnity
{
    public sealed class UnitySpatialQuery : ISpatialQuery
    {
        readonly NavMeshAgent agent;
        readonly NavMeshPath path = new NavMeshPath();
        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly MathSpatialQuery footprints;
        readonly (Transform frame, Bounds local)[] roofVolumes;
        const int Mask = Physics.DefaultRaycastLayers;
        NavMeshQueryFilter Filter => new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };

        public UnitySpatialQuery(NavMeshAgent agent, IEnumerable<Collider> roofs)
        {
            this.agent = agent ? agent : throw new ArgumentNullException(nameof(agent));
            footprints = new MathSpatialQuery(sight: CheckLineOfSight);
            // Collider.bounds is empty when the roof is cut. Keep the authored upper-shell volume in mesh-local space.
            roofVolumes = roofs.Where(c => c).Select(c => (c.transform, c switch {
                MeshCollider m when m.sharedMesh => m.sharedMesh.bounds,
                BoxCollider b => new Bounds(b.center, b.size),
                _ => throw new ArgumentException("Unsupported combat roof geometry: " + c.name, nameof(roofs))
            })).ToArray();
        }

        public static Vector3 World(Vec3 p) => new Vector3((float)p.X, (float)p.Y, (float)p.Z);
        public static Vec3 Core(Vector3 p) => new Vec3(p.x, p.y, p.z);

        public bool TrySnap(Vector3 query, float range, out Vector3 point)
        {
            bool found = NavMesh.SamplePosition(query, out var hit, range, Filter);
            point = found ? hit.position : query;
            return found;
        }

        public MovePath CalculateMovePath(Vec3 from, Vec3 to)
        {
            var a = World(from);
            if (!TrySnap(a, .45f, out var start) || !TrySnap(World(to), .8f, out var end) ||
                !NavMesh.CalculatePath(start, end, Filter, path) || path.status != NavMeshPathStatus.PathComplete)
                return new MovePath(Array.Empty<Vec3>(), false);
            var points = new List<Vec3> { from };
            foreach (var corner in path.corners)
                if ((World(points[points.Count - 1]) - corner).sqrMagnitude > .0000001f) points.Add(Core(corner));
            if ((World(points[points.Count - 1]) - end).sqrMagnitude > .0000001f) points.Add(Core(end));
            return new MovePath(points);
        }

        public double GetEdgeToEdgeDistance(SpatialUnit a, SpatialUnit b) => footprints.GetEdgeToEdgeDistance(a, b);
        public IReadOnlyList<string> QueryUnitsInShape(SpatialShape shape, IEnumerable<SpatialUnit> units) => footprints.QueryUnitsInShape(shape, units);

        public bool CheckLineOfSight(Vec3 from, Vec3 to, TrajectoryType type)
        {
            var start = World(from) + Vector3.up * 1.15f;
            if (type == TrajectoryType.Linear) return !Blocked(start, World(to) + Vector3.up * 1.15f);
            var end = World(to) + Vector3.up * .12f;
            var last = start;
            for (int i = 1; i <= 24; i++) {
                var next = SpellVisual.FireballPosition(start, end, i / 24f);
                if (Blocked(last, next)) return false;
                last = next;
            }
            return true;
        }

        bool Blocked(Vector3 a, Vector3 b)
        {
            foreach (var (frame, box) in roofVolumes) {
                if (!frame || !frame.gameObject.activeInHierarchy) continue;
                var local = frame.InverseTransformPoint(a);
                var delta = frame.InverseTransformPoint(b) - local;
                if (box.Contains(local) || box.IntersectRay(new Ray(local, delta.normalized), out float d) && d <= delta.magnitude) return true;
            }
            var line = b - a;
            if (line.sqrMagnitude < 1e-10f) return false;
            int n = Physics.RaycastNonAlloc(a, line.normalized, hits, line.magnitude, Mask, QueryTriggerInteraction.Ignore);
            var buffer = n < hits.Length ? hits : Physics.RaycastAll(a, line.normalized, line.magnitude, Mask, QueryTriggerInteraction.Ignore);
            if (buffer != hits) n = buffer.Length;
            for (int i = 0; i < n; i++) if (!buffer[i].collider.transform.IsChildOf(agent.transform)) return true;
            return false;
        }

        internal bool Fits(Vector3 feet, float radius)
        {
            var settings = NavMesh.GetSettingsByID(agent.agentTypeID);
            float lift = radius / Mathf.Cos(Mathf.Min(settings.agentSlope, 80f) * Mathf.Deg2Rad) + .03f;
            var bottom = feet + Vector3.up * lift;
            var top = feet + Vector3.up * Mathf.Max(lift, settings.agentHeight - radius);
            return !Physics.OverlapCapsule(bottom, top, radius, Mask, QueryTriggerInteraction.Ignore)
                .Any(c => !c.transform.IsChildOf(agent.transform));
        }

        public Vec3 ClampDisplacement(Vec3 from, Vec3 to, double radius)
        {
            var start = World(from);
            if (!TrySnap(start, .35f, out var at)) return from;
            var flat = Vector3.ProjectOnPlane(World(to) - start, Vector3.up);
            int steps = Mathf.CeilToInt(flat.magnitude / .2f);
            for (int i = 1; i <= steps; i++) {
                var next = start + flat * (i / (float)steps);
                next.y = at.y;
                if (NavMesh.Raycast(at, next, out var edge, Filter)) {
                    // NavMesh is already eroded for the agent: stay just inside its boundary.
                    if (float.IsFinite(edge.distance) && edge.distance > .02f && edge.distance <= .4f) {
                        var inside = Vector3.MoveTowards(edge.position, at, .02f);
                        if (TrySnap(inside, .1f, out var stop) && Fits(stop, (float)radius)) at = stop;
                    }
                    break;
                }
                if (!TrySnap(next, .4f, out var snap) || Vector3.ProjectOnPlane(snap - next, Vector3.up).sqrMagnitude > .0004f || !Fits(snap, (float)radius)) break;
                at = snap;
            }
            return Core(at);
        }
    }
}
