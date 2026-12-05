using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore.Tests
{
    // Deterministic policy shared by the replay gate and the offline balance run.
    public static class OriginSimulation
    {
        public const string Encounter = "encounter.harvest_creek";
        public sealed class Result
        {
            public string Winner;
            public int Rounds, Casts, ChainCasts, Mp;
            public readonly Dictionary<string,int> Damage = new Dictionary<string,int>();
        }

        public static Result Run(ChapterPack pack, uint seed, Action<StepResult> record = null)
        {
            var engine=new BattleEngine(pack,Encounter,seed,new MathSpatialQuery());
            var result=new Result();
            for(int batch=0;batch<1200 && engine.State.Winner==null && engine.State.Round<=40;batch++) {
                var step=engine.AwaitingCommand ? engine.Submit(Choose(engine)) : engine.Advance();
                if(!step.Accepted)throw new InvalidOperationException(step.Error);
                record?.Invoke(step);
                foreach(var e in step.Events.Where(e=>e.SourceId=="protagonist")) {
                    if(e.Kind=="SkillCast"){result.Mp+=(int)e.Amount;result.Casts++;}
                    if(e.Kind=="Damage"){result.Damage.TryGetValue(e.Detail,out int old);result.Damage[e.Detail]=old+(int)e.Amount;}
                }
                if(step.Events.Any(e=>e.Kind=="Reaction" && e.SourceId=="protagonist"))result.ChainCasts++;
            }
            result.Winner=engine.State.Winner ?? "Timeout"; result.Rounds=engine.State.Round;
            return result;
        }

        static IBattleCommand Choose(BattleEngine engine)
        {
            var actor=engine.State.Unit(engine.ActiveUnitId);
            var foes=engine.State.Units.Where(u=>!u.Dying && engine.State.Hostility.IsHostile(actor.FactionId,u.FactionId))
                .OrderBy(u=>u.HP).ThenBy(u=>u.Id,StringComparer.Ordinal).ToArray();
            var allies=engine.State.Units.Where(u=>u.Alive && !u.Dying && actor.FactionId==u.FactionId).ToArray();
            IBattleCommand best=null;
            double score=0;
            foreach(var key in actor.Def.Skills.Values<string>()) {
                var skill=engine.State.Pack.Skills[key];
                bool support=(string)skill["targetSide"]=="ally";
                foreach(var target in support ? allies : foes) {
                    var cmd=new CastSkillCommand(actor.Id,key,target.Position,engine.Window,target.Id);
                    var plan=engine.PreviewCommand(cmd);
                    if(!plan.Legal)continue;
                    double value;
                    if(support) {
                        int burdens=target.ActiveStatuses.Count(s=>s.Id=="Burning" || s.Id=="Shocked" || s.Id=="OozeCoated");
                        value=key=="skill.lustral_wash" ? Math.Min(22,target.Damage)+burdens*3 :
                            key=="skill.sin_transference" ? 14*burdens : 8*(target.HasStatus("Wet")?1:0)+8*burdens;
                    } else {
                        int enemies=plan.DirectTargets.Count(id=>foes.Any(u=>u.Id==id));
                        int friends=plan.DirectTargets.Count(id=>allies.Any(u=>u.Id==id));
                        value=10*enemies-15*friends + 5*plan.Reactions.Count + (key=="skill.iron_seal" && target.HasStatus("MarkedDebt") ? -40 : 0)
                            + (key=="skill.chain_lightning" || key=="skill.iron_seal" ? 3 : 0)
                            + (key=="skill.ledger_cleave" || key=="skill.tolling_bell" || key=="skill.fireball" ? 2 : 0);
                    }
                    if(value>score){score=value;best=cmd;}
                }
            }
            if(best!=null)return best;
            var nearest=foes.OrderBy(u=>Vec3.DistanceXZ(actor.Position,u.Position)).FirstOrDefault();
            if(nearest!=null && actor.Primary>0 && actor.MoveMeters>.05) {
                double d=Vec3.DistanceXZ(nearest.Position,actor.Position);
                double amount=Math.Min(actor.MoveMeters,d-1.5);
                if(amount>.05) {
                    var move=new MoveCommand(actor.Id,actor.Position+(nearest.Position-actor.Position)*(amount/d),engine.Window);
                    if(engine.PreviewCommand(move).Legal)return move;
                }
            }
            return new EndTurnCommand(actor.Id,engine.Window);
        }
    }
}
