using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Sin.BattleCore;
using Sin.BattleVfx;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;
using static Sin.BattleUnity.UnitySpatialQuery;

namespace Sin.BattleUnity
{
    public enum BattleMode { Exploring, Deploying, WaitingPlayerInput, PlayingEventBatch, ExitingCombat }

    [DefaultExecutionOrder(-40), RequireComponent(typeof(BattleVfxPlayer))]
    public sealed class BattleDirector : MonoBehaviour
    {
        public VisualTreeAsset hudLayout;
        public Material actorMaterial, spiritMaterial;
        public BattleMode Mode { get; private set; }
        public BattleEngine Engine { get; private set; }
        public UnitySpatialQuery Spatial { get; private set; }
        public BattleVfxPlayer Vfx { get; private set; }
        public string LastOutcome { get; private set; }
        readonly Dictionary<string,BattleUnitView> actors = new();
        readonly Dictionary<(string unit,string template,string status),double> dungeonCounters=new();
        HarvestCreek field;
        NavMeshAgent agent;
        Camera cam;
        Action<bool> lockExploration;
        Action<Vector3,bool> focus;
        string lastActor;
        Func<bool> journalOpen;
        BattleCombatInput controls;
        BattleEventSequencer sequence;
        bool busy, resolved, locked, practice;
        public string StartingClassId { get; private set; } = StartingOrigins.Default;
        public bool SelectStartingClass(string id)
        {
            if (Engine != null || !StartingOrigins.Ids.Contains(id)) return false;
            StartingClassId=id;
            return true;
        }
        int readyFrame;
        float retryAt;
        Vector3 start;

        public void Bind(NavMeshAgent player, Terrain terrain, IEnumerable<Collider> roofs, UIDocument panel, Camera camera,
            Action<bool> setLock, Action<Vector3,bool> autoFocus, Func<Vector2,bool> investigationBlocks, Func<bool> journal)
        {
            agent = player; cam = camera; lockExploration = setLock; focus = autoFocus; journalOpen = journal;
            InitializeViews(roofs,panel,camera,investigationBlocks);
            field = new HarvestCreek(terrain, Spatial, agent.transform.position);
            SpawnSentries(); controls.Refresh();
        }

        internal void BindPractice(NavMeshAgent navigation, UIDocument panel, Camera camera, Func<Vector2,bool> toolbar)
        {
            practice=true; agent=navigation; cam=camera;
            InitializeViews(Array.Empty<Collider>(),panel,camera,toolbar);
        }

        void InitializeViews(IEnumerable<Collider> roofs, UIDocument panel, Camera camera, Func<Vector2,bool> investigationBlocks)
        {
            Vfx = GetComponent<BattleVfxPlayer>(); Vfx.groundMask = LayerMask.GetMask("Terrain", "WalkableFloor");
            Spatial = new UnitySpatialQuery(agent, roofs);
            sequence = gameObject.AddComponent<BattleEventSequencer>();
            controls = gameObject.AddComponent<BattleCombatInput>(); controls.Bind(this,panel,hudLayout,cam,investigationBlocks);
        }

        internal void StartPractice(ChapterPack pack, string classId)
        {
            StopAllCoroutines(); busy=false;
            ResetEncounter();
            StartingClassId=classId;
            Engine=new BattleEngine(pack,BattleGym.EncounterId,0xC1EECu,Spatial);
            Engine.RestoreDungeonCounters(dungeonCounters);
            lastActor=null; LastOutcome=null;
            foreach(var u in Engine.State.Units)
                actors.Add(u.Id,BattleUnitView.Spawn(u.Id,transform,World(u.Position),u.Id=="warden"?spiritMaterial:actorMaterial));
            Run(Deploy());
        }
        internal void EnsureSummonView(string id) {
            if(actors.ContainsKey(id))return;
            var u=Engine.State.Unit(id);
            var v=BattleUnitView.Spawn(id,transform,World(u.Position),spiritMaterial,u.HasTag("obstacle"),u,actors.Values.Count(view=>view && (view.transform.position-World(u.Position)).sqrMagnitude<.25f));actors.Add(id,v);v.Bind(u,cam);
        }
        internal void RemoveSummonView(string id) {
            if(actors.TryGetValue(id,out var view) && Engine.State.Unit(id).OwnerUnitId!=null) {
                actors.Remove(id);if(view){view.gameObject.SetActive(false);Destroy(view.gameObject);}
            }
        }
        void SpawnSentries()
        {
            foreach (var e in field.Enemies) actors.Add(e.Key, BattleUnitView.Spawn(e.Key,transform,e.Value,actorMaterial));
        }
        public Transform View(string unitId) => unitId != null && actors.TryGetValue(unitId,out var view) && view ? view.transform : null;
        public void Focus(Vector3 p, bool punch) => focus?.Invoke(p,punch);

