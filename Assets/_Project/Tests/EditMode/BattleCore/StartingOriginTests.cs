using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed class StartingOriginTests
    {
        const string Encounter=OriginSimulation.Encounter;
        static ChapterPack Chapter => ChapterOneReplayTests.LoadPack();
        static JObject Tables => JObject.Parse(File.ReadAllText("Assets/_Project/CombatData/Resources/Combat/StartingOrigins.json"));
        static UnitState Hero(BattleEngine e)=>e.State.Unit("protagonist");
        static UnitState Foe(BattleEngine e)=>e.State.Unit("farmer_a");
        static BattleEngine Open(string origin,Action<JObject> setup=null)
        {
            var release=StartingOrigins.Select(Chapter,Tables,Encounter,"class."+origin).ToJson();
            var unit=release["units"]["class."+origin]["stats"];
            unit["INITIATIVE"]=90;unit["HIT_CHANCE"]=1;unit["CRIT_CHANCE"]=0;
            var placements=release["encounters"][Encounter]["units"];
            placements.Single(p=>(string)p["id"]=="farmer_a")["position"]=new JArray(2,0,0);
            release["units"]["enemy.crazed_farmer"]["stats"]["MAX_HP"]=220;
            setup?.Invoke(release);
            var e=new BattleEngine(PackLoader.Parse(release.ToString()),Encounter,24,new MathSpatialQuery());
            Ready(e);return e;
        }
        static void Ready(BattleEngine e)
        {
            for(int i=0;i<64;i++){
                if(e.AwaitingCommand && e.ActiveUnitId=="protagonist")return;
                if(e.AwaitingCommand)e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window));else e.Advance();
            }
            Assert.Fail("No protagonist window");
        }
        static StepResult Cast(BattleEngine e,string key,UnitState target=null)
        {
            Ready(e);target??=Foe(e);
            var cast=new CastSkillCommand(Hero(e).Id,"skill."+key,target.Position,e.Window,target.Id);
            var result=e.Submit(cast); Assert.That(result.Accepted,Is.True,result.Error);
            return result;
        }
        static StatusInstance Status(string id,int remaining=2)=>new StatusInstance{Id=id,Level=1,Remaining=remaining,SourceId="spitter"};

        [TestCase("gatekeeper","strike",0,"Damage")]
        [TestCase("gatekeeper","water_dragon",4,"Displace")]
        [TestCase("gatekeeper","fireball",5,"Surface")]
        [TestCase("gatekeeper","chain_lightning",5,"Hit")]
        [TestCase("bailiff","ledger_cleave",0,"Damage")]
        [TestCase("bailiff","chalk_line",3,"Displace")]
        [TestCase("bailiff","iron_seal",3,"StatusApplied")]
        [TestCase("bailiff","pitch_flask",4,"Surface")]
        [TestCase("woodsman","hunting_shot",0,"Damage")]
        [TestCase("woodsman","pitch_arrow",3,"Surface")]
        [TestCase("woodsman","quicklime_pouch",3,"StatusRemoved")]
        [TestCase("woodsman","snare_bolas",4,"StatusApplied")]
        [TestCase("ash_penitent","ashen_staff",0,"Resource")]
        [TestCase("ash_penitent","lustral_wash",4,"Resource")]
        [TestCase("ash_penitent","sin_transference",3,"StatusRemoved")]
        [TestCase("ash_penitent","tolling_bell",5,"Damage")]
        public void SkillConsumesPublishedPoolAndRunsEffects(string origin,string key,int cost,string effect)
        {
            var e=Open(origin);var hero=Hero(e);var foe=Foe(e);var ally=e.State.Unit("warden");
            var skill=e.State.Pack.Skills["skill."+key];
            var target=(string)skill["targetSide"]=="ally"?ally:foe;
            foe.Statuses.Add(Status("OozeCoated"));ally.Statuses.Add(Status("OozeCoated"));ally.Statuses.Add(Status("Wet"));ally.Damage=30;
            var prior=target.Position;int reaction=hero.Reaction;
            if(key=="quicklime_pouch")e.State.Surfaces.Add(new SurfaceNode("ooze",SurfaceKind.PurpleOoze,SpatialShape.Circle(ally.Position,1),"spitter",2));
            var events=Cast(e,key,target).Events;
            Assert.That(events.Single(x=>x.Kind=="SkillCast").Amount,Is.EqualTo(cost));
            Assert.That(events.Any(x=>x.Kind==effect));
            Assert.That((string)skill["actionKind"]=="primary"?hero.Primary:hero.Secondary,Is.Zero);
            switch(key){
                case "chalk_line":Assert.AreEqual(2,Vec3.DistanceXZ(prior,target.Position),.001);Assert.AreEqual(reaction+1,hero.Reaction);break;
                case "iron_seal":Assert.AreEqual(2,target.ActiveStatuses.Single(s=>s.Id=="MarkedDebt").Remaining);break;
                case "snare_bolas":Assert.That(target.MoveMeters,Is.EqualTo(target.Stat("MOVE_METERS")*.4).Within(.001));break;
                case "quicklime_pouch":Assert.That(e.State.Surfaces.Nodes.Any(n=>n.Id=="ooze"),Is.False);Assert.IsFalse(ally.HasStatus("Wet") || ally.HasStatus("OozeCoated"));break;
                case "lustral_wash":Assert.Less(ally.Damage,30);Assert.IsFalse(ally.HasStatus("OozeCoated"));break;
                case "ashen_staff":Assert.That(events.Any(x=>x.Kind=="Resource" && x.Detail=="mp" && x.TargetId==hero.Id && x.Amount==3));break;
            }
        }

        [Test] public void GatekeeperInheritsTheOriginalFourSlotsFormulasAndStats()
        {
            var basePack=Chapter;
            var selected=StartingOrigins.Select(basePack,Tables,Encounter,StartingOrigins.Default);
            Assert.IsTrue(JToken.DeepEquals(basePack.Units["hero.protagonist"].Data["stats"],selected.Units[StartingOrigins.Default].Data["stats"]));
            Assert.IsTrue(JToken.DeepEquals(basePack.Units["hero.protagonist"].Skills,selected.Units[StartingOrigins.Default].Skills));
            foreach(var key in basePack.Skills.Properties())Assert.IsTrue(JToken.DeepEquals(key.Value,selected.Skills[key.Name]));
            foreach(var formula in basePack.Formulas.Properties())Assert.IsTrue(JToken.DeepEquals(formula.Value,selected.Formulas[formula.Name]));
        }
        [Test] public void LanternRefundsOnlyFirstReactionAndShortensOozeOnWater()
        {
            var e=Open("gatekeeper");var h=Hero(e);
            e.State.Surfaces.Add(new SurfaceNode("ooze",SurfaceKind.PurpleOoze,SpatialShape.Circle(Foe(e).Position,1),null,2));
            Cast(e,"water_dragon");Assert.AreEqual(2,h.MpSpent);
            var zap=Cast(e,"chain_lightning");Assert.That(zap.Events.Any(x=>x.Kind=="Reaction"));Assert.AreEqual(7,h.MpSpent);
            var coated=Open("gatekeeper",p=>{
                ((JArray)p["encounters"][Encounter]["surfaces"]).Add(new JObject{["id"]="pool",["kind"]="Water",["a"]=new JArray(0,0,0),["radius"]=1,["isStatic"]=true});
            });
            // Walk into ooze sharing the pool. Terrain-owned application uses the same status hook.
            coated.State.Surfaces.Add(new SurfaceNode("ooze",SurfaceKind.PurpleOoze,SpatialShape.Circle(Hero(coated).Position,1),null,3));
            Assert.IsTrue(coated.Submit(new MoveCommand("protagonist",new Vec3(.5,0,0),coated.Window)).Accepted);
            Assert.AreEqual(1,Hero(coated).ActiveStatuses.Single(s=>s.Id=="OozeCoated").Remaining);
        }
        [Test]public void MarkedKillHealsAndGrantsExactlyOneBoostedMove()
        {
            var e=Open("bailiff");var h=Hero(e);h.Damage=16;
            Cast(e,"iron_seal");Foe(e).Damage=Foe(e).MaxHP-1;
            Cast(e,"ledger_cleave");Assert.AreEqual(8,h.Damage);Assert.AreEqual(9,h.MoveMeters);
            Ready(e);Assert.IsTrue(e.Submit(new MoveCommand(h.Id,new Vec3(-.5,0,0),e.Window)).Accepted);
            Assert.AreEqual(7,h.MoveMeters);Assert.AreEqual(0,h.NextMoveBonus);
        }
        [Test]public void BailiffGetsDebtRewardWhenAnEnemyLeavesHisReach()
        {
            var e=Open("bailiff",p=>{
                var farmer=p["encounters"][Encounter]["units"].Single(u=>(string)u["id"]=="farmer_a");
                farmer["controlMode"]="Manual";
            });
            Hero(e).Damage=20;
            for(int i=0;i<120;i++) {
                if(e.AwaitingCommand && e.ActiveUnitId==Foe(e).Id)break;
                if(e.AwaitingCommand)e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window));else e.Advance();
            }
            Assert.AreEqual(Foe(e).Id,e.ActiveUnitId);
            var step=e.Submit(new MoveCommand(Foe(e).Id,new Vec3(4,0,0),e.Window));
            Assert.That(step.Events.Any(x=>x.Kind=="Opportunity" && x.SourceId=="protagonist"));
            Assert.That(Hero(e).Damage,Is.EqualTo(12));
            Assert.That(Hero(e).NextMoveBonus,Is.EqualTo(2));
        }
        [Test]public void SinglePreviewLocksOneHostileEvenWhenUnitsOverlap()
        {
            var e=Open("woodsman");var foe=Foe(e);e.State.Unit("farmer_b").Position=foe.Position;
            var shot=new CastSkillCommand("protagonist","skill.hunting_shot",foe.Position,e.Window,foe.Id);
            CollectionAssert.AreEqual(new[]{foe.Id},e.PreviewCommand(shot).DirectTargets);
            Assert.AreEqual("target.required",e.PreviewCommand(new CastSkillCommand("protagonist","skill.hunting_shot",new Vec3(-8,0,-8),e.Window)).Error);
        }
        [Test]public void EnhancedCleavePiercesDefenseAndMarkedDebtChangesBothAttackDirections()
        {
            int Hit(bool enhanced,bool marked,bool markCaster){
                var e=Open("bailiff",p=>p["units"]["enemy.crazed_farmer"]["stats"]["SLASH_DEFENSE"]=40);
                if(enhanced)Foe(e).Statuses.Add(Status("Burning"));
                if(marked)Foe(e).Statuses.Add(Status("MarkedDebt"));
                if(markCaster)Hero(e).Statuses.Add(Status("MarkedDebt"));
                return (int)Cast(e,"ledger_cleave").Events.Single(x=>x.Kind=="Damage").Amount;
            }
            Assert.Greater(Hit(true,false,false),Hit(false,false,false));
            Assert.Less(Hit(false,false,true),Hit(false,false,false));
            var crit=Open("bailiff",p=>p["units"]["class.bailiff"]["stats"]["CRIT_CHANCE"]=.81);
            Foe(crit).Statuses.Add(Status("MarkedDebt"));Assert.That(Cast(crit,"ledger_cleave").Events.Any(x=>x.Kind=="Crit"));
        }
        [Test]public void FirstFrostAddsInitiativeAndEvadesOnlyFirstDeparture()
        {
            var e=Open("woodsman");var h=Hero(e);Assert.That(h.Initiative,Is.InRange(100d,101d));var foe=Foe(e);
            StepResult Leave(){Ready(e);h.Position=new Vec3(0,0,0);return e.Submit(new MoveCommand(h.Id,new Vec3(-2,0,0),e.Window));}
            var first=Leave();Assert.That(first.Events.Any(x=>x.Kind=="Disengage"));Assert.AreEqual(1,foe.Reaction);
            Cast(e,"hunting_shot");var second=Leave();Assert.That(second.Events.Any(x=>x.Kind=="Opportunity"));Assert.Zero(foe.Reaction);
        }
        [Test]public void TransferMovesEveryStackPreservesSourceAndEmpowersOnlyNextSpell()
        {
            var e=Open("ash_penitent");var ally=e.State.Unit("warden");var h=Hero(e);
            foreach(string id in new[]{"Burning","Burning","Shocked","OozeCoated","Wet"})ally.Statuses.Add(Status(id,1));
            var illegal=new CastSkillCommand(h.Id,"skill.sin_transference",Foe(e).Position,e.Window,Foe(e).Id);
            Assert.AreEqual("target.side",e.PreviewCommand(illegal).Error);
            Cast(e,"sin_transference",ally);
            Assert.That(ally.Statuses.Select(s=>s.Id),Is.EquivalentTo(new[]{"Wet"}));
            Assert.AreEqual(2,h.Statuses.Count(s=>s.Id=="Burning" && s.SourceId=="spitter" && s.Remaining==1));
            Assert.That(h.Stat("MAG"),Is.EqualTo(16*1.45).Within(.0001));
            Assert.AreEqual(24,h.Statuses.Single(s=>s.Id=="SinBurden").Value("shadow"));
            var bell=Cast(e,"tolling_bell");Assert.AreEqual(2,bell.Events.Count(x=>x.Kind=="Damage" && x.Detail=="shadow"));
            Assert.IsFalse(h.HasStatus("SinBurden"));h.Primary=1;
            Assert.AreEqual(1,Cast(e,"tolling_bell").Events.Count(x=>x.Kind=="Damage"));
        }
        [TestCase("bailiff",true)][TestCase("ash_penitent",false)]
        public void OozeFrenzyRespectsVesselImmunity(string origin,bool frenzy)
        {
            var e=Open(origin);var h=Hero(e);h.Statuses.Add(Status("OozeCoated"));
            e.State.Surfaces.Add(new SurfaceNode("ooze",SurfaceKind.PurpleOoze,SpatialShape.Circle(h.Position,1),null,3));
            e.Submit(new MoveCommand(h.Id,new Vec3(0,0,1),e.Window));
            Assert.AreEqual(frenzy,h.HasStatus("OozeFrenzy"));
        }
        [Test]public void ValidatorRejectsUnknownTransferStatusOrFractionalPower()
        {
            var tables=Tables;var op=tables["skills"]["skill.sin_transference"]["steps"][0]; op["perKind"]=1.5;
            Assert.Throws<InvalidDataException>(()=>StartingOrigins.Select(Chapter,tables,Encounter,StartingOrigins.Default));
            op["perKind"]=8;op["statuses"]=new JArray("Unknown");
            Assert.Throws<InvalidDataException>(()=>StartingOrigins.Select(Chapter,tables,Encounter,StartingOrigins.Default));
        }
        [TestCase("gatekeeper")][TestCase("bailiff")][TestCase("woodsman")][TestCase("ash_penitent")]
        public void HarvestCreekReplaysEveryEvent(string origin)
        {
            var p=StartingOrigins.Select(Chapter,Tables,Encounter,"class."+origin);
            List<string> Run(){var trace=new List<string>();var r=OriginSimulation.Run(p,1729,step=>trace.Add(JsonConvert.SerializeObject(step.Events)));Assert.AreEqual("Player",r.Winner);return trace;}
            CollectionAssert.AreEqual(Run(),Run());
        }
    }
}
