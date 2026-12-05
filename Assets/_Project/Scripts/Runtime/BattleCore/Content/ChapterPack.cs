using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;
[assembly: InternalsVisibleTo("Sin.BattleCore.Tests")]

namespace Sin.BattleCore
{
    // Parsed definitions are shared across simulations; only a detached copy leaves the core.
    public sealed class ChapterPack
    {
        internal readonly JObject Data;
        internal JObject Skills => (JObject)Data["skills"];
        internal JObject Statuses => (JObject)Data["statuses"];
        internal JObject Formulas => (JObject)Data["formulas"];
        internal JObject Rules => (JObject)Data["rules"];
        internal JObject Encounters => (JObject)Data["encounters"];
        public IReadOnlyDictionary<string,ItemDef> Items { get; }
        public IReadOnlyDictionary<string, UnitDef> Units { get; }
        internal readonly string[] StatNames;
        public string Text(string key) => (string)Data["texts"][key] ?? throw new KeyNotFoundException(key);
        public string DisplayName(string key) => (string)Data["texts"][key]??key;
        public JObject ToJson() => (JObject)Data.DeepClone();
        internal ChapterPack(JObject data)
        {
            Data = (JObject)data.DeepClone();
            Items = new System.Collections.ObjectModel.ReadOnlyDictionary<string,ItemDef>(((JObject)Data["items"]??new JObject()).Properties().ToDictionary(p=>p.Name,p=>new ItemDef((JObject)p.Value)));
            Units = new System.Collections.ObjectModel.ReadOnlyDictionary<string,UnitDef>(((JObject)Data["units"]).Properties().ToDictionary(p => p.Name, p => new UnitDef((JObject)p.Value)));
            StatNames=Units.Values.SelectMany(u=>((JObject)u.Data["stats"]).Properties().Select(p=>p.Name)).Distinct(System.StringComparer.Ordinal).ToArray();
        }
    }

    public sealed class ItemDef
    {
        readonly JObject data;
        internal ItemDef(JObject data) => this.data=data;
        public string Id => (string)data["id"];
        public string Slot => (string)data["slot"];
        public string DamageType => (string)data["weapon"]?["damageType"];
        public double WeaponDamageAt(double level) {
            var amount=data["weapon"]?["damage"];
            return amount is JObject?Expr.Number(amount,UnitState.RankEnv(level)):(double?)amount??0;
        }
        public double WeaponDamage => WeaponDamageAt(1);
        public double Stat(string key) => (double?)data["stats"]?[key]??0;
        public bool HasTag(string tag)=>data["tags"]?.Values<string>().Contains(tag)==true;
    }

    public sealed class UnitDef
    {
        internal readonly JObject Data;
        internal UnitDef(JObject data) => Data = data;
        public string Id => (string)Data["id"];
        public double Stat(string name, double fallback = 0) => (double?)Data["stats"][name] ?? fallback;
        internal JObject Passive => Data["passive"] as JObject;
        public string PassiveId => (string)Passive?["id"];
        public double Radius => (double)Data["collisionRadius"];
        internal JArray Presets => (JArray)Data["presets"];
        internal JArray Skills => (JArray)Data["skills"];
    }
}
