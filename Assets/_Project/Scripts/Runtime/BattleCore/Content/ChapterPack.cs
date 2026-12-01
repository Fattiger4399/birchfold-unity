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
        public IReadOnlyDictionary<string, UnitDef> Units { get; }
        internal readonly string[] StatNames;
        public string Text(string key) => (string)Data["texts"][key] ?? throw new KeyNotFoundException(key);
        public JObject ToJson() => (JObject)Data.DeepClone();
        internal ChapterPack(JObject data)
        {
            Data = (JObject)data.DeepClone();
            Units = new System.Collections.ObjectModel.ReadOnlyDictionary<string,UnitDef>(((JObject)Data["units"]).Properties().ToDictionary(p => p.Name, p => new UnitDef((JObject)p.Value)));
            StatNames=Units.Values.SelectMany(u=>((JObject)u.Data["stats"]).Properties().Select(p=>p.Name)).Distinct(System.StringComparer.Ordinal).ToArray();
        }
    }

    public sealed class UnitDef
    {
        internal readonly JObject Data;
        internal UnitDef(JObject data) => Data = data;
        public string Id => (string)Data["id"];
        public double Stat(string name, double fallback = 0) => (double?)Data["stats"][name] ?? fallback;
        public double Radius => (double)Data["collisionRadius"];
        internal JArray Presets => (JArray)Data["presets"];
        internal JArray Skills => (JArray)Data["skills"];
    }
}
