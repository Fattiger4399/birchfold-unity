using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Birchfold
{
    [DisallowMultipleComponent]
    public sealed class DoorInteractable : MonoBehaviour
    {
        public Transform hinge, outsideApproach, insideApproach;
        public BoxCollider blocker;
        public Collider clickCollider;
        public NavMeshLink thresholdLink;
        public bool IsOpen => motion.Open;

        Quaternion closed;
        NavMeshObstacle carve;
        EnterableBuilding building;
        DoorMotion motion;
        float sweepRadius;

        void Awake()
        {
            closed = hinge.localRotation;
            building = GetComponent<EnterableBuilding>();
            var leaf = clickCollider.bounds;
            sweepRadius = Horizontal(leaf.center - hinge.position).magnitude + Horizontal(leaf.extents).magnitude;
            carve = blocker.GetComponent<NavMeshObstacle>();
            if (!carve) carve = blocker.gameObject.AddComponent<NavMeshObstacle>();
            carve.shape = NavMeshObstacleShape.Box;
            carve.center = blocker.center;
            carve.size = blocker.size;
            carve.carving = true;
            carve.carveOnlyStationary = false;
            SetBlocked(true);
        }

        internal bool Hit(Collider c) => c == clickCollider || c == blocker;
        internal Transform Approach(Vector3 feet) => building.Contains(feet + Vector3.up * .5f) ? insideApproach : outsideApproach;

        internal void Toggle(PlayerExplorationController actor)
        {
            if (!motion.TryToggle(OccupiesSwing(actor))) return;
            // Close the navigable passage now, not one frame after NavMesh has processed carving.
            if (thresholdLink) thresholdLink.enabled = false;
            carve.enabled = true;
            building.SetFloorHover(false);
        }

        void SetBlocked(bool value)
        {
            blocker.enabled = carve.enabled = value;
            if (thresholdLink) thresholdLink.enabled = !value;
            // clickCollider lives on the moving leaf and is never disabled.
        }

        void Update()
        {
            if (!motion.Moving) return;
            var actor = PlayerExplorationController.Active;
            motion.Step(Time.deltaTime, actor && OccupiesSwing(actor));
            hinge.localRotation = closed * Quaternion.AngleAxis(95f * Mathf.SmoothStep(0, 1, motion.Phase), Vector3.up);
            if (!motion.Moving) SetBlocked(!motion.Open);
        }

        static Vector3 Horizontal(Vector3 p) => new Vector3(p.x, 0, p.z);

        bool OccupiesSwing(PlayerExplorationController actor)
        {
            Vector3 feet = actor.transform.position;
            if (BlocksSegment(feet, feet, actor.Radius, actor.Height, true)) return true;
            var leaf = clickCollider.bounds;
            if (feet.y > leaf.max.y || feet.y + actor.Height < leaf.min.y) return false;
            var delta = Horizontal(feet - hinge.position);
            var inward = Horizontal(insideApproach.position - outsideApproach.position).normalized;
            return Vector3.Dot(delta, inward) >= -actor.Radius && delta.magnitude <= sweepRadius + actor.Radius;
        }

        // NavMesh carving is asynchronous. Check every proposed path segment (including the sampled goal)
        // against the closed doorway as well, so stale triangulation cannot admit a one-frame crossing.
        internal bool BlocksSegment(Vector3 a, Vector3 b, float radius, float height, bool evenIfOpen = false)
        {
            if (!evenIfOpen && IsOpen) return false;
            Transform frame = blocker.transform;
            Vector3 scale = frame.lossyScale;
            var bounds = new Bounds(blocker.center, blocker.size);
            bounds.Expand(new Vector3(2 * radius / Mathf.Abs(scale.x), height / Mathf.Abs(scale.y), 2 * radius / Mathf.Abs(scale.z)));
            Vector3 offset = Vector3.up * (height / 2);
            Vector3 start = frame.InverseTransformPoint(a + offset);
            Vector3 end = frame.InverseTransformPoint(b + offset);
            if (bounds.Contains(start) || bounds.Contains(end)) return true;
            Vector3 delta = end - start;
            return delta.sqrMagnitude > 1e-8f && bounds.IntersectRay(new Ray(start, delta.normalized), out float distance) && distance <= delta.magnitude;
        }
    }

    internal struct DoorMotion
    {
        bool opening;
        public float Phase { get; private set; }
        public bool Open => opening && Phase >= 1;
        public bool Moving => Phase != (opening ? 1 : 0);

        public bool TryToggle(bool occupied)
        {
            if (Moving || occupied) return false;
            opening = !opening;
            return true;
        }

        public void Step(float seconds, bool occupied)
        {
            if (occupied) { opening = true; return; } // Pause the leaf; retreat once the actor clears it.
            Phase = Mathf.MoveTowards(Phase, opening ? 1 : 0, seconds / .38f);
        }
    }
}
