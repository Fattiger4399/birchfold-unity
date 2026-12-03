using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Sin.BattleCore;
using Sin.BattleVfx;
using UnityEngine;
using CoreSurface = Sin.BattleCore.SurfaceKind;
using VisualSurface = Sin.BattleVfx.SurfaceKind;

namespace Sin.BattleUnity
{
    public sealed class BattleEventSequencer : MonoBehaviour
    {
        sealed class Flight
        {
            public SpellVisual Spell;
            public SkillPresentationSO Skill;
            public bool[] Arrived;
            public readonly Dictionary<int,int> HitSlots = new Dictionary<int,int>();
            public bool Reached(int slot)
            {
                if (!Arrived[slot] && !Spell) throw new InvalidOperationException("Flight ended without impact: " + Skill.presentationId);
                return Arrived[slot];
            }
        }

        BattleDirector director;
        BattleVfxPlayer Vfx => director.Vfx;
        readonly List<SpellVisual> tails = new List<SpellVisual>();
        readonly Dictionary<string,(CoreSurface kind, GameObject root)> stamps = new Dictionary<string,(CoreSurface, GameObject)>();
        SkillPresentationSO strike;
        bool playing;
        float lightsDone;
        public event Action<BattleEvent> Presented;

        public void Bind(BattleDirector owner)
        {
            director = owner;
            if (!owner.Vfx || !owner.Vfx.registry) throw new InvalidOperationException("Missing BattleVFX registry");
            foreach (var id in new[]{"vfx.fireball", "vfx.water_dragon", "vfx.chain_lightning", "vfx.purple_detonation"})
                if (!Vfx.registry.Skill(id) || !Vfx.registry.Skill(id).prefab) throw new InvalidOperationException("Missing spell: " + id);
            if (!strike) {
                strike = ScriptableObject.CreateInstance<SkillPresentationSO>();
                strike.presentationId = "strike";
                strike.prefab = Vfx.registry.Skill("vfx.fireball").prefab;
                strike.lightColor = new Color(1,.84f,.67f);
                strike.lightRange = 3;
            }
        }

        static Vector3 World(Vec3 p) => new Vector3((float)p.X,(float)p.Y,(float)p.Z);
        static Vec3 Core(Vector3 p) => new Vec3(p.x,p.y,p.z);
        static bool AttackRoll(BattleEvent e) => e.Kind == "Hit" || e.Kind == "Crit" || e.Kind == "Miss";
        Vector3 Chest(string id, Vector3 fallback) => director.View(id) is Transform t && t ? t.position + Vector3.up * 1.15f : fallback;

        SkillPresentationSO Profile(string id) => id == "strike" ? strike : Vfx.registry.Skill("vfx." + (id == "purple_toss" ? "purple_detonation" : id));

        Flight Launch(IReadOnlyList<BattleEvent> batch, int index)
        {
            var cast = batch[index];
            var skill = Profile(cast.PresentationId);
            if (!skill) throw new InvalidOperationException("Unknown battle presentation: " + cast.PresentationId);
            var aim = World(cast.Position.Value);
            var from = Chest(cast.SourceId,aim);
            var caster = director.View(cast.SourceId);
            director.Focus(aim,cast.PresentationId != "strike");
            Face(caster, aim - from);
            var cue = new Flight { Skill = skill };
            var points = new List<Vector3>();
            SpellKind? variant = null;
            float? reach = null;
            bool chain = cast.PresentationId == "chain_lightning", water = cast.PresentationId == "water_dragon";
            if (water) {
                var footprint = cast.Footprint.Value;
                var end = World(footprint.B); end.y = from.y;
                points.Add(end); reach = Vector3.Distance(from,end);
            } else if (!chain) {
                bool ground = cast.Footprint?.Kind == ShapeKind.Circle && cast.PresentationId != "strike";
                points.Add(aim + Vector3.up * (ground ? .12f : 1.15f));
                if (cast.PresentationId == "strike") variant = SpellKind.Strike;
                if (cast.PresentationId == "purple_toss") variant = ground ? SpellKind.PurpleToss : SpellKind.CorrosiveLash;
            }
            for (int j = index+1; j < batch.Count; j++) {
                var e = batch[j];
                if (e.Cause != index || !AttackRoll(e)) continue;
                cue.HitSlots.Add(j,water || chain ? points.Count : 0);
                if (water || chain) points.Add(Chest(e.TargetId,aim));
            }
            if (points.Count == 0) points.Add(aim + Vector3.up * 1.15f);
            cue.Arrived = new bool[points.Count];
            cue.Spell = Vfx.Fly(skill,from,points.ToArray(),i => cue.Arrived[i] = true,variant,reach);
            if (!cue.Spell) throw new InvalidOperationException("Unable to play " + skill.presentationId);
            tails.Add(cue.Spell);
            return cue;
        }

