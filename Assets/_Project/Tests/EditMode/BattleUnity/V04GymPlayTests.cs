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
        static IEnumerator Ready(BattleDirector d) {
            float deadline=Time.realtimeSinceStartup+20;
            while(d.Mode!=BattleMode.WaitingPlayerInput || d.Engine.ActiveUnitId!="protagonist") {
                Assert.Less(Time.realtimeSinceStartup,deadline,d.Mode.ToString());yield return null;
            }
            yield return null;
        }
    }
}

