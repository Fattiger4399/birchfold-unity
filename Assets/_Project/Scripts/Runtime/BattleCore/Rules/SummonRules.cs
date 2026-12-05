using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class BattleEngine
    {
        IEnumerable<UnitState> Owned(UnitState owner, string tag) =>
            State.Units.Where(u => u.OwnerUnitId == owner.Id && Living(u) && u.HasTag(tag));

        UnitState[] Victims(JObject step, UnitState owner, UnitState target, JObject env)
        {
            var pool = Owned(owner, (string)step["tag"]);
            if (step["excludeTag"] != null) pool = pool.Where(u => !u.HasTag((string)step["excludeTag"]));
            if ((bool?)step["omitTarget"] == true) pool = pool.Where(u => u != target);
            // BattleState appends units at spawn. Stable LINQ ordering preserves FIFO for ties.
            switch ((string)step["order"]) {
                case "all": return pool.ToArray();
                case "selected": return pool.Where(u => u == target).ToArray();
                case "highest": pool = pool.OrderByDescending(u => u.SummonLevel); break;
                case "lowestHp": pool = pool.OrderBy(u => u.HP); break;
            }
            return pool.Take(step["count"] == null ? 1 : Count(Expr.Number(step["count"], env))).ToArray();
        }

        bool FitsCapacity(UnitState owner, string template, double level, int count, UnitState[] removed)
        {
            var tags = pack.Units[template].Data["tags"] as JArray;
            if(count<0 || level<=0)return false;
            if (tags == null) return true;
            foreach (var status in owner.Statuses) {
                string tag = (string)pack.Statuses[status.Id]["capacityTag"];
                if (tag == null || !tags.Values<string>().Contains(tag)) continue;
                var retained=Owned(owner, tag).Where(u => removed == null || !removed.Contains(u));
                bool byCount=(string)pack.Statuses[status.Id]["capacityMode"]=="count";
                double occupied=byCount?retained.Count():retained.Sum(u=>u.SummonLevel);
                if (occupied + (byCount?1:level) * count > owner.Strength(status) + 1e-9) return false;
            }
            return true;
        }

        bool CanSummon(UnitState owner, UnitState target, CastPlan plan)
        {
            var steps = (JArray)plan.Skill["steps"];
            if (!steps.Any(s => (string)s["op"] == "summon" || (string)s["op"] == "sacrifice")) return true;
            var env = EnvironmentFor(owner, target ?? owner, null, plan);
            UnitState[] removed = null;
            foreach (JObject step in steps) {
                if (step["if"] != null && !Expr.Bool(step["if"], env)) continue;
                if ((string)step["op"] == "sacrifice") {
                    removed = Victims(step, owner, target, env);
                    if ((string)step["order"] != "all" && removed.Length < (step["count"] == null ? 1 : Count(Expr.Number(step["count"],env)))) return false;
                    env["sacrificeLevel"] = removed.Sum(u => u.SummonLevel);
                    env["sacrificed"] = removed.Length;
                }
                if ((string)step["op"] == "summon" && !FitsCapacity(owner, (string)step["unitId"],
                    step["level"] == null ? 1 : Expr.Number(step["level"], env),
                    step["count"] == null ? 1 : Count(Expr.Number(step["count"], env)), removed)) return false;
            }
            return true;
        }

        void Sacrifice(JObject step, UnitState owner, UnitState target, CastPlan plan, JObject env, List<BattleEvent> events)
        {
            var victims = Victims(step, owner, target, env);
            if (plan != null) {
                plan.Sacrificed = victims.Length;
                plan.SacrificeHp = victims.Sum(u => u.HP);
                plan.SacrificeLevel = victims.Sum(u => u.SummonLevel);
                plan.SacrificeElement = victims.FirstOrDefault()?.Element;
            }
            foreach (var unit in victims) {
                unit.Alive = false;
                ClearSummonCounter(unit);
                events.Add(new BattleEvent("Despawn", owner.Id, unit.Id, detail:"sacrifice", cause:plan?.Cause));
            }
        }

        void SyncLinkedStatuses(List<BattleEvent> events)
        {
            foreach(var unit in State.Units.ToArray())foreach(var st in unit.Statuses.ToArray()){
                var rule=pack.Statuses[st.Id];string partner=(string)rule["pairedStatus"];
                if(partner==null)continue;
                if(rule["wardDistance"]!=null){
                    if(!State.Units.Any(u=>Living(u) && Distance(u,unit)<=(double)rule["wardDistance"] && u.Statuses.Any(s=>s.Id==partner && s.SourceId==unit.Id)))
                        Remove(unit,unit,st,events);
                }else{
                    var owner=ById(st.SourceId);
                    var other=Living(owner)?owner.Statuses.FirstOrDefault(s=>s.Id==partner):null;
                    if(other==null)Remove(unit,unit,st,events);else st.Remaining=other.Remaining;
                }
            }
        }

        void ClearSummonCounter(UnitState unit)
        {
            if (unit.ClearOwnerStatus == null) return;
            var counter = ById(unit.OwnerUnitId)?.Statuses.FirstOrDefault(s => s.Id == unit.ClearOwnerStatus);
            if (counter != null) counter.Values["strength"] = 0;
        }

        void ShareDamage(JObject step, UnitState holder, UnitState target, JObject env, ProcessFrame frame, List<BattleEvent> events)
        {
            if ((bool?)frame.Ctx["transferred"] == true || holder != target) return;
            double range = Expr.Number(step["range"], env);
            UnitState guardian;
            if (step["guardianTag"] != null)
                guardian = Owned(holder, (string)step["guardianTag"]).FirstOrDefault(u => Distance(u, holder) <= range);
            else {
                guardian = ById((string)env["statusSourceId"]);
            }
            if (guardian == null || guardian == holder || !Living(guardian) || guardian.FactionId != holder.FactionId || Distance(guardian,holder) > range) return;
            double incoming = (double)frame.Ctx["rawDamage"];
            double share = Math.Clamp(step["amount"] != null ? Expr.Number(step["amount"],env) : incoming * Expr.Number(step["fraction"],env), 0, Math.Max(0,incoming));
            if (share == 0) return;
            frame.Ctx["rawDamage"] = incoming - share;
            events.Add(new BattleEvent("Guard", guardian.Id, holder.Id, share, (string)frame.Ctx["damageType"]));
            Damage(ById((string)frame.Ctx["sourceId"]), guardian, share * (1 + (step["bonus"] == null ? 0 : Expr.Number(step["bonus"],env))),
                (string)frame.Ctx["damageType"], currentCast?.Cause, events, transferred:true);
        }
    }
}
