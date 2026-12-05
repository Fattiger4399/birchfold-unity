using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class PackValidator
    {
        void ValidateFormState(JObject state)
        {
            if(state["depletedStatus"]!=null)Ref(state["depletedStatus"],"statuses");
            if(state["perSource"]!=null)Bool(state["perSource"]);
            if(state["formGroup"]!=null)Text(state["formGroup"]);
            if(state["appearance"]!=null)Text(state["appearance"]);
            if(state["statEquipment"]!=null)Tags(new JArray(state["statEquipment"]));
            if(state["requiresStrength"] is JObject gate){
                Shape(gate,"statusId minimum");Ref(gate["statusId"],"statuses");Positive(gate["minimum"]);
                var seen=new HashSet<string>{(string)state["id"]};
                for(var link=gate;link!=null;link=pack["statuses"][(string)link["statusId"]]?["requiresStrength"] as JObject)
                    if(!seen.Add((string)link["statusId"]))throw Bad(gate,"Cyclic form prerequisite");
            }
            if(state["onExit"]!=null)Steps(state["onExit"]);
            if(state["rollMode"]!=null)One(state["rollMode"],"advantage disadvantage");
            if(state["actionFailure"]!=null)Check(state["actionFailure"],"number",StatusStats);
            foreach(var key in new[]{"damageFromMana","manaOnAbsorb"})if(state[key]!=null)Positive(state[key]);
        }

        void ValidateFormSkill(JObject skill)
        {
            if(skill["formStatus"]!=null)Ref(skill["formStatus"],"statuses");
            foreach(var key in new[]{"hpCostFraction","mpCostFraction"})
                if(skill[key]!=null && Positive(skill[key])>1)throw Bad(skill[key],"Invalid resource fraction");
            if(skill["extraMp"]!=null)Check(skill["extraMp"],"number",StatusStats);
            if(skill["territory"] is not JObject territory)return;
            Shape(territory,"zoneId variants blockedElements protectionStatus");
            Ref(territory["protectionStatus"],"statuses");Text(territory["zoneId"]);Ids(territory["blockedElements"]);
            foreach(var v in Arr(territory["variants"])){
                Shape(v,"traits stats auras damageType");Ids(v["traits"]);
                if(v["damageType"].Type!=JTokenType.Null)One(v["damageType"],DamageKinds);
                foreach(var stat in Obj(v["stats"]).Properties())Check(stat.Value,"number",StatusStats);
                foreach(var aura in Arr(v["auras"])){
                    Shape(aura,"ownerForm stats","side");Ref(aura["ownerForm"],"statuses");
                    foreach(var stat in Obj(aura["stats"]).Properties())Check(stat.Value,"number",StatusStats);
                }
            }
            if(!Arr(territory["variants"]).Any(v=>Arr(v["traits"]).Count==0))throw Bad(territory,"Missing default terrain");
        }

        void FormStep(JObject step,string op,string point,Dictionary<string,string> scope)
        {
            switch(op){
                case "growZone":
                    Shape(step,"op zoneId skillId count","if seed both steps limit");
                    if(step["steps"]!=null)Steps(step["steps"],point,true);break;
                case "zonePulse":
                    Shape(step,"op zoneId side steps","if");One(step["side"],"ally enemy zone");Steps(step["steps"],point,true);break;
                case "chargeStatus":Shape(step,"op target statusId amount strength duration extend","if");break;
                case "chargeFromDamage":Shape(step,"op target statusId meterStatus amount threshold","if");Ref(step["meterStatus"],"statuses");break;
                case "restoreShield":Shape(step,"op target statusId amount","if");break;
                case "lifeShield":Shape(step,"op target statusId amount extra duration","if");break;
                case "assistMove":Shape(step,"op target distance direction","if");One(step["direction"],"forward back");break;
                case "evadeReach":Shape(step,"op distance","if");break;
                case "retryCheck":Shape(step,"op target amount","if");break;
                default:throw Bad(step,"Unknown instruction: "+op);
            }
            foreach(var field in new[]{"extra","threshold","count","extend","limit"})
                if(step[field]!=null)Check(step[field],"number",scope);
        }
    }
}
