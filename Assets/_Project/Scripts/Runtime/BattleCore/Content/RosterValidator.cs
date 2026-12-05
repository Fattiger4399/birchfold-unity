using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class PackValidator
    {
        const string DamageKinds="slash pierce blunt fire cold lightning arcane shadow holy water";
        void LevelModifiers(JToken changes) {
            foreach(var change in Arr(changes)) {
                Shape(change,"","tag anyTags skillIds add factor minLearned");
                if(change["minLearned"]!=null)Int(change["minLearned"],1);
                if(new[]{"tag","anyTags","skillIds"}.Count(k=>change[k]!=null)!=1)throw Bad(change,"Choose a skill or tag selector");
                if(change["skillIds"] is JArray ids){Ids(ids);foreach(var id in ids)Ref(id,"skills");}
                else Tags(change["anyTags"]??new JArray(change["tag"]));
                foreach(string k in new[]{"add","factor"})if(change[k]!=null)Check(change[k],"number",StatusStats);
            }
        }
        void RosterSkill(JObject s)
        {
            if(s["skill_code"]==null)return;
            if(Text(s["skill_code"])!=Text(s["id"]))throw Bad(s,"Skill code mismatch");
            ValidateFormSkill(s);
            var recipe=Shape(s["recipe"],"template element variant segments","inheritElement");if(recipe["inheritElement"]!=null)Bool(recipe["inheritElement"]);
            One(recipe["template"],"MeleeSlash ProjectileBeamSky SelfAllyAura GroundZoneDecal SummonSpawn DashStrike");
            One(recipe["element"],DamageKinds);Text(recipe["variant"]);Int(recipe["segments"],1);
            if(Arr(s["steps"]).Count==0 && ((bool?)s["enabled"]!=false || s["passiveRule"]==null))throw Bad(s,"Missing skill behaviour");
            if(s["rangeStatus"] is JObject reach){Shape(reach,"statusId threshold bonus");Ref(reach["statusId"],"statuses");Positive(reach["threshold"]);Positive(reach["bonus"]);}
            if(s["targetFilter"]!=null)Check(s["targetFilter"],"boolean",action);
            if(s["adaptiveWeapon"]!=null)Bool(s["adaptiveWeapon"]);
            if(s["aimedMove"]!=null)Bool(s["aimedMove"]);
            if(s["itemCast"] is JObject cast) {
                Shape(cast,"tag","rangeBonus extraTargets levelFactor mpFactor damageFactor debuffDuration forceSaveFail studyFactor redirectSelf");
                Tags(new JArray(cast["tag"]));
                if(cast["redirectSelf"]!=null)Bool(cast["redirectSelf"]);
                foreach(var field in cast.Properties().Where(p=>p.Name!="tag" && p.Name!="redirectSelf"))Check(field.Value,field.Name=="forceSaveFail"?"boolean":"number",StatusStats);
            }
            if(s["targetCapacity"]!=null)Check(s["targetCapacity"],"number",action);
            if(s["casterCentered"]!=null)Bool(s["casterCentered"]);
            if(s["randomSelection"]!=null)Bool(s["randomSelection"]);
            if(s["randomBounces"]!=null)Bool(s["randomBounces"]);
            if(s["requires"]!=null)Check(s["requires"],"boolean",action);
            foreach(string key in new[]{"maxTargets","rangeBonus","radiusBonus"})if(s[key]!=null)Check(s[key],"number",StatusStats);
            if(s["initiative"]!=null)Check(s["initiative"]);
            if(s["mpPerLevel"]!=null)Positive(s["mpPerLevel"],true);
            if(s["secondaryCost"]!=null)Int(s["secondaryCost"],0);
            if(s["dyingOnly"]!=null)Bool(s["dyingOnly"]);
            if(s["passiveRule"] is JObject p) {
                Shape(p,"","equipmentTag equipmentTags stats triggers levels chargeStatus capacity stance woundedAllies initialStatus levelStatus fixedLevel initialStrength emptySlot absentTag linkedStatus bonusGroup focusHands focusExpert focusTypes focusBonus exclusiveSlot readStat excludeBonusTag");
                if(p["initialStrength"]!=null)Check(p["initialStrength"],"number",StatusStats);
                if(p["linkedStatus"]!=null)Ref(p["linkedStatus"],"statuses");
                if(p["absentTag"]!=null)Tags(new JArray(p["absentTag"]));
                if(p.Count==0)throw Bad(p,"Empty passive");
                if(p["levelStatus"]!=null)Ref(p["levelStatus"],"statuses");
                if(p["initialStatus"]!=null)Ref(p["initialStatus"],"statuses");
                if(p["fixedLevel"]!=null)Bool(p["fixedLevel"]);
                Tags(p["equipmentTags"]);Tags(p["focusTypes"]);if(p["focusTypes"]!=null)Check(p["focusBonus"],"number",StatusStats);
                if(p["focusHands"]!=null && Int(p["focusHands"],1)>2)throw Bad(p,"Invalid hand count");
                if(p["readStat"]!=null)Text(p["readStat"]);
                if(p["equipmentTag"]!=null)Tags(new JArray(p["equipmentTag"]));
                if(p["woundedAllies"] is JObject allies) {
                    Shape(allies,"threshold stats");Check(allies["threshold"],"number",StatusStats);
                    foreach(var stat in Obj(allies["stats"]).Properties())Check(stat.Value,"number",StatusStats);
                }
                if(p["chargeStatus"]!=null){Ref(p["chargeStatus"],"statuses");Check(p["capacity"],"number",StatusStats);}
                if(p["triggers"]!=null)Triggers(p["triggers"]);
                if(p["stats"] is JObject stats)foreach(var stat in stats.Properties())Check(stat.Value,"number",StatusStats);
                if(p["levels"]!=null)LevelModifiers(p["levels"]);
            }
        }
        void RosterStep(JObject i,string op,string point,Dictionary<string,string> scope)
        {
            switch(op) {
                case "radial":Shape(i,"op radius steps","if");Check(i["radius"],"number",scope);Steps(i["steps"],point,true);break;
                case "scatter":Shape(i,"op target distance","if");break;
                case "adjustIncoming":Shape(i,"op amount","if");break;
                case "triggerSkill":Shape(i,"op skillId recipient","if mirrorRoll");if(i["mirrorRoll"]!=null && (point!="post:attack" || !Bool(i["mirrorRoll"])))throw Bad(i,"Mirror requires a resolved attack");Ref(i["skillId"],"skills");One(i["recipient"],"self target source");break;
                case "sacrifice":
                    Shape(i,"op tag order","count if excludeTag omitTarget");Tags(new JArray(i["tag"]));
                    One(i["order"],"oldest highest lowestHp selected all");
                    if(i["count"]!=null)Check(i["count"],"number",scope);
                    if(i["excludeTag"]!=null)Tags(new JArray(i["excludeTag"]));
                    break;
                case "shareDamage":
                    Shape(i,"op range","if fraction amount bonus guardianTag");
                    if(point!=null && point!="pre:damage")throw Bad(i,"Damage sharing requires pre:damage");
                    if((i["fraction"]==null)==(i["amount"]==null))throw Bad(i,"Choose a share fraction or flat amount");
                    if(i["guardianTag"]!=null)Tags(new JArray(i["guardianTag"]));
                    foreach(var k in new[]{"range","fraction","amount","bonus"})if(i[k]!=null)Check(i[k],"number",scope);
                    break;
                case "trainBonuses":Shape(i,"op statusId group count","if");Ref(i["statusId"],"statuses");Check(i["count"],"number",scope);break;
                case "chooseBonuses":Shape(i,"op group count duration","if");Check(i["count"],"number",scope);break;
                case "randomBranch":
                    Shape(i,"op branches","if target");foreach(var b in Arr(i["branches"])){Shape(b,"weight steps");Positive(b["weight"]);Steps(b["steps"],point,true);}break;
                case "adjustPractice":Shape(i,"op target statusId delta","if lockZero");break;
                case "consumeStatus":Shape(i,"op target statusId amount","if independent");break;
                case "reactDefense":
                    string mode=One(i["mode"],"block guard dodge");Shape(i,mode=="dodge"?"op mode chance":"op mode chance amount","if");
                    if(point!=(mode=="dodge"?"pre:attack":"pre:damage"))throw Bad(i,"Defense outside incoming check");
                    break;
                case "repeat":Shape(i,"op count steps","if");Check(i["count"],"number",StatusStats);Steps(i["steps"],point,true);break;
                case "revive":case "randomHeal":Shape(i,"op target amount","if chance");break;
                case "declare":Shape(i,"op","if");break;
                case "teleport":Shape(i,"op","if swap target distance");if(i["swap"]!=null)Bool(i["swap"]);break;
                case "statusEdit":
                    Shape(i,"op target","if independent tag statusId extend levelLimit levelAdvantage chance highest transfer otherwise referenceLevel certainGap overLevelPenalty lowest");
                    foreach(string key in new[]{"extend","levelLimit","levelAdvantage","referenceLevel","certainGap","overLevelPenalty"})if(i[key]!=null)Check(i[key],"number",scope);
                    if(i["statusId"]!=null)Ref(i["statusId"],"statuses");
                    if(i["otherwise"]!=null)Steps(i["otherwise"],point,true);break;
                case "zone":
                    Shape(i,"op zoneId duration strength radius","if stats side anchor element blockedBy positions extraPositions nonInteractive emptyOnly onTick onExpire onEnter enterOnCreate includeTags excludeTags auras bonusFrom resists emptyGround onCast castTag onExit castStats castTags blockedElements followsOwner permanent permanentAt strictLevel destroyedBy ownerStats");
                    Text(i["zoneId"]);Check(i["radius"],"number",scope);
                    foreach(string flag in new[]{"followsOwner","permanent","strictLevel","emptyGround"})if(i[flag]!=null)Bool(i[flag]);
                    if(i["enterOnCreate"]!=null)Bool(i["enterOnCreate"]);if(i["permanentAt"]!=null)Int(i["permanentAt"],1);
                    if(i["destroyedBy"]!=null)One(i["destroyedBy"],DamageKinds);
                    if(i["castStats"] is JObject scoped){Tags(i["castTags"]);foreach(var p in scoped.Properties())Check(p.Value,"number",StatusStats);}
                    if(i["ownerStats"] is JObject local)foreach(var p in local.Properties())Check(p.Value,"number",StatusStats);
                    if(i["extraPositions"]!=null)Check(i["extraPositions"],"number",StatusStats);
                    if(i["positions"]!=null)Int(i["positions"],1);
                    if(i["bonusFrom"] is JObject bonus){Shape(bonus,"stat statusId");Text(bonus["stat"]);Ref(bonus["statusId"],"statuses");}
                    foreach(string key in new[]{"emptyOnly","nonInteractive"})if(i[key]!=null)Bool(i[key]);
                    if(i["anchor"]!=null)One(i["anchor"],"caster summoned");
                    Tags(i["includeTags"]);Tags(i["excludeTags"]);
                    if(i["onCast"]!=null)Tags(new JArray(Text(i["castTag"])));
                    if(i["auras"] is JArray auras)foreach(var aura in auras){Shape(aura,"stats","side includeTags excludeTags");foreach(var p in Obj(aura["stats"]).Properties())Check(p.Value,"number",StatusStats);Tags(aura["includeTags"]);Tags(aura["excludeTags"]);}
                    if(i["stats"] is JObject stats)foreach(var p in stats.Properties())Check(p.Value,"number",StatusStats);
                    foreach(string k in new[]{"onTick","onExpire","onEnter","onExit","onCast"})if(i[k]!=null)Steps(i[k],point,true);
                    break;
                default:FormStep(i,op,point,scope);break;
            }
        }
    }
}

