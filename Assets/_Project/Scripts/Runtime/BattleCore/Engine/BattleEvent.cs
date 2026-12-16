using System;
using System.Collections.Generic;
using System.Linq;

namespace Sin.BattleCore
{
    public sealed class BattleEvent
    {
        public string Kind { get; }
        public string SourceId { get; }
        public string TargetId { get; }
        public double Amount { get; }
        public string Detail { get; }
        public Vec3? Position { get; }
        public string PresentationId { get; }
        [Newtonsoft.Json.JsonProperty(NullValueHandling=Newtonsoft.Json.NullValueHandling.Ignore)]
        public string ReactionResult => Kind != "Reaction" ? null : Detail switch {
            "shatter_to_water" => "Water", "oil_ignite" => "Fire",
            "quench_steam" => "SteamCloud", "ash_flash" => "ShockBurst", _ => null
        };
        // Index of the causal event in this batch; never a presentation delay.
        public int? Cause { get; }
        public IReadOnlyList<Vec3> Path { get; }
        public SpatialShape? Footprint { get; }
        public IReadOnlyList<string> SurfaceIds { get; }
        public BattleEvent(string kind,string sourceId=null,string targetId=null,double amount=0,string detail=null,Vec3? position=null,string presentationId=null,int? cause=null,
            MovePath path=null,SpatialShape? footprint=null,IEnumerable<string> surfaceIds=null)
        {
            Kind=kind; SourceId=sourceId; TargetId=targetId; Amount=amount; Detail=detail; Position=position; PresentationId=presentationId; Cause=cause;
            Path=path?.Points ?? Array.Empty<Vec3>(); Footprint=footprint; SurfaceIds=surfaceIds==null ? (IReadOnlyList<string>)Array.Empty<string>() : Array.AsReadOnly(surfaceIds.ToArray());
        }
    }
    public sealed class StepResult
    {
        public IReadOnlyList<BattleEvent> Events { get; }
        public string Error { get; }
        public bool Accepted => Error == null;
        internal StepResult(IEnumerable<BattleEvent> events=null,string error=null) { Events=Array.AsReadOnly(events?.ToArray() ?? Array.Empty<BattleEvent>()); Error=error; }
    }
    public sealed class PreviewResult
    {
        internal BattleEngine.CastPlan Cast;
        public string Error { get; internal set; }
        public bool Legal => Error == null;
        public IReadOnlyList<string> Targets { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<string> Reactions { get; internal set; } = Array.Empty<string>();
        // Affected Targets also include terrain reactions; only DirectTargets are projectile hops.
        public IReadOnlyList<string> DirectTargets { get; internal set; } = Array.Empty<string>();
        public SpatialShape? Footprint => Cast?.Shape;
        public IReadOnlyList<string> SurfaceIds { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<Vec3> Path { get; internal set; } = Array.Empty<Vec3>();
        public double MoveCost { get; internal set; }
    }
}
