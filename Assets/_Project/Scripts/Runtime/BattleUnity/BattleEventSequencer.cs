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
            public bool Optional;
            public float Deadline;
            public void ExpireOptional()
            {
                if(Optional && Spell && Time.unscaledTime > Deadline) UnityEngine.Object.Destroy(Spell.gameObject);
            }
            public readonly Dictionary<int,int> HitSlots = new Dictionary<int,int>();
            public bool Reached(int slot)
            {
                ExpireOptional();
                if(Optional && !Spell) return true;
                if (!Arrived[slot] && !Spell) throw new InvalidOperationException("Flight ended without impact: " + Skill.presentationId);
                return Arrived[slot];
            }
        }

        BattleDirector director;
        BattleVfxPlayer Vfx => director.Vfx;
        readonly List<SpellVisual> tails = new List<SpellVisual>();
        readonly Dictionary<string,(CoreSurface kind, GameObject root)> stamps = new Dictionary<string,(CoreSurface, GameObject)>();
        SkillPresentationSO strike;
        Sin.BattleVfx.Chapter2.Chapter2Registry foundry;
        readonly Dictionary<string,PresentationRecipe> recipes=new();
        readonly Dictionary<EnvironmentZone,(GameObject rune,TextMesh count)> zoneViews=new();
        Transform recipeRoot;
        Material RecipeMaterial=>strike.prefab.effectMaterial;
        internal void Audition(string id,string unit) {
            if(!recipes.TryGetValue(id,out var recipe) || !recipeRoot || !strike)return;
            var at=director.View(unit);if(!at)return;
            StartCoroutine(recipe.Play(recipeRoot,RecipeMaterial,at.position+Vector3.up,at.position,new[]{at.position},1));
        }
        void SyncZones() {
            var zones=director.Engine.State.Surfaces.Zones;
            foreach(var z in zoneViews.Keys.Where(z=>!zones.Contains(z)).ToArray()) {
                if(zoneViews[z].rune)Destroy(zoneViews[z].rune); zoneViews.Remove(z);
            }
            foreach(var z in zones) {
                if(!zoneViews.TryGetValue(z,out var view)) {
                    if(!recipes.TryGetValue(z.PresentationId,out var recipe))continue;
                    var rune=recipe.Rune(recipeRoot,World(z.Center),(float)z.Radius,RecipeMaterial);
                    var go=new GameObject("Countdown");go.transform.SetParent(rune.transform,false);go.transform.localPosition=Vector3.up*.47f;
                    var label=go.AddComponent<TextMesh>();label.anchor=TextAnchor.MiddleCenter;label.characterSize=.17f;label.fontSize=52;label.color=recipe.Tint;
                    if(Camera.main)go.transform.rotation=Camera.main.transform.rotation;
                    zoneViews[z]=view=(rune,label);
                }
                view.rune.transform.position=World(z.Center);
                view.count.text=z.Persistent?"∞":z.Remaining.ToString();
            }
        }
        bool playing;
        float lightsDone;
        public event Action<BattleEvent> Presented;

        public void Bind(BattleDirector owner)
        {
            director = owner;
            foundry = owner.Engine.State.EncounterId.StartsWith("encounter.ch2_",StringComparison.Ordinal)
                ? Resources.Load<BlackanvilBattles>("Combat/BlackanvilBindings").presentation : null;
            recipeRoot=new GameObject("Skill presentations").transform;recipeRoot.SetParent(transform,false);
            foreach(var skill in ((Newtonsoft.Json.Linq.JObject)owner.Engine.State.Pack.ToJson()["skills"]).Properties())
                if(skill.Value["recipe"] is Newtonsoft.Json.Linq.JObject r)recipes.Add(skill.Name,new PresentationRecipe(r));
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

        SkillPresentationSO Profile(string id)
        {
            var dedicated = Vfx.registry.Skill("vfx." + id);
            if (dedicated && dedicated.prefab) return dedicated;
            return id switch {
                "pitch_flask" or "pitch_arrow" => Vfx.registry.Skill("vfx.fireball"),
                "quicklime_pouch" or "lustral_wash" => Vfx.registry.Skill("vfx.water_dragon"),
                "tolling_bell" or "sin_transference" or "iron_seal" or "purple_toss" => Vfx.registry.Skill("vfx.purple_detonation"),
                "hunting_shot" or "snare_bolas" => Vfx.registry.Skill("vfx.chain_lightning"),
                _ => strike
            };
        }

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
            var cue = new Flight { Skill = skill, Optional = cast.PresentationId != "strike" && cast.PresentationId != "purple_toss" &&
                skill.presentationId != "vfx." + cast.PresentationId, Deadline = Time.unscaledTime + Mathf.Max(6f, skill.anticipationSeconds + skill.travelSeconds + 3f) };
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
                if (skill == strike) variant = SpellKind.Strike;
                if (skill.presentationId == "vfx.water_dragon") reach = Vector3.Distance(from,points[0]);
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
            if (!cue.Spell && cue.Optional) return cue;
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
                var animatedMoves=new HashSet<BattleEvent>();
                var shown = new float[events.Count];
                for (int i = 0; i < events.Count; i++) {
                    var e = events[i];
                    var target = e.TargetId == null ? null : director.View(e.TargetId);
                    switch (e.Kind) {
                        case "SkillCast": {
                            var foundrySpell=foundry ? foundry.Spell(e.PresentationId) : null;
                            if(foundrySpell) {
                                var point=World(e.Position.Value);
                                var rot=Quaternion.identity;
                                if(e.Detail==Blackanvil.Flood && e.Footprint.HasValue)rot=Quaternion.LookRotation(World(e.Footprint.Value.B)-point);
                                var fx=Instantiate(foundrySpell,point,rot,recipeRoot);
                                var playback=fx.GetComponent<Sin.BattleVfx.Chapter2.Chapter2Playback>();
                                if(playback && playback.bottle) {
                                    playback.launchOffset=fx.transform.InverseTransformPoint(Chest(e.SourceId,point));
                                    yield return new WaitForSeconds(Sin.BattleVfx.Chapter2.Chapter2Playback.FlaskImpact);
                                }
                                break;
                            }
                            if(recipes.TryGetValue(e.Detail,out var recipe)) {
                                if(recipe.InheritElement){
                                    var sacrifice=events.Skip(i+1).FirstOrDefault(ev=>ev.Cause==i && ev.Kind=="Despawn" && ev.Detail=="sacrifice");
                                    if(sacrifice!=null)recipe=recipe.ForElement(director.Engine.State.Unit(sacrifice.TargetId).Element);
                                }
                                var aim=World(e.Position.Value);var from=Chest(e.SourceId,aim);
                                var recipients=events.Skip(i+1).Where(ev=>ev.Kind!="ItemUsed" && ev.TargetId!=null &&
                                    (ev.Cause==i || AttackRoll(ev) && ev.SourceId==e.SourceId))
                                    .Select(ev=>director.View(ev.TargetId)).Where(t=>t).Select(t=>t.position).Distinct().ToArray();
                                var dash=recipe.Template=="DashStrike" ? events.Skip(i+1).FirstOrDefault(ev=>ev.Kind=="Move" && ev.TargetId==e.SourceId && ev.Path.Count>1):null;
                                if(dash!=null)animatedMoves.Add(dash);
                                yield return recipe.Play(recipeRoot,RecipeMaterial,from,aim,recipients,(float)(e.Footprint?.Radius??1.5),
                                    dash==null?null:director.View(e.SourceId),dash?.Path.Select(World).ToArray());break;
                            }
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
                            if (target && e.Path.Count > 1 && !animatedMoves.Contains(e)) yield return Move(target,e);
                            break;
                        case "Teleport":if(target && e.Position.HasValue)target.position=World(e.Position.Value);break;
                        case "ZoneCreated": SyncZones();break;
                        case "ZoneExpired":
                            if(e.PresentationId!=null && recipes.TryGetValue(e.PresentationId,out var expired)) {
                                var p=World(e.Position.Value);yield return expired.Play(recipeRoot,RecipeMaterial,p,p,Array.Empty<Vector3>(),(float)e.Footprint.Value.Radius);
                            }
                            SyncZones();break;
                        case "Summon":director.EnsureSummonView(e.TargetId);break;
                        case "Despawn":director.RemoveSummonView(e.TargetId);break;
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
                while (tails.Exists(spell => spell) || HitstopController.IsHolding || Time.unscaledTime < lightsDone) {
                    foreach (var flight in casts.Values) flight.ExpireOptional();
                    yield return null;
                }
                tails.RemoveAll(spell => casts.Values.Any(f => f.Optional && ReferenceEquals(f.Spell,spell)));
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
            SyncZones();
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
            var prefab = foundry ? foundry.Surface(node.Kind.ToString()) : null;
            var profile = prefab ? null : Vfx.registry.Surface((VisualSurface)Enum.Parse(typeof(VisualSurface),node.Kind.ToString()));
            if (!prefab && (!profile || !profile.decalMaterial)) throw new InvalidOperationException("Missing surface decal: " + node.Kind);
            var root = new GameObject(id + " / " + node.Kind);
            root.transform.SetParent(transform,false); stamps.Add(id,(node.Kind,root));
            var s = node.Shape; var a = World(s.A); var b = World(s.B);
            int segments = Mathf.CeilToInt((float)Vec3.DistanceXZ(s.A,s.B) / (float)s.Radius);
            for (int j = 0; j <= segments; j++) {
                var p = Vector3.Lerp(a,b,segments == 0 ? 0 : j/(float)segments);
                var normal = Vector3.up;
                if (Physics.Raycast(p + Vector3.up*3,Vector3.down,out var hit,8,Vfx.groundMask,QueryTriggerInteraction.Ignore)) { p = hit.point; normal = hit.normal; }
                if (prefab) {
                    var stamp=Instantiate(prefab,p,Quaternion.FromToRotation(Vector3.up,normal),root.transform);
                    var decal=stamp.GetComponentInChildren<UnityEngine.Rendering.Universal.DecalProjector>();
                    var size=decal.size; size.x=size.y=2*(float)s.Radius; decal.size=size;
                } else SurfaceStamp.Spawn(profile,root.transform,p,normal,2*(float)s.Radius,persistent:true);
            }
        }
        public void Clear()
        {
            StopAllCoroutines();recipes.Clear();zoneViews.Clear();if(recipeRoot)Destroy(recipeRoot.gameObject);recipeRoot=null;
            foreach (var stamp in stamps.Values) if (stamp.root) Destroy(stamp.root);
            stamps.Clear();
            foreach (var spell in tails) if (spell) Destroy(spell.gameObject);
            tails.Clear();
            if (strike) Destroy(strike);
            strike = null; lightsDone = 0; playing = false;
        }
        void OnDestroy() => Clear();
    }
}