        public IEnumerator Play(StepResult batch)
        {
            if (playing) throw new InvalidOperationException("Battle event batch already playing");
            playing = true;
            try {
                var events = batch.Events;
                var casts = new Dictionary<int,Flight>();
                var shown = new float[events.Count];
                for (int i = 0; i < events.Count; i++) {
                    var e = events[i];
                    var target = e.TargetId == null ? null : director.View(e.TargetId);
                    switch (e.Kind) {
                        case "SkillCast": {
                            var cue = Launch(events,i); casts.Add(i,cue);
                            if (cue.HitSlots.Count == 0) {
                                while (!cue.Reached(0)) yield return null;
                                Light(cue.Skill,World(e.Position.Value));
                            }
                            break;
                        }
                        case "Hit": case "Crit": case "Miss": {
                            var profile = strike;
                            if (casts.TryGetValue(e.Cause ?? -1,out var cue) && cue.HitSlots.TryGetValue(i,out var slot)) {
                                while (!cue.Reached(slot)) yield return null;
                                profile = cue.Skill;
                            }
                            if (target && e.Kind != "Miss") Impact(profile,target);
                            break;
                        }
                        case "Damage":
                            if (target && e.Amount > 0 && !(e.Cause is int cause && AttackRoll(events[cause])))
                                Impact(e.Detail == "lightning" ? Profile("chain_lightning") : e.Detail == "fire" ? Profile("fireball") : strike,target);
                            break;
                        case "Move": case "Displace":
                            if (target && e.Path.Count > 1) yield return Move(target,e);
                            break;
                        case "Surface": SyncIds(e.SurfaceIds); break;
                        case "Reaction": {
                            // Surface.Cause points to the actual last main hit (or the cast for an empty footprint).
                            int parent = e.Cause.Value, hit = events[parent].Cause ?? parent;
                            float due = shown[hit] + .15f;
                            while (Time.unscaledTime < due) yield return null;
                            var at = World(e.Position.Value);
                            var skill = Profile(e.Detail == "explode" ? "purple_toss" : e.Detail == "electrify" ? "chain_lightning" : e.Detail == "ignite" ? "fireball" : "water_dragon");
                            SyncIds(e.SurfaceIds);
                            if (e.Detail == "explode") {
                                tails.Add(Vfx.Fly(skill,at,new[]{at},null,SpellKind.DetonationWave));
                            } else SpellParticles.Burst(at + Vector3.up*.12f,Vector3.up,skill.lightColor,15,skill.prefab.effectMaterial);
                            Light(skill,at);
                            break;
                        }
                    }
                    shown[i] = Time.unscaledTime;
                    Presented?.Invoke(e);
                }
                SyncSurfaces(); // Round-end expiration, suppression recovery and static water restoration have no separate event.
                while (tails.Exists(spell => spell) || HitstopController.IsHolding || Time.unscaledTime < lightsDone) yield return null;
                // Unity defers Destroy; the managed completion flag survives the end of the visual's GameObject.
                if (tails.Exists(spell => ReferenceEquals(spell,null) || !spell.Completed)) throw new InvalidOperationException("A spell ended before its final beat");
                tails.Clear();
            } finally { playing = false; }
        }

