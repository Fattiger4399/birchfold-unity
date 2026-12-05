using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed partial class RosterMechanismTests
    {
        static readonly string[] FinalClasses={"bard","assassin","druid","onimusha","benediction","spellknight"};

        void ExerciseFinal(BattleEngine e,string cls,string id,JToken skill,int rank)
        {
            var hero=e.State.Unit("protagonist");
            if(cls=="druid"){SetStatus(hero,"nature_avatar",5,rank);SetStatus(hero,"greater_avatar",5,rank);}
            if(!(bool)skill["enabled"]){
                if(!hero.ActivePassiveIds.Contains(id))hero=EquipFor(cls,id,rank).State.Unit(hero.Id);
                CollectionAssert.Contains(hero.ActivePassiveIds,id);
                return;
            }
            var foe=e.State.Unit("farmer_a");
            var ally=e.State.Unit("warden");
            foe.Position=hero.Position+new Vec3(1,0,0);
            ally.Position=hero.Position+new Vec3(0,0,1);
            var side=(string)skill["targetSide"];
            var target=(bool?)skill["dyingOnly"]==true?e.State.Unit("fallen_ally"):side=="ally"?ally:side=="self"?hero:foe;
            if(cls=="bard")
                foreach(var key in new[]{"music_theory","sword_dance","rhetoric"})hero.ActiveStatuses.Single(st=>st.Id==Status+key).Values["levelValue"]=40;
            if(cls=="onimusha" && skill["formStatus"]!=null)SetStatus(hero,((string)skill["formStatus"]).Substring(Status.Length),rank,rank);
            if(cls=="assassin"){
                SetStatus(hero,"assassin_stealth",rank,rank);SetStatus(hero,"contract_open",1,rank);
                SetStatus(foe,"observe",5,rank);SetStatus(foe,"assassination_target",1,rank).SourceId=hero.Id;SetStatus(foe,"bleed",2,rank);
            }
            if(cls=="spellknight"){SetStatus(hero,"spell_charge",5,rank);SetStatus(foe,"marked",1,rank);}
            var expected=BattleEngine.SkillCost(hero,skill);
            var result=Cast(e,id,target);
            Assert.AreEqual(expected,result.Events.First(ev=>ev.Kind=="SkillCast" && ev.Detail==id).Amount,id);
            Assert.False(result.Events.Any(ev=>ev.Kind=="ItemUnavailable" || ev.Kind=="SummonRejected"),id);
        }
        [Test]public void FinalRosterHas523UniqueExecutableWorkbookRows(){
            var skills=((JObject)roster["skills"]).Properties().ToArray();
            Assert.AreEqual(523,skills.Length);
            Assert.AreEqual(523,skills.Select(p=>(string)p.Value["skill_code"]).Distinct().Count());
            Assert.AreEqual(523,skills.Select(p=>((string)p.Value["source"]["sheet"],(int)p.Value["source"]["row"])).Distinct().Count());
            CollectionAssert.AreEqual(new[]{28,26,24,23,22,22},FinalClasses.Select(k=>skills.Count(p=>p.Name.Split('.')[1]==k)));
            foreach(var skill in skills){
                Assert.AreEqual(skill.Name,(string)skill.Value["skill_code"]);
                Assert.IsNotEmpty((string)roster["texts"][skill.Name+".description"]);
                Assert.True(skill.Value["steps"].Any(i=>(string)i["op"]!="invokeItem") || skill.Value["steps"].Any() && !FinalClasses.Contains(skill.Name.Split('.')[1]) || skill.Value["passiveRule"]?.HasValues==true,skill.Name);
            }
        }
        static void Refill(BattleEngine e){Ready(e);e.RefillPracticeResources("protagonist");}
        [Test]public void MaskGrantsAndRevokesFinishersWithoutChangingLearnedRanks(){
            var e=Battle("onimusha",20);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            foe.Position=hero.Position+new Vec3(1,0,0);
            double accuracy=hero.Stat("MELEE_ACCURACY");
            var strike=roster["skills"]["v04.onimusha.oni_finisher"];
            Assert.False(hero.FormAllows(strike));Cast(e,"v04.onimusha.oni_mask",hero);Refill(e);
            Assert.True(hero.FormAllows(strike));Assert.AreEqual(accuracy+20,hero.Stat("MELEE_ACCURACY"));
            Cast(e,"v04.onimusha.oni_finisher",foe);
            Assert.False(hero.FormAllows(strike));Assert.AreEqual(accuracy,hero.Stat("MELEE_ACCURACY"));Assert.AreEqual(20,hero.SkillLevel((string)strike["id"]));
        }
        [Test]public void GroveUnlocksAtFiveAndRestoresWhenStrengthFalls(){
            var e=Battle("druid",20);var hero=e.State.Unit("protagonist");
            var roots=roster["skills"]["v04.druid.root_slam"];
            Assert.False(hero.FormAllows(roots));SetStatus(hero,"nature_avatar",4,20);
            var before=hero.Stat("SUB_ACTION_COUNT");Cast(e,"v04.druid.nurturing_rest",hero);
            Assert.True(hero.FormAllows(roots));Assert.AreEqual(before+1,hero.Stat("SUB_ACTION_COUNT"));
            SetStatus(hero,"nature_avatar",4,20);Assert.False(hero.FormAllows(roots));Assert.AreEqual(before,hero.Stat("SUB_ACTION_COUNT"));
            Assert.True(e.State.Surfaces.Zones.Any(z=>z.Owner==hero.Id && z.Id=="v04.zone.nature_domain"));
        }
        [TestCase(19,3)][TestCase(20,5)]public void GroupRegenerationAndResurrection(int rank,int duration){
            var e=Battle("benediction",rank);var ally=e.State.Unit("warden");var hero=e.State.Unit("protagonist");
            hero.Position=ally.Position+new Vec3(.6,0,0);ally.Damage=ally.MaxHP/2;hero.Damage=hero.MaxHP/2;ally.MpSpent=Math.Min(25,ally.MaxMP);
            Cast(e,"v04.benediction.abundant_life",ally);
            foreach(var u in new[]{hero,ally})Assert.AreEqual(duration,u.ActiveStatuses.Single(st=>st.Id==Status+"abundant_life").Remaining);
            int round=e.State.Round,mp=hero.MP,hp=ally.HP;
            for(int i=0;i<200 && (e.State.Round==round || e.State.Phase=="Initiative");i++)
                if(e.AwaitingCommand)e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window));else e.Advance();
            Assert.Greater(ally.HP,hp);Assert.Greater(hero.MP,mp);
            Refill(e);var fallen=e.State.Unit("fallen_ally");fallen.SummonStats["MAX_HP"]=200;Cast(e,"v04.benediction.reviving_wind",fallen);
            Assert.False(fallen.Dying);Assert.AreEqual(rank<20?1:Math.Max(1,(int)(fallen.MaxHP*.01)),fallen.HP);
        }
        [Test]public void BardMovesAndCleansesAlliesIndividually(){
            var e=Battle("bard",20);var ally=e.State.Unit("warden");var hero=e.State.Unit("protagonist");
            var pos=ally.Position;Cast(e,"v04.bard.charge_dance",ally);Assert.Greater(Vec3.DistanceXZ(pos,ally.Position),1);
            Assert.True(ally.HasStatus(Status+"dancers_grace"));Refill(e);ally.Position=hero.Position+new Vec3(.5,0,0);
            foreach(var u in new[]{ally,hero}){SetStatus(u,"bleed",2,1);SetStatus(u,"fear",5,5);}
            var events=Cast(e,"v04.bard.serene_concerto",ally).Events;
            Assert.True(events.Any(ev=>ev.Kind=="StatusRemoved" && ev.Detail==Status+"fear"));
            Assert.True(ally.HasStatus(Status+"bleed") && hero.HasStatus(Status+"bleed"));
        }
        [Test]public void ObservationDesignationAndExecutionHaveOwnerAndConsumeMark(){
            var e=Battle("assassin",20);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            foe.Position=hero.Position+new Vec3(1,0,0);
            Cast(e,"v04.assassin.assassin_stealth",hero);Refill(e);Cast(e,"v04.assassin.hidden_observation",foe);
            Assert.True(hero.HasFlag("hidden"));Assert.AreEqual(4,foe.ActiveStatuses.Single(st=>st.Id==Status+"observe").Value("strength"));
            Refill(e);Cast(e,"v04.assassin.observe_enemy",foe);Refill(e);Cast(e,"v04.assassin.designate",foe);
            Assert.AreEqual(hero.Id,foe.ActiveStatuses.Single(st=>st.Id==Status+"assassination_target").SourceId);
            Refill(e);var events=Cast(e,"v04.assassin.lethal_kill",foe).Events;
            Assert.True(events.Any(ev=>ev.Kind=="Hit" || ev.Kind=="Crit"));Assert.False(foe.HasStatus(Status+"observe"));
            Assert.True(hero.HasStatus(Status+"marked"));Assert.False(hero.HasFlag("hidden"));
        }
        BattleEngine WithTemplate(string cls,string placementId,string template) {
            var data=chapter.ToJson();
            data["encounters"][Encounter]["units"].Single(row=>(string)row["id"]==placementId)["unitId"]="v04.class."+template;
            var pack=RosterExpansion.Select(new ChapterPack(data),roster,Encounter,"v04.class."+cls);
            var e=new BattleEngine(pack,Encounter,42,new MathSpatialQuery());
            e.SetPracticeLevel("protagonist",20);Ready(e);return e;
        }
        [Test]public void ArmsBlessingStrengthensAnEquippedLegacyMasteryOnlyAboveRankOne(){
            var e=WithTemplate("benediction","warden","warrior");var ally=e.State.Unit("warden");
            e.SetSkillLevel(ally.Id,"v04.warrior.sword_mastery",10);
            double original=ally.Stat("MELEE_ACCURACY"),other=ally.Stat("RANGED_ACCURACY");
            Cast(e,"v04.benediction.arms_blessing",ally);
            var blessing=ally.ActiveStatuses.Single(st=>st.Id==Status+"arms_blessing");
            Assert.AreEqual(original+.2*blessing.Value("strength"),ally.Stat("MELEE_ACCURACY"),.0001);
            Assert.AreEqual(other,ally.Stat("RANGED_ACCURACY"));
            e.SetSkillLevel(ally.Id,"v04.warrior.sword_mastery",1);
            Assert.AreEqual(original-9,ally.Stat("MELEE_ACCURACY"),.0001);
        }
        [Test]public void AlliedBardRetriesAFailedAttackThroughTheReactionWindow(){
            var data=chapter.ToJson();
            data["encounters"][Encounter]["units"].Single(row=>(string)row["id"]=="warden")["unitId"]="v04.class.bard";
            var training=(JObject)roster.DeepClone();const string id="v04.spellknight.arcane_javelin";
            training["skills"][id]["steps"].Single(st=>(string)st["op"]=="attack")["precisionBase"]=new JObject{["t"]="num",["v"]=0};
            var pack=RosterExpansion.Select(new ChapterPack(data),training,Encounter,"v04.class.spellknight");
            var e=new BattleEngine(pack,Encounter,42,new MathSpatialQuery());Ready(e);
            var hero=e.State.Unit("protagonist");var bard=e.State.Unit("warden");var foe=e.State.Unit("farmer_a");
            bard.Position=hero.Position+new Vec3(0,0,.8);bard.Reaction=1;foe.Position=hero.Position+new Vec3(.9,0,0);
            e.SetSkillLevel(bard.Id,"v04.bard.timely_assertion",100);
            var events=Cast(e,id,foe).Events;
            Assert.True(events.Any(ev=>ev.Kind=="SkillCast" && ev.SourceId==bard.Id && ev.Detail=="v04.bard.timely_assertion"));
            Assert.True(events.Any(ev=>(ev.Kind=="Hit" || ev.Kind=="Crit") && ev.SourceId==hero.Id));Assert.Zero(bard.Reaction);
        }
        [Test]public void GhostMaskConvertsDamageIntoManaAndCollapsesWithPositiveHealth(){
            var e=WithTemplate("spellknight","farmer_a","onimusha");
            var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            foe.Position=hero.Position+new Vec3(.8,0,0);SetStatus(foe,"ghost_mask",20,20);foe.Reaction=0;
            SetStatus(hero,"spell_charge",20,20);foe.MpSpent=foe.MaxMP-1;
            int hp=foe.HP;
            var events=Cast(e,"v04.spellknight.arcane_cleave",foe).Events;
            Assert.True(events.Any(ev=>ev.Kind=="Defeat" && ev.TargetId==foe.Id));
            Assert.True(foe.HasStatus(Status+"mana_collapse"));Assert.True(foe.Dying);
            Assert.AreEqual(0,foe.MP);Assert.AreEqual(hp,foe.HP);
        }
        [Test]public void MaskSwitchRollbackReturnsTheOriginalStatusHandleAndSkillList(){
            var e=Battle("onimusha",20);var hero=e.State.Unit("protagonist");
            Cast(e,"v04.onimusha.oni_mask",hero);Refill(e);
            var original=hero.ActiveStatuses.Single(st=>st.Id==Status+"oni_mask");
            var snapshot=e.State.CaptureRollback();
            Cast(e,"v04.onimusha.fox_mask",hero);
            Assert.False(hero.HasStatus(original.Id));Assert.AreEqual("fox",hero.Appearance);
            snapshot();
            Assert.AreSame(original,hero.ActiveStatuses.Single(st=>st.Id==original.Id));
            Assert.AreEqual("oni",hero.Appearance);Assert.True(hero.FormAllows(roster["skills"]["v04.onimusha.oni_finisher"]));
            Assert.False(hero.FormAllows(roster["skills"]["v04.onimusha.fox_step"]));
        }
        [Test]public void UnpreparedFinisherDoesNotSpendAndReleaseSealsFurtherCharges(){
            var e=Battle("spellknight",20);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            foe.Position=hero.Position+new Vec3(1,0,0);
            var cmd=new CastSkillCommand(hero.Id,"v04.spellknight.spell_release",foe.Position,e.Window,foe.Id);
            int mp=hero.MP,actions=hero.Primary;
            Assert.False(e.Submit(cmd).Accepted);Assert.AreEqual(actions,hero.Primary);Assert.AreEqual(mp,hero.MP);
            Cast(e,"v04.spellknight.mana_burst",hero);Refill(e);
            var result=Cast(e,cmd.SkillId,foe);
            Assert.True(result.Events.Any(ev=>ev.Kind=="Damage" && ev.Detail=="arcane"));
            Assert.True(result.Events.Any(ev=>ev.Kind=="Save"));
            Assert.True(hero.HasStatus(Status+"charge_immunity"));Assert.False(hero.HasStatus(Status+"spell_charge"));
            Refill(e);Cast(e,"v04.spellknight.spell_charge",hero);Assert.False(hero.HasStatus(Status+"spell_charge"));
        }
        [Test]public void AdvancedFormsGrantTreantsAndUltimatesExcludeOneAnother(){
            var e=Battle("druid",20);var hero=e.State.Unit("protagonist");
            Assert.False(hero.FormAllows(roster["skills"]["v04.druid.nature_apostles"]));
            SetStatus(hero,"nature_avatar",5,20);SetStatus(hero,"greater_avatar",5,20);
            var events=Cast(e,"v04.druid.nature_apostles",hero).Events;
            var tree=e.State.Unit(events.Single(ev=>ev.Kind=="Summon").TargetId);
            Assert.AreEqual(hero.Id,tree.OwnerUnitId);Assert.AreEqual(40,tree.SummonLevel);
            Refill(e);
            Assert.AreEqual("skill.prerequisite",e.PreviewCommand(new CastSkillCommand(hero.Id,"v04.druid.call_of_life",hero.Position,e.Window,hero.Id)).Error);
        }
        [Test]public void SymphonicMasteryBuildsAndRemainsLockedAfterAndante(){
            var e=Battle("bard",20);var hero=e.State.Unit("protagonist");
            Cast(e,"v04.bard.hope_suite",hero);
            Assert.AreEqual(25,hero.LearnedLevel("v04.bard.music_theory"));
            Assert.AreEqual("aura",hero.Appearance);
            for(int i=0;i<3;i++){Refill(e);Cast(e,"v04.bard.hope_suite",hero);}
            Refill(e);Cast(e,"v04.bard.andante",hero);
            Assert.Zero(hero.LearnedLevel("v04.bard.music_theory"));
            Refill(e);Cast(e,"v04.bard.hope_suite",hero);Assert.Zero(hero.LearnedLevel("v04.bard.music_theory"));
        }
        [TestCase(19,1)][TestCase(20,2)]public void SpellChargeStacksExtendsAndConsumesOnMagicWeaponAttack(int rank,int amount){
            var e=Battle("spellknight",rank);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            Cast(e,"v04.spellknight.spell_charge",hero);var charge=hero.ActiveStatuses.Single(st=>st.Id==Status+"spell_charge");
            Assert.AreEqual(amount,charge.Value("strength"));Refill(e);
            Cast(e,"v04.spellknight.spell_charge",hero);Assert.AreEqual(amount*2,charge.Value("strength"));Assert.AreEqual(4,charge.Remaining);
            Refill(e);var events=Cast(e,"v04.spellknight.arcane_javelin",foe).Events;
            Assert.True(events.Any(ev=>ev.Kind=="ItemUsed"));Assert.False(hero.HasStatus(Status+"spell_charge"));
        }
    }
}
