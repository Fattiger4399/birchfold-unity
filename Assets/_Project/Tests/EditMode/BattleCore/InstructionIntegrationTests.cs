using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public class InstructionIntegrationTests
    {
        static JObject Fixture(JArray steps)
        {
            var p=ChapterOneReplayTests.LoadPack().ToJson();
            p["skills"]["skill.strike"]["steps"]=steps;
            p["units"]["hero.protagonist"]["stats"]["INITIATIVE"]=100;
            p["encounters"]["encounter.harvest_creek"]["units"][2]["position"]=new JArray(1.5,0,0);
            return p;
        }
        static BattleEngine Open(JObject p)
        {
            var e=new BattleEngine(PackLoader.Parse(p.ToString()),"encounter.harvest_creek",21,new MathSpatialQuery());
            for(int i=0;i<30 && !e.AwaitingCommand;i++) e.Advance();
            Assert.AreEqual("protagonist",e.ActiveUnitId); return e;
        }
        static StepResult Strike(BattleEngine e) => e.Submit(new CastSkillCommand("protagonist","skill.strike",e.State.Unit("farmer_a").Position,e.Window,"farmer_a"));
        static JObject Op(string op,string target=null) { var i=new JObject{["op"]=op}; if(target!=null)i["target"]=target;return i; }
        static JObject Num(double n)=>new JObject{["t"]="num",["v"]=n};

        [Test]
        public void ItemConsumptionExecutesSaveBranchAndChargesOnlyEquippedStack()
        {
            var consume=Op("invokeItem"); consume["slot"]="pouch";
            var p=Fixture(new JArray(consume)); var hit=Op("loseResource","target");hit["resource"]="hp";hit["amount"]=Num(9);
            var save=Op("save","target");save["chance"]=Num(0);save["onFail"]=new JArray(hit);
            p["items"]=new JObject { ["item.salt"]=new JObject{ ["id"]="item.salt",["slot"]="pouch",["consumable"]=true,["useSteps"]=new JArray(save)} };
            p["units"]["hero.protagonist"]["equipment"]=new JArray(new JObject { ["itemId"]="item.salt",["count"]=2 });
            var e=Open(p); var before=e.State.Unit("farmer_a").HP;
            var result=Strike(e);Assert.IsTrue(result.Accepted,result.Error);
            Assert.AreEqual(before-9,e.State.Unit("farmer_a").HP);
            Assert.AreEqual(1,(int)e.State.Snapshot(e.State.Unit("protagonist"))["items"][0]["usesLeft"]);
            Assert.That(result.Events.Select(v=>v.Kind),Does.Contain("Save"));
        }

        [Test]
        public void MissingRequiredNestedItemRejectsBeforeAnyActionCost()
        {
            var invoke=Op("invokeItem"); invoke["slot"]="missing"; var cast=Op("castSkill","target"); cast["skillId"]="skill.chain_lightning";
            var p=Fixture(new JArray(cast)); p["skills"]["skill.chain_lightning"]["steps"]=new JArray(invoke);
            var e=Open(p); var hero=e.State.Unit("protagonist"); var ap=hero.Primary; var order=hero.Order;
            var result=Strike(e); Assert.IsFalse(result.Accepted); Assert.AreEqual(ap,hero.Primary);Assert.AreEqual(order,hero.Order);Assert.IsTrue(e.AwaitingCommand);
        }

        [Test]
        public void EchoTriggersExactlyOneExtraAttackWithoutPayingTwice()
        {
            var simple=Fixture(new JArray()); var strike=simple["skills"]["skill.strike"];
            strike["steps"]=new JArray(new JObject { ["op"]="attack",["target"]="target",["damageType"]="slash",["attackKind"]="melee",["damageFormula"]="strike" });
            simple["units"]["hero.protagonist"]["stats"]["HIT_CHANCE"]=1; simple["units"]["hero.protagonist"]["stats"]["CRIT_CHANCE"]=0;
            var basic=Open(simple); Assert.IsTrue(Strike(basic).Accepted); int one=basic.State.Unit("farmer_a").Damage;
            strike["triggers"]=new JArray(new JObject { ["id"]="echo",["point"]="post:attack",["effects"]=new JArray(Op("echoAttack")) });
            var e=Open(simple); var step=Strike(e); Assert.IsTrue(step.Accepted,step.Error); Assert.Greater(one,0);
            Assert.AreEqual(2*one,e.State.Unit("farmer_a").Damage); Assert.AreEqual(1,step.Events.Count(x=>x.Kind=="SkillCast"));
        }

        [Test]
        public void RemovingAUnitChangesMembershipBeforeVictoryCheck()
        {
            var p=Fixture(new JArray(Op("removeUnit","target"))); var e=Open(p);
            var result=Strike(e); Assert.IsTrue(result.Accepted,result.Error);
            Assert.IsFalse(e.State.Unit("farmer_a").Alive); Assert.IsNull(e.State.Winner,"The second farmer and the spitter remain.");
        }

        [Test]
        public void SummonedInstancesKeepTemplateAndOwnerButNeverBecomeEncounterCores()
        {
            var add=Op("summon"); add["unitId"]="ally.spirit_warden";add["position"]=new JArray(2,0,2);add["despawnOnOwnerDeath"]=true;
            var p=Fixture(new JArray(add)); var e=Open(p);var step=Strike(e); Assert.IsTrue(step.Accepted,step.Error);
            var child=e.State.Units.Single(u=>u.OwnerUnitId=="protagonist");
            Assert.AreEqual("Player",child.FactionId);Assert.IsTrue(child.DespawnOnOwnerDeath); Assert.IsFalse(e.State.CoreUnitIds.Contains(child.Id));
            Assert.AreSame(e.State.Unit("warden").Def,child.Def);
        }
    }
}
