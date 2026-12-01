using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed class TurnAndCommandTests
    {
        const string Room="encounter.harvest_creek", Hero="protagonist";
        static BattleEngine Battle(Action<JObject> configure=null)
        {
            var data=ChapterOneReplayTests.LoadPack().ToJson();
            configure?.Invoke(data);
            return new BattleEngine(PackLoader.Parse(data.ToString()),Room,3,new MathSpatialQuery());
        }
        static void HeroFirst(JObject d) => d["units"]["hero.protagonist"]["stats"]["INITIATIVE"]=50;
        static void Wait(BattleEngine e,Func<bool> done)
        {
            for(int i=0;i<100 && !done();i++) {
                Assert.IsFalse(e.AwaitingCommand,"Test attempted to advance through an unanswered manual window");
                e.Advance();
            }
            Assert.IsTrue(done(),"No progress toward expected state");
        }
        static void End(BattleEngine e) => Assert.IsTrue(e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window)).Accepted);

        [Test]
        public void MortisSeedZeroMatchesPublishedUintSequence()
        {
            var rng=new BattleRng(0);
            foreach(var expected in new uint[]{1144304738,1416247,958946056,627933444,2007157716})
                Assert.AreEqual(expected,(uint)(rng.Next()*4294967296.0));
        }

        [Test]
        public void ManualMoveAndCastAreSeparateBatchesAndSpendOneFastOrder()
        {
            var e=Battle(HeroFirst);
            Wait(e,()=>e.AwaitingCommand);
            var hero=e.State.Unit(Hero); var foe=e.State.Unit("farmer_a");
            Assert.AreEqual(Hero,e.ActiveUnitId);
            int order=hero.Order, mp=hero.MP, primary=hero.Primary; double meters=hero.MoveMeters;
            var move=new MoveCommand(Hero,new Vec3(0,0,.75),e.Window);
            Assert.IsFalse(e.Submit(new EndTurnCommand("warden",e.Window)).Accepted);
            Assert.That(e.PreviewCommand(move).MoveCost,Is.EqualTo(.75).Within(1e-9));
            Assert.AreEqual(meters,hero.MoveMeters);
            Assert.IsTrue(e.Submit(move).Accepted);
            Assert.IsFalse(e.AwaitingCommand);
            Assert.AreEqual(order,hero.Order); Assert.AreEqual(primary,hero.Primary); Assert.AreEqual(mp,hero.MP);
            Assert.That(hero.MoveMeters,Is.EqualTo(meters-.75).Within(1e-9));
            Assert.IsFalse(e.Submit(move).Accepted,"Cannot issue another command during playback");
            e.Advance(); Assert.AreEqual(Hero,e.ActiveUnitId); Assert.IsTrue(e.AwaitingCommand);
            Assert.IsFalse(e.PreviewCommand(new EndTurnCommand(Hero,move.Window)).Legal,"Stale token");
            Assert.IsFalse(e.PreviewCommand(new MoveCommand(Hero,new Vec3(1,0,1),e.Window)).Legal,"One move per fast opportunity");
            var cast=new CastSkillCommand(Hero,"skill.fireball",foe.Position,e.Window,foe.Id);
            Assert.IsTrue(e.Submit(cast).Accepted);
            Assert.AreEqual(order-1,hero.Order); Assert.AreEqual(primary-1,hero.Primary); Assert.AreEqual(mp-5,hero.MP);
            Assert.IsFalse(e.Submit(cast).Accepted);
        }

        [Test]
        public void SchedulerFiresEachWindowOnceAcrossMoveAndCastAndAllowsCancellation()
        {
            var e=Battle(d=>{
                HeroFirst(d);
                d["statuses"]["Wet"]["triggers"]=JArray.Parse(@"[
                    {id:'phase',point:'on:phase.fast',effects:[{op:'loseResource',resource:'mp',target:'self',amount:{t:'num',v:1}}]},
                    {id:'turn',point:'on:fastTurn',effects:[{op:'loseResource',resource:'mp',target:'self',amount:{t:'num',v:1}}]},
                    {id:'inside',point:'on:action',window:'on:fastTurn',effects:[{op:'loseResource',resource:'mp',target:'self',amount:{t:'num',v:1}}]},
                    {id:'closed',point:'post:fastTurn',effects:[{op:'loseResource',resource:'mp',target:'self',amount:{t:'num',v:1}}]}]");
                d["statuses"]["Burning"]["triggers"]=JArray.Parse("[{id:'skip',point:'pre:fastTurn',effects:[{op:'cancel'}]}]");
            });
            var hero=e.State.Unit(Hero); hero.Statuses.Add(new StatusInstance { Id="Wet",SourceId=Hero,Remaining=2 });
            Wait(e,()=>e.AwaitingCommand); int order=hero.Order;
            Assert.AreEqual(2,hero.MpSpent);
            Assert.IsTrue(e.Submit(new MoveCommand(Hero,new Vec3(0,0,.25),e.Window)).Accepted);
            e.Advance(); Assert.AreEqual(2,hero.MpSpent,"Continued slot must not fire on:fastTurn twice");
            var foe=e.State.Unit("farmer_a"); var spell="skill.fireball";
            Assert.IsTrue(e.Submit(new CastSkillCommand(Hero,spell,foe.Position,e.Window,foe.Id)).Accepted);
            Assert.AreEqual(4+(int)e.State.Pack.Skills[spell]["mpCost"],hero.MpSpent);
            hero.Statuses.Add(new StatusInstance { Id="Burning",SourceId=Hero,Remaining=2 });
            e.Advance(); Assert.IsFalse(e.AwaitingCommand); Assert.AreEqual(order-2,hero.Order);
            Assert.AreEqual(4+(int)e.State.Pack.Skills[spell]["mpCost"],hero.MpSpent,"pre cancel must skip on/post");
        }

        [Test]
        public void PresetApproachAndCastUseSameFastWindowRulesAsManual()
        {
            var e=Battle(); Wait(e,()=>e.State.Phase=="Fast");
            var positions=e.State.Units.ToDictionary(u=>u.Id,u=>u.Position);
            e.Advance();
            var moved=e.State.Units.Single(u=>!u.Position.Equals(positions[u.Id]));
            Assert.AreEqual(ControlMode.AIPreset,moved.ControlMode);
            Assert.AreEqual(moved.Id,e.ActiveUnitId); Assert.IsFalse(e.AwaitingCommand);
            Assert.AreEqual(2,moved.Order); Assert.AreEqual(1,moved.Primary);
            Assert.IsFalse(e.Submit(new EndTurnCommand(moved.Id,e.Window)).Accepted);
            e.Advance();
            Assert.AreEqual(1,moved.Order); Assert.AreEqual(0,moved.Primary); Assert.IsNull(e.ActiveUnitId);
        }

        [Test]
        public void PresetApproachRechecksCommittedSkillBeforeEarlierRows()
        {
            var e=Battle(d=>{
                var farmer=d["units"]["enemy.crazed_farmer"];
                farmer["stats"]["MAX_MP"]=20;
                ((JArray)farmer["skills"]).Add("skill.fireball");
                ((JArray)farmer["presets"]).Insert(0,JObject.Parse("{skillId:'skill.fireball',gates:[{kind:'nearestEnemyDistance',op:'<=',value:3}]}"));
            });
            Wait(e,()=>e.State.Phase=="Fast");
            e.Advance(); var actor=e.State.Unit(e.ActiveUnitId);
            Assert.AreEqual(0,actor.MpSpent); Assert.AreEqual(1,actor.Primary);
            e.Advance(); Assert.AreEqual(0,actor.Primary);
            Assert.AreEqual(0,actor.MpSpent,"Closing the gap made a higher row eligible, but the chosen strike owns this slot");
        }

        [Test]
        public void SlowRepeatThatRefundsItsEntirePoolFaultsWithoutDeclaringVictory()
        {
            var e=Battle(d=>{
                d["formulas"]["turnOrder"]=new JObject { ["t"]="num",["v"]=0 };
                d["skills"]["skill.strike"]["steps"]=new JArray(JObject.Parse("{op:'gainResource',resource:'primary',target:'self',amount:{t:'num',v:1}}"));
                foreach(var p in d["encounters"][Room]["units"].Where(p=>((string)p["id"]).StartsWith("farmer",StringComparison.Ordinal)))
                    p["position"]=new JArray(1.5,0,(string)p["id"]=="farmer_a" ? 0 : 1.0);
            });
            Wait(e,()=>e.State.Phase=="Slow");
            for(int i=0;i<BattleEngine.SlowAiWindowBudget;i++) { Assert.IsTrue(e.Advance().Accepted); Assert.IsFalse(e.AwaitingCommand); }
            StringAssert.Contains("Slow AI action budget",Assert.Throws<InvalidOperationException>(()=>e.Advance()).Message);
            Assert.IsNull(e.State.Winner);
        }

        [Test]
        public void OpportunityKnockoutAutomaticallyClosesPaidFastMoveWindow()
        {
            var e=Battle(d=>{
                HeroFirst(d);
                var enemy=d["units"]["enemy.crazed_farmer"]["stats"];
                enemy["STR"]=1000; enemy["HIT_CHANCE"]=1; enemy["CRIT_CHANCE"]=0;
                var farmer=d["encounters"][Room]["units"].Single(x=>(string)x["id"]=="farmer_a");
                farmer["position"]=new JArray(1,0,0);
            });
            Wait(e,()=>e.AwaitingCommand);
            var hero=e.State.Unit(Hero); int order=hero.Order;
            var dst=new Vec3(-5,0,0);
            Assert.IsTrue(e.Submit(new MoveCommand(Hero,dst,e.Window)).Accepted);
            Assert.IsTrue(hero.Dying || !hero.Alive);
            Assert.Greater(hero.Position.X,dst.X,"Do not walk unfinished path after the reaction");
            Assert.AreEqual(order-1,hero.Order); Assert.IsNull(e.ActiveUnitId);
            Assert.IsFalse(e.AwaitingCommand); Assert.IsNull(e.State.Winner,"Warden is a surviving core");
        }

        [Test]
        public void FastReevaluatesHighestOrderSlowUsesInitiativeAndRetainsResources()
        {
            var e=Battle(d=>{
                HeroFirst(d);
                foreach(var u in d["encounters"][Room]["units"]) u["controlMode"]="Manual";
            });
            var phases=new[]{"Initiative","Effect","Sort","Recover","Fast"};
            foreach(var phase in phases) { e.Advance(); Assert.AreEqual(phase,e.State.Phase); }
            while(true) {
                var next=e.State.Units.Where(u=>u.CanAct && u.Order>0).OrderByDescending(u=>u.Order).ThenByDescending(u=>u.Initiative).FirstOrDefault();
                if(next==null) break;
                e.Advance(); Assert.AreEqual(next.Id,e.ActiveUnitId);
                int before=next.Order; End(e); Assert.AreEqual(before-1,next.Order);
            }
            e.Advance(); Assert.AreEqual("Slow",e.State.Phase);
            var units=e.State.Units.OrderByDescending(u=>u.Initiative).ToArray();
            foreach(var unit in units) {
                e.Advance(); Assert.AreEqual(unit.Id,e.ActiveUnitId);
                if(unit.Id==Hero) {
                    var cmd=new MoveCommand(Hero,new Vec3(0,0,.25),e.Window);
                    Assert.IsTrue(e.Submit(cmd).Accepted); e.Advance();
                    Assert.AreEqual(Hero,e.ActiveUnitId);
                    Assert.IsTrue(e.PreviewCommand(new MoveCommand(Hero,new Vec3(0,0,.5),e.Window)).Legal);
                }
                int reactions=unit.Reaction; End(e); Assert.AreEqual(reactions,unit.Reaction);
            }
            e.Advance(); Assert.AreEqual("End",e.State.Phase);
            e.Advance(); Assert.AreEqual(2,e.State.Round);
        }

        [Test]
        public void VictoryIgnoresNeutralAndNoncombatantsButThirdFactionEnemiesCount()
        {
            var e=Battle();
            var a=e.State.Unit("farmer_a"); var b=e.State.Unit("farmer_b"); var c=e.State.Unit("spitter");
            a.FactionId="Wildlife"; b.NonCombatant=true; c.FactionId="Villager";
            e.State.Hostility.Set("Wildlife","Player",true); e.Advance(); Assert.IsNull(e.State.Winner);
            e.State.Hostility.Set("Wildlife","Player",false); e.Advance(); Assert.AreEqual("Player",e.State.Winner);
            Assert.That(e.Advance().Events,Is.Empty);
        }

        [Test]
        public void AllCoresDyingLosesEvenInSimultaneousWipeAndOwnedUnitsDespawn()
        {
            var e=Battle();
            var u=e.State.Unit("spitter"); u.OwnerUnitId=Hero; u.DespawnOnOwnerDeath=true;
            foreach(var other in e.State.Units.Where(x=>x!=u)) other.Damage=other.MaxHP;
            e.Advance(); Assert.AreEqual("Defeat",e.State.Winner); Assert.IsFalse(u.Alive);
        }
    }
}
