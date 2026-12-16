using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore.Tests
{
    public static class BlackanvilSimulation
    {
        public static readonly string[] Encounters = {
            "encounter.ch2_ice_ford", "encounter.ch2_east_barricade", Blackanvil.Mine, Blackanvil.Furnace
        };
        public sealed class Result
        {
            public string Winner;
            public int Rounds, PhaseRound;
            public readonly HashSet<string> Reactions = new HashSet<string>();
        }

        public enum SluicePolicy { Immediate, Closed, FinishExposedBoss }

        public static IBattleCommand Choose(BattleEngine engine) => Choose(engine, SluicePolicy.FinishExposedBoss);

        public static IBattleCommand Choose(BattleEngine engine, SluicePolicy sluice)
        {
            var actor = engine.State.Unit(engine.ActiveUnitId);
            var foes = engine.State.Units.Where(u => u.Alive && !u.Dying && engine.State.Hostility.IsHostile(actor.FactionId, u.FactionId))
                .OrderBy(u => u.HP).ThenBy(u => u.Id, StringComparer.Ordinal).ToArray();
            IBattleCommand best = null;
            double score = 0;
            foreach (var key in actor.Def.Skills.Values<string>()) {
                if (key == Blackanvil.Flood && sluice == SluicePolicy.Closed) continue;
                var skill = engine.State.Pack.Skills[key];
                if ((string)skill["actionKind"] == "primary" ? actor.Primary == 0 : actor.Secondary == 0) continue;
                if (actor.MP < (int)skill["mpCost"]) continue;
                var targets = (string)skill["targetSide"] == "ally"
                    ? engine.State.Units.Where(u => u.Alive && !u.Dying && u.FactionId == actor.FactionId)
                    : foes.AsEnumerable();
                foreach (var target in targets) {
                    var cmd = new CastSkillCommand(actor.Id,key,target.Position,engine.Window,target.Id);
                    var preview = engine.PreviewCommand(cmd);
                    if (!preview.Legal) continue;
                    int enemies = preview.DirectTargets.Count(id => foes.Any(u => u.Id == id));
                    double value = enemies * 10 - (preview.DirectTargets.Count - enemies) * 13 + 5 * preview.Reactions.Count;
                    if (key == Blackanvil.Flood) {
                        if (sluice == SluicePolicy.FinishExposedBoss &&
                            (target.Def.Id != Blackanvil.Boss || !preview.DirectTargets.Contains(target.Id) ||
                             !target.HasStatus("WrathPhase") || target.HasStatus("WrathShield") ||
                             target.HP > target.MaxHP / 3)) continue;
                        value = preview.Reactions.Contains("quench_steam") ? 65 : 0;
                    }
                    if (key == Blackanvil.Whistle) value = 100;
                    if (key == "skill.lustral_wash") value = Math.Min(22, target.Damage);
                    if (key == "skill.iron_seal" && target.HasStatus("MarkedDebt")) value = 0;
                    if (key == "skill.ledger_cleave" || key == "skill.fireball" || key == "skill.tolling_bell") value += 2;
                    if (value > score) { score = value; best = cmd; }
                }
            }
            if (best != null) return best;
            var nearest = foes.OrderBy(u => Vec3.DistanceXZ(actor.Position,u.Position)).FirstOrDefault();
            if (nearest != null && actor.Primary > 0 && actor.MoveMeters > .05) {
                double distance = Vec3.DistanceXZ(actor.Position,nearest.Position);
                double meters = Math.Min(actor.MoveMeters, distance - 1.4);
                if (meters > .05) {
                    var move = new MoveCommand(actor.Id,actor.Position + (nearest.Position-actor.Position)*(meters/distance),engine.Window);
                    if (engine.PreviewCommand(move).Legal) return move;
                }
            }
            return new EndTurnCommand(actor.Id,engine.Window);
        }

        public static Result Run(ChapterPack pack, string encounter, uint seed, Action<BattleEngine,StepResult> observe = null,
            Func<BattleEngine,IBattleCommand> choose = null)
        {
            choose ??= Choose;
            var engine = new BattleEngine(pack,encounter,seed,new MathSpatialQuery());
            var result = new Result();
            for (int i=0; i<1500 && engine.State.Winner==null && engine.State.Round<=40; i++) {
                var step = engine.AwaitingCommand ? engine.Submit(choose(engine)) : engine.Advance();
                if (!step.Accepted) throw new InvalidOperationException(step.Error);
                foreach (var e in step.Events) {
                    if (e.Kind=="Reaction") result.Reactions.Add(e.Detail);
                    if (e.Kind=="BossPhase") result.PhaseRound=engine.State.Round;
                }
                observe?.Invoke(engine,step);
            }
            result.Rounds=engine.State.Round;
            result.Winner=engine.State.Winner ?? "Timeout";
            return result;
        }
    }
}
