using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public enum SurfaceKind { Fire, Water, Lightning, PurpleOoze, ElectrifiedWater, DryWheat, SteamCloud, ThinIce, LampOil, MoltenSlag, CinderAsh }

    public sealed class SurfaceNode
    {
        public string Id { get; }
        public SurfaceKind Kind { get; internal set; }
        public SpatialShape Shape { get; internal set; }
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling=Newtonsoft.Json.DefaultValueHandling.Ignore)]
        public bool Barrel { get; internal set; }
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling=Newtonsoft.Json.DefaultValueHandling.Ignore)]
        public bool OilFed { get; internal set; }
        public string Owner { get; internal set; }
        public int Remaining { get; internal set; }
        public bool IsStatic { get; internal set; }
        public int SuppressedTurns { get; internal set; }
        internal int WaterRemaining;
        internal string WaterOwner;
        internal (double radius,int turns) RecoverySteam;
        public SurfaceNode(string id, SurfaceKind kind, SpatialShape shape, string owner, int remaining, bool isStatic = false)
        {
            if (string.IsNullOrWhiteSpace(id) || !shape.IsSurface || shape.Radius<=0 || kind==SurfaceKind.Lightning || !Enum.IsDefined(typeof(SurfaceKind),kind)) throw new ArgumentException("Invalid surface node.");
            if (isStatic && kind!=SurfaceKind.Water && kind!=SurfaceKind.DryWheat || !isStatic && remaining<=0) throw new ArgumentException("Invalid surface lifetime.");
            Id=id; Kind=kind; Shape=shape; Owner=owner; IsStatic=isStatic; Remaining=isStatic ? -1 : remaining;
            WaterRemaining=remaining; WaterOwner=owner;
        }
        internal SurfaceNode Copy() => (SurfaceNode)MemberwiseClone();
    }
    public sealed class SurfaceReaction
    {
        public string Kind { get; }
        public IReadOnlyList<string> NodeIds { get; }
        public IReadOnlyList<string> UnitIds { get; }
        public Vec3 Position { get; }
        internal SurfaceReaction(string kind, Vec3 position, IEnumerable<string> nodes, IEnumerable<string> units)
        {
            Kind=kind; Position=position; NodeIds=Array.AsReadOnly(nodes.Distinct(StringComparer.Ordinal).ToArray());
            UnitIds=Array.AsReadOnly(units.Distinct(StringComparer.Ordinal).OrderBy(id=>id,StringComparer.Ordinal).ToArray());
        }
    }
    public sealed partial class SurfaceGraph
    {
        readonly SortedDictionary<string,SurfaceNode> nodes=new SortedDictionary<string,SurfaceNode>(StringComparer.Ordinal);
        int sequence;
        public IReadOnlyList<SurfaceNode> Nodes => nodes.Values.ToArray();
        public void Add(SurfaceNode node) => nodes.Add(node.Id,node.Copy());
        public SurfaceGraph Clone()
        {
            var g=new SurfaceGraph { sequence=sequence, zones=zones.Select(z=>z.Copy()).ToList() };
            foreach (var n in nodes.Values) g.Add(n);
            return g;
        }
        internal Action CaptureRollback()
        {
            int cursor=sequence; var savedZones=zones.Select(z=>z.Copy()).ToList();
            var before=nodes.Values.Select(n=>(original:n, saved:n.Copy())).ToArray();
            return ()=> {
                zones=savedZones; sequence=cursor; nodes.Clear();
                foreach(var (n,s) in before) {
                    n.Shape=s.Shape; n.Barrel=s.Barrel; n.OilFed=s.OilFed; n.Kind=s.Kind; n.Owner=s.Owner; n.Remaining=s.Remaining; n.IsStatic=s.IsStatic;
                    n.SuppressedTurns=s.SuppressedTurns; n.WaterRemaining=s.WaterRemaining; n.WaterOwner=s.WaterOwner; n.RecoverySteam=s.RecoverySteam;
                    nodes.Add(n.Id,n);
                }
            };
        }
        public static SurfaceGraph Load(JArray data)
        {
            if (data==null) throw new ArgumentNullException(nameof(data));
            var g=new SurfaceGraph();
            foreach(var token in data) {
                if (!(token is JObject j) || j["kind"]?.Type!=JTokenType.String || !Enum.TryParse((string)j["kind"],false,out SurfaceKind kind) || kind.ToString()!=(string)j["kind"]) throw new ArgumentException("Invalid encounter surface kind.");
                if (j["id"]?.Type!=JTokenType.String || j["isStatic"]!=null && j["isStatic"].Type!=JTokenType.Boolean || j["remaining"]!=null && j["remaining"].Type!=JTokenType.Integer) throw new ArgumentException("Invalid encounter surface fields.");
                var a=Point(j["a"]); double r=Number(j["radius"]);
                var shape=j["b"]==null ? SpatialShape.Circle(a,r) : SpatialShape.Capsule(a,Point(j["b"]),r);
                g.Add(new SurfaceNode((string)j["id"],kind,shape,null,(int?)j["remaining"]??0,(bool?)j["isStatic"]??false) { Barrel=(bool?)j["barrel"]??false });
            }
            return g;
        }
        static double Number(JToken t)
        {
            if (t==null || t.Type!=JTokenType.Float && t.Type!=JTokenType.Integer || !Vec3.Finite((double)t)) throw new ArgumentException("Expected finite surface number.");
            return (double)t;
        }
        static Vec3 Point(JToken t) => t is JArray a && a.Count==3 ? new Vec3(Number(a[0]),Number(a[1]),Number(a[2])) : throw new ArgumentException("Expected three surface coordinates.");
        public IReadOnlyList<SurfaceNode> At(Vec3 point) => nodes.Values.Where(n=>n.SuppressedTurns==0 && n.Shape.Covers(point)).ToArray();
        public bool InSteam(Vec3 point) => nodes.Values.Any(n=>n.Kind==SurfaceKind.SteamCloud && n.Shape.Covers(point));
        public bool BlocksLinear(Vec3 from,Vec3 to)
        {
            var ray=SpatialShape.Capsule(from,to,0);
            return nodes.Values.Any(n=>n.Kind==SurfaceKind.SteamCloud && n.Shape.Intersects(ray));
        }
        string Spawn(SurfaceKind kind,SpatialShape shape,string owner,int turns)
        {
            string id;
            do { id="surface:"+(++sequence).ToString("D8",CultureInfo.InvariantCulture); } while(nodes.ContainsKey(id));
            nodes.Add(id,new SurfaceNode(id,kind,shape,owner,turns)); return id;
        }
        // Snapshot the eligible graph before converting a single node: a conversion must not sever its own traversal.
        static List<SurfaceNode> Flood(SurfaceNode[] eligible, Func<SurfaceNode,bool> seed)
        {
            var queue=new Queue<SurfaceNode>(eligible.Where(seed));
            var seen=new HashSet<string>(queue.Select(n=>n.Id),StringComparer.Ordinal);
            var result=new List<SurfaceNode>();
            while(queue.Count>0) {
                var cur=queue.Dequeue(); result.Add(cur);
                foreach(var n in eligible) if(!seen.Contains(n.Id) && n.Shape.Intersects(cur.Shape)) { seen.Add(n.Id); queue.Enqueue(n); }
            }
            return result;
        }
        public IReadOnlyList<SurfaceReaction> Apply(SurfaceKind element,SpatialShape footprint,string owner,int turns,IEnumerable<SpatialUnit> units,JObject rules)
        {
            if (!footprint.IsSurface || element!=SurfaceKind.Lightning && (turns<=0 || footprint.Radius<=0)) throw new ArgumentException("Invalid elemental footprint or lifetime.");
            bool foundrySurface = element >= SurfaceKind.ThinIce && element <= SurfaceKind.CinderAsh;
            if (!foundrySurface && element!=SurfaceKind.Water && element!=SurfaceKind.Fire && element!=SurfaceKind.Lightning && element!=SurfaceKind.PurpleOoze) throw new ArgumentException("Not an applied element.");
            int Lifetime(string key) { double n=Number(rules?[key]); return n==Math.Truncate(n) && n>0 && n<=int.MaxValue ? (int)n : throw new ArgumentException("Invalid surface rule: "+key); }
            int steamTurns=Lifetime("steamTurns"), fireTurns=Lifetime("fireTurns"), electricTurns=Lifetime("electrifiedTurns");
            double steamRadius=Number(rules["steamRadius"]); if (steamRadius<=0) throw new ArgumentException("Invalid steamRadius.");
            var targets=units.OrderBy(u=>u.Id,StringComparer.Ordinal).ToArray();
            if (foundrySurface) {
                Spawn(element,footprint,owner,turns);
                if(element==SurfaceKind.LampOil && nodes.Values.Any(n=>n.Kind==SurfaceKind.Fire && footprint.Intersects(n.Shape)))
                    return FoundryReactions("Ember",footprint,owner,targets,fireTurns,steamTurns);
                return Array.Empty<SurfaceReaction>();
            }
            var active=nodes.Values.Where(n=>n.SuppressedTurns==0 && n.Kind<SurfaceKind.ThinIce).ToArray();
            var struck=targets.Where(u=>footprint.Covers(u.Position,u.Radius)).ToArray();
            var result=FoundryReactions(element.ToString(),footprint,owner,targets,fireTurns,steamTurns);
            bool quenched=result.Count>0;
            bool Hit(SurfaceNode n) => n.Shape.Intersects(footprint);
            bool Water(SurfaceNode n) => n.Kind==SurfaceKind.Water || n.Kind==SurfaceKind.ElectrifiedWater;
            IEnumerable<string> Covered(List<SurfaceNode> area) => targets.Where(u=>area.Any(n=>n.Shape.Covers(u.Position,u.Radius))).Select(u=>u.Id);
            void Steam(Vec3 point,SpatialShape incoming,SurfaceNode n,string affected,string kind) {
                if(affected!=null) {
                    int i=result.FindIndex(r=>r.Kind==kind && (r.UnitIds.Contains(affected) || Vec3.DistanceXZ(r.Position,point)<=steamRadius));
                    if(i>=0) { var prior=result[i]; result[i]=new SurfaceReaction(kind,prior.Position,prior.NodeIds,prior.UnitIds.Concat(new[]{affected})); return; }
                }
                var cloud=Spawn(SurfaceKind.SteamCloud,SpatialShape.Circle(point,steamRadius),owner,steamTurns);
                var ids=n==null ? new[]{affected} : targets.Where(u=>incoming.Covers(u.Position,u.Radius) && n.Shape.Covers(u.Position,u.Radius)).Select(u=>u.Id);
                result.Add(new SurfaceReaction(kind,point,n==null ? new[]{cloud} : new[]{n.Id,cloud},ids));
            }
            void Explode(List<SurfaceNode> ooze) {
                if(ooze.Count==0) return;
                foreach(var n in ooze) nodes.Remove(n.Id);
                result.Add(new SurfaceReaction("explode",footprint.A,ooze.Select(n=>n.Id),Covered(ooze)));
            }
            if (element==SurfaceKind.Lightning) {
                var wet=struck.Where(u=>u.Wet).ToArray();
                var water=Flood(active.Where(Water).ToArray(),n=>Hit(n) || wet.Any(u=>n.Shape.Covers(u.Position,u.Radius)));
                foreach (var n in water) {
                    if(n.Kind==SurfaceKind.Water) { n.WaterRemaining=n.Remaining; n.WaterOwner=n.Owner; }
                    n.Kind=SurfaceKind.ElectrifiedWater; n.Remaining=electricTurns; n.Owner=owner;
                }
                if (water.Count>0 || wet.Length>0) result.Add(new SurfaceReaction("electrify",footprint.A,water.Select(n=>n.Id),Covered(water).Concat(wet.Select(u=>u.Id))));
                return result;
            }
            if (element==SurfaceKind.Fire) {
                var wheat=Flood(active.Where(n=>n.Kind==SurfaceKind.DryWheat).ToArray(),Hit);
                var water=active.Where(Water).ToArray();
                var wet=targets.Where(u=>u.Wet).ToArray();
                var evaporated=new HashSet<string>(StringComparer.Ordinal);
                bool Quench(SpatialShape fire) {
                    bool reacts=false;
                    foreach(var n in water) {
                        if(!fire.TryContact(n.Shape,out var p)) continue;
                        reacts=true;
                        if(n.SuppressedTurns>0 || !nodes.ContainsKey(n.Id)) continue;
                        if(n.IsStatic) { n.SuppressedTurns=steamTurns; n.RecoverySteam=(steamRadius,steamTurns); }
                        else nodes.Remove(n.Id);
                        Steam(p,fire,n,null,"steam");
                    }
                    foreach(var u in wet) if(fire.Covers(u.Position,u.Radius)) {
                        reacts=true; if(evaporated.Add(u.Id)) Steam(u.Position,fire,null,u.Id,"steam");
                    }
                    return reacts;
                }
                quenched=Quench(footprint) || quenched;
                if(wheat.Count>0) {
                    int igniteIndex=result.Count;
                    foreach(var n in wheat) {
                        if(Quench(n.Shape)) { nodes.Remove(n.Id); continue; }
                        n.Kind=SurfaceKind.Fire; n.IsStatic=false; n.Remaining=fireTurns; n.Owner=owner;
                    }
                    result.Insert(igniteIndex,new SurfaceReaction("ignite",footprint.A,wheat.Select(n=>n.Id),Covered(wheat.Where(n=>n.Kind==SurfaceKind.Fire).ToList())));
                }
                Explode(Flood(active.Where(n=>n.Kind==SurfaceKind.PurpleOoze).ToArray(),n=>Hit(n) || wheat.Any(w=>w.Shape.Intersects(n.Shape))));
            } else if (element==SurfaceKind.Water) {
                foreach(var n in active.Where(n=>n.Kind==SurfaceKind.Fire)) {
                    if(!footprint.TryContact(n.Shape,out var p)) continue;
                    nodes.Remove(n.Id); Steam(p,footprint,n,null,"extinguish"); quenched=true;
                }
                foreach(var u in struck.Where(u=>u.Burning)) { Steam(u.Position,footprint,null,u.Id,"extinguish"); quenched=true; }
                var ooze=active.Where(n=>n.Kind==SurfaceKind.PurpleOoze && Hit(n)).ToArray();
                if(ooze.Length>0) {
                    foreach(var n in ooze) { n.Kind=SurfaceKind.Water; n.Remaining=turns; n.Owner=owner; }
                    result.Add(new SurfaceReaction("dilute",footprint.A,ooze.Select(n=>n.Id),Array.Empty<string>()));
                }
            }
            // Existing wet occupants can also steam. Resolve the broken ice last so its survivors finish wet.
            if (element==SurfaceKind.Fire && result.Any(r=>r.Kind=="shatter_to_water")) {
                var shattered=result.Where(r=>r.Kind=="shatter_to_water").ToArray();
                result.RemoveAll(r=>r.Kind=="shatter_to_water");
                result.AddRange(shattered);
            }
            if(!quenched) Spawn(element,footprint,owner,turns);
            return result;
        }
        internal SurfaceReaction NeutralizeOoze(SpatialShape footprint)
        {
            var ids=nodes.Values.Where(n=>n.Kind==SurfaceKind.PurpleOoze && footprint.Intersects(n.Shape)).Select(n=>n.Id).ToArray();
            foreach(var id in ids)nodes.Remove(id);
            return ids.Length==0 ? null : new SurfaceReaction("dilute",footprint.A,ids,Array.Empty<string>());
        }
        public void TickEnd()
        {
            var returning=nodes.Values.Where(n=>n.SuppressedTurns==1).ToArray();
            foreach(var n in nodes.Values.ToArray()) {
                if(n.SuppressedTurns>0) n.SuppressedTurns--;
                if(n.Remaining<0 || --n.Remaining>0) continue;
                if(n.Kind==SurfaceKind.ElectrifiedWater) { n.Kind=SurfaceKind.Water; n.Remaining=n.WaterRemaining; n.Owner=n.WaterOwner; }
                else nodes.Remove(n.Id);
            }
            if(returning.Length==0) return;
            foreach(var fire in nodes.Values.Where(n=>n.Kind==SurfaceKind.Fire && n.SuppressedTurns==0).ToArray()) {
                foreach(var water in returning) {
                    if(!water.Shape.TryContact(fire.Shape,out var p)) continue;
                    nodes.Remove(fire.Id);
                    Spawn(SurfaceKind.SteamCloud,SpatialShape.Circle(p,water.RecoverySteam.radius),water.Owner,water.RecoverySteam.turns);
                    break;
                }
            }
        }
    }
}
