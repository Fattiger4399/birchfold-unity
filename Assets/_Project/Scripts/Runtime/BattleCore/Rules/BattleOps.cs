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
            internal UnitState LastHit;
            internal int? Cause, LastImpact;
            internal int Level=1;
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
                var path=spatial.CalculateMovePath(actor.Position,move.Destination);
                if(path==null || !path.Complete || !path.Points[0].Equals(actor.Position) || path.Meters<=0 || Vec3.Distance(path.Points.Last(),move.Destination)>.01) return Invalid("move.unreachable");
                if(path.Meters>actor.MoveMeters+1e-8) return new PreviewResult { Error="move.unreachable", Path=path.Points, MoveCost=path.Meters };
                var terrain=new List<SurfaceNode>();var opponents=new HashSet<string>();var here=actor.Position;
                foreach(var p in path.Samples()) {terrain.AddRange(State.Surfaces.At(p.Position));foreach(var enemy in Opportunities(actor,here,p.Position))opponents.Add(enemy.Id);here=p.Position;}
                var effects=terrain.Select(n=>n.Kind.ToString()).Distinct().ToList();if(opponents.Count>0)effects.Add("opportunity");
                return new PreviewResult {Path=path.Points,MoveCost=path.Meters,SurfaceIds=terrain.Select(n=>n.Id).Distinct().ToArray(),Reactions=effects,Targets=opponents.OrderBy(id=>id,StringComparer.Ordinal).ToArray()};
            }
            var cast=(CastSkillCommand)command;
            if(cast.SkillId==null || !(pack.Skills[cast.SkillId] is JObject s) || !actor.Def.Skills.Values<string>().Contains(cast.SkillId)) return Invalid("skill.unknown");
            string pool=(string)s["actionKind"];
            if(pool!="primary" && pool!="secondary" || !CanPay(actor,s,pool)) return Invalid("skill.resource");
            var aim=cast.Aim; var to=ById(cast.TargetId); if(cast.TargetId!=null && !Living(to)) return Invalid("target.invalid");
            double range=(double)s["range"]; string kind=(string)s["shape"]; var traj=(TrajectoryType)Enum.Parse(typeof(TrajectoryType),(string)s["trajectory"]);
            var plan=new CastPlan { Skill=s,Aim=aim }; var from=actor.Position;
            bool targeted=kind=="Melee" || kind=="Chain";
            if(targeted && to==null) to=State.Units.Where(u=>Living(u) && u!=actor && Vec3.DistanceXZ(aim,u.Position)<=u.Radius+.01).OrderBy(u=>Vec3.DistanceXZ(aim,u.Position)).ThenBy(u=>u.Id,StringComparer.Ordinal).FirstOrDefault();
            if(targeted && (to==null || to==actor)) return Invalid("target.required");
            if(targeted) aim=plan.Aim=to.Position;
            if((targeted ? Distance(actor,to) : Vec3.DistanceXZ(from,aim))>range+1e-8 || !Visible(from,aim,traj)) return Invalid("target.blocked");
            var all=State.Units.Where(Living).Select(Spatial).ToArray();
            switch(kind) {
                case "Melee": plan.Shape=SpatialShape.Circle(aim,0); plan.Targets.Add(to); break;
                case "Chain":
                    plan.Shape=SpatialShape.Chain(from,range,(double)s["bounceRange"],(int)s["bounces"]); plan.Targets.Add(to);
                    for(int i=0;i<plan.Shape.Bounces;i++) {
                        var last=plan.Targets.Last(); var next=State.Units.Where(u=>Living(u) && State.Hostility.IsHostile(actor.FactionId,u.FactionId) && !plan.Targets.Contains(u) && Distance(last,u)<=plan.Shape.BounceRange && Visible(last.Position,u.Position,TrajectoryType.Linear)).OrderBy(u=>Distance(last,u)).ThenBy(u=>u.Id,StringComparer.Ordinal).FirstOrDefault();
                        if(next==null) break; plan.Targets.Add(next);
                    } break;
                default:
                    if(kind=="Circle") plan.Shape=SpatialShape.Circle(aim,(double)s["radius"]);
                    else {
                        if(Vec3.DistanceXZ(from,aim)<=1e-8) return Invalid("target.direction");
                        if(kind=="Cone") plan.Shape=SpatialShape.Cone(from,aim,range,(double)s["angleDegrees"]);
                        else {
                            double length=(double)s["length"]; var dir=Direction(from,aim); var end=from+dir*length;
                            if(!Visible(from,end,traj)) { double lo=0,hi=length; for(int j=0;j<32;j++){double mid=(lo+hi)/2;if(Visible(from,from+dir*mid,traj))lo=mid;else hi=mid;}end=from+dir*lo; }
                            plan.Shape=SpatialShape.Capsule(from,end,(double)s["width"]/2);
                        }
                    }
                    foreach(var id in spatial.QueryUnitsInShape(plan.Shape,all).Distinct().OrderBy(id=>id,StringComparer.Ordinal)) {
                        var u=State.Unit(id); if(kind!="Circle" && (actor==u || !Visible(from,u.Position,traj))) continue; plan.Targets.Add(u);
                    } break;
            }
            if(!CanInvoke(actor,(JArray)s["steps"],plan.Targets.Count))return Invalid("skill.item");
            var result=new PreviewResult { Cast=plan, DirectTargets=Array.AsReadOnly(plan.Targets.Select(u=>u.Id).ToArray()) }; var graph=State.Surfaces.Clone(); var projected=all.ToDictionary(u=>u.Id);
            var affected=new HashSet<string>(plan.Targets.Select(u=>u.Id)); var reactions=new List<string>(); var nodes=new List<string>();
            // Geometry preview deliberately assumes every primary hit; it never evaluates hit/crit rolls or fires gameplay triggers.
            foreach(var ins in s["steps"].Cast<JObject>()) {
                string op=(string)ins["op"];
                if(op=="surface") {
                    foreach(var r in Element(graph,ins,plan,actor,projected.Values,plan.Targets)) { reactions.Add(r.Kind); nodes.AddRange(r.NodeIds); affected.UnionWith(r.UnitIds); }
                } else if(op=="applyStatus" || op=="displace") foreach(var u in plan.Targets) {
                    var p=projected[u.Id]; var pos=p.Position;
                    if(op=="displace") pos=PushPoint(actor,u,pos,Expr.Number(ins["distance"],EnvironmentFor(actor,u,null,plan)),(string)ins["direction"]);
                    projected[u.Id]=new SpatialUnit(u.Id,pos,u.Radius,p.Wet || (string)ins["statusId"]=="Wet",p.Burning || (string)ins["statusId"]=="Burning");
                }
            }
            result.Targets=affected.OrderBy(id=>id,StringComparer.Ordinal).ToArray(); result.Reactions=reactions.Distinct().ToArray(); result.SurfaceIds=nodes.Distinct().ToArray(); return result;
        }
        bool CanPay(UnitState actor,JObject s,string pool) => (bool?)s["enabled"]!=false && actor.MP>=(int)s["mpCost"] && (pool=="primary" ? actor.Primary : pool=="secondary" ? actor.Secondary : actor.Reaction)>=(int)s["actionCost"];
        void Execute(IBattleCommand command,UnitState actor,PreviewResult plan,List<BattleEvent> events)
        {
            if(command is MoveCommand) { Walk(actor,actor,new MovePath(plan.Path),false,true,events); return; }
            CastAction(actor,plan.Cast,(string)plan.Cast.Skill["actionKind"],events);
        }
        static JObject Context(UnitState src, UnitState tgt, CastPlan plan=null) => new JObject { ["sourceId"]=src?.Id ?? "", ["targetId"]=tgt?.Id ?? "", ["skillId"]=(string)plan?.Skill?["id"] ?? "" };
        void CastAction(UnitState actor,CastPlan plan,string pool,List<BattleEvent> events)
        {
            var before=currentCast; currentCast=plan;
            try { Process("action",Context(actor,plan.Targets.FirstOrDefault(),plan),f=> {
                FireOn(f,events); if(!CanPay(actor,plan.Skill,pool) || !CanInvoke(actor,(JArray)plan.Skill["steps"],plan.Targets.Count) || !Living(actor)) { f.Cancelled=true;return; }
                int cost=(int)plan.Skill["actionCost"]; if(pool=="primary")actor.Primary-=cost;else if(pool=="secondary")actor.Secondary-=cost;else actor.Reaction-=cost;
                actor.MpSpent+=(int)plan.Skill["mpCost"];
                events.Add(new BattleEvent("SkillCast",actor.Id,amount:(int)plan.Skill["mpCost"],detail:(string)plan.Skill["id"],position:plan.Aim,presentationId:(string)plan.Skill["presentationId"],cause:plan.Cause,footprint:plan.Shape));plan.Cause=events.Count-1;
                ExecuteStepsSkill((string)plan.Skill["id"],actor,plan.Targets.FirstOrDefault(),plan,events);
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
            var env=new JObject { ["self"]=self,["target"]=other,["source"]=source==null || source==actor ? self : State.Snapshot(source),["owner"]=self,["unit"]=other,["ctx"]=frame?.Ctx ?? new JObject(),["skill"]=new JObject { ["id"]=(string)plan?.Skill?["id"] ?? "",["tags"]=plan?.Skill?["tags"] ?? new JArray() },["round"]=State.Round,["skillLevel"]=plan?.Level ?? 0 };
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
            }
            for(var ancestor=frame;ancestor!=null;ancestor=ancestor.Parent) if(ancestor.Type=="skill") {var u=ById((string)ancestor.Ctx["sourceId"]);if(u!=null)Collect(u,ancestor.Holder,pack.Skills[(string)ancestor.Ctx["skillId"]]?["triggers"]);}
            foreach(var hit in hits) {
                var t=hit.trigger; string w=(string)t["window"]; if(w!=null && !InSchedulerWindow(w) && frame.Find(w.Substring(3))==null)continue;
                var target=ById((string)frame.Ctx["targetId"]) ?? hit.owner; var plan=currentCast;
                if(t["condition"]!=null && !Expr.Bool(t["condition"],EnvironmentFor(hit.owner,target,frame,plan)))continue;
                if(!processes.Trigger(hit.holder,t,()=>Steps((JArray)t["effects"],hit.owner,target,plan,frame,events))) events.Add(new BattleEvent("TriggerReentrant",hit.owner.Id,detail:(string)t["id"]));
                if(point=="pre" && frame.Cancelled) return;
            }
        }
        IEnumerable<UnitState> Selected(string name,UnitState actor,UnitState target,CastPlan plan,ProcessFrame f)
        {
            if(name=="targets") return plan?.Targets ?? (IEnumerable<UnitState>)new[]{target ?? actor};
            UnitState one=name=="source" ? ById((string)f.Ctx["sourceId"]) : name=="owner" ? ById(actor.OwnerUnitId) : name=="self" ? actor : name=="summoned" ? ById((string)f.Find("skill")?.Ctx["summonedId"]) : target;
            return one==null ? Array.Empty<UnitState>() : new[]{one};
        }
        void Steps(JArray steps,UnitState actor,UnitState target,CastPlan plan,ProcessFrame frame,List<BattleEvent> events)
        {
            foreach(var ins in steps.Cast<JObject>()) {
                if(frame.Cancelled || frame.Find("action")?.Interrupted==true) return;
                string op=(string)ins["op"]; bool HasTarget=ins["target"]!=null;
                var targets=HasTarget ? Selected((string)ins["target"],actor,target,plan,frame).ToArray() : new[]{target ?? actor};
                foreach(var u in targets) {
                    if(frame.Cancelled || frame.Find("action")?.Interrupted==true)return;
                    if(u==null || !u.Alive || (HasTarget && op!="attack" && frame.Type=="skill" && plan?.Missed.Contains(u.Id)==true)) continue;
                    var env=EnvironmentFor(actor,u,frame,plan);
                    if(ins["if"]!=null && !Expr.Bool(ins["if"],env))continue;
                    double Number(string key) => Expr.Number(ins[key],env);
                    switch(op) {
                        case "attack":
                            if(plan!=null && plan.Shape.Kind==ShapeKind.Chain && frame.Type=="skill" && (string)ins["target"]=="targets") {
                                int i=plan.Targets.IndexOf(u); if(i>0 && plan.Missed.Contains(plan.Targets[i-1].Id)){plan.Missed.Add(u.Id);break;}
                            }
                            Attack(ins,actor,u,plan,frame,events); break;
                        case "damage": Damage(actor,u,Number("amount"),(string)ins["damageType"],plan?.Cause,events); break;
                        case "cancel": frame.Cancelled=true;break;
                        case "interrupt": {var action=frame.Find("action");if(action!=null)action.Interrupted=true;break;}
                        case "ctx.set": {string k=(string)ins["key"]; if(frame.Ctx[k]==null)throw new InvalidOperationException("Not a writable input: "+k);frame.Ctx[k]=Expr.Eval(ins["value"],env);break;}
                        case "ctx.addFlat": case "ctx.addPercent": {string k=op=="ctx.addFlat" ? "flats" : "item"; frame.Ctx[k]=(double)frame.Ctx[k]+Number("value");break;}
                        case "ctx.addInput": case "ctx.setInput": {string k=(string)ins["key"]; if(frame.Ctx[k]==null)throw new InvalidOperationException("Unknown calc input: "+k);frame.Ctx[k]=(op=="ctx.addInput"?(double)frame.Ctx[k]:0)+Number("value");break;}
                        case "ctx.addTerrain": ((JArray)frame.Ctx["terrainMarks"]).Add(new JObject { ["sourceId"]=actor.Id,["statusId"]=ins["statusId"] });break;
                        case "gainResource": case "loseResource": Resource(actor,u,(string)ins["resource"],Count(Number("amount")),op=="gainResource",(string)ins["overflowStatusId"],events);break;
                        case "removeStatus": foreach(var s in u.Statuses.ToArray()) { bool byId=(string)ins["statusId"]==s.Id, byTag=ins["tag"]!=null && (pack.Statuses[s.Id]["tags"] as JArray)?.Values<string>().Contains((string)ins["tag"])==true && (pack.Statuses[s.Id]["flags"] as JArray)?.Values<string>().Contains("noCleanse")!=true; if((byId || byTag) && (ins["belowLevel"]==null || s.Level<Number("belowLevel")))Remove(actor,u,s,events); }break;
                        case "applyStatus": Apply(actor,u,(string)ins["statusId"],plan?.Level ?? 0,ins["duration"]==null ? (int?)null : Math.Max(1,(int)Number("duration")),events);break;
                        case "modifyStatusValue": {var s=u.Statuses.FirstOrDefault(v=>v.Id==(string)ins["statusId"]);if(s!=null)ChangeValue(s,(string)ins["name"],Number("delta"));break;}
                        case "modifyOrder": case "setOrder": Order(actor,u,op=="setOrder"?Number("value"):Number("delta"),op=="setOrder",events);break;
                        case "modifyInitiative": ShiftNextInitiative(u,Number("delta"));break;
                        case "endPhase": EndPhaseFor(actor,(string)ins["scope"]);break;
                        case "move": case "displace": {
                            double d=Number("distance"); if(ins["distanceMax"]!=null){double max=Number("distanceMax");if(max<d)throw new InvalidOperationException("Inverted displacement range");if(max>d)d+=(max-d)*rng.Next();}
                            string dir=(string)ins["direction"]; if(dir=="random")dir=rng.Next()<.5 ? "toward":"away";
                            if(u.HasFlag("noMoving"))break;
                            var end=PushPoint(actor,u,u.Position,d,dir,plan?.Aim); bool forced=op=="displace";
                            var path=forced ? new MovePath(new[]{u.Position,end}) : spatial.CalculateMovePath(u.Position,end);
                            if(path!=null && path.Complete)Walk(actor,u,path,forced,false,events,(bool?)ins["interruptible"]??true);break;}
                        case "castSkill": {var id=(string)ins["skillId"];var nested=OneTargetPlan(id,u,plan);nested.Level=ins["level"]!=null ? Count(Number("level")) : plan?.Level??1;ExecuteStepsSkill(id,actor,u,nested,events);break;}
                        case "react": {var enemy=ById((string)frame.Ctx["sourceId"]);if(actor==enemy)enemy=u; React(actor,enemy,(string)ins["skillId"],events,plan?.Cause);break;}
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
            events.Add(new BattleEvent("Opportunity",actor.Id,enemy.Id,detail:"battle.opportunity",cause:cause));plan.Cause=events.Count-1;CastAction(actor,plan,"reaction",events);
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
            if((bool?)ins["useWeaponType"]==true)type=(string)caller.Find("skill")?.Ctx["weaponType"] ?? type;
            double Input(string key,UnitState unit,double fallback) {
                var inputs=(JObject)env.DeepClone();foreach(var k in pack.StatNames)inputs[k]=unit.Stat(k);
                if(ins[key+"Params"] is JObject pars)foreach(var p in pars.Properties())inputs[p.Name]=Expr.Number(p.Value,env);
                double b=ins[key+"Base"]==null?fallback:Expr.Number(ins[key+"Base"],inputs);inputs["base"]=b;return Calc(key,(string)ins[key+"Formula"],b,inputs,actor,target,events);
            }
            double precision=Input("precision",actor,actor.Stat("HIT_CHANCE",1));double evade=Input("evade",target,0)+(State.Surfaces.InSteam(target.Position)?(double)pack.Rules["steamDodgeBonus"]:0);
            var ctx=Context(actor,target,plan);ctx["chance"]=precision-evade;ctx["critChance"]=actor.Stat("CRIT_CHANCE");
            Process("attack",ctx,f=> {
                if(!echo)f.Echo=()=>{if(Living(actor)&&Living(target))Attack(ins,actor,target,plan,caller,events,true);};
                FireOn(f,events);double chance=(double)ctx["chance"];
                if(rng.Next()>=chance) {plan?.Missed.Add(target.Id);events.Add(new BattleEvent("Miss",actor.Id,target.Id,detail:"battle.miss",cause:plan?.Cause));return;}
                plan?.Missed.Remove(target.Id);if(plan!=null)plan.LastHit=target;
                bool crit=rng.Next()<(double)ctx["critChance"];
                events.Add(new BattleEvent(crit?"Crit":"Hit",actor.Id,target.Id,detail:crit?"battle.crit":"battle.hit",cause:plan?.Cause));int impact=events.Count-1;if(plan!=null)plan.LastImpact=impact;
                double raw=Input("damage",actor,0)*(crit ? actor.Stat("CRIT_MULTIPLIER",(double?)pack.Rules["critMultiplier"] ?? 1) : 1);
                Damage(actor,target,raw,type,impact,events);
            },events);
        }
        void Damage(UnitState actor,UnitState target,double raw,string type,int? cause,List<BattleEvent> events)
        {
            if(!Living(target))return;
            var ctx=Context(actor,target,currentCast);ctx["rawDamage"]=raw;ctx["damageType"]=type;
            Process("damage",ctx,f=> {
                FireOn(f,events);raw=(double)ctx["rawDamage"];type=(string)ctx["damageType"];
                if(type==null || !DamageTypes.Contains(type))throw new InvalidOperationException("Unknown damage type: "+type);
                string attr=type=="cold" ? "ICE" : type.ToUpperInvariant();
                int final=0;
                if(raw>0) {
                    string d=attr+"_DEFENSE",r=attr+"_RESIST_PCT";double def=target.Stat(d);
                    def=Calc("defense","defense",def,new JObject{["base"]=def,["panel"]=target.PercentBucket(d+"_PCT",false),["status"]=target.PercentBucket(d+"_PCT",true),["skillLevel"]=0},actor,target,events);
                    double reduction=Calc("reduction","reduction",def/raw,new JObject{["defense"]=def,["damage"]=raw,["resist"]=0,["panel"]=target.PercentBucket(r,false),["status"]=target.PercentBucket(r,true)},actor,target,events);
                    final=Math.Max(1,checked((int)(raw*(1-reduction)-target.Stat(attr+"_RESIST_FLAT"))));
                }
                ctx["final"]=final;int remain=final;
                foreach(var shield in target.Statuses.Where(s=>(pack.Statuses[s.Id]["flags"] as JArray)?.Values<string>().Contains("tempHp")==true && s.Value("hp")>0).OrderBy(s=>s.Remaining ?? (long)int.MaxValue+1).ToArray()) {
                    if(remain<=0)break;int absorbed=Math.Min(remain,(int)shield.Value("hp"));remain-=absorbed;shield.Values["hp"]=shield.Value("hp")-absorbed;
                    events.Add(new BattleEvent("ShieldAbsorbed",actor.Id,target.Id,absorbed,shield.Id,cause:cause));if(shield.Value("hp")<=0)Remove(actor,target,shield,events);
                }
                int lost=Math.Min(target.HP,remain); target.Damage+=lost;events.Add(new BattleEvent("Damage",actor.Id,target.Id,lost,type,cause:cause));
                if(final>0 && actor.FactionId!=target.FactionId && !State.Hostility.IsHostile(actor.FactionId,target.FactionId)) { State.Hostility.Set(actor.FactionId,target.FactionId,true);events.Add(new BattleEvent("Hostile",actor.Id,target.Id,cause:cause)); }
                if(target.HP==0 && final>0)Defeat(actor,target,events);
            },events);
        }
        void Defeat(UnitState src,UnitState target,List<BattleEvent> events) => Process("defeat",Context(src,target,currentCast),f=>{FireOn(f,events);events.Add(new BattleEvent("Defeat",src.Id,target.Id,cause:currentCast?.Cause));},events);
        void Order(UnitState src,UnitState target,double n,bool set,List<BattleEvent> events) {
            var ctx=Context(src,target,currentCast);ctx["delta"]=set?0:n;ctx["setTo"]=set ? new JValue(n) : JValue.CreateNull();
            Process("modifyOrder",ctx,f=>{FireOn(f,events);target.Order=Count((double?)ctx["setTo"]??target.Order+(double)ctx["delta"]);events.Add(new BattleEvent("Order",src.Id,target.Id,target.Order,cause:currentCast?.Cause));},events);
        }
        void Apply(UnitState src,UnitState target,string id,int level,int? duration,List<BattleEvent> events) {
            if(!Living(target))return;var ctx=Context(src,target,currentCast);ctx["statusId"]=id;
            Process("applyStatus",ctx,f=>{FireOn(f,events);id=(string)ctx["statusId"];var def=pack.Statuses[id] ?? throw new InvalidOperationException("Unknown status: "+id);var s=(string)def["stacking"]=="refresh" ? target.Statuses.FirstOrDefault(v=>v.Id==id) : null;
                if(s==null){s=new StatusInstance { Id=id };if(def["values"] is JObject vals)foreach(var p in vals.Properties())s.Values[p.Name]=InstanceValue(p.Name,(double)p.Value["initial"]);target.Statuses.Add(s);}
                s.SourceId=src.Id;s.Level=level;s.Remaining=duration ?? (int?)def["duration"];events.Add(new BattleEvent("StatusApplied",src.Id,target.Id,s.Level,id,cause:currentCast?.Cause));},events);
        }
        void Remove(UnitState src,UnitState target,StatusInstance s,List<BattleEvent> events) {
            var ctx=Context(src,target,currentCast);ctx["statusId"]=s.Id;Process("removeStatus",ctx,f=>{if(!target.Statuses.Remove(s))return;FireOn(f,events);events.Add(new BattleEvent("StatusRemoved",src.Id,target.Id,detail:s.Id,cause:currentCast?.Cause));},events);
        }
        static double InstanceValue(string name,double value) => name=="volume" ? value : Math.Truncate(value);
        void ChangeValue(StatusInstance s,string key,double delta) {
            var def=pack.Statuses[s.Id]["values"][key];
            s.Values[key]=InstanceValue(key,Math.Clamp(s.Value(key)+delta,(double?)def["min"]??double.NegativeInfinity,(double?)def["max"]??double.PositiveInfinity));
        }
        void Resource(UnitState src,UnitState u,string key,int n,bool gain,string overflow,List<BattleEvent> events) {
            int amount=gain ? n : -n;
            switch(key){case "hp":if(gain){if(u.HasFlag("noHealing"))return;int spare=Math.Max(0,n-u.Damage);u.Damage=Math.Max(0,u.Damage-n);if(spare>0&&overflow!=null){Apply(src,u,overflow,0,null,events);var s=u.Statuses.LastOrDefault(x=>x.Id==overflow);if(s!=null)ChangeValue(s,"hp",spare);}}else {bool alive=Living(u);u.Damage+=Math.Min(n,u.HP);if(alive && u.Dying)Defeat(src,u,events);}break;
                case "mp":u.MpSpent=gain?Math.Max(0,u.MpSpent-n):u.MpSpent+Math.Min(n,u.MP);break;
                case "primary":u.Primary=Math.Max(0,checked(u.Primary+amount));break;case "secondary":u.Secondary=Math.Max(0,checked(u.Secondary+amount));break;case "reaction":u.Reaction=Math.Max(0,checked(u.Reaction+amount));break;default:throw new InvalidOperationException(key);}
            events.Add(new BattleEvent("Resource",src.Id,u.Id,amount,key,cause:currentCast?.Cause));
        }
        Vec3 PushPoint(UnitState source,UnitState target,Vec3 at,double meters,string direction,Vec3? aim=null)
        {
            var vec=source==target ? Direction(at,aim ?? at) : Direction(source.Position,at);
            if(direction=="toward" || direction=="back")vec=vec*(-1);
            var end=at+vec*Math.Max(0,meters);return spatial.ClampDisplacement(at,end,target.Radius);
        }
        IEnumerable<UnitState> Opportunities(UnitState mover,Vec3 from,Vec3 to) {
            var a=new SpatialUnit(mover.Id,from,mover.Radius);var b=new SpatialUnit(mover.Id,to,mover.Radius);
            foreach(var enemy in State.Units.Where(Living)) {
                string skillId=(string)enemy.Def.Data["reactionSkillId"];if(skillId==null || enemy.HasFlag("noReacting") || !State.Hostility.IsHostile(mover.FactionId,enemy.FactionId))continue;
                var skill=(JObject)pack.Skills[skillId];double r=(double)skill["range"];var e=Spatial(enemy);
                if(CanPay(enemy,skill,"reaction") && CanInvoke(enemy,(JArray)skill["steps"]) && spatial.GetEdgeToEdgeDistance(e,a)<=r && spatial.GetEdgeToEdgeDistance(e,b)>r && Visible(enemy.Position,from,TrajectoryType.Linear))yield return enemy;
            }
        }
        void Walk(UnitState source,UnitState mover,MovePath path,bool forced,bool budget,List<BattleEvent> events,bool interruptible=true)
        {
            var ctx=Context(source,mover,currentCast);var start=mover.Position; ctx["distance"]=path.Meters;
            Process(forced?"displace":"move",ctx,f=> {
                FireOn(f,events);double limit=Math.Clamp((double)ctx["distance"],0,path.Meters),moved=0;
                var marks=new JArray();
                foreach(var sample in Limit(path,limit).Samples()) {
                    if(!Living(mover) || mover.HasFlag("noMoving") || !forced && mover.HasFlag("noActing"))break;
                    var from=mover.Position;var step=Context(source,mover,currentCast);step["terrainMarks"]=new JArray();
                    step["from"]=new JArray(from.X,from.Y,from.Z);step["to"]=new JArray(sample.Position.X,sample.Position.Y,sample.Position.Z);
                    bool ok=Process("pathStep",step,s=>{
                        FireOn(s,events);
                        if(!forced)foreach(var enemy in Opportunities(mover,from,sample.Position).ToArray()) {
                            if(!Living(mover) || mover.HasFlag("noActing") || mover.HasFlag("noMoving") || !mover.Position.Equals(from))break;
                            React(enemy,mover,(string)enemy.Def.Data["reactionSkillId"],events,currentCast?.Cause);
                        }
                        if(!Living(mover) || !forced && mover.HasFlag("noActing") || mover.HasFlag("noMoving") || !mover.Position.Equals(from)){s.Cancelled=true;return;}
                        foreach(var n in State.Surfaces.At(sample.Position)) {
                            ((JArray)step["terrainMarks"]).Add(new JObject{["kind"]=n.Kind.ToString(),["sourceId"]=n.Owner ?? source.Id,["nodeId"]=n.Id});
                        }
                    },events);
                    if(!ok || !mover.Position.Equals(from) || !Living(mover))break;
                    mover.Position=sample.Position;
                    if(budget) mover.MoveMeters=Math.Max(0,mover.MoveMeters-(sample.Meters-moved)); moved=sample.Meters;
                    foreach(var mark in (JArray)step["terrainMarks"])marks.Add(mark);
                    if(interruptible && f.Find("action")?.Interrupted==true)break;
                }
                events.Add(new BattleEvent(forced?"Displace":"Move",source.Id,mover.Id,moved,position:mover.Position,cause:currentCast?.Cause,path:Limit(path,moved)));
                if(!Living(mover))return;
                var arr=Context(source,mover,currentCast);arr["terrainMarks"]=marks;
                Process("arrive",arr,a=>{FireOn(a,events);foreach(var mark in arr["terrainMarks"]) {
                    if(!Living(mover))break;var owner=ById((string)mark["sourceId"]) ?? source;
                    if(mark["statusId"]!=null)Apply(owner,mover,(string)mark["statusId"],0,null,events);
                    else switch((string)mark["kind"]){case "Fire":Damage(owner,mover,(double)pack.Rules["fireStepDamage"],"fire",currentCast?.Cause,events);Apply(owner,mover,"Burning",0,null,events);break;case "Water":Apply(owner,mover,"Wet",0,null,events);break;case "ElectrifiedWater":Apply(owner,mover,"Wet",0,null,events);Shock(owner,mover,events,currentCast?.Cause);break;}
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
            var element=(SurfaceKind)Enum.Parse(typeof(SurfaceKind),(string)ins["kind"]);
            int turns=(int)pack.Rules[element==SurfaceKind.Fire?"fireTurns":element==SurfaceKind.Water?"waterTurns":element==SurfaceKind.PurpleOoze?"oozeTurns":"electrifiedTurns"];
            var units=all.ToList(); IEnumerable<SpatialShape> footprints;
            if(plan.Shape.Kind==ShapeKind.Chain)footprints=hits.Select(t=>SpatialShape.Circle(t.Position,t.Radius));
            else footprints=new[]{plan.Shape};
            foreach(var shape in footprints)foreach(var reaction in graph.Apply(element,shape,actor.Id,turns,units,pack.Rules)) yield return reaction;
        }
        void ApplyElement(JObject ins,UnitState actor,CastPlan plan,List<BattleEvent> events)
        {
            events.Add(new BattleEvent("Surface",actor.Id,detail:(string)ins["kind"],position:plan.Aim,presentationId:(string)plan.Skill["presentationId"],cause:plan.LastImpact ?? plan.Cause));int causal=events.Count-1;
            var existing=new HashSet<string>(State.Surfaces.Nodes.Select(n=>n.Id),StringComparer.Ordinal);
            var seen=new HashSet<(string,string)>();
            foreach(var r in Element(State.Surfaces,ins,plan,actor,State.Units.Where(Living).Select(Spatial),plan.Targets.Where(u=>!plan.Missed.Contains(u.Id)))) {
                existing.UnionWith(r.NodeIds);
                events.Add(new BattleEvent("Reaction",actor.Id,detail:r.Kind,position:r.Position,presentationId:"reaction."+r.Kind,cause:causal,surfaceIds:r.NodeIds));int cause=events.Count-1;
                foreach(var id in r.UnitIds){if(!seen.Add((r.Kind,id)))continue;var u=State.Unit(id);
                    switch(r.Kind){case "ignite":Apply(actor,u,"Burning",plan.Level,null,events);break;case "electrify":Shock(actor,u,events,cause);break;case "explode":Damage(actor,u,(double)pack.Rules["oozeExplosionDamage"],"fire",cause,events);break;
                        case "extinguish":case "steam":foreach(var s in u.Statuses.Where(s=>s.Id=="Burning" || r.Kind=="steam" && s.Id=="Wet").ToArray())Remove(actor,u,s,events);break;}
                }
            }
            // Newly laid footprints belong to the primary beat; changed/removed nodes belong to their reaction beat.
            var surface=events[causal];
            events[causal]=new BattleEvent(surface.Kind,surface.SourceId,detail:surface.Detail,position:surface.Position,presentationId:surface.PresentationId,cause:surface.Cause,
                surfaceIds:State.Surfaces.Nodes.Select(n=>n.Id).Where(id=>!existing.Contains(id)));
        }
        void Shock(UnitState src,UnitState u,List<BattleEvent> events,int? cause) {
            Damage(src,u,(double)pack.Rules["electrifyDamage"],"lightning",cause,events);if(!Living(u))return;bool already=u.HasStatus("Shocked");
            Apply(src,u,"Shocked",0,null,events);if(!u.HasStatus("Shocked"))return;
            Order(src,u,-1,false,events);if(!already)u.MoveMeters*=(double)pack.Rules["shockMoveMultiplier"];
        }
        void RoundTick(bool start,List<BattleEvent> events)
        {
            foreach(var u in State.Units.Where(u=>u.Alive).OrderByDescending(u=>u.Initiative).ToArray()) {
                Process(start?"roundStart":"roundEnd",Context(u,u),f=>{
                    FireOn(f,events);if(start)return;
                    foreach(var s in u.Statuses.ToArray()){if(!u.Statuses.Contains(s))continue;
                        if(s.Id=="Burning" && Living(u))Damage(ById(s.SourceId)??u,u,(double)pack.Rules["burningDamage"],"fire",null,events);
                        if(s.Remaining.HasValue && --s.Remaining<=0)Remove(ById(s.SourceId)??u,u,s,events);
                    }
                },events);
            }
            if(!start)State.Surfaces.TickEnd();
        }
    }
}
