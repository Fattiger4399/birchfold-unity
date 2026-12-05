using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public static class RosterExpansion
    {
        // Distances and footprint radii in the compiled pack are metres on the XZ plane.
        public const double MetresPerCell = 1.5;
        public static ChapterPack Select(ChapterPack chapter, JObject expansion, string encounter, string template)
        {
            var data = chapter.ToJson();
            foreach (string table in new[] {"skills","items","statuses","units","formulas","texts"}) {
                if (!(expansion[table] is JObject additions)) continue;
                if (data[table] == null) data[table] = new JObject();
                foreach (var row in additions.Properties()) ((JObject)data[table]).Add(row.Name,row.Value.DeepClone());
            }
            data["tags"] = new JArray((data["tags"]?.Values<string>() ?? Enumerable.Empty<string>())
                .Concat(expansion["tags"].Values<string>()).Distinct(StringComparer.Ordinal));
            var placements=(JArray)data["encounters"][encounter]["units"];
            placements.Single(p=>(string)p["id"]=="protagonist")["unitId"]=template;
            if (encounter=="encounter.battle_gym") {
                foreach (var placement in expansion["practiceUnits"]) placements.Add(placement.DeepClone());
                var ally=placements.Single(p=>(string)p["id"]=="warden");
                ally["initialDamage"]=16;
            }
            PackValidator.Validate(data);
            return new ChapterPack(data);
        }
    }

    public sealed partial class UnitState
    {
        Dictionary<string,int> learned = new Dictionary<string,int>(StringComparer.Ordinal);
        readonly List<(JObject skill,JObject rule)> passives=new List<(JObject,JObject)>();
        JObject[] items=Array.Empty<JObject>();
        readonly HashSet<string> equipmentTags=new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string,double> itemStats=new Dictionary<string,double>(StringComparer.Ordinal);
        public bool HasTag(string tag)=>unitTags.Contains(tag);
        readonly HashSet<string> unitTags=new HashSet<string>(StringComparer.Ordinal);
        internal IEnumerable<JObject> Items => items;
        internal IEnumerable<JObject> PassiveRules => passives.Select(p=>p.rule);
        internal bool Equipped(string tag) => tag==null || equipmentTags.Contains(tag);
        public IReadOnlyList<string> ActivePassiveIds => passives.Where(p=>Enabled(p.rule)).Select(p=>(string)p.skill["id"]).ToArray();
        internal string Stance, Declaration;
        public void ChoosePassiveStance(string id) {
            var rule=passives.FirstOrDefault(p=>(string)p.skill["id"]==id).rule;
            if(rule?["stance"]==null)throw new ArgumentException("Unknown passive stance",nameof(id));
            Stance=(string)rule["stance"];
        }
        internal bool Enabled(JObject rule) => Equipped((string)rule["equipmentTag"]) && (rule["stance"]==null || Stance==(string)rule["stance"]);
        internal IEnumerable<(JObject rule,int level)> Modifiers => passives.Where(p=>Enabled(p.rule)).Select(p=>(p.rule,SkillLevel((string)p.skill["id"])));
        public int SkillLevel(string id) => learned.TryGetValue(id,out int rank) ? rank : 0;
        internal void Learn()
        {
            if(Def.Data["tags"] is JArray ownTags)unitTags.UnionWith(ownTags.Values<string>());
            items=Equipment.Select(e=>(JObject)pack.Data["items"][(string)e["itemId"]]).ToArray();
            foreach(var item in items) {
                if(item["tags"] is JArray tags)equipmentTags.UnionWith(tags.Values<string>());
                if(item["stats"] is JObject stats)foreach(var p in stats.Properties()) {
                    itemStats.TryGetValue(p.Name,out var n);itemStats[p.Name]=n+(double)p.Value;
                }
            }
            foreach (string id in Def.Skills.Values<string>()) {
                learned.Add(id,(int?)Def.Data["skillLevels"]?[id] ?? 1);
                if (pack.Skills[id]["passiveRule"] is JObject rule) {
                    passives.Add(((JObject)pack.Skills[id],rule));
                    if(Stance==null) Stance=(string)rule["stance"];
                }
            }
        }
        public void SetSkillLevel(string id,int level)
        {
            if (!learned.ContainsKey(id) || level<1 || level>100) throw new ArgumentOutOfRangeException(nameof(level));
            learned[id]=level;
        }
        internal static JObject RankEnv(double rank,double strength=0) => new JObject {
            ["SL"]=rank,["skillLevel"]=rank,["strength"]=strength,["weaponDamage"]=0
        };
        internal double EffectiveLevel(JObject skill) {
            double rank=SkillLevel((string)skill["id"]), add=0, factor=1;
            var tags=skill["tags"] as JArray;
            foreach(var (rule,level) in Modifiers) {
                if(rule["levels"] is not JArray changes) continue;
                foreach(var change in changes) {
                    if(rule["equipmentTag"]!=null && !skill["steps"].OfType<JObject>().Where(x=>(string)x["op"]=="invokeItem")
                        .Select(x=>items.FirstOrDefault(i=>(string)i["slot"]==(string)x["slot"] && (x["tag"]==null || i["tags"].Values<string>().Contains((string)x["tag"]))))
                        .Any(i=>i?["tags"]?.Values<string>().Contains((string)rule["equipmentTag"])==true))continue;
                    if(tags?.Values<string>().Contains((string)change["tag"])!=true || (string)skill["id"]==(string)rule.Parent?.Parent?["id"])continue;
                    if(change["add"]!=null)add+=Expr.Number(change["add"],RankEnv(level));
                    if(change["factor"]!=null)factor*=Expr.Number(change["factor"],RankEnv(level));
                }
            }
            return Math.Max(0,(rank+add)*factor);
        }
        internal Func<string,double> ZoneStat;
        internal Func<double,int> WoundedAllies;
        double ExtraStat(string name) {
            double total=ZoneStat?.Invoke(name)??0;
            if(itemStats.TryGetValue(name,out var fromItems))total+=fromItems;
            foreach(var p in passives) {
                if(p.rule["woundedAllies"] is JObject allies && allies["stats"]?[name] is JToken perAlly && Enabled(p.rule)) {
                    var env=RankEnv(SkillLevel((string)p.skill["id"]));
                    total+=Expr.Number(perAlly,env)*(WoundedAllies?.Invoke(Expr.Number(allies["threshold"],env))??0);
                }
                if(p.rule["stats"]?[name] is JToken v && Enabled(p.rule))
                    total+=Expr.Number(v,RankEnv(SkillLevel((string)p.skill["id"])));
            }
            return total;
        }
    }
}

