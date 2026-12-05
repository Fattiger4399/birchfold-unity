using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using Sin.BattleHud;
using Sin.BattleVfx;
using UnityEngine;
using UnityEngine.UIElements;
using static Sin.BattleUnity.UnitySpatialQuery;

namespace Sin.BattleUnity
{
    public sealed class BattleCombatInput : MonoBehaviour
    {
        BattleDirector director;
        BattleEngine engine;
        BattleHudState data;
        Camera cam;
        VisualElement host;
        BattleHudView hud;
        Func<Vector2, bool> investigationBlocks;
        GroundAimIndicator line, ring;
        UnitState actor;
        int slot, openedFrame = -1, hudPressFrame = -1;
        long window = -1;
        float nextHover;
        int groundMask;
        bool shown, hasAim;
        string lastTarget;
        Vector3 lastPoint;
        bool lastGround;
        int lastMp;
        double lastMeters;

        public void Bind(BattleDirector director, UIDocument doc, VisualTreeAsset layout, Camera cam, Func<Vector2, bool> investigationBlocks)
        {
            if (!director || !doc || !cam || !layout || doc.rootVisualElement == null) throw new ArgumentException("Battle input requires a camera and the live exploration UIDocument and battle layout.");
            this.director = director;
            this.cam = cam;
            this.investigationBlocks = investigationBlocks ?? throw new ArgumentNullException(nameof(investigationBlocks));
            groundMask = LayerMask.GetMask("Terrain", "WalkableFloor");
            host = new VisualElement { name = "battleHudHost", pickingMode = PickingMode.Ignore };
            doc.rootVisualElement.Add(host);
            host.StretchToParentSize();
            var seal = doc.rootVisualElement.Q<Label>("progressSeal");
            if (seal != null) host.style.unityFontDefinition = seal.style.unityFontDefinition;
            hud = new BattleHudView(host, layout, useGlobalHotkeys: true);
            hud.SkillRequested += Select;
            hud.EndRequested += EndTurn;
            // Keep the click consumed even if a button redraws or hides its subtree in this frame.
            host.RegisterCallback<PointerDownEvent>(e => { if (hud.IsPointerOverHud(e.position)) hudPressFrame = Time.frameCount; }, TrickleDown.TrickleDown);
            host.RegisterCallback<PointerUpEvent>(e => { if (hud.IsPointerOverHud(e.position)) hudPressFrame = Time.frameCount; }, TrickleDown.TrickleDown);
            GroundAimIndicator Guide(string name)
            {
                var obj = new GameObject(name);
                obj.transform.SetParent(transform, false);
                obj.SetActive(false);
                return obj.AddComponent<GroundAimIndicator>();
            }
            line = Guide("Battle aim");
            ring = Guide("Battle footprint");
            Refresh();
        }

        public static Vector2 PanelPoint(IPanel panel, Vector2 screenPoint) => RuntimePanelUtils.ScreenToPanel(panel,
            new Vector2(screenPoint.x, Screen.height - screenPoint.y));

        public bool BlocksWorldInput(Vector2 screenPoint) => hudPressFrame == Time.frameCount || investigationBlocks?.Invoke(screenPoint) == true ||
            (shown && (host?.panel == null || hud.IsPointerOverHud(PanelPoint(host.panel, screenPoint))));

        bool Waiting => director && director.Mode == BattleMode.WaitingPlayerInput && director.Engine?.AwaitingCommand == true;
        bool Accepting => Waiting && Time.frameCount != openedFrame;

        public void Refresh()
        {
            if (hud == null) return;
            shown = director.Mode != BattleMode.Exploring && director.Engine != null;
            host.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            ClearAim();
            if (!shown) { engine = null; actor = null; slot = 0; window = -1; return; }
            if (engine != director.Engine) { engine = director.Engine; data = new BattleHudState(engine.State.Pack); }
            actor = engine.State.Unit(engine.ActiveUnitId ?? "protagonist");
            if (!Waiting || engine.Window != window) { slot = 0; if (Waiting) openedFrame = Time.frameCount; }
            window = Waiting ? engine.Window : -1;
            Render();
        }

        public int Page => data?.Page??0;
        public int PageCount => data==null || actor==null?1:data.Pages(actor);
        public void SetPage(int page) {
            if(data==null || actor==null)return;
            data.Page=Math.Clamp(page,0,PageCount-1);slot=0;ClearAim();Render();
        }
        void Render()
        {
            hud.Render(data.Snapshot(engine, actor, slot, Waiting));
            host.Q<Button>("endAction").SetEnabled(Waiting);
        }

        void Select(int requested)
        {
            if (!Accepting || requested != 0 && !BattleHudState.Available(actor, data.Skill(actor, requested))) return;
            slot = requested;
            ClearAim();
            nextHover = 0;
            Render();
        }

        void EndTurn()
        {
            if (Accepting) director.Submit(new EndTurnCommand(actor.Id, engine.Window));
        }

        void ClearAim()
        {
            if (!hasAim) return;
            hasAim = false;
            line.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
            hud.AimReadout(null, default);
            hud.RenderPreview(null);
        }

