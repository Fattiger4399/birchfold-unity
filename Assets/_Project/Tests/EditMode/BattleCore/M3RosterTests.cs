using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed partial class RosterMechanismTests
    {
        static readonly string[] Advanced={"shaman","astrologer","blademaster","guardian","necromancer","berserker"};
        static bool IsAdvanced(string cls)=>Advanced.Contains(cls);
        static UnitState FixtureSummon(BattleEngine e, UnitState owner, string template, int index, double level=1) {
            var u=e.State.Spawn(new JObject {["id"]="fixture_"+index,["unitId"]="v04.unit."+template,
                ["position"]=new JArray(owner.Position.X+.6,owner.Position.Y,owner.Position.Z),["ownerUnitId"]=owner.Id,
                ["controlMode"]="AIPreset",["factionId"]=owner.FactionId});
            u.SummonLevel=level;return u;
        }
        BattleEngine EquipFor(string cls,string id,int rank) {
            var data=(JObject)roster.DeepClone();var rule=data["skills"][id]["passiveRule"];
            var eq=(JArray)data["units"]["v04.class."+cls]["equipment"];
            string tag=(string)rule["equipmentTag"],empty=(string)rule["emptySlot"];
            if(tag!=null){
                var item=((JObject)data["items"]).Properties().Select(p=>p.Value).First(i=>i["tags"].Values<string>().Contains(tag));
                var slot=(string)item["slot"];
                foreach(var row in eq.Where(v=>(string)data["items"][(string)v["itemId"]]["slot"]==slot).ToArray())row.Remove();
                eq.AddFirst(new JObject{["itemId"]=(string)item["id"]});
            }
            if(empty!=null)foreach(var row in eq.Where(v=>(string)data["items"][(string)v["itemId"]]["slot"]==empty).ToArray())row.Remove();
            var pack=RosterExpansion.Select(chapter,data,Encounter,"v04.class."+cls);
            var engine=new BattleEngine(pack,Encounter,42,new MathSpatialQuery());
            engine.SetPracticeLevel("protagonist",rank);
            if(cls=="blademaster" && (bool?)rule["focusExpert"]==true)engine.State.Unit("protagonist").ChooseWeaponFocus(tag);
            Ready(engine);return engine;
        }
        void ExerciseAdvanced(BattleEngine e,string cls,string id,JToken skill,int rank) {
            var hero=e.State.Unit("protagonist");
            if(!(bool)skill["enabled"]){
                if(!hero.ActivePassiveIds.Contains(id))hero=EquipFor(cls,id,rank).State.Unit(hero.Id);
                CollectionAssert.Contains(hero.ActivePassiveIds,id);return;
            }
            var foe=e.State.Unit("farmer_a");var ally=e.State.Unit("warden");
            foe.Position=hero.Position+new Vec3(1.2,0,0);
            ally.Position=hero.Position+new Vec3(0,0,1.2);
            var side=(string)skill["targetSide"];
            var target=side=="self"?hero:side=="ally"?ally:foe;
            if(cls=="blademaster")SetStatus(hero,"martial_flow",20,1);
            if(cls=="guardian"){SetStatus(hero,"guarding",rank,rank);SetStatus(foe,"marked",1,rank);}
            if(cls=="berserker"){
                hero.Damage=hero.MaxHP/2;
                if(!id.EndsWith(".rage"))SetStatus(hero,"rage",rank,rank);
            }
            if(cls=="necromancer"){
                e.SetSkillLevel(hero.Id,"v04.necromancer.undead_lord",Math.Max(10,rank));
                if((string)skill["source"]["目标类型"]=="己方召唤物"){
                    target=FixtureSummon(e,hero,"corpse",0);FixtureSummon(e,hero,"skeleton",1);
                } else if(skill["steps"].Any(s=>(string)s["op"]=="sacrifice")){
                    var take=skill["steps"].First(s=>(string)s["op"]=="sacrifice");
                    for(int i=0;i<4;i++)FixtureSummon(e,hero,(string)take["tag"],i);
                }else if(id.EndsWith(".death_exchange"))FixtureSummon(e,hero,"skeleton",0);
            }
            if(cls=="shaman" && skill["requires"]!=null) {
                for(int i=0;i<4;i++)FixtureSummon(e,hero,"totem_fire",i);
                SetStatus(hero,"colossus_wrath",4,rank);
            }
            if(id.EndsWith(".star_inscription"))target=hero;
            int cost=BattleEngine.SkillCost(hero,skill);
            var log=Cast(e,id,target).Events;
            Assert.AreEqual(cost,log.First(ev=>ev.Kind=="SkillCast" && ev.Detail==id).Amount);
            Assert.False(log.Any(ev=>ev.Kind=="ItemUnavailable" || ev.Kind=="SummonRejected"),id);
            if(skill["steps"].Any(st=>(string)st["op"]=="summon"))Assert.True(log.Any(ev=>ev.Kind=="Summon"),id);
        }

        [Test] public void AdvancedSheetsCompleteThe378SkillRoster() {
            var skills=((JObject)roster["skills"]).Properties().Where(p=>!FinalClasses.Contains(p.Name.Split('.')[1])).ToArray();
            Assert.AreEqual(378,skills.Length);
            Assert.AreEqual(378,skills.Select(s=>(string)s.Value["skill_code"]).Distinct().Count());
            CollectionAssert.AreEqual(new[]{30,27,27,25,24,23},Advanced.Select(c=>skills.Count(s=>s.Name.Split('.')[1]==c)));
            foreach(var row in skills) {
                Assert.AreEqual(row.Name,(string)row.Value["skill_code"]);Assert.IsNotEmpty((string)roster["texts"][row.Name+".description"]);
                Assert.True(row.Value["steps"].Any() || row.Value["passiveRule"]?.HasValues==true,row.Name);
            }
        }
        [Test] public void DungeonCarriesOnlyPersistentHeroCounters() {
            var dungeon=new System.Collections.Generic.Dictionary<(string unit,string template,string status),double>();
            var e=Battle("blademaster");var hero=e.State.Unit("protagonist");
            SetStatus(hero,"martial_flow",9,1);e.SaveDungeonCounters(dungeon);
            Assert.AreEqual(1,dungeon.Count);
            var next=new BattleEngine(packs["blademaster"],Encounter,21,new MathSpatialQuery());
            next.RestoreDungeonCounters(dungeon);
            Assert.AreEqual(9,next.State.Unit("protagonist").ActiveStatuses.Single(s=>s.Id==Status+"martial_flow").Value("strength"));
            dungeon.Clear();next=new BattleEngine(packs["blademaster"],Encounter,21,new MathSpatialQuery());next.RestoreDungeonCounters(dungeon);
            Assert.Zero(next.State.Unit("protagonist").ActiveStatuses.Single(s=>s.Id==Status+"martial_flow").Value("strength"));
        }

        [Test] public void RandomChainRetainsFirstTargetAndPreviewIsRepeatable() {
            var choices=new System.Collections.Generic.HashSet<string>();
            for(uint seed=1;seed<=12;seed++){
                var e=new BattleEngine(packs["shaman"],Encounter,seed,new MathSpatialQuery());
                e.SetPracticeLevel("protagonist",10);Ready(e);
                var hero=e.State.Unit("protagonist");var first=e.State.Unit("farmer_a");
                first.Position=hero.Position+new Vec3(2,0,0);
                for(int i=0;i<3;i++)e.State.Spawn(new JObject{
                    ["id"]="chain_"+i,["unitId"]=first.Def.Id,["controlMode"]="AIPreset",["factionId"]=first.FactionId,
                    ["position"]=new JArray(first.Position.X+i+1,first.Position.Y,first.Position.Z)});
                var command=new CastSkillCommand(hero.Id,"v04.shaman.chain_lightning",first.Position,e.Window,first.Id);
                var preview=e.PreviewCommand(command);Assert.True(preview.Legal,preview.Error);
                CollectionAssert.AreEqual(preview.DirectTargets,e.PreviewCommand(command).DirectTargets);
                Assert.AreEqual(3,preview.DirectTargets.Distinct().Count());Assert.AreEqual(first.Id,preview.DirectTargets[0]);
                choices.Add(preview.DirectTargets[1]);
            }
            Assert.Greater(choices.Count,1);
        }

        [Test] public void DeathLordRejectsOverBudgetBatchBeforeAnyCostOrSpawn() {
            var e=Battle("necromancer");var hero=e.State.Unit("protagonist");
            const string hands="v04.necromancer.raise_dead_hand";
            var cmd=new CastSkillCommand(hero.Id,hands,hero.Position,e.Window,hero.Id);
            int mp=hero.MP, actions=hero.Primary;
            Assert.AreEqual("summon.capacity",e.PreviewCommand(cmd).Error);Assert.False(e.Submit(cmd).Accepted);
            Assert.AreEqual(mp,hero.MP);Assert.AreEqual(actions,hero.Primary);Assert.False(e.State.Units.Any(u=>u.HasTag("hand")));
            e.SetSkillLevel(hero.Id,"v04.necromancer.undead_lord",2);
            var batch=Cast(e,hands,hero);Assert.AreEqual(3,batch.Events.Count(ev=>ev.Kind=="Summon"));
            Assert.AreEqual(3.3,e.State.Units.Where(u=>u.HasTag("hand")).Sum(u=>u.SummonLevel),1e-6);
            Ready(e);e.RefillPracticeResources(hero.Id);
            Assert.AreEqual("summon.capacity",e.PreviewCommand(new CastSkillCommand(hero.Id,hands,hero.Position,e.Window,hero.Id)).Error);
        }
        [Test] public void FourTotemsCreateColossusAndWrathConsumesAll() {
            var e=Battle("shaman",20);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            Cast(e,"v04.shaman.elemental_totem",hero);Ready(e);e.RefillPracticeResources(hero.Id);
            for(int i=0;i<4;i++){
                Cast(e,"v04.shaman.ice_armor",hero);Ready(e);e.RefillPracticeResources(hero.Id);
            }
            var totems=e.State.Units.Where(u=>u.HasTag("totem") && u.Alive).ToArray();
            Assert.AreEqual(4,totems.Length);Assert.AreEqual("cold",totems[0].Element);
            var col=Cast(e,"v04.shaman.totem_colossus",hero).Events.Single(ev=>ev.Kind=="Summon");
            var giant=e.State.Unit(col.TargetId);Assert.AreEqual(1,giant.Primary);Assert.AreEqual(1,giant.Secondary);
            Ready(e);e.RefillPracticeResources(hero.Id);
            var flame=Cast(e,"v04.shaman.totem_flame",foe).Events;
            Assert.AreEqual(totems[0].Id,flame.First(ev=>ev.Kind=="Despawn").TargetId);
            Assert.True(flame.Any(ev=>ev.Kind=="Damage" && ev.Detail=="cold"));
            Ready(e);e.RefillPracticeResources(hero.Id);SetStatus(hero,"colossus_wrath",4,20);
            var wrath=Cast(e,"v04.shaman.colossus_wrath",hero).Events;
            Assert.AreEqual(3,wrath.Count(ev=>ev.Kind=="Despawn"));
            var elder=e.State.Unit(wrath.Single(ev=>ev.Kind=="Summon").TargetId);
            Assert.AreEqual(7,elder.Primary);Assert.AreEqual(30,elder.SummonLevel);Assert.AreEqual(4,elder.SummonRemaining);
        }
        [TestCase(1,true)][TestCase(30,false)] public void KnightWardSharesOnceWithinRangeAndGuardianCounters(int metres,bool protectedAlly) {
            var data=chapter.ToJson();
            var placement=data["encounters"][Encounter]["units"].Single(v=>(string)v["id"]=="farmer_a");
            placement["unitId"]="v04.class.astrologer";placement["controlMode"]="Manual";
            var pack=RosterExpansion.Select(new ChapterPack(data),roster,Encounter,"v04.class.guardian");
            var e=new BattleEngine(pack,Encounter,42,new MathSpatialQuery());e.SetPracticeLevel("protagonist",20);Ready(e);
            var guardian=e.State.Unit("protagonist");var ward=e.State.Unit("warden");var attacker=e.State.Unit("farmer_a");
            ward.Position=guardian.Position+new Vec3(1,0,0);Cast(e,"v04.guardian.knight_guard",ward);
            guardian.Position=ward.Position+new Vec3(metres,0,0);attacker.Position=ward.Position+new Vec3(2,0,0);
            for(int i=0;i<160 && !(e.AwaitingCommand && e.ActiveUnitId==attacker.Id);i++){
                if(e.AwaitingCommand)e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window));else e.Advance();
            }
            Assert.AreEqual(attacker.Id,e.ActiveUnitId);guardian.Reaction=1;
            var result=e.Submit(new CastSkillCommand(attacker.Id,"v04.astrologer.stellar_lance",ward.Position,e.Window,ward.Id));
            Assert.True(result.Accepted,result.Error);
            Assert.AreEqual(protectedAlly,result.Events.Any(ev=>ev.Kind=="Guard" && ev.SourceId==guardian.Id && ev.TargetId==ward.Id));
            if(protectedAlly){
                Assert.True(result.Events.Any(ev=>ev.Kind=="SkillCast" && ev.Detail=="v04.guardian.defensive_riposte"));
                Assert.True(result.Events.All(ev=>ev.Kind!="Damage" || ev.TargetId!=ward.Id || ev.Amount==0));
            }else Assert.True(result.Events.Any(ev=>ev.Kind=="Damage" && ev.TargetId==ward.Id && ev.Amount>0));
        }

        [Test] public void StellarHasteChangesOrderMovementAndDispelsOnlyGreaterSlow() {
            var e=Battle("astrologer",20);var ally=e.State.Unit("warden");int order=ally.Order;
            SetStatus(ally,"greater_slow",1,20);SetStatus(ally,"bleed",2,20);
            var initiative=ally.Stat("INITIATIVE");var move=ally.Stat("MOVE_METERS");
            Cast(e,"v04.astrologer.stellar_haste",ally);
            Assert.False(ally.HasStatus(Status+"greater_slow"));Assert.True(ally.HasStatus(Status+"bleed"));
            Assert.AreEqual(order+3,ally.Order);Assert.Greater(ally.Stat("INITIATIVE"),initiative);Assert.Greater(ally.Stat("MOVE_METERS"),move);
        }
        [Test] public void MassSlowUsesSeparateSavesAndMovesFailedTargetsDownTheOrder() {
            var data=(JObject)roster.DeepClone();
            data["units"]["v04.class.astrologer"]["stats"]["DEBUFF_MAGIC_ACCURACY"]=1000;
            var pack=RosterExpansion.Select(chapter,data,Encounter,"v04.class.astrologer");
            for(uint seed=1;seed<=16;seed++){
                var e=new BattleEngine(pack,Encounter,seed,new MathSpatialQuery());e.SetPracticeLevel("protagonist",20);Ready(e);
                var foe=e.State.Unit("farmer_a");var other=e.State.Unit("farmer_b");other.Position=foe.Position+new Vec3(.25,0,0);
                foe.Order=other.Order=5;double metres=foe.MoveMeters;
                var log=Cast(e,"v04.astrologer.mass_slow",foe).Events;
                Assert.GreaterOrEqual(log.Count(ev=>ev.Kind=="Save"),2);
                if(!log.Any(ev=>ev.Kind=="Save" && ev.TargetId==foe.Id && ev.Detail=="fail"))continue;
                Assert.AreEqual(3,foe.Order);Assert.AreEqual(2,foe.ActiveStatuses.Single(st=>st.Id==Status+"slow").Value("strength"));
                Assert.AreEqual(Math.Max(0,metres-3),foe.MoveMeters);return;
            }
            Assert.Fail("No failed save across deterministic seeds");
        }
        [Test] public void DualAndSingleDisciplinesExcludeEachOtherAndOffhandIsInvoked() {
            var e=Battle("blademaster",20);var hero=e.State.Unit("protagonist");
            Assert.True(hero.ActivePassiveIds.Contains("v04.blademaster.dual_discipline"));
            Assert.False(hero.ActivePassiveIds.Contains("v04.blademaster.single_focus"));
            e.State.Unit("farmer_a").Position=hero.Position+new Vec3(1,0,0);
            var log=Cast(e,"v04.blademaster.offhand_assault",e.State.Unit("farmer_a")).Events;
            Assert.True(log.Any(ev=>ev.Kind=="ItemUsed" && ev.Detail=="v04.item.dueling_blade"));
            hero=EquipFor("blademaster","v04.blademaster.single_focus",20).State.Unit(hero.Id);
            Assert.True(hero.ActivePassiveIds.Contains("v04.blademaster.single_focus"));Assert.False(hero.ActivePassiveIds.Contains("v04.blademaster.dual_discipline"));
        }
        [Test] public void FreezingTotemWardInheritsDefenseAndDurationAtTwenty() {
            foreach(int rank in new[]{19,20}){
                var e=Battle("shaman",rank);var hero=e.State.Unit("protagonist");var ally=e.State.Unit("warden");
                FixtureSummon(e,hero,"totem_cold",0);FixtureSummon(e,hero,"totem_fire",1);
                double cold=ally.Stat("ICE_DEFENSE"),fire=ally.Stat("FIRE_DEFENSE");
                Cast(e,"v04.shaman.totem_ward",ally);
                Assert.AreEqual(cold+4*rank,ally.Stat("ICE_DEFENSE"));Assert.AreEqual(fire,ally.Stat("FIRE_DEFENSE"));
                Assert.AreEqual(rank==20?5:3,ally.ActiveStatuses.Single(st=>st.Id==Status+"totem_ward_cold").Remaining);
                Assert.False(e.State.Unit("fixture_0").Alive);Assert.True(e.State.Unit("fixture_1").Alive);
            }
        }
        [Test] public void FusionChoosesHighestLevelsAndEliteCapRejectsBeforeSacrifice() {
            var e=Battle("necromancer",20);var hero=e.State.Unit("protagonist");
            for(int i=0;i<6;i++)FixtureSummon(e,hero,"corpse",i,i+1);
            var result=Cast(e,"v04.necromancer.tomb_guard",hero);
            var elite=e.State.Unit(result.Events.Single(ev=>ev.Kind=="Summon").TargetId);
            Assert.AreEqual(18,elite.SummonLevel);Assert.GreaterOrEqual(elite.Stat("DAMAGE_REDUCTION"),.1);
            CollectionAssert.AreEqual(new[]{"fixture_5","fixture_4","fixture_3","fixture_2"},result.Events.Where(ev=>ev.Kind=="Despawn").Select(ev=>ev.TargetId));
            Ready(e);e.RefillPracticeResources(hero.Id);
            FixtureSummon(e,hero,"corpse",6);FixtureSummon(e,hero,"corpse",7);
            var attempt=e.Submit(new CastSkillCommand(hero.Id,"v04.necromancer.tomb_guard",hero.Position,e.Window,hero.Id));
            Assert.False(attempt.Accepted);Assert.AreEqual(4,e.State.Units.Count(u=>u.Alive && u.HasTag("corpse")));
        }
        [Test] public void FuryCryUsesStrictHealthThresholdAndEnhancesExactlyTwoBonuses() {
            foreach(var input in new[]{(19,.49,7.9),(20,.50,8.0),(20,.49,18.0)}){
                var e=Battle("berserker",input.Item1);var hero=e.State.Unit("protagonist");
                var cmd=new CastSkillCommand(hero.Id,"v04.berserker.fury_cry",hero.Position,e.Window,hero.Id);
                Assert.AreEqual("skill.prerequisite",e.PreviewCommand(cmd).Error);
                hero.Damage=(int)Math.Ceiling(hero.MaxHP*(1-input.Item2));Cast(e,"v04.berserker.fury_cry",hero);
                var training=hero.ActiveStatuses.Single(st=>st.Id==Status+"rage_training");
                Assert.AreEqual(input.Item3,training.Value("strength"),1e-6);Assert.AreEqual(2,training.BonusSkills.Distinct().Count());
            }
        }
        [TestCase(10,1)][TestCase(20,2)] public void RageRankSelectsBonusesAndChangesDefense(int rank,int count) {
            var e=Battle("berserker",rank);var hero=e.State.Unit("protagonist");
            var hp=hero.MaxHP;double damage=hero.Stat("ATTACK_DAMAGE"),evade=hero.Stat("MELEE_EVADE"),save=hero.Stat("SAVE_BODY");
            Cast(e,"v04.berserker.rage",hero);
            Assert.AreEqual(count,hero.ActiveStatuses.Count(st=>st.Id.StartsWith(Status+"rage_")));
            Assert.Greater(hero.MaxHP,hp);Assert.Greater(hero.Stat("ATTACK_DAMAGE"),damage);
            Assert.Less(hero.Stat("MELEE_EVADE"),evade);Assert.Greater(hero.Stat("SAVE_BODY"),save);
        }
    }
}
