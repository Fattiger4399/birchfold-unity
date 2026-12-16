using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public class BlackanvilTests
    {
        const string Ford="encounter.ch2_ice_ford", Bridge="encounter.ch2_east_barricade";
        static ChapterPack Pack() => PackLoader.Parse(File.ReadAllText(BlackanvilBalanceReport.Data));
        static JObject Origins() => JObject.Parse(File.ReadAllText(BlackanvilBalanceReport.Origins));

        // Open a real command window with a predictable hit roll. Only fixture initiative, aim and hit chance change.
        static BattleEngine Open(string encounter, string skill, bool miss=false, bool whistle=false)
        {
            var data=Blackanvil.Select(Pack(),Origins(),encounter,StartingOrigins.Default,
                whistle ? new[]{Blackanvil.WhistleFlag} : null).ToJson();
            var hero=data["units"][StartingOrigins.Default];
            hero["stats"]["INITIATIVE"]=100;
            hero["stats"]["HIT_CHANCE"]=miss?0:1;
            hero["stats"]["CRIT_CHANCE"]=0;
            if(!hero["skills"].Values<string>().Contains(skill)) ((JArray)hero["skills"]).Add(skill);
            if(encounter==Blackanvil.Mine)data["units"]["enemy.ember_wraith"]["stats"]["LIGHTNING_DEFENSE"]=500;
            var engine=new BattleEngine(PackLoader.Parse(data.ToString()),encounter,12,new MathSpatialQuery());
            Ready(engine);
            return engine;
        }

        static void Ready(BattleEngine engine)
        {
            for(int i=0;i<30 && !engine.AwaitingCommand;i++)engine.Advance();
            Assert.AreEqual("protagonist",engine.ActiveUnitId);
        }

        static StepResult Cast(BattleEngine e,string skill,Vec3 aim,string target=null)
        {
            var cmd=new CastSkillCommand("protagonist",skill,aim,e.Window,target);
            var step=e.Submit(cmd);
            Assert.IsTrue(step.Accepted,step.Error);
            return step;
        }
        static SurfaceNode Node(BattleEngine e,string id)=>e.State.Surfaces.Nodes.Single(n=>n.Id==id);

        [Test] public void FoundryKindsFollowAllLegacyValues()
        {
            CollectionAssert.AreEqual(new[]{7,8,9,10},new[]{(int)SurfaceKind.ThinIce,(int)SurfaceKind.LampOil,(int)SurfaceKind.MoltenSlag,(int)SurfaceKind.CinderAsh});
        }

        [TestCase("skill.fireball")][TestCase("skill.miner_impact")]
        public void ShatterChangesOriginalNodeAndAppliesBothStatuses(string skill)
        {
            var e=Open(Ford,skill);
            var u=e.State.Unit("miner_a");
            e.State.Unit("protagonist").Position=u.Position+new Vec3(-1,0,0);
            if(skill=="skill.fireball")u.Statuses.Add(new StatusInstance{Id="Wet",SourceId=u.Id,Remaining=2});
            var step=Cast(e,skill,u.Position,u.Id);
            var r=step.Events.Single(x=>x.Detail=="shatter_to_water");
            Assert.AreEqual("Water",r.ReactionResult);
            Assert.AreEqual(Node(e,"ford.ice").Shape.A,r.Position);
            CollectionAssert.AreEqual(new[]{"ford.ice"},r.SurfaceIds);
            Assert.AreEqual(SurfaceKind.Water,Node(e,"ford.ice").Kind);
            Assert.IsTrue(u.HasStatus("Wet") && u.HasStatus("Prone") && u.HasFlag("noMoving"));
        }

        [TestCase("skill.fireball")][TestCase("skill.ember_scatter")]
        public void OilSpreadsPastTheInitialFootprintThroughTwoBarrels(string skill)
        {
            var e=Open(Bridge,skill);
            var end=e.State.Unit("thug_c");
            var step=Cast(e,skill,new Vec3(2.8,0,1));
            var chain=step.Events.Where(x=>x.Detail=="oil_ignite").ToArray();
            CollectionAssert.AreEqual(new[]{"barricade.oil","barricade.barrel","barricade.barrel_far"},
                chain.SelectMany(x=>x.SurfaceIds));
            Assert.AreEqual(SurfaceKind.Fire,Node(e,"barricade.barrel_far").Kind);
            Assert.That(end.Damage,Is.GreaterThan(0));
            // Leave a target on the oil for one round end, with no further attacks.
            end.Position=Node(e,"barricade.barrel_far").Shape.A;
            foreach(var u in e.State.Units)u.ControlMode=ControlMode.Manual;
            bool tick=false;
            for(int i=0;i<150 && e.State.Phase!="End";i++) {
                var s=e.AwaitingCommand ? e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window)) : e.Advance();
                tick |= s.Events.Any(x=>x.Kind=="Damage" && x.TargetId==end.Id && x.Detail=="fire" && x.Amount>3);
            }
            Assert.IsTrue(tick);
        }

        [TestCase(false)][TestCase(true)]
        public void SlamRequiresAHitAndEmitsItsExactKey(bool miss)
        {
            var e=Open(Ford,"skill.wrath_anvil_slam",miss);
            var step=Cast(e,"skill.wrath_anvil_slam",new Vec3(5,0,0));
            Assert.AreEqual("vfx.wrath_anvil_slam",step.Events.Single(x=>x.Kind=="SkillCast").PresentationId);
            foreach(var kind in new[]{SurfaceKind.MoltenSlag,SurfaceKind.CinderAsh})
                Assert.AreEqual(!miss,e.State.Surfaces.Nodes.Any(n=>n.Kind==kind));
        }

        [Test] public void FlaskPlacesThreeMetresAndFloodUsesTheFixedOutlet()
        {
            var e=Open(Ford,"skill.oil_flask_toss");
            var aim=new Vec3(3,0,1);
            var step=Cast(e,"skill.oil_flask_toss",aim);
            Assert.AreEqual("vfx.oil_flask_toss",step.Events.First(x=>x.Kind=="SkillCast").PresentationId);
            var oil=e.State.Surfaces.At(aim).Single(n=>n.Kind==SurfaceKind.LampOil);
            Assert.AreEqual(aim,oil.Shape.A);
            Assert.AreEqual(3,oil.Shape.Radius);

            e=Open(Blackanvil.Furnace,Blackanvil.Flood);
            var hero=e.State.Unit("protagonist");
            var cmd=new CastSkillCommand(hero.Id,Blackanvil.Flood,aim,e.Window);
            hero.Position=new Vec3(9,0,9);
            Assert.AreEqual("sluice.outOfReach",e.PreviewCommand(cmd).Error);
            hero.Position=default;
            e.State.Surfaces.Add(new SurfaceNode("outside",SurfaceKind.MoltenSlag,SpatialShape.Circle(new Vec3(2,0,10),1),null,3));
            var preview=e.PreviewCommand(cmd);
            Assert.That(preview.Reactions,Does.Contain("quench_steam"));
            Assert.AreEqual(SurfaceKind.MoltenSlag,Node(e,"furnace.slag").Kind);
            step=e.Submit(cmd);
            Assert.AreEqual("vfx.quench_flood",step.Events.First(x=>x.Kind=="SkillCast").PresentationId);
            Assert.AreEqual(SurfaceKind.MoltenSlag,Node(e,"outside").Kind);
            Assert.AreEqual(SurfaceKind.SteamCloud,Node(e,"furnace.slag").Kind);
            Assert.That(Node(e,"furnace.slag").Shape.Radius,Is.GreaterThan(4));
            Assert.IsTrue(e.State.Surfaces.BlocksLinear(default,new Vec3(10,0,0)));
        }

        [Test] public void AshWaveIgnoresDefenseAndReachesBeyondTheAsh()
        {
            var e=Open(Blackanvil.Mine,"skill.chain_lightning");
            var target=e.State.Unit("wraith");
            var other=e.State.Unit("ember_a");
            other.Position=target.Position+new Vec3(3.8,0,0);
            var step=Cast(e,"skill.chain_lightning",target.Position,target.Id);
            var flash=step.Events.Single(x=>x.Detail=="ash_flash");
            Assert.AreEqual("ShockBurst",flash.ReactionResult);
            Assert.That(flash.SurfaceIds,Does.Contain("crypt.ash"));
            Assert.That(e.State.Surfaces.Nodes.Any(n=>n.Id=="crypt.ash"),Is.False);
            Assert.IsTrue(step.Events.Any(x=>x.Cause.HasValue && step.Events[x.Cause.Value]==flash && x.TargetId==other.Id && x.Amount==18));
        }

        [TestCase(false, false, true, false)]
        [TestCase(true, true, true, false)]
        [TestCase(true, false, false, false)]
        [TestCase(true, false, true, true)]
        public void SluiceThermalShockRequiresAnExposedAnvilInTheChannel(
            bool enraged, bool shielded, bool inside, bool shouldShock)
        {
            var engine = Open(Blackanvil.Furnace, Blackanvil.Flood);
            var boss = engine.State.Unit("grimwald");
            if (enraged) boss.Statuses.Add(new StatusInstance { Id = "WrathPhase", SourceId = boss.Id });
            if (shielded) boss.Statuses.Add(new StatusInstance { Id = "WrathShield", SourceId = boss.Id });
            if (!inside) boss.Position = new Vec3(7, 0, 12);

            var hero = engine.State.Unit("protagonist");
            hero.Secondary = 2;
            var first = Cast(engine, Blackanvil.Flood, boss.Position, boss.Id);
            Assert.That(first.Events.Any(e => e.Detail == "quench_steam"), Is.True);
            Assert.That(boss.HasStatus("QuenchedAnvil"), Is.EqualTo(shouldShock));
            Assert.That(boss.HP < boss.MaxHP, Is.EqualTo(shouldShock));
            Assert.That(boss.HasStatus("WrathShield"), Is.EqualTo(shielded));

            if (!shouldShock) return;
            int hpAfterShock = boss.HP;
            Ready(engine);
            Cast(engine, Blackanvil.Flood, boss.Position, boss.Id);
            Assert.AreEqual(hpAfterShock, boss.HP);
        }

        [Test] public void WhistleBreachAmplifiesTheNextThermalShock()
        {
            int Shock(bool blowWhistle)
            {
                var engine = Open(Blackanvil.Furnace, Blackanvil.Flood, whistle: blowWhistle);
                var boss = engine.State.Unit("grimwald");
                boss.Statuses.Add(new StatusInstance { Id = "WrathPhase", SourceId = boss.Id });
                if (blowWhistle)
                {
                    boss.Statuses.Add(new StatusInstance { Id = "WrathShield", SourceId = boss.Id });
                    engine.State.Unit("protagonist").Secondary = 2;
                    Cast(engine, Blackanvil.Whistle, boss.Position, boss.Id);
                    Assert.IsFalse(boss.HasStatus("WrathShield"));
                    Assert.IsTrue(boss.HasStatus("WhistleBreach"));
                    Ready(engine);
                }
                int hpBeforeFlood = boss.HP;
                Cast(engine, Blackanvil.Flood, boss.Position, boss.Id);
                Assert.IsTrue(boss.HasStatus("QuenchedAnvil"));
                Assert.IsFalse(boss.HasStatus("WhistleBreach"));
                return hpBeforeFlood - boss.HP;
            }
            Assert.Greater(Shock(true), Shock(false));
        }

        [TestCase(false)][TestCase(true)]
        public void WrathCrossingRaisesShieldOnceAndOnlyWhistleBearerCanBreakIt(bool whistle)
        {
            var e=Open(Blackanvil.Furnace,"skill.strike",whistle:whistle);
            var boss=e.State.Unit("grimwald");
            var hero=e.State.Unit("protagonist");
            hero.Position=boss.Position+new Vec3(-1,0,0);
            boss.Damage=boss.MaxHP/2-1;
            var hit=Cast(e,"skill.strike",boss.Position,boss.Id);
            Assert.AreEqual(1,hit.Events.Count(x=>x.Kind=="BossPhase"));
            Assert.IsTrue(boss.HasStatus("WrathPhase") && boss.HasStatus("WrathShield"));
            Assert.AreEqual(boss.MaxHP/2,boss.HP);
            Ready(e);
            var blow=new CastSkillCommand(hero.Id,Blackanvil.Whistle,boss.Position,e.Window,boss.Id);
            var result=e.Submit(blow);
            Assert.AreEqual(whistle,result.Accepted);
            Assert.AreEqual(!whistle,boss.HasStatus("WrathShield"));
            Assert.IsTrue(boss.HasStatus("WrathPhase"));
        }

        [Test] public void EndingTwoUnlockAndOneBottleUseAreIsolatedToTheSelectedHero()
        {
            var chapter=Pack();
            var selected=Blackanvil.Select(chapter,Origins(),Ford,StartingOrigins.Default,oilFlasks:1,inheritedWrath:true).ToJson();
            var hero=selected["units"][StartingOrigins.Default];
            Assert.That(hero["skills"].Values<string>(),Does.Contain("skill.wrath_anvil_slam"));
            Assert.That(Blackanvil.Select(chapter,Origins(),Ford,StartingOrigins.Default).Units[StartingOrigins.Default].Skills.Values<string>(),Does.Not.Contain("skill.use_oil_flask"));
            hero["stats"]["INITIATIVE"]=100; hero["stats"]["MAIN_ACTION_COUNT"]=2;
            var e=new BattleEngine(PackLoader.Parse(selected.ToString()),Ford,8,new MathSpatialQuery());
            Ready(e);
            var step=Cast(e,"skill.use_oil_flask",new Vec3(3,0,0));
            Assert.IsTrue(step.Events.Any(x=>x.Kind=="ItemUsed" && x.Detail=="item.lamp_oil_flask"));
            Assert.IsTrue(e.State.Surfaces.Nodes.Any(n=>n.Kind==SurfaceKind.LampOil));
            Ready(e);
            Assert.AreEqual("skill.item",e.PreviewCommand(new CastSkillCommand("protagonist","skill.use_oil_flask",default,e.Window)).Error);
        }

        [TestCase(Ford,3)][TestCase(Bridge,4)][TestCase(Blackanvil.Mine,3)][TestCase(Blackanvil.Furnace,1)]
        public void ReplaysMatchEveryEventAndTerminalState(string encounter,int expectedEnemies)
        {
            var pack=Blackanvil.Select(Pack(),Origins(),encounter,StartingOrigins.Default,new[]{Blackanvil.WhistleFlag});
            var commands=new System.Collections.Generic.Queue<IBattleCommand>();
            string Trace(bool record) {
                var trace=new StringBuilder();
                var result=BlackanvilSimulation.Run(pack,encounter,15,(engine,step)=>{
                    Assert.AreEqual(expectedEnemies,engine.State.Units.Count(u=>u.FactionId=="Corrupted"));
                    trace.AppendLine(JsonConvert.SerializeObject(step.Events));
                    if(engine.State.Winner!=null)trace.AppendLine(JsonConvert.SerializeObject(new{
                        engine.State.Winner,engine.State.Round,engine.State.Surfaces.Nodes,
                        units=engine.State.Units.Select(u=>new{u.Id,u.Position,u.HP,u.MP,u.ActiveStatuses})
                    }));
                },engine=>{
                    if(!record)return commands.Dequeue();
                    var command=BlackanvilSimulation.Choose(engine);
                    commands.Enqueue(command);
                    return command;
                });
                Assert.AreNotEqual("Timeout",result.Winner);
                if(encounter==Blackanvil.Mine && result.Winner=="Player")StringAssert.Contains("StoryFlagGranted",trace.ToString());
                return trace.ToString();
            }
            Assert.AreEqual(Trace(true),Trace(false));
            Assert.AreEqual(0,commands.Count);
        }
    }
}
