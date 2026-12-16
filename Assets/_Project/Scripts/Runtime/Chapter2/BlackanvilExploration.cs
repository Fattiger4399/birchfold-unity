using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Birchfold.Chapter2
{
    public enum SiteAction { Clue, Interior, Winch, Encounter }

    [Serializable]
    public class Landmark
    {
        public string id, name;
        public Vector3 ground;
    }

    [Serializable]
    public class FieldPoint : Landmark
    {
        public SiteAction action;
        public string site;
        [TextArea] public string note;
    }

    [Serializable]
    public class Cable
    {
        public string west, terminal;
        public Vector3[] samples;
        public float[] ridgeLift;
        public Vector3 Rail(int i) => samples[i]+Vector3.up*ridgeLift[i];
    }

    public struct ExplorationInput
    {
        public Vector2 movement, pointer;
        public float turn, drag, scroll;
        public bool use, close, click;
    }

    public sealed class BlackanvilExploration : MonoBehaviour
    {
        public Terrain terrain;
        public NavMeshData walkable;
        public Transform traveler, carriage, winchControls;
        public Camera tactical;
        public Camera[] survey;
        public Landmark[] sites;
        public FieldPoint[] points;
        public Cable[] cables;
        public Material markerMaterial;
        public readonly HashSet<string> journal = new();
        public FieldPoint Card { get; private set; }
        public BlackanvilSkirmish Battle { get; private set; }
        public Cable Riding { get; private set; }
        public FieldPoint Nearby { get; private set; }
        public Landmark LocalSite { get; private set; }
        public float RideTime { get; private set; }
        public float Yaw { get; private set; } = 34;
        public float Distance { get; private set; } = 6.6f;
        public bool Busy => Card != null || Riding != null;
        const float Reach = 6, Speed = 6.4f;
        NavMeshDataInstance nav;
        NavMeshPath path;
        Vector3[] corners;
        int corner;
        bool returning;
        Vector3 rideStart, rideEnd;
        FieldPoint approach, insideEncounter;
        LineRenderer[] rings;
        SphereCollider[] targets;
        BlackanvilJournal hud;
        TerrainCollider groundCollider;
        bool ready;

        void Awake()
        {
            groundCollider = terrain.GetComponent<TerrainCollider>();
            nav = NavMesh.AddNavMeshData(walkable);
            path = new NavMeshPath();
            foreach (var camera in survey) { camera.enabled = false; camera.tag = "Untagged"; }
            traveler.gameObject.SetActive(true);
            winchControls.gameObject.SetActive(true);
            tactical.gameObject.SetActive(true);
            tactical.tag = "MainCamera";
            hud = GetComponent<BlackanvilJournal>();
            rings = new LineRenderer[points.Length];
            targets = new SphereCollider[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                rings[i] = MakeRing(points[i]);
                var trigger=targets[i]=rings[i].gameObject.AddComponent<SphereCollider>();
                trigger.center=points[i].ground+Vector3.up*.55f;
                trigger.radius=.92f;
                trigger.isTrigger=true;
            }
            ready = true;
            TravelTo("01");
        }

        public Vector3 Ground(Vector3 p)
        {
            var ray = new Ray(new Vector3(p.x, terrain.GetPosition().y + terrain.terrainData.size.y + 5, p.z), Vector3.down);
            p.y = groundCollider.Raycast(ray, out var hit, terrain.terrainData.size.y + 12)
                ? hit.point.y : terrain.SampleHeight(p) + terrain.GetPosition().y;
            return p;
        }

        LineRenderer MakeRing(FieldPoint point)
        {
            var go = new GameObject(point.id);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = markerMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.loop = true;
            line.positionCount = 40;
            line.startWidth = line.endWidth = .10f;
            float radius = point.action == SiteAction.Encounter ? 2.4f : 1f;
            for (int k = 0; k < line.positionCount; k++)
            {
                float a = k * 2 * Mathf.PI / line.positionCount;
                line.SetPosition(k, Ground(point.ground + new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius) + Vector3.up*.12f);
            }
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", point.action == SiteAction.Encounter ? new Color(1,.25f,.08f) :
                point.action == SiteAction.Winch ? new Color(.35f,.83f,.85f) : new Color(1,.74f,.28f));
            line.SetPropertyBlock(block);
            return line;
        }

        public bool TravelTo(string id)
        {
            if (Busy) return false;
            var site = Array.Find(sites,s => s.id == id);
            if (site == null) return false;
            StopWalking();
            traveler.position = Ground(site.ground);
            traveler.rotation = Quaternion.Euler(0,Yaw,0);
            RefreshLocation();
            PlaceCamera();
            return true;
        }

        void StopWalking() { corners = null; approach = null; }

        public bool WalkTo(Vector3 target, FieldPoint inspect = null)
        {
            StopWalking();
            if (Busy || !NavMesh.SamplePosition(Ground(target),out var hit,2f,NavMesh.AllAreas)) return false;
            if (!NavMesh.CalculatePath(traveler.position,hit.position,NavMesh.AllAreas,path) ||
                path.status != NavMeshPathStatus.PathComplete) return false;
            corners = path.corners;
            corner = 0;
            approach = inspect;
            return corners.Length > 0;
        }

        public void Walk(Vector3 direction, float meters)
        {
            if (Busy || direction.sqrMagnitude < .0001f || meters <= 0) return;
            var start = traveler.position;
            var delta = Vector3.ProjectOnPlane(direction, Vector3.up).normalized * Mathf.Min(meters, 1f);
            if (!NavMesh.SamplePosition(start,out var from,.9f,NavMesh.AllAreas)) return;
            Vector3 end = Ground(start + delta);
            if (NavMesh.Raycast(from.position,end,out var edge,NavMesh.AllAreas)) end = edge.position;
            end = Ground(end);
            if ((end-start).sqrMagnitude < .00001f) return;
            traveler.SetPositionAndRotation(end, Quaternion.LookRotation(delta));
        }

        public void StepMovement(Vector2 axes, float dt)
        {
            if (Busy) return;
            if (axes.sqrMagnitude <= .01f) { FollowPath(dt); return; }
            StopWalking();
            Walk(Quaternion.Euler(0,Yaw,0)*new Vector3(axes.x,0,axes.y), Speed*dt);
        }

        void FollowPath(float dt)
        {
            if (corners == null) return;
            float budget = Speed * dt;
            while (corner < corners.Length && budget > 0)
            {
                // Follow the baked corridor in XZ. Re-projecting each visual foot position onto a
                // navmesh edge can select the adjacent polygon and stall on steep switchbacks.
                Vector3 delta = corners[corner] - traveler.position;
                delta.y = 0;
                float distance = delta.magnitude;
                if (distance > .0001f)
                {
                    float step = Mathf.Min(distance,budget);
                    traveler.SetPositionAndRotation(Ground(traveler.position+delta*(step/distance)),Quaternion.LookRotation(delta));
                    budget -= step;
                    if (step < distance) return;
                }
                corner++;
            }
            if (corner < corners.Length) return;
            var inspect = approach;
            StopWalking();
            if (inspect != null) Interact(inspect);
        }

        public void RefreshLocation()
        {
            Vector3 p = traveler.position;
            Nearby = null;
            float closest = Reach*Reach;
            foreach (var point in points)
            {
                float distance = (point.ground-p).sqrMagnitude;
                if (distance <= closest) { closest = distance; Nearby = point; }
            }
            float siteDistance = float.PositiveInfinity;
            foreach (var site in sites)
            {
                float d = (site.ground-p).sqrMagnitude;
                if (d < siteDistance) { siteDistance = d; LocalSite = site; }
            }
            if (insideEncounter != null && (insideEncounter.ground-p).sqrMagnitude > 9) insideEncounter = null;
        }

        public bool Interact(FieldPoint point)
        {
            if (Busy || point == null || (point.ground-traveler.position).sqrMagnitude > Reach*Reach) return false;
            StopWalking();
            Card = point;
            if (point.action == SiteAction.Clue) journal.Add(point.id);
            if (point.action == SiteAction.Encounter) insideEncounter = point;
            return true;
        }

        public bool ClickWorld(Ray ray)
        {
            if (Busy) return false;
            bool hitWorld=Physics.Raycast(ray,out var groundHit,tactical.farClipPlane,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            FieldPoint selected = null;
            float closest=hitWorld ? groundHit.distance : tactical.farClipPlane;
            for(int i=0;i<targets.Length;i++)
            {
                if (!targets[i].Raycast(ray,out var hit,closest)) continue;
                selected=points[i];
                closest=hit.distance;
            }
            if (selected != null && Interact(selected)) return true;
            if (selected == null && (!hitWorld || groundHit.collider!=groundCollider)) return false;
            return WalkTo(selected == null ? groundHit.point : selected.ground,selected);
        }

        public void CloseCard() { Card = null; Battle = null; }
        public bool StartBattle()
        {
            if (Card?.action != SiteAction.Encounter || Battle != null) return false;
            Battle = new BlackanvilSkirmish(Card.id,journal);
            return true;
        }

        public bool Board(Cable line)
        {
            if (Card?.action != SiteAction.Winch || (Card.site != line.west && Card.site != line.terminal)) return false;
            returning = Card.site == line.terminal;
            string arrival = returning ? line.west : line.terminal;
            rideStart = traveler.position;
            rideEnd = Array.Find(points,p=>p.action == SiteAction.Winch && p.site == arrival).ground;
            CloseCard();
            Riding = line;
            RideTime = 0;
            carriage.gameObject.SetActive(true);
            TickRide(0);
            return true;
        }

        public void TickRide(float dt)
        {
            if (Riding == null) return;
            RideTime = Mathf.Min(4, RideTime + dt);
            var samples = Riding.samples;
            float t = Mathf.Clamp01((RideTime-.32f)/3.36f);
            float sample = (returning ? 1-t : t)*(samples.Length-1);
            int i = Mathf.Min(Mathf.FloorToInt(sample),samples.Length-2);
            var along = Vector3.Lerp(Riding.Rail(i),Riding.Rail(i+1),sample-i) - Vector3.up*2.05f;
            var pos = Vector3.Lerp(rideStart,along,Mathf.SmoothStep(0,1,RideTime/.32f));
            pos = Vector3.Lerp(pos,rideEnd,Mathf.SmoothStep(0,1,(RideTime-3.68f)/.32f));
            var direction = Vector3.ProjectOnPlane(samples[i+1]-samples[i],Vector3.up)*(returning?-1:1);
            traveler.SetPositionAndRotation(pos,Quaternion.LookRotation(direction));
            carriage.SetPositionAndRotation(pos,traveler.rotation);
            if (RideTime < 4) return;
            traveler.position = Ground(rideEnd);
            Riding = null;
            carriage.gameObject.SetActive(false);
            RefreshLocation();
        }

        public void Orbit(float turn,float scroll)
        {
            Yaw = Mathf.Repeat(Yaw+turn,360);
            Distance = Mathf.Clamp(Distance-scroll, .55f, 38);
        }

        void PlaceCamera()
        {
            float t = Mathf.InverseLerp(.55f,27,Distance);
            Vector3 aim = traveler.position + Vector3.up*1.62f;
            float pitch = Mathf.Lerp(8,45,t);
            var rotation = Quaternion.Euler(pitch,Yaw,0);
            Vector3 eye = aim - rotation*Vector3.forward*Distance;
            // Protect the sightline as well as the eye when moving up the pit wall.
            for (int i = 1; i <= 6; i++)
            {
                float fraction = i/6f;
                var sample = Vector3.Lerp(aim,eye,fraction);
                eye.y += Mathf.Max(0,terrain.SampleHeight(sample)+terrain.GetPosition().y+.25f-sample.y)/fraction;
            }
            Vector3 back = eye-aim;
            if (Physics.SphereCast(aim,.13f,back.normalized,out var wall,back.magnitude,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                eye=aim+back.normalized*Mathf.Max(.22f,wall.distance-.08f);
            tactical.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
        }

        void Update()
        {
            float dt=Time.deltaTime;
            Step(new ExplorationInput {
                movement=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                    (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0)),
                pointer=Input.mousePosition,
                turn=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0),
                drag=Input.GetMouseButton(2)?Input.GetAxisRaw("Mouse X"):0, scroll=Input.mouseScrollDelta.y,
                use=Input.GetKeyDown(KeyCode.E),close=Input.GetKeyDown(KeyCode.Escape),click=Input.GetMouseButtonDown(0)
            },dt);
        }

        public void Step(ExplorationInput input,float elapsed)
        {
            if (input.close && Card != null) { CloseCard(); return; }
            if (Battle != null) { Battle.Tick(); return; }
            if (Card != null)
            {
                if (Card.action==SiteAction.Winch && input.use)
                    Board(Array.Find(cables,c=>c.terminal==Card.site || (c.west==Card.site && c.terminal=="15")));
                return;
            }
            float dt = Mathf.Min(elapsed,.1f);
            bool pointer = !hud.BlocksPointer(input.pointer);
            float turn = pointer ? input.drag*3 : 0;
            if (Nearby==null || input.turn<0) turn+=input.turn*85*dt;
            Orbit(turn,pointer ? input.scroll*1.6f : 0);
            if (Riding != null) { TickRide(elapsed); return; }
            StepMovement(input.movement,dt);
            RefreshLocation();
            if (input.use && Interact(Nearby)) return;
            if (pointer && input.click && ClickWorld(tactical.ScreenPointToRay(input.pointer))) return;
            if (!Busy)
                foreach (var p in points)
                    if (p.action == SiteAction.Encounter && p != insideEncounter && (p.ground-traveler.position).sqrMagnitude < 2.4f*2.4f)
                    { Interact(p); break; }
        }

        void LateUpdate() { if (ready) PlaceCamera(); }
        void OnDestroy() { if (nav.valid) nav.Remove(); }
    }
}
