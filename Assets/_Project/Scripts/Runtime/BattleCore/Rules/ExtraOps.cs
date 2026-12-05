using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class BattleEngine
    {
        JObject PickItem(UnitState actor,JObject ins,Dictionary<string,int> counts)
        {
            int amount=(int?)ins["amount"] ?? 1; string tag=(string)ins["tag"];
            return actor.MatchingItems((string)ins["slot"],tag).FirstOrDefault(i=> (!counts.TryGetValue((string)i["id"],out int left) || left>=amount));
        }
        bool CanInvoke(UnitState actor,JArray steps,int targets=1,CastPlan plan=null)
        {
            int visits=0;
            var activeItems=new HashSet<string>(StringComparer.Ordinal);
            bool Walk(JArray list,Dictionary<string,int> counts,int count)
            {
                if(list==null) return true;
                if(++visits>65536)throw new InvalidOperationException("Item projection exceeded 65536 target/branch visits");
                foreach(JObject i in list) {
                    if(i["if"]!=null)continue;
                    switch((string)i["op"]) {
                        case "repeat":
                            int repeats=Count(Expr.Number(i["count"],UnitState.RankEnv(plan?.Level??1)));for(int j=0;j<Math.Min(32,repeats);j++)if(!Walk((JArray)i["steps"],counts,count))return false;
                            break;
                        case "save":
                            for(int k=0;k<((string)i["target"]=="targets" ? count : 1);k++) {
                                var alt=new Dictionary<string,int>(counts); if(!Walk((JArray)i["onFail"],alt,count) || !Walk((JArray)i["onPass"],counts,count)) return false;
                                foreach(var pair in alt) counts[pair.Key]=Math.Min(counts[pair.Key],pair.Value);
                            } break;
                        case "castSkill":
                            var skill=pack.Skills[(string)i["skillId"]]; if((bool?)skill["enabled"]!=false)
                                for(int k=0;k<((string)i["target"]=="targets" ? count : 1);k++) if(!Walk((JArray)skill["steps"],counts,1))return false;
                            break;
                        case "invokeItem":
                            var item=PickItem(actor,i,counts); if(item==null) { if((bool?)i["optional"]!=true)return false; break; }
                            bool ProjectItem(JObject choice,Dictionary<string,int> remaining) {
                                string id=(string)choice["id"];
                                if(remaining.ContainsKey(id))remaining[id]-=(int?)i["amount"]??1;
                                if(activeItems.Count>=256 || !activeItems.Add(id))return false;
                                try{return Walk((JArray)choice["useSteps"],remaining,count);}
                                finally{activeItems.Remove(id);}
                            }
                            if((bool?)i["random"]!=true){if(!ProjectItem(item,counts))return false;break;}
                            var before=new Dictionary<string,int>(counts);
                            foreach(var choice in actor.MatchingItems((string)i["slot"],(string)i["tag"])) {
                                if(before.TryGetValue((string)choice["id"],out int left) && left<((int?)i["amount"]??1))continue;
                                var branch=new Dictionary<string,int>(before);
                                if(!ProjectItem(choice,branch))return false;
                                foreach(var entry in branch)counts[entry.Key]=Math.Min(counts[entry.Key],entry.Value);
                            }
                            break;
                    }
                }
                return true;
            }
            return Walk(steps,new Dictionary<string,int>(actor.ItemCounts),targets);
        }
        void ExtraOp(JObject ins, UnitState actor, UnitState target, JObject env, CastPlan plan, ProcessFrame frame,List<BattleEvent> events)
        {
            string op=(string)ins["op"];
            var ctx=new JObject { ["sourceId"]=actor.Id,["targetId"]=target?.Id ?? "",["skillId"]=plan?.Skill?["id"] };
            switch (op)
            {
                case "echoAttack":
                    if (frame.Type!="attack") throw new InvalidOperationException("echoAttack requires post:attack");
                    var echo=frame.Echo; frame.Echo=null; echo?.Invoke(); return;
                case "removeUnit":
                    if(target==null || !target.Alive) return;
                    ctx["reason"]=(string)ins["reason"] ?? "effect";
                    Process("defeat",ctx,f=>{ FireOn(f,events); target.Alive=false; events.Add(new BattleEvent("Despawn",actor.Id,target.Id,detail:(string)ctx["reason"],cause:plan?.Cause)); },events); return;
                case "summon":
                    int quantity=ins["count"]==null?1:Count(Expr.Number(ins["count"],env));
                    double level=ins["level"]==null?1:Expr.Number(ins["level"],env);
                    if(!FitsCapacity(actor,(string)ins["unitId"],level,quantity,null)) {events.Add(new BattleEvent("SummonRejected",actor.Id,detail:"capacity"));return;}
                    for(int spawn=0;spawn<quantity;spawn++){
                        ctx=Context(actor,target,plan);ctx["unitId"]=ins["unitId"]; ctx["actImmediately"]=(bool?)ins["actImmediately"]==true || ins["immediateAt"]!=null && (double)env["SL"]>=(int)ins["immediateAt"] ? 1 : 0;
                        var aim=(bool?)ins["atCaster"]==true?actor.Position:plan?.Aim ?? actor.Position; ctx["position"]=ins["position"] ?? new JArray(aim.X,aim.Y,aim.Z);
                        Process("summon",ctx,f=>{
                            FireOn(f,events); string template=(string)ctx["unitId"], id=template;
                            for (int n=2; State.Units.Any(u=>u.Id==id); n++) id=template+"#"+n.ToString(CultureInfo.InvariantCulture);
                            var child=State.Spawn(new JObject { ["id"]=id,["unitId"]=template,["factionId"]=actor.FactionId,["controlMode"]=(bool?)ins["usePresets"]==true?"AIPreset":actor.ControlMode.ToString(),
                                ["ownerUnitId"]=actor.Id,["despawnOnOwnerDeath"]=(bool?)ins["despawnOnOwnerDeath"] ?? false,["position"]=ctx["position"] });
                            if(ins["level"]!=null){child.SummonLevel=level;child.SummonStats["LEVEL"]=level;}child.ClearOwnerStatus=(string)ins["clearOwnerStatus"];
                            if(ins["stats"] is JObject additions)foreach(var stat in additions.Properties())child.SummonStats[stat.Name]=Expr.Number(stat.Value,env);
                            if(ins["level"]!=null)foreach(var idSkill in child.Def.Skills.Values<string>())child.SetSkillLevel(idSkill,Math.Clamp((int)level,1,100));
                            if(ins["duration"]!=null)child.SummonRemaining=Math.Max(1,checked((int)Expr.Number(ins["duration"],env)));
                            child.JoinedRound=State.Round; child.SummonActNow=(int)ctx["actImmediately"]==1; ctx["targetId"]=id;
                            var skill=f.Find("skill"); if(skill!=null)skill.Ctx["summonedId"]=id;
                            RegisterSummon(child,child.SummonActNow,events);
                            events.Add(new BattleEvent("Summon",actor.Id,id,detail:template,position:child.Position,cause:plan?.Cause));
                        },events);
                    }
                    return;
                case "invokeItem":
                    var skillFrame=frame.Find("skill") ?? throw new InvalidOperationException("invokeItem outside skill");
                    string tag=(string)ins["tag"],slot=(string)ins["slot"]; int amount=(int?)ins["amount"] ?? 1;
                    var item=PickItem(actor,ins,actor.ItemCounts);
                    if((bool?)ins["random"]==true){var options=actor.MatchingItems(slot,tag).Where(i=>!actor.ItemCounts.TryGetValue((string)i["id"],out int left)||left>=amount).ToArray();if(options.Length>0)item=options[rng.Int(options.Length)];}
                    if(item==null) {
                        if ((bool?)ins["optional"]!=true)skillFrame.Cancelled=true;
                        events.Add(new BattleEvent("ItemUnavailable",actor.Id,detail:slot,cause:plan?.Cause)); return;
                    }
                    string itemId=(string)item["id"]; ctx["itemId"]=itemId; ctx["slot"]=slot;
                    Process("invokeItem",ctx,f=>{
                        FireOn(f,events); if(actor.ItemCounts.ContainsKey(itemId))actor.ItemCounts[itemId]-=amount;
                        events.Add(new BattleEvent("ItemUsed",actor.Id,target?.Id,amount,itemId,cause:plan?.Cause));
                        if(plan!=null) {
                            if(item["weapon"] is JObject weapon) {
                                var value=weapon["damage"];plan.Weapon=new JObject {["damageType"]=weapon["damageType"],["slot"]=item["slot"],["tags"]=item["tags"],["ranged"]=item["tags"]?.Values<string>().Contains("ranged_weapon")==true,
                                    ["damage"]=value is JObject?Expr.Number(value,env):(double)value};
                                skillFrame.Ctx["weaponType"]=plan.Weapon["damageType"];skillFrame.Ctx["weaponDamage"]=plan.Weapon["damage"];
                            }
                            if(item["useTriggers"]!=null )plan.Invoked.Add(item);
                        }
                        var previous=plan.Item;plan.Item=item;
                        var priorRecipient=plan.ItemRecipient;
                        if(MatchesInvocation(plan) && (bool?)plan.Skill["itemCast"]["redirectSelf"]==true)plan.ItemRecipient=target;
                        var priorDamage=plan.DamageFactor;var priorDuration=plan.DebuffDuration;var priorSave=plan.ForceSaveFail;
                        try {
                            plan.DamageFactor*=InvocationFactor(plan,"damageFactor");
                            if(MatchesInvocation(plan) && plan.Skill["itemCast"]["debuffDuration"]!=null)plan.DebuffDuration=Count(InvocationFactor(plan,"debuffDuration"));
                            if(MatchesInvocation(plan) && plan.Skill["itemCast"]["forceSaveFail"] is JToken fail)plan.ForceSaveFail=Expr.Bool(fail,UnitState.RankEnv(plan.Level));
                            Steps((JArray)item["useSteps"],actor,target,plan,f,events);
                        } finally { plan.ItemRecipient=priorRecipient;plan.Item=previous;plan.DamageFactor=priorDamage;plan.DebuffDuration=priorDuration;plan.ForceSaveFail=priorSave; }
                    },events); return;
                case "save":
                    ctx["kind"]=(string)ins["kind"] ?? "magic"; ctx["adjust"]=0; ctx["advantage"]=target.Stat("PUSH_ADVANTAGE")>0 && ins["onFail"]?.Any(e=>(string)e["op"]=="displace")==true ? 1 : 0; ctx["disadvantage"]=ins["disadvantage"]!=null && Expr.Bool(ins["disadvantage"],env)?1:0;
                    Process("save",ctx,f=>{
                        double chance;
                        if(ins["chance"]!=null)chance=Expr.Number(ins["chance"],env)+(double)ctx["adjust"];
                        else {
                            double accuracy=CheckValue("debuffAccuracy",actor), save=CheckValue("save",target);
                            ctx["saveValue"]=save; ctx["accuracy"]=accuracy;
                            chance=Expr.Number(pack.Formulas["saveChance"],new JObject { ["save"]=save,["accuracy"]=accuracy,["adjust"]=ctx["adjust"] });
                        }
                        ctx["chance"]=chance=Math.Min(1,Math.Max(0,chance)); double roll=RollPercent(target);
                        int adv=Math.Sign((double)ctx["advantage"]-(double)ctx["disadvantage"]);
                        if(adv!=0) { double other=rng.Next(); roll=adv>0 ? Math.Min(roll,other) : Math.Max(roll,other); }
                        ctx["roll"]=roll;ctx["passed"]=roll<chance ? 1 : 0; FireOn(f,events);
                        bool passed=(int)ctx["passed"]==1 && plan?.ForceSaveFail!=true;
                        if(ins["againstStatus"]!=null && pack.Statuses[(string)ins["againstStatus"]]["forcedFailStat"] is JToken penalty && target.Stat((string)penalty)>0)passed=false; events.Add(new BattleEvent("Save",actor.Id,target.Id,detail:passed?"pass":"fail",cause:plan?.Cause));
                        if(ins[passed?"onPass":"onFail"] is JArray branch)Steps(branch,actor,target,plan,f,events,env);
                    },events); return;
                default: RosterOp(ins,actor,target,env,plan,frame,events);return;
            }
            double CheckValue(string key,UnitState unit)
            {
                var inputs=(JObject)env.DeepClone(); foreach (var stat in pack.StatNames) inputs[stat]=unit.Stat(stat);
                if(key=="save") inputs["SL"]=inputs["skillLevel"]=0;
                string attr=(key=="save" ? "SAVE_" : "DEBUFF_")+((string)ins["kind"]).ToUpperInvariant()+(key=="save" ? "" : "_ACCURACY");
                if(ins[key+"Params"] is JObject args)foreach(var p in args.Properties())inputs[p.Name]=Expr.Number(p.Value,env);
                inputs["base"]=Expr.Number(ins[key+"Base"],inputs); inputs["panel"]=unit.PercentBucket(attr+"_PCT",false); inputs["status"]=unit.PercentBucket(attr+"_PCT",true);
                inputs["item"]=0; inputs["flats"]=unit.Stat(attr);
                if(key=="debuffAccuracy" && plan!=null)inputs["flats"]=(double)inputs["flats"]+(unit.ZoneCastStat?.Invoke(plan.Skill,attr)??0);
                if(key=="debuffAccuracy" && ins["againstStatus"]!=null && pack.Statuses[(string)ins["againstStatus"]]["accuracyStat"] is JToken extra)inputs["flats"]=(double)inputs["flats"]+unit.Stat((string)extra); return Expr.Number(pack.Formulas[(string)ins[key+"Formula"]],inputs);
            }
        }
    }
}
