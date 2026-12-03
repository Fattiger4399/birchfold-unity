using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using Sin.BattleHud;
using UnityEngine;

namespace Sin.BattleUnity
{
    // Read a detached copy once per encounter, not for every hover.
    sealed class BattleHudState
    {
        readonly JObject chapter;
        public BattleHudState(ChapterPack pack) => chapter = pack.ToJson();
        string Text(string key) => (string)chapter["texts"][key] ?? key;
        public JToken Skill(UnitState actor, int slot)
        {
            var ids = (JArray)chapter["units"][actor.Def.Id]["skills"];
            return slot > 0 && slot <= ids.Count ? chapter["skills"][(string)ids[slot - 1]] : null;
        }

        public static bool Available(UnitState actor, JToken skill) => skill != null && actor.CanAct &&
            (bool?)skill["enabled"] != false && (int)skill["mpCost"] <= actor.MP &&
            ((string)skill["actionKind"] == "primary" ? actor.Primary : actor.Secondary) >= (int)skill["actionCost"];

        public BattleHudSnapshot Snapshot(BattleEngine engine, UnitState actor, int slot, bool waiting)
        {
            var state = engine.State;
            TurnUnitViewData Card(UnitState u) => new TurnUnitViewData(u.Id, Text(u.Def.Id),
                u.FactionId != "Player" ? HudFaction.Enemy : u.Id == "protagonist" ? HudFaction.Player : HudFaction.Soul,
                u.Order, u.HP, u.MaxHP);
            var units = state.Units.Where(u => u.Alive && !u.Dying);
            var order = state.Phase == "Fast" ? units.OrderByDescending(u => u.Order).ThenByDescending(u => u.Initiative) : units.OrderByDescending(u => u.Initiative);
            var skills = Enumerable.Range(1, BattleHudSnapshot.SlotCount).Select(i => Skill(actor, i)).TakeWhile(s => s != null).Select(s =>
                new SkillSlotViewData(Text((string)s["textKey"]), Text((string)s["textKey"] + ".description"), (int)s["mpCost"],
                    (float)s["range"], (string)s["trajectory"] == "Linear" ? HudTrajectory.Line : HudTrajectory.Arc, waiting && Available(actor, s)));
            var statuses = actor.ActiveStatuses.GroupBy(s => s.Id).Select(g => new StatusViewData("•", Text("status." + g.Key), g.Count(), g.Max(s => s.Remaining ?? 0)));
            int shield = actor.ActiveStatuses.Where(s => ((JArray)chapter["statuses"][s.Id]["flags"])?.Values<string>().Contains("tempHp") == true).Sum(s => (int)s.Value("hp"));
            return new BattleHudSnapshot(state.Round, state.Phase == "Slow" ? HudPhase.Slow : HudPhase.Fast, order.Select(Card), engine.ActiveUnitId,
                Card(actor), shield, actor.MP, actor.MaxMP, actor.Primary, actor.Secondary, actor.Reaction, (float)actor.MoveMeters,
                (float)Math.Max(actor.MoveMeters, actor.Stat("MOVE_METERS")), statuses, skills, slot);
        }

        public PreviewTooltipData Tooltip(BattleState state, UnitState actor, PreviewResult plan, string hoveredTarget)
        {
            // Chapter 1 attack instructions use HIT_CHANCE, zero base evade and the pack's steam bonus. No rolls or process hooks.
            string id = plan.DirectTargets.Contains(hoveredTarget) ? hoveredTarget : plan.DirectTargets.FirstOrDefault();
            double chance = actor.Stat("HIT_CHANCE", 1);
            if (id != null && state.Surfaces.InSteam(state.Unit(id).Position)) chance -= (double)chapter["rules"]["steamDodgeBonus"];
            return new PreviewTooltipData(Mathf.Clamp(Mathf.RoundToInt((float)(100 * chance)), 0, 100), plan.Reactions.Select(r => Text("reaction." + r)).ToArray());
        }
    }
}
