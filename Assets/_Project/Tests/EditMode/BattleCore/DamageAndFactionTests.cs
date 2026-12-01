using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public class DamageAndFactionTests
    {
        static JObject N(double n)=>new JObject { ["t"]="num",["v"]=n };
        static JObject FixedDamage(double n)=>new JObject { ["op"]="damage",["target"]="target",["damageType"]="water",["amount"]=N(n) };
        static JObject Fixture()
        {
            var pack=ChapterOneReplayTests.LoadPack().ToJson();
            pack["units"]["hero.protagonist"]["stats"]["INITIATIVE"]=100;
            pack["encounters"][ChapterOneReplayTests.EncounterId]["units"][2]["position"]=new JArray(1.5,0,0);
            pack["skills"]["skill.strike"]["steps"]=new JArray(FixedDamage(9.9));
            return pack;
        }
        static BattleEngine Start(JObject pack)
        {
            var e=new BattleEngine(PackLoader.Parse(pack.ToString()),ChapterOneReplayTests.EncounterId,123,new MathSpatialQuery());
            for(int i=0;i<30&&!e.AwaitingCommand;i++)e.Advance();Assert.AreEqual("protagonist",e.ActiveUnitId);return e;
        }
        static StepResult Cast(BattleEngine e,string target="farmer_a")=>e.Submit(new CastSkillCommand(e.ActiveUnitId,"skill.strike",e.State.Unit(target).Position,e.Window,target));
        [Test]
        public void DamageConsumesShortestShieldThenOldestBeforeHealthAndProvokesNeutral()
        {
            var p=Fixture();var units=(JArray)p["encounters"][ChapterOneReplayTests.EncounterId]["units"]; units[2]["factionId"]="Villager";
            foreach(string id in new[]{"permanent","early","tie"})p["statuses"][id]=new JObject { ["id"]=id,["stacking"]="stack",["duration"]=JValue.CreateNull(),["flags"]=new JArray("tempHp"),["values"]=new JObject{["hp"]=new JObject{["initial"]=3}}};
            var e=Start(p);var u=e.State.Unit("farmer_a");
            void Add(string id,int? duration,int hp)=>u.Statuses.Add(new StatusInstance{Id=id,SourceId=u.Id,Remaining=duration,Values=new JObject{["hp"]=hp}});
            Add("permanent",null,3);Add("early",1,2);Add("tie",1,3);
            var batch=Cast(e);Assert.IsTrue(batch.Accepted,batch.Error);
            CollectionAssert.AreEqual(new[]{"early","tie","permanent"},batch.Events.Where(x=>x.Kind=="ShieldAbsorbed").Select(x=>x.Detail));
            Assert.AreEqual(1,u.Damage); Assert.IsTrue(e.State.Hostility.IsHostile("Villager","Player"));Assert.IsFalse(e.State.Hostility.IsHostile("Villager","Corrupted"));
            Assert.IsEmpty(u.ActiveStatuses);
        }
        [Test]
        public void FriendlyFireCanHurtOwnPartyWithoutMakingFactionHostileToItself()
        {
            var p=Fixture();p["encounters"][ChapterOneReplayTests.EncounterId]["units"][1]["position"]=new JArray(1,0,0);
            var e=Start(p);var result=Cast(e,"warden");Assert.IsTrue(result.Accepted,result.Error);Assert.Greater(e.State.Unit("warden").Damage,0);
            Assert.IsFalse(e.State.Hostility.IsHostile("Player","Player"));
        }
        [Test]
        public void TriggerReentrySkipsOnlyTheActiveHolderAndOuterDamageStillCommits()
        {
            var p=Fixture();p["units"]["hero.protagonist"]["triggers"]=new JArray(new JObject{["id"]="ember",["point"]="post:damage",["effects"]=new JArray(FixedDamage(2))});
            var e=Start(p);var batch=Cast(e);Assert.IsTrue(batch.Accepted,batch.Error);
            CollectionAssert.AreEqual(new[]{9d,2d},batch.Events.Where(x=>x.Kind=="Damage").Select(x=>x.Amount));
            Assert.AreEqual(1,batch.Events.Count(x=>x.Kind=="TriggerReentrant"));
        }
        [Test]
        public void PathStepMarksAreNotAppliedUntilArrivalAndDoNotCountAnUnvisitedTail()
        {
            var p=Fixture();p["units"]["hero.protagonist"]["triggers"]=new JArray(new JObject{["id"]="mark",["point"]="on:pathStep",["effects"]=new JArray(new JObject{["op"]="ctx.addTerrain",["statusId"]="Wet"})});
            var e=Start(p);var actor=e.State.Unit("protagonist");var batch=e.Submit(new MoveCommand(actor.Id,new Vec3(1.2,0,0),e.Window));Assert.IsTrue(batch.Accepted,batch.Error);
            var events=batch.Events.ToList();Assert.AreEqual(3,events.Count(x=>x.Kind=="StatusApplied" && x.Detail=="Wet"));Assert.Greater(events.FindIndex(x=>x.Kind=="StatusApplied"),events.FindIndex(x=>x.Kind=="Move"));
            Assert.AreEqual(1.2,actor.Position.X,1e-6);
        }
        [Test]
        public void OpportunityThatStunsStopsPaidMoveWithoutKillingMoverOrPreviewingRolls()
        {
            var p=Fixture();p["statuses"]["Stunned"]=new JObject{["id"]="Stunned",["duration"]=1,["stacking"]="refresh",["flags"]=new JArray("noActing")};
            p["skills"]["skill.strike"]["steps"]=new JArray(new JObject{["op"]="applyStatus",["target"]="target",["statusId"]="Stunned"});
            var e=Start(p);var hero=e.State.Unit("protagonist");var cmd=new MoveCommand(hero.Id,new Vec3(-5,0,0),e.Window);
            var preview=e.PreviewCommand(cmd);CollectionAssert.Contains(preview.Reactions,"opportunity");CollectionAssert.Contains(preview.Targets,"farmer_a");Assert.IsFalse(hero.HasStatus("Stunned"));
            int order=hero.Order;Assert.IsTrue(e.Submit(cmd).Accepted);Assert.IsTrue(hero.HasStatus("Stunned"));Assert.Greater(hero.Position.X,-5);Assert.Greater(hero.HP,0);Assert.AreEqual(order-1,hero.Order);
        }
        [Test]
        public void PostAttackEchoCanRepeatAMissedAttackExactlyOnce()
        {
            var p=Fixture();p["skills"]["skill.strike"]["steps"]=new JArray(new JObject{["op"]="attack",["target"]="target",["attackKind"]="melee",["damageType"]="slash",["damageFormula"]="strike"});
            p["units"]["hero.protagonist"]["stats"]["HIT_CHANCE"]=0;
            p["skills"]["skill.strike"]["triggers"]=new JArray(new JObject{["id"]="echo",["point"]="post:attack",["effects"]=new JArray(new JObject{["op"]="echoAttack"})});
            var e=Start(p);var result=Cast(e);Assert.IsTrue(result.Accepted,result.Error);Assert.AreEqual(2,result.Events.Count(x=>x.Kind=="Miss"));Assert.AreEqual(1,result.Events.Count(x=>x.Kind=="SkillCast"));
        }
        [Test]
        public void SameHolderReentrySkipsButAnotherHolderFiresAndDoesNotLeakOnThrow()
        {
            var p=new ProcessStack();var a=new object();var b=new object();var t=new object();int calls=0;
            Assert.Throws<InvalidOperationException>(()=>p.Trigger(a,t,()=>{
                Assert.IsFalse(p.Trigger(a,t,()=>calls++));Assert.IsTrue(p.Trigger(b,t,()=>calls++));throw new InvalidOperationException();}));
            Assert.IsTrue(p.Trigger(a,t,()=>calls++));Assert.AreEqual(2,calls);
        }
        [Test]
        public void ExplicitOnAndCancelPreserveProcessOrderDepth256Allowed257Rejected()
        {
            var p=new ProcessStack();var log=new List<string>();
            p.Enter("a",new JObject(),frame=>{log.Add("body");log.Add("on");},(point,f)=>log.Add(point));CollectionAssert.AreEqual(new[]{"pre","body","on","post"},log);
            Assert.IsFalse(p.Enter("cancelled",new JObject(),f=>Assert.Fail("pre cancelled body"),(point,f)=>{Assert.AreEqual("pre",point);f.Cancelled=true;}));
            int maximum=0;void Dive(int limit)=>p.Enter("chain",new JObject(),f=>{maximum=Math.Max(maximum,f.Depth);if(f.Depth<limit)Dive(limit);},(_,f)=>{});
            Dive(256);Assert.AreEqual(256,maximum);Assert.Throws<InvalidOperationException>(()=>Dive(257));Assert.IsNull(p.Current);
        }
    }
}
