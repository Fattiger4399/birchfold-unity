using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class BattleEngine
    {
        bool Exploits(JObject rule, UnitState target)
        {
            if (rule == null) return false;
            if (rule["statuses"] is JArray ids && ids.Values<string>().Any(target.HasStatus)) return true;
            if ((bool?)rule["anyAilment"] == true && target.Statuses.Any(s => s.Id != "SinBurden")) return true;
            if (!(rule["steamEdge"] is JToken edge)) return false;
            return State.Surfaces.Nodes.Any(n => n.Kind == SurfaceKind.SteamCloud &&
                !n.Shape.Covers(target.Position) && n.Shape.Covers(target.Position,(double)edge));
        }

        static bool FreeDisengage(UnitState unit) => !unit.UsedDisengage && (bool?)unit.Def.Passive?["freeDisengage"] == true;

        void RewardDebt(UnitState actor, List<BattleEvent> events)
        {
            var rule = actor.Def.Passive;
            if (rule?["nextMove"] == null || !Living(actor)) return;
            Resource(actor,actor,"hp",(int)rule["heal"],true,null,events);
            double bonus = (double)rule["nextMove"];
            actor.MoveMeters += Math.Max(0,bonus-actor.NextMoveBonus);
            actor.NextMoveBonus = bonus;
        }

        void Transfer(UnitState actor, UnitState ally, JObject op, List<BattleEvent> events)
        {
            if (actor == ally || actor.FactionId != ally.FactionId || !Living(ally)) return;
            var types = new HashSet<string>(op["statuses"].Values<string>(),StringComparer.Ordinal);
            var moved = new HashSet<string>(StringComparer.Ordinal);
            foreach (var old in ally.Statuses.Where(s => types.Contains(s.Id)).ToArray()) {
                Remove(actor,ally,old,events);
                if (ally.Statuses.Contains(old)) continue;
                var prior = actor.Statuses.FirstOrDefault(s => s.Id == old.Id);
                if (prior != null && (string)pack.Statuses[old.Id]["stacking"] == "refresh") {
                    if(prior.Remaining.HasValue && (!old.Remaining.HasValue || old.Remaining > prior.Remaining)) prior.Remaining=old.Remaining;
                    prior.Level=Math.Max(prior.Level,old.Level);
                } else actor.Statuses.Add(old.Clone());
                if(old.Id=="Shocked" && prior==null) {
                    double slow=(double)pack.Rules["shockMoveMultiplier"];
                    actor.MoveMeters *= slow;
                    if(slow>0 && !ally.HasStatus("Shocked")) ally.MoveMeters=Math.Min(ally.MoveMeters/slow,ally.Stat("MOVE_METERS")+ally.NextMoveBonus);
                }
                moved.Add(old.Id);
                events.Add(new BattleEvent("StatusApplied",actor.Id,actor.Id,old.Level,old.Id,cause:currentCast?.Cause));
            }
            if (moved.Count==0) return;
            string id=(string)op["bonusStatus"];
            Apply(actor,actor,id,1,null,events);
            var charge=actor.Statuses.FirstOrDefault(s=>s.Id==id);
            if(charge!=null) ChangeValue(charge,"shadow",moved.Count*(int)op["perKind"]);
        }

        public void RefillPracticeResources(string unitId)
        {
            if (State.EncounterId != "encounter.battle_gym") throw new InvalidOperationException("Practice resources require BattleGym");
            var unit=State.Unit(unitId);
            unit.MpSpent=0; RefreshCharges(unit,true);
            foreach(var eq in unit.Equipment) {
                string id=(string)eq["itemId"];
                if(unit.ItemCounts.ContainsKey(id))unit.ItemCounts[id]=(int?)eq["count"]??(int)pack.Data["items"][id]["battleUses"];
            }
            Recover(unit);
        }
    }
}