        void Update()
        {
            if (!Accepting || hud == null) return;
            if (Input.GetKeyDown(KeyCode.Space)) { EndTurn(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { Select(0); return; }
            for (int i = 1; i <= BattleHudSnapshot.SlotCount; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + i))) Select(i);
            Vector2 mouse = Input.mousePosition;
            if (!cam.pixelRect.Contains(mouse) || BlocksWorldInput(mouse)) { ClearAim(); return; }
            bool click = Input.GetMouseButtonDown(0);
            if (!click && Time.unscaledTime < nextHover) return;
            nextHover = Time.unscaledTime + .09f;
            if (!Pick(mouse, out var point, out var target, out bool ground)) { ClearAim(); return; }
            if (!click && hasAim && (point - lastPoint).sqrMagnitude < .0004f && target == lastTarget && ground == lastGround && lastMp == actor.MP && lastMeters == actor.MoveMeters) return;
            hasAim = true; lastPoint = point; lastTarget = target; lastGround = ground;
            lastMp = actor.MP; lastMeters = actor.MoveMeters;
            JToken skill = data.Skill(actor, slot);
            IBattleCommand cmd = slot == 0 ? new MoveCommand(actor.Id, Core(point), engine.Window) :
                new CastSkillCommand(actor.Id, (string)skill["id"], Core(point), engine.Window, target);
            var plan = engine.PreviewCommand(cmd);
            bool legal = plan.Legal && ground;
            if (click && legal) { ClearAim(); director.Submit(cmd); return; }
            DrawAim(skill, plan, point, target, ground, PanelPoint(host.panel, mouse));
        }

        bool Pick(Vector2 mouse, out Vector3 point, out string target, out bool ground)
        {
            point = default; target = null; ground = false;
            // Ignore non-unit triggers (investigation zones, building occupancy), never pick through a solid obstacle.
            foreach (var hit in Physics.RaycastAll(cam.ScreenPointToRay(mouse), cam.farClipPlane, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide).OrderBy(h => h.distance))
            {
                var view = hit.collider.GetComponentInParent<BattleUnitView>();
                if (view != null)
                {
                    var unit = engine.State.Units.FirstOrDefault(u => u.Id == view.Id);
                    if (unit == null || !unit.Alive || unit.Dying && (bool?)data.Skill(actor,slot)?["dyingOnly"]!=true) continue;
                    point = World(unit.Position); target = unit.Id; ground = slot != 0;
                    return true;
                }
                if (hit.collider.isTrigger) continue;
                point = hit.point;
                ground = hit.collider is TerrainCollider || (groundMask & (1 << hit.collider.gameObject.layer)) != 0;
                if (ground && slot == 0)
                {
                    ground = director.Spatial.TrySnap(point, .65f, out var snap) &&
                        Vector2.Distance(new Vector2(point.x, point.z), new Vector2(snap.x, snap.z)) <= .24f;
                    if (ground) point = snap;
                }
                return true;
            }
            return false;
        }

        static Vector3 OnTerrain(Vector3 p)
        {
            var terrain = Terrain.activeTerrain;
            if (terrain) p.y = terrain.GetPosition().y + terrain.SampleHeight(p);
            return p;
        }

        void DrawAim(JToken skill, PreviewResult plan, Vector3 point, string target, bool ground, Vector2 panelPoint)
        {
            bool move = skill == null, legal = plan.Legal && ground;
            var origin = World(actor.Position);
            double reach = move ? actor.MoveMeters : BattleEngine.SkillRange(actor,skill);
            double distance = move && plan.Path.Count > 0 ? plan.MoveCost : Vec3.DistanceXZ(actor.Position, Core(point));
            string shape = (string)skill?["shape"];
            if ((shape == "Melee" || shape == "Single" || shape == "Chain") && target != null) distance -= actor.Radius + engine.State.Unit(target).Radius;
            bool outside = ground && !legal && distance > reach + .0001;
            Color color = legal ? new Color(.35f, 1f, .72f) : outside ? new Color(1f, .67f, .13f) : new Color(1f, .22f, .2f);
            string hint = legal ? "" : !ground ? "不可落点" : outside ? "超出范围" : plan.Error == "skill.resource" ? "资源不足" : plan.Error == "target.required" ? "需要单位目标" : "不可达 / 被阻挡";
            string metres = move && plan.Path.Count > 0 ? $"{plan.MoveCost:0.0} / {actor.MoveMeters:0.0} m" : "";
            hud.AimReadout((metres + "  " + hint).Trim(), panelPoint);
            hud.RenderPreview(legal && !move ? data.Tooltip(engine.State, actor, plan, target) : null);
            line.gameObject.SetActive(true); ring.gameObject.SetActive(false);
            var material = director.Vfx.registry.Skill("vfx.water_dragon").prefab.effectMaterial;
            Vector3 chest = origin + Vector3.up * 1.15f;
            if (move)
            {
                if (plan.Path.Count >= 2) line.DrawPath(plan.Path.Select(v => World(v) + Vector3.up * .09f).ToArray(), material, color, true);
                else line.Draw(AimShape.Circle, origin, point, point, .35f, material, color);
            }
            else if (shape == "Capsule")
            {
                float length = plan.Footprint is SpatialShape footprint ? (float)Vec3.DistanceXZ(footprint.A, footprint.B) : (float)skill["length"];
                line.Draw(AimShape.Channel, origin, point, origin, 0, material, color, OnTerrain, length);
            }
            else if (shape == "Circle")
            {
                line.Draw((string)skill["trajectory"]=="Parabolic" ? AimShape.Arc : AimShape.Channel, chest, point + Vector3.up * .12f, point, 0, material, color);
                ring.gameObject.SetActive(true);
                ring.Draw(AimShape.Circle, origin, point, point, (float)skill["radius"], material, color, OnTerrain);
            }
            else
            {
                var ends = plan.DirectTargets.Count > 0 ? plan.DirectTargets.Select(id => World(engine.State.Unit(id).Position) + Vector3.up * 1.15f) : new[] { point + Vector3.up * 1.15f };
                line.DrawPath(new[] { chest }.Concat(ends).ToArray(), material, color, false);
            }
        }

        void OnDestroy()
        {
            hud?.Dispose();
            host?.RemoveFromHierarchy();
            if (line) Destroy(line.gameObject);
            if (ring) Destroy(ring.gameObject);
        }
    }
}
