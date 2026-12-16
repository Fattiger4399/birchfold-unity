using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public static class Blackanvil
    {
        public const string Furnace = "encounter.ch2_wrath_furnace_boss";
        public const string Mine = "encounter.ch2_mine_wraith";
        public const string WhistleFlag = "C2_08";
        public const string Boss = "boss.wrath_grimwald";
        public const string Flood = "skill.quench_flood";
        public const string Whistle = "skill.anyas_whistle";

        // Encounter-specific actions belong to a detached loadout, including for simultaneous replays.
        public static ChapterPack Select(ChapterPack chapter, JObject origins, string encounter, string origin,
            IEnumerable<string> storyFlags = null, int oilFlasks = 0, bool inheritedWrath = false)
        {
            var tables = (JObject)origins.DeepClone();
            if (!StartingOrigins.Ids.Contains(origin)) throw new ArgumentException("Unknown starting origin",nameof(origin));
            if (oilFlasks < 0) throw new ArgumentOutOfRangeException(nameof(oilFlasks));
            var hero = tables["units"][origin];
            var skills = (JArray)hero["skills"];
            if (inheritedWrath) skills.Add("skill.wrath_anvil_slam");
            if (oilFlasks > 0) {
                skills.Add("skill.use_oil_flask");
                var equipment = (JArray)(hero["equipment"] ?? (hero["equipment"] = new JArray()));
                equipment.Add(new JObject { ["itemId"]="item.lamp_oil_flask", ["count"]=oilFlasks });
            }
            ((JArray)tables["skills"]["skill.ledger_cleave"]["steps"]).Add(new JObject{["op"]="surface",["kind"]="Impact",["onHit"]=true});
            if (encounter == Furnace) {
                skills.Add(Flood);
                if (storyFlags?.Contains(WhistleFlag, StringComparer.Ordinal) == true) skills.Add(Whistle);
            }
            return StartingOrigins.Select(chapter, tables, encounter, origin);
        }
    }

    public sealed partial class BattleEngine
    {
        static Vec3 GatePoint(JToken point) => new Vec3((double)point[0], (double)point[1], (double)point[2]);

        bool EnterWrath(UnitState unit, int incoming)
        {
            return incoming > 0 && unit.Def.Id == Blackanvil.Boss && !unit.HasStatus("WrathPhase")
                && unit.HP - incoming <= unit.MaxHP / 2;
        }

        void RaiseWrath(UnitState unit, List<BattleEvent> events)
        {
            Apply(unit, unit, "WrathPhase", 1, null, events);
            Apply(unit, unit, "WrathShield", 1, null, events);
            events.Add(new BattleEvent("BossPhase", unit.Id, amount: 2, position: unit.Position));
        }

        void FoundryTick(UnitState unit, List<BattleEvent> events)
        {
            var oil = State.Surfaces.OilFireAt(unit.Position);
            if (oil != null && unit.Stat("FLIGHT") <= 0)
                Damage(ById(oil.Owner) ?? unit, unit, 9, "fire", null, events);
            if (unit.Def.Id == "elite.mine_wraith" && Living(unit) &&
                State.Surfaces.Nodes.Any(n => n.Kind == SurfaceKind.Fire && n.Id.StartsWith("votive.", StringComparison.Ordinal)))
                Resource(unit, unit, "hp", 6, true, null, events);
        }
    }
}
