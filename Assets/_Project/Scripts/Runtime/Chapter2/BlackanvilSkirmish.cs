using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using Sin.BattleUnity;

namespace Birchfold.Chapter2
{
    // The overlay owns presentation and input. Initiative, AI, movement, skills and victory use the shipped encounter.
    public sealed class BlackanvilSkirmish
    {
        public readonly BattleEngine engine;
        public readonly List<(string label, IBattleCommand command)> orders = new();
        public string Roster { get; private set; }
        public string Report { get; private set; }
        readonly JObject content;

        public BlackanvilSkirmish(string encounter, IEnumerable<string> clues)
        {
            engine = BlackanvilBattles.Start(encounter, StartingOrigins.Default, (uint)Environment.TickCount,
                new MathSpatialQuery(), clues);
            content = engine.State.Pack.ToJson();
            Tick();
        }

        string Name(UnitState unit) => engine.State.Pack.DisplayName(unit.Def.Id);

        public void Tick()
        {
            if (engine.AwaitingCommand || engine.State.Winner != null) return;
            // Yield between batches so even a long AI turn leaves the exit control responsive.
            for (int i = 0; i < 8 && !engine.AwaitingCommand && engine.State.Winner == null; i++)
                Read(engine.Advance());
            Refresh();
        }

        public bool Execute(int index)
        {
            if (index < 0 || index >= orders.Count || !engine.AwaitingCommand) return false;
            var step = engine.Submit(orders[index].command);
            Read(step);
            Refresh();
            return step.Accepted;
        }

        void Read(StepResult step)
        {
            if (!step.Accepted) { Report = step.Error; return; }
            foreach (var ev in step.Events)
            {
                if (ev.Kind == "SkillCast") Report = Name(engine.State.Unit(ev.SourceId))+" · "+engine.State.Pack.DisplayName(ev.Detail);
                else if (ev.Kind == "Damage" && ev.TargetId != null)
                    Report = Name(engine.State.Unit(ev.TargetId))+" 受到 "+ev.Amount.ToString("0")+" 点伤害";
            }
        }

        void Refresh()
        {
            Roster = string.Join("\n", engine.State.Units.Where(u=>!u.NonCombatant).Select(u =>
                (u.FactionId=="Player" ? "我方  " : "敌方  ") + Name(u) + "     "+u.HP+" / "+u.MaxHP));
            orders.Clear();
            if (!engine.AwaitingCommand || engine.State.Winner != null) return;
            var actor = engine.State.Unit(engine.ActiveUnitId);
            foreach (var target in engine.State.Units.Where(u=>u.Alive && !u.Dying && !u.NonCombatant))
            {
                bool hostile = engine.State.Hostility.IsHostile(actor.FactionId,target.FactionId);
                foreach (string skill in content["units"][actor.Def.Id]["skills"].Values<string>())
                {
                    bool friendly = (string)content["skills"][skill]["targetSide"]=="ally";
                    if (friendly == hostile) continue;
                    var cast = new CastSkillCommand(actor.Id,skill,target.Position,engine.Window,target.Id);
                    if (engine.PreviewCommand(cast).Legal) orders.Add((engine.State.Pack.DisplayName(skill)+" → "+Name(target),cast));
                }
                if (!hostile) continue;
                var gap = Vec3.DistanceXZ(actor.Position,target.Position);
                double meters = Math.Min(actor.MoveMeters, gap - actor.Radius - target.Radius - .15);
                if (meters <= .05) continue;
                var move = new MoveCommand(actor.Id,actor.Position+(target.Position-actor.Position)*(meters/gap),engine.Window);
                if (engine.PreviewCommand(move).Legal) orders.Add(("接近 "+Name(target)+" · "+meters.ToString("0.0")+" m",move));
            }
            orders.Add(("结束当前行动",new EndTurnCommand(actor.Id,engine.Window)));
        }
    }
}
