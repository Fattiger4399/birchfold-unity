using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class BattleEngine
    {
        internal sealed class CastPlan
        {
            internal JObject Skill;
            internal SpatialShape Shape;
            internal Vec3 Aim;
            internal List<UnitState> Targets = new List<UnitState>();
            internal HashSet<string> Missed = new HashSet<string>(StringComparer.Ordinal);
            internal UnitState LastHit, ItemRecipient;
            internal double LastDisplacement, LastDamage, SacrificeLevel, SacrificeHp;
            internal int Sacrificed,HitCount,RandomBounceRolls;
            internal string SacrificeElement;
            internal int? Cause, LastImpact;
            internal double Level=1;
            internal int ShadowCharge;
            internal JObject Weapon, Item;
            internal double DamageFactor=1;
            internal int? DebuffDuration;
            internal bool ForceSaveFail;
            internal bool LastCritical;
            internal double BlockBonus;
            internal bool? InheritedHit,InheritedCrit;
            internal double InitialDistance;
            internal int? AvoidBelowLevel;
            internal bool AvoidAdvantage;
            internal Vec3 DirectionAim;
            internal readonly List<JObject> Invoked=new List<JObject>();
        }
        static readonly HashSet<string> DamageTypes=new HashSet<string>("slash pierce blunt fire cold lightning arcane shadow holy water".Split(' '),StringComparer.Ordinal);
        readonly ProcessStack processes=new ProcessStack();
        CastPlan currentCast;
        static SpatialUnit Spatial(UnitState u) => new SpatialUnit(u.Id,u.Position,u.Radius,u.HasStatus("Wet"),u.HasStatus("Burning"));
        UnitState ById(string id) => id==null ? null : State.Units.FirstOrDefault(u=>u.Id==id);
        bool Visible(Vec3 from, Vec3 to,TrajectoryType type) => (type!=TrajectoryType.Linear || !State.Surfaces.BlocksLinear(from,to)) && spatial.CheckLineOfSight(from,to,type);
        double Distance(UnitState u,UnitState v) => spatial.GetEdgeToEdgeDistance(Spatial(u),Spatial(v));
        static Vec3 Direction(Vec3 a,Vec3 b) { double len=Vec3.DistanceXZ(a,b); return len==0 ? default : new Vec3((b.X-a.X)/len,0,(b.Z-a.Z)/len); }
        static PreviewResult Invalid(string why) => new PreviewResult {Error=why};
        static bool Living(UnitState u) => u!=null && u.Alive && !u.Dying;
        PreviewResult Plan(IBattleCommand command,UnitState actor)
        {
            if (command is MoveCommand move) {
                if(actor.HasFlag("noMoving")) return Invalid("move.disabled");
                if(actor.HasFlag("blinkMove")){
                    var blink=actor.Statuses.First(st=>pack.Statuses[st.Id]["flags"]?.Values<string>().Contains("blinkMove")==true);
                    var toPoint=spatial.ClampDisplacement(move.Destination,move.Destination,actor.Radius);
                    double metres=Vec3.DistanceXZ(actor.Position,toPoint);
                    if(metres<=0 || metres>actor.MoveMeters || !BlinkAllowed(actor.Position,toPoint,blink.Level))return Invalid("move.unreachable");
                    return new PreviewResult{Path=new[]{actor.Position,toPoint},MoveCost=metres};
                }
                var path=spatial.CalculateMovePath(actor.Position,move.Destination);
                if(path==null || !path.Complete || !path.Points[0].Equals(actor.Position) || path.Meters<=0 || Vec3.Distance(path.Points.Last(),move.Destination)>.01) return Invalid("move.unreachable");
                if(path.Samples().Any(p=>BlockedBySummon(actor,p.Position)))return Invalid("move.obstacle");
                if(path.Meters>actor.MoveMeters+1e-8) return new PreviewResult { Error="move.unreachable", Path=path.Points, MoveCost=path.Meters };
                var terrain=new List<SurfaceNode>();var opponents=new HashSet<string>();var here=actor.Position;
                foreach(var p in path.Samples()) {terrain.AddRange(State.Surfaces.At(p.Position));foreach(var enemy in Opportunities(actor,here,p.Position))opponents.Add(enemy.Id);here=p.Position;}
                var effects=terrain.Select(n=>n.Kind.ToString()).Distinct().ToList();if(opponents.Count>0 && !FreeDisengage(actor))effects.Add("opportunity");
                return new PreviewResult {Path=path.Points,MoveCost=path.Meters,SurfaceIds=terrain.Select(n=>n.Id).Distinct().ToArray(),Reactions=effects,Targets=opponents.OrderBy(id=>id,StringComparer.Ordinal).ToArray()};
            }
            var cast=(CastSkillCommand)command;
            if(cast.SkillId==null || !(pack.Skills[cast.SkillId] is JObject s) || !actor.Def.Skills.Values<string>().Contains(cast.SkillId)) return Invalid("skill.unknown");
            var gate = cast.SkillId == Blackanvil.Flood ? pack.Encounters[State.EncounterId]["sluice"] : null;
            if (cast.SkillId == Blackanvil.Flood && (gate == null || Vec3.DistanceXZ(actor.Position, GatePoint(gate["handle"])) > (double)gate["reach"])) return Invalid("sluice.outOfReach");
            if (cast.SkillId == Blackanvil.Whistle && ById(cast.TargetId)?.HasStatus("WrathShield") != true) return Invalid("wrath.noShield");
            if(!actor.FormAllows(s))return Invalid("skill.prerequisite");
            string pool=(string)s["actionKind"];
            if(pool!="primary" && pool!="secondary" && !(pool=="reaction" && State.EncounterId=="encounter.battle_gym" && s["skill_code"]!=null) || !CanPay(actor,s,pool)) return Invalid("skill.resource");
            bool self=(string)s["targetSide"]=="self";
            bool Eligible(UnitState u)=>u!=null && u.Alive && ((bool?)s["dyingOnly"]==true ? u.Dying : !u.Dying);
            var aim=self || (bool?)s["casterCentered"]==true ? actor.Position : cast.Aim; var to=self ? actor : ById(cast.TargetId); if(cast.TargetId!=null && !Eligible(to)) return Invalid("target.invalid");
            double range=SkillRange(actor,s); string kind=(string)s["shape"]; var traj=(TrajectoryType)Enum.Parse(typeof(TrajectoryType),(string)s["trajectory"]);
            if (gate != null) aim = GatePoint(gate["outlet"]);
            var plan=new CastPlan { Skill=s,Aim=aim,DirectionAim=cast.Aim,Level=actor.EffectiveLevel(s) }; var from=actor.Position;
            // Single resolves exactly one living unit using the same edge range as Melee.
            var item=CastItem(actor,s);
            int extraTargets=ItemAdjustment(actor,s,"extraTargets");
            if(extraTargets>0)kind="Circle";
            bool targeted=kind=="Melee" || kind=="Chain" || kind=="Single";
            bool CorrectSide(UnitState unit) => (string)s["targetSide"] switch {
                "self" => unit==actor, "ally" => unit.FactionId == actor.FactionId,
                "enemy" => State.Hostility.IsHostile(actor.FactionId, unit.FactionId), _ => true
            };
            if(targeted && to==null) to=State.Units.Where(u=>Eligible(u) && (u!=actor || s["skill_code"]!=null && ((string)s["targetSide"]=="ally" || (string)s["targetSide"]=="all")) && CorrectSide(u) && Vec3.DistanceXZ(aim,u.Position)<=u.Radius+.01).OrderBy(u=>Vec3.DistanceXZ((bool?)s["casterCentered"]==true?from:aim,u.Position)).ThenBy(u=>u.Id,StringComparer.Ordinal).FirstOrDefault();
            if(targeted && (to==null || to==actor && !self && (s["skill_code"]==null || (string)s["targetSide"]!="ally" && (string)s["targetSide"]!="all"))) return Invalid("target.required");
            if(targeted && to!=null && to!=actor && to.HasFlag("hidden") && actor.Stat("SEE_HIDDEN")<=0 && s["tags"]?.Values<string>().Contains("reveal")!=true)return Invalid("target.hidden");
            if(targeted && !CorrectSide(to)) return Invalid("target.side");
            if(actor.Statuses.Any(st=>{var rule=pack.Statuses[st.Id];var tags=s["tags"] as JArray;
                return rule["requiredTags"] is JArray allow && !allow.Values<string>().Any(t=>tags?.Values<string>().Contains(t)==true || t=="movement" && s["steps"].Any(step=>(string)step["op"]=="move")) && !s["steps"].Any(step=>(string)step["op"]=="endPhase") ||
                    rule["forbiddenTags"] is JArray forbid && forbid.Values<string>().Any(t=>tags?.Values<string>().Contains(t)==true);}))return Invalid("skill.prerequisite");
            if(s["requires"] is JToken requirement && !Expr.Bool(requirement,EnvironmentFor(actor,to??actor,null,plan)))return Invalid("skill.prerequisite");
            if(targeted) aim=plan.Aim=to.Position;
            plan.InitialDistance=to==null?Vec3.DistanceXZ(from,aim):Distance(actor,to);
            if((targeted ? Distance(actor,to) : Vec3.DistanceXZ(from,aim))>range+1e-8 || !Visible(from,aim,traj)) return Invalid("target.blocked");
            var all=State.Units.Where(u=>Eligible(u) && (u==actor || !targeted || !u.HasFlag("hidden") || actor.Stat("SEE_HIDDEN")>0 || s["tags"]?.Values<string>().Contains("reveal")==true)).Select(Spatial).ToArray();
            switch(kind) {
                case "Single": case "Melee": plan.Shape=SpatialShape.Circle(aim,0); plan.Targets.Add(to); break;
                case "Chain":
                    plan.Shape=SpatialShape.Chain(from,range,(double)s["bounceRange"],(int)s["bounces"]); plan.Targets.Add(to);
                    var bounceRng=(bool?)s["randomBounces"]==true ? new BattleRng(rng.State) : null;
                    int maxHits=s["targetCapacity"]==null ? 1+plan.Shape.Bounces : Count(Expr.Number(s["targetCapacity"],EnvironmentFor(actor,to,null,plan)));
                    for(int i=0;i<plan.Shape.Bounces && plan.Targets.Count<maxHits;i++) {
                        var last=plan.Targets.Last();
                        var eligible=State.Units.Where(u=>Living(u) && State.Hostility.IsHostile(actor.FactionId,u.FactionId)
                            && (!u.HasFlag("hidden") || s["tags"]?.Values<string>().Contains("reveal")==true)
                            && !plan.Targets.Contains(u) && Distance(last,u)<=plan.Shape.BounceRange && Visible(last.Position,u.Position,TrajectoryType.Linear))
                            .OrderBy(u=>Distance(last,u)).ThenBy(u=>u.Id,StringComparer.Ordinal).ToArray();
                        if(eligible.Length==0)break;
                        int index=0;
                        if(bounceRng!=null && eligible.Length>1){index=bounceRng.Int(eligible.Length);plan.RandomBounceRolls++;}
                        plan.Targets.Add(eligible[index]);
                    } break;
                default:
                    if(gate!=null) plan.Shape=SpatialShape.Capsule(aim, GatePoint(gate["end"]), (double)gate["radius"]);
                    else if(kind=="Circle") plan.Shape=SpatialShape.Circle(aim,extraTargets>0?((double?)item?["castRadius"]??0)+extraTargets*RosterExpansion.MetresPerCell:(double)s["radius"]+(s["radiusBonus"]==null?0:Expr.Number(s["radiusBonus"],UnitState.RankEnv(plan.Level))));
                    else {
                        if(Vec3.DistanceXZ(from,aim)<=1e-8) return Invalid("target.direction");
                        if(kind=="Cone") plan.Shape=SpatialShape.Cone(from,aim,range,(double)s["angleDegrees"]);
                        else {
                            double length=(double)s["length"]+range-(double)s["range"]; var dir=Direction(from,aim); var end=from+dir*length;
                            if(!Visible(from,end,traj)) { double lo=0,hi=length; for(int j=0;j<32;j++){double mid=(lo+hi)/2;if(Visible(from,from+dir*mid,traj))lo=mid;else hi=mid;}end=from+dir*lo; }
                            plan.Shape=SpatialShape.Capsule(from,end,(double)s["width"]/2);
                        }
                    }
                    foreach(var id in spatial.QueryUnitsInShape(plan.Shape,all).Distinct().OrderBy(id=>id,StringComparer.Ordinal)) {
                        var u=State.Unit(id); if(!CorrectSide(u))continue; if(kind!="Circle" && (actor==u || !Visible(from,u.Position,traj))) continue; plan.Targets.Add(u);
                    } break;
            }
            if(s["targetFilter"] is JToken filter)plan.Targets=plan.Targets.Where(u=>Expr.Bool(filter,EnvironmentFor(actor,u,null,plan))).ToList();
            if(s["targetCapacity"]!=null && kind=="Capsule")plan.Targets=plan.Targets.OrderBy(u=>Distance(actor,u)).ThenBy(u=>u.Id,StringComparer.Ordinal).ToList();
            if(s["targetCapacity"]!=null)plan.Targets=plan.Targets.Take(Count(Expr.Number(s["targetCapacity"],EnvironmentFor(actor,to,null,plan)))).ToList();
            if(s["maxTargets"]!=null && kind!="Chain") {
                int cap=Count(Expr.Number(s["maxTargets"],UnitState.RankEnv(plan.Level)))+extraTargets;
                plan.Targets=plan.Targets.OrderBy(u=>Vec3.DistanceXZ((bool?)s["casterCentered"]==true?from:aim,u.Position)).ThenBy(u=>u.Id,StringComparer.Ordinal).Take(cap).ToList();
            }
            if(plan.Targets.Count==0 && s["skill_code"]!=null && s["targetSide"]!=null && s["targetFilter"]==null && kind!="Single")return Invalid("target.required");
            if(!CanSummon(actor,to,plan))return Invalid("summon.capacity");
            if(kind=="Capsule" && (bool?)s["aimedMove"]==true)plan.Targets=plan.Targets.OrderBy(u=>Distance(actor,u)).ThenBy(u=>u.Id,StringComparer.Ordinal).ToList();
            if(!CanPlaceZones(plan,actor))return Invalid("zone.occupied");
            if(!CanInvoke(actor,(JArray)s["steps"],plan.Targets.Count,plan))return Invalid("skill.item");
            var result=new PreviewResult { Cast=plan, DirectTargets=Array.AsReadOnly(plan.Targets.Select(u=>u.Id).ToArray()) }; var graph=State.Surfaces.Clone(); var projected=all.ToDictionary(u=>u.Id);
            var affected=new HashSet<string>(plan.Targets.Select(u=>u.Id)); var reactions=new List<string>(); var nodes=new List<string>();
            // Geometry preview deliberately assumes every primary hit; it never evaluates hit/crit rolls or fires gameplay triggers.
            foreach(var ins in s["steps"].Cast<JObject>()) {
                string op=(string)ins["op"];
                if(op=="surface") {
                    foreach(var r in Element(graph,ins,plan,actor,projected.Values,plan.Targets)) { reactions.Add(r.Kind); nodes.AddRange(r.NodeIds); affected.UnionWith(r.UnitIds); }
                } else if(op=="applyStatus" || op=="displace") foreach(var u in plan.Targets) {
                    if(!projected.TryGetValue(u.Id,out var p))continue; var pos=p.Position;
                    if(op=="displace") pos=PushPoint(actor,u,pos,Expr.Number(ins["distance"],EnvironmentFor(actor,u,null,plan)),(string)ins["direction"]);
                    projected[u.Id]=new SpatialUnit(u.Id,pos,u.Radius,p.Wet || (string)ins["statusId"]=="Wet",p.Burning || (string)ins["statusId"]=="Burning");
                }
            }
            result.Targets=affected.OrderBy(id=>id,StringComparer.Ordinal).ToArray(); result.Reactions=reactions.Distinct().ToArray(); result.SurfaceIds=nodes.Distinct().ToArray(); return result;
        }
        bool CanPay(UnitState actor,JObject s,string pool) => (bool?)s["enabled"]!=false && (s["hpCostFraction"]==null || actor.HP>Count(actor.MaxHP*(double)s["hpCostFraction"])) && actor.MP>=SkillCost(actor,s) && actor.Secondary>=((int?)s["secondaryCost"]??0) && (pool=="primary" ? actor.Primary : pool=="secondary" ? actor.Secondary : actor.Reaction)>=(int)s["actionCost"];
        void Execute(IBattleCommand command,UnitState actor,PreviewResult plan,List<BattleEvent> events)
        {
            if(command is MoveCommand && actor.HasFlag("blinkMove")){
                var blink=actor.Statuses.First(st=>pack.Statuses[st.Id]["flags"]?.Values<string>().Contains("blinkMove")==true);
                var destination=plan.Path.Last();actor.MoveMeters-=plan.MoveCost;actor.Position=destination;ChangeValue(blink,"strength",-1);
                if(blink.Value("strength")<1)Remove(actor,actor,blink,events);
                events.Add(new BattleEvent("Teleport",actor.Id,actor.Id,position:destination));return;
            }
            if(command is MoveCommand) { foreach(var st in actor.Statuses.Where(st=>pack.Statuses[st.Id]["tags"]?.Values<string>().Contains("break_on_move")==true).ToArray())Remove(actor,actor,st,events); Walk(actor,actor,new MovePath(plan.Path),false,true,events); return; }
            CastAction(actor,plan.Cast,(string)plan.Cast.Skill["actionKind"],events);
        }
        static JObject Context(UnitState src, UnitState tgt, CastPlan plan=null) => new JObject { ["sourceId"]=src?.Id ?? "", ["targetId"]=tgt?.Id ?? "", ["skillId"]=(string)plan?.Skill?["id"] ?? "" };
        void CastAction(UnitState actor,CastPlan plan,string pool,List<BattleEvent> events)
        {
            var before=currentCast; currentCast=plan;
            try { Process("action",Context(actor,plan.Targets.FirstOrDefault(),plan),f=> {
                FireOn(f,events); if(!CanPay(actor,plan.Skill,pool) || !CanInvoke(actor,(JArray)plan.Skill["steps"],plan.Targets.Count,plan) || !Living(actor)) { f.Cancelled=true;return; }
                // Previews sample a copy. Only a committed chain advances the encounter stream.
                for(int roll=0;roll<plan.RandomBounceRolls;roll++)rng.Next();
                int cost=(int)plan.Skill["actionCost"]; if(pool=="primary")actor.Primary-=cost;else if(pool=="secondary")actor.Secondary-=cost;else actor.Reaction-=cost;
                int mp=SkillCost(actor,plan.Skill); actor.MpSpent+=mp; if(plan.Skill["hpCostFraction"]!=null)actor.Damage+=Count(actor.MaxHP*(double)plan.Skill["hpCostFraction"]); actor.Secondary-=(int?)plan.Skill["secondaryCost"]??0;
                events.Add(new BattleEvent("SkillCast",actor.Id,amount:mp,detail:(string)plan.Skill["id"],position:plan.Aim,presentationId:(string)plan.Skill["presentationId"],cause:plan.Cause,footprint:plan.Shape));plan.Cause=events.Count-1;
                var distraction=actor.Statuses.FirstOrDefault(st=>pack.Statuses[st.Id]["actionFailure"]!=null);
                if(distraction!=null && rng.Next()<Expr.Number(pack.Statuses[distraction.Id]["actionFailure"],UnitState.RankEnv(distraction.Level,actor.Strength(distraction)))){Remove(actor,actor,distraction,events);events.Add(new BattleEvent("ActionFailed",actor.Id));return;}
                var charge=actor.Statuses.FirstOrDefault(s=>s.Id=="SinBurden");
                if(charge!=null && plan.Skill["steps"].Any(step=>(string)step["attackKind"]=="magic")){
                    plan.ShadowCharge=(int)charge.Value("shadow"); Remove(actor,actor,charge,events);
                }
                if((bool?)plan.Skill["randomSelection"]==true && plan.Targets.Count>1)
                    plan.Targets=new List<UnitState>{plan.Targets[rng.Int(plan.Targets.Count)]};
                var auras=State.Surfaces.zones.Where(z=>z.Covers(actor.Position) && z.Rule["onCast"]!=null &&
                    plan.Skill["tags"]?.Values<string>().Contains((string)z.Rule["castTag"])==true).ToArray();
                ExecuteStepsSkill((string)plan.Skill["id"],actor,plan.Targets.FirstOrDefault(),plan,events);
                foreach(var aura in auras)Steps((JArray)aura.Rule["onCast"],actor,plan.Targets.FirstOrDefault(),plan,f,events,UnitState.RankEnv(aura.Level,aura.Strength));
                if(mp>0)CheckManaDefeat(actor,actor,events);
            },events); } finally {currentCast=before;}
        }
        void ExecuteStepsSkill(string skillId,UnitState actor,UnitState target,CastPlan plan,List<BattleEvent> events)
        {
            var before=currentCast; currentCast=plan;
            if((bool?)pack.Skills[skillId]["enabled"]==false){currentCast=before;return;}
            try { Process("skill",Context(actor,target,plan),f=> { FireOn(f,events); Steps((JArray)pack.Skills[skillId]["steps"],actor,target,plan,f,events); },events); }
            finally {currentCast=before;}
        }
        bool Process(string type,JObject ctx,Action<ProcessFrame> body,List<BattleEvent> events) => processes.Enter(type,ctx,body,(p,f)=>Fire(p,f,events));
        void FireOn(ProcessFrame frame,List<BattleEvent> events) => Fire("on",frame,events);
        bool FireTurnPoint(string point,string process,UnitState actor,List<BattleEvent> events) {
            var f=new ProcessFrame {Type=process,Ctx=Context(actor,actor)}; Fire(point,f,events); return !f.Cancelled;
        }
        JObject EnvironmentFor(UnitState actor,UnitState target,ProcessFrame frame,CastPlan plan)
        {
            var self=State.Snapshot(actor);var other=target==null || target==actor ? self : State.Snapshot(target); var source=ById((string)frame?.Ctx["sourceId"]);
            var env=new JObject { ["self"]=self,["target"]=other,["source"]=source==null || source==actor ? self : State.Snapshot(source),["owner"]=self,["unit"]=other,["ctx"]=frame?.Ctx ?? new JObject(),["skill"]=new JObject { ["id"]=(string)plan?.Skill?["id"] ?? "",["tags"]=(ById((string)frame?.Find("skill")?.Ctx["sourceId"])??actor).SkillTags(plan?.Skill) ?? new JArray() },["round"]=State.Round,["skillLevel"]=plan?.Level ?? 0 };
            AddFormEnvironment(env,actor,target,plan,frame);
            env["statusSourceId"]="";env["castLevel"]=plan?.Level??0;env["isAttack"]=frame?.Find("attack")!=null;
            env["targetIndex"]=plan?.Targets.IndexOf(target)??-1;
            env["formationDepth"]=plan?.Skill["tags"]?.Values<string>().Contains("formation")==true?FormationDepth(actor):0;
            env["initialDistance"]=plan?.InitialDistance??0;env["actorLevel"]=actor.SummonLevel>0?actor.SummonLevel:Math.Max(1,actor.Stat("LEVEL",1));env["mainHandFocused"]=actor.Focused("weapon");env["focusedAttack"]=actor.UsesFocus(plan?.Weapon);env["hitCount"]=plan?.HitCount??0;env["incomingDamage"]=(double?)frame?.Find("damage")?.Ctx["rawDamage"]??0;env["sacrificed"]=plan?.Sacrificed??0;env["sacrificeLevel"]=plan?.SacrificeLevel??0;
            env["sacrificeHp"]=plan?.SacrificeHp??0;env["sacrificeElement"]=plan?.SacrificeElement??"";env["lastDamage"]=plan?.LastDamage??0;
            env["lastDisplacement"]=plan?.LastDisplacement??0;
            env["weaponType"]=(string)plan?.Weapon?["damageType"]??"";
            env["weaponSlot"]=(string)plan?.Weapon?["slot"]??"";
            env["itemLevel"]=(double?)plan?.Item?["level"]??plan?.Level??1;
            env["studyFactor"]=InvocationFactor(plan,"studyFactor");
            env["redirectItem"]=plan?.ItemRecipient!=null;
            env["hitTarget"]=plan?.LastHit!=null && !plan.Missed.Contains(plan.LastHit.Id);
            env["aimDistance"]=plan==null?0:Vec3.DistanceXZ(actor.Position,plan.DirectionAim);
            env["weaponRanged"]=(bool?)plan?.Weapon?["ranged"]??false;
            env["typedDamage"]=0;env["SL"]=env["skillLevel"]; env["strength"]=0; env["weaponDamage"]=(double?)plan?.Weapon?["damage"]??0;
            foreach(var k in pack.StatNames) env[k]=actor.Stat(k); return env;
        }
        void Fire(string point,ProcessFrame frame,List<BattleEvent> events)
        {
            string selector=point+":"+frame.Type;
            var hits=new List<(UnitState owner,object holder,JObject trigger)>();
            void Collect(UnitState u,object holder,JToken rows) { if(rows is JArray a) foreach(var t in a.Cast<JObject>()) if((string)t["point"]==selector)hits.Add((u,holder,t)); }
            foreach(var u in State.Units.Where(x=>x.Alive)) {
                foreach(var s in u.Statuses)Collect(u,s,pack.Statuses[s.Id]["triggers"]);
                Collect(u,u,u.Def.Data["triggers"]);
                foreach(var (rule,_) in u.Modifiers)Collect(u,rule,rule["triggers"]);
                foreach(var item in u.Items)Collect(u,item,item["triggers"]);
            }
            for(var ancestor=frame;ancestor!=null;ancestor=ancestor.Parent) if(ancestor.Type=="skill") {var u=ById((string)ancestor.Ctx["sourceId"]);if(u!=null)Collect(u,ancestor.Holder,pack.Skills[(string)ancestor.Ctx["skillId"]]?["triggers"]);}
            if(currentCast!=null)foreach(var item in currentCast.Invoked) {
                var caster=ById((string)frame.Find("skill")?.Ctx["sourceId"]);
                if(caster!=null)Collect(caster,item,item["useTriggers"]);
            }
            foreach(var hit in hits) {
                var t=hit.trigger; string w=(string)t["window"]; if(w!=null && !InSchedulerWindow(w) && frame.Find(w.Substring(3))==null)continue;
                var target=ById((string)frame.Ctx["targetId"]) ?? hit.owner; var plan=currentCast;
                var triggerEnv=EnvironmentFor(hit.owner,target,frame,plan);
                if(hit.holder is StatusInstance st && pack.Statuses[st.Id]["values"]?["strength"]!=null) {triggerEnv["statusSourceId"]=st.SourceId??"";triggerEnv["strength"]=hit.owner.Strength(st);triggerEnv["SL"]=triggerEnv["skillLevel"]=st.Level;}
                if(hit.holder is JObject pr && pr.Parent?.Parent is JObject sk && sk["passiveRule"]==pr)
                    triggerEnv["SL"]=triggerEnv["skillLevel"]=hit.owner.SkillLevel((string)sk["id"]);
                if(t["condition"]!=null && !Expr.Bool(t["condition"],triggerEnv))continue;
                if(!processes.Trigger(hit.holder,t,()=>Steps((JArray)t["effects"],hit.owner,target,plan,frame,events,triggerEnv))) events.Add(new BattleEvent("TriggerReentrant",hit.owner.Id,detail:(string)t["id"]));
                if(point=="pre" && frame.Cancelled) return;
            }
        }
        IEnumerable<UnitState> Selected(string name,UnitState actor,UnitState target,CastPlan plan,ProcessFrame f)
        {
            if(name=="self" && plan?.ItemRecipient!=null && (f.Type=="invokeItem" || f.Type=="skill" || f.Type=="save"))return new[]{plan.ItemRecipient};
            if(name=="targets") return plan?.Targets ?? (IEnumerable<UnitState>)new[]{target ?? actor};
            UnitState one=name=="source" ? ById((string)f.Ctx["sourceId"]) : name=="owner" ? ById(actor.OwnerUnitId) : name=="self" ? actor : name=="summoned" ? ById((string)f.Find("skill")?.Ctx["summonedId"]) : target;
            return one==null ? Array.Empty<UnitState>() : new[]{one};
        }
        void Steps(JArray steps,UnitState actor,UnitState target,CastPlan plan,ProcessFrame frame,List<BattleEvent> events,JObject triggerEnv=null)
        {
            foreach(var ins in steps.Cast<JObject>()) {
                if(frame.Cancelled || frame.Find("action")?.Interrupted==true) return;
                string op=(string)ins["op"]; bool HasTarget=ins["target"]!=null;
                var targets=HasTarget ? Selected((string)ins["target"],actor,target,plan,frame).ToArray() : new[]{target ?? actor};
                foreach(var u in targets) {
                    if(frame.Cancelled || frame.Find("action")?.Interrupted==true)return;
                    if(u==null || (HasTarget && !u.Alive) || (HasTarget && op!="attack" && frame.Type=="skill" && plan?.Missed.Contains(u.Id)==true && (bool?)ins["independent"]!=true)) continue;
                    var env=EnvironmentFor(actor,u,frame,plan);
                    if(triggerEnv!=null) foreach(string k in new[]{"SL","skillLevel","strength","statusSourceId"})if(triggerEnv[k]!=null)env[k]=triggerEnv[k];
                    if(ins["if"]!=null && !Expr.Bool(ins["if"],env))continue;
                    double Number(string key) => Expr.Number(ins[key],env);
                    switch(op) {
                        case "attack":
                            if(plan!=null && plan.Shape.Kind==ShapeKind.Chain && frame.Type=="skill" && (string)ins["target"]=="targets") {
                                int i=plan.Targets.IndexOf(u); if((bool?)ins["independent"]!=true && i>0 && plan.Missed.Contains(plan.Targets[i-1].Id)){plan.Missed.Add(u.Id);break;}
                            }
                            if((bool?)ins["followHit"]!=true || plan?.LastHit==u && !plan.Missed.Contains(u.Id))Attack(ins,actor,u,plan,frame,events); break;
                        case "damage": Damage(actor,u,Number("amount"),(string)ins["damageType"],plan?.Cause,events,unmitigated:(bool?)ins["unmitigated"]==true); break;
                        case "cancel": frame.Cancelled=true;break;
                        case "interrupt": {var action=frame.Find("action");if(action!=null)action.Interrupted=true;break;}
                        case "ctx.set": {string k=(string)ins["key"]; if(frame.Ctx[k]==null)throw new InvalidOperationException("Not a writable input: "+k);frame.Ctx[k]=Expr.Eval(ins["value"],env);break;}
                        case "ctx.addFlat": case "ctx.addPercent": {string k=op=="ctx.addFlat" ? "flats" : "item"; frame.Ctx[k]=(double)frame.Ctx[k]+Number("value");break;}
                        case "ctx.addInput": case "ctx.setInput": {string k=(string)ins["key"]; if(frame.Ctx[k]==null)throw new InvalidOperationException("Unknown calc input: "+k);frame.Ctx[k]=(op=="ctx.addInput"?(double)frame.Ctx[k]:0)+Number("value");break;}
                        case "ctx.addTerrain": ((JArray)frame.Ctx["terrainMarks"]).Add(new JObject { ["sourceId"]=actor.Id,["statusId"]=ins["statusId"] });break;
                        case "gainResource": case "loseResource": Resource(actor,u,(string)ins["resource"],Count(Number("amount")),op=="gainResource",(string)ins["overflowStatusId"],events);break;
                        case "removeStatus": foreach(var s in u.Statuses.ToArray()) { bool byId=(string)ins["statusId"]==s.Id, byTag=ins["tag"]!=null && (pack.Statuses[s.Id]["tags"] as JArray)?.Values<string>().Contains((string)ins["tag"])==true && (pack.Statuses[s.Id]["flags"] as JArray)?.Values<string>().Contains("noCleanse")!=true; if((byId || byTag) && (ins["belowLevel"]==null || s.Level<Number("belowLevel")))Remove(actor,u,s,events); }break;
                        case "applyStatus":
                            bool tempo=(bool?)pack.Statuses[(string)ins["statusId"]]["refreshTempo"]==true;
                            double initiativeBefore=tempo?u.Stat("INITIATIVE"):0,moveBefore=tempo?u.Stat("MOVE_METERS"):0;
                            var applied=Apply(actor,u,(string)ins["statusId"],(int)env["skillLevel"],ins["duration"]==null ? (int?)null : Math.Max(1,(int)Number("duration")),events);
                            if(applied!=null && plan?.DebuffDuration is int duration && pack.Statuses[applied.Id]["tags"]?.Values<string>().Contains("debuff")==true)applied.Remaining=duration;
                            if(ins["strength"]!=null && applied!=null)
                                applied.Values["strength"]=(bool?)ins["accumulate"]==true ? applied.Value("strength")+Number("strength") : Number("strength");
                            if(tempo && applied!=null){u.Initiative+=u.Stat("INITIATIVE")-initiativeBefore;u.MoveMeters=Math.Max(0,u.MoveMeters+u.Stat("MOVE_METERS")-moveBefore);}
                            break;
                        case "modifyStatusValue": {var s=u.Statuses.FirstOrDefault(v=>v.Id==(string)ins["statusId"]);if(s!=null)ChangeValue(s,(string)ins["name"],Number("delta"));break;}
                        case "modifyOrder": case "setOrder": Order(actor,u,op=="setOrder"?Number("value"):Number("delta"),op=="setOrder",events);break;
                        case "modifyInitiative": ShiftNextInitiative(u,Number("delta"));break;
                        case "endPhase": EndPhaseFor(actor,(string)ins["scope"]);break;
                        case "move": case "displace": {
                            double d=Number("distance"); if(ins["limitFrontAt"]!=null && plan.Level>=(int)ins["limitFrontAt"]){double forward=Vec3.DotXZ(Direction(u.Position,plan.DirectionAim),BattleForward(u));if(forward>0)d=Math.Min(d,FormationDepth(u)/forward);} if(ins["distanceMax"]!=null){double max=Number("distanceMax");if(max<d)throw new InvalidOperationException("Inverted displacement range");if(max>d)d+=(max-d)*rng.Next();}
                            string dir=(string)ins["direction"]; if(dir=="random")dir=rng.Next()<.5 ? "toward":"away";
                            if(u.HasFlag("noMoving"))break;
                            if((bool?)plan?.Skill?["aimedMove"]!=true && dir=="forward" && op=="move" && u==actor && plan?.Targets.FirstOrDefault(x=>x!=actor && x.Position.Equals(plan.Aim)) is UnitState destination)
                                d=Math.Min(d,Distance(actor,destination));
                            var src=frame.Type=="damage" && actor==u ? ById((string)frame.Ctx["sourceId"])??actor : actor;
                            var end=PushPoint(src,u,u.Position,d,frame.Type=="damage"&&dir=="back"?"away":dir,(bool?)plan?.Skill?["aimedMove"]==true?plan.DirectionAim:plan?.Aim);
                            if(ForcedDisplacementBonus(u,actor,dir,out var bonusStep) && d>0 && op=="displace"){
                                d+=bonusStep.distance;end=PushPoint(src,u,u.Position,d,dir,plan?.Aim);
                                if(!end.Equals(u.Position))Remove(actor,actor,bonusStep.status,events);
                            }
                            if(frame.Type=="zone" && plan!=null){
                                var radial=Direction(plan.Aim,u.Position);
                                if(radial.Equals(default(Vec3)))radial=Direction(actor.Position,u.Position);
                                if(radial.Equals(default(Vec3)))radial=new Vec3(0,0,1);
                                end=spatial.ClampDisplacement(u.Position,u.Position+radial*d,u.Radius);
                            }
                            bool forced=op=="displace";
                            var path=forced ? new MovePath(new[]{u.Position,end}) : spatial.CalculateMovePath(u.Position,end);
                            var before=u.Position;
                            if(path!=null && path.Complete){
                                if(plan!=null && ins["avoidBelowLevel"]!=null){
                                    plan.AvoidBelowLevel=Count(Number("avoidBelowLevel"));plan.AvoidAdvantage=ins["avoidAdvantage"]!=null && Expr.Bool(ins["avoidAdvantage"],env);
                                }
                                if(plan!=null && ins["blockBonus"]!=null)plan.BlockBonus=Number("blockBonus");
                                Walk(actor,u,path,forced,false,events,(bool?)ins["interruptible"]??true);
                                if(plan!=null)plan.BlockBonus=0;
                                if(ins["alongAllies"] is JArray allies)BuffAlongPath(allies,actor,before,u.Position,plan,frame,events);
                                if(plan!=null)plan.AvoidBelowLevel=null;
                            }
                            if(forced && plan!=null)plan.LastDisplacement=Vec3.DistanceXZ(before,u.Position);
                            if(frame.Type=="damage")frame.Ctx["retreated"]=Vec3.DistanceXZ(before,u.Position)>=d-.01?1:0;
                            break;}
                        case "castSkill": {var id=(string)ins["skillId"];var nested=OneTargetPlan(id,u,plan);nested.Level=(ins["level"]!=null ? Number("level") : (double?)plan?.Item?["level"]??plan?.Level??1)*InvocationFactor(plan,"levelFactor"); nested.Item=plan?.Item; nested.ItemRecipient=plan?.ItemRecipient; nested.DamageFactor=plan?.DamageFactor??1; nested.DebuffDuration=plan?.DebuffDuration; nested.ForceSaveFail=plan?.ForceSaveFail??false;ExecuteStepsSkill(id,actor,u,nested,events);break;}
                        case "react": {var enemy=ById((string)frame.Ctx["sourceId"]);if(actor==enemy)enemy=u; React(actor,enemy,(string)ins["skillId"],events,plan?.Cause);break;}
                        case "sin_transference": Transfer(actor,u,ins,events);break;
                        case "surface": if(plan==null)throw new InvalidOperationException("Surface requires an aimed skill"); ApplyElement(ins,actor,plan,events);break;
                        default: ExtraOp(ins,actor,u,env,plan,frame,events);break;
                    }
                }
            }
        }
        CastPlan OneTargetPlan(string id,UnitState u,CastPlan parent) => new CastPlan { Skill=(JObject)pack.Skills[id],Aim=u.Position,Shape=parent?.Shape ?? SpatialShape.Circle(u.Position,u.Radius), Targets=new List<UnitState>{u},Cause=parent?.Cause };
        void React(UnitState actor,UnitState enemy,string skillId,List<BattleEvent> events,int? cause)
        {
            if(!Living(actor) || !Living(enemy) || actor.HasFlag("noReacting") || !State.Hostility.IsHostile(actor.FactionId,enemy.FactionId))return;
            var plan=OneTargetPlan(skillId,enemy,null); if(!CanPay(actor,plan.Skill,"reaction"))return;
            int opportunity=events.Count;
            events.Add(new BattleEvent("Opportunity",actor.Id,enemy.Id,detail:"battle.opportunity",cause:cause));
            plan.Cause=opportunity;
            bool marked=enemy.HasStatus("MarkedDebt");
            CastAction(actor,plan,"reaction",events);
            if(plan.Cause!=opportunity && !(marked && enemy.Dying)) RewardDebt(actor,events);
        }
        double Calc(string proc,string formula,double fallback,JObject inputs,UnitState src,UnitState dst,List<BattleEvent> events)
        {
            var ctx=(JObject)inputs.DeepClone(); ctx["base"]=ctx["base"]??new JValue(fallback);ctx["panel"]=ctx["panel"]??new JValue(0);ctx["status"]=ctx["status"]??new JValue(0);ctx["item"]=ctx["item"]??new JValue(0);ctx["flats"]=ctx["flats"]??new JValue(0);
            var ids=Context(src,dst,currentCast);foreach(var p in ids.Properties())ctx[p.Name]=p.Value;
            double n=fallback;
            Process("calc."+proc,ctx,f=>{FireOn(f,events);n=formula!=null && pack.Formulas[formula] is JToken expr ? Expr.Number(expr,ctx) : (double)ctx["base"]*(1+(double)ctx["panel"]+(double)ctx["item"]+(double)ctx["status"])+(double)ctx["flats"];},events);
            return n;
        }
        void Attack(JObject ins,UnitState actor,UnitState target,CastPlan plan,ProcessFrame caller,List<BattleEvent> events,bool echo=false)
        {
            if(!Living(target))return;
            var env=EnvironmentFor(actor,target,caller,plan); string type=(string)ins["damageType"];
            if((bool?)ins["requireReach"]==true && Distance(actor,target)>RosterExpansion.MetresPerCell)return;
            if((bool?)ins["inheritElement"]==true)type=plan?.SacrificeElement??type;
            if((bool?)ins["useWeaponType"]==true)type=(string)plan?.Weapon?["damageType"] ?? (string)caller.Find("skill")?.Ctx["weaponType"] ?? type;
            string attackKind=(bool?)plan?.Skill?["adaptiveWeapon"]==true && (bool)env["weaponRanged"]?"ranged":(string)ins["attackKind"];
            double Input(string key,UnitState unit,double fallback) {
                var inputs=(JObject)env.DeepClone();foreach(var k in pack.StatNames)inputs[k]=unit.Stat(k);
                inputs["typedDamage"]=key=="damage"?unit.Stat(type.ToUpperInvariant()+"_DAMAGE")+(attackKind=="melee" && plan?.Weapon!=null?unit.Stat("DUAL_DAMAGE"):0):0;
                if(plan?.Skill?["recipe"]!=null) {
                    string attribute=key=="damage"?type.ToUpperInvariant()+"_DAMAGE_PCT":attackKind.ToUpperInvariant()+(key=="evade"?"_EVADE_PCT":"_ACCURACY_PCT");
                    inputs["panel"]=unit.PercentBucket(attribute,false);inputs["status"]=unit.PercentBucket(attribute,true);
                }
                if(ins[key+"Params"] is JObject pars)foreach(var p in pars.Properties())inputs[p.Name]=Expr.Number(p.Value,env);
                double b=ins[key+"Base"]==null?fallback:Expr.Number(ins[key+"Base"],inputs);inputs["base"]=b;return Calc(key,(string)ins[key+"Formula"],b,inputs,actor,target,events);
            }
            double precision=Input("precision",actor,actor.Stat("HIT_CHANCE",1));double evade=Input("evade",target,0)+(State.Surfaces.InSteam(target.Position)?(double)pack.Rules["steamDodgeBonus"]:0);
            if(attackKind=="melee" && (string)plan?.Weapon?["slot"]=="offhand")precision+=actor.Stat("OFFHAND_ACCURACY")/100;
            if(plan!=null)precision+=(actor.ZoneCastStat?.Invoke(plan.Skill,attackKind.ToUpperInvariant()+"_ACCURACY")??0)/100;
            if(actor.HasFlag("hidden"))precision+=actor.Stat("HIDDEN_ACCURACY")/100;
            if(actor.HasTag("evil") || actor.HasTag("undead"))evade+=target.Stat("EVIL_EVADE")/100;
            var ctx=Context(actor,target,plan);ctx["hit"]=0;ctx["critical"]=0;ctx["attackKind"]=attackKind;ctx["autoHit"]=(bool?)ins["autoHit"]==true;ctx["chance"]=precision*(ins["accuracyScale"]==null?1:Expr.Number(ins["accuracyScale"],env))-evade;ctx["critChance"]=actor.Stat("CRIT_CHANCE")+actor.Stat(attackKind.ToUpperInvariant()+"_CRIT_BONUS") + ((double?)ins["critBonus"] ?? 0) + (State.Hostility.IsHostile(actor.FactionId,target.FactionId) ? target.Stat("INCOMING_CRIT_BONUS") : 0);
            bool resolved=Process("attack",ctx,f=> {
                if(!echo)f.Echo=()=>{if(Living(actor)&&Living(target))Attack(ins,actor,target,plan,caller,events,true);};
                FireOn(f,events);double chance=(double)ctx["chance"];
                bool followsHit=(bool?)ins["followHit"]==true;
                bool rolledMiss=!followsHit && plan?.InheritedHit==null && (bool?)ins["autoHit"]!=true && RollPercent(actor)>=chance;
                if(rolledMiss && State.Units.Any(unit=>unit.Reaction>0 && unit.PassiveRules.Any(rule=>rule["triggers"]?.Any(t=>(string)t["point"]=="on:accuracyCheck")==true))){
                    var check=Context(actor,actor,plan);check["chance"]=chance;check["passed"]=0;
                    Process("accuracyCheck",check,c=>FireOn(c,events),events);
                    rolledMiss=(int)check["passed"]==0;
                }
                if(!followsHit && (plan?.InheritedHit==false || rolledMiss)){
                    plan?.Missed.Add(target.Id);events.Add(new BattleEvent("Miss",actor.Id,target.Id,detail:"battle.miss",cause:plan?.Cause));return;
                }
                plan?.Missed.Remove(target.Id);if(plan!=null)plan.LastHit=target;
                if(!followsHit && InterceptAttack(target,events)){plan?.Missed.Add(target.Id);return;}
                bool crit=followsHit?plan.LastCritical:plan?.InheritedCrit??(RollPercent(actor)<(double)ctx["critChance"]+(ins["critScale"]==null?0:Expr.Number(ins["critScale"],env)));
                if(plan!=null)plan.LastCritical=crit;ctx["hit"]=1;ctx["critical"]=crit?1:0;if(plan!=null)plan.HitCount++;
                events.Add(new BattleEvent(crit?"Crit":"Hit",actor.Id,target.Id,detail:crit?"battle.crit":"battle.hit",cause:plan?.Cause));int impact=events.Count-1;if(plan!=null)plan.LastImpact=impact;
                var exploit = ins["exploit"] as JObject;
                bool enhanced = Exploits(exploit,target);
                double raw=(Input("damage",actor,0)+(enhanced ? (double?)exploit["extra"] ?? 0 : 0))*(crit ? actor.Stat("CRIT_MULTIPLIER",(double?)pack.Rules["critMultiplier"] ?? 1) : 1);
                foreach(var st in actor.ActiveStatuses)if(pack.Statuses[st.Id]["damageFromMana"] is JToken manaBonus)raw+=(double)manaBonus*actor.MP;
                if(ins["damageScale"]!=null)raw*=Expr.Number(ins["damageScale"],env);
                if(crit && ins["critMultiplierAdd"]!=null)raw*=1+Expr.Number(ins["critMultiplierAdd"],env)/Math.Max(.01,actor.Stat("CRIT_MULTIPLIER",(double?)pack.Rules["critMultiplier"]??1));
                if(crit && ins["critFactor"]!=null)raw*=Expr.Number(ins["critFactor"],env);
                if(ins["splitDamage"] is JObject split){
                    double part=raw*(double)split["fraction"];raw-=part;Damage(actor,target,part,(string)split["type"],impact,events);
                }
                Damage(actor,target,raw,type,impact,events,enhanced ? (double?)exploit["ignoreDefense"] ?? 0 : 0);
                if(enhanced && exploit["mpOnHit"]!=null) Resource(actor,actor,"mp",(int)exploit["mpOnHit"],true,null,events);
                if((string)ins["attackKind"]=="magic" && plan != null && plan.ShadowCharge>0)
                    Damage(actor,target,plan.ShadowCharge,"shadow",impact,events);
            },events);
            if(!resolved && (bool?)ctx["outOfReach"]==true)plan?.Missed.Add(target.Id);
        }
        void Damage(UnitState actor,UnitState target,double raw,string type,int? cause,List<BattleEvent> events,double ignoreDefense=0,bool unmitigated=false,bool transferred=false)
        {
            if(!Living(target))return;
            var ctx=Context(actor,target,currentCast);ctx["transferred"]=transferred;ctx["rawDamage"]=unmitigated || transferred?raw:raw * (currentCast?.DamageFactor??1) * Math.Max(0,1 + actor.Stat("OUTGOING_DAMAGE_PCT")/100)*Math.Max(0,1+actor.Stat(type.ToUpperInvariant()+"_DAMAGE_MULTIPLIER"));ctx["damageType"]=type;ctx["retreated"]=0;ctx["hpBefore"]=target.HP;
            Process("damage",ctx,f=> {
                FireOn(f,events);raw=(double)ctx["rawDamage"];type=(string)ctx["damageType"];
                if(type==null || !DamageTypes.Contains(type))throw new InvalidOperationException("Unknown damage type: "+type);
                string attr=type=="cold" ? "ICE" : type.ToUpperInvariant();
                int final=0;
                if(unmitigated)final=Count(raw);
                else if(raw>0) {
                    string d=attr+"_DEFENSE",r=attr+"_RESIST_PCT";raw*=Math.Max(0,1+target.Stat(attr+"_TAKEN_PCT")/100);double def=target.Stat(d);
                    def=Calc("defense","defense",def,new JObject{["base"]=def,["panel"]=target.PercentBucket(d+"_PCT",false),["status"]=target.PercentBucket(d+"_PCT",true),["skillLevel"]=0},actor,target,events);
                    def*=1-ignoreDefense;
                    double reduction=Calc("reduction","reduction",def/raw,new JObject{["defense"]=def,["damage"]=raw,["resist"]=0,["panel"]=target.PercentBucket(r,false),["status"]=target.PercentBucket(r,true)},actor,target,events);
                    double extraReduction=target.Stat("DAMAGE_REDUCTION")+(actor.HasTag("evil") || actor.HasTag("undead")?target.Stat("EVIL_REDUCTION"):0);
                    if(extraReduction!=0)reduction=Math.Min(.9,reduction+extraReduction);
                    final=Math.Max(1,checked((int)(raw*(1-reduction)-target.Stat(attr+"_RESIST_FLAT"))));
                }
                ctx["final"]=final;int remain=final;
                foreach(var shield in target.Statuses.Where(s=>(pack.Statuses[s.Id]["flags"] as JArray)?.Values<string>().Contains("tempHp")==true && s.Value("hp")>0).OrderBy(s=>s.Remaining ?? (long)int.MaxValue+1).ToArray()) {
                    if(remain<=0)break;var efficiencies=pack.Statuses[shield.Id]["shieldEfficiency"];
                    string category=(string)f.Find("attack")?.Ctx["attackKind"];
                    double efficiency=(double?)efficiencies?[type]??(category==null?1:(double?)efficiencies?[category]??1);int absorbed=Math.Min(remain,(int)(shield.Value("hp")*efficiency));remain-=absorbed;shield.Values["hp"]=shield.Value("hp")-absorbed/efficiency;
                    if(pack.Statuses[shield.Id]["manaOnAbsorb"]!=null)Resource(target,target,"mp",Count(absorbed*(double)pack.Statuses[shield.Id]["manaOnAbsorb"]),true,null,events);
                    events.Add(new BattleEvent("ShieldAbsorbed",actor.Id,target.Id,absorbed,shield.Id,cause:cause));if(shield.Value("hp")<=0 && shield.Values["maximum"]==null)Remove(actor,target,shield,events);
                }
                if(remain>0 && target.Stat("MP_PER_DAMAGE")>0){Resource(actor,target,"mp",Count(remain*target.Stat("MP_PER_DAMAGE")),false,null,events);remain=0;}
                if(remain>=target.HP && target.PassiveRules.Any(rule=>rule["triggers"]?.Any(tr=>(string)tr["point"]=="pre:lethal")==true))
                    Process("lethal",Context(actor,target,currentCast),_=>{},events);
                bool phaseChange=EnterWrath(target,remain);
                if(phaseChange) remain=Math.Max(0,target.HP-Math.Max(1,target.MaxHP/2));
                int lost=Math.Min(target.HP,remain); target.Damage+=lost;if(currentCast!=null)currentCast.LastDamage=lost;events.Add(new BattleEvent("Damage",actor.Id,target.Id,lost,type,cause:cause));
                if(phaseChange) RaiseWrath(target,events);
                if(final>0 && actor.FactionId!=target.FactionId && !State.Hostility.IsHostile(actor.FactionId,target.FactionId)) { State.Hostility.Set(actor.FactionId,target.FactionId,true);events.Add(new BattleEvent("Hostile",actor.Id,target.Id,cause:cause)); }
                foreach(var z in State.Surfaces.zones.Where(z=>lost>0 && (string)z.Rule["destroyedBy"]==type && z.Covers(target.Position)).ToArray()) {
                    State.Surfaces.zones.Remove(z);events.Add(new BattleEvent("ZoneExpired",z.Owner,detail:z.Id,position:z.Center));
                }
                if(target.HP==0 && final>0){Defeat(actor,target,events);if(target.SummonLevel>0 && target.Dying){ClearSummonCounter(target);target.Alive=false;events.Add(new BattleEvent("Despawn",actor.Id,target.Id,detail:"defeat"));}}
            },events);
        }
        void Defeat(UnitState src,UnitState target,List<BattleEvent> events) => Process("defeat",Context(src,target,currentCast),f=>{FireOn(f,events);events.Add(new BattleEvent("Defeat",src.Id,target.Id,cause:currentCast?.Cause)); if(target.HasStatus("MarkedDebt"))RewardDebt(src,events);},events);
        void Order(UnitState src,UnitState target,double n,bool set,List<BattleEvent> events) {
            var ctx=Context(src,target,currentCast);ctx["delta"]=set?0:n;ctx["setTo"]=set ? new JValue(n) : JValue.CreateNull();
            Process("modifyOrder",ctx,f=>{FireOn(f,events);target.Order=Count((double?)ctx["setTo"]??target.Order+(double)ctx["delta"]);events.Add(new BattleEvent("Order",src.Id,target.Id,target.Order,cause:currentCast?.Cause));},events);
        }
        bool CanReceive(UnitState target,string id) => Living(target) && id!=(string)target.Def.Passive?["immune"] &&
            !(pack.Statuses[id]?["blockedStat"] is JToken immune && target.Stat((string)immune)>0);
        StatusInstance Apply(UnitState src,UnitState target,string id,int level,int? duration,List<BattleEvent> events) {
            if(!CanReceive(target,id))return null;
            if((bool?)pack.Statuses[id]["exclusiveSource"]==true)
                foreach(var other in State.Units.Where(u=>u!=target))
                    foreach(var prior in other.Statuses.Where(st=>st.Id==id && st.SourceId==src.Id).ToArray())Remove(src,other,prior,events);
            StatusInstance applied=null;
            var ctx=Context(src,target,currentCast);ctx["statusId"]=id;
            Process("applyStatus",ctx,f=>{FireOn(f,events);id=(string)ctx["statusId"];var def=pack.Statuses[id] ?? throw new InvalidOperationException("Unknown status: "+id);var s=(string)def["stacking"]=="refresh" ? target.Statuses.FirstOrDefault(v=>v.Id==id && ((bool?)def["perSource"]!=true || v.SourceId==src.Id)) : null;
                if(def["formGroup"]!=null)foreach(var prior in target.Statuses.Where(st=>st.Id!=id && (string)pack.Statuses[st.Id]["formGroup"]==(string)def["formGroup"]).ToArray())Remove(src,target,prior,events);
                bool first=s==null;
                if(s==null){s=new StatusInstance { Id=id };if(def["values"] is JObject vals)foreach(var p in vals.Properties())s.Values[p.Name]=InstanceValue(p.Name,(double)p.Value["initial"]);target.Statuses.Add(s);}
                applied=s; s.SourceId=src.Id;s.Level=level;s.Remaining=duration ?? (int?)def["duration"];
                if(first && id=="Shocked")target.MoveMeters*=(double)pack.Rules["shockMoveMultiplier"];
                if(first && def["stats"]?["MOVE_MULTIPLIER_DELTA"] is JToken slow)target.MoveMeters*=Math.Max(0,1+(double)slow);
                if(id=="OozeCoated" && target.Def.Passive?["shortenOoze"] is JToken less && s.Remaining.HasValue && State.Surfaces.At(target.Position).Any(n=>n.Kind==SurfaceKind.Water || n.Kind==SurfaceKind.SteamCloud))s.Remaining=Math.Max(0,s.Remaining.Value-(int)less);
                events.Add(new BattleEvent("StatusApplied",src.Id,target.Id,s.Level,id,cause:currentCast?.Cause)); if(s.Remaining==0)Remove(src,target,s,events);},events);
            return applied;
        }
        void Remove(UnitState src,UnitState target,StatusInstance s,List<BattleEvent> events) {
            var ctx=Context(src,target,currentCast);ctx["statusId"]=s.Id;Process("removeStatus",ctx,f=>{
                bool tempo=(bool?)pack.Statuses[s.Id]["refreshTempo"]==true;
                double previousMove=tempo?target.Stat("MOVE_METERS"):0,previousInitiative=tempo?target.Stat("INITIATIVE"):0;
                if(!target.Statuses.Remove(s))return;
                if(pack.Statuses[s.Id]["onExit"] is JArray exit)Steps(exit,target,target,currentCast,f,events,UnitState.RankEnv(s.Level,target.Strength(s)));
                if(tempo){target.MoveMeters=Math.Max(0,target.MoveMeters+target.Stat("MOVE_METERS")-previousMove);target.Initiative+=target.Stat("INITIATIVE")-previousInitiative;}
                foreach(var bound in target.Statuses.Where(st=>(string)pack.Statuses[st.Id]["boundStatus"]==s.Id).ToArray())Remove(src,target,bound,events);
                FireOn(f,events);events.Add(new BattleEvent("StatusRemoved",src.Id,target.Id,detail:s.Id,cause:currentCast?.Cause));},events);
        }
        static double InstanceValue(string name,double value) => name=="volume" || name=="strength" ? value : Math.Truncate(value);
        void ChangeValue(StatusInstance s,string key,double delta) {
            var def=pack.Statuses[s.Id]["values"][key];
            double upper=key=="strength" && s.Values["capacity"]!=null ? s.Value("capacity") : (double?)def["max"]??double.PositiveInfinity;
            if(key=="strength" && pack.Statuses[s.Id]["capacityLock"] is JToken lockId && State.Units.Any(u=>u.HasStatus((string)lockId) && u.Statuses.Contains(s)))upper=0;
            double min=(double?)def["min"]??double.NegativeInfinity;
            s.Values[key]=InstanceValue(key,Math.Clamp(s.Value(key)+delta,min,Math.Max(min,upper)));
            if(key=="capacity" && s.Values["strength"]!=null)s.Values["strength"]=Math.Min(s.Value("strength"),s.Value("capacity"));
        }
        void Resource(UnitState src,UnitState u,string key,int n,bool gain,string overflow,List<BattleEvent> events) {
            int amount=gain ? n : -n;
            switch(key){case "hp":if(gain){if(u.HasFlag("noHealing"))return;n=Count((n+(src!=u?src.Stat("HEAL_OTHER"):0))*Math.Max(0,1+u.Stat("HEAL_RECEIVED_PCT")/100)*Math.Max(0,1+src.Stat("HEAL_GIVEN_PCT")/100));int spare=Math.Max(0,n-u.Damage);u.Damage=Math.Max(0,u.Damage-n);if(spare>0&&overflow!=null){Apply(src,u,overflow,0,null,events);var s=u.Statuses.LastOrDefault(x=>x.Id==overflow);if(s!=null)ChangeValue(s,"hp",spare);}}else {bool alive=Living(u);u.Damage+=Math.Min(n,u.HP);if(alive && u.Dying)Defeat(src,u,events);}break;
                case "mp":u.MpSpent=gain?Math.Max(0,u.MpSpent-n):u.MpSpent+Math.Min(n,u.MP);if(!gain)CheckManaDefeat(src,u,events);break;
                case "primary":u.Primary=Math.Max(0,checked(u.Primary+amount));break;case "secondary":u.Secondary=Math.Max(0,checked(u.Secondary+amount));break;case "reaction":u.Reaction=Math.Max(0,checked(u.Reaction+amount));break;default:throw new InvalidOperationException(key);}
            events.Add(new BattleEvent("Resource",src.Id,u.Id,amount,key,cause:currentCast?.Cause));
        }
        bool ForcedDisplacementBonus(UnitState target,UnitState actor,string direction,out (StatusInstance status,double distance) result){
            result=default;
            if(direction!="away" || target==actor)return false;
            foreach(var st in actor.Statuses){
                var value=pack.Statuses[st.Id]["pushBonus"];if(value==null)continue;
                result=(st,Expr.Number(value,UnitState.RankEnv(st.Level,actor.Strength(st))));return true;
            }
            return false;
        }
        Vec3 PushPoint(UnitState source,UnitState target,Vec3 at,double meters,string direction,Vec3? aim=null)
        {
            var vec=source==target ? Direction(at,aim ?? at) : Direction(source.Position,at);
            if(source==target && vec.Equals(default(Vec3)))vec=BattleForward(source);
            if(direction=="toward" || direction=="back")vec=vec*(-1);
            var end=at+vec*Math.Max(0,meters);return spatial.ClampDisplacement(at,end,target.Radius);
        }
        IEnumerable<UnitState> Opportunities(UnitState mover,Vec3 from,Vec3 to) {
            var a=new SpatialUnit(mover.Id,from,mover.Radius);var b=new SpatialUnit(mover.Id,to,mover.Radius);
            foreach(var enemy in State.Units.Where(Living)) {
                string skillId=(string)enemy.Def.Data["reactionSkillId"];if(skillId==null || enemy.HasFlag("noReacting") || !State.Hostility.IsHostile(mover.FactionId,enemy.FactionId))continue;
                var skill=(JObject)pack.Skills[skillId];double r=(double)skill["range"];var e=Spatial(enemy);
                if((!mover.HasFlag("hidden") || skill["tags"]?.Values<string>().Contains("reveal")==true) && CanPay(enemy,skill,"reaction") && CanInvoke(enemy,(JArray)skill["steps"]) && spatial.GetEdgeToEdgeDistance(e,a)<=r && spatial.GetEdgeToEdgeDistance(e,b)>r && Visible(enemy.Position,from,TrajectoryType.Linear))yield return enemy;
            }
        }
        void Walk(UnitState source,UnitState mover,MovePath path,bool forced,bool budget,List<BattleEvent> events,bool interruptible=true)
        {
            var ctx=Context(source,mover,currentCast);var start=mover.Position; ctx["distance"]=path.Meters;
            Process(forced?"displace":"move",ctx,f=> {
                FireOn(f,events);double limit=Math.Clamp((double)ctx["distance"],0,path.Meters),moved=0;
                var marks=new JArray(); double startBonus=mover.NextMoveBonus;
                bool evadeDeparture=false;
                foreach(var sample in Limit(path,limit).Samples()) {
                    if(BlockedBySummon(mover,sample.Position) || !Living(mover) || mover.HasFlag("noMoving") || !forced && mover.HasFlag("noActing"))break;
                    var from=mover.Position;var step=Context(source,mover,currentCast);step["terrainMarks"]=new JArray();
                    step["from"]=new JArray(from.X,from.Y,from.Z);step["to"]=new JArray(sample.Position.X,sample.Position.Y,sample.Position.Z);
                    bool ok=Process("pathStep",step,s=>{
                        FireOn(s,events);
                        if(!forced && mover.Stat("FLIGHT")<=0)foreach(var enemy in Opportunities(mover,from,sample.Position).ToArray()) {
                            double bypass=mover.Stat("BLOCK_BYPASS")+(currentCast?.BlockBonus??0)/100;
                            if(bypass>0 && rng.Next()<bypass)continue;
                            if(currentCast?.AvoidBelowLevel is int threshold && (Math.Max(1,enemy.Stat("LEVEL",1))<threshold ||
                                currentCast.AvoidAdvantage && RollPercent(mover)<.5))continue;
                            if(!evadeDeparture && FreeDisengage(mover)){evadeDeparture=true;mover.UsedDisengage=true;events.Add(new BattleEvent("Disengage",mover.Id));}
                            if(evadeDeparture)break;
                            if(!Living(mover) || mover.HasFlag("noActing") || mover.HasFlag("noMoving") || !mover.Position.Equals(from))break;
                            React(enemy,mover,(string)enemy.Def.Data["reactionSkillId"],events,currentCast?.Cause);
                        }
                        if(!Living(mover) || !forced && mover.HasFlag("noActing") || mover.HasFlag("noMoving") || !mover.Position.Equals(from)){s.Cancelled=true;return;}
                        if(mover.Stat("FLIGHT")<=0)foreach(var n in State.Surfaces.At(sample.Position)) {
                            ((JArray)step["terrainMarks"]).Add(new JObject{["kind"]=n.Kind.ToString(),["sourceId"]=n.Owner ?? source.Id,["nodeId"]=n.Id});
                        }
                    },events);
                    if(!ok || !mover.Position.Equals(from) || !Living(mover))break;
                    var entered=State.Surfaces.zones.Where(z=>z.Rule["onEnter"]!=null && !z.Covers(mover.Position) && z.Covers(sample.Position)).ToArray();
                    var exited=State.Surfaces.zones.Where(z=>z.Rule["onExit"]!=null && z.Covers(mover.Position) && !z.Covers(sample.Position)).ToArray();
                    mover.Position=sample.Position;
                    foreach(var z in exited)ZoneEffects(z,"onExit",new List<UnitState>{mover},events);
                    foreach(var z in entered)ZoneEffects(z,"onEnter",new List<UnitState>{mover},events);
                    if(budget) mover.MoveMeters=Math.Max(0,mover.MoveMeters-(sample.Meters-moved)); moved=sample.Meters;
                    foreach(var mark in (JArray)step["terrainMarks"])marks.Add(mark);
                    if(interruptible && f.Find("action")?.Interrupted==true)break;
                }
                if(!forced && budget && moved>0 && startBonus>0) {
                    mover.NextMoveBonus=0; mover.MoveMeters=Math.Max(0,mover.MoveMeters-Math.Max(0,startBonus-moved));
                }
                events.Add(new BattleEvent(forced?"Displace":"Move",source.Id,mover.Id,moved,position:mover.Position,cause:currentCast?.Cause,path:Limit(path,moved)));
                if(!Living(mover))return;
                var arr=Context(source,mover,currentCast);arr["terrainMarks"]=marks;
                Process("arrive",arr,a=>{FireOn(a,events);bool crossedOoze=false;foreach(var mark in arr["terrainMarks"]) {
                    if(!Living(mover))break;var owner=ById((string)mark["sourceId"]) ?? source;
                    if(mark["statusId"]!=null)Apply(owner,mover,(string)mark["statusId"],0,null,events);
                    else switch((string)mark["kind"]){
                        case "PurpleOoze":
                            if(!crossedOoze && pack.Statuses["OozeFrenzy"]!=null){
                                crossedOoze=true;
                                if(mover.HasStatus("OozeCoated"))Apply(owner,mover,"OozeFrenzy",0,1,events);
                                Apply(owner,mover,"OozeCoated",0,null,events);
                            }
                            break;
                        case "Fire":Damage(owner,mover,(double)pack.Rules["fireStepDamage"],"fire",currentCast?.Cause,events);Apply(owner,mover,"Burning",0,null,events);break;case "Water":Apply(owner,mover,"Wet",0,null,events);break;case "ElectrifiedWater":Apply(owner,mover,"Wet",0,null,events);Shock(owner,mover,events,currentCast?.Cause);break;}
                }},events);
            },events);
        }
        static MovePath Limit(MovePath path,double meters)
        {
            if(meters>=path.Meters)return path;var list=new List<Vec3>{path.Points[0]};
            for(int i=1;i<path.Points.Count && meters>0;i++){var a=path.Points[i-1];var b=path.Points[i];double len=Vec3.Distance(a,b);list.Add(len<=meters ? b : a+(b-a)*(meters/len));meters-=len;}
            return new MovePath(list);
        }
        IEnumerable<SurfaceReaction> Element(SurfaceGraph graph,JObject ins,CastPlan plan,UnitState actor,IEnumerable<SpatialUnit> all,IEnumerable<UnitState> hits)
        {
            if((string)ins["kind"]=="Quicklime") {
                var result=graph.NeutralizeOoze(plan.Shape);
                if(result!=null)yield return result;
                yield break;
            }
            var kind=(string)ins["kind"];
            if((bool?)ins["onHit"]==true && !hits.Any())yield break;
            if(kind=="Impact" || kind=="Ember") {
                foreach(var r in graph.FoundryReactions(kind,plan.Shape,actor.Id,all.ToArray(),(int)pack.Rules["fireTurns"],(int)pack.Rules["steamTurns"]))yield return r;
                yield break;
            }
            var element=(SurfaceKind)Enum.Parse(typeof(SurfaceKind),(string)ins["kind"]);
            int turns=(int)pack.Rules[element==SurfaceKind.Fire?"fireTurns":element==SurfaceKind.Water?"waterTurns":element==SurfaceKind.PurpleOoze?"oozeTurns":"electrifiedTurns"];
            var units=all.ToList(); IEnumerable<SpatialShape> footprints;
            if(plan.Shape.Kind==ShapeKind.Chain)footprints=hits.Select(t=>SpatialShape.Circle(t.Position,t.Radius));
            else footprints=new[]{plan.Shape};
            if(element>=SurfaceKind.ThinIce) turns=4;
            foreach(var shape in footprints)foreach(var reaction in graph.Apply(element,shape,actor.Id,turns,units,pack.Rules)) yield return reaction;
        }
        void ApplyElement(JObject ins,UnitState actor,CastPlan plan,List<BattleEvent> events)
        {
            if((bool?)ins["onHit"]==true && plan.HitCount==0)return;
            events.Add(new BattleEvent("Surface",actor.Id,detail:(string)ins["kind"],position:plan.Aim,presentationId:(string)plan.Skill["presentationId"],cause:plan.LastImpact ?? plan.Cause));int causal=events.Count-1;
            var existing=new HashSet<string>(State.Surfaces.Nodes.Select(n=>n.Id),StringComparer.Ordinal);
            var seen=new HashSet<(string,string)>();
            foreach(var r in Element(State.Surfaces,ins,plan,actor,State.Units.Where(Living).Select(Spatial),plan.Targets.Where(u=>!plan.Missed.Contains(u.Id)))) {
                existing.UnionWith(r.NodeIds);
                if(r.Kind!="ignite" && actor.Def.Passive?["reactionMp"] is JToken mp && actor.LastReactionRound!=State.Round){actor.LastReactionRound=State.Round;Resource(actor,actor,"mp",(int)mp,true,null,events);}
                events.Add(new BattleEvent("Reaction",actor.Id,detail:r.Kind,position:r.Position,presentationId:"reaction."+r.Kind,cause:causal,surfaceIds:r.NodeIds));int cause=events.Count-1;
                foreach(var id in r.UnitIds){if(!seen.Add((r.Kind,id)))continue;var u=State.Unit(id);
                    switch(r.Kind){case "ignite":Apply(actor,u,"Burning",(int)plan.Level,null,events);break;case "electrify":Shock(actor,u,events,cause);break;case "explode":Damage(actor,u,(double)pack.Rules["oozeExplosionDamage"],"fire",cause,events);break;
                        case "shatter_to_water": Apply(actor,u,"Wet",0,null,events); Apply(actor,u,"Prone",0,null,events); break;
                        case "oil_ignite": Damage(actor,u,13,"fire",cause,events); break;
                        case "ash_flash": Damage(actor,u,18,"lightning",cause,events,ignoreDefense:1); break;
                        case "quench_steam":case "extinguish":case "steam":foreach(var s in u.Statuses.Where(s=>s.Id=="Burning" || r.Kind=="steam" && s.Id=="Wet").ToArray())Remove(actor,u,s,events);break;}
                }
            }
            // Newly laid footprints belong to the primary beat; changed/removed nodes belong to their reaction beat.
            var surface=events[causal];
            events[causal]=new BattleEvent(surface.Kind,surface.SourceId,detail:surface.Detail,position:surface.Position,presentationId:surface.PresentationId,cause:surface.Cause,
                surfaceIds:State.Surfaces.Nodes.Select(n=>n.Id).Where(id=>!existing.Contains(id)));
        }
        void Shock(UnitState src,UnitState u,List<BattleEvent> events,int? cause) {
            Damage(src,u,(double)pack.Rules["electrifyDamage"],"lightning",cause,events);if(!Living(u))return;
            Apply(src,u,"Shocked",0,null,events);if(!u.HasStatus("Shocked"))return;
            Order(src,u,-1,false,events);
        }
        void RoundTick(bool start,List<BattleEvent> events)
        {
            foreach(var u in State.Units.Where(u=>u.Alive).OrderByDescending(u=>u.Initiative).ToArray()) {
                Process(start?"roundStart":"roundEnd",Context(u,u),f=>{
                    FireOn(f,events);if(start){if(Living(u) && u.Stat("MP_TICK")>0)Resource(u,u,"mp",Count(u.Stat("MP_TICK")*Math.Max(0,1+u.Stat("MP_TICK_PCT")/100)),true,null,events);if(Living(u) && u.Stat("HP_REGEN")>0 && u.Stat("HP_TICK_BLOCK")==0)Resource(u,u,"hp",Count(u.Stat("HP_REGEN")),true,null,events);return;}
                    if(Living(u))FoundryTick(u,events);
                    foreach(var s in u.Statuses.ToArray()){if(!u.Statuses.Contains(s))continue;
                        if(s.Id=="Burning" && Living(u))Damage(ById(s.SourceId)??u,u,(double)pack.Rules["burningDamage"],"fire",null,events);
                        if(s.Remaining.HasValue && --s.Remaining<=0)Remove(ById(s.SourceId)??u,u,s,events);
                    }
                },events);
            }
            TickZones(start,events);
            if(!start)State.Surfaces.TickEnd();
        }
    }
}