        public bool JumpToEncounter()
        {
            if (field == null || Mode != BattleMode.Exploring || journalOpen() || !agent.Warp(field.Entry)) return false;
            agent.transform.position = agent.nextPosition; Physics.SyncTransforms();
            if (resolved) { SpawnSentries(); resolved = false; }
            retryAt = 0; return TryBegin();
        }
        void Update()
        {
            if ((!practice && field == null) || busy || (practice && Engine==null)) return;
            if (Mode == BattleMode.Exploring)
            {
                if (practice || journalOpen()) return;
                if (Input.GetKeyDown(KeyCode.F9)) { JumpToEncounter(); return; }
                if (resolved || Time.unscaledTime < retryAt) return;
                var p = Core(agent.transform.position);
                if (field.Enemies.Values.Any(v => Vec3.DistanceXZ(p,Core(v)) <= 9 && Spatial.CheckLineOfSight(p,Core(v),TrajectoryType.Linear))) TryBegin();
            }
            else if (Mode == BattleMode.PlayingEventBatch)
            {
                if (Engine.State.Winner != null) { Run(Exit()); return; }
                if (Engine.AwaitingCommand) {
                    Change(BattleMode.WaitingPlayerInput); readyFrame = Time.frameCount; return;
                }
                Run(Advance());
            }
        }
        bool TryBegin()
        {
            retryAt = Time.unscaledTime + 1;
            if (!agent.isOnNavMesh || !Spatial.TrySnap(agent.transform.position,.6f,out start)) return false;
            var battle = field.Start(start,StartingClassId); if (battle == null) return false;
            battle.RestoreDungeonCounters(dungeonCounters);
            Engine = battle; lastActor = null; LastOutcome = null; locked = true; lockExploration(true);
            Run(Deploy()); return true;
        }
        IEnumerator Deploy()
        {
            sequence.Bind(this);
            var spirit = Engine.State.Unit("warden");
            if (!practice) {
                actors.Add("protagonist", BattleUnitView.AttachHero(agent.transform,actorMaterial));
                actors.Add(spirit.Id,BattleUnitView.Spawn(spirit.Id,transform,World(spirit.Position),spiritMaterial));
            }
            foreach (var u in Engine.State.Units) { actors[u.Id].transform.position = World(u.Position); actors[u.Id].Bind(u,cam); }
            Change(BattleMode.Deploying); sequence.SyncSurfaces(); actors[spirit.Id].Deploy(true);
            yield return new WaitForSecondsRealtime(.4f);
            Change(BattleMode.PlayingEventBatch);
        }
        public void Submit(IBattleCommand command)
        {
            if (Mode != BattleMode.WaitingPlayerInput || busy || Time.frameCount == readyFrame) return;
            Run(Commit(command));
        }
        IEnumerator Commit(IBattleCommand command)
        {
            Change(BattleMode.PlayingEventBatch);
            var result = Engine.Submit(command);
            if (!result.Accepted) { Change(BattleMode.WaitingPlayerInput); yield break; }
            yield return Play(result);
        }
        IEnumerator Advance()
        {
            var step = Engine.Advance();
            // An AI turn may commit AND close inside Advance, before the view ever sees ActiveUnitId.
            string actor = Engine.ActiveUnitId ?? step.Events.FirstOrDefault(e => e.Kind == "WindowClosed")?.SourceId;
            if (actor != null && actor != lastActor)
            {
                lastActor = actor;
                var view = View(actor);
                if (view) Focus(view.position,false);
            }
            yield return Play(step);
        }
        IEnumerator Play(StepResult result)
        {
            yield return sequence.Play(result);
            foreach (var view in actors.Values) view.SyncHealth();
            controls.Refresh();
        }
        IEnumerator Exit()
        {
            Engine.SaveDungeonCounters(dungeonCounters);
            LastOutcome = Engine.State.Winner; Change(BattleMode.ExitingCombat); actors["warden"].Deploy(false);
            yield return new WaitForSecondsRealtime(.4f);
            ResetEncounter(); Debug.Log("桦坡村战斗结束：" + LastOutcome, this);
        }
        void Change(BattleMode mode) { Mode = mode; controls.Refresh(); }
        void Run(IEnumerator action) { busy = true; StartCoroutine(Guard(action)); }

        // Nested VFX routines also unwind on a presentation error; never strand exploration behind an input lock.
        IEnumerator Guard(IEnumerator action)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(action);
            try {
                while (stack.Count > 0) {
                    var it = stack.Peek(); object next;
                    try {
                        if (!it.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                        next = it.Current;
                    } catch (Exception ex) { Debug.LogException(ex,this); ResetEncounter(); yield break; }
                    if (next is IEnumerator child && !(next is CustomYieldInstruction)) stack.Push(child); else yield return next;
                }
            } finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); busy = false; }
        }
        void ResetEncounter()
        {
            if (locked && agent && agent.isActiveAndEnabled) {
                Vector3 feet = agent.transform.position;
                bool warped = Spatial.TrySnap(feet, 1f, out var p) && agent.Warp(p);
                if (!warped) { Debug.LogWarning("战斗末点失去导航面，恢复进战点。",this); warped = agent.Warp(start); }
                if (warped) { agent.transform.position = agent.nextPosition; Physics.SyncTransforms(); }
            }
            foreach (var kv in actors) if (kv.Value) { if (!practice && kv.Key == "protagonist") kv.Value.ReleaseHero(); else Destroy(kv.Value.gameObject); }
            actors.Clear(); sequence?.Clear(); Engine = null; Mode = BattleMode.Exploring; resolved = true;
            if (locked) { locked = false; lockExploration(false); }
            if (controls) controls.Refresh();
        }
        void OnDisable() { StopAllCoroutines(); if (locked || actors.Count > 0) ResetEncounter(); }
    }
}
