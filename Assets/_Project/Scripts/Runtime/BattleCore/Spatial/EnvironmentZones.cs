using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed class EnvironmentZone
    {
        internal JObject Rule, Skill;
        Vec3 center;
        internal UnitState Follower, Creator;
        public Vec3 Center { get=>Follower?.Position??center; internal set=>center=value; }
        public double Radius { get; internal set; }
        public string Owner { get; internal set; }
        public string Faction { get; internal set; }
        public string PresentationId => (string)Skill["presentationId"];
        public string Id => (string)Rule["zoneId"];
        public bool Persistent => (bool?)Rule["permanent"]==true || Rule["permanentAt"]!=null && Level>=(int)Rule["permanentAt"];
        public int Remaining { get; internal set; }
        public double Strength { get; internal set; }
        public double Level { get; internal set; }
        internal int Created;
        internal string AnchorUnit;
        internal EnvironmentZone Copy() => (EnvironmentZone)MemberwiseClone();
        internal bool Covers(Vec3 point) => Vec3.DistanceXZ(Center,point)<=Radius;
    }

    public sealed partial class SurfaceGraph
    {
        internal List<EnvironmentZone> zones=new List<EnvironmentZone>();
        public IReadOnlyList<EnvironmentZone> Zones => zones.AsReadOnly();
        internal double AuraStat(UnitState unit,string stat)
        {
            double n=0;
            foreach(var zone in zones) {
                if(!zone.Covers(unit.Position))continue;
                double Contribution(JToken rule) {
                    if(rule["stats"]?[stat] is not JToken value || rule["ownerForm"]!=null && !(zone.Creator?.FormActive((string)rule["ownerForm"])??false))return 0;
                    if((string)rule["side"]=="enemy" && zone.Faction==unit.FactionId || (string)rule["side"]=="ally" && zone.Faction!=unit.FactionId)return 0;
                    if(rule["excludeTags"] is JArray exclude && exclude.Values<string>().Any(unit.HasTag))return 0;
                    if(rule["includeTags"] is JArray include && !include.Values<string>().Any(unit.HasTag))return 0;
                    var env=UnitState.RankEnv(zone.Level,zone.Strength);
                    double bonus=rule["bonusFrom"] is JObject linked && stat==(string)linked["stat"] ?
                        unit.ActiveStatuses.Where(s=>s.Id==(string)linked["statusId"]).Sum(s=>s.Value("strength")):0;
                    return Expr.Number(value,env)+bonus;
                }
                if(zone.Follower!=null && (zone.Rule["stats"]?[stat]!=null || zone.Rule["ownerStats"]?[stat]!=null) && (!zone.Follower.Alive || zone.Follower.Dying))continue;
                n+=Contribution(zone.Rule);
                if(zone.Follower==unit && zone.Rule["ownerStats"]?[stat] is JToken ownerValue)n+=Expr.Number(ownerValue,UnitState.RankEnv(zone.Level,zone.Strength));
                if(zone.Rule["auras"] is JArray auras)foreach(var aura in auras)n+=Contribution(aura);
            }
            return n;
        }
        internal double CastStat(UnitState unit,JToken skill,string key) {
            double bonus=0;
            foreach(var z in zones){
                if(z.Rule["castStats"]?[key] is not JToken expression || !z.Covers(unit.Position))continue;
                if(z.Rule["castTags"] is JArray tags && tags.Values<string>().Any(t=>skill?["tags"]?.Values<string>().Contains(t)==true))
                    bonus+=Expr.Number(expression,UnitState.RankEnv(z.Level,z.Strength));
            }
            return bonus;
        }
        internal bool CanPlace(JObject rule,double level,Vec3 p)
        {
            if((bool?)rule["nonInteractive"]==true)return true;
            if((bool?)rule["emptyGround"]==true && At(p).Any())return false;
            if((string)rule["blockedBy"]=="fire" && At(p).Any(n=>n.Kind==SurfaceKind.Fire))return false;
            if(zones.Any(z=>z.Covers(p) && z.Creator!=null && z.Skill["territory"]["blockedElements"].Values<string>().Contains((string)rule["element"]) && (z.Level>=level || z.Creator.FormActive((string)z.Skill["territory"]["protectionStatus"]))))return false;
            return !zones.Any(z=>z.Covers(p) && (bool?)z.Rule["nonInteractive"]!=true &&
                ((bool?)rule["emptyOnly"]==true || z.Level>level || (bool?)rule["strictLevel"]==true && z.Level==level ||
                 ((string)rule["blockedBy"]!=null && (string)rule["blockedBy"]==(string)z.Rule["element"]) ||
                 (rule["blockedElements"] as JArray)?.Values<string>().Contains((string)z.Rule["element"])==true || (z.Rule["resists"] as JArray)?.Values<string>().Contains((string)rule["element"])==true));
        }
        internal void ReplaceCovered(EnvironmentZone zone)
        {
            if((bool?)zone.Rule["nonInteractive"]!=true)zones.RemoveAll(z=>z.Creator!=null && z.Covers(zone.Center) && z.Skill["territory"]["blockedElements"].Values<string>().Contains((string)zone.Rule["element"]) && z.Level<zone.Level);
            if((bool?)zone.Rule["nonInteractive"]!=true)
                zones.RemoveAll(z=>z.Covers(zone.Center) && (bool?)z.Rule["nonInteractive"]!=true && z.Level<=zone.Level);
            else zones.RemoveAll(z=>z.Owner==zone.Owner && z.Id==zone.Id && (zone.Follower!=null || z.Covers(zone.Center)));
        }
    }
}

