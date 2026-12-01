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
        // Index of the causal event in this batch; never a presentation delay.
        public int? Cause { get; }
        public BattleEvent(string kind,string sourceId=null,string targetId=null,double amount=0,string detail=null,Vec3? position=null,string presentationId=null,int? cause=null)
        { Kind=kind; SourceId=sourceId; TargetId=targetId; Amount=amount; Detail=detail; Position=position; PresentationId=presentationId; Cause=cause; }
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
        public IReadOnlyList<string> SurfaceIds { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<Vec3> Path { get; internal set; } = Array.Empty<Vec3>();
        public double MoveCost { get; internal set; }
    }
}
