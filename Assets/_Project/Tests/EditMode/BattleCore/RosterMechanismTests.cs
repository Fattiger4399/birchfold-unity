using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed partial class RosterMechanismTests
    {
        const string Folder="Assets/_Project/CombatData/";
        const string Encounter="encounter.battle_gym";
        static JObject Tables()=>JObject.Parse(File.ReadAllText(Folder+"V04Roster/Resources/V04Roster/Roster.json"));
        static IEnumerable<TestCaseData> Skills() {
            foreach(var row in ((JObject)Tables()["skills"]).Properties())
                yield return new TestCaseData(row.Name).SetName("Roster_"+row.Name);
        }
        ChapterPack chapter;
        JObject roster;
        readonly Dictionary<string,ChapterPack> packs=new();
        [OneTimeSetUp]public void Load() {
            roster=Tables();
            var baseData=JObject.Parse(File.ReadAllText("Assets/StreamingAssets/chapter1_release.json"));
            baseData["encounters"][Encounter]=JObject.Parse(File.ReadAllText(Folder+"BattleGymEncounter.json"));
            var dummy=(JObject)baseData["units"]["enemy.crazed_farmer"].DeepClone();
            dummy["id"]="practice.target";dummy["stats"]["MAX_HP"]=1000;dummy["presets"]=new JArray();dummy.Remove("reactionSkillId");
            baseData["units"]["practice.target"]=dummy;
            chapter=PackLoader.Parse(baseData.ToString());
            foreach(string cls in new[]{"warrior","mage","cleric","marksman","paladin","rogue","hunter","scholar","shaman","astrologer","guardian","necromancer","berserker","blademaster"}.Concat(FinalClasses))
                packs.Add(cls,RosterExpansion.Select(chapter,roster,Encounter,"v04.class."+cls));
        }
        BattleEngine Battle(string cls,int level=1) {
            var e=new BattleEngine(packs[cls],Encounter,42,new MathSpatialQuery()); e.SetPracticeLevel("protagonist",level);Ready(e);return e;
        }
        static void Ready(BattleEngine e) {
            for(int i=0;i<200;i++) {
                if(e.AwaitingCommand && e.ActiveUnitId=="protagonist")return;
                if(e.AwaitingCommand)e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window));else e.Advance();
            }
            Assert.Fail("No player window in 200 scheduler batches");
        }
        static StepResult Cast(BattleEngine e,string id,UnitState target) {
            var cmd=new CastSkillCommand("protagonist",id,target.Position,e.Window,target.Id);
            Assert.IsTrue(e.PreviewCommand(cmd).Legal,id+" "+e.PreviewCommand(cmd).Error);
            var batch=e.Submit(cmd);Assert.IsTrue(batch.Accepted,batch.Error);
            Assert.That(batch.Events.Any(x=>x.Kind=="SkillCast" && x.Detail==id),Is.True,id);
            return batch;
        }
        [Test]public void FiveSheetsAndCoexistence() {
            var skills=((JObject)roster["skills"]).Properties().ToArray();
            CollectionAssert.AreEqual(new[]{12,35,30,27,22},new[]{"common","warrior","mage","cleric","marksman"}.Select(cls=>skills.Count(p=>p.Name.Split('.')[1]==cls)));
            Assert.AreEqual(126,skills.Where(s=>new[]{"common","warrior","mage","cleric","marksman"}.Contains(s.Name.Split('.')[1])).Select(s=>(string)s.Value["skill_code"]).Distinct().Count());
            var originalSurfaces=new[]{"Fire","Water","Lightning","PurpleOoze","ElectrifiedWater","DryWheat","SteamCloud"};
            CollectionAssert.AreEqual(originalSurfaces,Enumerable.Range(0,originalSurfaces.Length).Select(i=>Enum.GetName(typeof(SurfaceKind),i)));
            CollectionAssert.AreEquivalent(originalSurfaces,((JObject)chapter.ToJson()["texts"]).Properties()
                .Where(p=>p.Name.StartsWith("surface.",StringComparison.Ordinal)).Select(p=>p.Name.Substring(8)));
            Assert.IsFalse(chapter.Units.Keys.Any(k=>k.StartsWith("v04.")));
            foreach(var pack in packs.Values)PackValidator.Validate(pack.ToJson());
        }
        [TestCaseSource(nameof(Skills))]
        public void ExecutesWorkbookRow(string id) {
            string cls=id.Split('.')[1];if(cls=="common")cls="warrior";
            var skill=roster["skills"][id];
            Assert.IsNotEmpty((string)roster["texts"][id+".description"]);
            foreach(int rank in new[]{1,10,20}) {
                var e=Battle(cls,rank);var hero=e.State.Unit("protagonist");
                Assert.AreEqual((bool?)skill["passiveRule"]?["fixedLevel"]==true?1:rank,hero.SkillLevel(id));
                if(FinalClasses.Contains(cls)){ExerciseFinal(e,cls,id,skill,rank);continue;}
                if(IsAdvanced(cls)){ExerciseAdvanced(e,cls,id,skill,rank);continue;}
                if((bool)skill["enabled"]==false) {
                    var rule=(JObject)skill["passiveRule"];Assert.IsNotEmpty(rule.Properties().ToArray());
                    if(rule["equipmentTag"]==null && rule["stance"]==null)Assert.Contains(id,hero.ActivePassiveIds.ToList());
                    continue;
                }
                UnitState target=e.State.Unit((bool?)skill["dyingOnly"]==true?"fallen_ally":
                    (string)skill["targetSide"]=="ally"?"warden":(string)skill["targetSide"]=="self"?"protagonist":"farmer_a");
                if(id.EndsWith(".hidden_shot")) {
                    Cast(e,"v04.marksman.sniper_hide",hero);Ready(e);e.RefillPracticeResources(hero.Id);
                }
                if(id.EndsWith(".arcane_inscription") || id.EndsWith(".flame_ground") || id.EndsWith(".frost_ground") || id.EndsWith(".missile_domain"))target=hero;
                if(id.EndsWith(".flare"))target.Statuses.Add(new StatusInstance {Id="v04.status.stealth",Remaining=3,Level=1,SourceId=hero.Id});
                target=PrepareM2(e,cls,id,target,rank);
                int expectedCost=BattleEngine.SkillCost(hero,skill);var events=Cast(e,id,target).Events;
                Assert.AreEqual(expectedCost,events.First(x=>x.Kind=="SkillCast").Amount, id);
                Assert.False(events.Any(x=>x.Kind=="ItemUnavailable"),id);
                if(skill["steps"].Any(s=>(string)s["op"]=="invokeItem"))Assert.True(events.Any(x=>x.Kind=="ItemUsed"),id);
            }
        }
        [Test]public void MagazineCostsOneAndRefillRestoresCapacity() {
            var e=Battle("marksman",10);var hero=e.State.Unit("protagonist");var rounds=hero.ActiveStatuses.Single(s=>s.Id=="v04.status.magazine");
            Assert.AreEqual(5,rounds.Value("capacity"));var before=rounds.Value("strength");
            Cast(e,"v04.marksman.magazine_shot",e.State.Unit("farmer_a"));Assert.AreEqual(before-1,rounds.Value("strength"));
            e.RefillPracticeResources(hero.Id);Assert.AreEqual(5,rounds.Value("strength"));
        }
        [Test]public void InscriptionDiscountAndRevivalResolve() {
            var e=Battle("mage",10);var hero=e.State.Unit("protagonist");
            var spell=roster["skills"]["v04.mage.arcane_missiles"];int before=BattleEngine.SkillCost(hero,spell);
            Cast(e,"v04.mage.arcane_inscription",hero);Assert.Less(BattleEngine.SkillCost(hero,spell),before);
            e=Battle("cleric",10);var ally=e.State.Unit("fallen_ally");Assert.True(ally.Dying);
            Cast(e,"v04.common.scroll",ally);Assert.False(ally.Dying);Assert.Greater(ally.HP,0);
        }
        [Test]public void DelayedBlastFiresExactlyTwoRoundsLater() {
            var e=Battle("mage",10);var foe=e.State.Unit("farmer_a");int round=e.State.Round;
            Cast(e,"v04.mage.arcane_blast",foe);Assert.IsNotEmpty(e.State.Surfaces.Zones);
            for(int i=0;i<200;i++) {
                var batch=e.AwaitingCommand?e.Submit(new EndTurnCommand(e.ActiveUnitId,e.Window)):e.Advance();
                if(!batch.Events.Any(x=>x.Kind=="ZoneExpired"))continue;
                Assert.AreEqual(round+2,e.State.Round);Assert.That(batch.Events.Select(x=>x.Kind),Does.Contain("Save"));
                Assert.That(batch.Events.Any(x=>x.Kind=="Damage" && x.Detail=="arcane"));return;
            }
            Assert.Fail("Blast did not expire");
        }
        
        [Test]public void HigherEnvironmentOverwritesAndIndependentAurasCoexist() {
            var e=Battle("mage");var hero=e.State.Unit("protagonist");
            Cast(e,"v04.mage.arcane_inscription",hero);Ready(e);e.RefillPracticeResources(hero.Id);
            Cast(e,"v04.mage.arcane_blast",hero);Ready(e);e.RefillPracticeResources(hero.Id);
            var invalid=new CastSkillCommand(hero.Id,"v04.mage.arcane_blast",hero.Position,e.Window,hero.Id);
            Assert.AreEqual("zone.occupied",e.PreviewCommand(invalid).Error);
            e.SetPracticeLevel(hero.Id,20);Cast(e,"v04.mage.flame_ground",hero);
            Assert.True(e.State.Surfaces.Zones.Any(z=>z.Id=="v04.zone.flame_ground"));
            Assert.True(e.State.Surfaces.Zones.Any(z=>z.Id=="v04.zone.arcane_inscription"));
            Assert.False(e.State.Surfaces.Zones.Any(z=>z.Id=="v04.zone.arcane_blast" && z.Covers(hero.Position)));
            Assert.True(e.State.Surfaces.Nodes.Any(n=>n.Kind==SurfaceKind.Water));
        }
        [Test]public void ZoneAddsSpellDamageAndChargeBuffExpiresAfterOneRoll() {
            var e=Battle("mage",10);var hero=e.State.Unit("protagonist");var foe=e.State.Unit("farmer_a");
            Cast(e,"v04.mage.missile_domain",hero);double rider=e.State.Surfaces.Zones.Single().Strength;Assert.AreEqual(12.5,rider);
            Ready(e);e.RefillPracticeResources(hero.Id);
            var events=Cast(e,"v04.mage.arcane_missiles",foe).Events;
            Assert.GreaterOrEqual(events.Count(x=>x.Kind=="Damage" && x.TargetId==foe.Id),2);
            e=Battle("warrior",10);hero=e.State.Unit("protagonist");
            Cast(e,"v04.warrior.power_charge",hero);Assert.AreEqual(2,hero.ActiveStatuses.Single(s=>s.Id=="v04.status.power_charge").Remaining);
            Assert.AreEqual(5,hero.Stat("OUTGOING_DAMAGE_PCT"));Ready(e);e.RefillPracticeResources(hero.Id);
            Cast(e,"v04.warrior.multi_attack",e.State.Unit("farmer_a"));Assert.AreEqual(0,hero.Stat("OUTGOING_DAMAGE_PCT"));
        }
        [TestCase("staff","mage","v04.mage.arcane_lance")]
        [TestCase("codex","mage","v04.mage.arcane_lance")]
        [TestCase("amulet","cleric","v04.cleric.holy_judgment")]
        [TestCase("rifle","marksman","v04.common.ranged_attack")]
        [TestCase("pistol","marksman","v04.marksman.close_shot")]
        [TestCase("cannon","marksman","v04.common.ranged_attack")]
        [TestCase("knife","marksman","v04.common.ranged_attack")]
        public void EquippedItemResolvesBySlotAndTag(string item,string cls,string skill) {
            var tables=(JObject)roster.DeepClone();var units=tables["units"]["v04.class."+cls];string id="v04.item."+item;
            var eq=(JArray)units["equipment"];
            foreach(var old in eq.Where(j=>(string)tables["items"][(string)j["itemId"]]["slot"]==(string)tables["items"][id]["slot"]).ToArray())old.Remove();
            eq.AddFirst(new JObject {["itemId"]=id});
            var pack=RosterExpansion.Select(chapter,tables,Encounter,"v04.class."+cls);
            Assert.Greater(pack.Items[id].WeaponDamage,0);
            var e=new BattleEngine(pack,Encounter,2,new MathSpatialQuery());Ready(e);
            var events=Cast(e,skill,e.State.Unit("farmer_a")).Events;Assert.True(events.Any(ev=>ev.Kind=="ItemUsed" && ev.Detail==id));
        }
        [Test]public void NestedItemUseProjectsAndConsumesBothSupplies() {
            var tables=(JObject)roster.DeepClone();var nested=(JObject)tables["items"]["v04.item.ward"];
            nested["useSteps"]=new JArray(new JObject {["op"]="invokeItem",["slot"]="pocket",["tag"]="potion"});
            var pack=RosterExpansion.Select(chapter,tables,Encounter,"v04.class.warrior");
            var e=new BattleEngine(pack,Encounter,7,new MathSpatialQuery());Ready(e);var hero=e.State.Unit("protagonist");hero.Damage=50;
            var result=Cast(e,"v04.common.pocket",hero);
            CollectionAssert.AreEqual(new[]{"v04.item.ward","v04.item.potion"},result.Events.Where(x=>x.Kind=="ItemUsed").Select(x=>x.Detail));
            Assert.AreEqual(34,hero.Damage);Assert.AreEqual(5,hero.ItemCounts["v04.item.potion"]);Assert.AreEqual(5,hero.ItemCounts["v04.item.ward"]);
            Ready(e);e.RefillPracticeResources(hero.Id);hero.ItemCounts["v04.item.potion"]=0;
            var cmd=new CastSkillCommand(hero.Id,"v04.common.pocket",hero.Position,e.Window,hero.Id);
            Assert.AreEqual("skill.item",e.PreviewCommand(cmd).Error);Assert.AreEqual(6,hero.ItemCounts["v04.item.ward"]);
        }
        
        [Test]public void ATemporaryItemTriggerLivesOnlyInsideItsOwnSkill() {
            var tables=(JObject)roster.DeepClone();const string cls="v04.class.mage";
            var spell=(JObject)tables["skills"]["v04.mage.arcane_missiles"];
            var attack=(JObject)spell["steps"].Last;
            attack["damageBase"]=new JObject {["t"]="var",["name"]="weaponDamage"};
            var staff=tables["items"]["v04.item.staff"];
            staff["weapon"]["damage"]=new JObject {["t"]="var",["name"]="SL"};
            staff["useTriggers"][0]["effects"][0]["value"]=new JObject {["t"]="num",["v"]=50};
            var baseHit=(JObject)tables["skills"]["v04.common.unarmed"];
            baseHit["steps"]=new JArray(attack.DeepClone());
            var pack=RosterExpansion.Select(chapter,tables,Encounter,cls);
            var e=new BattleEngine(pack,Encounter,16,new MathSpatialQuery());e.SetPracticeLevel("protagonist",10);Ready(e);
            var foe=e.State.Unit("farmer_a");var first=Cast(e,"v04.mage.arcane_missiles",foe).Events;
            Assert.Greater(first.First(x=>x.Kind=="Damage").Amount,50);
            Ready(e);e.RefillPracticeResources("protagonist");
            var next=Cast(e,"v04.common.unarmed",foe).Events;
            Assert.AreEqual(0,next.First(x=>x.Kind=="Damage").Amount);
        }
        [Test]public void LevelTwentyConditionAndAliasesWorkThroughTheActionInterpreter() {
            var tables=(JObject)roster.DeepClone();string id="v04.common.melee_attack";
            tables["skills"][id]["steps"]=new JArray(JObject.Parse(
                "{'op':'gainResource','target':'self','resource':'hp','amount':{'t':'var','name':'skillLevel'},'if':{'t':'bin','op':'>=','l':{'t':'var','name':'SL'},'r':{'t':'num','v':20}}}"));
            var pack=RosterExpansion.Select(chapter,tables,Encounter,"v04.class.warrior");
            foreach(int rank in new[]{1,10,20}){
                var e=new BattleEngine(pack,Encounter,12,new MathSpatialQuery());e.SetPracticeLevel("protagonist",rank);Ready(e);
                var hero=e.State.Unit("protagonist");hero.Damage=70;Cast(e,id,e.State.Unit("farmer_a"));
                Assert.AreEqual(rank==20?50:70,hero.Damage);
            }
        }
        [Test]public void PotionAndShieldRestoreResourcesAndSeparateTemporaryHitPoints() {
            var e=Battle("warrior");var hero=e.State.Unit("protagonist");hero.Damage=50;
            Cast(e,"v04.common.potion",hero);Assert.AreEqual(34,hero.Damage);Assert.AreEqual(5,hero.ItemCounts["v04.item.potion"]);
            Ready(e);e.RefillPracticeResources(hero.Id);Cast(e,"v04.common.pocket",hero);
            Assert.AreEqual(9,hero.ActiveStatuses.Single(s=>s.Id=="v04.status.shield").Value("hp"));
        }
        
        [TestCase("block")][TestCase("guard")][TestCase("dodge")]
        public void DefenseReactionConsumesOnePointAndChangesResolution(string mode) {
            var tables=(JObject)roster.DeepClone();
            string gear=mode=="block"?"shield":mode=="guard"?"armor":"boots";
            var defense=tables["items"]["v04.item."+gear]["triggers"][0]["effects"][0];
            defense["chance"]["v"]=1;
            var data=chapter.ToJson();data["units"]["practice.target"]["equipment"]=new JArray(new JObject{["itemId"]="v04.item."+gear});
            // The fixture's dummy receives the item in the same validated merge as the definitions.
            var basePack=new ChapterPack(data);
            var pack=RosterExpansion.Select(basePack,tables,Encounter,"v04.class.warrior");
            var e=new BattleEngine(pack,Encounter,42,new MathSpatialQuery());Ready(e);var foe=e.State.Unit("farmer_a");
            foe.Reaction=1;
            var events=Cast(e,"v04.warrior.multi_attack",foe).Events;
            Assert.AreEqual(1,events.Count(x=>x.Kind=="DefenseReaction" && x.Detail==mode));
            Assert.AreEqual(0,foe.Reaction);
            if(mode=="dodge")Assert.IsTrue(events.Any(x=>x.Kind=="Miss" && x.TargetId==foe.Id));
        }
        [TestCase("body")][TestCase("mental")][TestCase("magic")][TestCase("environment")]
        public void TypedResistanceUsesItsCorrespondingAttribute(string kind) {
            var tables=(JObject)roster.DeepClone();var hero=tables["units"]["v04.class.warrior"];
            var check=(JObject)tables["skills"]["v04.mage.staff_strike"]["steps"].Last.DeepClone();
            check["kind"]=kind;check["target"]="self";var stat="SAVE_"+kind.ToUpperInvariant();
            hero["stats"][stat]=1000;
            string key="v04.common.vigilance";tables["skills"][key]["steps"]=new JArray(check);
            var pack=RosterExpansion.Select(chapter,tables,Encounter,"v04.class.warrior");
            var e=new BattleEngine(pack,Encounter,42,new MathSpatialQuery());Ready(e);
            var events=Cast(e,key,e.State.Unit("protagonist")).Events;
            Assert.That(events.Single(x=>x.Kind=="Save").Detail,Is.EqualTo("pass"));
        }
        [Test]public void EveryPurePassiveCanActivateInItsSpecifiedLoadout() {
            // This fixture measures the original nine sheets' independent rank deltas. T2 also modifies other passives' ranks.
            foreach(var entry in ((JObject)roster["skills"]).Properties().Where(s=>(bool)s.Value["enabled"]==false && ((string)s.Value["source"]["sheet"]).EndsWith("技能表"))) {
                string cls=entry.Name.Split('.')[1],id="v04.class."+cls;var tables=(JObject)roster.DeepClone();var rule=entry.Value["passiveRule"];
                if(rule["equipmentTag"] is JToken tag) {
                    var item=((JObject)tables["items"]).Properties().First(p=>p.Value["tags"].Values<string>().Contains((string)tag));
                    var eq=(JArray)tables["units"][id]["equipment"];
                    foreach(var old in eq.Where(x=>(string)tables["items"][(string)x["itemId"]]["slot"]==(string)item.Value["slot"]).ToArray())old.Remove();
                    eq.AddFirst(new JObject{["itemId"]=item.Name});
                }
                var e=new BattleEngine(RosterExpansion.Select(chapter,tables,Encounter,id),Encounter,42,new MathSpatialQuery());
                var unit=e.State.Unit("protagonist");e.SetPracticeLevel(unit.Id,10);
                if(rule["stance"]!=null)unit.ChoosePassiveStance(entry.Name);
                foreach(int rank in new[]{1,20,10}){
                    e.SetPracticeLevel(unit.Id,rank);
                    Assert.That(unit.ActivePassiveIds,Does.Contain(entry.Name),entry.Name+" @ "+rank);
                    if(rule["initialStatus"] is JToken status)Assert.True(unit.HasStatus((string)status));
                }
                if(rule["stats"] is JObject stats)foreach(var p in stats.Properties()) {
                    double baseValue=unit.Stat(p.Name);
                    unit.SetSkillLevel(entry.Name,1);
                    double expected=Expr.Number(p.Value,UnitState.RankEnv(10))-Expr.Number(p.Value,UnitState.RankEnv(1));
                    Assert.AreEqual(expected,baseValue-unit.Stat(p.Name),.00001,entry.Name+" "+p.Name);
                    unit.SetSkillLevel(entry.Name,10);
                }
            }
        }
        [Test]public void HealRankFormulaAndDashOrder() {
            foreach(int rank in new[]{1,10,20}) {
                var e=Battle("cleric",rank);var ally=e.State.Unit("warden");ally.Damage=ally.MaxHP-1;
                var events=Cast(e,"v04.cleric.heal",ally).Events;
                double effective=e.State.Unit("protagonist").EffectiveLevel((JObject)roster["skills"]["v04.cleric.heal"]);
                Assert.AreEqual(rank+rank*.5+(rank>=10?5:0),effective,"radiant presence");
                int amount=(int)(ally.MaxHP*(.15+.005*effective)+(effective>=10?2*effective:0));
                Assert.AreEqual(amount,events.Single(x=>x.Kind=="Resource" && x.Detail=="hp").Amount);
            }
            var warrior=Battle("warrior");var batch=Cast(warrior,"v04.warrior.charge",warrior.State.Unit("farmer_a")).Events.ToList();
            int movement=batch.FindIndex(x=>x.Kind=="Move"),attack=batch.FindIndex(x=>x.Kind=="Hit" || x.Kind=="Crit" || x.Kind=="Miss");
            Assert.GreaterOrEqual(movement,0);Assert.Greater(attack,movement);
        }
        [Test]public void EachMissileHitsAndMultiattackRollsTwice() {
            var e=Battle("mage");var missiles=Cast(e,"v04.mage.arcane_missiles",e.State.Unit("farmer_a")).Events;
            Assert.Greater(missiles.Count(x=>x.Kind=="Hit" || x.Kind=="Crit"),1);Assert.IsFalse(missiles.Any(x=>x.Kind=="Miss"));
            e=Battle("warrior");var events=Cast(e,"v04.warrior.multi_attack",e.State.Unit("farmer_a")).Events;
            Assert.AreEqual(2,events.Count(x=>x.Kind=="Hit" || x.Kind=="Crit" || x.Kind=="Miss"));
            Assert.AreEqual("v04.item.sword",events.First(x=>x.Kind=="ItemUsed").Detail);
            var hero=e.State.Unit("protagonist");double hit=hero.Stat("MELEE_ACCURACY");
            e.SetPracticeLevel(hero.Id,10);Assert.Greater(hero.Stat("MELEE_ACCURACY"),hit);
            Assert.Greater(hero.EffectiveLevel((JObject)roster["skills"]["v04.warrior.multi_attack"]),10);
        }
    }
}

