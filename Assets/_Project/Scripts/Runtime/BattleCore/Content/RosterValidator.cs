using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class PackValidator
    {
        const string DamageKinds="slash pierce blunt fire cold lightning arcane shadow holy water";
        void RosterSkill(JObject s)
        {
            if(s["skill_code"]==null)return;
            if(Text(s["skill_code"])!=Text(s["id"]))throw Bad(s,"Skill code mismatch");
            var recipe=Shape(s["recipe"],"template element variant segments");
            One(recipe["template"],"MeleeSlash ProjectileBeamSky SelfAllyAura GroundZoneDecal SummonSpawn DashStrike");
            One(recipe["element"],DamageKinds);Text(recipe["variant"]);Int(recipe["segments"],1);
            if(Arr(s["steps"]).Count==0 && ((bool?)s["enabled"]!=false || s["passiveRule"]==null))throw Bad(s,"Missing skill behaviour");
            if(s["targetCapacity"]!=null)Check(s["targetCapacity"],"number",action);
            if(s["casterCentered"]!=null)Bool(s["casterCentered"]);
            if(s["randomSelection"]!=null)Bool(s["randomSelection"]);
            if(s["requires"]!=null)Check(s["requires"],"boolean",action);
            foreach(string key in new[]{"maxTargets","rangeBonus"})if(s[key]!=null)Check(s[key],"number",StatusStats);
            if(s["initiative"]!=null)Check(s["initiative"]);
            if(s["mpPerLevel"]!=null)Positive(s["mpPerLevel"],true);
            if(s["secondaryCost"]!=null)Int(s["secondaryCost"],0);
            if(s["dyingOnly"]!=null)Bool(s["dyingOnly"]);
            if(s["passiveRule"] is JObject p) {
                Shape(p,"","equipmentTag stats triggers levels chargeStatus capacity stance woundedAllies");
                if(p.Count==0)throw Bad(p,"Empty passive");
                if(p["equipmentTag"]!=null)Tags(new JArray(p["equipmentTag"]));
                if(p["woundedAllies"] is JObject allies) {
                    Shape(allies,"threshold stats");Check(allies["threshold"],"number",StatusStats);
                    foreach(var stat in Obj(allies["stats"]).Properties())Check(stat.Value,"number",StatusStats);
                }
                if(p["chargeStatus"]!=null){Ref(p["chargeStatus"],"statuses");Check(p["capacity"],"number",StatusStats);}
                if(p["triggers"]!=null)Triggers(p["triggers"]);
                if(p["stats"] is JObject stats)foreach(var stat in stats.Properties())Check(stat.Value,"number",StatusStats);
                if(p["levels"]!=null)foreach(var rank in Arr(p["levels"])) {
                    Shape(rank,"tag","add factor");Tags(new JArray(rank["tag"]));
                    foreach(string k in new[]{"add","factor"})if(rank[k]!=null)Check(rank[k],"number",StatusStats);
                }
            }
        }
        void RosterStep(JObject i,string op,string point,Dictionary<string,string> scope)
        {
            switch(op) {
                case "reactDefense":
                    string mode=One(i["mode"],"block guard dodge");Shape(i,mode=="dodge"?"op mode chance":"op mode chance amount","if");
                    if(point!=(mode=="dodge"?"pre:attack":"pre:damage"))throw Bad(i,"Defense outside incoming check");
                    break;
                case "repeat":Shape(i,"op count steps","if");Check(i["count"],"number",StatusStats);Steps(i["steps"],point,true);break;
                case "revive":case "randomHeal":Shape(i,"op target amount","if");break;
                case "declare":Shape(i,"op","if");break;
                case "teleport":Shape(i,"op","if swap target");if(i["swap"]!=null)Bool(i["swap"]);break;
                case "statusEdit":
                    Shape(i,"op target","if tag extend levelLimit levelAdvantage chance highest transfer otherwise");
                    foreach(string key in new[]{"extend","levelLimit","levelAdvantage"})if(i[key]!=null)Check(i[key],"number",scope);
                    if(i["otherwise"]!=null)Steps(i["otherwise"],point,true);break;
                case "zone":
                    Shape(i,"op zoneId duration strength radius","if stats side anchor element blockedBy positions nonInteractive emptyOnly onTick onExpire onEnter includeTags excludeTags auras bonusFrom resists onCast castTag");
                    Text(i["zoneId"]);Check(i["radius"],"number",scope);
                    if(i["positions"]!=null)Int(i["positions"],1);
                    if(i["bonusFrom"] is JObject bonus){Shape(bonus,"stat statusId");Text(bonus["stat"]);Ref(bonus["statusId"],"statuses");}
                    foreach(string key in new[]{"emptyOnly","nonInteractive"})if(i[key]!=null)Bool(i[key]);
                    if(i["anchor"]!=null)One(i["anchor"],"caster summoned");
                    Tags(i["includeTags"]);Tags(i["excludeTags"]);
                    if(i["onCast"]!=null)Tags(new JArray(Text(i["castTag"])));
                    if(i["auras"] is JArray auras)foreach(var aura in auras){Shape(aura,"stats","side includeTags excludeTags");foreach(var p in Obj(aura["stats"]).Properties())Check(p.Value,"number",StatusStats);Tags(aura["includeTags"]);Tags(aura["excludeTags"]);}
                    if(i["stats"] is JObject stats)foreach(var p in stats.Properties())Check(p.Value,"number",StatusStats);
                    foreach(string k in new[]{"onTick","onExpire","onEnter","onCast"})if(i[k]!=null)Steps(i[k],point,true);
                    break;
                default:throw Bad(i,"Unknown instruction: "+op);
            }
        }
    }
}

