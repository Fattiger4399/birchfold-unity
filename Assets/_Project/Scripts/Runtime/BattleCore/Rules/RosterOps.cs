using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class BattleEngine
    {
        static JObject CastItem(UnitState u,JToken s) {
            var invocation=s["steps"]?.FirstOrDefault(i=>(string)i["op"]=="invokeItem" && (string)i["slot"]=="pocket");
            return invocation==null?null:u.MatchingItems("pocket",(string)invocation["tag"]).FirstOrDefault(i=>!u.ItemCounts.TryGetValue((string)i["id"],out var left)||left>0);
        }
        static int ItemAdjustment(UnitState u,JToken s,string field) => s["itemCast"]?[field] is JToken value?
            Count(Expr.Number(value,UnitState.RankEnv(u.EffectiveLevel((JObject)s)))):0;
        static bool MatchesInvocation(CastPlan plan) => plan?.Skill["itemCast"] is JObject cast && plan.Item?["tags"]?.Values<string>().Contains((string)cast["tag"])==true;
        static double InvocationFactor(CastPlan plan,string field) => MatchesInvocation(plan) && plan.Skill["itemCast"][field] is JToken value?
            Expr.Number(value,UnitState.RankEnv(plan.Level)):1;
        Vec3 BattleForward(UnitState unit) {
            var enemy=State.Units.Where(u=>u.Alive && State.Hostility.IsHostile(unit.FactionId,u.FactionId)).OrderBy(u=>Vec3.DistanceXZ(unit.Position,u.Position)).FirstOrDefault();
            return enemy==null?new Vec3(1,0,0):Direction(unit.Position,enemy.Position);
        }
        bool BlinkAllowed(Vec3 from,Vec3 to,double level)=>!State.Surfaces.Zones.Any(z=>z.Rule["stats"]?["BLINK_BARRIER"]!=null && z.Strength>level && (z.Covers(from)||z.Covers(to)));
        double FormationDepth(UnitState unit) {
            if(unit==null)return 0;
            var dir=BattleForward(unit);
            return State.Units.Where(u=>u.FactionId==unit.FactionId && u.Alive).Select(u=>(u.Position.X-unit.Position.X)*dir.X+(u.Position.Z-unit.Position.Z)*dir.Z).DefaultIfEmpty().Max();
        }
        public static double SkillRange(UnitState u,JToken skill) {
            var modifier=skill["itemCast"];
            double range=(double)skill["range"];
            if(skill["rangeStatus"] is JObject reach && u.Statuses.Any(st=>st.Id==(string)reach["statusId"] && u.Strength(st)>=(double)reach["threshold"]))range+=(double)reach["bonus"];
            if((bool?)modifier?["redirectSelf"]!=true && CastItem(u,skill)?["castRange"] is JToken itemRange)range=(double)itemRange;
            if(modifier?["rangeBonus"]==null && skill["rangeBonus"]==null)return range;
            var rank=UnitState.RankEnv(u.EffectiveLevel((JObject)skill));
            if(modifier?["rangeBonus"] is JToken extra)range+=Expr.Number(extra,rank);
            if(skill["rangeBonus"] is JToken bonus)range+=Expr.Number(bonus,rank);
            return range;
        }
        public static int SkillCost(UnitState u,JToken s) {
            var item=CastItem(u,s);
            double itemMp=(double?)item?["castMp"]??0;
            if(itemMp>0){var factor=s["itemCast"]?["mpFactor"];itemMp=Math.Max(0,itemMp*(factor==null?1:Expr.Number(factor,UnitState.RankEnv(u.EffectiveLevel((JObject)s))))-(item["tags"].Values<string>().Contains("scroll")?u.Stat("SCROLL_DISCOUNT"):0));}
            double extra=s["extraMp"]==null?0:Expr.Number(s["extraMp"],UnitState.RankEnv(u.EffectiveLevel((JObject)s)));extra+=((double?)s["mpCostFraction"]??0)*u.MaxMP;
            if(extra==0 && s["mpPerLevel"]==null && itemMp==0 && ((int)s["mpCost"]==0 || u.Stat("MP_DISCOUNT")==0))return (int)s["mpCost"];
            double cost=extra+itemMp+((double?)s["mpPerLevel"]??0)*u.EffectiveLevel((JObject)s)+(int)s["mpCost"]-(s["tags"]?.Values<string>().Contains("magic")==true?u.Stat("SPELL_MP_DISCOUNT"):0);
            if(s["tags"]?.Values<string>().Contains("magic")==true)cost+=u.Stat("MP_SURCHARGE")-(u.ZoneCastStat?.Invoke(s,"SPELL_MP_DISCOUNT")??0);
            double discount=u.Stat("MP_DISCOUNT");return Count(discount>0 && cost>0?Math.Max(1,cost-discount):cost);
        }
        public void SetSkillLevel(string unitId,string skillId,int level) {
            var u=State.Unit(unitId);u.SetSkillLevel(skillId,level);RefreshCharges(u,false);
        }
        public void SetPracticeLevel(string id,int level) {
            if(State.EncounterId!="encounter.battle_gym")throw new InvalidOperationException("Practice only");
            var u=State.Unit(id);
            foreach(string key in u.Def.Skills.Values<string>())u.SetSkillLevel(key,level);
            RefreshCharges(u,false);
            foreach(var zone in State.Surfaces.zones.Where(z=>z.Creator==u))zone.Strength=zone.Level=u.EffectiveLevel(zone.Skill);
        }
        void RefreshCharges(UnitState u,bool refill) {
            foreach(var (rule,level) in u.Modifiers) {
                if(rule["chargeStatus"] is not JToken key)continue;
                string id=(string)key;
                var charge=u.Statuses.FirstOrDefault(s=>s.Id==id);
                bool fresh=charge==null;
                if(fresh){charge=new StatusInstance {Id=id,SourceId=u.Id};u.Statuses.Add(charge);}
                charge.Level=level;
                double cap=Math.Max(0,Expr.Number(rule["capacity"],UnitState.RankEnv(level))-charge.Value("penalty"));
                charge.Values["capacity"]=cap;
                charge.Values["strength"]=refill?cap:fresh?Math.Min(cap,4):Math.Min(charge.Value("strength"),cap);
            }
        }
        IEnumerable<Vec3> Centers(JObject ins,CastPlan p,UnitState caster) {
            if((string)ins["anchor"]=="caster"){yield return caster.Position;yield break;}
            yield return p.Aim;
            int extra=((int?)ins["positions"]??1)+(ins["extraPositions"]==null?0:Count(Expr.Number(ins["extraPositions"],UnitState.RankEnv(p.Level))))-1;
            foreach(var at in p.Targets.Select(t=>t.Position).Where(pos=>Vec3.DistanceXZ(pos,p.Aim)>.1).Distinct().Take(extra))yield return at;
        }
        bool CanPlaceZones(CastPlan p,UnitState actor) => !p.Skill["steps"].OfType<JObject>().Any(i=>(string)i["op"]=="zone" &&
            Centers(i,p,actor).Any(at=>!State.Surfaces.CanPlace(i,p.Level,at)));
        void TickZones(bool start,List<BattleEvent> events) {
            if(!start)return;
            foreach(var z in State.Surfaces.zones.ToArray()) {
                if(z.Follower!=null && (!z.Follower.Alive || z.Follower.Dying)){State.Surfaces.zones.Remove(z);continue;}
                if(z.Created>=State.Round)continue;
                var units=State.Units.Where(u=>Living(u) && z.Covers(u.Position)).ToList();
                ZoneEffects(z,"onTick",units,events);
                if(z.Persistent || --z.Remaining>0)continue;
                State.Surfaces.zones.Remove(z);
                events.Add(new BattleEvent("ZoneExpired",z.Owner,detail:z.Id,position:z.Center,footprint:SpatialShape.Circle(z.Center,z.Radius),presentationId:(string)z.Skill["presentationId"]));
                ZoneEffects(z,"onExpire",units,events);
            }
        }
        void ZoneEffects(EnvironmentZone z,string key,List<UnitState> units,List<BattleEvent> events) {
            if((string)z.Rule["side"]=="ally")units=units.Where(u=>u.FactionId==z.Faction).ToList();
            if(z.Rule[key] is not JArray steps || steps.Count==0)return;
            var creator=State.Unit(z.Owner);
            var p=new CastPlan {Skill=z.Skill,Level=z.Level,Aim=z.Center,Shape=SpatialShape.Circle(z.Center,z.Radius),Targets=units};
            var old=currentCast;currentCast=p;
            try {Process("zone",Context(creator,null,p),f=>Steps(steps,creator,null,p,f,events,UnitState.RankEnv(z.Level,z.Strength)),events);}
            finally {currentCast=old;}
        }
        bool BlockedBySummon(UnitState mover,Vec3 p)=>State.Units.Any(u=>u!=mover && u.HasTag("obstacle") && Living(u) &&
            Vec3.DistanceXZ(p,u.Position)<mover.Radius+u.Radius);
        double RollPercent(UnitState unit) {
            double roll=rng.Next();
            var luck=unit.Statuses.FirstOrDefault(s=>pack.Statuses[s.Id]["advantageCharges"]!=null && s.Value("strength")>=1);
            var rollState=unit.Statuses.FirstOrDefault(s=>pack.Statuses[s.Id]["rollMode"]!=null);
            if(rollState!=null){roll=(string)pack.Statuses[rollState.Id]["rollMode"]=="advantage"?Math.Min(roll,rng.Next()):Math.Max(roll,rng.Next());ChangeValue(rollState,"strength",-1);if(rollState.Value("strength")<1)unit.Statuses.Remove(rollState);}
            if(luck==null)return roll;
            ChangeValue(luck,"strength",-1);return Math.Min(roll,rng.Next());
        }
        bool InterceptAttack(UnitState unit,List<BattleEvent> events) {
            var st=unit.Statuses.FirstOrDefault(s=>pack.Statuses[s.Id]["decoy"]!=null && s.Value("strength")>=1);
            if(st==null)return false;
            var rule=pack.Statuses[st.Id]["decoy"];double used=st.Value("spent");
            if(rng.Next()>=Math.Max((double)rule["min"],(double)rule["chance"]-used*(double)rule["decay"]))return false;
            st.Values["spent"]=used+1;ChangeValue(st,"strength",-1);if(st.Value("strength")<=0)Remove(unit,unit,st,events);
            events.Add(new BattleEvent("Decoy",unit.Id,unit.Id));return true;
        }
        void RosterOp(JObject i,UnitState actor,UnitState target,JObject env,CastPlan plan,ProcessFrame frame,List<BattleEvent> events) {
            double N(string k)=>Expr.Number(i[k],env);
            switch((string)i["op"]) {
                case "radial":
                    var center=target.Position;double radius=N("radius");
                    foreach(var victim in State.Units.Where(u=>Living(u) && Vec3.DistanceXZ(u.Position,center)<=radius+u.Radius).ToArray())
                        Steps((JArray)i["steps"],actor,victim,plan,frame,events,env);
                    break;
                case "triggerSkill":
                    var recipient=(string)i["recipient"]=="source"?ById((string)frame.Ctx["sourceId"]):(string)i["recipient"]=="self"?actor:target;
                    if(!Living(recipient) || !Living(actor))break;
                    string id=(string)i["skillId"];var reaction=OneTargetPlan(id,recipient,plan);reaction.Level=actor.EffectiveLevel(reaction.Skill);reaction.DirectionAim=recipient.Position;reaction.InitialDistance=Distance(actor,recipient);
                    if((bool?)i["mirrorRoll"]==true){reaction.InheritedHit=(int)frame.Ctx["hit"]!=0;reaction.InheritedCrit=(int)frame.Ctx["critical"]!=0;}
                    if(Living(actor) && Living(recipient) && !actor.HasFlag("noReacting") && Distance(actor,recipient)<=SkillRange(actor,reaction.Skill) &&
                        (reaction.Skill["requires"]==null || Expr.Bool(reaction.Skill["requires"],EnvironmentFor(actor,recipient,frame,reaction))) && CanSummon(actor,recipient,reaction))
                        CastAction(actor,reaction,"reaction",events);
                    break;
                case "adjustIncoming":
                    var incoming=frame.Find("damage");if(incoming!=null)incoming.Ctx["rawDamage"]=Math.Max(0,(double)incoming.Ctx["rawDamage"]+N("amount"));break;
                case "scatter":
                    double angle=rng.Next()*2*Math.PI;var endpoint=target.Position+new Vec3(Math.Cos(angle),0,Math.Sin(angle))*N("distance");
                    if(BlinkAllowed(target.Position,endpoint,plan.Level)){target.Position=spatial.ClampDisplacement(target.Position,endpoint,target.Radius);events.Add(new BattleEvent("Teleport",actor.Id,target.Id,position:target.Position));}break;
                case "sacrifice":Sacrifice(i,actor,target,plan,env,events);break;
                case "shareDamage":var damageFrame=frame.Find("damage");if(damageFrame!=null)ShareDamage(i,actor,target,env,damageFrame,events);break;
                case "trainBonuses":{
                    var training=actor.Statuses.FirstOrDefault(st=>st.Id==(string)i["statusId"]);
                    if(training==null)break;
                    var ids=actor.Def.Skills.Values<string>().Where(key=>(string)pack.Skills[key]["passiveRule"]?["bonusGroup"]==(string)i["group"] && actor.SkillLevel(key)>1).ToList();
                    var selected=new List<string>();
                    while(ids.Count>0 && selected.Count<Count(N("count"))){int at=rng.Int(ids.Count);selected.Add(ids[at]);ids.RemoveAt(at);}
                    training.BonusSkills=selected.ToArray();break;
                }
                case "chooseBonuses":
                    foreach(var bonus in actor.Modifiers.Where(p=>(string)p.rule["bonusGroup"]==(string)i["group"]).OrderBy(p=>actor.BonusPriority(p.rule)).ThenByDescending(p=>p.level).Take(Count(N("count")))){
                        var st=Apply(actor,actor,(string)bonus.rule["linkedStatus"],bonus.level,Count(N("duration")),events);
                        if(st!=null)st.Values["strength"]=bonus.level;
                    }break;
                case "randomBranch":
                    var branches=(JArray)i["branches"];double roll=rng.Next()*branches.Sum(b=>(double)b["weight"]);
                    foreach(var branch in branches){roll-=(double)branch["weight"];if(roll<0){Steps((JArray)branch["steps"],actor,target,plan,frame,events,env);break;}}break;
                case "adjustPractice":
                    var practice=actor.Statuses.FirstOrDefault(s=>s.Id==(string)i["statusId"]);
                    if(practice!=null && practice.Value("locked")==0) {
                        if((bool?)i["lockZero"]==true){practice.Values["locked"]=1;practice.Values["levelValue"]=0;}
                        practice.Values["levelValue"]=Math.Max(0,practice.Value("levelValue")+N("delta"));
                        practice.Values["strength"]=practice.Value("levelValue");
                        events.Add(new BattleEvent("PracticeLevel",actor.Id,amount:practice.Value("levelValue"),detail:practice.Id));
                    }
                    break;
                case "consumeStatus":
                    var charge=target.Statuses.FirstOrDefault(s=>s.Id==(string)i["statusId"]);
                    if(charge!=null){ChangeValue(charge,"strength",-N("amount"));if(charge.Value("strength")<=0)Remove(actor,target,charge,events);}
                    break;
                case "reactDefense":
                    if(actor.Reaction<=0 || actor.HasFlag("noReacting") || actor.Dying || actor.Id!=(string)frame.Ctx["targetId"])break;
                    if((string)i["mode"]=="dodge" && (bool?)frame.Ctx["autoHit"]==true)break;
                    double reactionRoll=RollPercent(actor);
                    if((string)i["mode"]=="block" && actor.Stat("BLOCK_ADVANTAGE")>0)reactionRoll=Math.Min(reactionRoll,RollPercent(actor));
                    if(reactionRoll>=N("chance"))break;
                    actor.Reaction--;string mode=(string)i["mode"];var attacker=(string)frame.Ctx["sourceId"];
                    events.Add(new BattleEvent("DefenseReaction",actor.Id,attacker,detail:mode,cause:plan?.Cause));
                    if(mode=="dodge"){
                        plan?.Missed.Add(actor.Id);frame.Cancelled=true;
                        events.Add(new BattleEvent("Miss",attacker,actor.Id,detail:"battle.miss",cause:plan?.Cause));
                    } else frame.Ctx["rawDamage"]=Math.Max(0,(double)frame.Ctx["rawDamage"]*(1-Math.Clamp(N("amount"),0,1)));
                    break;
                case "zone":
                    var additions=new List<EnvironmentZone>();
                    foreach(var at in Centers(i,plan,actor)) {
                        if(!State.Surfaces.CanPlace(i,plan.Level,at)) continue;
                        var z=new EnvironmentZone {Rule=i,Skill=plan.Skill,Owner=actor.Id,Faction=actor.FactionId,Created=State.Round,
                            Follower=(bool?)i["followsOwner"]==true?actor:null,Level=plan.Level,Strength=N("strength"),Center=at,Radius=N("radius"),AnchorUnit=(string)i["anchor"]=="summoned"?(string)frame.Find("skill")?.Ctx["summonedId"]:null,Remaining=Math.Max(1,Count(N("duration")))};
                        additions.Add(z);
                        events.Add(new BattleEvent("ZoneCreated",actor.Id,detail:z.Id,amount:z.Remaining,position:at,footprint:SpatialShape.Circle(at,z.Radius)));
                    }
                    foreach(var z in additions)State.Surfaces.ReplaceCovered(z);
                    State.Surfaces.zones.AddRange(additions);
                    if((bool?)i["enterOnCreate"]==true)foreach(var zone in additions)ZoneEffects(zone,"onEnter",State.Units.Where(u=>Living(u) && zone.Covers(u.Position)).ToList(),events);
                    break;
                case "repeat":
                    for(int n=0;n<Math.Min(32,Count(N("count")));n++)Steps((JArray)i["steps"],actor,target,plan,frame,events);
                    break;
                case "revive":
                    if(target.Dying && !target.HasFlag("noHealing") && actor.FactionId==target.FactionId && (i["chance"]==null || rng.Next()<N("chance"))) {
                        foreach(var st in target.Statuses.Where(s=>pack.Statuses[s.Id]["flags"]?.Values<string>().Contains("dying")==true).ToArray())Remove(actor,target,st,events);
                        target.Damage=Math.Max(0,target.MaxHP-Math.Max(1,Count(N("amount"))));
                        events.Add(new BattleEvent("Revive",actor.Id,target.Id,target.HP));
                    }
                    break;
                case "teleport":
                    var prior=actor.Position;
                    if(!BlinkAllowed(prior,(bool?)i["swap"]==true?target.Position:plan.Aim,plan.Level))break;
                    actor.Position=i["distance"]!=null?spatial.ClampDisplacement(prior,prior+BattleForward(actor)*N("distance"),actor.Radius):
                        (bool?)i["swap"]==true ? target.Position : plan.Aim;
                    if((bool?)i["swap"]==true)target.Position=prior;
                    events.Add(new BattleEvent("Teleport",actor.Id,actor.Id,position:actor.Position));
                    if((bool?)i["swap"]==true)events.Add(new BattleEvent("Teleport",actor.Id,target.Id,position:target.Position));
                    break;
                case "declare":
                    actor.Declaration=(string)plan.Skill["id"];
                    events.Add(new BattleEvent("InitiativeDeclared",actor.Id,detail:actor.Declaration));
                    break;
                case "randomHeal":
                    Resource(actor,target,"hp",Count(rng.Next()*N("amount")),true,null,events);
                    break;
                case "statusEdit":
                    var eligible=target.Statuses.Where(s=>pack.Statuses[s.Id]["flags"]?.Values<string>().Contains("noCleanse")!=true &&
                        (i["statusId"]==null || s.Id==(string)i["statusId"]) && (i["tag"]==null || pack.Statuses[s.Id]["tags"]?.Values<string>().Contains((string)i["tag"])==true)
                        && (i["levelLimit"]==null || s.Level<=N("levelLimit"))).ToList();
                    if(eligible.Count==0){if(i["otherwise"] is JArray alt)Steps(alt,actor,target,plan,frame,events);break;}
                    var picked=(bool?)i["highest"]==true ? eligible.OrderByDescending(s=>s.Level).First() : (bool?)i["lowest"]==true?eligible.OrderBy(s=>s.Level).First():eligible[rng.Int(eligible.Count)];
                    double gap=(i["referenceLevel"]!=null?N("referenceLevel"):(double)env["SL"])-picked.Level;
                    if(i["chance"]!=null && (i["certainGap"]==null || gap<N("certainGap")) && RollPercent(actor)>=Math.Min(.95,N("chance")+(i["levelAdvantage"]==null?0:N("levelAdvantage")*Math.Max(0,gap))-(i["overLevelPenalty"]==null?0:N("overLevelPenalty")*Math.Max(0,-gap))))break;
                    if(i["extend"]!=null){if(picked.Remaining.HasValue)picked.Remaining+=Count(N("extend"));break;}
                    Remove(actor,target,picked,events);
                    if((bool?)i["transfer"]==true) {
                        var foes=State.Units.Where(u=>u!=target && Living(u) && State.Hostility.IsHostile(actor.FactionId,u.FactionId)).ToList();
                        var receiver=foes.Count==0?null:foes[rng.Int(foes.Count)];
                        if(receiver!=null && CanReceive(receiver,picked.Id)){
                            var transferred=Apply(actor,receiver,picked.Id,picked.Level,picked.Remaining,events);
                            if(transferred!=null){transferred.SourceId=picked.SourceId;transferred.Values=(JObject)picked.Values.DeepClone();}
                        }
                        else if(i["otherwise"] is JArray fallback)Steps(fallback,actor,target,plan,frame,events);
                    }
                    break;
                default:FormOp(i,actor,target,env,plan,frame,events);break;
            }
        }
    }
}

