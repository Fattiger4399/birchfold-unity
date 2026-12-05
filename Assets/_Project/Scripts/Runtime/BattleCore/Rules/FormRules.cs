using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class UnitState
    {
        internal bool StatusEnabled(StatusInstance status)
        {
            var definition=pack.Statuses[status.Id];
            if(definition["statEquipment"]!=null && !Equipped((string)definition["statEquipment"]))return false;
            if(definition["requiresStrength"] is not JObject gate)return true;
            var parent=Statuses.FirstOrDefault(s=>s.Id==(string)gate["statusId"]);
            return parent!=null && Strength(parent)>=(double)gate["minimum"] && StatusEnabled(parent);
        }
        internal bool FormActive(string id)=>Statuses.Any(s=>s.Id==id && StatusEnabled(s));
        public bool FormAllows(JToken skill)=>skill["formStatus"]==null || FormActive((string)skill["formStatus"]);
        public string Appearance {
            get {
                for(int i=Statuses.Count-1;i>=0;i--){
                    var status=Statuses[i];
                    if(pack.Statuses[status.Id]["appearance"] is JToken value && StatusEnabled(status))return (string)value;
                }
                return null;
            }
        }
    }

    public sealed partial class BattleEngine
    {
        void AddFormEnvironment(JObject env,UnitState actor,UnitState target,CastPlan plan,ProcessFrame frame)
        {
            var point=target?.Position??actor.Position;
            var owned=State.Surfaces.zones.FirstOrDefault(z=>z.Creator==actor && z.Covers(point));
            env["inOwnedZone"]=owned!=null;
            env["ownedZoneLevel"]=State.Surfaces.zones.FirstOrDefault(z=>z.Creator==actor && z.Covers(plan?.Aim??point))?.Level??0;
            env["zoneDamageType"]=(string)owned?.Rule["damageType"]??"";
            env["inLight"]=State.Surfaces.zones.Any(z=>z.Covers(point) && new[]{"light","sunlight"}.Contains((string)z.Rule["element"]));
            env["incomingType"]=(string)frame?.Find("damage")?.Ctx["damageType"]??"";
            env["lastCritical"]=plan?.LastCritical??false;
        }

        void CheckManaDefeat(UnitState source,UnitState target,List<BattleEvent> events)
        {
            if(!target.HasFlag("manaLife") || target.MP>0 || target.Dying)return;
            var form=target.ActiveStatuses.First(st=>pack.Statuses[st.Id]["depletedStatus"]!=null);
            if(Apply(source,target,(string)pack.Statuses[form.Id]["depletedStatus"],form.Level,null,events)!=null)
                Defeat(source,target,events);
        }

        void BuffAlongPath(JArray steps,UnitState actor,Vec3 from,Vec3 to,CastPlan plan,ProcessFrame frame,List<BattleEvent> events)
        {
            var path=SpatialShape.Capsule(from,to,actor.Radius);
            foreach(var ally in State.Units.Where(u=>Living(u) && u!=actor && u.FactionId==actor.FactionId && path.Covers(u.Position,u.Radius)))
                Steps(steps,actor,ally,plan,frame,events);
        }

        void AddCharge(UnitState actor,UnitState target,string id,int level,double initial,double increment,int duration,int extend,List<BattleEvent> events)
        {
            if(!CanReceive(target,id))return;
            var charge=target.Statuses.FirstOrDefault(st=>st.Id==id);
            if(charge!=null){ChangeValue(charge,"strength",increment);charge.Remaining+=extend;return;}
            charge=Apply(actor,target,id,level,duration,events);
            if(charge!=null)ChangeValue(charge,"strength",initial);
        }

        void FormOp(JObject i,UnitState actor,UnitState target,JObject env,CastPlan plan,ProcessFrame frame,List<BattleEvent> events)
        {
            double N(string field)=>Expr.Number(i[field],env);
            string id=(string)i["statusId"];
            switch((string)i["op"]){
                case "assistMove":{
                    if(target.FactionId!=actor.FactionId || target.HasFlag("noMoving"))break;
                    Vec3 direction=BattleForward(target)*((string)i["direction"]=="back"?-1:1);
                    var destination=spatial.ClampDisplacement(target.Position,target.Position+direction*N("distance"),target.Radius);
                    Walk(actor,target,new MovePath(new[]{target.Position,destination}),true,false,events);
                    break;}
                case "evadeReach":{
                    var incoming=frame.Find("attack");
                    var attacker=ById((string)incoming?.Ctx["sourceId"]);
                    var dir=attacker==null?BattleForward(actor)*-1:Direction(attacker.Position,actor.Position);
                    var end=spatial.ClampDisplacement(actor.Position,actor.Position+dir*N("distance"),actor.Radius);
                    Walk(actor,actor,new MovePath(new[]{actor.Position,end}),true,false,events);
                    if(incoming!=null && attacker!=null && pack.Skills[(string)incoming.Ctx["skillId"]] is JObject skill && Distance(actor,attacker)>SkillRange(attacker,skill))
                        {incoming.Ctx["outOfReach"]=true;incoming.Cancelled=true;}
                    break;}
                case "retryCheck":{
                    var check=frame;
                    while(check!=null && check.Type!="save" && check.Type!="accuracyCheck")check=check.Parent;
                    if(check!=null && (int?)check.Ctx["passed"]==0 && RollPercent(target)<Math.Clamp((double)check.Ctx["chance"]+N("amount")/100,0,1))check.Ctx["passed"]=1;
                    break;}
                case "chargeStatus":
                    AddCharge(actor,target,id,(int)env["SL"],N("strength"),N("amount"),Count(N("duration")),Count(N("extend")),events);break;
                case "chargeFromDamage":{
                    var meter=target.Statuses.FirstOrDefault(st=>st.Id==(string)i["meterStatus"]);
                    if(meter==null)break;
                    double total=meter.Value("meter")+N("amount"),threshold=Math.Max(1,N("threshold"));
                    int earned=Count(total/threshold);meter.Values["meter"]=total-earned*threshold;
                    if(earned>0)AddCharge(actor,target,id,(int)env["SL"],earned,earned,2+earned,earned,events);
                    break;}
                case "lifeShield":{
                    var duration=Count(N("duration"));double capacity=N("amount")+N("extra");
                    var ward=Apply(actor,target,id,(int)env["SL"],duration>0?duration:(int?)null,events);
                    if(ward!=null){ward.Values["maximum"]=capacity;ward.Values["hp"]=N("amount");target.Damage=target.MaxHP-1;}
                    break;}
                case "restoreShield":{
                    var ward=target.Statuses.FirstOrDefault(st=>st.Id==id);
                    if(ward!=null)ward.Values["hp"]=Math.Min(ward.Value("maximum"),ward.Value("hp")+N("amount"));break;}
                case "growZone":GrowTerritory(i,actor,env,plan,frame,events);break;
                case "zonePulse":{
                    var zones=State.Surfaces.zones.Where(z=>z.Owner==actor.Id && z.Id==(string)i["zoneId"]).ToArray();
                    var selected=new HashSet<string>();
                    foreach(var zone in zones){
                        var targets=State.Units.Where(u=>Living(u) && zone.Covers(u.Position) &&
                            ((string)i["side"]=="ally"?u.FactionId==actor.FactionId:State.Hostility.IsHostile(actor.FactionId,u.FactionId)) && selected.Add(u.Id)).ToList();
                        var local=new CastPlan{Skill=plan.Skill,Level=plan.Level,Aim=zone.Center,Shape=SpatialShape.Circle(zone.Center,zone.Radius),Targets=targets,Cause=plan.Cause};
                        Steps((JArray)i["steps"],actor,targets.FirstOrDefault()??actor,local,frame,events);
                    }
                    break;}
                default:throw new InvalidOperationException("Unknown instruction "+i["op"]);
            }
        }

        void GrowTerritory(JObject step,UnitState actor,JObject env,CastPlan plan,ProcessFrame frame,List<BattleEvent> events)
        {
            var skill=(JObject)pack.Skills[(string)step["skillId"]];
            var definition=skill["territory"];
            string id=(string)step["zoneId"];
            double level=actor.EffectiveLevel(skill);
            var previous=State.Surfaces.zones.Where(z=>z.Owner==actor.Id && z.Id==id).ToArray();
            bool seed=(bool?)step["seed"]==true;
            if(seed && previous.Length>0 || !seed && previous.Length==0)return;
            var dir=Direction(actor.Position,plan?.DirectionAim??actor.Position);
            if(dir.Equals(default(Vec3)))dir=BattleForward(actor);
            var added=new List<EnvironmentZone>();
            foreach(int sign in (bool?)step["both"]==true?new[]{1,-1}:new[]{1}){
                var travel=dir*sign;
                var edge=seed?actor.Position:previous.OrderByDescending(z=>Vec3.DotXZ(z.Center-actor.Position,travel)).First().Center;
                for(int n=0;n<Count(Expr.Number(step["count"],env));n++){
                    var point=seed?edge:spatial.ClampDisplacement(edge,edge+travel*RosterExpansion.MetresPerCell,0);
                    if(!seed && Vec3.DistanceXZ(point,edge)<1 || previous.Concat(added).Any(z=>z.Covers(point)))break;
                    edge=point;
                    var overlapping=State.Surfaces.zones.Where(z=>z.Covers(point)).ToArray();
                    var dark=overlapping.Where(z=>definition["blockedElements"].Values<string>().Contains((string)z.Rule["element"])).ToArray();
                    var protection=actor.Statuses.FirstOrDefault(st=>st.Id==(string)definition["protectionStatus"]);
                    if(dark.Any(z=>protection==null || z.Level>=protection.Level))break;
                    foreach(var z in dark)State.Surfaces.zones.Remove(z);
                    var traits=State.Surfaces.At(point).Select(nod=>nod.Kind.ToString()).Concat(overlapping.Select(z=>(string)z.Rule["element"]));
                    var variant=!seed && previous.Length>0?previous[0].Rule:definition["variants"].First(v=>!v["traits"].Any() || v["traits"].Values<string>().Intersect(traits).Any());
                    var rule=(JObject)variant.DeepClone();rule["zoneId"]=id;rule["permanent"]=true;rule["element"]="nature";rule["nonInteractive"]=true;
                    var zone=new EnvironmentZone{Creator=actor,Owner=actor.Id,Faction=actor.FactionId,Rule=rule,Skill=skill,Center=point,Radius=.76,Strength=level,Level=level,Created=State.Round};
                    added.Add(zone);State.Surfaces.zones.Add(zone);
                    events.Add(new BattleEvent("ZoneCreated",actor.Id,detail:id,position:point,footprint:SpatialShape.Circle(point,zone.Radius)));
                }
            }
            if(step["steps"] is not JArray effects || plan==null)return;
            var enemies=State.Units.Where(u=>Living(u) && State.Hostility.IsHostile(actor.FactionId,u.FactionId) && added.Any(z=>z.Covers(u.Position))).ToList();
            if(step["limit"]!=null){
                var remaining=new List<UnitState>(enemies);enemies.Clear();
                while(remaining.Count>0 && enemies.Count<Count(Expr.Number(step["limit"],env))){int at=rng.Int(remaining.Count);enemies.Add(remaining[at]);remaining.RemoveAt(at);}
            }
            var cast=new CastPlan{Skill=plan.Skill,Level=plan.Level,Aim=plan.Aim,Targets=enemies,Cause=plan.Cause,Shape=plan.Shape};
            Steps(effects,actor,enemies.FirstOrDefault(),cast,frame,events);
        }
    }
}
