using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sin.BattleCore;
using Sin.BattleVfx;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Sin.BattleUnity.Tests
{
    public sealed class HarvestCreekPlayTests
    {
        [UnityTearDown] public IEnumerator LeavePlay() { if (Application.isPlaying) yield return new ExitPlayMode(); }

        [UnityTest, Timeout(240000)]
        public IEnumerator PlayRealSceneThroughVictoryAndRestoreExplorer()
        {
            yield return new EnterPlayMode();
            yield return RunMatch();
        }

        static IEnumerator PlaySurfaceReactions(BattleDirector director)
        {
            var engine = director.Engine;
            var seen = new HashSet<string>();
            director.GetComponent<BattleEventSequencer>().Presented += e => { if (e.Kind == "Reaction") seen.Add(e.Detail); };
            float deadline = Time.realtimeSinceStartup + 90;
            while (!(seen.Contains("ignite") && seen.Contains("explode") && seen.Contains("steam"))) {
                yield return null;
                Assert.That(director.Engine,Is.SameAs(engine));
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"火球回放："+string.Join(",",seen));
                if (director.Mode != BattleMode.WaitingPlayerInput) continue;
                yield return null;
                var u = engine.State.Unit(engine.ActiveUnitId); var nodes = engine.State.Surfaces.Nodes;
                Assert.That(engine.State.Round,Is.LessThanOrEqualTo(9),"场景地表："+string.Join(",",nodes.Select(n=>n.Kind))+"，已演出："+string.Join(",",seen));
                IBattleCommand choice = null;
                foreach (var n in nodes.OrderBy(n=>Vec3.DistanceXZ(u.Position,n.Shape.A))) {
                    string spell = !seen.Contains("ignite") && n.Kind == Sin.BattleCore.SurfaceKind.DryWheat ? "skill.fireball" :
                        !seen.Contains("explode") && n.Kind == Sin.BattleCore.SurfaceKind.PurpleOoze ? "skill.fireball" :
                        seen.Contains("explode") && !seen.Contains("steam") && n.Kind == Sin.BattleCore.SurfaceKind.Water && n.SuppressedTurns == 0 ? "skill.fireball" : null;
                    if (spell == null) continue;
                    // Aim at the near edge, as with a ground click: the blast, not its centre, must touch the row.
                    var ground = Vector3.MoveTowards(UnitySpatialQuery.World(n.Shape.A),UnitySpatialQuery.World(u.Position),2.5f);
                    var terrain = Terrain.activeTerrain; ground.y = terrain.SampleHeight(ground) + terrain.GetPosition().y;
                    var cast = new CastSkillCommand(u.Id,spell,UnitySpatialQuery.Core(ground),engine.Window);
                    var preview = engine.PreviewCommand(cast);
                    if (preview.Legal && preview.Reactions.Any(tag=>!seen.Contains(tag))) { choice = cast; break; }
                }
                if (choice == null) {
                    var goal = u.Id == "protagonist" && !seen.Contains("ignite") ? nodes.First(n=>n.Id=="wheat.edge").Shape.A :
                        seen.Contains("explode") && !seen.Contains("steam") ? nodes.Where(n=>n.IsStatic && n.Kind == Sin.BattleCore.SurfaceKind.Water).OrderBy(n=>Vec3.DistanceXZ(u.Position,n.Shape.A)).First().Shape.A : engine.State.Unit("spitter").Position;
                    var route = director.Spatial.CalculateMovePath(u.Position,goal);
                    if (route.Complete && route.Meters > 3) foreach (var s in route.Samples().Where(s=>s.Meters <= u.MoveMeters && Vec3.DistanceXZ(s.Position,goal)>2).Reverse()) {
                        if (!director.Spatial.TrySnap(UnitySpatialQuery.World(s.Position),1,out var point)) continue;
                        var move = new MoveCommand(u.Id,UnitySpatialQuery.Core(point),engine.Window);
                        var plan = engine.PreviewCommand(move);
                        if (plan.Legal && plan.MoveCost > .5) { choice = move; break; }
                    }
                }
                director.Submit(choice ?? new EndTurnCommand(u.Id,engine.Window));
            }
            while (director.Mode == BattleMode.PlayingEventBatch) { yield return null; Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline)); }
            Debug.Log("麦田火球回放：实际演出 "+string.Join(", ",seen));
        }

        static IEnumerator RunMatch()
        {
            var load = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Birchfold_Main.unity",new LoadSceneParameters(LoadSceneMode.Single));
            while (!load.isDone) yield return null;
            var deadlineForMount = Time.realtimeSinceStartup + 12;
            BattleDirector director;
            while (!(director = Object.FindFirstObjectByType<BattleDirector>()) || !director.GetComponent<BattleCombatInput>()) {
                if (Time.realtimeSinceStartup >= deadlineForMount) {
                    var assembly = System.Type.GetType("Birchfold.BirchfoldExplorationSession, Assembly-CSharp",true).Assembly;
                    string Status(string name) => string.Join(",", Object.FindObjectsByType(assembly.GetType("Birchfold."+name), FindObjectsInactive.Include, FindObjectsSortMode.None).Cast<Behaviour>().Select(b=>$"{b.name}:{b.isActiveAndEnabled}@{b.gameObject.scene.name}"));
                    Assert.Fail($"探索桥未挂载；play={Application.isPlaying}, paused={UnityEditor.EditorApplication.isPaused}, frames={Time.frameCount}, session={Status("BirchfoldExplorationSession")}, bridge={Status("ChapterOneBattleBridge")}, player={Status("PlayerExplorationController")}, director={director}");
                }
                yield return null;
            }
            var doc = Object.FindFirstObjectByType<UIDocument>(); Assert.That(doc,Is.Not.Null);
            var panel = doc.rootVisualElement;
            var journal = panel.Q("investigationHud"); var hud = doc.GetComponent("InvestigationHUD");
            var runtime = hud.GetType().Assembly;
            var clues = Object.FindObjectsByType(runtime.GetType("Birchfold.InteractableClue"), FindObjectsSortMode.InstanceID).Cast<Component>().ToArray();
            Assert.That(clues.Length,Is.EqualTo(5));
            void Inspect(Component clue) {
                hud.GetType().GetMethod("Show").Invoke(hud,new object[]{clue});
                hud.GetType().GetMethod("Close",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(hud,null);
            }
            Inspect(clues[0]); var progress = panel.Q<Label>("progressSeal").text;
            Assert.That(progress,Does.Contain("1 / 5"));
            Assert.That(director.JumpToEncounter(),Is.True,"实际烘焙面上不能部署 2v3");
            Assert.That(director.Mode,Is.EqualTo(BattleMode.Deploying));
            Assert.That(journal.style.display.value, Is.EqualTo(DisplayStyle.None),"布阵首帧即隐藏调查树");
            Assert.That((bool)hud.GetType().GetMethod("BlocksWorldInput").Invoke(hud,new object[]{Vector2.zero}),Is.False,"隐藏调查树不拦截战斗输入");
            Assert.That(panel.Q("battleHudHost").style.display.value,Is.EqualTo(DisplayStyle.Flex));
            var engine = director.Engine; Assert.That(engine.State.Units.Count,Is.EqualTo(5));
            HarvestCreekGeometry.AssertSite(director);
            var hero = director.View("protagonist"); var agent = hero.GetComponent<NavMeshAgent>();
            var explorer = (Behaviour)hero.GetComponent("PlayerExplorationController");
            bool Locked() => (bool)explorer.GetType().GetProperty("IsCombatInputLocked").GetValue(explorer);
            Assert.That(explorer.isActiveAndEnabled && Locked(), Is.True);
            Debug.Log("麦田实测落点：" + string.Join("；",engine.State.Units.Select(u=>$"{u.Id}={UnitySpatialQuery.World(u.Position):F2}")));
            var sent = new HashSet<string>(); var effects = new HashSet<string>();
            director.GetComponent<BattleEventSequencer>().Presented += e => { if (e.Kind == "SkillCast" || e.Kind == "Reaction") effects.Add(e.Detail); };
            bool sawHold = false; long lastWindow = -1;
            float deadline = Time.realtimeSinceStartup + 160;
            while (director.Mode != BattleMode.Exploring) {
                yield return null;
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline),$"{director.Mode} / round {engine.State.Round} / {engine.ActiveUnitId}");
                sawHold |= HitstopController.IsHolding;
                if (director.Mode != BattleMode.WaitingPlayerInput) continue;
                yield return null; // The window-opening click/key must never carry into a new command.
                Assert.That(engine.Window,Is.GreaterThan(lastWindow)); lastWindow = engine.Window;
                var actor = engine.State.Unit(engine.ActiveUnitId);
                var foes = engine.State.Units.Where(u => u.Alive && !u.Dying && u.FactionId != actor.FactionId)
                    .OrderBy(u => Vec3.DistanceXZ(u.Position,actor.Position)).ToArray();
                if (engine.State.Round > 12) Assert.Fail("回放未能接敌："+string.Join("；",engine.State.Units.Select(u=>$"{u.Id}={UnitySpatialQuery.World(u.Position):F2} HP{u.HP} MP{u.MP} nav={director.Spatial.CalculateMovePath(actor.Position,u.Position).Complete} los={director.Spatial.CheckLineOfSight(actor.Position,u.Position,TrajectoryType.Linear)}")));
                IBattleCommand command = null;
                foreach (var id in new[]{"skill.water_dragon","skill.chain_lightning","skill.fireball","skill.strike"}) {
                    foreach (var foe in foes) {
                        var cast = new CastSkillCommand(actor.Id,id,foe.Position,engine.Window,foe.Id);
                        if (engine.PreviewCommand(cast).Legal) { command = cast; sent.Add(actor.Id); break; }
                    }
                    if (command != null) break;
                }
                if (command == null && actor.MoveMeters > 1 && foes.Length > 0) {
                    var route = director.Spatial.CalculateMovePath(actor.Position,foes[0].Position);
                    if (route.Complete) foreach (var sample in route.Samples().Where(s => s.Meters <= actor.MoveMeters && Vec3.DistanceXZ(s.Position,foes[0].Position)>1).Reverse()) {
                        if (!director.Spatial.TrySnap(UnitySpatialQuery.World(sample.Position),1f,out var click)) continue;
                        var move = new MoveCommand(actor.Id,UnitySpatialQuery.Core(click),engine.Window);
                        var preview = engine.PreviewCommand(move);
                        if (preview.Legal && preview.MoveCost > .15) { command = move; break; }
                    }
                }
                director.Submit(command ?? new EndTurnCommand(actor.Id,engine.Window));
                Assert.That(director.Mode,Is.EqualTo(BattleMode.PlayingEventBatch));
                long sealedWindow = engine.Window; director.Submit(new EndTurnCommand(actor.Id,sealedWindow));
                Assert.That(engine.Window,Is.EqualTo(sealedWindow));
            }
            yield return null;
            Assert.That(director.LastOutcome, Is.EqualTo("Player"));
            Assert.That(sent,Is.EquivalentTo(new[]{"protagonist","warden"})); Assert.That(sawHold,Is.True);
            Assert.That(Object.FindObjectsByType<BattleUnitView>(FindObjectsSortMode.None),Is.Empty);
            Assert.That(Object.FindObjectsByType<SurfaceStamp>(FindObjectsSortMode.None),Is.Empty);
            Assert.That(explorer.isActiveAndEnabled && !Locked() && agent.isOnNavMesh,Is.True);
            Assert.That(Vector3.Distance(hero.position,agent.nextPosition),Is.LessThan(.05f));
            Assert.That(Vector3.Distance(hero.position,UnitySpatialQuery.World(engine.State.Unit("protagonist").Position)),Is.LessThan(.35f));
            Assert.That(panel.Q("investigationHud"),Is.SameAs(journal)); Assert.That(panel.Q<Label>("progressSeal").text,Is.EqualTo(progress));
            Assert.That(journal.resolvedStyle.display,Is.EqualTo(DisplayStyle.Flex),"退战后同一个调查 HUD 必须重新可见");
            Assert.That(Time.timeScale,Is.EqualTo(1f));
            Debug.Log($"麦田实机回放：{engine.State.Round} 回合，双方五单位，{director.LastOutcome}；退战主角 {hero.position:F2}，AgentType {agent.agentTypeID}；演出 {string.Join(", ",effects)}");
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            void Route(Vector3 a, Vector3 b) {
                var path = new NavMeshPath();
                Assert.That(NavMesh.CalculatePath(a,b,filter,path) && path.status == NavMeshPathStatus.PathComplete, Is.True,$"退战后路线断开：{a} → {b}");
            }
            foreach (var clue in clues) { Route(hero.position,(Vector3)clue.GetType().GetProperty("ApproachPoint").GetValue(clue)); Inspect(clue); }
            Assert.That(panel.Q<Label>("progressSeal").text,Does.Contain("5 / 5"));
            var doors = Object.FindObjectsByType(runtime.GetType("Birchfold.DoorInteractable"),FindObjectsSortMode.None);
            Assert.That(doors.Length,Is.EqualTo(2));
            foreach (var door in doors) {
                var type = door.GetType(); var outside = ((Transform)type.GetField("outsideApproach").GetValue(door)).position;
                var inside = ((Transform)type.GetField("insideApproach").GetValue(door)).position;
                Route(hero.position,outside);
                type.GetMethod("Toggle",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(door,new object[]{explorer});
                float until = Time.realtimeSinceStartup + 3;
                while (!(bool)type.GetProperty("IsOpen").GetValue(door)) { Assert.That(Time.realtimeSinceStartup,Is.LessThan(until)); yield return null; }
                yield return null; yield return null;
                Route(outside,inside); Route(inside,outside);
            }
            Assert.That(director.JumpToEncounter(),Is.True,"退战后 F9 应能重新展开五个单位");
            yield return PlaySurfaceReactions(director);
            director.gameObject.SetActive(false); Assert.That(Locked(),Is.False,"中途卸载遭遇必须解锁");
            Assert.That(journal.style.display.value,Is.EqualTo(DisplayStyle.Flex),"中断演出也必须恢复调查树");
        }
    }
}
