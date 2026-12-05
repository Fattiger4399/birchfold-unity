using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public enum ControlMode { Manual, AIPreset }

    public sealed class StatusInstance
    {
        public string Id { get; internal set; }
        public string SourceId { get; internal set; }
        public int? Remaining { get; internal set; }
        public int Level { get; internal set; }
        internal JObject Values = new JObject();
        internal string[] BonusSkills;
        public double Value(string key) => (double?)Values[key] ?? 0;
        internal StatusInstance Clone() => new StatusInstance { Id=Id, SourceId=SourceId, BonusSkills=BonusSkills, Remaining=Remaining, Level=Level, Values=(JObject)Values.DeepClone() };
    }

    public sealed partial class UnitState
    {
        readonly ChapterPack pack;
        public UnitDef Def { get; }
        public string Id { get; }
        public string FactionId { get; internal set; }
        public ControlMode ControlMode { get; internal set; }
        public string OwnerUnitId { get; internal set; }
        public bool DespawnOnOwnerDeath { get; internal set; }
        public double SummonLevel { get; internal set; }
        internal readonly Dictionary<string,double> SummonStats=new Dictionary<string,double>();
        internal string ClearOwnerStatus;
        public string Element => (string)Def.Data["element"];
        public bool NonCombatant { get; internal set; }
        public Vec3 Position { get; internal set; }
        public double Radius => Def.Radius;
        public int Damage { get; internal set; }
        public int MpSpent { get; internal set; }
        public int MaxHP => Maximum("maxHp", "MAX_HP", 1);
        public int MaxMP => Maximum("maxMp", "MAX_MP", 0);
        int Maximum(string formula,string stat,int minimum)
        {
            var value = Stat(stat);
            if (pack.Formulas[formula] is JToken expr)
                value = Expr.Number(expr,new JObject { ["base"]=value, ["skillLevel"]=0, ["flats"]=0, ["item"]=0,
                    ["panel"]=PercentBucket(stat+"_PCT",false), ["status"]=PercentBucket(stat+"_PCT",true) });
            return Math.Max(minimum,checked((int)value));
        }
        public int HP => Math.Max(HasFlag("manaLife")?1:0,MaxHP-Damage);
        public int MP => Math.Max(0,MaxMP-MpSpent);
        public bool Alive { get; internal set; } = true;
        public bool Dying => HP <= 0 || HasFlag("dying");
        public bool CanAct => Alive && !Dying && !HasFlag("noActing") && !NonCombatant;
        public double Initiative { get; internal set; }
        public int Order { get; internal set; }
        public int Primary { get; internal set; }
        public int Secondary { get; internal set; }
        public int Reaction { get; internal set; }
        public double MoveMeters { get; internal set; }
        internal int PresetCursor, JoinedRound, LastReactionRound = -1;
        internal double NextMoveBonus;
        internal bool UsedDisengage;
        internal bool SummonActNow;
        internal int? SummonRemaining;
        internal Dictionary<string,int> ItemCounts = new Dictionary<string,int>(StringComparer.Ordinal);
        internal IEnumerable<JObject> Equipment => (Def.Data["equipment"] as JArray)?.Cast<JObject>() ?? Enumerable.Empty<JObject>();
        internal JArray ItemSnapshot()
        {
            var items=new JArray();
            foreach (var e in Equipment) {
                var id=(string)e["itemId"]; var item=pack.Data["items"][id];
                items.Add(new JObject { ["id"]=id,["slot"]=item["slot"],["tags"]=item["tags"] ?? new JArray(),
                    ["usesLeft"]=ItemCounts.TryGetValue(id,out int left) ? new JValue(left) : JValue.CreateNull() });
            }
            return items;
        }
        internal HashSet<int> OnceUsed = new HashSet<int>();
        internal List<StatusInstance> Statuses = new List<StatusInstance>();
        public IReadOnlyList<StatusInstance> ActiveStatuses => Statuses.AsReadOnly();
        public bool HasStatus(string id) => Statuses.Any(s => s.Id == id);
        public bool HasFlag(string flag) => Statuses.Any(s => (pack.Statuses[s.Id]?["flags"] as JArray)?.Values<string>().Contains(flag) == true);
        internal double Strength(StatusInstance s) {
            double value=s.Value("strength");
            if(pack.Statuses[s.Id]["strengthFrom"] is JObject rule && rule["minLevel"]!=null && s.Level>=(int)rule["minLevel"])
                value+=Statuses.Where(other=>other.Id==(string)rule["statusId"]).Sum(other=>other.Value("strength"));
            return value;
        }
        double StatusStat(StatusInstance s,string name)
        {
            var v=pack.Statuses[s.Id]?["stats"]?[name];
            if(v==null)return 0;
            if(v is not JObject)return (double)v;
            if(!StatusEnabled(s))return 0;
            var env=RankEnv(s.Level,Strength(s));
            var def=pack.Statuses[s.Id];
            if(def["statRequiresStatus"]!=null && !HasStatus((string)def["statRequiresStatus"]))return 0;
            if(def["conditionalStatus"]!=null)env["conditionActive"]=HasStatus((string)def["conditionalStatus"])?1:0;
            if(def["requireFocus"]!=null && !Focused("weapon"))return 0;
            if(pack.Statuses[s.Id]["strengthFrom"] is JObject source)
                env["linkedStrength"]=Statuses.Where(other=>other.Id==(string)source["statusId"]).Sum(other=>other.Value("strength"));
            else env["linkedStrength"]=0;
            return Expr.Number(v,env);
        }
        public double Stat(string name,double fallback=0)
        {
            double value = Def.Stat(name,fallback) + (SummonStats.TryGetValue(name,out double bonus)?bonus:0) + ExtraStat(name) + Statuses.Sum(s=>StatusStat(s,name));
            var passive = Def.Passive;
            if (name == "MAG" && passive?["burdens"] is JArray burdens)
                value *= 1 + (double)passive["magPerKind"] * burdens.Values<string>().Count(HasStatus);
            return value;
        }
        internal double PercentBucket(string name,bool status)
        {
            double baseline=name.EndsWith("_RESIST_PCT",StringComparison.Ordinal) ? 0 : 100;
            if (!status) return (Def.Stat(name,baseline)+ExtraStat(name)-baseline)/100;
            if (Statuses.Count==0) return 0;
            var values=Statuses.Select(s=>StatusStat(s,name)/100).Where(v=>v!=0).OrderByDescending(Math.Abs);
            double decay=(double?)pack.Rules["statusDecay"] ?? 1, positive=1, negative=1, sum=0;
            foreach (var v in values)
            {
                sum+=v*Math.Max(.01,v>0 ? positive : negative);
                if (v>0) positive*=decay; else negative*=decay;
            }
            return sum;
        }
        internal UnitState(ChapterPack pack, JObject placement)
        {
            this.pack=pack; Id=(string)placement["id"]; Def=pack.Units[(string)placement["unitId"]];
            Learn(); Damage=(int?)placement["initialDamage"]??0;
            FactionId=(string)placement["factionId"]; ControlMode=(ControlMode)Enum.Parse(typeof(ControlMode),(string)placement["controlMode"]);
            OwnerUnitId=(string)placement["ownerUnitId"]; DespawnOnOwnerDeath=(bool?)placement["despawnOnOwnerDeath"] ?? false;
            NonCombatant=(bool?)placement["nonCombatant"] ?? false;
            var p=placement["position"]; Position=new Vec3((double)p[0],(double)p[1],(double)p[2]);
            if(placement["startingStatuses"] is JArray initial) foreach(string id in initial.Values<string>()) {
                var status=new StatusInstance { Id=id, SourceId=Id, Remaining=(int?)pack.Statuses[id]["duration"], Level=1 };
                if(pack.Statuses[id]["values"] is JObject values)foreach(var entry in values.Properties())status.Values[entry.Name]=entry.Value["initial"];
                Statuses.Add(status);
            }
            foreach (var e in Equipment) {
                string id=(string)e["itemId"]; var item=pack.Data["items"][id];
                var count=(int?)e["count"] ?? (int?)item["battleUses"]; if (count.HasValue) ItemCounts.Add(id,count.Value);
            }
        }
        internal UnitState Clone()
        {
            var copy=(UnitState)MemberwiseClone(); copy.learned=new Dictionary<string,int>(learned); copy.Statuses=Statuses.Select(s=>s.Clone()).ToList(); copy.OnceUsed=new HashSet<int>(OnceUsed); copy.ItemCounts=new Dictionary<string,int>(ItemCounts,StringComparer.Ordinal); return copy;
        }
        internal void Restore(UnitState before, StatusInstance[] originalStatuses)
        {
            FactionId=before.FactionId; ControlMode=before.ControlMode; OwnerUnitId=before.OwnerUnitId;
            DespawnOnOwnerDeath=before.DespawnOnOwnerDeath; NonCombatant=before.NonCombatant; Position=before.Position;
            Damage=before.Damage; MpSpent=before.MpSpent; Alive=before.Alive; Initiative=before.Initiative;
            Order=before.Order; Primary=before.Primary; Secondary=before.Secondary; Reaction=before.Reaction; MoveMeters=before.MoveMeters;
            PresetCursor=before.PresetCursor; JoinedRound=before.JoinedRound; SummonActNow=before.SummonActNow; SummonRemaining=before.SummonRemaining;
            LastReactionRound=before.LastReactionRound; NextMoveBonus=before.NextMoveBonus; UsedDisengage=before.UsedDisengage;
            learned=before.learned; Stance=before.Stance; Declaration=before.Declaration;
            ItemCounts=before.ItemCounts; OnceUsed=before.OnceUsed;
            Statuses.Clear();
            for (int i=0; i<originalStatuses.Length; i++) {
                var status=originalStatuses[i]; var saved=before.Statuses[i];
                status.Id=saved.Id; status.SourceId=saved.SourceId; status.Level=saved.Level; status.Remaining=saved.Remaining;status.BonusSkills=saved.BonusSkills; status.Values=saved.Values;
                Statuses.Add(status);
            }
        }
    }

    public sealed class BattleState
    {
        public ChapterPack Pack { get; }
        public string EncounterId { get; }
        readonly List<UnitState> units;
        readonly Dictionary<string,UnitState> byId;
        public IReadOnlyList<UnitState> Units { get; }
        public IReadOnlyList<string> CoreUnitIds { get; }
        public HostilityMatrix Hostility { get; }
        public SurfaceGraph Surfaces { get; }
        public int Round { get; internal set; }
        public string Phase { get; internal set; } = "Start";
        public string Winner { get; internal set; }
        public UnitState Unit(string id) => byId[id];
        public BattleState(ChapterPack pack,string encounterId)
        {
            Pack=pack; EncounterId=encounterId;
            var enc=pack.Encounters[encounterId] ?? throw new ArgumentException("Unknown encounter: "+encounterId);
            units=enc["units"].Cast<JObject>().Select(p=>new UnitState(pack,p)).ToList(); Units=units.AsReadOnly(); byId=units.ToDictionary(u=>u.Id,StringComparer.Ordinal);
            CoreUnitIds=Array.AsReadOnly(enc["coreUnitIds"].Values<string>().ToArray());
            Hostility=new HostilityMatrix(); foreach (var pair in enc["hostilities"]) Hostility.Set((string)pair[0],(string)pair[1],true);
            Surfaces=SurfaceGraph.Load((JArray)enc["surfaces"]); foreach(var u in units) BindZones(u);
        }
        BattleState(BattleState other)
        {
            Pack=other.Pack; EncounterId=other.EncounterId; CoreUnitIds=other.CoreUnitIds;
            units=other.units.Select(u=>u.Clone()).ToList(); Units=units.AsReadOnly(); byId=units.ToDictionary(u=>u.Id,StringComparer.Ordinal);
            Hostility=other.Hostility.Clone(); Surfaces=other.Surfaces.Clone();
            foreach(var zone in Surfaces.zones){if(zone.Creator!=null)zone.Creator=byId[zone.Creator.Id];if(zone.Follower!=null)zone.Follower=byId[zone.Follower.Id];}
            foreach(var u in units) BindZones(u); Round=other.Round; Phase=other.Phase; Winner=other.Winner;
        }
        JObject Aggregate(IEnumerable<StatusInstance> instances)
        {
            var all=new JObject();
            foreach (var s in instances)
            {
                if (!(all[s.Id] is JObject row)) all[s.Id]=row=new JObject();
                row["level"]=Math.Max((int?)row["level"] ?? 0,s.Level);
                foreach (var p in s.Values.Properties())
                {
                    bool max=(string)Pack.Statuses[s.Id]?["values"]?[p.Name]?["agg"]=="max";
                    double v=(double)p.Value;
                    row[p.Name]=max ? Math.Max((double?)row[p.Name] ?? double.NegativeInfinity,v) : ((double?)row[p.Name] ?? 0)+v;
                }
            }
            return all;
        }
        internal JObject Snapshot(UnitState u)
        {
            var skills=new JObject(); foreach(var id in u.Def.Skills.Values<string>()) skills[id]=u.LearnedLevel(id);
            var templates=new JObject(); var tags=new JObject(); var positions=new JObject(); var values=new JObject();
            var children=Units.Where(c=>c.OwnerUnitId==u.Id && c.Alive && !c.Dying).ToList();
            var keyed=children.SelectMany(c=>new[]{c.Def.Id}.Concat(c.Def.Data["tags"]?.Values<string>() ?? Enumerable.Empty<string>())).Distinct(StringComparer.Ordinal);
            foreach(var key in keyed)
            {
                bool template=Pack.Units.ContainsKey(key);
                var matches=children.Where(c=>template ? c.Def.Id==key : c.Def.Data["tags"]?.Values<string>().Contains(key)==true).ToList();
                if (matches.Count==0) continue; // A known template shadows a child's same-named tag even when unowned.
                (template ? templates : tags)[key]=matches.Count; var pos=matches[matches.Count-1].Position;
                positions[key]=new JArray(pos.X,pos.Y,pos.Z); values[key]=Aggregate(matches.SelectMany(c=>c.Statuses));
            }
            var result=new JObject { ["id"]=u.Id, ["templateId"]=u.Def.Id, ["ownerId"]=u.OwnerUnitId ?? "", ["factionId"]=u.FactionId, ["controlMode"]=u.ControlMode.ToString(),
                ["hp"]=u.HP,["maxHp"]=u.MaxHP,["mp"]=u.MP,["maxMp"]=u.MaxMP,["damage"]=u.Damage,["mpSpent"]=u.MpSpent,["alive"]=u.Alive,["dying"]=u.Dying,
                ["initiative"]=u.Initiative,["order"]=u.Order,["primary"]=u.Primary,["secondary"]=u.Secondary,["reaction"]=u.Reaction,["moveMeters"]=u.MoveMeters,
                ["position"]=new JArray(u.Position.X,u.Position.Y,u.Position.Z),["collisionRadius"]=u.Radius,["tags"]=u.Def.Data["tags"]?.DeepClone() ?? new JArray(),
                ["flags"]=new JArray(u.ActiveStatuses.SelectMany(s=>Pack.Statuses[s.Id]["flags"]?.Values<string>()??Enumerable.Empty<string>()).Distinct()),["skills"]=skills,["statusIds"]=new JArray(u.Statuses.Select(s=>s.Id)),["statusSources"]=JObject.FromObject(u.Statuses.GroupBy(s=>s.Id).ToDictionary(g=>g.Key,g=>g.Select(st=>st.SourceId).ToArray())),["statusValues"]=Aggregate(u.Statuses),["ownedByTemplate"]=templates,["ownedByTag"]=tags,
                ["ownedPositions"]=positions,["ownedStatusValues"]=values,["items"]=u.ItemSnapshot() };
            foreach (var stat in Pack.StatNames) result[stat]=u.Stat(stat);
            return result;
        }
        internal BattleState Clone() => new BattleState(this);
        internal Action CaptureRollback()
        {
            var saved=units.Select(u=>(copy:u.Clone(), statuses:u.Statuses.ToArray())).ToArray();
            var hostility=Hostility.Clone(); var restoreSurfaces=Surfaces.CaptureRollback();
            var round=Round; var phase=Phase; var winner=Winner;
            return () => {
                Round=round; Phase=phase; Winner=winner;
                // Spawn only appends; existing unit and status handles must survive a failed batch.
                for (int i=units.Count-1; i>=saved.Length; i--) { byId.Remove(units[i].Id); units.RemoveAt(i); }
                for (int i=0; i<saved.Length; i++) units[i].Restore(saved[i].copy,saved[i].statuses);
                Hostility.Restore(hostility); restoreSurfaces();
            };
        }
        void BindZones(UnitState u) {
            u.ZoneStat=name=>Surfaces.AuraStat(u,name);
            u.ZoneCastStat=(skill,name)=>Surfaces.CastStat(u,skill,name);
            u.WoundedAllies=threshold=>units.Count(a=>a!=u && a.FactionId==u.FactionId && a.Alive && (a.Dying || a.HP<a.MaxHP*threshold));
        }
        internal UnitState Spawn(JObject placement) { var unit=new UnitState(Pack,placement); BindZones(unit); byId.Add(unit.Id,unit); units.Add(unit); return unit; }
    }
}
