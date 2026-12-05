using System.Collections;
using System.Linq;
using NUnit.Framework;
using Sin.BattleCore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Sin.BattleUnity.Tests
{
    public sealed class V04GymPlayTests
    {
        [UnityTearDown]public IEnumerator LeavePlay(){if(Application.isPlaying)yield return new ExitPlayMode();}
        [UnityTest,Timeout(240000)]public IEnumerator FourRosterClassesCastAndReturnControl() {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/CombatData/Scenes/BattleGym.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var gym=Object.FindFirstObjectByType<BattleGym>();yield return null;
            foreach(var t in gym.GetComponentsInChildren<Transform>(true))Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            Assert.IsNotNull(gym.v04Roster);
            foreach(var pair in new[]{("warrior","whirlwind"),("warrior","charge"),("cleric","heal"),("marksman","magazine_shot"),("mage","ice_wall"),("mage","arcane_inscription")}) {
                gym.Restart("v04.class."+pair.Item1);var d=gym.director;yield return Ready(d);
                var controls=d.GetComponent<BattleCombatInput>();
                Assert.Greater(controls.PageCount,1);gym.SetPage(1);Assert.AreEqual(1,controls.Page);gym.SetPage(0);
                foreach(int rank in new[]{1,20,10}){gym.SetLevel(rank);Assert.AreEqual(rank,d.Engine.State.Unit("protagonist").SkillLevel("v04.common.scroll"));}
                string key="v04."+pair.Item1+"."+pair.Item2;
                var foe=d.Engine.State.Unit(pair.Item2=="arcane_inscription"?"protagonist":pair.Item1=="cleric"?"warden":"farmer_a");
                var cmd=new CastSkillCommand("protagonist",key,foe.Position,d.Engine.Window,foe.Id);
                Assert.IsTrue(d.Engine.PreviewCommand(cmd).Legal,key);bool seen=false;
                void Presented(BattleEvent e){if(e.Kind=="SkillCast" && e.Detail==key)seen=true;}
                var sequence=d.GetComponent<BattleEventSequencer>();sequence.Presented+=Presented;
                d.Submit(cmd);yield return Ready(d);sequence.Presented-=Presented;
                Assert.IsTrue(seen,key);gym.Refill();
                if(pair.Item2=="arcane_inscription"){
                    Assert.IsNotEmpty(d.Engine.State.Surfaces.Zones);
                    Assert.Greater(d.GetComponentsInChildren<TextMesh>().Count(m=>m.gameObject.name=="Countdown"),0);
                    Assert.IsNotNull(gym.document.rootVisualElement.Q("gymToolbar"));
                    yield return BattleGymPlayTests.Capture(gym,"02_BattleGym_V04_M1.png");
                }
            }
        }
        [UnityTest,Timeout(240000)]public IEnumerator FourM2ClassesPlayAndReturnControl() {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/CombatData/Scenes/BattleGym.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var gym=Object.FindFirstObjectByType<BattleGym>();yield return null;
            foreach(var pair in new[]{("paladin","sacred_slash","target_cluster","MeleeSlash"),("rogue","stealth","protagonist","SelfAllyAura"),("scholar","broad_scroll","farmer_a","ProjectileBeamSky"),("hunter","thorn_field","farmer_a","GroundZoneDecal")}) {
                gym.Restart("v04.class."+pair.Item1);var d=gym.director;yield return Ready(d);
                var bar=gym.document.rootVisualElement.Q("gymToolbar");
                foreach(string cls in new[]{"warrior","mage","cleric","marksman","paladin","rogue","hunter","scholar"})
                    Assert.AreEqual(DisplayStyle.Flex,bar.Q<Button>("v04.class."+cls).resolvedStyle.display);
                foreach(var sl in new[]{20,1,10}) {gym.SetLevel(sl);Assert.AreEqual(sl,d.Engine.State.Unit("protagonist").SkillLevel("v04.common.scroll"));}
                var input=d.GetComponent<BattleCombatInput>();Assert.Greater(input.PageCount,1);
                gym.SetPage(1);Assert.AreEqual(1,input.Page);gym.SetPage(0);gym.Refill();
                string key="v04."+pair.Item1+"."+pair.Item2;
                var tables=Newtonsoft.Json.Linq.JObject.Parse(gym.v04Roster.text);
                var actives=tables["units"]["v04.class."+pair.Item1]["skills"].Select(v=>(string)v).Where(id=>(bool)tables["skills"][id]["enabled"]).ToList();
                int index=actives.IndexOf(key);Assert.GreaterOrEqual(index,0);gym.SetPage(index/6);
                var target=d.Engine.State.Unit(pair.Item3);
                var cmd=new CastSkillCommand("protagonist",key,target.Position,d.Engine.Window,target.Id);
                Assert.True(d.Engine.PreviewCommand(cmd).Legal);
                d.Submit(cmd);float deadline=Time.realtimeSinceStartup+12;
                while(!d.transform.Find("Skill presentations/"+pair.Item4)) {
                    Assert.Less(Time.realtimeSinceStartup,deadline,pair.Item2);yield return null;
                }
                if(pair.Item1=="hunter")yield return BattleGymPlayTests.Capture(gym,"03_BattleGym_V04_M2.png");
                yield return Ready(d);
                if(pair.Item1=="rogue")Assert.IsTrue(d.GetComponentsInChildren<TextMesh>().Any(m=>m.gameObject.name=="Concealment"));
            }
        }

        [UnityTest,Timeout(240000)]public IEnumerator SixT2ClassesPresentAndReturnControl() {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/CombatData/Scenes/BattleGym.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var gym=Object.FindFirstObjectByType<BattleGym>();yield return null;
            Assert.IsNotNull(gym);
            CollectionAssert.IsSubsetOf(new[]{"warrior","mage","cleric","marksman","paladin","rogue","hunter","scholar",
                "shaman","astrologer","blademaster","guardian","necromancer","berserker"}.Select(key=>"v04.class."+key),gym.rosterClasses);
            foreach(var root in gym.gameObject.scene.GetRootGameObjects())
                foreach(var node in root.GetComponentsInChildren<Transform>(true))
                    Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject));
            var bar=gym.document.rootVisualElement.Q("gymToolbar");
            foreach(var entry in new[]{("shaman","elemental_totem","protagonist"),("astrologer","star_missiles","farmer_a"),
                ("blademaster","center_mind","protagonist"),("guardian","knight_guard","warden"),
                ("berserker","rage","protagonist"),("necromancer","raise_dead_hand","protagonist")}) {
                gym.Restart("v04.class."+entry.Item1);var d=gym.director;yield return Ready(d);
                Assert.AreEqual(6,bar.Query<Button>().ToList().Count(b=>b.name?.StartsWith("v04.class.")==true && b.resolvedStyle.display==DisplayStyle.Flex));
                Assert.IsFalse(bar.Q<Button>("group2").enabledSelf);
                gym.SetLevel(20);var input=d.GetComponent<BattleCombatInput>();
                Assert.Greater(input.PageCount,1);gym.SetPage(1);Assert.AreEqual(1,input.Page);gym.SetPage(0);gym.Refill();
                var target=d.Engine.State.Unit(entry.Item3);string id="v04."+entry.Item1+"."+entry.Item2;
                var seq=d.GetComponent<BattleEventSequencer>();bool seen=false;
                void Event(BattleEvent ev){if(ev.Kind=="SkillCast" && ev.Detail==id)seen=true;}
                seq.Presented+=Event;
                var cmd=new CastSkillCommand("protagonist",id,target.Position,d.Engine.Window,target.Id);
                Assert.True(d.Engine.PreviewCommand(cmd).Legal,id);d.Submit(cmd);yield return Ready(d);
                seq.Presented-=Event;Assert.True(seen,id);
                if(entry.Item1!="necromancer")continue;
                var hands=d.Engine.State.Units.Where(u=>u.HasTag("hand") && u.Alive).ToArray();
                Assert.AreEqual(5,hands.Length);
                foreach(var hand in hands)Assert.IsTrue(d.View(hand.Id));
                gym.Refill();var sacrifice=new CastSkillCommand("protagonist","v04.necromancer.death_burst",hands[0].Position,d.Engine.Window,hands[0].Id);
                Assert.True(d.Engine.PreviewCommand(sacrifice).Legal);d.Submit(sacrifice);
                float deadline=Time.realtimeSinceStartup+15;
                while(!d.transform.Find("Skill presentations/GroundZoneDecal")){Assert.Less(Time.realtimeSinceStartup,deadline);yield return null;}
                yield return BattleGymPlayTests.Capture(gym,"04_BattleGym_V04_M3.png");
                yield return Ready(d);Assert.IsNull(d.View(hands[0].Id));
            }
        }

        [UnityTest,Timeout(240000)]
        public IEnumerator FinalSixClassesPlayAtTwentyAndReturnControl()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/CombatData/Scenes/BattleGym.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var gym=Object.FindFirstObjectByType<BattleGym>();yield return null;
            Assert.AreEqual(20,gym.rosterClasses.Length);
            foreach(var item in new[]{("assassin","assassin_stealth","protagonist","SelfAllyAura"),("druid","natural_growth","target_cluster","GroundZoneDecal"),
                ("onimusha","oni_mask","protagonist","SelfAllyAura"),("benediction","abundant_life","warden","SelfAllyAura"),
                ("spellknight","arcane_javelin","target_cluster","ProjectileBeamSky"),("bard","hope_suite","protagonist","SelfAllyAura")}){
                gym.Restart("v04.class."+item.Item1);var director=gym.director;yield return Ready(director);
                gym.SetLevel(20);var input=director.GetComponent<BattleCombatInput>();
                Assert.Greater(input.PageCount,1);gym.SetPage(1);Assert.AreEqual(1,input.Page);gym.SetPage(0);gym.Refill();
                var bar=gym.document.rootVisualElement.Q("gymToolbar");
                Assert.False(bar.Q<Button>("group3").enabledSelf);
                Assert.AreEqual(6,bar.Query<Button>().ToList().Count(b=>b.name?.StartsWith("v04.class.")==true && b.resolvedStyle.display==DisplayStyle.Flex));
                var target=director.Engine.State.Unit(item.Item3);string skill="v04."+item.Item1+"."+item.Item2;
                var cmd=new CastSkillCommand("protagonist",skill,target.Position,director.Engine.Window,target.Id);
                Assert.True(director.Engine.PreviewCommand(cmd).Legal,skill);director.Submit(cmd);
                float deadline=Time.realtimeSinceStartup+15;
                while(!director.transform.Find("Skill presentations/"+item.Item4)){Assert.Less(Time.realtimeSinceStartup,deadline,skill);yield return null;}
                if(item.Item1=="bard")yield return BattleGymPlayTests.Capture(gym,"05_BattleGym_V04_M4.png");
                yield return Ready(director);
                if(item.Item1=="onimusha" || item.Item1=="bard")Assert.IsNotNull(director.View("protagonist").transform.Find("Form "+(item.Item1=="bard"?"aura":"oni")));
            }
        }


        static IEnumerator Ready(BattleDirector d) {
            float deadline=Time.realtimeSinceStartup+20;
            while(d.Mode!=BattleMode.WaitingPlayerInput || d.Engine.ActiveUnitId!="protagonist") {
                Assert.Less(Time.realtimeSinceStartup,deadline,d.Mode.ToString());yield return null;
            }
            yield return null;
        }
    }
}

