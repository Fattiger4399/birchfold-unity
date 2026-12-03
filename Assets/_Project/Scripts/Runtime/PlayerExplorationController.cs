using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Birchfold
{
    [RequireComponent(typeof(NavMeshAgent)), DisallowMultipleComponent]
    public sealed class PlayerExplorationController : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] Terrain terrain;
        [SerializeField] InvestigationHUD hud;
        [SerializeField] LineRenderer ring;

        const float Reach = 2.5f;
        const int RingSegments = 36;
        readonly RaycastHit[] hits = new RaycastHit[24];
        static readonly IComparer<RaycastHit> ByDistance = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));
        CharacterController body;
        NavMeshAgent agent;
        NavMeshPath path;
        InteractableClue[] clues;
        EnterableBuilding[] buildings;
        DoorInteractable[] doors;
        EnterableBuilding hoveredFloor;
        InteractableClue hovered;
        Vector3 lastAim;
        bool unbaked, trackingRight;
        float nextAimTime, ringUntil;
        [SerializeField] LayerMask groundMask;
        public void ConfigureGroundLayers(LayerMask mask) => groundMask = mask;

        public bool IsCombatInputLocked { get; private set; }
        internal void SetCombatInputLocked(bool locked)
        {
            IsCombatInputLocked = locked;
            trackingRight = false;
            SetFloorHover(null);
            if (hud) hud.SetCombatHidden(locked);
            if (hud) SetHover(null, Vector2.zero);
            if (ring) ring.enabled = false;
        }

        internal static PlayerExplorationController Active { get; private set; }
        internal float Radius => agent.radius;
        internal float Height => agent.height;

        public void Configure(Camera cam, Terrain terrain, InvestigationHUD hud, LineRenderer ring)
        {
            this.cam = cam;
            this.terrain = terrain;
            this.hud = hud;
            this.ring = ring;
        }

        void OnEnable()
        {
            Active = this;
            body = GetComponent<CharacterController>();
            agent = GetComponent<NavMeshAgent>();
            if (groundMask.value == 0) groundMask = LayerMask.GetMask("Terrain", "WalkableFloor");
            path = null;
        }

        void InitializePicking()
        {
            // Defer until the scene's NavMeshSurface is enabled; Start doesn't rerun after a script reload.
            path = new NavMeshPath();
            clues = FindObjectsByType<InteractableClue>(FindObjectsSortMode.None);
            buildings = FindObjectsByType<EnterableBuilding>(FindObjectsSortMode.None);
            doors = FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None);
            unbaked = !agent.isOnNavMesh && NavMesh.CalculateTriangulation().vertices.Length == 0;
            agent.updatePosition = agent.updateRotation = agent.updateUpAxis = false;
            if (unbaked) Debug.LogWarning("Birchfold: no baked NavMesh; teleport is limited to unobstructed outdoor ground.", this);
            else if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var start, 1.6f, Filter) && agent.Warp(start.position)) transform.position = agent.nextPosition;
            if (ring) ring.enabled = false;
        }

        void Occupancy()
        {
            // Neither a Rigidbody nor a trigger-enter edge is guaranteed (spawn/warp into the room).
            Vector3 sample = transform.position + Vector3.up * .5f;
            foreach (var building in buildings)
                if (building && building.isActiveAndEnabled) building.SetOccupied(building.Contains(sample));
        }

        static void Pointer(out Vector2 mouse, out bool left, out bool right, out bool rightDown)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var device = UnityEngine.InputSystem.Mouse.current;
            mouse = device != null ? device.position.ReadValue() : new Vector2(-1, -1);
            left = device?.leftButton.wasPressedThisFrame == true;
            right = device?.rightButton.isPressed == true;
            rightDown = device?.rightButton.wasPressedThisFrame == true;
#else
            mouse = Input.mousePosition;
            left = Input.GetMouseButtonDown(0);
            right = Input.GetMouseButton(1);
            rightDown = Input.GetMouseButtonDown(1);
