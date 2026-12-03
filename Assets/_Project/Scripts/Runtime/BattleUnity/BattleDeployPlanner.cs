using System.Collections.Generic;
using System.Linq;
using Sin.BattleCore;
using UnityEngine;

namespace Sin.BattleUnity
{
    public static class BattleDeployPlanner
    {
        public static bool TryFind(UnitySpatialQuery query, Vector3 hero, Vector3 enemies, float radius,
            IEnumerable<SpatialUnit> occupied, SurfaceGraph surfaces, out Vector3 point, System.Predicate<Vector3> open = null)
        {
            var rear = Vector3.ProjectOnPlane(hero - enemies, Vector3.up).normalized;
            if (rear == Vector3.zero) rear = Vector3.back;
            var from = UnitySpatialQuery.Core(hero);
            var hazards = surfaces.Nodes.Where(n => n.SuppressedTurns == 0 && n.Kind != SurfaceKind.Water && n.Kind != SurfaceKind.DryWheat).ToArray();
            var bodies = occupied.ToArray();
            const int count = 96;
            for (int i = 0; i < count; i++) {
                // Fold the golden-angle spiral into the rear semicircle; try the closest point first.
                float angle = Mathf.Repeat(i * 137.508f + 90f, 180f) - 90f;
                var offset = Quaternion.AngleAxis(angle, Vector3.up) * rear * Mathf.Lerp(2f, 4.5f, i / (count - 1f));
                if (!query.TrySnap(hero + offset, 2f, out point) || open != null && !open(point)) continue;
                var actual = Vector3.ProjectOnPlane(point - hero, Vector3.up);
                if (actual.magnitude < 1.999f || actual.magnitude > 4.501f || Vector3.Dot(actual, rear) < 0) continue;
                var candidate = UnitySpatialQuery.Core(point);
                if (bodies.Any(u => Vec3.DistanceXZ(u.Position, candidate) <= u.Radius + radius) ||
                    hazards.Any(n => n.Shape.Covers(candidate, radius)) || !query.Fits(point, radius) ||
                    !query.CheckLineOfSight(from, candidate, TrajectoryType.Linear) || !query.CalculateMovePath(from, candidate).Complete) continue;
                return true;
            }
            point = hero;
            return false;
        }
    }
}
