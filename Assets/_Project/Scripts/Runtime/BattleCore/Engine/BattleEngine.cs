using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class BattleEngine
    {
        readonly ChapterPack pack;
        readonly ISpatialQuery spatial;
        readonly BattleRng rng;
        readonly HashSet<string> skipSlow = new HashSet<string>(StringComparer.Ordinal);
        string[] initiativeOrder = Array.Empty<string>();
        int slowIndex, pendingPreset = -1;
        string pendingTarget;
        // Distinct from process depth: a repeat preset may refund its own action at constant depth.
        internal const int SlowAiWindowBudget = 256;
        long aiStepsLeft;
        readonly Dictionary<string,double> nextInitiative = new Dictionary<string,double>(StringComparer.Ordinal);
        bool movedInFast, phaseOpen, faulted;
        public BattleState State { get; }
        public long Window { get; private set; }
        public string ActiveUnitId { get; private set; }
        public bool AwaitingCommand { get; private set; }

        public BattleEngine(ChapterPack pack, string encounterId, uint seed, ISpatialQuery spatial)
        {
            this.pack = pack ?? throw new ArgumentNullException(nameof(pack));
            this.spatial = spatial ?? throw new ArgumentNullException(nameof(spatial));
            rng = new BattleRng(seed);
            State = new BattleState(pack, encounterId);
            foreach(var unit in State.Units)RefreshCharges(unit,false);
        }

        // A dungeon owns this map. Only explicitly persistent counters on participating heroes cross encounters.
        public void SaveDungeonCounters(IDictionary<(string unit,string template,string status),double> counters)
        {
            foreach(var id in State.CoreUnitIds) {
                var unit=State.Unit(id);
                foreach(var status in unit.Statuses)
                    if((bool?)pack.Statuses[status.Id]["retainInDungeon"]==true)
                        counters[(id,unit.Def.Id,status.Id)]=status.Value("strength");
            }
        }

        public void RestoreDungeonCounters(IReadOnlyDictionary<(string unit,string template,string status),double> counters)
        {
            foreach(var id in State.CoreUnitIds) {
                var unit=State.Unit(id);
                foreach(var status in unit.Statuses)
                    if((bool?)pack.Statuses[status.Id]["retainInDungeon"]==true && counters.TryGetValue((id,unit.Def.Id,status.Id),out double strength))
                        status.Values["strength"]=strength;
            }
        }

        // Calling Advance acknowledges playback of the previous batch; no process stack spans two calls.
        public StepResult Advance()
        {
            if (faulted) throw new InvalidOperationException("Battle faulted.");
            if (AwaitingCommand || State.Winner != null) return new StepResult();
            return Atomic(events => {
                CheckVictory(events);
                if (State.Winner != null) return;
                switch (State.Phase) {
                    case "Start": case "End":
                        ++State.Round; skipSlow.Clear(); slowIndex = 0; initiativeOrder=Array.Empty<string>();
                        Phase("Initiative", events, ()=>RollInitiative(events)); break;
                    case "Initiative": Phase("Effect", events, ()=>RoundTick(true, events)); break;
                    case "Effect": Phase("Sort", events, ()=>{
                        foreach (var u in State.Units.ToArray()) {
                            u.Order = u.Alive && !u.Dying && u.JoinedRound!=State.Round && Array.IndexOf(initiativeOrder, u.Id) >= 0 ? Count(Expr.Number(pack.Formulas["turnOrder"],
                                new JObject { ["initiative"]=u.Initiative, ["threshold"]=pack.Rules["initiativeThreshold"], ["adjust"]=0 })) : 0;
                            events.Add(new BattleEvent("Order", u.Id, amount:u.Order));
                        }
                    }); break;
                    case "Sort": Phase("Recover", events, ()=>{
                        foreach (var id in initiativeOrder) {
                            var u=State.Unit(id);
                            if (u.Alive && !u.Dying && u.JoinedRound!=State.Round) Recover(u);
                        }
                    }); break;
                    case "Recover": Phase("Fast", events); break;
                    case "Fast": case "Slow": ActOrAdvancePhase(events); break;
                    default: throw new InvalidOperationException("Unknown phase: "+State.Phase);
                }
                CheckVictory(events);
            });
        }

        static int Count(double n) => checked((int)Math.Max(0, Math.Truncate(n)));
        string PhaseProcess => "phase."+State.Phase.ToLowerInvariant();
        string TurnProcess => State.Phase=="Fast" ? "fastTurn" : "slowTurn";
        internal bool InSchedulerWindow(string selector) => (phaseOpen && selector=="on:"+PhaseProcess) || (ActiveUnitId!=null && selector=="on:"+TurnProcess);

        void Phase(string phase,List<BattleEvent> events,Action body=null)
        {
            if (phaseOpen) FireTurnPoint("post",PhaseProcess,null,events);
            State.Phase=phase;
            events.Add(new BattleEvent("Phase",amount:State.Round,detail:phase));
            phaseOpen=true;
            if (!FireTurnPoint("pre",PhaseProcess,null,events)) { phaseOpen=false; return; }
            FireTurnPoint("on",PhaseProcess,null,events);
            if (body==null) return; // Fast/Slow close on the transition out, after all their atomic batches.
            body(); FireTurnPoint("post",PhaseProcess,null,events); phaseOpen=false;
        }
        void Recover(UnitState u)
        {
            u.Primary=Count(u.Stat("MAIN_ACTION_COUNT")); u.Secondary=Count(u.Stat("SUB_ACTION_COUNT")); u.Reaction=Count(u.Stat("REACTION_COUNT"));
            u.MoveMeters=Math.Max(0,u.Stat("MOVE_METERS"))*(u.HasStatus("Shocked") ? (double)pack.Rules["shockMoveMultiplier"] : 1)*Math.Max(0,1+u.Stat("MOVE_MULTIPLIER_DELTA"))+u.NextMoveBonus;
        }
        internal void RegisterSummon(UnitState unit,bool actNow,List<BattleEvent> events)
        {
            RefreshCharges(unit,false);
            unit.JoinedRound=State.Round; unit.SummonActNow=actNow; unit.Order=0;
            if (actNow && unit.CanAct) Recover(unit);
        }
        internal void ShiftNextInitiative(UnitState u,double delta)
        {
            nextInitiative.TryGetValue(u.Id,out double prior); nextInitiative[u.Id]=prior+delta;
        }
        internal void EndPhaseFor(UnitState u,string scope)
        {
            if (scope=="fast" || scope=="round") u.Order=0;
            if (scope=="slow" || scope=="round" || (State.Phase=="Slow" && u.Id==ActiveUnitId)) skipSlow.Add(u.Id);
            if (scope=="round") u.Reaction=0;
        }
        void RollInitiative(List<BattleEvent> events)
        {
            var ordered = new List<(UnitState unit, double tie)>();
            double lo=(double)pack.Rules["initiativeFloatMin"], hi=(double)pack.Rules["initiativeFloatMax"];
            foreach (var u in State.Units.Where(u => u.Alive && !u.NonCombatant && u.JoinedRound!=State.Round)) {
                var env = new JObject();
                foreach (var stat in pack.StatNames) env[stat]=u.Stat(stat);
                env["base"]=u.Stat("INITIATIVE");
                if(u.Declaration!=null && pack.Skills[u.Declaration]["initiative"] is JToken option)env["base"]=Expr.Number(option,env)+u.Stat("INITIATIVE_BONUS"); env["floatRoll"]=lo+(hi-lo)*rng.Next();
                nextInitiative.TryGetValue(u.Id,out double delta); nextInitiative.Remove(u.Id);
                u.Initiative = u.Dying ? 1 : Expr.Number(pack.Formulas["initiative"], env)+delta;
                if(!u.Dying && State.Round==1 && u.Def.Passive?["firstInitiative"] is JToken advantage)
                    u.Initiative=Math.Max((double)pack.Rules["initiativeThreshold"],u.Initiative+(double)advantage);
                ordered.Add((u, rng.Next()));
                events.Add(new BattleEvent("Initiative",u.Id,amount:u.Initiative));
            }
            initiativeOrder = ordered.OrderByDescending(e=>e.unit.Initiative).ThenByDescending(e=>e.unit.Stat("AGI"))
                .ThenByDescending(e=>e.tie).Select(e=>e.unit.Id).ToArray();
        }

        static bool HasResources(UnitState u) => u.Primary>0 || u.Secondary>0 || (u.MoveMeters>0 && !u.HasFlag("noMoving"));
        void ActOrAdvancePhase(List<BattleEvent> events)
        {
            bool fast = State.Phase == "Fast";
            UnitState actor = ActiveUnitId == null ? null : State.Unit(ActiveUnitId);
            if (actor == null) {
                if (phaseOpen && fast) actor = initiativeOrder.Select(State.Unit).Where(u=>u.CanAct && u.Order>0 && HasResources(u))
                    .OrderByDescending(u=>u.Order).ThenByDescending(u=>u.Initiative).FirstOrDefault();
                else if (phaseOpen) {
                    var queue=initiativeOrder.Select(State.Unit).Concat(State.Units.Where(u=>u.JoinedRound==State.Round && u.SummonActNow));
                    foreach (var u in queue.Skip(slowIndex)) {
                        slowIndex++;
                        if (u.CanAct && HasResources(u) && !skipSlow.Contains(u.Id)) { actor=u; break; }
                    }
                }
                if (actor == null) {
                    if (fast) Phase("Slow", events);
                    else Phase("End",events,()=>{
                        foreach (var u in State.Units.ToArray()) { u.Primary=u.Secondary=u.Reaction=0; u.MoveMeters=0; }
                        RoundTick(false,events);
                        foreach (var u in State.Units.ToArray()) {
                            u.Order=0;
                            if (u.Alive && (u.JoinedRound<State.Round || u.SummonLevel>0 && u.SummonActNow) && u.SummonRemaining.HasValue && --u.SummonRemaining<=0) {
                                u.Alive=false; ClearSummonCounter(u); events.Add(new BattleEvent("Despawn",u.OwnerUnitId,u.Id,detail:"expire"));
                            }
                        }
                    });
                    return;
                }
                ActiveUnitId=actor.Id; movedInFast=false; pendingPreset=-1; pendingTarget=null;
                aiStepsLeft=Math.Max((long)SlowAiWindowBudget, (long)actor.Primary+actor.Secondary+1);
                if (!FireTurnPoint("pre",TurnProcess,actor,events)) { CloseWindow(actor,events,false); return; }
                FireTurnPoint("on",TurnProcess,actor,events);
                if (!actor.CanAct || !HasResources(actor) || (fast ? actor.Order<=0 : skipSlow.Contains(actor.Id))) {
                    CloseWindow(actor,events,true); return;
                }
            }
            ++Window;
            if (actor.ControlMode == ControlMode.Manual) {
                AwaitingCommand=true;
                events.Add(new BattleEvent("AwaitCommand", actor.Id, detail:State.Phase));
            } else {
                var choice=PollPresets(actor);
                if (!fast && !(choice.command is EndTurnCommand) && aiStepsLeft-- <= 0)
                    throw new InvalidOperationException("Slow AI action budget exhausted: "+actor.Id+" (check repeat presets and resource refunds).");
                if (choice.command is MoveCommand) { pendingPreset=choice.row; pendingTarget=choice.target; }
                else { pendingPreset=-1; pendingTarget=null; }
                if (choice.command is EndTurnCommand && choice.row>=0) EndPhaseFor(actor,(string)actor.Def.Presets[choice.row]["end"]);
                Commit(choice.command,actor,choice.plan,events);
                if (choice.row >= 0 && !(choice.command is MoveCommand)) {
                    var row=actor.Def.Presets[choice.row];
                    if ((string)row["execution"]=="once") actor.OnceUsed.Add(choice.row);
                    actor.PresetCursor=(string)row["execution"]=="repeat" ? choice.row : (choice.row+1)%actor.Def.Presets.Count;
                }
            }
        }

        public PreviewResult PreviewCommand(IBattleCommand command)
        {
            string error = faulted ? "battle.faulted" : !AwaitingCommand || State.Winner!=null ? "window.closed" :
                command==null || command.Window!=Window || command.ActorId!=ActiveUnitId ? "window.mismatch" : null;
            if (error!=null) return new PreviewResult { Error=error };
            return CheckPlan(command, State.Unit(ActiveUnitId));
        }
        PreviewResult CheckPlan(IBattleCommand cmd, UnitState actor)
        {
            if (!actor.CanAct) return new PreviewResult {Error="actor.disabled"};
            if (cmd is EndTurnCommand) return new PreviewResult();
            if (cmd is MoveCommand && State.Phase=="Fast" && movedInFast) return new PreviewResult {Error="window.alreadyMoved"};
            if (cmd is MoveCommand || cmd is CastSkillCommand) return Plan(cmd,actor);
            return new PreviewResult {Error="command.unknown"};
        }
        public StepResult Submit(IBattleCommand command)
        {
            var plan=PreviewCommand(command);
            if (!plan.Legal) return new StepResult(error:plan.Error);
            return Atomic(events=>{
                AwaitingCommand=false;
                Commit(command,State.Unit(ActiveUnitId),plan,events);
                CheckVictory(events);
            });
        }
        void Commit(IBattleCommand cmd, UnitState actor, PreviewResult plan, List<BattleEvent> events)
        {
            if (!(cmd is EndTurnCommand)) Execute(cmd,actor,plan,events);
            bool fast=State.Phase=="Fast";
            if (fast && cmd is MoveCommand) movedInFast=true;
            bool close = cmd is EndTurnCommand || !actor.CanAct || !HasResources(actor) || (!fast && skipSlow.Contains(actor.Id)) ||
                fast && (cmd is CastSkillCommand || actor.Order<=0 || (movedInFast && actor.Primary==0 && actor.Secondary==0));
            if (close) CloseWindow(actor,events,true);
        }
        void CloseWindow(UnitState actor,List<BattleEvent> events,bool post)
        {
            if (State.Phase=="Fast") actor.Order=Math.Max(0,actor.Order-1);
            if (post) FireTurnPoint("post",TurnProcess,actor,events);
            ActiveUnitId=null;
            events.Add(new BattleEvent("WindowClosed",actor.Id,amount:actor.Order,detail:State.Phase));
        }
        void DespawnOrphans(List<BattleEvent> events)
        {
            bool removed;
            do {
                removed=false;
                foreach (var u in State.Units.ToArray()) {
                    if (!u.Alive || !u.DespawnOnOwnerDeath || u.OwnerUnitId==null) continue;
                    var owner=State.Unit(u.OwnerUnitId);
                    if (owner.Alive && !owner.Dying) continue;
                    u.Alive=false; removed=true;
                    events.Add(new BattleEvent("Despawn",owner.Id,u.Id));
                }
            } while (removed);
        }
        string Outcome() => !State.CoreUnitIds.Select(State.Unit).Any(u=>u.FactionId=="Player" && u.Alive && !u.Dying) ? "Defeat" :
            !State.Units.Any(u=>u.Alive && !u.Dying && !u.NonCombatant && State.Hostility.IsHostile("Player",u.FactionId)) ? "Player" : null;
        void CheckVictory(List<BattleEvent> events)
        {
            if (State.Winner!=null) return;
            DespawnOrphans(events);
            State.Surfaces.zones.RemoveAll(z=>z.AnchorUnit!=null && !Living(ById(z.AnchorUnit)));
            if (Outcome()==null) return;
            if (ActiveUnitId!=null) { CloseWindow(State.Unit(ActiveUnitId),events,true); AwaitingCommand=false; }
            if (phaseOpen) { FireTurnPoint("post",PhaseProcess,null,events); phaseOpen=false; }
            DespawnOrphans(events);
            State.Winner=Outcome();
            if (State.Winner!=null) {
                ActiveUnitId=null; AwaitingCommand=false;
                events.Add(new BattleEvent("Victory",detail:State.Winner));
                if(State.Winner=="Player" && State.EncounterId==Blackanvil.Mine) events.Add(new BattleEvent("StoryFlagGranted",detail:Blackanvil.WhistleFlag));
            }
        }
        StepResult Atomic(Action<List<BattleEvent>> action)
        {
            var rollback=State.CaptureRollback(); var window=Window; var events=new List<BattleEvent>();
            try { action(events); SyncLinkedStatuses(events);return new StepResult(events); }
            catch { faulted=true; AwaitingCommand=false; ActiveUnitId=null; Window=window; rollback(); throw; }
        }
    }
}