#endif
        }

        void Update()
        {
            if (path == null) InitializePicking();
            Occupancy();
            if (IsCombatInputLocked || !cam || !terrain || !hud) return;
            if (ring && ring.enabled && Time.time >= ringUntil) ring.enabled = false;
            Pointer(out Vector2 mouse, out bool left, out bool right, out bool rightDown);
            if (hud.IsOpen || hud.BlocksWorldInput(mouse) || !cam.pixelRect.Contains(mouse))
            {
                SetFloorHover(null);
                SetHover(null, mouse);
                trackingRight = false;
                return;
            }

            var ray = cam.ScreenPointToRay(mouse);
            var pick = Pick(ray);
            if (hoveredFloor && hoveredFloor != pick.floor)
            {
                // The previous hover physically disabled this roof. Restore it before accepting a hit behind it.
                SetFloorHover(null);
                pick = Pick(ray);
            }
            SetFloorHover(pick.floor);
            SetHover(pick.clue, mouse, pick.door ? (pick.door.IsOpen ? "关门" : "开门") : pick.locked ? "查看门锁" : null);
            if (!right) trackingRight = false;
            if (!pick.hit.collider || (!left && !right)) return;
            if ((pick.door || pick.locked) && !left && !rightDown) return;
            if (pick.locked) { hud.FlashLock(pick.locked.message, mouse); return; }
            if (!pick.clue && !pick.door && (!pick.walkable || (unbaked && !(pick.hit.collider is TerrainCollider)))) return;

            Vector3 point = pick.door ? pick.door.Approach(transform.position).position : pick.clue ? pick.clue.ApproachPoint : pick.hit.point;
            if (!left && trackingRight && !rightDown && (Time.time < nextAimTime || (lastAim - point).sqrMagnitude < .09f)) return;
            trackingRight = right;
            nextAimTime = Time.time + .12f;
            lastAim = point;
            if (left && pick.clue && InReach(pick.clue, transform.position)) { Inspect(pick.clue, mouse); return; }
            if (!FindLanding(point, pick.clue, pick.door, out var end) || !Teleport(end)) return;
            Occupancy();
            if (left) DrawRing(transform.position, pick.walkable ? pick.hit.normal : Vector3.up);
            if (pick.door) pick.door.Toggle(this);
            else if (left && pick.clue && InReach(pick.clue, transform.position)) Inspect(pick.clue, mouse);
        }

        struct Selection
        {
            public RaycastHit hit;
            public InteractableClue clue;
            public DoorInteractable door;
            public LockedDoorInteractable locked;
            public EnterableBuilding floor;
            public bool walkable;
        }

        Selection Pick(Ray ray)
        {
            int mask = Physics.DefaultRaycastLayers;
            int count = Physics.RaycastNonAlloc(ray, hits, cam.farClipPlane, mask, QueryTriggerInteraction.Collide);
            // A full NonAlloc buffer can omit the nearest hit, not only distant ones.
            var buffer = count < hits.Length ? hits : Physics.RaycastAll(ray, cam.farClipPlane, mask, QueryTriggerInteraction.Collide);
            if (buffer != hits) count = buffer.Length;
            Array.Sort(buffer, 0, count, ByDistance);
            int cover = 0;
            for (int i = 0; i < count; ++i)
            {
                var hit = buffer[i];
                Collider c = hit.collider;
                if (c.transform.IsChildOf(transform)) continue;
                var pick = new Selection { hit = hit };
                EnterableBuilding building = c.GetComponentInParent<EnterableBuilding>();
                if (building && !building.isActiveAndEnabled) building = null;
                bool roof = building && building.IsRoof(c);
                var door = building ? building.GetComponent<DoorInteractable>() : null;
                if (door && door.isActiveAndEnabled && door.Hit(c)) pick.door = door;
                if (c.TryGetComponent<LockedDoorInteractable>(out var locked) && locked.isActiveAndEnabled) pick.locked = locked;
                var clue = c.GetComponentInParent<InteractableClue>();
                if (clue && clue.isActiveAndEnabled) pick.clue = clue;
                if (c.isTrigger && !pick.door && !pick.clue && !pick.locked && !roof) continue;
                pick.walkable = (buildings.Length == 0 || (groundMask & (1 << c.gameObject.layer)) != 0 || c is TerrainCollider) &&
                    hit.normal.y >= Mathf.Cos((body ? body.slopeLimit : 50f) * Mathf.Deg2Rad);
                if (building && building.CanSeeFloor && building.Contains(hit.point + Vector3.up * .5f))
                {
                    if (pick.walkable && c == building.floor) pick.floor = building;
                    // A thin runner lies on the church floor. Never see through a bench, altar or another shell.
                    else if (!roof && !c.isTrigger && !pick.door && hit.normal.y > .97f &&
                        building.floor.Raycast(new Ray(hit.point + .01f * Vector3.up, Vector3.down), out var wood, .04f) && wood.normal.y > .97f)
                    {
                        pick.hit = wood;
                        pick.floor = building;
                        pick.walkable = true;
                    }
                }
                var decision = RoofPick.Decide(ref cover, building ? building.GetInstanceID() : 0, roof, pick.floor || pick.door);
                if (decision == RoofPick.Result.Block) return default;
                if (decision == RoofPick.Result.Continue) continue;
                if (!pick.clue && !c.isTrigger)
                    foreach (var item in clues)
                        if (item && item.isActiveAndEnabled && item.transform.parent && c.transform.IsChildOf(item.transform.parent))
                        { pick.clue = item; break; }
                return pick;
            }
            return default;
        }

        NavMeshQueryFilter Filter => new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        bool Gated(Vector3 a, Vector3 b)
        {
            foreach (var door in doors)
                if (door && door.isActiveAndEnabled && door.BlocksSegment(a, b, Radius, Height)) return true;
            return false;
        }

        bool FindLanding(Vector3 point, InteractableClue clue, DoorInteractable door, out Vector3 end)
        {
            end = WithinTerrain(point);
            if (unbaked)
            {
                end.y = terrain.GetPosition().y + terrain.SampleHeight(end);
                if (!body || !body.enabled || door || Gated(transform.position, end) || (clue && !InReach(clue, end))) return false;
                var delta = end - transform.position;
                Capsule(transform.position, out var bottom, out var top, out var radius);
                foreach (var hit in Physics.CapsuleCastAll(bottom, top, radius, delta.normalized, delta.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(transform)) return false;
                return true;
            }
            if (!agent.isOnNavMesh) return false;
            if (TryPath(end, clue, door, out end)) return true;
            if (!clue || !clue.Trigger) return false;
            Collider trigger = clue.Trigger;
            var center = trigger.bounds.center;
            Vector3 outward = Flat(transform.position - center).normalized;
            if (outward.sqrMagnitude < .01f) outward = Vector3.forward;
            for (int i = 0; i < 8; i++)
            {
                Vector3 direction = Quaternion.Euler(0, 45f * i, 0) * outward;
                Vector3 probe = center + direction * (trigger.bounds.extents.magnitude + Reach);
                probe.y = transform.position.y;
                Vector3 edge = trigger.ClosestPoint(probe) + direction * .85f;
                edge.y = terrain.SampleHeight(edge) + terrain.GetPosition().y;
                if (TryPath(WithinTerrain(edge), clue, null, out end)) return true;
            }
            return false;
        }

        bool TryPath(Vector3 goal, InteractableClue clue, DoorInteractable door, out Vector3 end)
        {
            end = goal;
            if (!NavMesh.SamplePosition(goal, out var snap, door ? .55f : 1.5f, Filter) ||
                (!clue && Mathf.Abs(snap.position.y - goal.y) > .65f) || Gated(snap.position, goal) ||
                (clue && !InReach(clue, snap.position))) return false;
            end = snap.position;
            var start = transform.position;
            // An already reached approach can have zero corners on the next click.
            if ((end - start).sqrMagnitude > .0001f)
            {
                if (!agent.CalculatePath(end, path) || path.status != NavMeshPathStatus.PathComplete) return false;
                var corners = path.corners;
                if (corners.Length == 0) return false;
                foreach (var corner in corners) { if (Gated(start, corner)) return false; start = corner; }
            }
            return !Gated(start, end);
        }

        void Capsule(Vector3 feet, out Vector3 bottom, out Vector3 top, out float radius)
        {
            float skin = body && body.enabled ? body.skinWidth : .04f;
            radius = Mathf.Max(.01f, Radius - skin);
            LandingCapsule(feet, radius, Height - skin, body ? body.slopeLimit : 50f, out bottom, out top);
        }

        internal static void LandingCapsule(Vector3 feet, float radius, float height, float slopeLimit, out Vector3 bottom, out Vector3 top)
        {
            // Lift the lower sphere just clear of the steepest walkable support plane.
            float lift = radius / Mathf.Cos(Mathf.Min(slopeLimit, 80f) * Mathf.Deg2Rad) + .02f;
            bottom = feet + Vector3.up * lift;
            top = feet + Vector3.up * Mathf.Max(lift, height - radius);
        }

        bool Teleport(Vector3 end)
        {
            Capsule(end, out var bottom, out var top, out var radius);
            foreach (var c in Physics.OverlapCapsule(bottom, top, radius, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(transform) && !Physics.GetIgnoreLayerCollision(gameObject.layer, c.gameObject.layer)) return false;
            var facing = Flat(end - transform.position);
            if (!unbaked && !agent.Warp(end)) return false;
            transform.position = unbaked ? end : agent.nextPosition;
            if (facing.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(facing);
            Physics.SyncTransforms();
            return true;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        static bool InReach(InteractableClue clue, Vector3 p) => clue.DistanceFrom(p) <= Reach;

        Vector3 WithinTerrain(Vector3 p)
        {
            Vector3 min = terrain.GetPosition(), max = min + terrain.terrainData.size;
            p.x = Mathf.Clamp(p.x, min.x + Radius, max.x - Radius);
            p.z = Mathf.Clamp(p.z, min.z + Radius, max.z - Radius);
            return p;
        }

        void Inspect(InteractableClue clue, Vector2 mouse)
        {
            SetHover(null, mouse);
            hud.Show(clue);
        }

        void SetFloorHover(EnterableBuilding building)
        {
            if (hoveredFloor == building) return;
            if (hoveredFloor) hoveredFloor.SetFloorHover(false);
            hoveredFloor = building;
            if (building) building.SetFloorHover(true);
        }

        void SetHover(InteractableClue clue, Vector2 mouse, string action = null)
        {
            if (clue != hovered)
            {
                if (hovered) hovered.Hover(false);
                hovered = clue;
                if (hovered) hovered.Hover(true);
            }
            hud.SetHover(clue, mouse, action);
        }

        void DrawRing(Vector3 center, Vector3 normal)
        {
            if (!ring) return;
            ring.useWorldSpace = ring.loop = true;
            ring.positionCount = RingSegments;
            ring.startWidth = ring.endWidth = .065f;
            ring.startColor = ring.endColor = new Color(1f, .84f, .51f, .85f);
            for (int i = 0; i < RingSegments; i++)
            {
                float a = 2f * Mathf.PI * i / RingSegments;
                Vector3 offset = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .55f;
                Vector3 p = center + offset;
                p.y = Mathf.Max(center.y - Vector3.Dot(normal, offset) / Mathf.Max(.1f, normal.y), terrain.GetPosition().y + terrain.SampleHeight(p)) + .06f;
                ring.SetPosition(i, p);
            }
            ring.enabled = true;
            ringUntil = Time.time + 1f;
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
            SetFloorHover(null);
            if (buildings != null) foreach (var b in buildings) if (b) b.SetOccupied(false);
            if (hud) SetHover(null, Vector2.zero);
            if (ring) ring.enabled = false;
        }
    }

    // Ordered ray hits: only a door or a visible floor in the SAME shell may resolve a roof hit.
    internal static class RoofPick
    {
        internal enum Result { Continue, Block, Select }
        internal static Result Decide(ref int cover, int owner, bool roof, bool interiorTarget)
        {
            if (cover != 0 && (cover != owner || (!roof && !interiorTarget))) return Result.Block;
            if (!roof) return Result.Select;
            cover = owner;
            return Result.Continue;
        }
    }
}
