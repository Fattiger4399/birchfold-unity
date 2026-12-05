using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed partial class RosterMechanismTests
    {
        const string Status="v04.status.";
        static StatusInstance SetStatus(UnitState unit,string key,double strength,int level) {
            var st=unit.Statuses.FirstOrDefault(s=>s.Id==Status+key);
            if(st==null){st=new StatusInstance {Id=Status+key,SourceId=unit.Id,Level=level,Remaining=3};unit.Statuses.Add(st);}
            st.Values["strength"]=strength;if(key.EndsWith("_theory"))st.Values["levelValue"]=strength;return st;
        }
        static UnitState PrepareM2(BattleEngine e,string cls,string id,UnitState target,int level) {
            var hero=e.State.Unit("protagonist");
            switch(cls) {
                case "paladin":
                    if(id.EndsWith(".banish_evil") || id.EndsWith(".repel_undead"))return e.State.Unit("target_cluster");
                    if(id.EndsWith(".rally_advance"))hero.Position=new Vec3(-10,0,-1);
                    if(id.EndsWith(".pure_sight"))SetStatus(target,"stealth",1,level);
                    break;
                case "rogue":
                    if(new[]{"ambush","shadow_step","covert_mark","shadow_blade","pierce_shadows","covert_strike"}.Contains(id.Split('.')[2]))
                        SetStatus(hero,"stealth",level,level);
                    if(id.EndsWith(".hemorrhage"))SetStatus(target,"bleed",level,level);
                    if(id.EndsWith(".field_dressing"))hero.Position=new Vec3(-10,0,-1);
                    break;
                case "scholar":
                    if(id.EndsWith(".tailor") || id.EndsWith(".administer") || id.EndsWith(".experimental_use") || id.EndsWith(".analyze_tactics") || id.EndsWith(".expose_weakness") || id.EndsWith(".break_resistance"))
                        SetStatus(target,"observe",Math.Max(2,level),level);
                    if(id.EndsWith(".spell_assist") || id.EndsWith(".channel_mana"))SetStatus(hero,"magic_theory",level,1);
                    if(id.EndsWith(".combat_advice") || id.EndsWith(".instant_guidance"))SetStatus(hero,"combat_theory",level,1);
                    break;
            }
            return target;
        }
        [Test]public void NineSheetsContain222ValidatedSkillsAndAllWorkbookRows() {
            var skills=((JObject)roster["skills"]).Properties().ToArray();
            Assert.AreEqual(222,skills.Where(s=>((string)s.Value["source"]["sheet"]).EndsWith("技能表")).Select(s=>(string)s.Value["skill_code"]).Distinct().Count());
            foreach(var pair in new[]{("paladin",26),("rogue",22),("hunter",24),("scholar",24)}) {
                var rows=skills.Where(s=>s.Name.StartsWith("v04."+pair.Item1+".")).ToArray();
                CollectionAssert.AreEquivalent(Enumerable.Range(2,pair.Item2),rows.Select(s=>(int)s.Value["source"]["row"]));
                foreach(var s in rows) {
                    Assert.That(s.Name,Does.Match(@"^v04\.[a-z]+\.[a-z_]+$"));
                    Assert.AreEqual((string)s.Value["source"]["技能名称"],(string)roster["texts"][s.Name]);
                    Assert.IsTrue((bool)s.Value["enabled"]?s.Value["steps"].Any():((JObject)s.Value["passiveRule"]).Count>0,s.Name);
                    Assert.IsNotEmpty((string)s.Value["recipe"]["template"]);
                }
                PackValidator.Validate(packs[pair.Item1].ToJson());
            }
        }

        [Test]public void CovertMarkPreservesConcealmentAndAmbushConsumesOneMark() {
            var e=Battle("rogue",10);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            var before=hero.Position;Cast(e,"v04.rogue.stealth",hero);
            Assert.True(hero.HasFlag("hidden"));Assert.Greater(Vec3.DistanceXZ(hero.Position,before),5.9);
            Ready(e);e.RefillPracticeResources(hero.Id);Cast(e,"v04.rogue.covert_mark",foe);
            Assert.True(hero.HasFlag("hidden"));Assert.AreEqual(2,foe.Statuses.Single(s=>s.Id==Status+"marked").Value("strength"));
            Ready(e);e.RefillPracticeResources(hero.Id);Cast(e,"v04.rogue.ambush",foe);
            Assert.False(hero.HasFlag("hidden"));Assert.AreEqual(1,foe.Statuses.Single(s=>s.Id==Status+"marked").Value("strength"));
        }
        [Test]public void HiddenEnemyRejectsSingleTargetAndAreaDamageReveals() {
            var e=Battle("scholar",10);var foe=e.State.Unit("farmer_a");SetStatus(foe,"stealth",5,5);
            var direct=new CastSkillCommand("protagonist","v04.scholar.long_scroll",foe.Position,e.Window,foe.Id);
            Assert.AreEqual("target.hidden",e.PreviewCommand(direct).Error);
            Cast(e,"v04.scholar.arcane_missiles",foe);Assert.False(foe.HasFlag("hidden"));
        }
        [Test]public void RangedAmbushUsesSelectedPistolAndMarksTheAttacker() {
            var e=Battle("rogue",10);var hero=e.State.Unit("protagonist");
            hero.SelectItem("weapon",null,"v04.item.pistol");SetStatus(hero,"stealth",10,10);
            var log=Cast(e,"v04.rogue.ambush",e.State.Unit("farmer_a")).Events;
            Assert.True(log.Any(ev=>ev.Kind=="ItemUsed" && ev.Detail=="v04.item.pistol"));
            Assert.True(hero.HasStatus(Status+"marked"));Assert.False(hero.HasFlag("hidden"));
        }

        [Test]public void LightFavorCleansesAtTenAndUndyingSoulWorksOnlyOnce() {
            foreach(int rank in new[]{1,10}) {
                var e=Battle("paladin",rank);var hero=e.State.Unit("protagonist");
                SetStatus(hero,"armor_break",1,1);Cast(e,"v04.paladin.light_favor",hero);
                Assert.AreEqual(rank<10,hero.HasStatus(Status+"armor_break"));
            }
            var battle=Battle("paladin",10);var paladin=battle.State.Unit("protagonist");
            SetStatus(paladin,"arterial_bleed",10000,1);
            for(int n=0;n<180 && paladin.HasStatus(Status+"indomitable");n++){
                if(battle.AwaitingCommand)battle.Submit(new EndTurnCommand(battle.ActiveUnitId,battle.Window));else battle.Advance();
            }
            Assert.False(paladin.HasStatus(Status+"indomitable"));Assert.AreEqual((int)(paladin.MaxHP*.15),paladin.HP);
        }

        [Test]public void HolyStrikeSplitsDamageAndBanishmentRequiresCorrectTags() {
            var e=Battle("paladin",10);var foe=e.State.Unit("target_cluster");
            var invalid=new CastSkillCommand("protagonist","v04.paladin.banish_evil",foe.Position,e.Window,"farmer_a");
            Assert.AreEqual("skill.prerequisite",e.PreviewCommand(invalid).Error);
            var hits=Cast(e,"v04.paladin.sacred_slash",foe).Events.Where(x=>x.Kind=="Damage").ToList();
            Assert.AreEqual(2,hits.Count(x=>x.Detail=="holy"));Assert.AreEqual(1,hits.Count(x=>x.Detail=="slash"));
            var hero=e.State.Unit("protagonist");Assert.That(hero.ActivePassiveIds,Does.Contain("v04.paladin.heavy_shield_mastery"));
            Assert.GreaterOrEqual(hero.Stat("SLASH_DEFENSE"),10);
        }
        [Test]public void OffhandUsesSeparateWeaponAndArcherySpendsMark() {
            var e=Battle("hunter",10);var foe=e.State.Unit("farmer_a");
            var events=Cast(e,"v04.hunter.dual_attack",foe).Events;
            CollectionAssert.AreEqual(new[]{"v04.item.sword","v04.item.side_saber"},events.Where(x=>x.Kind=="ItemUsed").Select(x=>x.Detail));
            Ready(e);e.RefillPracticeResources("protagonist");SetStatus(foe,"marked",2,1);
            Cast(e,"v04.hunter.hunter_archery",foe);Assert.AreEqual(1,foe.Statuses.Single(s=>s.Id==Status+"marked").Value("strength"));
        }
        [Test]public void BooksGrowFractionalTheoryAndAdviceSpendsItForThisBattle() {
            var e=Battle("scholar",10);var hero=e.State.Unit("protagonist");var ally=e.State.Unit("warden");
            const string advice="v04.scholar.combat_advice", theory="v04.scholar.combat_theory";
            var cmd=new CastSkillCommand(hero.Id,advice,ally.Position,e.Window,ally.Id);
            Assert.AreEqual("skill.prerequisite",e.PreviewCommand(cmd).Error);
            hero.SelectItem("pocket","book","v04.item.tactics_book");
            for(int i=0;i<2;i++) {
                var read=Cast(e,"v04.scholar.recite_classic",ally).Events;
                Assert.True(read.Any(x=>x.Kind=="ItemUsed" && x.Detail=="v04.item.tactics_book"));
                Ready(e);e.RefillPracticeResources(hero.Id);
            }
            double prior=hero.LearnedLevel(theory);
            Assert.GreaterOrEqual(prior,11);Cast(e,advice,ally);
            Assert.AreEqual(6,ally.ActiveStatuses.Single(s=>s.Id==Status+"combat_advice").Value("strength"));
            Assert.Less(hero.LearnedLevel(theory),prior);
            Assert.AreEqual(1,Battle("scholar",10).State.Unit("protagonist").LearnedLevel(theory));
        }

        [TestCase(1)][TestCase(10)]
        public void SpeedReadingUsesBattleRngAndRestoresNormalSavesAtTen(int rank) {
            var tables=(JObject)roster.DeepClone();
            tables["units"]["v04.class.scholar"]["stats"]["SAVE_MENTAL"]=1000;
            var pack=RosterExpansion.Select(chapter,tables,Encounter,"v04.class.scholar");
            bool arcane=false,martial=false,passed=false;
            for(uint seed=1;seed<=48 && !(arcane && martial && (rank<10 || passed));seed++) {
                var e=new BattleEngine(pack,Encounter,seed,new MathSpatialQuery());e.SetPracticeLevel("protagonist",rank);Ready(e);
                var log=Cast(e,"v04.scholar.speed_read",e.State.Unit("protagonist")).Events;
                var item=log.Single(ev=>ev.Kind=="ItemUsed").Detail;
                if(item=="v04.item.tactics_book"){martial=true;continue;}
                arcane=true;var save=log.Single(ev=>ev.Kind=="Save");
                if(rank<10)Assert.AreEqual("fail",save.Detail);else passed|=save.Detail=="pass";
            }
            Assert.True(arcane && martial);if(rank>=10)Assert.True(passed);
        }

        [Test]public void ScholarCanChooseSecondScrollAndRedirectSelfPotionToAlly() {
            var e=Battle("scholar",10);var hero=e.State.Unit("protagonist");var ally=e.State.Unit("warden");
            hero.SelectItem("pocket","attack_scroll","v04.item.ice_scroll");
            var cast=Cast(e,"v04.scholar.long_scroll",e.State.Unit("farmer_a")).Events;
            Assert.That(cast.Any(x=>x.Kind=="ItemUsed" && x.Detail=="v04.item.ice_scroll"));
            Assert.That(cast.Any(x=>x.Kind=="Damage" && x.Detail=="cold"));
            Ready(e);e.RefillPracticeResources(hero.Id);
            hero.Damage=100;ally.Damage=65;SetStatus(ally,"observe",2,10);
            Cast(e,"v04.scholar.administer",ally);
            Assert.AreEqual(100,hero.Damage);Assert.AreEqual(40,ally.Damage);
        }

        [Test]public void ExperimentalItemHalvesDamageAndCapsOnlyItsDebuff() {
            var e=Battle("scholar",10);var hero=e.State.Unit("protagonist");var ally=e.State.Unit("warden");
            SetStatus(ally,"observe",2,10);hero.SelectItem("pocket","consumable","v04.item.sample");
            var log=Cast(e,"v04.scholar.experimental_use",ally).Events;
            var damage=log.Single(ev=>ev.Kind=="Damage" && ev.TargetId==ally.Id);
            Assert.That(damage.Amount,Is.GreaterThan(0).And.LessThanOrEqualTo(10));
            Assert.AreEqual(1,ally.Statuses.Single(s=>s.Id==Status+"burn").Remaining);
            Assert.AreEqual(4.5,ally.Statuses.Single(s=>s.Id==Status+"observe").Value("strength"));
        }

        [Test]public void PaladinShieldBashActuallyRollsTheEquippedBlockReaction() {
            var data=chapter.ToJson();
            data["units"]["practice.target"]["equipment"]=new JArray(new JObject{["itemId"]="v04.item.shield"});
            var tables=(JObject)roster.DeepClone();
            tables["items"]["v04.item.shield"]["triggers"][0]["effects"][0]["chance"]["v"]=1;
            var pack=RosterExpansion.Select(new ChapterPack(data),tables,Encounter,"v04.class.paladin");
            var e=new BattleEngine(pack,Encounter,42,new MathSpatialQuery());Ready(e);
            var foe=e.State.Unit("farmer_a");foe.Reaction=1;
            var log=Cast(e,"v04.paladin.heavy_shield_mastery",foe).Events;
            Assert.True(log.Any(x=>x.Kind=="ItemUsed" && x.Detail=="v04.item.shield"));
            Assert.True(log.Any(x=>x.Kind=="DefenseReaction" && x.Detail=="block"));
            Assert.AreEqual(0,foe.Reaction);
        }

        [Test]public void GuardianAuraFollowsCasterStopsAtEdgeAndFallsWithOwner() {
            var e=Battle("paladin",10);var hero=e.State.Unit("protagonist");var ally=e.State.Unit("warden");
            double before=ally.Stat("BLUNT_DEFENSE");Cast(e,"v04.paladin.guardian_aura",hero);
            var aura=e.State.Surfaces.Zones.Single();Assert.True(aura.Persistent);Assert.AreEqual(6,aura.Radius);
            Assert.Greater(ally.Stat("BLUNT_DEFENSE"),before);
            hero.Position=new Vec3(12,0,0);Assert.AreEqual(hero.Position,aura.Center);Assert.AreEqual(before,ally.Stat("BLUNT_DEFENSE"));
            hero.Position=ally.Position;hero.Damage=hero.MaxHP;Assert.AreEqual(before,ally.Stat("BLUNT_DEFENSE"));
        }

        [TestCase(false)][TestCase(true)]
        public void CrossingThornsInEitherDirectionSavesAgainstTheCaster(bool leaving) {
            var e=Battle("hunter",10);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            Cast(e,"v04.hunter.thorn_field",foe);
            var zone=e.State.Surfaces.Zones.Single();Assert.AreEqual(15,zone.Strength);
            Ready(e);e.RefillPracticeResources(hero.Id);
            hero.Position=zone.Center+new Vec3(leaving?0:4,0,0);
            var endpoint=zone.Center+new Vec3(leaving?4:0,0,0);
            var result=e.Submit(new MoveCommand(hero.Id,endpoint,e.Window));Assert.True(result.Accepted,result.Error);
            var check=result.Events.Single(x=>x.Kind=="Save" && x.TargetId==hero.Id);
            if(check.Detail=="fail"){
                Assert.That(result.Events.Any(x=>x.Kind=="Damage" && x.Detail=="pierce" && x.TargetId==hero.Id));
                Assert.True(hero.HasFlag("noMoving"));
            }
        }

        [Test]public void FireInsideThicketDestroysItsEvasionAura() {
            var e=Battle("hunter",10);var hero=e.State.Unit("protagonist");
            Cast(e,"v04.hunter.quick_thicket",hero);
            var zone=e.State.Surfaces.Zones.Single();Assert.AreEqual(5,zone.Remaining);Assert.AreEqual(20,hero.Stat("RANGED_EVADE"));
            SetStatus(hero,"burn",2,1);
            for(int i=0;i<150 && e.State.Surfaces.Zones.Count>0;i++){
                if(e.AwaitingCommand)e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window));else e.Advance();
            }
            Assert.IsEmpty(e.State.Surfaces.Zones);Assert.AreEqual(0,hero.Stat("RANGED_EVADE"));Assert.Less(e.State.Round,5);
        }

        [Test]public void PureSightRevealsAndMarksOnlyConcealedTargets() {
            var tables=(JObject)roster.DeepClone();
            tables["units"]["v04.class.paladin"]["stats"]["DEBUFF_MAGIC_ACCURACY"]=1000;
            var pack=RosterExpansion.Select(chapter,tables,Encounter,"v04.class.paladin");
            for(uint seed=1;seed<=16;seed++) {
                var e=new BattleEngine(pack,Encounter,seed,new MathSpatialQuery());Ready(e);var hidden=e.State.Unit("farmer_b");
                SetStatus(hidden,"stealth",10,10);
                var log=Cast(e,"v04.paladin.pure_sight",hidden).Events;
                Assert.True(log.Where(x=>x.Kind=="Save").All(x=>x.TargetId==hidden.Id));
                if(!log.Any(x=>x.Kind=="Save" && x.Detail=="fail"))continue;
                Assert.False(hidden.HasFlag("hidden"));Assert.True(hidden.HasStatus(Status+"marked"));return;
            }
            Assert.Fail("No failed resistance across deterministic seeds.");
        }

        [TestCase(1,12,2)][TestCase(10,15,3)][TestCase(20,16.5,3)]
        public void ScrollModifiersReachTargetsInnerPowerAndMp(int sl,double range,int capacity) {
            var e=Battle("scholar",sl);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            string broad="v04.scholar.broad_scroll",strong="v04.scholar.potent_scroll";
            Assert.AreEqual(range,BattleEngine.SkillRange(hero,roster["skills"]["v04.scholar.long_scroll"]),.0001);
            var cluster=e.State.Units.Where(u=>u.FactionId==foe.FactionId).Take(3).ToArray();
            for(int i=0;i<cluster.Length;i++)cluster[i].Position=foe.Position+new Vec3(.2*i,0,0);
            var cmd=new CastSkillCommand(hero.Id,broad,foe.Position,e.Window,foe.Id);
            Assert.AreEqual(capacity,e.PreviewCommand(cmd).DirectTargets.Count);
            var weaker=Cast(e,broad,foe).Events;Assert.AreEqual(1,weaker.Count(x=>x.Kind=="ItemUsed" && x.Detail.EndsWith("arcane_scroll")));
            Ready(e);e.RefillPracticeResources(hero.Id);
            var stronger=Cast(e,strong,foe).Events;
            Assert.Greater(stronger.First(x=>x.Kind=="Damage").Amount,weaker.First(x=>x.Kind=="Damage").Amount);
            Assert.Greater(stronger.First(x=>x.Kind=="SkillCast").Amount,weaker.First(x=>x.Kind=="SkillCast").Amount);
        }
    }
}