        void Impact(SkillPresentationSO profile, Transform target)
        {
            Vfx.ShowImpact(profile,target.position + Vector3.up * 1.15f,target,combat:true);
            lightsDone = Time.unscaledTime + .28f;
        }
        void Light(SkillPresentationSO profile, Vector3 at)
        {
            DynamicLightFlash.Spawn(Vfx.transform,at + Vector3.up*.4f,profile);
            lightsDone = Time.unscaledTime + .28f;
        }
        static void Face(Transform unit, Vector3 direction)
        {
            direction.y = 0;
            if (unit && direction.sqrMagnitude > .00001f) unit.rotation = Quaternion.LookRotation(direction);
        }
        IEnumerator Move(Transform unit, BattleEvent e)
        {
            float dust = .5f;
            var material = strike.prefab.effectMaterial;
            for (int i = 1; i < e.Path.Count; i++) {
                var next = World(e.Path[i]);
                if (e.Kind == "Move") Face(unit,next-unit.position);
                while (unit.position != next) {
                    var p = Vector3.MoveTowards(unit.position,next,Time.deltaTime * (e.Kind == "Displace" ? 18 : 6));
                    dust += Vector3.Distance(unit.position,p); unit.position = p;
                    if (dust >= .5f) {
                        dust = 0;
                        bool wet = director.Engine.State.Surfaces.At(Core(p)).Any(n=>n.Kind==CoreSurface.Water || n.Kind==CoreSurface.ElectrifiedWater);
                        SpellParticles.Burst(p + Vector3.up*.055f,Vector3.up,wet ? new Color(.45f,.85f,1) : new Color(.54f,.40f,.25f),wet ? 6 : 3,material);
                    }
                    yield return null;
                }
            }
        }

        void SyncIds(IReadOnlyList<string> ids)
        {
            if (ids.Count == 0) return;
            var graph = director.Engine.State.Surfaces.Nodes;
            foreach (string id in ids) SyncNode(id,graph.FirstOrDefault(n=>n.Id==id));
        }
        public void SyncSurfaces()
        {
            var nodes = director.Engine.State.Surfaces.Nodes;
            foreach (var n in nodes) SyncNode(n.Id,n);
            foreach (var id in stamps.Keys.Where(id=>!nodes.Any(n=>n.Id==id)).ToArray()) SyncNode(id,null);
        }
        void SyncNode(string id, SurfaceNode node)
        {
            bool active = node != null && node.SuppressedTurns == 0;
            if (stamps.TryGetValue(id,out var previous)) {
                if (active && previous.kind == node.Kind) return;
                previous.root.SetActive(false); Destroy(previous.root); stamps.Remove(id);
            }
            if (!active) return;
            var profile = Vfx.registry.Surface((VisualSurface)Enum.Parse(typeof(VisualSurface),node.Kind.ToString()));
            if (!profile || !profile.decalMaterial) throw new InvalidOperationException("Missing surface decal: " + node.Kind);
            var root = new GameObject(id + " / " + node.Kind);
            root.transform.SetParent(transform,false); stamps.Add(id,(node.Kind,root));
            var s = node.Shape; var a = World(s.A); var b = World(s.B);
            int segments = Mathf.CeilToInt((float)Vec3.DistanceXZ(s.A,s.B) / (float)s.Radius);
            for (int j = 0; j <= segments; j++) {
                var p = Vector3.Lerp(a,b,segments == 0 ? 0 : j/(float)segments);
                var normal = Vector3.up;
                if (Physics.Raycast(p + Vector3.up*3,Vector3.down,out var hit,8,Vfx.groundMask,QueryTriggerInteraction.Ignore)) { p = hit.point; normal = hit.normal; }
                SurfaceStamp.Spawn(profile,root.transform,p,normal,2*(float)s.Radius,persistent:true);
            }
        }
        public void Clear()
        {
            foreach (var stamp in stamps.Values) if (stamp.root) Destroy(stamp.root);
            stamps.Clear();
            foreach (var spell in tails) if (spell) Destroy(spell.gameObject);
            tails.Clear();
            if (strike) Destroy(strike);
            strike = null; lightsDone = 0;
        }
        void OnDestroy() => Clear();
    }
}
